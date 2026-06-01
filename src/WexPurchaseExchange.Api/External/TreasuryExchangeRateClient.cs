using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace WexPurchaseExchange.Api.External;

public sealed class TreasuryExchangeRateClient(HttpClient httpClient, ILogger<TreasuryExchangeRateClient> logger)
    : ITreasuryExchangeRateClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly TimeSpan CountryCacheDuration = TimeSpan.FromHours(12);
    private static readonly SemaphoreSlim CountryCacheLock = new(1, 1);
    private static IReadOnlyList<TreasuryCountry>? cachedCountries;
    private static DateTimeOffset countryCacheExpiresAtUtc;

    public async Task<TreasuryExchangeRate?> GetLatestRateAsync(
        string country,
        DateOnly purchaseDate,
        CancellationToken cancellationToken)
    {
        var earliestDate = purchaseDate.AddMonths(-6);
        var requestPath =
            "v1/accounting/od/rates_of_exchange" +
            "?fields=country,currency,exchange_rate,record_date" +
            $"&filter=country:eq:{Uri.EscapeDataString(country)},record_date:lte:{purchaseDate:yyyy-MM-dd},record_date:gte:{earliestDate:yyyy-MM-dd}" +
            "&sort=-record_date" +
            "&page[size]=1";

        using var response = await httpClient.GetAsync(requestPath, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var payload = await JsonSerializer.DeserializeAsync<TreasuryResponse>(stream, JsonOptions, cancellationToken);
        var rate = payload?.Data.FirstOrDefault();
        if (rate is null)
        {
            return null;
        }

        if (!decimal.TryParse(rate.ExchangeRate, NumberStyles.Number, CultureInfo.InvariantCulture, out var exchangeRate) || exchangeRate <= 0)
        {
            logger.LogWarning("Treasury API returned an invalid exchange rate for {Country}: {ExchangeRate}", country, rate.ExchangeRate);
            return null;
        }

        if (!DateOnly.TryParseExact(rate.RecordDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var recordDate))
        {
            logger.LogWarning("Treasury API returned an invalid record date for {Country}: {RecordDate}", country, rate.RecordDate);
            return null;
        }

        return new TreasuryExchangeRate(rate.Country, rate.Currency, exchangeRate, recordDate);
    }

    public async Task<IReadOnlyList<TreasuryCountry>> GetCountriesAsync(CancellationToken cancellationToken)
    {
        if (cachedCountries is not null && countryCacheExpiresAtUtc > DateTimeOffset.UtcNow)
        {
            return cachedCountries;
        }

        await CountryCacheLock.WaitAsync(cancellationToken);
        try
        {
            if (cachedCountries is not null && countryCacheExpiresAtUtc > DateTimeOffset.UtcNow)
            {
                return cachedCountries;
            }

            using var response = await httpClient.GetAsync(
                "v1/accounting/od/rates_of_exchange?fields=country,currency&sort=country&page[size]=10000",
                cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var payload = await JsonSerializer.DeserializeAsync<TreasuryCountriesResponse>(stream, JsonOptions, cancellationToken);

            cachedCountries = (payload?.Data ?? [])
                .Where(item => !string.IsNullOrWhiteSpace(item.Country))
                .GroupBy(item => item.Country.Trim(), StringComparer.OrdinalIgnoreCase)
                .Select(group =>
                {
                    var first = group.First();
                    return new TreasuryCountry(group.Key, first.Currency.Trim());
                })
                .OrderBy(item => item.Country)
                .ToArray();
            countryCacheExpiresAtUtc = DateTimeOffset.UtcNow.Add(CountryCacheDuration);

            return cachedCountries;
        }
        finally
        {
            CountryCacheLock.Release();
        }
    }

    private sealed record TreasuryResponse(IReadOnlyList<TreasuryRateDto> Data);

    private sealed record TreasuryRateDto(
        [property: JsonPropertyName("country")] string Country,
        [property: JsonPropertyName("currency")] string Currency,
        [property: JsonPropertyName("exchange_rate")] string ExchangeRate,
        [property: JsonPropertyName("record_date")] string RecordDate);

    private sealed record TreasuryCountriesResponse(IReadOnlyList<TreasuryCountryDto> Data);

    private sealed record TreasuryCountryDto(
        [property: JsonPropertyName("country")] string Country,
        [property: JsonPropertyName("currency")] string Currency);
}

namespace WexPurchaseExchange.Api.External;

public interface ITreasuryExchangeRateClient
{
    Task<TreasuryExchangeRate?> GetLatestRateAsync(string country, DateOnly purchaseDate, CancellationToken cancellationToken);
    Task<IReadOnlyList<TreasuryCountry>> GetCountriesAsync(CancellationToken cancellationToken);
}

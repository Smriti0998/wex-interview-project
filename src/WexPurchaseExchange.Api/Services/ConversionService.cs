using WexPurchaseExchange.Api.Contracts;
using WexPurchaseExchange.Api.External;

namespace WexPurchaseExchange.Api.Services;

public sealed class ConversionService(
    IPurchaseRepository repository,
    ITreasuryExchangeRateClient treasuryClient) : IConversionService
{
    public async Task<ConvertedPurchaseResponse?> ConvertAsync(string purchaseId, string country, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(country))
        {
            throw new ConversionUnavailableException("A target country is required.");
        }

        var purchase = await repository.GetByIdAsync(purchaseId, cancellationToken);
        if (purchase is null)
        {
            return null;
        }

        var rate = await treasuryClient.GetLatestRateAsync(country.Trim(), purchase.TransactionDate, cancellationToken);
        if (rate is null)
        {
            throw new ConversionUnavailableException(
                $"Purchase {purchaseId} cannot be converted to {country}; no Treasury exchange rate is available within six months on or before {purchase.TransactionDate:yyyy-MM-dd}.");
        }

        var convertedAmount = Math.Round(purchase.Amount * rate.ExchangeRate, 2, MidpointRounding.AwayFromZero);
        return new ConvertedPurchaseResponse(
            purchase.PublicId,
            purchase.Description,
            purchase.TransactionDate,
            purchase.Amount,
            rate.Country,
            rate.Currency,
            rate.ExchangeRate,
            rate.RecordDate,
            convertedAmount);
    }
}

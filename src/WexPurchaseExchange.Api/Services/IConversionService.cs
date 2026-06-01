using WexPurchaseExchange.Api.Contracts;

namespace WexPurchaseExchange.Api.Services;

public interface IConversionService
{
    Task<ConvertedPurchaseResponse?> ConvertAsync(string purchaseId, string country, CancellationToken cancellationToken);
}

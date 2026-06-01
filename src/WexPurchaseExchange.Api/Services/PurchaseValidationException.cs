namespace WexPurchaseExchange.Api.Services;

public sealed class PurchaseValidationException(IDictionary<string, string[]> errors) : Exception("Purchase validation failed.")
{
    public IDictionary<string, string[]> Errors { get; } = errors;
}

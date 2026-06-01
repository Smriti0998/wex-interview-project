namespace WexPurchaseExchange.Api.Contracts;

public sealed record PurchaseResponse(
    string Id,
    string Description,
    DateOnly TransactionDate,
    decimal UsdAmount);

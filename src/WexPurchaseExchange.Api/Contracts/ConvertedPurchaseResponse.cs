namespace WexPurchaseExchange.Api.Contracts;

public sealed record ConvertedPurchaseResponse(
    string Id,
    string Description,
    DateOnly TransactionDate,
    decimal UsdAmount,
    string Country,
    string Currency,
    decimal ExchangeRate,
    DateOnly ExchangeRateDate,
    decimal ConvertedAmount);

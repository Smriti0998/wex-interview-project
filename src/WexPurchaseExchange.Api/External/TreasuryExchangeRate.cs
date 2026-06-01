namespace WexPurchaseExchange.Api.External;

public sealed record TreasuryExchangeRate(
    string Country,
    string Currency,
    decimal ExchangeRate,
    DateOnly RecordDate);

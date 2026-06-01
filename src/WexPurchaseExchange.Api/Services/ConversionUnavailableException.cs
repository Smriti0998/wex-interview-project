namespace WexPurchaseExchange.Api.Services;

public sealed class ConversionUnavailableException(string message) : Exception(message);

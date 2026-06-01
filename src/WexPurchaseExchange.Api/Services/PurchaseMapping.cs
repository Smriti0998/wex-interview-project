using WexPurchaseExchange.Api.Contracts;
using WexPurchaseExchange.Api.Models;

namespace WexPurchaseExchange.Api.Services;

public static class PurchaseMapping
{
    public static PurchaseResponse ToResponse(this PurchaseTransaction purchase)
    {
        return new PurchaseResponse(
            purchase.PublicId,
            purchase.Description,
            purchase.TransactionDate,
            purchase.Amount);
    }
}

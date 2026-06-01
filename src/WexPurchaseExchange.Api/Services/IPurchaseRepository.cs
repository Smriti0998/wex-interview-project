using WexPurchaseExchange.Api.Models;

namespace WexPurchaseExchange.Api.Services;

public interface IPurchaseRepository
{
    Task AddAsync(PurchaseTransaction purchase, CancellationToken cancellationToken);
    Task<PurchaseTransaction?> GetByIdAsync(string id, CancellationToken cancellationToken);
    Task<IReadOnlyList<PurchaseTransaction>> SearchAsync(string? description, DateOnly? transactionDate, CancellationToken cancellationToken);
    Task<bool> UpdateAsync(PurchaseTransaction purchase, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(string id, CancellationToken cancellationToken);
}

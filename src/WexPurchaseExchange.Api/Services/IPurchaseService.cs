using WexPurchaseExchange.Api.Contracts;

namespace WexPurchaseExchange.Api.Services;

public interface IPurchaseService
{
    Task<PurchaseResponse> CreateAsync(CreatePurchaseRequest request, CancellationToken cancellationToken);
    Task<PurchaseResponse?> GetAsync(string id, CancellationToken cancellationToken);
    Task<IReadOnlyList<PurchaseResponse>> SearchAsync(string? description, DateOnly? transactionDate, CancellationToken cancellationToken);
    Task<PurchaseResponse?> UpdateAsync(string id, UpdatePurchaseRequest request, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(string id, CancellationToken cancellationToken);
}

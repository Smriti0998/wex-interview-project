namespace WexPurchaseExchange.Api.Models;

public sealed class PurchaseTransaction
{
    public long InternalId { get; init; }
    public string PublicId { get; init; } = Guid.CreateVersion7().ToString();
    public required string Description { get; init; }
    public DateOnly TransactionDate { get; init; }
    public decimal Amount { get; init; }
    public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;
    public string CreatedByUser { get; init; } = "system";
    public DateTimeOffset? ModifiedAtUtc { get; init; }
    public string? ModifiedByUser { get; init; }
}

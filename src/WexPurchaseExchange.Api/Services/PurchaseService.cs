using WexPurchaseExchange.Api.Contracts;
using WexPurchaseExchange.Api.Models;

namespace WexPurchaseExchange.Api.Services;

public sealed class PurchaseService(IPurchaseRepository repository, ICurrentUser currentUser) : IPurchaseService
{
    public async Task<PurchaseResponse> CreateAsync(CreatePurchaseRequest request, CancellationToken cancellationToken)
    {
        Validate(request);

        var purchase = new PurchaseTransaction
        {
            Description = request.Description.Trim(),
            TransactionDate = request.TransactionDate,
            Amount = Math.Round(request.Amount, 2, MidpointRounding.AwayFromZero),
            CreatedByUser = currentUser.UserId
        };

        await repository.AddAsync(purchase, cancellationToken);
        return purchase.ToResponse();
    }

    public async Task<PurchaseResponse?> GetAsync(string id, CancellationToken cancellationToken)
    {
        var purchase = await repository.GetByIdAsync(id, cancellationToken);
        return purchase?.ToResponse();
    }

    public async Task<IReadOnlyList<PurchaseResponse>> SearchAsync(
        string? description,
        DateOnly? transactionDate,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(description) && transactionDate is null)
        {
            return [];
        }

        var purchases = await repository.SearchAsync(description?.Trim(), transactionDate, cancellationToken);
        return purchases.Select(purchase => purchase.ToResponse()).ToArray();
    }

    public async Task<PurchaseResponse?> UpdateAsync(
        string id,
        UpdatePurchaseRequest request,
        CancellationToken cancellationToken)
    {
        Validate(request.Description, request.TransactionDate, request.Amount);

        var existing = await repository.GetByIdAsync(id, cancellationToken);
        if (existing is null)
        {
            return null;
        }

        var updated = new PurchaseTransaction
        {
            InternalId = existing.InternalId,
            PublicId = existing.PublicId,
            Description = request.Description.Trim(),
            TransactionDate = request.TransactionDate,
            Amount = Math.Round(request.Amount, 2, MidpointRounding.AwayFromZero),
            CreatedAtUtc = existing.CreatedAtUtc,
            CreatedByUser = existing.CreatedByUser,
            ModifiedAtUtc = DateTimeOffset.UtcNow,
            ModifiedByUser = currentUser.UserId
        };

        await repository.UpdateAsync(updated, cancellationToken);
        return updated.ToResponse();
    }

    public Task<bool> DeleteAsync(string id, CancellationToken cancellationToken)
    {
        return repository.DeleteAsync(id, cancellationToken);
    }

    private static void Validate(CreatePurchaseRequest request)
    {
        Validate(request.Description, request.TransactionDate, request.Amount);
    }

    private static void Validate(string description, DateOnly transactionDate, decimal amount)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(description))
        {
            errors[nameof(CreatePurchaseRequest.Description)] = ["Description is required."];
        }
        else if (description.Trim().Length > 50)
        {
            errors[nameof(CreatePurchaseRequest.Description)] = ["Description must not exceed 50 characters."];
        }

        if (transactionDate == default)
        {
            errors[nameof(CreatePurchaseRequest.TransactionDate)] = ["Transaction date must be a valid date."];
        }
        else if (transactionDate > DateOnly.FromDateTime(DateTime.Today))
        {
            errors[nameof(CreatePurchaseRequest.TransactionDate)] = ["Transaction date cannot be in the future."];
        }

        if (amount <= 0)
        {
            errors[nameof(CreatePurchaseRequest.Amount)] = ["Purchase amount must be a positive USD amount."];
        }

        if (errors.Count > 0)
        {
            throw new PurchaseValidationException(errors);
        }
    }
}

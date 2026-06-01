using WexPurchaseExchange.Api.Contracts;
using WexPurchaseExchange.Api.Models;
using WexPurchaseExchange.Api.Services;
using Xunit;

namespace WexPurchaseExchange.Tests;

public sealed class PurchaseServiceTests
{
    [Fact]
    public async Task CreateAsync_StoresRoundedPurchaseAndReturnsIdentifier()
    {
        var repository = new InMemoryPurchaseRepository();
        var service = new PurchaseService(repository, new StubCurrentUser("interview-user"));

        var response = await service.CreateAsync(
            new CreatePurchaseRequest("Fuel", new DateOnly(2024, 3, 15), 42.219m),
            CancellationToken.None);

        Assert.False(string.IsNullOrWhiteSpace(response.Id));
        Assert.Equal("Fuel", response.Description);
        Assert.Equal(42.22m, response.UsdAmount);
        var stored = await repository.GetByIdAsync(response.Id, CancellationToken.None);
        Assert.NotNull(stored);
        Assert.Equal("interview-user", stored.CreatedByUser);
    }

    [Fact]
    public async Task CreateAsync_RejectsDescriptionsLongerThanFiftyCharacters()
    {
        var service = new PurchaseService(new InMemoryPurchaseRepository(), new StubCurrentUser());
        var request = new CreatePurchaseRequest(new string('x', 51), new DateOnly(2024, 3, 15), 1m);

        var exception = await Assert.ThrowsAsync<PurchaseValidationException>(() =>
            service.CreateAsync(request, CancellationToken.None));

        Assert.Contains(nameof(CreatePurchaseRequest.Description), exception.Errors.Keys);
    }

    [Fact]
    public async Task CreateAsync_RejectsNonPositiveAmounts()
    {
        var service = new PurchaseService(new InMemoryPurchaseRepository(), new StubCurrentUser());
        var request = new CreatePurchaseRequest("Fuel", new DateOnly(2024, 3, 15), 0m);

        var exception = await Assert.ThrowsAsync<PurchaseValidationException>(() =>
            service.CreateAsync(request, CancellationToken.None));

        Assert.Contains(nameof(CreatePurchaseRequest.Amount), exception.Errors.Keys);
    }

    [Fact]
    public async Task CreateAsync_RejectsFutureTransactionDates()
    {
        var service = new PurchaseService(new InMemoryPurchaseRepository(), new StubCurrentUser());
        var request = new CreatePurchaseRequest(
            "Fuel",
            DateOnly.FromDateTime(DateTime.Today).AddDays(1),
            10m);

        var exception = await Assert.ThrowsAsync<PurchaseValidationException>(() =>
            service.CreateAsync(request, CancellationToken.None));

        Assert.Contains(nameof(CreatePurchaseRequest.TransactionDate), exception.Errors.Keys);
    }

    [Fact]
    public async Task UpdateAsync_StoresModifiedAuditUser()
    {
        var repository = new InMemoryPurchaseRepository();
        var service = new PurchaseService(repository, new StubCurrentUser("modifier"));
        var created = await service.CreateAsync(
            new CreatePurchaseRequest("Fuel", new DateOnly(2024, 3, 15), 42m),
            CancellationToken.None);

        var updated = await service.UpdateAsync(
            created.Id,
            new UpdatePurchaseRequest("Hotel", new DateOnly(2024, 3, 16), 100.235m),
            CancellationToken.None);

        Assert.NotNull(updated);
        var stored = await repository.GetByIdAsync(created.Id, CancellationToken.None);
        Assert.NotNull(stored);
        Assert.Equal("modifier", stored.ModifiedByUser);
        Assert.NotNull(stored.ModifiedAtUtc);
        Assert.Equal("Hotel", stored.Description);
        Assert.Equal(100.24m, stored.Amount);
    }

    private sealed class InMemoryPurchaseRepository : IPurchaseRepository
    {
        private readonly Dictionary<string, PurchaseTransaction> purchases = [];

        public Task AddAsync(PurchaseTransaction purchase, CancellationToken cancellationToken)
        {
            purchases[purchase.PublicId] = purchase;
            return Task.CompletedTask;
        }

        public Task<PurchaseTransaction?> GetByIdAsync(string id, CancellationToken cancellationToken)
        {
            purchases.TryGetValue(id, out var purchase);
            return Task.FromResult(purchase);
        }

        public Task<IReadOnlyList<PurchaseTransaction>> SearchAsync(
            string? description,
            DateOnly? transactionDate,
            CancellationToken cancellationToken)
        {
            IReadOnlyList<PurchaseTransaction> results = purchases.Values
                .Where(purchase =>
                    (string.IsNullOrWhiteSpace(description) || purchase.Description.Contains(description, StringComparison.OrdinalIgnoreCase)) &&
                    (transactionDate is null || purchase.TransactionDate == transactionDate))
                .ToArray();
            return Task.FromResult(results);
        }

        public Task<bool> UpdateAsync(PurchaseTransaction purchase, CancellationToken cancellationToken)
        {
            if (!purchases.ContainsKey(purchase.PublicId))
            {
                return Task.FromResult(false);
            }

            purchases[purchase.PublicId] = purchase;
            return Task.FromResult(true);
        }

        public Task<bool> DeleteAsync(string id, CancellationToken cancellationToken)
        {
            return Task.FromResult(purchases.Remove(id));
        }
    }

    private sealed class StubCurrentUser(string userId = "system") : ICurrentUser
    {
        public string UserId { get; } = userId;
    }
}

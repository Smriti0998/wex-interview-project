using WexPurchaseExchange.Api.External;
using WexPurchaseExchange.Api.Models;
using WexPurchaseExchange.Api.Services;
using Xunit;

namespace WexPurchaseExchange.Tests;

public sealed class ConversionServiceTests
{
    [Fact]
    public async Task ConvertAsync_UsesExchangeRateAndRoundsConvertedAmount()
    {
        var purchase = new PurchaseTransaction
        {
            Description = "Hotel",
            TransactionDate = new DateOnly(2024, 3, 15),
            Amount = 100.235m
        };
        var repository = new InMemoryPurchaseRepository(purchase);
        var treasuryClient = new StubTreasuryClient(new TreasuryExchangeRate("Canada", "Dollar", 1.347m, new DateOnly(2023, 12, 31)));
        var service = new ConversionService(repository, treasuryClient);

        var response = await service.ConvertAsync(purchase.PublicId, "Canada", CancellationToken.None);

        Assert.NotNull(response);
        Assert.Equal("Canada", response.Country);
        Assert.Equal("Dollar", response.Currency);
        Assert.Equal(1.347m, response.ExchangeRate);
        Assert.Equal(135.02m, response.ConvertedAmount);
    }

    [Fact]
    public async Task ConvertAsync_ReturnsNullWhenPurchaseDoesNotExist()
    {
        var service = new ConversionService(new InMemoryPurchaseRepository(), new StubTreasuryClient(null));

        var response = await service.ConvertAsync("missing", "Canada", CancellationToken.None);

        Assert.Null(response);
    }

    [Fact]
    public async Task ConvertAsync_ThrowsWhenRateIsUnavailable()
    {
        var purchase = new PurchaseTransaction
        {
            Description = "Hotel",
            TransactionDate = new DateOnly(2024, 3, 15),
            Amount = 100m
        };
        var service = new ConversionService(new InMemoryPurchaseRepository(purchase), new StubTreasuryClient(null));

        await Assert.ThrowsAsync<ConversionUnavailableException>(() =>
            service.ConvertAsync(purchase.PublicId, "Canada", CancellationToken.None));
    }

    private sealed class InMemoryPurchaseRepository(params PurchaseTransaction[] initialPurchases) : IPurchaseRepository
    {
        private readonly Dictionary<string, PurchaseTransaction> purchases =
            initialPurchases.ToDictionary(purchase => purchase.PublicId);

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

    private sealed class StubTreasuryClient(TreasuryExchangeRate? rate) : ITreasuryExchangeRateClient
    {
        public Task<TreasuryExchangeRate?> GetLatestRateAsync(string country, DateOnly purchaseDate, CancellationToken cancellationToken)
        {
            return Task.FromResult(rate);
        }

        public Task<IReadOnlyList<TreasuryCountry>> GetCountriesAsync(CancellationToken cancellationToken)
        {
            IReadOnlyList<TreasuryCountry> countries = [new TreasuryCountry("Canada", "Dollar")];
            return Task.FromResult(countries);
        }
    }
}

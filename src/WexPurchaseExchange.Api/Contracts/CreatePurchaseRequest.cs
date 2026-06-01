using System.ComponentModel.DataAnnotations;

namespace WexPurchaseExchange.Api.Contracts;

public sealed record CreatePurchaseRequest(
    [Required]
    [StringLength(50, MinimumLength = 1)]
    string Description,
    DateOnly TransactionDate,
    decimal Amount);

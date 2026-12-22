namespace ABS.Infrastructure.Persistence.Models.Account;

public sealed class AccountRecord
{
    public long AccountId { get; set; }
    public string AccountNumber { get; set; } = null!;

    public long AccountProductId { get; set; }
    public AccountProductRecord? Product { get; set; }

    public long AccountStatusId { get; set; }

    public long CurrencyId { get; set; }

    public decimal CurrentBalance { get; set; }

    public DateTimeOffset StatusEffectiveFrom { get; set; }
    public DateTimeOffset ProductEffectiveFrom { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    // PostgreSQL xmin optimistic concurrency token.
    public uint Version { get; set; }
}

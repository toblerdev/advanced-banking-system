namespace ABS.Infrastructure.Persistence.Models.Account;

public sealed class RestrictionTypeRecord
{
    public long RestrictionTypeId { get; set; }

    public string RestrictionCode { get; set; } = null!;
    public string Description { get; set; } = null!;

    public bool BlockDeposits { get; set; }
    public bool BlockWithdrawals { get; set; }
    public bool BlockTransfersIn { get; set; }
    public bool BlockTransfersOut { get; set; }
    public bool BlockAccountClosure { get; set; }
    public bool BlockOwnershipChanges { get; set; }

    public bool IsAssignable { get; set; }

    public DateTimeOffset EffectiveFrom { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

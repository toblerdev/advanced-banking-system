using ABS.Domain.Entities;

namespace ABS.Domain.ValueObjects;

public sealed class AccountRestrictionArchivalInstruction
{
    public long AccountRestrictionId { get; }

    public long AccountId { get; }

    public long RestrictionTypeId { get; }

    public string Reason { get; }

    public DateTimeOffset EffectiveFrom { get; }

    public DateTimeOffset EffectiveTo { get; }

    public long ArchivedBy { get; }

    public string ChangeReason { get; }

    internal AccountRestrictionArchivalInstruction(
        AccountRestriction restriction,
        AccountRestrictionChangeContext changeContext)
    {
        ArgumentNullException.ThrowIfNull(restriction);
        ArgumentNullException.ThrowIfNull(changeContext);

        AccountRestrictionId =
            restriction.AccountRestrictionId;

        AccountId = restriction.AccountId;

        RestrictionTypeId =
            restriction.RestrictionTypeId;

        Reason = restriction.Reason;

        EffectiveFrom = restriction.EffectiveFrom;

        EffectiveTo = changeContext.EffectiveAt;

        ArchivedBy = changeContext.ActorId;

        ChangeReason = changeContext.ChangeReason;
    }
}

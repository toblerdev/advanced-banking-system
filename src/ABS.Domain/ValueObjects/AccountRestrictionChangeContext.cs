using ABS.Domain.Constants;
using ABS.Domain.Validation;

namespace ABS.Domain.ValueObjects;

public sealed class AccountRestrictionChangeContext
{
    public long ActorId { get; }

    public string ChangeReason { get; }

    public DateTimeOffset EffectiveAt { get; }

    public AccountRestrictionChangeContext(
        long actorId,
        string changeReason,
        DateTimeOffset effectiveAt)
    {
        if (actorId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(actorId),
                "Actor identity must be greater than zero.");
        }

        string normalizedChangeReason =
            AccountRestrictionValidator.NormalizeSingleLineRequired(
                changeReason,
                AccountRestrictionConstants.ChangeReasonMaxLength,
                nameof(changeReason));

        DateTimeOffset utcEffectiveAt =
            AccountRestrictionValidator.NormalizeRequiredTimestamp(
                effectiveAt,
                nameof(effectiveAt));

        ActorId = actorId;
        ChangeReason = normalizedChangeReason;
        EffectiveAt = utcEffectiveAt;
    }
}

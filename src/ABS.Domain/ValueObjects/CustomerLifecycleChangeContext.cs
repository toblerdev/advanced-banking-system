using ABS.Domain.Constants;
using ABS.Domain.Validation;

namespace ABS.Domain.ValueObjects;

public sealed class CustomerLifecycleChangeContext
{
    public long ActorId { get; }

    public string ChangeReason { get; }

    public DateTimeOffset EffectiveAt { get; }

    public CustomerLifecycleChangeContext(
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

        ValidateSingleLineReason(changeReason);

        string normalizedChangeReason =
            StringValidator.ValidateRequired(
                changeReason,
                CustomerConstants.ChangeReasonMaxLength,
                nameof(changeReason));

        DateTimeOffset utcEffectiveAt =
            effectiveAt.ToUniversalTime();

        if (utcEffectiveAt == DateTimeOffset.MinValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(effectiveAt),
                "Effective timestamp must be valid.");
        }

        ActorId = actorId;
        ChangeReason = normalizedChangeReason;
        EffectiveAt = utcEffectiveAt;
    }

    private static void ValidateSingleLineReason(
        string? changeReason)
    {
        if (changeReason is null)
        {
            return;
        }

        foreach (char character in changeReason)
        {
            if (char.IsControl(character) ||
                character == '\u2028' ||
                character == '\u2029')
            {
                throw new ArgumentException(
                    "Change reason must contain only valid single-line text.",
                    nameof(changeReason));
            }
        }
    }
}

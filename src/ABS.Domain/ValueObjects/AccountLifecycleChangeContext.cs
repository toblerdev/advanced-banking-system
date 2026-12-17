using System.Buffers;
using System.Text;
using ABS.Domain.Constants;

namespace ABS.Domain.ValueObjects;

public sealed class AccountLifecycleChangeContext
{
    public long ActorId { get; }

    public string ChangeReason { get; }

    public DateTimeOffset EffectiveAt { get; }

    public AccountLifecycleChangeContext(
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
            ValidateChangeReason(changeReason);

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

    private static string ValidateChangeReason(
        string changeReason)
    {
        ArgumentNullException.ThrowIfNull(changeReason);

        ValidateSingleLineUnicode(changeReason);

        string normalizedChangeReason =
            changeReason.Trim();

        if (normalizedChangeReason.Length == 0)
        {
            throw new ArgumentException(
                "Change reason must be provided.",
                nameof(changeReason));
        }

        int scalarCount = 0;

        foreach (Rune rune in
            normalizedChangeReason.EnumerateRunes())
        {
            scalarCount++;

            if (scalarCount >
                BankAccountConstants.ChangeReasonMaxLength)
            {
                throw new ArgumentException(
                    "Change reason exceeds the maximum length.",
                    nameof(changeReason));
            }
        }

        return normalizedChangeReason;
    }

    private static void ValidateSingleLineUnicode(
        string changeReason)
    {
        ReadOnlySpan<char> remaining =
            changeReason.AsSpan();

        while (!remaining.IsEmpty)
        {
            OperationStatus status =
                Rune.DecodeFromUtf16(
                    remaining,
                    out Rune rune,
                    out int charsConsumed);

            if (status != OperationStatus.Done ||
                Rune.IsControl(rune) ||
                rune.Value is 0x2028 or 0x2029)
            {
                throw new ArgumentException(
                    "Change reason must contain only valid single-line Unicode text.",
                    nameof(changeReason));
            }

            remaining = remaining[charsConsumed..];
        }
    }
}

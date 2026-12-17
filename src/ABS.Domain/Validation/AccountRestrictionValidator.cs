using System.Buffers;
using System.Text;

namespace ABS.Domain.Validation;

internal static class AccountRestrictionValidator
{
    internal static string NormalizeSingleLineRequired(
        string? value,
        int maxLength,
        string parameterName)
    {
        ValidateSingleLineUnicode(
            value,
            parameterName);

        return StringValidator.ValidateRequired(
            value,
            maxLength,
            parameterName);
    }

    internal static string ValidateCanonicalSingleLineRequired(
        string? value,
        int maxLength,
        string parameterName)
    {
        ValidateSingleLineUnicode(
            value,
            parameterName);

        return StringValidator.ValidateCanonicalRequired(
            value,
            maxLength,
            parameterName);
    }

    internal static DateTimeOffset NormalizeRequiredTimestamp(
        DateTimeOffset timestamp,
        string parameterName)
    {
        DateTimeOffset utcTimestamp =
            timestamp.ToUniversalTime();

        if (utcTimestamp == DateTimeOffset.MinValue)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                "Timestamp must be valid.");
        }

        return utcTimestamp;
    }

    internal static void ValidateBlockingFlags(
        bool blockDeposits,
        bool blockWithdrawals,
        bool blockTransfersIn,
        bool blockTransfersOut,
        bool blockAccountClosure,
        bool blockOwnershipChanges)
    {
        if (!blockDeposits &&
            !blockWithdrawals &&
            !blockTransfersIn &&
            !blockTransfersOut &&
            !blockAccountClosure &&
            !blockOwnershipChanges)
        {
            throw new ArgumentException(
                "A restriction type must block at least one operation.");
        }
    }

    private static void ValidateSingleLineUnicode(
        string? value,
        string parameterName)
    {
        if (value is null)
        {
            return;
        }

        ReadOnlySpan<char> remaining =
            value.AsSpan();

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
                    "Value must contain only valid single-line Unicode text.",
                    parameterName);
            }

            remaining = remaining[charsConsumed..];
        }
    }
}

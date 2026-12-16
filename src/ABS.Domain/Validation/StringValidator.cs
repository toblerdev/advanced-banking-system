
using System.Buffers;
using System.Text;

namespace ABS.Domain.Validation;

public static class StringValidator
{
    public static string ValidateRequired(
        string? value,
        int maxLength,
        string parameterName)
    {
        ValidateMaximumLength(maxLength);

        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                "Value is required.",
                parameterName);
        }

        string normalizedValue = value.Trim();

        ValidateContent(
            normalizedValue,
            maxLength,
            parameterName);

        return normalizedValue;
    }

    public static string? ValidateOptional(
        string? value,
        int maxLength,
        string parameterName)
    {
        ValidateMaximumLength(maxLength);

        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string normalizedValue = value.Trim();

        ValidateContent(
            normalizedValue,
            maxLength,
            parameterName);

        return normalizedValue;
    }

    internal static string ValidateCanonicalRequired(
        string? value,
        int maxLength,
        string parameterName)
    {
        ValidateMaximumLength(maxLength);

        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                "Value is required.",
                parameterName);
        }

        if (!string.Equals(
                value,
                value.Trim(),
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "Persisted value must be canonical.",
                parameterName);
        }

        ValidateContent(
            value,
            maxLength,
            parameterName);

        return value;
    }

    internal static string? ValidateCanonicalOptional(
        string? value,
        int maxLength,
        string parameterName)
    {
        if (value is null)
        {
            ValidateMaximumLength(maxLength);

            return null;
        }

        return ValidateCanonicalRequired(
            value,
            maxLength,
            parameterName);
    }

    private static void ValidateMaximumLength(int maxLength)
    {
        if (maxLength <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxLength),
                "Maximum length must be greater than zero.");
        }
    }

    private static void ValidateContent(
        string value,
        int maxLength,
        string parameterName)
    {
        ReadOnlySpan<char> remaining = value.AsSpan();

        int characterCount = 0;

        while (!remaining.IsEmpty)
        {
            OperationStatus status = Rune.DecodeFromUtf16(
                remaining,
                out Rune rune,
                out int charsConsumed);

            if (status != OperationStatus.Done)
            {
                throw new ArgumentException(
                    "Value contains invalid Unicode characters.",
                    parameterName);
            }

            if (rune.Value == 0)
            {
                throw new ArgumentException(
                    "Value cannot contain null characters.",
                    parameterName);
            }

            characterCount++;

            if (characterCount > maxLength)
            {
                throw new ArgumentException(
                    $"Value cannot exceed {maxLength} characters.",
                    parameterName);
            }

            remaining = remaining[charsConsumed..];
        }
    }
}

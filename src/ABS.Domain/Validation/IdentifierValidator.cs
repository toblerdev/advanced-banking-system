namespace ABS.Domain.Validation;

public static class IdentifierValidator
{
    public static string NormalizeRequired(
        string? value,
        int maxLength,
        string parameterName)
    {
        string normalizedValue = ValidateRequiredValue(
            value,
            maxLength,
            parameterName).Trim();

        ValidateContent(
            normalizedValue,
            maxLength,
            parameterName,
            allowLowercase: true);

        return normalizedValue.ToUpperInvariant();
    }

    public static string ValidateCanonicalRequired(
        string? value,
        int maxLength,
        string parameterName)
    {
        string canonicalValue = ValidateRequiredValue(
            value,
            maxLength,
            parameterName);

        ValidateContent(
            canonicalValue,
            maxLength,
            parameterName,
            allowLowercase: false);

        return canonicalValue;
    }

    private static string ValidateRequiredValue(
        string? value,
        int maxLength,
        string parameterName)
    {
        if (maxLength <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxLength),
                "Maximum length must be greater than zero.");
        }

        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                "Identifier is required.",
                parameterName);
        }

        return value;
    }

    private static void ValidateContent(
        string value,
        int maxLength,
        string parameterName,
        bool allowLowercase)
    {
        if (value.Length > maxLength)
        {
            throw new ArgumentException(
                $"Identifier cannot exceed {maxLength} characters.",
                parameterName);
        }

        foreach (char character in value)
        {
            bool isUppercaseLetter =
                character >= 'A' && character <= 'Z';

            bool isLowercaseLetter =
                character >= 'a' && character <= 'z';

            bool isDigit =
                character >= '0' && character <= '9';

            bool isSeparator =
                character == '-' || character == '_';

            if (!isUppercaseLetter &&
                !(allowLowercase && isLowercaseLetter) &&
                !isDigit &&
                !isSeparator)
            {
                throw new ArgumentException(
                    "Identifier contains invalid or noncanonical characters.",
                    parameterName);
            }
        }
    }
}

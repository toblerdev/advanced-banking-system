using ABS.Domain.Constants;
using ABS.Domain.Validation;

namespace ABS.Domain.Entities;

public sealed class IndividualCustomer
{
    private const int NameMaxLength = 100;

    public long CustomerId { get; private set; }

    public string FirstName { get; private set; }

    public string? MiddleName { get; private set; }

    public string LastName { get; private set; }

    public DateOnly DateOfBirth { get; private set; }

    private IndividualCustomer(
        long customerId,
        string firstName,
        string? middleName,
        string lastName,
        DateOnly dateOfBirth)
    {
        CustomerId = customerId;
        FirstName = firstName;
        MiddleName = middleName;
        LastName = lastName;
        DateOfBirth = dateOfBirth;
    }

    internal static IndividualCustomer Create(
        string firstName,
        string? middleName,
        string lastName,
        DateOnly dateOfBirth,
        DateOnly currentDate)
    {
        string normalizedFirstName =
            StringValidator.ValidateRequired(
                firstName,
                NameMaxLength,
                nameof(firstName));

        string? normalizedMiddleName =
            StringValidator.ValidateOptional(
                middleName,
                NameMaxLength,
                nameof(middleName));

        string normalizedLastName =
            StringValidator.ValidateRequired(
                lastName,
                NameMaxLength,
                nameof(lastName));

        ValidateDateOfBirth(
            dateOfBirth,
            currentDate);

        return new IndividualCustomer(
            CustomerConstants.UnassignedCustomerId,
            normalizedFirstName,
            normalizedMiddleName,
            normalizedLastName,
            dateOfBirth);
    }

    internal static IndividualCustomer Reconstitute(
        long customerId,
        string firstName,
        string? middleName,
        string lastName,
        DateOnly dateOfBirth,
        DateOnly currentDate)
    {
        if (customerId <= CustomerConstants.UnassignedCustomerId)
        {
            throw new ArgumentOutOfRangeException(
                nameof(customerId),
                "Persisted customer identity must be greater than zero.");
        }

        string canonicalFirstName =
            StringValidator.ValidateCanonicalRequired(
                firstName,
                NameMaxLength,
                nameof(firstName));

        string? canonicalMiddleName =
            StringValidator.ValidateCanonicalOptional(
                middleName,
                NameMaxLength,
                nameof(middleName));

        string canonicalLastName =
            StringValidator.ValidateCanonicalRequired(
                lastName,
                NameMaxLength,
                nameof(lastName));

        if (currentDate == default)
        {
            throw new ArgumentOutOfRangeException(
                nameof(currentDate),
                "Current date must be valid.");
        }

        ValidateDateOfBirth(
            dateOfBirth,
            currentDate);

        return new IndividualCustomer(
            customerId,
            canonicalFirstName,
            canonicalMiddleName,
            canonicalLastName,
            dateOfBirth);
    }

    private static void ValidateDateOfBirth(
        DateOnly dateOfBirth,
        DateOnly currentDate)
    {
        if (dateOfBirth == default ||
            dateOfBirth > currentDate)
        {
            throw new ArgumentOutOfRangeException(
                nameof(dateOfBirth),
                "Date of birth must be valid and cannot be in the future.");
        }
    }
}

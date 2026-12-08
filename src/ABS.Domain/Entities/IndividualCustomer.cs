
using ABS.Domain.Validation;

namespace ABS.Domain.Entities;

public sealed class IndividualCustomer
{
    public long CustomerId { get; private set; }

    public string FirstName { get; private set; }

    public string? MiddleName { get; private set; }

    public string LastName { get; private set; }

    public DateOnly DateOfBirth { get; private set; }

    internal IndividualCustomer(
        long customerId,
        string firstName,
        string? middleName,
        string lastName,
        DateOnly dateOfBirth,
        DateOnly currentDate)
    {
        if (customerId < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(customerId));
        }

        CustomerId = customerId;

        FirstName = StringValidator.ValidateRequired(
            firstName,
            100,
            nameof(firstName));

        MiddleName = StringValidator.ValidateOptional(
            middleName,
            100,
            nameof(middleName));

        LastName = StringValidator.ValidateRequired(
            lastName,
            100,
            nameof(lastName));

        if (dateOfBirth == default ||
            dateOfBirth > currentDate)
        {
            throw new ArgumentOutOfRangeException(
                nameof(dateOfBirth),
                "Date of birth must be valid and cannot be in the future.");
        }

        DateOfBirth = dateOfBirth;
    }
}

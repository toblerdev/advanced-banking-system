
using ABS.Domain.Constants;
using ABS.Domain.Validation;

namespace ABS.Domain.Entities;

public sealed class Customer
{
    public long CustomerId { get; private set; }

    public string CustomerNumber { get; private set; }

    public long CustomerTypeId { get; private set; }

    public long CustomerStatusId { get; private set; }

    public DateTimeOffset StatusEffectiveFrom { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public IndividualCustomer IndividualCustomer { get; private set; }

    private Customer(
        long customerId,
        string customerNumber,
        IndividualCustomer individualCustomer,
        DateTimeOffset timestamp)
    {
        CustomerId = customerId;
        CustomerNumber = customerNumber;

        CustomerTypeId = CustomerTypeConstants.IndividualId;
        CustomerStatusId = CustomerStatusConstants.PendingId;

        DateTimeOffset utcTimestamp =
            timestamp.ToUniversalTime();

        StatusEffectiveFrom = utcTimestamp;
        CreatedAt = utcTimestamp;
        UpdatedAt = utcTimestamp;

        IndividualCustomer = individualCustomer;
    }

    public static Customer CreateIndividual(
        string customerNumber,
        string firstName,
        string? middleName,
        string lastName,
        DateOnly dateOfBirth,
        DateOnly currentDate,
        DateTimeOffset timestamp)
    {
        string normalizedCustomerNumber =
            StringValidator.ValidateRequired(
                customerNumber,
                20,
                nameof(customerNumber));

        const long unassignedCustomerId = 0L;

        var individualCustomer = new IndividualCustomer(
            unassignedCustomerId,
            firstName,
            middleName,
            lastName,
            dateOfBirth,
            currentDate);

        return new Customer(
            unassignedCustomerId,
            normalizedCustomerNumber,
            individualCustomer,
            timestamp);
    }
}

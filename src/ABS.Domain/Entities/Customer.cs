using ABS.Domain.Constants;
using ABS.Domain.Validation;
using ABS.Domain.ValueObjects;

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
        long customerTypeId,
        long customerStatusId,
        IndividualCustomer individualCustomer,
        DateTimeOffset statusEffectiveFrom,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt)
    {
        CustomerId = customerId;
        CustomerNumber = customerNumber;
        CustomerTypeId = customerTypeId;
        CustomerStatusId = customerStatusId;
        IndividualCustomer = individualCustomer;
        StatusEffectiveFrom = statusEffectiveFrom;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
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
            IdentifierValidator.NormalizeRequired(
                customerNumber,
                CustomerConstants.CustomerNumberMaxLength,
                nameof(customerNumber));

        var individualCustomer = IndividualCustomer.Create(
            firstName,
            middleName,
            lastName,
            dateOfBirth,
            currentDate);

        DateTimeOffset utcTimestamp =
            timestamp.ToUniversalTime();

        return new Customer(
            CustomerConstants.UnassignedCustomerId,
            normalizedCustomerNumber,
            CustomerTypeConstants.IndividualId,
            CustomerStatusConstants.PendingId,
            individualCustomer,
            utcTimestamp,
            utcTimestamp,
            utcTimestamp);
    }

    public static Customer ReconstituteIndividual(
        long customerId,
        string customerNumber,
        long customerTypeId,
        long customerStatusId,
        string firstName,
        string? middleName,
        string lastName,
        DateOnly dateOfBirth,
        DateOnly currentDate,
        DateTimeOffset statusEffectiveFrom,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt)
    {
        if (customerId <= CustomerConstants.UnassignedCustomerId)
        {
            throw new ArgumentOutOfRangeException(
                nameof(customerId),
                "Persisted customer identity must be greater than zero.");
        }

        string canonicalCustomerNumber =
            IdentifierValidator.ValidateCanonicalRequired(
                customerNumber,
                CustomerConstants.CustomerNumberMaxLength,
                nameof(customerNumber));

        if (customerTypeId != CustomerTypeConstants.IndividualId)
        {
            throw new ArgumentOutOfRangeException(
                nameof(customerTypeId),
                "Customer classification must be Individual.");
        }

        ValidateCustomerStatus(customerStatusId);

        DateTimeOffset utcStatusEffectiveFrom =
            ValidatePersistedTimestamp(
                statusEffectiveFrom,
                nameof(statusEffectiveFrom));

        DateTimeOffset utcCreatedAt =
            ValidatePersistedTimestamp(
                createdAt,
                nameof(createdAt));

        DateTimeOffset utcUpdatedAt =
            ValidatePersistedTimestamp(
                updatedAt,
                nameof(updatedAt));

        if (utcCreatedAt > utcStatusEffectiveFrom)
        {
            throw new ArgumentException(
                "Status effective timestamp cannot precede creation.",
                nameof(statusEffectiveFrom));
        }

        if (utcStatusEffectiveFrom > utcUpdatedAt)
        {
            throw new ArgumentException(
                "Updated timestamp cannot precede status effective timestamp.",
                nameof(updatedAt));
        }

        var individualCustomer =
            IndividualCustomer.Reconstitute(
                customerId,
                firstName,
                middleName,
                lastName,
                dateOfBirth,
                currentDate);

        return new Customer(
            customerId,
            canonicalCustomerNumber,
            customerTypeId,
            customerStatusId,
            individualCustomer,
            utcStatusEffectiveFrom,
            utcCreatedAt,
            utcUpdatedAt);
    }

    public CustomerLifecycleTransition Activate(
        CustomerLifecycleReviewEvidence reviewEvidence,
        CustomerLifecycleChangeContext changeContext)
    {
        CustomerLifecycleValidator.ValidateActivation(
            this,
            reviewEvidence,
            changeContext);

        return ApplyLifecycleChange(
            CustomerStatusConstants.ActiveId,
            changeContext);
    }

    public CustomerLifecycleTransition Deactivate(
        IReadOnlyCollection<CustomerLifecycleRelationship> relationships,
        CustomerLifecycleChangeContext changeContext)
    {
        CustomerLifecycleValidator.ValidateDeactivation(
            this,
            relationships,
            changeContext);

        return ApplyLifecycleChange(
            CustomerStatusConstants.InactiveId,
            changeContext);
    }

    public CustomerLifecycleTransition Reactivate(
        CustomerLifecycleReviewEvidence reviewEvidence,
        CustomerLifecycleChangeContext changeContext)
    {
        CustomerLifecycleValidator.ValidateReactivation(
            this,
            reviewEvidence,
            changeContext);

        return ApplyLifecycleChange(
            CustomerStatusConstants.ActiveId,
            changeContext);
    }

    public CustomerLifecycleTransition MarkDeceased(
        CustomerDeathConfirmation deathConfirmation,
        CustomerLifecycleChangeContext changeContext)
    {
        CustomerLifecycleValidator.ValidateDeceasedDesignation(
            this,
            deathConfirmation,
            changeContext);

        return ApplyLifecycleChange(
            CustomerStatusConstants.DeceasedId,
            changeContext);
    }

    private CustomerLifecycleTransition ApplyLifecycleChange(
        long newCustomerStatusId,
        CustomerLifecycleChangeContext changeContext)
    {
        var transition = new CustomerLifecycleTransition(
            CustomerId,
            CustomerStatusId,
            newCustomerStatusId,
            StatusEffectiveFrom,
            changeContext);

        CustomerStatusId = newCustomerStatusId;
        StatusEffectiveFrom = changeContext.EffectiveAt;
        UpdatedAt = changeContext.EffectiveAt;

        return transition;
    }

    private static void ValidateCustomerStatus(
        long customerStatusId)
    {
        if (customerStatusId != CustomerStatusConstants.PendingId &&
            customerStatusId != CustomerStatusConstants.ActiveId &&
            customerStatusId != CustomerStatusConstants.InactiveId &&
            customerStatusId != CustomerStatusConstants.DeceasedId)
        {
            throw new ArgumentOutOfRangeException(
                nameof(customerStatusId),
                "Customer status is not supported.");
        }
    }

    private static DateTimeOffset ValidatePersistedTimestamp(
        DateTimeOffset timestamp,
        string parameterName)
    {
        DateTimeOffset utcTimestamp =
            timestamp.ToUniversalTime();

        if (utcTimestamp == DateTimeOffset.MinValue)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                "Persisted timestamp must be valid.");
        }

        return utcTimestamp;
    }
}

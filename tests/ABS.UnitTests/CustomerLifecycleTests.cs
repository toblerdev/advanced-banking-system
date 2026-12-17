using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public class CustomerLifecycleTests
{
    [Theory]
    [InlineData(CustomerStatusConstants.PendingId,
        nameof(Customer.Activate),
        CustomerStatusConstants.ActiveId)]
    [InlineData(CustomerStatusConstants.PendingId,
        nameof(Customer.Deactivate), 0L)]
    [InlineData(CustomerStatusConstants.PendingId,
        nameof(Customer.Reactivate), 0L)]
    [InlineData(CustomerStatusConstants.PendingId,
        nameof(Customer.MarkDeceased), 0L)]

    [InlineData(CustomerStatusConstants.ActiveId,
        nameof(Customer.Activate), 0L)]
    [InlineData(CustomerStatusConstants.ActiveId,
        nameof(Customer.Deactivate),
        CustomerStatusConstants.InactiveId)]
    [InlineData(CustomerStatusConstants.ActiveId,
        nameof(Customer.Reactivate), 0L)]
    [InlineData(CustomerStatusConstants.ActiveId,
        nameof(Customer.MarkDeceased),
        CustomerStatusConstants.DeceasedId)]

    [InlineData(CustomerStatusConstants.InactiveId,
        nameof(Customer.Activate), 0L)]
    [InlineData(CustomerStatusConstants.InactiveId,
        nameof(Customer.Deactivate), 0L)]
    [InlineData(CustomerStatusConstants.InactiveId,
        nameof(Customer.Reactivate),
        CustomerStatusConstants.ActiveId)]
    [InlineData(CustomerStatusConstants.InactiveId,
        nameof(Customer.MarkDeceased),
        CustomerStatusConstants.DeceasedId)]

    [InlineData(CustomerStatusConstants.DeceasedId,
        nameof(Customer.Activate), 0L)]
    [InlineData(CustomerStatusConstants.DeceasedId,
        nameof(Customer.Deactivate), 0L)]
    [InlineData(CustomerStatusConstants.DeceasedId,
        nameof(Customer.Reactivate), 0L)]
    [InlineData(CustomerStatusConstants.DeceasedId,
        nameof(Customer.MarkDeceased), 0L)]
    public void LifecycleOperation_EnforcesApprovedTransitionMatrix(
        long initialStatusId,
        string operation,
        long expectedStatusId)
    {
        Customer customer =
            CustomerLifecycleTestData.CreateCustomer(
                customerStatusId: initialStatusId);

        var before =
            CustomerLifecycleTestData.CaptureState(customer);

        CustomerLifecycleChangeContext context =
            CustomerLifecycleTestData.CreateContext();

        if (expectedStatusId == 0L)
        {
            Assert.Throws<InvalidOperationException>(
                () => ExecuteOperation(
                    customer,
                    operation,
                    context));

            Assert.Equal(
                before,
                CustomerLifecycleTestData.CaptureState(customer));

            return;
        }

        CustomerLifecycleTransition result =
            ExecuteOperation(
                customer,
                operation,
                context);

        Assert.Equal(
            expectedStatusId,
            customer.CustomerStatusId);

        Assert.Equal(
            context.EffectiveAt,
            customer.StatusEffectiveFrom);

        Assert.Equal(
            context.EffectiveAt,
            customer.UpdatedAt);

        Assert.Equal(before.CustomerId, customer.CustomerId);
        Assert.Equal(before.CustomerNumber, customer.CustomerNumber);
        Assert.Equal(before.CustomerTypeId, customer.CustomerTypeId);
        Assert.Equal(before.CreatedAt, customer.CreatedAt);

        Assert.Same(
            before.IndividualCustomer,
            customer.IndividualCustomer);

        Assert.Equal(
            before.CustomerId,
            result.CustomerId);

        Assert.Equal(
            initialStatusId,
            result.PreviousCustomerStatusId);

        Assert.Equal(
            expectedStatusId,
            result.NewCustomerStatusId);

        Assert.Equal(
            before.StatusEffectiveFrom,
            result.PreviousStatusEffectiveFrom);

        Assert.Equal(context.EffectiveAt, result.EffectiveAt);
        Assert.Equal(context.ActorId, result.ActorId);
        Assert.Equal(context.ChangeReason, result.ChangeReason);

        Assert.Equal(
            expectedStatusId == CustomerStatusConstants.DeceasedId,
            result.RequiresManualReview);
    }

    [Theory]
    [InlineData(nameof(Customer.Activate))]
    [InlineData(nameof(Customer.Deactivate))]
    [InlineData(nameof(Customer.Reactivate))]
    [InlineData(nameof(Customer.MarkDeceased))]
    public void LifecycleOperation_RejectsUnpersistedCustomer(
        string operation)
    {
        Customer customer = Customer.CreateIndividual(
            customerNumber: "CUST-TEST",
            firstName: "Test",
            middleName: null,
            lastName: "Customer",
            dateOfBirth: new DateOnly(1985, 1, 1),
            currentDate: new DateOnly(2026, 12, 1),
            timestamp: CustomerLifecycleTestData.Timestamp);

        var before =
            CustomerLifecycleTestData.CaptureState(customer);

        Assert.Equal(
            CustomerConstants.UnassignedCustomerId,
            customer.CustomerId);

        var exception = Assert.Throws<InvalidOperationException>(
            () => ExecuteOperation(
                customer,
                operation,
                CustomerLifecycleTestData.CreateContext()));

        Assert.Equal(
            "Customer must have a persistent identity.",
            exception.Message);

        Assert.Equal(
            before,
            CustomerLifecycleTestData.CaptureState(customer));
    }

    [Fact]
    public void LifecycleOperations_SupportSequentialTransitions()
    {
        Customer customer =
            CustomerLifecycleTestData.CreateCustomer();

        DateTimeOffset initialTimestamp =
            customer.StatusEffectiveFrom;

        DateTimeOffset activationTimestamp =
            initialTimestamp.AddDays(1);

        DateTimeOffset deactivationTimestamp =
            initialTimestamp.AddDays(2);

        DateTimeOffset reactivationTimestamp =
            initialTimestamp.AddDays(3);

        DateTimeOffset deceasedTimestamp =
            initialTimestamp.AddDays(4);

        CustomerLifecycleTransition activation =
            customer.Activate(
                CustomerLifecycleTestData.CreateReviewEvidence(
                    reviewedAt: activationTimestamp),
                CustomerLifecycleTestData.CreateContext(
                    effectiveAt: activationTimestamp));

        CustomerLifecycleTransition deactivation =
            customer.Deactivate(
                Array.Empty<CustomerLifecycleRelationship>(),
                CustomerLifecycleTestData.CreateContext(
                    effectiveAt: deactivationTimestamp));

        CustomerLifecycleTransition reactivation =
            customer.Reactivate(
                CustomerLifecycleTestData.CreateReviewEvidence(
                    purpose:
                        CustomerLifecycleReviewPurpose.ReactivationApproved,
                    reviewedAt: reactivationTimestamp),
                CustomerLifecycleTestData.CreateContext(
                    effectiveAt: reactivationTimestamp));

        CustomerLifecycleTransition deceased =
            customer.MarkDeceased(
                CustomerLifecycleTestData.CreateDeathConfirmation(
                    confirmedAt: deceasedTimestamp),
                CustomerLifecycleTestData.CreateContext(
                    effectiveAt: deceasedTimestamp));

        Assert.Equal(
            CustomerStatusConstants.PendingId,
            activation.PreviousCustomerStatusId);

        Assert.Equal(
            CustomerStatusConstants.ActiveId,
            activation.NewCustomerStatusId);

        Assert.Equal(
            CustomerStatusConstants.ActiveId,
            deactivation.PreviousCustomerStatusId);

        Assert.Equal(
            CustomerStatusConstants.InactiveId,
            deactivation.NewCustomerStatusId);

        Assert.Equal(
            CustomerStatusConstants.InactiveId,
            reactivation.PreviousCustomerStatusId);

        Assert.Equal(
            CustomerStatusConstants.ActiveId,
            reactivation.NewCustomerStatusId);

        Assert.Equal(
            CustomerStatusConstants.ActiveId,
            deceased.PreviousCustomerStatusId);

        Assert.Equal(
            CustomerStatusConstants.DeceasedId,
            deceased.NewCustomerStatusId);

        Assert.Equal(
            initialTimestamp,
            activation.PreviousStatusEffectiveFrom);

        Assert.Equal(
            activation.EffectiveAt,
            deactivation.PreviousStatusEffectiveFrom);

        Assert.Equal(
            deactivation.EffectiveAt,
            reactivation.PreviousStatusEffectiveFrom);

        Assert.Equal(
            reactivation.EffectiveAt,
            deceased.PreviousStatusEffectiveFrom);

        Assert.False(activation.RequiresManualReview);
        Assert.False(deactivation.RequiresManualReview);
        Assert.False(reactivation.RequiresManualReview);
        Assert.True(deceased.RequiresManualReview);

        Assert.Equal(
            CustomerStatusConstants.DeceasedId,
            customer.CustomerStatusId);

        Assert.Equal(
            deceasedTimestamp,
            customer.StatusEffectiveFrom);

        Assert.Equal(
            deceasedTimestamp,
            customer.UpdatedAt);

        Assert.Equal(
            initialTimestamp,
            customer.CreatedAt);
    }

    private static CustomerLifecycleTransition ExecuteOperation(
        Customer customer,
        string operation,
        CustomerLifecycleChangeContext context)
    {
        return operation switch
        {
            nameof(Customer.Activate) =>
                customer.Activate(
                    CustomerLifecycleTestData.CreateReviewEvidence(),
                    context),

            nameof(Customer.Deactivate) =>
                customer.Deactivate(
                    Array.Empty<CustomerLifecycleRelationship>(),
                    context),

            nameof(Customer.Reactivate) =>
                customer.Reactivate(
                    CustomerLifecycleTestData.CreateReviewEvidence(
                        purpose: CustomerLifecycleReviewPurpose
                            .ReactivationApproved),
                    context),

            nameof(Customer.MarkDeceased) =>
                customer.MarkDeceased(
                    CustomerLifecycleTestData.CreateDeathConfirmation(),
                    context),

            _ => throw new ArgumentOutOfRangeException(
                nameof(operation))
        };
    }
}

internal static class CustomerLifecycleTestData
{
    internal const long CustomerId = 4201L;

    internal const long ActorId = 9001L;

    internal const string ChangeReason =
        "Synthetic lifecycle change";

    internal static readonly DateTimeOffset Timestamp =
        new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    internal static readonly DateTimeOffset EffectiveAt =
        Timestamp.AddDays(1);

    internal static Customer CreateCustomer(
        long customerStatusId = CustomerStatusConstants.PendingId,
        long customerId = CustomerId,
        DateTimeOffset? statusEffectiveFrom = null,
        DateTimeOffset? createdAt = null,
        DateTimeOffset? updatedAt = null)
    {
        DateTimeOffset creationTimestamp =
            createdAt ?? Timestamp;

        DateTimeOffset statusTimestamp =
            statusEffectiveFrom ?? creationTimestamp;

        return Customer.ReconstituteIndividual(
            customerId: customerId,
            customerNumber: "CUST-4201",
            customerTypeId: CustomerTypeConstants.IndividualId,
            customerStatusId: customerStatusId,
            firstName: "Test",
            middleName: null,
            lastName: "Customer",
            dateOfBirth: new DateOnly(1985, 1, 1),
            currentDate: new DateOnly(2026, 12, 1),
            statusEffectiveFrom: statusTimestamp,
            createdAt: creationTimestamp,
            updatedAt: updatedAt ?? statusTimestamp);
    }

    internal static CustomerLifecycleReviewEvidence CreateReviewEvidence(
        CustomerLifecycleReviewPurpose purpose =
            CustomerLifecycleReviewPurpose.OnboardingCompleted,
        long customerId = CustomerId,
        DateTimeOffset? reviewedAt = null)
    {
        return new CustomerLifecycleReviewEvidence(
            customerId,
            purpose,
            reviewedAt ?? Timestamp);
    }

    internal static CustomerDeathConfirmation CreateDeathConfirmation(
        long customerId = CustomerId,
        DateTimeOffset? confirmedAt = null)
    {
        return new CustomerDeathConfirmation(
            customerId,
            confirmedAt ?? Timestamp);
    }

    internal static CustomerLifecycleChangeContext CreateContext(
        DateTimeOffset? effectiveAt = null,
        long actorId = ActorId,
        string changeReason = ChangeReason)
    {
        return new CustomerLifecycleChangeContext(
            actorId,
            changeReason,
            effectiveAt ?? EffectiveAt);
    }

    internal static (
        long CustomerId,
        string CustomerNumber,
        long CustomerTypeId,
        long CustomerStatusId,
        DateTimeOffset StatusEffectiveFrom,
        DateTimeOffset CreatedAt,
        DateTimeOffset UpdatedAt,
        IndividualCustomer IndividualCustomer)
        CaptureState(Customer customer)
    {
        return (
            customer.CustomerId,
            customer.CustomerNumber,
            customer.CustomerTypeId,
            customer.CustomerStatusId,
            customer.StatusEffectiveFrom,
            customer.CreatedAt,
            customer.UpdatedAt,
            customer.IndividualCustomer);
    }
}

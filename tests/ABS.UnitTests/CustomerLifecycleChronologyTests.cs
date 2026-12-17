using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public class CustomerLifecycleChronologyTests
{
    private static readonly string[] Operations =
    [
        nameof(Customer.Activate),
        nameof(Customer.Deactivate),
        nameof(Customer.Reactivate),
        nameof(Customer.MarkDeceased)
    ];

    public static TheoryData<string, string> RejectedChronologyCases
    {
        get
        {
            var cases = new TheoryData<string, string>();

            string[] chronologyCases =
            [
                "before-creation",
                "before-status-effective",
                "equal-status-effective",
                "equal-status-different-offset",
                "before-last-update"
            ];

            foreach (string operation in Operations)
            {
                foreach (string chronologyCase in chronologyCases)
                {
                    cases.Add(operation, chronologyCase);
                }
            }

            return cases;
        }
    }

    public static TheoryData<string, string> AcceptedChronologyCases
    {
        get
        {
            var cases = new TheoryData<string, string>();

            string[] chronologyCases =
            [
                "first-tick-after-status",
                "equal-last-update",
                "equal-last-update-different-offset",
                "first-tick-after-last-update",
                "maximum-timestamp"
            ];

            foreach (string operation in Operations)
            {
                foreach (string chronologyCase in chronologyCases)
                {
                    cases.Add(operation, chronologyCase);
                }
            }

            return cases;
        }
    }

    [Theory]
    [MemberData(nameof(RejectedChronologyCases))]
    public void LifecycleOperation_RejectsInvalidEffectiveChronology(
        string operation,
        string chronologyCase)
    {
        DateTimeOffset createdAt =
            CustomerLifecycleTestData.Timestamp;

        DateTimeOffset statusEffectiveFrom =
            createdAt.AddHours(2);

        DateTimeOffset updatedAt =
            createdAt.AddHours(4);

        Customer customer =
            CustomerLifecycleTestData.CreateCustomer(
                customerStatusId: GetInitialStatus(operation),
                createdAt: createdAt,
                statusEffectiveFrom: statusEffectiveFrom,
                updatedAt: updatedAt);

        DateTimeOffset effectiveAt = chronologyCase switch
        {
            "before-creation" =>
                createdAt.AddTicks(-1),

            "before-status-effective" =>
                statusEffectiveFrom.AddTicks(-1),

            "equal-status-effective" =>
                statusEffectiveFrom,

            "equal-status-different-offset" =>
                statusEffectiveFrom.ToOffset(
                    TimeSpan.FromHours(8)),

            "before-last-update" =>
                updatedAt.AddTicks(-1),

            _ => throw new ArgumentOutOfRangeException(
                nameof(chronologyCase))
        };

        var context =
            CustomerLifecycleTestData.CreateContext(
                effectiveAt: effectiveAt);

        var before =
            CustomerLifecycleTestData.CaptureState(customer);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => ExecuteOperation(
                customer,
                operation,
                context));

        Assert.Equal(
            "changeContext",
            exception.ParamName);

        Assert.Equal(
            before,
            CustomerLifecycleTestData.CaptureState(customer));
    }

    [Theory]
    [MemberData(nameof(AcceptedChronologyCases))]
    public void LifecycleOperation_AcceptsValidEffectiveChronology(
        string operation,
        string chronologyCase)
    {
        DateTimeOffset createdAt =
            CustomerLifecycleTestData.Timestamp;

        DateTimeOffset statusEffectiveFrom =
            createdAt.AddHours(2);

        DateTimeOffset updatedAt =
            chronologyCase == "first-tick-after-status"
                ? statusEffectiveFrom
                : createdAt.AddHours(4);

        Customer customer =
            CustomerLifecycleTestData.CreateCustomer(
                customerStatusId: GetInitialStatus(operation),
                createdAt: createdAt,
                statusEffectiveFrom: statusEffectiveFrom,
                updatedAt: updatedAt);

        DateTimeOffset effectiveAt = chronologyCase switch
        {
            "first-tick-after-status" =>
                statusEffectiveFrom.AddTicks(1),

            "equal-last-update" =>
                updatedAt,

            "equal-last-update-different-offset" =>
                updatedAt.ToOffset(
                    TimeSpan.FromHours(-5)),

            "first-tick-after-last-update" =>
                updatedAt.AddTicks(1),

            "maximum-timestamp" =>
                DateTimeOffset.MaxValue,

            _ => throw new ArgumentOutOfRangeException(
                nameof(chronologyCase))
        };

        var context =
            CustomerLifecycleTestData.CreateContext(
                effectiveAt: effectiveAt);

        var before =
            CustomerLifecycleTestData.CaptureState(customer);

        CustomerLifecycleTransition transition =
            ExecuteOperation(
                customer,
                operation,
                context);

        Assert.Equal(
            before.CustomerStatusId,
            transition.PreviousCustomerStatusId);

        Assert.Equal(
            before.StatusEffectiveFrom,
            transition.PreviousStatusEffectiveFrom);

        Assert.Equal(
            GetExpectedStatus(operation),
            transition.NewCustomerStatusId);

        Assert.Equal(
            GetExpectedStatus(operation),
            customer.CustomerStatusId);

        Assert.Equal(
            effectiveAt.ToUniversalTime(),
            transition.EffectiveAt);

        Assert.Equal(
            transition.EffectiveAt,
            customer.StatusEffectiveFrom);

        Assert.Equal(
            transition.EffectiveAt,
            customer.UpdatedAt);

        Assert.Equal(
            TimeSpan.Zero,
            transition.EffectiveAt.Offset);

        Assert.Equal(
            TimeSpan.Zero,
            customer.StatusEffectiveFrom.Offset);

        Assert.Equal(
            TimeSpan.Zero,
            customer.UpdatedAt.Offset);

        Assert.Equal(
            before.CreatedAt,
            customer.CreatedAt);

        Assert.Equal(
            before.CustomerId,
            customer.CustomerId);

        Assert.Same(
            before.IndividualCustomer,
            customer.IndividualCustomer);
    }

    [Fact]
    public void LifecycleOperation_RejectsReuseOfPreviousTransitionTimestamp()
    {
        Customer customer =
            CustomerLifecycleTestData.CreateCustomer();

        DateTimeOffset effectiveAt =
            CustomerLifecycleTestData.EffectiveAt;

        CustomerLifecycleTransition activation =
            customer.Activate(
                CustomerLifecycleTestData.CreateReviewEvidence(),
                CustomerLifecycleTestData.CreateContext(
                    effectiveAt: effectiveAt));

        var before =
            CustomerLifecycleTestData.CaptureState(customer);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => customer.Deactivate(
                Array.Empty<CustomerLifecycleRelationship>(),
                CustomerLifecycleTestData.CreateContext(
                    effectiveAt:
                        effectiveAt.ToOffset(
                            TimeSpan.FromHours(8)))));

        Assert.Equal(
            "changeContext",
            exception.ParamName);

        Assert.Equal(
            before,
            CustomerLifecycleTestData.CaptureState(customer));

        CustomerLifecycleTransition deactivation =
            customer.Deactivate(
                Array.Empty<CustomerLifecycleRelationship>(),
                CustomerLifecycleTestData.CreateContext(
                    effectiveAt: effectiveAt.AddTicks(1)));

        Assert.Equal(
            activation.EffectiveAt,
            deactivation.PreviousStatusEffectiveFrom);

        Assert.Equal(
            effectiveAt.AddTicks(1),
            deactivation.EffectiveAt);

        Assert.Equal(
            CustomerStatusConstants.InactiveId,
            customer.CustomerStatusId);
    }

    private static long GetInitialStatus(
        string operation)
    {
        return operation switch
        {
            nameof(Customer.Activate) =>
                CustomerStatusConstants.PendingId,

            nameof(Customer.Deactivate) =>
                CustomerStatusConstants.ActiveId,

            nameof(Customer.Reactivate) =>
                CustomerStatusConstants.InactiveId,

            nameof(Customer.MarkDeceased) =>
                CustomerStatusConstants.ActiveId,

            _ => throw new ArgumentOutOfRangeException(
                nameof(operation))
        };
    }

    private static long GetExpectedStatus(
        string operation)
    {
        return operation switch
        {
            nameof(Customer.Activate) =>
                CustomerStatusConstants.ActiveId,

            nameof(Customer.Deactivate) =>
                CustomerStatusConstants.InactiveId,

            nameof(Customer.Reactivate) =>
                CustomerStatusConstants.ActiveId,

            nameof(Customer.MarkDeceased) =>
                CustomerStatusConstants.DeceasedId,

            _ => throw new ArgumentOutOfRangeException(
                nameof(operation))
        };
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
                    CustomerLifecycleTestData.CreateReviewEvidence(
                        reviewedAt: customer.StatusEffectiveFrom),
                    context),

            nameof(Customer.Deactivate) =>
                customer.Deactivate(
                    Array.Empty<CustomerLifecycleRelationship>(),
                    context),

            nameof(Customer.Reactivate) =>
                customer.Reactivate(
                    CustomerLifecycleTestData.CreateReviewEvidence(
                        purpose: CustomerLifecycleReviewPurpose
                            .ReactivationApproved,
                        reviewedAt: customer.StatusEffectiveFrom),
                    context),

            nameof(Customer.MarkDeceased) =>
                customer.MarkDeceased(
                    CustomerLifecycleTestData.CreateDeathConfirmation(
                        confirmedAt: customer.CreatedAt),
                    context),

            _ => throw new ArgumentOutOfRangeException(
                nameof(operation))
        };
    }
}

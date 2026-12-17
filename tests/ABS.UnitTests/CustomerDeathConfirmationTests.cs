using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public class CustomerDeathConfirmationTests
{
    [Theory]
    [InlineData(1L)]
    [InlineData(long.MaxValue)]
    public void Constructor_AcceptsPositiveCustomerId(
        long customerId)
    {
        var confirmation =
            CustomerLifecycleTestData.CreateDeathConfirmation(
                customerId: customerId);

        Assert.Equal(
            customerId,
            confirmation.CustomerId);

        Assert.Equal(
            CustomerLifecycleTestData.Timestamp,
            confirmation.ConfirmedAt);
    }

    [Theory]
    [InlineData(-5)]
    [InlineData(0)]
    [InlineData(8)]
    public void Constructor_NormalizesConfirmationTimestampToUtc(
        int offsetHours)
    {
        DateTimeOffset confirmedAt =
            CustomerLifecycleTestData.Timestamp.ToOffset(
                TimeSpan.FromHours(offsetHours));

        var confirmation =
            CustomerLifecycleTestData.CreateDeathConfirmation(
                confirmedAt: confirmedAt);

        Assert.Equal(
            CustomerLifecycleTestData.Timestamp,
            confirmation.ConfirmedAt);

        Assert.Equal(
            TimeSpan.Zero,
            confirmation.ConfirmedAt.Offset);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(long.MinValue)]
    public void Constructor_RejectsInvalidCustomerIdentity(
        long customerId)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => CustomerLifecycleTestData.CreateDeathConfirmation(
                customerId: customerId));

        Assert.Equal("customerId", exception.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(8)]
    public void Constructor_RejectsMinimumConfirmationTimestamp(
        int offsetHours)
    {
        DateTimeOffset confirmedAt =
            DateTimeOffset.MinValue.ToOffset(
                TimeSpan.FromHours(offsetHours));

        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => CustomerLifecycleTestData.CreateDeathConfirmation(
                confirmedAt: confirmedAt));

        Assert.Equal("confirmedAt", exception.ParamName);
    }

    [Theory]
    [InlineData(CustomerStatusConstants.ActiveId)]
    [InlineData(CustomerStatusConstants.InactiveId)]
    public void MarkDeceased_RejectsMissingConfirmation(
        long customerStatusId)
    {
        Customer customer =
            CustomerLifecycleTestData.CreateCustomer(
                customerStatusId: customerStatusId);

        var before =
            CustomerLifecycleTestData.CaptureState(customer);

        var exception = Assert.Throws<ArgumentNullException>(
            () => customer.MarkDeceased(
                null!,
                CustomerLifecycleTestData.CreateContext()));

        Assert.Equal("deathConfirmation", exception.ParamName);

        Assert.Equal(
            before,
            CustomerLifecycleTestData.CaptureState(customer));
    }

    [Theory]
    [InlineData(CustomerStatusConstants.ActiveId)]
    [InlineData(CustomerStatusConstants.InactiveId)]
    public void MarkDeceased_RejectsConfirmationForAnotherCustomer(
        long customerStatusId)
    {
        Customer customer =
            CustomerLifecycleTestData.CreateCustomer(
                customerStatusId: customerStatusId);

        var before =
            CustomerLifecycleTestData.CaptureState(customer);

        var confirmation =
            CustomerLifecycleTestData.CreateDeathConfirmation(
                customerId: customer.CustomerId + 1L);

        var exception = Assert.Throws<ArgumentException>(
            () => customer.MarkDeceased(
                confirmation,
                CustomerLifecycleTestData.CreateContext()));

        Assert.Equal("deathConfirmation", exception.ParamName);

        Assert.Equal(
            before,
            CustomerLifecycleTestData.CaptureState(customer));
    }

    [Theory]
    [InlineData(CustomerStatusConstants.ActiveId, false)]
    [InlineData(CustomerStatusConstants.ActiveId, true)]
    [InlineData(CustomerStatusConstants.InactiveId, false)]
    [InlineData(CustomerStatusConstants.InactiveId, true)]
    public void MarkDeceased_RejectsInvalidConfirmationChronology(
        long customerStatusId,
        bool afterEffectiveTimestamp)
    {
        Customer customer =
            CustomerLifecycleTestData.CreateCustomer(
                customerStatusId: customerStatusId);

        var before =
            CustomerLifecycleTestData.CaptureState(customer);

        DateTimeOffset confirmedAt =
            afterEffectiveTimestamp
                ? CustomerLifecycleTestData.EffectiveAt.AddTicks(1)
                : customer.CreatedAt.AddTicks(-1);

        var confirmation =
            CustomerLifecycleTestData.CreateDeathConfirmation(
                confirmedAt: confirmedAt);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => customer.MarkDeceased(
                confirmation,
                CustomerLifecycleTestData.CreateContext()));

        Assert.Equal("deathConfirmation", exception.ParamName);

        Assert.Equal(
            before,
            CustomerLifecycleTestData.CaptureState(customer));
    }

    [Theory]
    [InlineData(CustomerStatusConstants.ActiveId, false)]
    [InlineData(CustomerStatusConstants.ActiveId, true)]
    [InlineData(CustomerStatusConstants.InactiveId, false)]
    [InlineData(CustomerStatusConstants.InactiveId, true)]
    public void MarkDeceased_AcceptsInclusiveConfirmationBoundaries(
        long customerStatusId,
        bool atEffectiveTimestamp)
    {
        Customer customer =
            CustomerLifecycleTestData.CreateCustomer(
                customerStatusId: customerStatusId);

        DateTimeOffset confirmedAt =
            atEffectiveTimestamp
                ? CustomerLifecycleTestData.EffectiveAt
                : customer.CreatedAt;

        CustomerLifecycleTransition transition =
            customer.MarkDeceased(
                CustomerLifecycleTestData.CreateDeathConfirmation(
                    confirmedAt: confirmedAt),
                CustomerLifecycleTestData.CreateContext());

        Assert.Equal(
            customerStatusId,
            transition.PreviousCustomerStatusId);

        Assert.Equal(
            CustomerStatusConstants.DeceasedId,
            transition.NewCustomerStatusId);

        Assert.Equal(
            CustomerStatusConstants.DeceasedId,
            customer.CustomerStatusId);

        Assert.True(transition.RequiresManualReview);
    }

    [Theory]
    [InlineData(CustomerStatusConstants.ActiveId)]
    [InlineData(CustomerStatusConstants.InactiveId)]
    public void MarkDeceased_AcceptsConfirmationBeforeCurrentStatus(
        long customerStatusId)
    {
        DateTimeOffset timestamp =
            CustomerLifecycleTestData.Timestamp;

        Customer customer =
            CustomerLifecycleTestData.CreateCustomer(
                customerStatusId: customerStatusId,
                statusEffectiveFrom: timestamp.AddHours(1));

        CustomerLifecycleTransition transition =
            customer.MarkDeceased(
                CustomerLifecycleTestData.CreateDeathConfirmation(
                    confirmedAt: timestamp),
                CustomerLifecycleTestData.CreateContext());

        Assert.Equal(
            timestamp.AddHours(1),
            transition.PreviousStatusEffectiveFrom);

        Assert.Equal(
            CustomerStatusConstants.DeceasedId,
            transition.NewCustomerStatusId);

        Assert.True(transition.RequiresManualReview);
    }

    [Theory]
    [InlineData(CustomerStatusConstants.ActiveId,
        AccountStatusConstants.PendingId)]
    [InlineData(CustomerStatusConstants.ActiveId,
        AccountStatusConstants.OpenId)]
    [InlineData(CustomerStatusConstants.ActiveId,
        AccountStatusConstants.DormantId)]
    [InlineData(CustomerStatusConstants.InactiveId,
        AccountStatusConstants.PendingId)]
    [InlineData(CustomerStatusConstants.InactiveId,
        AccountStatusConstants.OpenId)]
    [InlineData(CustomerStatusConstants.InactiveId,
        AccountStatusConstants.DormantId)]
    public void MarkDeceased_PreservesExistingOwnershipRelationships(
        long customerStatusId,
        long accountStatusId)
    {
        DateTimeOffset timestamp =
            CustomerLifecycleTestData.Timestamp;

        Customer customer =
            CustomerLifecycleTestData.CreateCustomer(
                customerStatusId: customerStatusId);

        AccountStatus accountStatus = accountStatusId switch
        {
            AccountStatusConstants.PendingId =>
                AccountStatus.Pending,

            AccountStatusConstants.OpenId =>
                AccountStatus.Open,

            AccountStatusConstants.DormantId =>
                AccountStatus.Dormant,

            _ => throw new ArgumentOutOfRangeException(
                nameof(accountStatusId))
        };

        AccountProduct product =
            ProductConfigurationTestData.CreateProduct(
                effectiveFrom: timestamp);

        BankAccount account = BankAccount.Reconstitute(
            accountId: 8101L,
            accountNumber: "00008101",
            product: product,
            status: accountStatus,
            balance:
                accountStatusId == AccountStatusConstants.PendingId
                    ? 0m
                    : 500m,
            statusEffectiveFrom: timestamp,
            productEffectiveFrom: timestamp,
            createdAt: timestamp,
            updatedAt: timestamp);

        RelationshipRole role =
            CustomerAccountTestData.CreateRole(
                isPrimaryOwner: true,
                timestamp: timestamp);

        CustomerAccount relationship =
            CustomerAccount.Reconstitute(
                customerId: customer.CustomerId,
                accountId: account.AccountId,
                relationshipRoleId: role.RelationshipRoleId,
                effectiveFrom: timestamp);

        var accountBefore = (
            account.AccountId,
            account.AccountNumber,
            account.Product,
            account.Status,
            account.Balance,
            account.StatusEffectiveFrom,
            account.ProductEffectiveFrom,
            account.CreatedAt,
            account.UpdatedAt);

        var relationshipBefore = (
            relationship.CustomerId,
            relationship.AccountId,
            relationship.RelationshipRoleId,
            relationship.EffectiveFrom);

        var roleBefore = (
            role.RelationshipRoleId,
            role.IsPrimaryOwner,
            role.IsAssignable,
            role.EffectiveFrom,
            role.UpdatedAt);

        CustomerLifecycleTransition transition =
            customer.MarkDeceased(
                CustomerLifecycleTestData.CreateDeathConfirmation(),
                CustomerLifecycleTestData.CreateContext());

        Assert.Equal(
            CustomerStatusConstants.DeceasedId,
            customer.CustomerStatusId);

        Assert.True(
            transition.RequiresManualReview);

        Assert.Equal(
            accountBefore,
            (
                account.AccountId,
                account.AccountNumber,
                account.Product,
                account.Status,
                account.Balance,
                account.StatusEffectiveFrom,
                account.ProductEffectiveFrom,
                account.CreatedAt,
                account.UpdatedAt));

        Assert.Equal(
            relationshipBefore,
            (
                relationship.CustomerId,
                relationship.AccountId,
                relationship.RelationshipRoleId,
                relationship.EffectiveFrom));

        Assert.Equal(
            roleBefore,
            (
                role.RelationshipRoleId,
                role.IsPrimaryOwner,
                role.IsAssignable,
                role.EffectiveFrom,
                role.UpdatedAt));
    }

    [Fact]
    public void MarkDeceased_RejectsRepeatedDesignation()
    {
        Customer customer =
            CustomerLifecycleTestData.CreateCustomer(
                customerStatusId:
                    CustomerStatusConstants.ActiveId);

        CustomerLifecycleTransition firstTransition =
            customer.MarkDeceased(
                CustomerLifecycleTestData.CreateDeathConfirmation(),
                CustomerLifecycleTestData.CreateContext());

        var before =
            CustomerLifecycleTestData.CaptureState(customer);

        Assert.Throws<InvalidOperationException>(
            () => customer.MarkDeceased(
                CustomerLifecycleTestData.CreateDeathConfirmation(),
                CustomerLifecycleTestData.CreateContext(
                    effectiveAt:
                        CustomerLifecycleTestData.EffectiveAt.AddDays(1))));

        Assert.Equal(
            before,
            CustomerLifecycleTestData.CaptureState(customer));

        Assert.True(
            firstTransition.RequiresManualReview);
    }
}

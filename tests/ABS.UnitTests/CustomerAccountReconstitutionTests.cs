using ABS.Domain.Entities;
using Xunit;

namespace ABS.UnitTests;

public sealed class CustomerAccountReconstitutionTests
{
    [Fact]
    public void Reconstitute_PreservesPersistedValues()
    {
        DateTimeOffset effectiveFrom =
            CustomerAccountTestData.Timestamp.AddDays(1);

        CustomerAccount relationship =
            CustomerAccount.Reconstitute(
                CustomerAccountTestData.CustomerId,
                CustomerAccountTestData.AccountId,
                CustomerAccountTestData.RelationshipRoleId,
                effectiveFrom);

        Assert.Equal(
            CustomerAccountTestData.CustomerId,
            relationship.CustomerId);

        Assert.Equal(
            CustomerAccountTestData.AccountId,
            relationship.AccountId);

        Assert.Equal(
            CustomerAccountTestData.RelationshipRoleId,
            relationship.RelationshipRoleId);

        Assert.Equal(
            effectiveFrom,
            relationship.EffectiveFrom);

        Assert.Equal(
            TimeSpan.Zero,
            relationship.EffectiveFrom.Offset);
    }

    [Fact]
    public void Reconstitute_SupportsFullInt64Identifiers()
    {
        CustomerAccount relationship =
            CustomerAccount.Reconstitute(
                long.MaxValue,
                long.MaxValue - 1,
                long.MaxValue - 2,
                CustomerAccountTestData.Timestamp);

        Assert.Equal(
            long.MaxValue,
            relationship.CustomerId);

        Assert.Equal(
            long.MaxValue - 1,
            relationship.AccountId);

        Assert.Equal(
            long.MaxValue - 2,
            relationship.RelationshipRoleId);
    }

    [Fact]
    public void Reconstitute_AcceptsMinimumValidBoundaryValues()
    {
        DateTimeOffset effectiveFrom =
            DateTimeOffset.MinValue.AddTicks(1);

        CustomerAccount relationship =
            CustomerAccount.Reconstitute(
                1L,
                1L,
                1L,
                effectiveFrom);

        Assert.Equal(
            1L,
            relationship.CustomerId);

        Assert.Equal(
            1L,
            relationship.AccountId);

        Assert.Equal(
            1L,
            relationship.RelationshipRoleId);

        Assert.Equal(
            effectiveFrom,
            relationship.EffectiveFrom);

        Assert.Equal(
            TimeSpan.Zero,
            relationship.EffectiveFrom.Offset);
    }

    [Theory]
    [InlineData(1900)]
    [InlineData(2100)]
    public void Reconstitute_DoesNotApplySystemClockRestrictions(
        int year)
    {
        DateTimeOffset effectiveFrom =
            new DateTimeOffset(
                year, 1, 1, 12, 0, 0,
                TimeSpan.Zero);

        CustomerAccount relationship =
            CustomerAccount.Reconstitute(
                CustomerAccountTestData.CustomerId,
                CustomerAccountTestData.AccountId,
                CustomerAccountTestData.RelationshipRoleId,
                effectiveFrom);

        Assert.Equal(
            effectiveFrom,
            relationship.EffectiveFrom);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    public void Reconstitute_DoesNotApplyCurrentRoleEligibility(
        bool isAssignable,
        bool isPrimaryBorrower,
        bool isCoBorrower)
    {
        Customer customer =
            CustomerAccountTestData.CreateCustomer();

        BankAccount account =
            CustomerAccountTestData.CreateAccount();

        RelationshipRole role =
            CustomerAccountTestData.CreateRole(
                isPrimaryOwner:
                    !isPrimaryBorrower && !isCoBorrower,
                isPrimaryBorrower: isPrimaryBorrower,
                isCoBorrower: isCoBorrower,
                isAssignable: isAssignable);

        DateTimeOffset effectiveFrom =
            CustomerAccountTestData.Timestamp;

        Assert.Throws<ArgumentException>(
            () => CustomerAccount.Create(
                customer,
                account,
                role,
                effectiveFrom));

        CustomerAccount relationship =
            CustomerAccount.Reconstitute(
                customer.CustomerId,
                account.AccountId,
                role.RelationshipRoleId,
                effectiveFrom);

        Assert.Equal(
            role.RelationshipRoleId,
            relationship.RelationshipRoleId);

        Assert.Equal(
            effectiveFrom,
            relationship.EffectiveFrom);
    }

    [Fact]
    public void Reconstitute_DoesNotEvaluateReferenceChronology()
    {
        DateTimeOffset effectiveFrom =
            CustomerAccountTestData.Timestamp;

        DateTimeOffset later =
            effectiveFrom.AddDays(1);

        Customer customer =
            CustomerAccountTestData.CreateCustomer(
                timestamp: later);

        BankAccount account =
            CustomerAccountTestData.CreateAccount(
                timestamp: later);

        RelationshipRole role =
            CustomerAccountTestData.CreateRole(
                timestamp: later);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => CustomerAccount.Create(
                customer,
                account,
                role,
                effectiveFrom));

        CustomerAccount relationship =
            CustomerAccount.Reconstitute(
                customer.CustomerId,
                account.AccountId,
                role.RelationshipRoleId,
                effectiveFrom);

        Assert.Equal(
            effectiveFrom,
            relationship.EffectiveFrom);
    }

    [Theory]
    [InlineData("customerId", 0L)]
    [InlineData("customerId", -1L)]
    [InlineData("customerId", long.MinValue)]
    [InlineData("accountId", 0L)]
    [InlineData("accountId", -1L)]
    [InlineData("accountId", long.MinValue)]
    [InlineData("relationshipRoleId", 0L)]
    [InlineData("relationshipRoleId", -1L)]
    [InlineData("relationshipRoleId", long.MinValue)]
    public void Reconstitute_RejectsNonPositiveIdentifier(
        string parameterName,
        long invalidIdentifier)
    {
        long customerId =
            parameterName == "customerId"
                ? invalidIdentifier
                : CustomerAccountTestData.CustomerId;

        long accountId =
            parameterName == "accountId"
                ? invalidIdentifier
                : CustomerAccountTestData.AccountId;

        long relationshipRoleId =
            parameterName == "relationshipRoleId"
                ? invalidIdentifier
                : CustomerAccountTestData.RelationshipRoleId;

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => CustomerAccount.Reconstitute(
                    customerId,
                    accountId,
                    relationshipRoleId,
                    CustomerAccountTestData.Timestamp));

        Assert.Equal(
            parameterName,
            exception.ParamName);
    }

    [Fact]
    public void Reconstitute_RejectsDefaultEffectiveFrom()
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => CustomerAccount.Reconstitute(
                    CustomerAccountTestData.CustomerId,
                    CustomerAccountTestData.AccountId,
                    CustomerAccountTestData.RelationshipRoleId,
                    default));

        Assert.Equal(
            "effectiveFrom",
            exception.ParamName);
    }

    [Theory]
    [InlineData(60)]
    [InlineData(-60)]
    [InlineData(330)]
    [InlineData(480)]
    public void Reconstitute_RejectsNonUtcEffectiveFrom(
        int offsetMinutes)
    {
        DateTimeOffset effectiveFrom =
            CustomerAccountTestData.Timestamp
                .ToOffset(
                    TimeSpan.FromMinutes(offsetMinutes));

        var exception =
            Assert.Throws<ArgumentException>(
                () => CustomerAccount.Reconstitute(
                    CustomerAccountTestData.CustomerId,
                    CustomerAccountTestData.AccountId,
                    CustomerAccountTestData.RelationshipRoleId,
                    effectiveFrom));

        Assert.Equal(
            "effectiveFrom",
            exception.ParamName);
    }

    [Fact]
    public void Reconstitute_ProducesIndependentInstances()
    {
        CustomerAccount first =
            CustomerAccount.Reconstitute(
                CustomerAccountTestData.CustomerId,
                CustomerAccountTestData.AccountId,
                CustomerAccountTestData.RelationshipRoleId,
                CustomerAccountTestData.Timestamp);

        CustomerAccount second =
            CustomerAccount.Reconstitute(
                CustomerAccountTestData.CustomerId,
                CustomerAccountTestData.AccountId,
                CustomerAccountTestData.RelationshipRoleId,
                CustomerAccountTestData.Timestamp);

        Assert.NotSame(first, second);

        Assert.Equal(
            first.CustomerId,
            second.CustomerId);

        Assert.Equal(
            first.AccountId,
            second.AccountId);

        Assert.Equal(
            first.RelationshipRoleId,
            second.RelationshipRoleId);

        Assert.Equal(
            first.EffectiveFrom,
            second.EffectiveFrom);
    }
}

using ABS.Domain.Constants;
using ABS.Domain.Entities;
using Xunit;

namespace ABS.UnitTests;

public sealed class CustomerAccountValidationTests
{
    [Theory]
    [InlineData("customer")]
    [InlineData("account")]
    [InlineData("relationshipRole")]
    public void Create_RejectsNullReferencedEntity(
        string parameterName)
    {
        Customer? customer =
            parameterName == "customer"
                ? null
                : CustomerAccountTestData.CreateCustomer();

        BankAccount? account =
            parameterName == "account"
                ? null
                : CustomerAccountTestData.CreateAccount();

        RelationshipRole? role =
            parameterName == "relationshipRole"
                ? null
                : CustomerAccountTestData.CreateRole();

        var exception =
            Assert.Throws<ArgumentNullException>(
                () => CustomerAccount.Create(
                    customer!,
                    account!,
                    role!,
                    CustomerAccountTestData.Timestamp));

        Assert.Equal(
            parameterName,
            exception.ParamName);
    }

    [Fact]
    public void Create_RejectsUnassignedCustomerId()
    {
        Customer customer =
            Customer.CreateIndividual(
                customerNumber: "NEW-CUST-001",
                firstName: "Test",
                middleName: null,
                lastName: "Customer",
                dateOfBirth: new DateOnly(1985, 1, 1),
                currentDate: new DateOnly(2026, 12, 1),
                timestamp: CustomerAccountTestData.Timestamp);

        Assert.Equal(
            CustomerConstants.UnassignedCustomerId,
            customer.CustomerId);

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => CustomerAccount.Create(
                    customer,
                    CustomerAccountTestData.CreateAccount(),
                    CustomerAccountTestData.CreateRole(),
                    CustomerAccountTestData.Timestamp));

        Assert.Equal(
            "customer",
            exception.ParamName);
    }

    [Fact]
    public void Create_RejectsUnassignedAccountId()
    {
        AccountProduct product =
            CustomerAccountTestData.CreateAccount().Product;

        BankAccount account =
            BankAccount.Create(
                "00008102",
                product,
                CustomerAccountTestData.Timestamp);

        Assert.Equal(
            BankAccountConstants.UnassignedAccountId,
            account.AccountId);

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => CustomerAccount.Create(
                    CustomerAccountTestData.CreateCustomer(),
                    account,
                    CustomerAccountTestData.CreateRole(),
                    CustomerAccountTestData.Timestamp));

        Assert.Equal(
            "account",
            exception.ParamName);
    }

    [Fact]
    public void Create_RejectsUnassignedRelationshipRoleId()
    {
        RelationshipRole role =
            RelationshipRole.Create(
                roleCode: "NEW-ROLE",
                description: "Unassigned test relationship role",
                timestamp: CustomerAccountTestData.Timestamp,
                isPrimaryOwner: true,
                isAssignable: true);

        Assert.Equal(
            RelationshipRoleConstants.UnassignedRelationshipRoleId,
            role.RelationshipRoleId);

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => CustomerAccount.Create(
                    CustomerAccountTestData.CreateCustomer(),
                    CustomerAccountTestData.CreateAccount(),
                    role,
                    CustomerAccountTestData.Timestamp));

        Assert.Equal(
            "relationshipRole",
            exception.ParamName);
    }

    [Fact]
    public void Create_RejectsDefaultEffectiveFrom()
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => CustomerAccount.Create(
                    CustomerAccountTestData.CreateCustomer(),
                    CustomerAccountTestData.CreateAccount(),
                    CustomerAccountTestData.CreateRole(),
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
    public void Create_RejectsNonUtcEffectiveFrom(
        int offsetMinutes)
    {
        DateTimeOffset effectiveFrom =
            CustomerAccountTestData.Timestamp
                .AddDays(1)
                .ToOffset(
                    TimeSpan.FromMinutes(offsetMinutes));

        var exception =
            Assert.Throws<ArgumentException>(
                () => CustomerAccount.Create(
                    CustomerAccountTestData.CreateCustomer(),
                    CustomerAccountTestData.CreateAccount(),
                    CustomerAccountTestData.CreateRole(),
                    effectiveFrom));

        Assert.Equal(
            "effectiveFrom",
            exception.ParamName);
    }

    [Fact]
    public void Create_RejectsNonAssignableRelationshipRole()
    {
        RelationshipRole role =
            CustomerAccountTestData.CreateRole(
                isAssignable: false);

        var exception =
            Assert.Throws<ArgumentException>(
                () => CustomerAccount.Create(
                    CustomerAccountTestData.CreateCustomer(),
                    CustomerAccountTestData.CreateAccount(),
                    role,
                    CustomerAccountTestData.Timestamp));

        Assert.Equal(
            "relationshipRole",
            exception.ParamName);
    }

    [Theory]
    [InlineData(AccountTypeConstants.CheckingId, true, false)]
    [InlineData(AccountTypeConstants.CheckingId, false, true)]
    [InlineData(AccountTypeConstants.SavingsId, true, false)]
    [InlineData(AccountTypeConstants.SavingsId, false, true)]
    public void Create_RejectsBorrowerRolesForDepositAccounts(
        long accountTypeId,
        bool isPrimaryBorrower,
        bool isCoBorrower)
    {
        BankAccount account =
            CustomerAccountTestData.CreateAccount(
                accountTypeId: accountTypeId);

        RelationshipRole role =
            CustomerAccountTestData.CreateRole(
                isPrimaryOwner: false,
                isJointOwner: false,
                isPrimaryBorrower: isPrimaryBorrower,
                isCoBorrower: isCoBorrower);

        var exception =
            Assert.Throws<ArgumentException>(
                () => CustomerAccount.Create(
                    CustomerAccountTestData.CreateCustomer(),
                    account,
                    role,
                    CustomerAccountTestData.Timestamp));

        Assert.Equal(
            "relationshipRole",
            exception.ParamName);
    }

    [Theory]
    [InlineData(0, "customer creation")]
    [InlineData(1, "account creation")]
    [InlineData(2, "role effective timestamp")]
    public void Create_RejectsEffectiveFromBeforeReferenceBoundary(
        int boundary,
        string expectedReason)
    {
        DateTimeOffset effectiveFrom =
            CustomerAccountTestData.Timestamp;

        DateTimeOffset later =
            effectiveFrom.AddTicks(1);

        Customer customer =
            CustomerAccountTestData.CreateCustomer(
                timestamp: boundary == 0
                    ? later
                    : effectiveFrom);

        BankAccount account =
            CustomerAccountTestData.CreateAccount(
                timestamp: boundary == 1
                    ? later
                    : effectiveFrom);

        RelationshipRole role =
            CustomerAccountTestData.CreateRole(
                timestamp: boundary == 2
                    ? later
                    : effectiveFrom);

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => CustomerAccount.Create(
                    customer,
                    account,
                    role,
                    effectiveFrom));

        Assert.Equal(
            "effectiveFrom",
            exception.ParamName);

        Assert.Contains(
            expectedReason,
            exception.Message);
    }
}

using ABS.Domain.Constants;
using ABS.Domain.Entities;
using Xunit;

namespace ABS.UnitTests;

public sealed class CustomerAccountTests
{
    [Fact]
    public void Create_PreservesPersistentIdentifiersAndEffectiveFrom()
    {
        Customer customer =
            CustomerAccountTestData.CreateCustomer();

        BankAccount account =
            CustomerAccountTestData.CreateAccount();

        RelationshipRole role =
            CustomerAccountTestData.CreateRole();

        DateTimeOffset effectiveFrom =
            CustomerAccountTestData.Timestamp.AddDays(1);

        CustomerAccount relationship =
            CustomerAccount.Create(
                customer,
                account,
                role,
                effectiveFrom);

        Assert.Equal(
            customer.CustomerId,
            relationship.CustomerId);

        Assert.Equal(
            account.AccountId,
            relationship.AccountId);

        Assert.Equal(
            role.RelationshipRoleId,
            relationship.RelationshipRoleId);

        Assert.Equal(
            effectiveFrom,
            relationship.EffectiveFrom);

        Assert.Equal(
            TimeSpan.Zero,
            relationship.EffectiveFrom.Offset);
    }

    [Theory]
    [InlineData(AccountTypeConstants.CheckingId, true, false)]
    [InlineData(AccountTypeConstants.CheckingId, false, true)]
    [InlineData(AccountTypeConstants.CheckingId, false, false)]
    [InlineData(AccountTypeConstants.SavingsId, true, false)]
    [InlineData(AccountTypeConstants.SavingsId, false, true)]
    [InlineData(AccountTypeConstants.SavingsId, false, false)]
    public void Create_AcceptsEligibleDepositAccountRoles(
        long accountTypeId,
        bool isPrimaryOwner,
        bool isJointOwner)
    {
        Customer customer =
            CustomerAccountTestData.CreateCustomer();

        BankAccount account =
            CustomerAccountTestData.CreateAccount(
                accountTypeId: accountTypeId);

        RelationshipRole role =
            CustomerAccountTestData.CreateRole(
                isPrimaryOwner: isPrimaryOwner,
                isJointOwner: isJointOwner);

        CustomerAccount relationship =
            CustomerAccount.Create(
                customer,
                account,
                role,
                CustomerAccountTestData.Timestamp);

        Assert.Equal(
            role.RelationshipRoleId,
            relationship.RelationshipRoleId);

        Assert.Equal(
            account.AccountId,
            relationship.AccountId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Create_AcceptsEffectiveFromAtReferenceBoundary(
        int boundary)
    {
        DateTimeOffset earlier =
            CustomerAccountTestData.Timestamp;

        DateTimeOffset effectiveFrom =
            earlier.AddDays(1);

        Customer customer =
            CustomerAccountTestData.CreateCustomer(
                timestamp: boundary is 0 or 3
                    ? effectiveFrom
                    : earlier);

        BankAccount account =
            CustomerAccountTestData.CreateAccount(
                timestamp: boundary is 1 or 3
                    ? effectiveFrom
                    : earlier);

        RelationshipRole role =
            CustomerAccountTestData.CreateRole(
                timestamp: boundary is 2 or 3
                    ? effectiveFrom
                    : earlier);

        CustomerAccount relationship =
            CustomerAccount.Create(
                customer,
                account,
                role,
                effectiveFrom);

        Assert.Equal(
            effectiveFrom,
            relationship.EffectiveFrom);
    }

    [Fact]
    public void Create_PreservesExplicitCallerSuppliedTimestamp()
    {
        DateTimeOffset effectiveFrom =
            new DateTimeOffset(
                2100, 1, 1, 12, 0, 0,
                TimeSpan.Zero);

        CustomerAccount relationship =
            CustomerAccount.Create(
                CustomerAccountTestData.CreateCustomer(),
                CustomerAccountTestData.CreateAccount(),
                CustomerAccountTestData.CreateRole(),
                effectiveFrom);

        Assert.Equal(
            effectiveFrom,
            relationship.EffectiveFrom);
    }

    [Fact]
    public void Create_DoesNotApplySeparateLifecycleOrProductPolicies()
    {
        Customer customer =
            CustomerAccountTestData.CreateCustomer(
                customerStatusId:
                    CustomerStatusConstants.InactiveId);

        BankAccount account =
            CustomerAccountTestData.CreateAccount(
                allowIndividualCustomers: false);

        RelationshipRole role =
            CustomerAccountTestData.CreateRole();

        CustomerAccount relationship =
            CustomerAccount.Create(
                customer,
                account,
                role,
                CustomerAccountTestData.Timestamp);

        Assert.Equal(
            customer.CustomerId,
            relationship.CustomerId);

        Assert.Equal(
            account.AccountId,
            relationship.AccountId);
    }

    [Fact]
    public void Create_ProducesIndependentInstances()
    {
        Customer customer =
            CustomerAccountTestData.CreateCustomer();

        BankAccount account =
            CustomerAccountTestData.CreateAccount();

        RelationshipRole role =
            CustomerAccountTestData.CreateRole();

        CustomerAccount first =
            CustomerAccount.Create(
                customer,
                account,
                role,
                CustomerAccountTestData.Timestamp);

        CustomerAccount second =
            CustomerAccount.Create(
                customer,
                account,
                role,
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

internal static class CustomerAccountTestData
{
    internal const long CustomerId = 4201L;

    internal const long AccountId = 8101L;

    internal const long AccountProductId = 5101L;

    internal const long RelationshipRoleId = 3101L;

    internal static readonly DateTimeOffset Timestamp =
        new DateTimeOffset(
            2026, 12, 1, 10, 0, 0,
            TimeSpan.Zero);

    internal static Customer CreateCustomer(
        long customerId = CustomerId,
        long customerStatusId =
            CustomerStatusConstants.ActiveId,
        DateTimeOffset? timestamp = null)
    {
        DateTimeOffset effectiveTimestamp =
            timestamp ?? Timestamp;

        return Customer.ReconstituteIndividual(
            customerId: customerId,
            customerNumber: "CUST-4201",
            customerTypeId:
                CustomerTypeConstants.IndividualId,
            customerStatusId: customerStatusId,
            firstName: "Test",
            middleName: null,
            lastName: "Customer",
            dateOfBirth: new DateOnly(1985, 1, 1),
            currentDate: new DateOnly(2026, 12, 1),
            statusEffectiveFrom: effectiveTimestamp,
            createdAt: effectiveTimestamp,
            updatedAt: effectiveTimestamp);
    }

    internal static BankAccount CreateAccount(
        long accountId = AccountId,
        long accountTypeId =
            AccountTypeConstants.CheckingId,
        bool allowIndividualCustomers = true,
        DateTimeOffset? timestamp = null)
    {
        DateTimeOffset effectiveTimestamp =
            timestamp ?? Timestamp;

        AccountProduct product =
            AccountProduct.Reconstitute(
                accountProductId: AccountProductId,
                accountTypeId: accountTypeId,
                productCode: "TEST-PRODUCT",
                description: "Synthetic test product",
                currencyCode: "USD",
                effectiveFrom: effectiveTimestamp,
                createdAt: effectiveTimestamp,
                updatedAt: effectiveTimestamp,
                maxJointOwners: 3,
                maxCoBorrowers: null,
                dormancyEnabled: null,
                dormancyThresholdDays: null,
                allowDormantDeposits: null,
                requireDormancyReactivation: null,
                minimumOpeningDeposit: 0m,
                minimumBalance: 0m,
                allowOverdraft: false,
                allowIndividualCustomers:
                    allowIndividualCustomers,
                allowOrganizationCustomers: false,
                isAssignable: true);

        return BankAccount.Reconstitute(
            accountId: accountId,
            accountNumber: "00008101",
            product: product,
            status: AccountStatus.Pending,
            balance: 0m,
            statusEffectiveFrom: effectiveTimestamp,
            productEffectiveFrom: effectiveTimestamp,
            createdAt: effectiveTimestamp,
            updatedAt: effectiveTimestamp);
    }

    internal static RelationshipRole CreateRole(
        long relationshipRoleId = RelationshipRoleId,
        bool isPrimaryOwner = true,
        bool isJointOwner = false,
        bool isPrimaryBorrower = false,
        bool isCoBorrower = false,
        bool isAssignable = true,
        DateTimeOffset? timestamp = null)
    {
        DateTimeOffset effectiveTimestamp =
            timestamp ?? Timestamp;

        return RelationshipRole.Reconstitute(
            relationshipRoleId: relationshipRoleId,
            roleCode: "CUSTOM-ROLE",
            description: "Synthetic relationship role",
            effectiveFrom: effectiveTimestamp,
            createdAt: effectiveTimestamp,
            updatedAt: effectiveTimestamp,
            isPrimaryOwner: isPrimaryOwner,
            isJointOwner: isJointOwner,
            isPrimaryBorrower: isPrimaryBorrower,
            isCoBorrower: isCoBorrower,
            canViewBalance: false,
            canViewTransactions: false,
            canDeposit: false,
            canWithdraw: false,
            canTransfer: false,
            canCloseAccount: false,
            canManageSigners: false,
            canManageBeneficiaries: false,
            isAssignable: isAssignable);
    }
}

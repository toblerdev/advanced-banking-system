using System.Reflection;
using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public class CustomerLifecycleDeactivationTests
{
    public static TheoryData<long, int, bool> BlockingRelationshipCases
    {
        get
        {
            var cases = new TheoryData<long, int, bool>();

            long[] accountStatuses =
            [
                AccountStatusConstants.PendingId,
                AccountStatusConstants.OpenId,
                AccountStatusConstants.DormantId
            ];

            foreach (long accountStatusId in accountStatuses)
            {
                for (int roleIndex = 0; roleIndex < 4; roleIndex++)
                {
                    cases.Add(accountStatusId, roleIndex, true);
                    cases.Add(accountStatusId, roleIndex, false);
                }
            }

            return cases;
        }
    }

    [Theory]
    [MemberData(nameof(BlockingRelationshipCases))]
    public void Deactivate_RejectsOwnershipAndBorrowingRelationships(
        long accountStatusId,
        int roleIndex,
        bool isAssignable)
    {
        Customer customer = CreateActiveCustomer();

        CustomerLifecycleRelationship entry =
            CreateEntry(
                accountStatus: ResolveStatus(accountStatusId),
                roleIndex: roleIndex,
                isAssignable: isAssignable);

        long originalAccountStatusId =
            entry.Account.AccountStatusId;

        decimal originalBalance =
            entry.Account.Balance;

        DateTimeOffset originalRelationshipEffectiveFrom =
            entry.Relationship.EffectiveFrom;

        AssertRejected<InvalidOperationException>(
            customer,
            [entry]);

        Assert.Equal(
            originalAccountStatusId,
            entry.Account.AccountStatusId);

        Assert.Equal(
            originalBalance,
            entry.Account.Balance);

        Assert.Equal(
            originalRelationshipEffectiveFrom,
            entry.Relationship.EffectiveFrom);

        Assert.Equal(
            isAssignable,
            entry.Role.IsAssignable);
    }

    [Theory]
    [InlineData(AccountStatusConstants.PendingId, true)]
    [InlineData(AccountStatusConstants.PendingId, false)]
    [InlineData(AccountStatusConstants.OpenId, true)]
    [InlineData(AccountStatusConstants.OpenId, false)]
    [InlineData(AccountStatusConstants.DormantId, true)]
    [InlineData(AccountStatusConstants.DormantId, false)]
    public void Deactivate_AllowsNonOwnershipRelationships(
        long accountStatusId,
        bool isAssignable)
    {
        Customer customer = CreateActiveCustomer();

        CustomerLifecycleRelationship entry =
            CreateEntry(
                accountStatus: ResolveStatus(accountStatusId),
                isAssignable: isAssignable);

        CustomerLifecycleTransition transition =
            customer.Deactivate(
                [entry],
                CustomerLifecycleTestData.CreateContext());

        Assert.Equal(
            CustomerStatusConstants.InactiveId,
            customer.CustomerStatusId);

        Assert.Equal(
            CustomerStatusConstants.InactiveId,
            transition.NewCustomerStatusId);

        Assert.Equal(
            accountStatusId,
            entry.Account.AccountStatusId);

        Assert.Equal(
            customer.CustomerId,
            entry.Relationship.CustomerId);

        Assert.Equal(
            entry.Account.AccountId,
            entry.Relationship.AccountId);

        Assert.False(transition.RequiresManualReview);
    }

    [Theory]
    [InlineData(AccountStatusConstants.ClosedId, false)]
    [InlineData(AccountStatusConstants.ClosedId, true)]
    [InlineData(AccountStatusConstants.CancelledId, false)]
    [InlineData(AccountStatusConstants.CancelledId, true)]
    public void Deactivate_RejectsCurrentRelationshipsToTerminalAccounts(
        long accountStatusId,
        bool isOwner)
    {
        Customer customer = CreateActiveCustomer();

        CustomerLifecycleRelationship entry =
            CreateEntry(
                accountStatus: ResolveStatus(accountStatusId),
                roleIndex: isOwner ? 0 : -1);

        var exception = AssertRejected<ArgumentException>(
            customer,
            [entry]);

        Assert.Equal("relationships", exception.ParamName);
    }

    [Theory]
    [InlineData("relationship")]
    [InlineData("account")]
    [InlineData("role")]
    public void RelationshipConstructor_RejectsMissingEntity(
        string parameterName)
    {
        CustomerLifecycleRelationship entry =
            CreateEntry();

        var exception = Assert.Throws<ArgumentNullException>(
            () => new CustomerLifecycleRelationship(
                parameterName == "relationship"
                    ? null!
                    : entry.Relationship,
                parameterName == "account"
                    ? null!
                    : entry.Account,
                parameterName == "role"
                    ? null!
                    : entry.Role));

        Assert.Equal(parameterName, exception.ParamName);
    }

    [Fact]
    public void Deactivate_RejectsMissingRelationshipCollection()
    {
        Customer customer = CreateActiveCustomer();

        var exception = AssertRejected<ArgumentNullException>(
            customer,
            null!);

        Assert.Equal("relationships", exception.ParamName);
    }

    [Fact]
    public void Deactivate_RejectsNullRelationshipEntry()
    {
        Customer customer = CreateActiveCustomer();

        var exception = AssertRejected<ArgumentException>(
            customer,
            [null!]);

        Assert.Equal("relationships", exception.ParamName);
    }

    [Theory]
    [InlineData("customer")]
    [InlineData("account")]
    [InlineData("role")]
    public void Deactivate_RejectsInconsistentRelationshipIdentities(
        string mismatchedIdentity)
    {
        Customer customer = CreateActiveCustomer();

        CustomerLifecycleRelationship entry =
            CreateEntry(
                relationshipCustomerId:
                    mismatchedIdentity == "customer"
                        ? customer.CustomerId + 1L
                        : customer.CustomerId,
                relationshipAccountId:
                    mismatchedIdentity == "account"
                        ? 8102L
                        : 8101L,
                relationshipRoleId:
                    mismatchedIdentity == "role"
                        ? 3102L
                        : 3101L);

        var exception = AssertRejected<ArgumentException>(
            customer,
            [entry]);

        Assert.Equal("relationships", exception.ParamName);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Deactivate_RejectsDuplicateAccountRelationships(
        bool differentRole)
    {
        Customer customer = CreateActiveCustomer();

        CustomerLifecycleRelationship first =
            CreateEntry();

        CustomerLifecycleRelationship second =
            differentRole
                ? CreateEntry(roleId: 3102L)
                : first;

        var exception = AssertRejected<ArgumentException>(
            customer,
            [first, second]);

        Assert.Equal("relationships", exception.ParamName);
    }

    [Theory]
    [InlineData("before-customer")]
    [InlineData("before-account")]
    [InlineData("future-relationship")]
    [InlineData("future-account-status")]
    [InlineData("future-role")]
    public void Deactivate_RejectsInvalidRelationshipChronology(
        string chronologyCase)
    {
        Customer customer = CreateActiveCustomer();

        DateTimeOffset timestamp =
            CustomerLifecycleTestData.Timestamp;

        DateTimeOffset effectiveAt =
            CustomerLifecycleTestData.EffectiveAt;

        DateTimeOffset accountCreatedAt = timestamp;

        DateTimeOffset relationshipEffectiveFrom = timestamp;

        DateTimeOffset accountStatusEffectiveFrom = timestamp;

        DateTimeOffset roleEffectiveFrom = timestamp;

        switch (chronologyCase)
        {
            case "before-customer":
                accountCreatedAt = timestamp.AddDays(-1);
                accountStatusEffectiveFrom = accountCreatedAt;
                relationshipEffectiveFrom = timestamp.AddTicks(-1);
                roleEffectiveFrom = accountCreatedAt;
                break;

            case "before-account":
                accountCreatedAt = timestamp.AddTicks(1);
                accountStatusEffectiveFrom = accountCreatedAt;
                break;

            case "future-relationship":
                relationshipEffectiveFrom = effectiveAt.AddTicks(1);
                break;

            case "future-account-status":
                accountStatusEffectiveFrom = effectiveAt.AddTicks(1);
                break;

            case "future-role":
                roleEffectiveFrom = effectiveAt.AddTicks(1);
                break;

            default:
                throw new ArgumentOutOfRangeException(
                    nameof(chronologyCase));
        }

        CustomerLifecycleRelationship entry =
            CreateEntry(
                accountCreatedAt: accountCreatedAt,
                relationshipEffectiveFrom: relationshipEffectiveFrom,
                accountStatusEffectiveFrom: accountStatusEffectiveFrom,
                roleEffectiveFrom: roleEffectiveFrom);

        var exception = AssertRejected<ArgumentOutOfRangeException>(
            customer,
            [entry]);

        Assert.Equal("relationships", exception.ParamName);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Deactivate_AcceptsValidEffectiveTimestampBoundaries(
        bool existingRelationship)
    {
        Customer customer = CreateActiveCustomer();

        DateTimeOffset effectiveAt =
            CustomerLifecycleTestData.EffectiveAt;

        CustomerLifecycleRelationship entry =
            CreateEntry(
                relationshipEffectiveFrom:
                    existingRelationship
                        ? CustomerLifecycleTestData.Timestamp
                        : effectiveAt,
                accountStatusEffectiveFrom: effectiveAt,
                roleEffectiveFrom: effectiveAt);

        CustomerLifecycleTransition transition =
            customer.Deactivate(
                [entry],
                CustomerLifecycleTestData.CreateContext());

        Assert.Equal(
            CustomerStatusConstants.InactiveId,
            transition.NewCustomerStatusId);

        Assert.Equal(
            effectiveAt,
            transition.EffectiveAt);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Deactivate_RejectsAnyBlockingRelationshipInCollection(
        bool blockingFirst)
    {
        Customer customer = CreateActiveCustomer();

        CustomerLifecycleRelationship nonBlocking =
            CreateEntry(accountId: 8101L);

        CustomerLifecycleRelationship blocking =
            CreateEntry(
                accountId: 8102L,
                roleId: 3102L,
                roleIndex: 1);

        CustomerLifecycleRelationship[] relationships =
            blockingFirst
                ? [blocking, nonBlocking]
                : [nonBlocking, blocking];

        AssertRejected<InvalidOperationException>(
            customer,
            relationships);
    }

    [Fact]
    public void Deactivate_AllowsMultipleNonOwnershipRelationships()
    {
        Customer customer = CreateActiveCustomer();

        CustomerLifecycleRelationship[] relationships =
        [
            CreateEntry(
                accountId: 8101L,
                accountStatus: AccountStatus.Open),
            CreateEntry(
                accountId: 8102L,
                accountStatus: AccountStatus.Dormant),
            CreateEntry(
                accountId: 8103L,
                accountStatus: AccountStatus.Pending)
        ];

        CustomerLifecycleTransition transition =
            customer.Deactivate(
                relationships,
                CustomerLifecycleTestData.CreateContext());

        Assert.Equal(
            CustomerStatusConstants.InactiveId,
            transition.NewCustomerStatusId);

        Assert.Equal(
            CustomerStatusConstants.InactiveId,
            customer.CustomerStatusId);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Deactivate_ValidatesEntireRelationshipCollection(
        bool blockingFirst)
    {
        Customer customer = CreateActiveCustomer();

        CustomerLifecycleRelationship blocking =
            CreateEntry(
                accountId: 8101L,
                roleIndex: 0);

        CustomerLifecycleRelationship malformed =
            CreateEntry(
                accountId: 8102L,
                relationshipCustomerId:
                    customer.CustomerId + 1L);

        CustomerLifecycleRelationship[] relationships =
            blockingFirst
                ? [blocking, malformed]
                : [malformed, blocking];

        var exception = AssertRejected<ArgumentException>(
            customer,
            relationships);

        Assert.Equal("relationships", exception.ParamName);
    }

    [Fact]
    public void Deactivate_RejectsUnsupportedAccountStatus()
    {
        Customer customer = CreateActiveCustomer();

        ConstructorInfo? constructor =
            typeof(AccountStatus).GetConstructor(
                BindingFlags.Instance |
                BindingFlags.NonPublic,
                binder: null,
                types:
                [
                    typeof(long),
                    typeof(string),
                    typeof(string)
                ],
                modifiers: null);

        Assert.NotNull(constructor);

        AccountStatus unsupportedStatus =
            Assert.IsType<AccountStatus>(
                constructor!.Invoke(
                    new object[]
                    {
                        long.MaxValue,
                        "XX",
                        "Synthetic unsupported account status"
                    }));

        CustomerLifecycleRelationship entry =
            CreateEntry(
                accountStatus: unsupportedStatus);

        var exception = AssertRejected<ArgumentException>(
            customer,
            [entry]);

        Assert.Equal("relationships", exception.ParamName);
    }

    private static Customer CreateActiveCustomer()
    {
        return CustomerLifecycleTestData.CreateCustomer(
            customerStatusId:
                CustomerStatusConstants.ActiveId);
    }

    private static TException AssertRejected<TException>(
        Customer customer,
        IReadOnlyCollection<CustomerLifecycleRelationship> relationships)
        where TException : Exception
    {
        var before =
            CustomerLifecycleTestData.CaptureState(customer);

        TException exception = Assert.Throws<TException>(
            () => customer.Deactivate(
                relationships,
                CustomerLifecycleTestData.CreateContext()));

        Assert.Equal(
            before,
            CustomerLifecycleTestData.CaptureState(customer));

        return exception;
    }

    private static AccountStatus ResolveStatus(
        long accountStatusId)
    {
        return accountStatusId switch
        {
            AccountStatusConstants.PendingId =>
                AccountStatus.Pending,

            AccountStatusConstants.OpenId =>
                AccountStatus.Open,

            AccountStatusConstants.DormantId =>
                AccountStatus.Dormant,

            AccountStatusConstants.ClosedId =>
                AccountStatus.Closed,

            AccountStatusConstants.CancelledId =>
                AccountStatus.Cancelled,

            _ => throw new ArgumentOutOfRangeException(
                nameof(accountStatusId))
        };
    }

    private static CustomerLifecycleRelationship CreateEntry(
        long accountId = 8101L,
        long roleId = 3101L,
        AccountStatus? accountStatus = null,
        int roleIndex = -1,
        bool isAssignable = true,
        long? relationshipCustomerId = null,
        long? relationshipAccountId = null,
        long? relationshipRoleId = null,
        DateTimeOffset? accountCreatedAt = null,
        DateTimeOffset? accountStatusEffectiveFrom = null,
        DateTimeOffset? relationshipEffectiveFrom = null,
        DateTimeOffset? roleEffectiveFrom = null)
    {
        DateTimeOffset timestamp =
            CustomerLifecycleTestData.Timestamp;

        DateTimeOffset accountCreation =
            accountCreatedAt ?? timestamp;

        DateTimeOffset accountStatusTimestamp =
            accountStatusEffectiveFrom ?? accountCreation;

        AccountProduct product =
            ProductConfigurationTestData.CreateProduct(
                effectiveFrom: accountCreation);

        BankAccount account = BankAccount.Reconstitute(
            accountId: accountId,
            accountNumber: "00008101",
            product: product,
            status: accountStatus ?? AccountStatus.Open,
            balance: 0m,
            statusEffectiveFrom: accountStatusTimestamp,
            productEffectiveFrom: accountCreation,
            createdAt: accountCreation,
            updatedAt: accountStatusTimestamp);

        RelationshipRole role =
            CustomerAccountTestData.CreateRole(
                relationshipRoleId: roleId,
                isPrimaryOwner: roleIndex == 0,
                isJointOwner: roleIndex == 1,
                isPrimaryBorrower: roleIndex == 2,
                isCoBorrower: roleIndex == 3,
                isAssignable: isAssignable,
                timestamp: roleEffectiveFrom ?? timestamp);

        CustomerAccount relationship =
            CustomerAccount.Reconstitute(
                customerId:
                    relationshipCustomerId ??
                    CustomerLifecycleTestData.CustomerId,
                accountId:
                    relationshipAccountId ?? accountId,
                relationshipRoleId:
                    relationshipRoleId ?? roleId,
                effectiveFrom:
                    relationshipEffectiveFrom ?? timestamp);

        return new CustomerLifecycleRelationship(
            relationship,
            account,
            role);
    }
}

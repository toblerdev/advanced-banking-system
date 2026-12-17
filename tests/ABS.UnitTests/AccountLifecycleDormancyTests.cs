using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public class AccountLifecycleDormancyTests
{
    [Theory]
    [InlineData(364, 0L, false)]
    [InlineData(365, -1L, false)]
    [InlineData(365, 0L, true)]
    [InlineData(365, 1L, true)]
    [InlineData(366, 0L, true)]
    public void MarkDormant_EnforcesExactElapsedInactivityThreshold(
        int elapsedDays,
        long additionalTicks,
        bool expectedSuccess)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Open);

        AccountLifecycleChangeContext context =
            AccountLifecycleTestData.CreateContext(
                effectiveAt:
                    account.StatusEffectiveFrom
                        .AddDays(elapsedDays)
                        .AddTicks(additionalTicks));

        AssertDormancyResult(
            account,
            expectedSuccess,
            () => MarkDormant(account, context: context));
    }

    [Theory]
    [InlineData(false, null, false)]
    [InlineData(true, null, true)]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, true)]
    [InlineData(true, true, true)]
    public void MarkDormant_RespectsEffectiveDormancyEnabled(
        bool bankDefault,
        bool? productOverride,
        bool expectedSuccess)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Open,
                product:
                    ProductConfigurationTestData.CreateProduct(
                        dormancyEnabled: productOverride));

        BankConfiguration configuration =
            ProductConfigurationTestData.CreateBankConfiguration(
                defaultDormancyEnabled: bankDefault);

        AssertDormancyResult(
            account,
            expectedSuccess,
            () => MarkDormant(
                account,
                configuration: configuration));
    }

    [Theory]
    [InlineData(365, null, 364, false)]
    [InlineData(365, null, 365, true)]
    [InlineData(365, 30, 29, false)]
    [InlineData(365, 30, 30, true)]
    [InlineData(30, 365, 30, false)]
    [InlineData(30, 365, 365, true)]
    [InlineData(1, null, 1, true)]
    [InlineData(365, int.MaxValue, 400, false)]
    public void MarkDormant_UsesEffectiveThreshold(
        int bankThreshold,
        int? productThreshold,
        int elapsedDays,
        bool expectedSuccess)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Open,
                product:
                    ProductConfigurationTestData.CreateProduct(
                        dormancyThresholdDays: productThreshold));

        BankConfiguration configuration =
            ProductConfigurationTestData.CreateBankConfiguration(
                defaultDormancyThresholdDays: bankThreshold);

        AccountLifecycleChangeContext context =
            AccountLifecycleTestData.CreateContext(
                effectiveAt: account.StatusEffectiveFrom
                    .AddDays(elapsedDays));

        AssertDormancyResult(
            account,
            expectedSuccess,
            () => MarkDormant(
                account,
                configuration: configuration,
                context: context));
    }

    [Theory]
    [InlineData(0, null, true)]
    [InlineData(0, 34, true)]
    [InlineData(0, 35, true)]
    [InlineData(0, 36, false)]
    [InlineData(0, 400, false)]
    [InlineData(35, 10, true)]
    [InlineData(36, 10, false)]
    [InlineData(36, null, false)]
    [InlineData(20, 36, false)]
    public void MarkDormant_UsesLaterOfOpenStatusAndQualifyingActivity(
        int openingDay,
        int? activityDay,
        bool expectedSuccess)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Open,
                statusEffectiveFrom:
                    AccountLifecycleTestData.Timestamp
                        .AddDays(openingDay));

        AccountQualifyingActivityEvidence activity =
            AccountLifecycleTestData.CreateActivity(
                latestQualifyingActivityAt:
                    activityDay.HasValue
                        ? AccountLifecycleTestData.Timestamp
                            .AddDays(activityDay.Value)
                        : null);

        AssertDormancyResult(
            account,
            expectedSuccess,
            () => MarkDormant(account, activity: activity));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public void MarkDormant_RejectsUnconfirmedActivityInformation(
        bool isComplete,
        bool isVerified)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Open);

        AccountQualifyingActivityEvidence activity =
            AccountLifecycleTestData.CreateActivity(
                isComplete: isComplete,
                isVerified: isVerified);

        AssertRejected<InvalidOperationException>(
            account,
            () => MarkDormant(account, activity: activity));
    }

    [Fact]
    public void MarkDormant_RejectsMissingActivityEvidence()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Open);

        AssertRejected<ArgumentNullException>(
            account,
            () => account.MarkDormant(
                AccountLifecycleTestData.CreateSnapshot(),
                [AccountLifecycleTestData.CreateRole()],
                ProductConfigurationTestData.CreateBankConfiguration(),
                null!,
                grandfatheringEstablished: false,
                changeContext:
                    AccountLifecycleTestData.CreateContext()));
    }

    [Fact]
    public void MarkDormant_RejectsActivityForAnotherAccount()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Open);

        AccountQualifyingActivityEvidence activity =
            AccountLifecycleTestData.CreateActivity(
                accountId: account.AccountId + 1);

        AssertRejected<ArgumentException>(
            account,
            () => MarkDormant(account, activity: activity));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MarkDormant_RejectsActivityOutsideAccountLifecycle(
        bool futureActivity)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Open);

        DateTimeOffset activityTimestamp =
            futureActivity
                ? AccountLifecycleTestData.EffectiveAt.AddTicks(1)
                : account.CreatedAt.AddTicks(-1);

        AccountQualifyingActivityEvidence activity =
            AccountLifecycleTestData.CreateActivity(
                latestQualifyingActivityAt: activityTimestamp);

        AssertRejected<ArgumentOutOfRangeException>(
            account,
            () => MarkDormant(account, activity: activity));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(500)]
    public void MarkDormant_DoesNotRequireZeroLedgerBalance(
        int balance)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Open,
                balance: balance);

        AccountLifecycleTransition transition =
            MarkDormant(account);

        Assert.Equal(
            AccountStatusConstants.DormantId,
            account.AccountStatusId);

        Assert.Equal((decimal)balance, account.Balance);

        Assert.Empty(
            transition.RelationshipArchivalInstructions);
    }

    [Fact]
    public void MarkDormant_DoesNotUseUpdatedAtAsActivityBaseline()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Open,
                balance: 510.00m,
                updatedAt:
                    AccountLifecycleTestData.EffectiveAt
                        .AddDays(-1));

        MarkDormant(account);

        Assert.Equal(
            AccountStatusConstants.DormantId,
            account.AccountStatusId);

        Assert.Equal(510.00m, account.Balance);
    }

    [Fact]
    public void MarkDormant_ReactivationEstablishesNewBaseline()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Dormant);

        AccountLifecycleChangeContext reactivationContext =
            AccountLifecycleTestData.CreateContext();

        account.Reactivate(
            AccountLifecycleTestData.CreateSnapshot(),
            [AccountLifecycleTestData.CreateRole()],
            ProductConfigurationTestData.CreateBankConfiguration(),
            AccountLifecycleTestData.CreateReview(),
            grandfatheringEstablished: false,
            changeContext: reactivationContext);

        Assert.Equal(
            AccountStatusConstants.OpenId,
            account.AccountStatusId);

        AccountQualifyingActivityEvidence oldActivity =
            AccountLifecycleTestData.CreateActivity(
                latestQualifyingActivityAt:
                    AccountLifecycleTestData.Timestamp.AddDays(1));

        var prematureContext =
            AccountLifecycleTestData.CreateContext(
                effectiveAt:
                    reactivationContext.EffectiveAt
                        .AddDays(365)
                        .AddTicks(-1));

        AssertRejected<InvalidOperationException>(
            account,
            () => MarkDormant(
                account,
                activity: oldActivity,
                context: prematureContext));

        var eligibleContext =
            AccountLifecycleTestData.CreateContext(
                effectiveAt:
                    reactivationContext.EffectiveAt.AddDays(365));

        MarkDormant(
            account,
            activity: oldActivity,
            context: eligibleContext);

        Assert.Equal(
            AccountStatusConstants.DormantId,
            account.AccountStatusId);
    }

    [Theory]
    [InlineData(0, false, false)]
    [InlineData(0, true, true)]
    [InlineData(1, false, true)]
    [InlineData(1, true, true)]
    public void MarkDormant_RespectsEstablishedGrandfathering(
        int productJointOwnerLimit,
        bool grandfatheringEstablished,
        bool expectedSuccess)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Open,
                product:
                    ProductConfigurationTestData.CreateProduct(
                        maxJointOwners: productJointOwnerLimit));

        RelationshipRole primaryRole =
            AccountLifecycleTestData.CreateRole();

        RelationshipRole jointRole =
            CustomerAccountTestData.CreateRole(
                relationshipRoleId:
                    AccountLifecycleTestData.RelationshipRoleId + 1,
                isPrimaryOwner: false,
                isJointOwner: true,
                timestamp: AccountLifecycleTestData.Timestamp);

        CustomerAccount[] relationships =
        [
            AccountLifecycleTestData.CreateRelationship(),
            AccountLifecycleTestData.CreateRelationship(
                customerId:
                    AccountLifecycleTestData.CustomerId + 1,
                relationshipRoleId:
                    jointRole.RelationshipRoleId)
        ];

        AccountLifecycleRelationshipSnapshot snapshot =
            AccountLifecycleTestData.CreateSnapshot(
                relationships: relationships);

        AssertDormancyResult(
            account,
            expectedSuccess,
            () => MarkDormant(
                account,
                snapshot: snapshot,
                roles: [primaryRole, jointRole],
                grandfatheringEstablished:
                    grandfatheringEstablished));
    }

    [Fact]
    public void MarkDormant_PreservesEstablishedRetiredRole()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Open);

        RelationshipRole retiredRole =
            CustomerAccountTestData.CreateRole(
                isAssignable: false,
                timestamp: AccountLifecycleTestData.Timestamp);

        MarkDormant(account, roles: [retiredRole]);

        Assert.Equal(
            AccountStatusConstants.DormantId,
            account.AccountStatusId);
    }

    [Fact]
    public void MarkDormant_DoesNotRequireAssignableProduct()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Open,
                product:
                    ProductConfigurationTestData.CreateProduct(
                        isAssignable: false));

        MarkDormant(account);

        Assert.Equal(
            AccountStatusConstants.DormantId,
            account.AccountStatusId);
    }

    [Fact]
    public void MarkDormant_RejectsMissingPrimaryOwner()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Open);

        AccountLifecycleRelationshipSnapshot snapshot =
            AccountLifecycleTestData.CreateSnapshot(
                relationships: []);

        AssertRejected<InvalidOperationException>(
            account,
            () => MarkDormant(
                account,
                snapshot: snapshot,
                roles: [],
                grandfatheringEstablished: true));
    }

    [Fact]
    public void MarkDormant_RejectsBorrowerRoleDespiteGrandfathering()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Open);

        RelationshipRole borrowerRole =
            CustomerAccountTestData.CreateRole(
                isPrimaryOwner: false,
                isPrimaryBorrower: true,
                timestamp: AccountLifecycleTestData.Timestamp);

        AssertRejected<InvalidOperationException>(
            account,
            () => MarkDormant(
                account,
                roles: [borrowerRole],
                grandfatheringEstablished: true));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public void MarkDormant_RejectsUnconfirmedRelationships(
        bool isComplete,
        bool isVerified)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Open);

        AccountLifecycleRelationshipSnapshot snapshot =
            AccountLifecycleTestData.CreateSnapshot(
                isComplete: isComplete,
                isVerified: isVerified);

        AssertRejected<InvalidOperationException>(
            account,
            () => MarkDormant(account, snapshot: snapshot));
    }

    [Fact]
    public void MarkDormant_RejectsMissingRoleDefinition()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Open);

        AssertRejected<ArgumentException>(
            account,
            () => MarkDormant(account, roles: []));
    }

    [Fact]
    public void MarkDormant_RejectsFutureBankConfiguration()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Open);

        BankConfiguration configuration =
            ProductConfigurationTestData.CreateBankConfiguration(
                effectiveFrom:
                    AccountLifecycleTestData.EffectiveAt.AddTicks(1));

        AssertRejected<ArgumentException>(
            account,
            () => MarkDormant(
                account,
                configuration: configuration));
    }

    private static AccountLifecycleTransition MarkDormant(
        BankAccount account,
        AccountLifecycleRelationshipSnapshot? snapshot = null,
        IReadOnlyCollection<RelationshipRole>? roles = null,
        BankConfiguration? configuration = null,
        AccountQualifyingActivityEvidence? activity = null,
        bool grandfatheringEstablished = false,
        AccountLifecycleChangeContext? context = null)
    {
        return account.MarkDormant(
            snapshot ??
                AccountLifecycleTestData.CreateSnapshot(),
            roles ??
                [AccountLifecycleTestData.CreateRole()],
            configuration ??
                ProductConfigurationTestData.CreateBankConfiguration(),
            activity ??
                AccountLifecycleTestData.CreateActivity(),
            grandfatheringEstablished,
            context ??
                AccountLifecycleTestData.CreateContext());
    }

    private static void AssertDormancyResult(
        BankAccount account,
        bool expectedSuccess,
        Func<AccountLifecycleTransition> operation)
    {
        if (!expectedSuccess)
        {
            AssertRejected<InvalidOperationException>(
                account,
                () => operation());

            return;
        }

        decimal previousBalance = account.Balance;

        AccountLifecycleTransition transition = operation();

        Assert.Equal(
            AccountStatusConstants.DormantId,
            account.AccountStatusId);

        Assert.Equal(
            AccountStatusConstants.DormantId,
            transition.NewAccountStatusId);

        Assert.Equal(previousBalance, account.Balance);

        Assert.Empty(
            transition.RelationshipArchivalInstructions);
    }

    private static void AssertRejected<TException>(
        BankAccount account,
        Action operation)
        where TException : Exception
    {
        var before =
            AccountLifecycleTestData.CaptureState(account);

        Assert.Throws<TException>(operation);

        Assert.Equal(
            before,
            AccountLifecycleTestData.CaptureState(account));
    }
}

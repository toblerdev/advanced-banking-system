using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public class AccountLifecycleReactivationTests
{
    [Theory]
    [InlineData(false, false, false, true)]
    [InlineData(false, false, true, true)]
    [InlineData(false, true, false, false)]
    [InlineData(false, true, true, true)]
    [InlineData(true, false, false, true)]
    [InlineData(true, false, true, true)]
    [InlineData(true, true, false, false)]
    [InlineData(true, true, true, true)]
    public void Reactivate_SeparatesDormantDepositAndReviewPolicies(
        bool allowDormantDeposits,
        bool requireReview,
        bool supplyReview,
        bool expectedSuccess)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Dormant,
                product:
                    ProductConfigurationTestData.CreateProduct(
                        allowDormantDeposits:
                            allowDormantDeposits,
                        requireDormancyReactivation:
                            requireReview));

        BankConfiguration configuration =
            ProductConfigurationTestData.CreateBankConfiguration(
                defaultAllowDormantDeposits:
                    !allowDormantDeposits,
                defaultRequireDormancyReactivation:
                    !requireReview);

        AccountReactivationReviewEvidence? review =
            supplyReview
                ? AccountLifecycleTestData.CreateReview()
                : null;

        AssertReactivationResult(
            account,
            expectedSuccess,
            () => Reactivate(
                account,
                review,
                configuration: configuration));
    }

    [Theory]
    [InlineData(false, null, true)]
    [InlineData(true, null, false)]
    [InlineData(false, false, true)]
    [InlineData(true, false, true)]
    [InlineData(false, true, false)]
    [InlineData(true, true, false)]
    public void Reactivate_UsesEffectiveReviewRequirement(
        bool bankDefault,
        bool? productOverride,
        bool expectedSuccess)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Dormant,
                product:
                    ProductConfigurationTestData.CreateProduct(
                        requireDormancyReactivation:
                            productOverride));

        BankConfiguration configuration =
            ProductConfigurationTestData.CreateBankConfiguration(
                defaultRequireDormancyReactivation:
                    bankDefault);

        AssertReactivationResult(
            account,
            expectedSuccess,
            () => Reactivate(
                account,
                null,
                configuration: configuration));
    }

    [Theory]
    [InlineData("before", false)]
    [InlineData("start", true)]
    [InlineData("within", true)]
    [InlineData("end", true)]
    [InlineData("after", false)]
    public void Reactivate_EnforcesCurrentDormancyReviewPeriod(
        string scenario,
        bool expectedSuccess)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Dormant,
                statusEffectiveFrom:
                    AccountLifecycleTestData.Timestamp.AddDays(100));

        DateTimeOffset reviewedAt = scenario switch
        {
            "before" =>
                account.StatusEffectiveFrom.AddTicks(-1),

            "start" =>
                account.StatusEffectiveFrom,

            "within" =>
                account.StatusEffectiveFrom.AddDays(1),

            "end" =>
                AccountLifecycleTestData.EffectiveAt,

            "after" =>
                AccountLifecycleTestData.EffectiveAt.AddTicks(1),

            _ => throw new ArgumentOutOfRangeException(
                nameof(scenario))
        };

        AccountReactivationReviewEvidence review =
            AccountLifecycleTestData.CreateReview(
                reviewedAt: reviewedAt);

        if (!expectedSuccess)
        {
            AssertRejected<ArgumentOutOfRangeException>(
                account,
                () => Reactivate(account, review));

            return;
        }

        AssertReactivationResult(
            account,
            true,
            () => Reactivate(account, review));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Reactivate_RejectsReviewForAnotherAccount(
        bool requireReview)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Dormant,
                product:
                    ProductConfigurationTestData.CreateProduct(
                        requireDormancyReactivation:
                            requireReview));

        AccountReactivationReviewEvidence review =
            AccountLifecycleTestData.CreateReview(
                accountId: account.AccountId + 1);

        AssertRejected<ArgumentException>(
            account,
            () => Reactivate(account, review));
    }

    [Fact]
    public void Reactivate_RejectsInvalidOptionalReview()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Dormant,
                product:
                    ProductConfigurationTestData.CreateProduct(
                        requireDormancyReactivation: false));

        AccountReactivationReviewEvidence review =
            AccountLifecycleTestData.CreateReview(
                reviewedAt:
                    account.StatusEffectiveFrom.AddTicks(-1));

        AssertRejected<ArgumentOutOfRangeException>(
            account,
            () => Reactivate(account, review));
    }

    [Fact]
    public void Reactivate_CannotReuseReviewFromPreviousDormancyPeriod()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Dormant);

        AccountReactivationReviewEvidence firstReview =
            AccountLifecycleTestData.CreateReview();

        Reactivate(account, firstReview);

        DateTimeOffset secondDormancyTimestamp =
            account.StatusEffectiveFrom.AddDays(365);

        account.MarkDormant(
            AccountLifecycleTestData.CreateSnapshot(),
            [AccountLifecycleTestData.CreateRole()],
            ProductConfigurationTestData.CreateBankConfiguration(),
            AccountLifecycleTestData.CreateActivity(),
            grandfatheringEstablished: false,
            changeContext:
                AccountLifecycleTestData.CreateContext(
                    effectiveAt: secondDormancyTimestamp));

        AccountLifecycleChangeContext secondReactivationContext =
            AccountLifecycleTestData.CreateContext(
                effectiveAt:
                    secondDormancyTimestamp.AddDays(1));

        AssertRejected<ArgumentOutOfRangeException>(
            account,
            () => Reactivate(
                account,
                firstReview,
                context: secondReactivationContext));

        AccountReactivationReviewEvidence secondReview =
            AccountLifecycleTestData.CreateReview(
                reviewedAt:
                    secondReactivationContext.EffectiveAt);

        Reactivate(
            account,
            secondReview,
            context: secondReactivationContext);

        Assert.Equal(
            AccountStatusConstants.OpenId,
            account.AccountStatusId);

        Assert.Equal(
            secondReactivationContext.EffectiveAt,
            account.StatusEffectiveFrom);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Reactivate_DoesNotRequireEnabledDormancyOrAssignableProduct(
        bool dormancyEnabled,
        bool isAssignable)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Dormant,
                product:
                    ProductConfigurationTestData.CreateProduct(
                        dormancyEnabled: dormancyEnabled,
                        isAssignable: isAssignable));

        AssertReactivationResult(
            account,
            true,
            () => Reactivate(
                account,
                AccountLifecycleTestData.CreateReview()));
    }

    [Fact]
    public void Reactivate_DoesNotReapplyOpeningEligibility()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Dormant,
                balance: 20.00m,
                product:
                    ProductConfigurationTestData.CreateProduct(
                        minimumOpeningDeposit: 1000.00m,
                        minimumBalance: 1000.00m,
                        allowIndividualCustomers: false));

        AssertReactivationResult(
            account,
            true,
            () => Reactivate(
                account,
                AccountLifecycleTestData.CreateReview()));

        Assert.Equal(20.00m, account.Balance);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(500)]
    public void Reactivate_PreservesLedgerBalance(
        int balance)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Dormant,
                balance: balance);

        AssertReactivationResult(
            account,
            true,
            () => Reactivate(
                account,
                AccountLifecycleTestData.CreateReview()));

        Assert.Equal((decimal)balance, account.Balance);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Deposit_DoesNotAutomaticallyReactivateDormantAccount(
        bool allowDormantDeposits)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Dormant,
                product:
                    ProductConfigurationTestData.CreateProduct(
                        allowDormantDeposits:
                            allowDormantDeposits));

        AssertRejected<InvalidOperationException>(
            account,
            () => account.Deposit(
                100.00m,
                AccountLifecycleTestData.EffectiveAt,
                AccountRestrictionEvaluationTestData.CreateSnapshot(
                    accountId: account.AccountId,
                    effectiveAt: AccountLifecycleTestData.EffectiveAt)));

        Assert.Equal(
            AccountStatusConstants.DormantId,
            account.AccountStatusId);
    }

    [Theory]
    [InlineData(0, false, false)]
    [InlineData(0, true, true)]
    [InlineData(1, false, true)]
    [InlineData(1, true, true)]
    public void Reactivate_RespectsEstablishedGrandfathering(
        int productJointOwnerLimit,
        bool grandfatheringEstablished,
        bool expectedSuccess)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Dormant,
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

        AssertReactivationResult(
            account,
            expectedSuccess,
            () => Reactivate(
                account,
                AccountLifecycleTestData.CreateReview(),
                snapshot: snapshot,
                roles: [primaryRole, jointRole],
                grandfatheringEstablished:
                    grandfatheringEstablished));
    }

    [Fact]
    public void Reactivate_PreservesEstablishedRetiredRole()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Dormant);

        RelationshipRole retiredRole =
            CustomerAccountTestData.CreateRole(
                isAssignable: false,
                timestamp: AccountLifecycleTestData.Timestamp);

        AssertReactivationResult(
            account,
            true,
            () => Reactivate(
                account,
                AccountLifecycleTestData.CreateReview(),
                roles: [retiredRole]));
    }

    [Fact]
    public void Reactivate_RejectsMissingPrimaryOwner()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Dormant);

        AccountLifecycleRelationshipSnapshot snapshot =
            AccountLifecycleTestData.CreateSnapshot(
                relationships: []);

        AssertRejected<InvalidOperationException>(
            account,
            () => Reactivate(
                account,
                AccountLifecycleTestData.CreateReview(),
                snapshot: snapshot,
                roles: [],
                grandfatheringEstablished: true));
    }

    [Fact]
    public void Reactivate_RejectsBorrowerRoleDespiteGrandfathering()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Dormant);

        RelationshipRole borrowerRole =
            CustomerAccountTestData.CreateRole(
                isPrimaryOwner: false,
                isPrimaryBorrower: true,
                timestamp: AccountLifecycleTestData.Timestamp);

        AssertRejected<InvalidOperationException>(
            account,
            () => Reactivate(
                account,
                AccountLifecycleTestData.CreateReview(),
                roles: [borrowerRole],
                grandfatheringEstablished: true));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public void Reactivate_RejectsUnconfirmedRelationships(
        bool isComplete,
        bool isVerified)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Dormant);

        AccountLifecycleRelationshipSnapshot snapshot =
            AccountLifecycleTestData.CreateSnapshot(
                isComplete: isComplete,
                isVerified: isVerified);

        AssertRejected<InvalidOperationException>(
            account,
            () => Reactivate(
                account,
                AccountLifecycleTestData.CreateReview(),
                snapshot: snapshot));
    }

    [Fact]
    public void Reactivate_RejectsSnapshotForAnotherAccount()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Dormant);

        long otherAccountId = account.AccountId + 1;

        AccountLifecycleRelationshipSnapshot snapshot =
            AccountLifecycleTestData.CreateSnapshot(
                relationships:
                    [AccountLifecycleTestData.CreateRelationship(
                        accountId: otherAccountId)],
                accountId: otherAccountId);

        AssertRejected<ArgumentException>(
            account,
            () => Reactivate(
                account,
                AccountLifecycleTestData.CreateReview(),
                snapshot: snapshot));
    }

    [Fact]
    public void Reactivate_RejectsMissingRoleDefinition()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Dormant);

        AssertRejected<ArgumentException>(
            account,
            () => Reactivate(
                account,
                AccountLifecycleTestData.CreateReview(),
                roles: []));
    }

    [Fact]
    public void Reactivate_RejectsFutureBankConfiguration()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Dormant);

        BankConfiguration configuration =
            ProductConfigurationTestData.CreateBankConfiguration(
                effectiveFrom:
                    AccountLifecycleTestData.EffectiveAt.AddTicks(1));

        AssertRejected<ArgumentException>(
            account,
            () => Reactivate(
                account,
                AccountLifecycleTestData.CreateReview(),
                configuration: configuration));
    }

    private static AccountLifecycleTransition Reactivate(
        BankAccount account,
        AccountReactivationReviewEvidence? review,
        AccountLifecycleRelationshipSnapshot? snapshot = null,
        IReadOnlyCollection<RelationshipRole>? roles = null,
        BankConfiguration? configuration = null,
        bool grandfatheringEstablished = false,
        AccountLifecycleChangeContext? context = null)
    {
        return account.Reactivate(
            snapshot ??
                AccountLifecycleTestData.CreateSnapshot(),
            roles ??
                [AccountLifecycleTestData.CreateRole()],
            configuration ??
                ProductConfigurationTestData.CreateBankConfiguration(),
            review,
            grandfatheringEstablished,
            context ??
                AccountLifecycleTestData.CreateContext());
    }

    private static void AssertReactivationResult(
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

        var before =
            AccountLifecycleTestData.CaptureState(account);

        AccountLifecycleTransition transition = operation();

        Assert.Equal(
            AccountStatusConstants.OpenId,
            account.AccountStatusId);

        Assert.Equal(
            AccountStatusConstants.DormantId,
            transition.PreviousAccountStatusId);

        Assert.Equal(
            AccountStatusConstants.OpenId,
            transition.NewAccountStatusId);

        Assert.Equal(before.AccountId, account.AccountId);

        Assert.Equal(
            before.AccountNumber,
            account.AccountNumber);

        Assert.Same(before.Product, account.Product);

        Assert.Equal(before.Balance, account.Balance);

        Assert.Equal(before.CreatedAt, account.CreatedAt);

        Assert.Equal(
            before.ProductEffectiveFrom,
            account.ProductEffectiveFrom);

        Assert.Equal(
            transition.EffectiveAt,
            account.StatusEffectiveFrom);

        Assert.Equal(
            transition.EffectiveAt,
            account.UpdatedAt);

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

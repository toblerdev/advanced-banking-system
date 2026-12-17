using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.Services;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public class AccountRestrictionTerminationTests
{
    public static IEnumerable<object[]> BlockingFlagCases()
    {
        for (int mask = 1; mask <= 63; mask++)
        {
            bool shouldBlock = (mask & 16) != 0;

            yield return
            [
                AccountRestrictionOperation.AccountClosure,
                mask,
                shouldBlock
            ];

            yield return
            [
                AccountRestrictionOperation.AccountCancellation,
                mask,
                shouldBlock
            ];
        }
    }

    [Theory]
    [MemberData(nameof(BlockingFlagCases))]
    public void Evaluate_RespectsAllRestrictionFlagCombinations(
        AccountRestrictionOperation operation,
        int mask,
        bool shouldBlock)
    {
        BankAccount account = CreateAccount(operation);

        AccountClosureRestrictionClearance clearance =
            Evaluate(
                account,
                operation,
                CreateRestrictedSnapshot(mask));

        Assert.Equal(
            account.AccountId,
            clearance.AccountId);

        Assert.Equal(
            AccountLifecycleTestData.EffectiveAt,
            clearance.VerifiedAt);

        Assert.Equal(
            shouldBlock,
            clearance.HasClosureBlockingRestriction);

        Assert.True(clearance.IsComplete);
        Assert.True(clearance.IsVerified);
    }

    [Theory]
    [InlineData(AccountRestrictionOperation.AccountClosure)]
    [InlineData(AccountRestrictionOperation.AccountCancellation)]
    public void Evaluate_EmptyAuthoritativeSnapshot_ProducesClearEvidence(
        AccountRestrictionOperation operation)
    {
        BankAccount account = CreateAccount(operation);

        var before =
            AccountLifecycleTestData.CaptureState(account);

        AccountClosureRestrictionClearance clearance =
            Evaluate(
                account,
                operation,
                CreateSnapshot());

        Assert.False(
            clearance.HasClosureBlockingRestriction);

        Assert.True(clearance.IsComplete);
        Assert.True(clearance.IsVerified);

        Assert.Equal(
            account.AccountId,
            clearance.AccountId);

        Assert.Equal(
            AccountLifecycleTestData.EffectiveAt,
            clearance.VerifiedAt);

        Assert.Equal(
            before,
            AccountLifecycleTestData.CaptureState(account));
    }

    [Theory]
    [InlineData(AccountRestrictionOperation.AccountClosure)]
    [InlineData(AccountRestrictionOperation.AccountCancellation)]
    public void Evaluate_RetiredBlockingType_ProducesBlockingEvidence(
        AccountRestrictionOperation operation)
    {
        AccountClosureRestrictionClearance clearance =
            Evaluate(
                CreateAccount(operation),
                operation,
                CreateRestrictedSnapshot(
                    mask: 16,
                    isAssignable: false));

        Assert.True(
            clearance.HasClosureBlockingRestriction);

        Assert.True(clearance.IsComplete);
        Assert.True(clearance.IsVerified);
    }

    [Theory]
    [InlineData(AccountRestrictionOperation.AccountClosure)]
    [InlineData(AccountRestrictionOperation.AccountCancellation)]
    public void Evaluate_RetiredUnrelatedType_ProducesClearEvidence(
        AccountRestrictionOperation operation)
    {
        AccountClosureRestrictionClearance clearance =
            Evaluate(
                CreateAccount(operation),
                operation,
                CreateRestrictedSnapshot(
                    mask: 47,
                    isAssignable: false));

        Assert.False(
            clearance.HasClosureBlockingRestriction);
    }

    [Theory]
    [InlineData(AccountRestrictionOperation.AccountClosure)]
    [InlineData(AccountRestrictionOperation.AccountCancellation)]
    public void Evaluate_NormalizesVerificationTimestamp(
        AccountRestrictionOperation operation)
    {
        DateTimeOffset localTimestamp =
            AccountLifecycleTestData.EffectiveAt
                .ToOffset(TimeSpan.FromHours(8));

        AccountClosureRestrictionClearance clearance =
            AccountClosureRestrictionClearanceEvaluator.Evaluate(
                CreateAccount(operation),
                operation,
                CreateSnapshot(),
                localTimestamp);

        Assert.Equal(
            AccountLifecycleTestData.EffectiveAt,
            clearance.VerifiedAt);

        Assert.Equal(
            TimeSpan.Zero,
            clearance.VerifiedAt.Offset);
    }

    [Theory]
    [InlineData(AccountRestrictionOperation.Unspecified)]
    [InlineData(AccountRestrictionOperation.Deposit)]
    [InlineData(AccountRestrictionOperation.Withdrawal)]
    [InlineData(AccountRestrictionOperation.TransferIn)]
    [InlineData(AccountRestrictionOperation.TransferOut)]
    [InlineData(AccountRestrictionOperation.OwnershipChange)]
    [InlineData((AccountRestrictionOperation)999)]
    public void Evaluate_RejectsNonTerminationOperations(
        AccountRestrictionOperation operation)
    {
        ArgumentOutOfRangeException exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => Evaluate(
                    AccountLifecycleTestData.CreateAccount(),
                    operation,
                    CreateSnapshot()));

        Assert.Equal("operation", exception.ParamName);
    }

    [Fact]
    public void Evaluate_RejectsNullAccount()
    {
        ArgumentNullException exception =
            Assert.Throws<ArgumentNullException>(
                () => Evaluate(
                    null!,
                    AccountRestrictionOperation.AccountClosure,
                    CreateSnapshot()));

        Assert.Equal("account", exception.ParamName);
    }

    [Fact]
    public void Evaluate_RejectsNullSnapshot()
    {
        ArgumentNullException exception =
            Assert.Throws<ArgumentNullException>(
                () => Evaluate(
                    AccountLifecycleTestData.CreateAccount(),
                    AccountRestrictionOperation.AccountClosure,
                    null!));

        Assert.Equal("snapshot", exception.ParamName);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public void Evaluate_RejectsIncompleteOrUnverifiedSnapshot(
        bool isComplete,
        bool isVerified)
    {
        AssertIndeterminate(
            CreateSnapshot(
                isComplete: isComplete,
                isVerified: isVerified));
    }

    [Fact]
    public void Evaluate_RejectsDifferentAccountSnapshot()
    {
        AssertIndeterminate(
            CreateSnapshot(
                accountId:
                    AccountLifecycleTestData.AccountId + 1L));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void Evaluate_RejectsMismatchedSnapshotTimestamp(
        int offsetSeconds)
    {
        AssertIndeterminate(
            CreateSnapshot(
                effectiveAt:
                    AccountLifecycleTestData.EffectiveAt
                        .AddSeconds(offsetSeconds)));
    }

    [Fact]
    public void Evaluate_RejectsMissingRestrictionType()
    {
        AssertIndeterminate(
            CreateSnapshot(
                restrictions: [CreateRestriction()]));
    }

    [Fact]
    public void Evaluate_RejectsConflictingRestrictionTypes()
    {
        AssertIndeterminate(
            CreateSnapshot(
                restrictions: [CreateRestriction()],
                restrictionTypes:
                [
                    CreateType(16),
                    CreateType(1)
                ]));
    }

    [Fact]
    public void Evaluate_RejectsDuplicateRestrictionIdentity()
    {
        AccountRestriction restriction = CreateRestriction();

        AssertIndeterminate(
            CreateSnapshot(
                restrictions: [restriction, restriction],
                restrictionTypes: [CreateType(16)]));
    }

    [Fact]
    public void Evaluate_RejectsFutureEffectiveRestriction()
    {
        AccountRestriction restriction =
            AccountRestrictionTestData.CreateRestriction(
                accountId: AccountLifecycleTestData.AccountId,
                effectiveFrom:
                    AccountLifecycleTestData.EffectiveAt
                        .AddTicks(1));

        AssertIndeterminate(
            CreateSnapshot(
                restrictions: [restriction],
                restrictionTypes: [CreateType(16)]));
    }

    [Theory]
    [InlineData(AccountRestrictionOperation.AccountClosure)]
    [InlineData(AccountRestrictionOperation.AccountCancellation)]
    public void Terminate_ClearSnapshot_AllowsTermination(
        AccountRestrictionOperation operation)
    {
        BankAccount account = CreateAccount(operation);

        Terminate(
            account,
            operation,
            CreateSnapshot());

        long expectedStatus =
            operation ==
                AccountRestrictionOperation.AccountCancellation
                ? AccountStatusConstants.CancelledId
                : AccountStatusConstants.ClosedId;

        Assert.Equal(
            expectedStatus,
            account.AccountStatusId);

        Assert.Equal(0.00m, account.Balance);

        Assert.Equal(
            AccountLifecycleTestData.EffectiveAt,
            account.StatusEffectiveFrom);

        Assert.Equal(
            AccountLifecycleTestData.EffectiveAt,
            account.UpdatedAt);
    }

    [Theory]
    [InlineData(AccountRestrictionOperation.AccountClosure)]
    [InlineData(AccountRestrictionOperation.AccountCancellation)]
    public void Terminate_UnrelatedRestrictions_DoNotPreventTermination(
        AccountRestrictionOperation operation)
    {
        BankAccount account = CreateAccount(operation);

        Terminate(
            account,
            operation,
            CreateRestrictedSnapshot(mask: 47));

        Assert.Equal(
            operation ==
                AccountRestrictionOperation.AccountCancellation
                ? AccountStatusConstants.CancelledId
                : AccountStatusConstants.ClosedId,
            account.AccountStatusId);
    }

    [Theory]
    [InlineData(AccountRestrictionOperation.AccountClosure, true)]
    [InlineData(AccountRestrictionOperation.AccountClosure, false)]
    [InlineData(AccountRestrictionOperation.AccountCancellation, true)]
    [InlineData(AccountRestrictionOperation.AccountCancellation, false)]
    public void Terminate_BlockingRestriction_PreventsTermination(
        AccountRestrictionOperation operation,
        bool isAssignable)
    {
        BankAccount account = CreateAccount(operation);

        var before =
            AccountLifecycleTestData.CaptureState(account);

        AccountRestriction restriction = CreateRestriction();

        AccountRestrictionSnapshot snapshot =
            CreateSnapshot(
                restrictions: [restriction],
                restrictionTypes:
                [
                    CreateType(
                        mask: 16,
                        isAssignable: isAssignable)
                ]);

        AccountClosureRestrictionClearance clearance =
            Evaluate(account, operation, snapshot);

        Assert.True(
            clearance.HasClosureBlockingRestriction);

        Assert.Throws<InvalidOperationException>(
            () => TerminateWithClearance(
                account,
                operation,
                clearance));

        Assert.Equal(
            before,
            AccountLifecycleTestData.CaptureState(account));

        Assert.Same(
            restriction,
            Assert.Single(snapshot.Restrictions));
    }

    [Theory]
    [InlineData(AccountRestrictionOperation.AccountClosure, false, true)]
    [InlineData(AccountRestrictionOperation.AccountClosure, true, false)]
    [InlineData(AccountRestrictionOperation.AccountClosure, false, false)]
    [InlineData(AccountRestrictionOperation.AccountCancellation, false, true)]
    [InlineData(AccountRestrictionOperation.AccountCancellation, true, false)]
    [InlineData(AccountRestrictionOperation.AccountCancellation, false, false)]
    public void Terminate_IndeterminateSnapshot_PreventsTermination(
        AccountRestrictionOperation operation,
        bool isComplete,
        bool isVerified)
    {
        BankAccount account = CreateAccount(operation);

        var before =
            AccountLifecycleTestData.CaptureState(account);

        Assert.Throws<InvalidOperationException>(
            () => Terminate(
                account,
                operation,
                CreateSnapshot(
                    isComplete: isComplete,
                    isVerified: isVerified)));

        Assert.Equal(
            before,
            AccountLifecycleTestData.CaptureState(account));
    }

    [Theory]
    [InlineData(AccountRestrictionOperation.AccountClosure)]
    [InlineData(AccountRestrictionOperation.AccountCancellation)]
    public void Terminate_ClearRestrictions_DoNotOverrideFinancialRules(
        AccountRestrictionOperation operation)
    {
        BankAccount account = CreateAccount(operation);

        var before =
            AccountLifecycleTestData.CaptureState(account);

        AccountClosureRestrictionClearance clearance =
            Evaluate(
                account,
                operation,
                CreateSnapshot());

        Assert.False(
            clearance.HasClosureBlockingRestriction);

        AccountClosureFinancialClearance financial =
            AccountLifecycleTestData.CreateFinancialClearance(
                hasPendingFinancialTransactions: true);

        Assert.Throws<InvalidOperationException>(
            () => TerminateWithClearance(
                account,
                operation,
                clearance,
                financial));

        Assert.Equal(
            before,
            AccountLifecycleTestData.CaptureState(account));
    }

    [Fact]
    public void Close_ClearRestrictions_DoNotOverrideLifecycleRules()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Pending);

        var before =
            AccountLifecycleTestData.CaptureState(account);

        Assert.Throws<InvalidOperationException>(
            () => Terminate(
                account,
                AccountRestrictionOperation.AccountClosure,
                CreateSnapshot()));

        Assert.Equal(
            before,
            AccountLifecycleTestData.CaptureState(account));
    }

    [Fact]
    public void Cancel_ClearRestrictions_DoNotOverrideLifecycleRules()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: AccountStatus.Open);

        var before =
            AccountLifecycleTestData.CaptureState(account);

        Assert.Throws<InvalidOperationException>(
            () => Terminate(
                account,
                AccountRestrictionOperation.AccountCancellation,
                CreateSnapshot()));

        Assert.Equal(
            before,
            AccountLifecycleTestData.CaptureState(account));
    }

    private static void AssertIndeterminate(
        AccountRestrictionSnapshot snapshot)
    {
        AccountRestrictionOperation[] operations =
        [
            AccountRestrictionOperation.AccountClosure,
            AccountRestrictionOperation.AccountCancellation
        ];

        foreach (AccountRestrictionOperation operation in operations)
        {
            BankAccount account = CreateAccount(operation);

            var before =
                AccountLifecycleTestData.CaptureState(account);

            Assert.Throws<InvalidOperationException>(
                () => Evaluate(
                    account,
                    operation,
                    snapshot));

            Assert.Equal(
                before,
                AccountLifecycleTestData.CaptureState(account));
        }
    }

    private static BankAccount CreateAccount(
        AccountRestrictionOperation operation)
    {
        return AccountLifecycleTestData.CreateAccount(
            status:
                operation ==
                    AccountRestrictionOperation.AccountCancellation
                    ? AccountStatus.Pending
                    : AccountStatus.Open);
    }

    private static AccountRestriction CreateRestriction()
    {
        return AccountRestrictionTestData.CreateRestriction(
            accountId: AccountLifecycleTestData.AccountId,
            effectiveFrom: AccountLifecycleTestData.Timestamp);
    }

    private static RestrictionType CreateType(
        int mask,
        bool isAssignable = true)
    {
        return AccountRestrictionTestData.CreateType(
            mask: mask,
            isAssignable: isAssignable,
            effectiveFrom: AccountLifecycleTestData.Timestamp);
    }

    private static AccountRestrictionSnapshot
        CreateRestrictedSnapshot(
            int mask,
            bool isAssignable = true)
    {
        return CreateSnapshot(
            restrictions: [CreateRestriction()],
            restrictionTypes:
            [
                CreateType(mask, isAssignable)
            ]);
    }

    private static AccountRestrictionSnapshot CreateSnapshot(
        long accountId = AccountLifecycleTestData.AccountId,
        DateTimeOffset? effectiveAt = null,
        AccountRestriction[]? restrictions = null,
        RestrictionType[]? restrictionTypes = null,
        bool isComplete = true,
        bool isVerified = true)
    {
        return new AccountRestrictionSnapshot(
            accountId,
            effectiveAt ??
                AccountLifecycleTestData.EffectiveAt,
            restrictions ?? [],
            restrictionTypes ?? [],
            isComplete,
            isVerified);
    }

    private static AccountClosureRestrictionClearance Evaluate(
        BankAccount account,
        AccountRestrictionOperation operation,
        AccountRestrictionSnapshot snapshot)
    {
        return AccountClosureRestrictionClearanceEvaluator.Evaluate(
            account,
            operation,
            snapshot,
            AccountLifecycleTestData.EffectiveAt);
    }

    private static AccountLifecycleTransition Terminate(
        BankAccount account,
        AccountRestrictionOperation operation,
        AccountRestrictionSnapshot snapshot)
    {
        AccountClosureRestrictionClearance clearance =
            Evaluate(account, operation, snapshot);

        return TerminateWithClearance(
            account,
            operation,
            clearance);
    }

    private static AccountLifecycleTransition
        TerminateWithClearance(
            BankAccount account,
            AccountRestrictionOperation operation,
            AccountClosureRestrictionClearance clearance,
            AccountClosureFinancialClearance? financial = null)
    {
        financial ??=
            AccountLifecycleTestData.CreateFinancialClearance();

        AccountLifecycleRelationshipSnapshot relationships =
            AccountLifecycleTestData.CreateSnapshot();

        AccountLifecycleChangeContext context =
            AccountLifecycleTestData.CreateContext();

        return operation ==
            AccountRestrictionOperation.AccountCancellation
                ? account.Cancel(
                    relationships,
                    financial,
                    clearance,
                    context)
                : account.Close(
                    relationships,
                    financial,
                    clearance,
                    context);
    }
}

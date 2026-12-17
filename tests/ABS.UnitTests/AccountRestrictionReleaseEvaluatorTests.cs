using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.Services;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public class AccountRestrictionReleaseEvaluatorTests
{
    [Theory]
    [InlineData(AccountStatusConstants.PendingId, true)]
    [InlineData(AccountStatusConstants.OpenId, true)]
    [InlineData(AccountStatusConstants.DormantId, true)]
    [InlineData(AccountStatusConstants.ClosedId, true)]
    [InlineData(AccountStatusConstants.CancelledId, true)]
    [InlineData(AccountStatusConstants.PendingId, false)]
    [InlineData(AccountStatusConstants.OpenId, false)]
    [InlineData(AccountStatusConstants.DormantId, false)]
    [InlineData(AccountStatusConstants.ClosedId, false)]
    [InlineData(AccountStatusConstants.CancelledId, false)]
    public void Evaluate_AllowsReleaseAcrossAccountStatuses(
        long accountStatusId,
        bool isAssignable)
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount(
                status:
                    AccountRestrictionTestData.GetStatus(
                        accountStatusId));

        RestrictionType restrictionType =
            AccountRestrictionTestData.CreateType(
                isAssignable: isAssignable);

        AccountRestriction restriction =
            AccountRestrictionTestData.CreateRestriction();

        var accountBefore =
            AccountRestrictionTestData.CaptureAccountState(
                account);

        var typeBefore =
            AccountRestrictionTestData.CaptureTypeState(
                restrictionType);

        var restrictionBefore = CaptureState(restriction);

        AccountRestrictionArchivalInstruction instruction =
            Evaluate(
                account,
                restriction.AccountRestrictionId,
                CreateSnapshot(
                    restrictions: [restriction],
                    restrictionTypes: [restrictionType]));

        Assert.Equal(
            restriction.AccountRestrictionId,
            instruction.AccountRestrictionId);

        Assert.Equal(
            accountBefore,
            AccountRestrictionTestData.CaptureAccountState(
                account));

        Assert.Equal(
            typeBefore,
            AccountRestrictionTestData.CaptureTypeState(
                restrictionType));

        Assert.Equal(
            restrictionBefore,
            CaptureState(restriction));
    }

    [Fact]
    public void Evaluate_PreservesAssignmentAndReleaseMetadata()
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount();

        AccountRestriction restriction =
            AccountRestrictionTestData.CreateRestriction(
                reason: "Original assignment reason");

        AccountRestrictionChangeContext context =
            AccountRestrictionTestData.CreateContext(
                actorId: 987L,
                changeReason: "  Authorized release  ",
                effectiveAt:
                    AccountRestrictionTestData.EffectiveAt
                        .ToOffset(TimeSpan.FromHours(8)));

        AccountRestrictionArchivalInstruction instruction =
            Evaluate(
                account,
                restriction.AccountRestrictionId,
                CreateSnapshot(
                    restrictions: [restriction]),
                context);

        Assert.Equal(
            restriction.AccountRestrictionId,
            instruction.AccountRestrictionId);

        Assert.Equal(
            restriction.AccountId,
            instruction.AccountId);

        Assert.Equal(
            restriction.RestrictionTypeId,
            instruction.RestrictionTypeId);

        Assert.Equal(
            "Original assignment reason",
            instruction.Reason);

        Assert.Equal(
            restriction.EffectiveFrom,
            instruction.EffectiveFrom);

        Assert.Equal(
            context.EffectiveAt,
            instruction.EffectiveTo);

        Assert.Equal(
            TimeSpan.Zero,
            instruction.EffectiveTo.Offset);

        Assert.Equal(987L, instruction.ArchivedBy);

        Assert.Equal(
            "Authorized release",
            instruction.ChangeReason);
    }

    [Fact]
    public void Evaluate_SelectsExactRestrictionOfSameType()
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount();

        AccountRestriction first =
            AccountRestrictionTestData.CreateRestriction(
                restrictionId: 1001L,
                reason: "First restriction");

        AccountRestriction second =
            AccountRestrictionTestData.CreateRestriction(
                restrictionId: 1002L,
                reason: "Second restriction");

        AccountRestrictionSnapshot snapshot =
            CreateSnapshot(
                restrictions: [first, second]);

        var firstBefore = CaptureState(first);
        var secondBefore = CaptureState(second);

        AccountRestrictionArchivalInstruction instruction =
            Evaluate(account, 1002L, snapshot);

        Assert.Equal(
            1002L,
            instruction.AccountRestrictionId);

        Assert.Equal(
            second.RestrictionTypeId,
            instruction.RestrictionTypeId);

        Assert.Equal(
            "Second restriction",
            instruction.Reason);

        Assert.Equal(2, snapshot.Restrictions.Count);

        Assert.Equal(firstBefore, CaptureState(first));
        Assert.Equal(secondBefore, CaptureState(second));
    }

    [Fact]
    public void Evaluate_DoesNotRemoveOrDisableRestriction()
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount();

        AccountRestriction restriction =
            AccountRestrictionTestData.CreateRestriction();

        AccountRestrictionSnapshot snapshot =
            CreateSnapshot(
                restrictions: [restriction]);

        AccountRestrictionArchivalInstruction instruction =
            Evaluate(
                account,
                restriction.AccountRestrictionId,
                snapshot);

        AccountRestrictionEvaluationResult result =
            AccountRestrictionEvaluator.Evaluate(
                account,
                AccountRestrictionOperation.Deposit,
                snapshot,
                AccountRestrictionTestData.EffectiveAt);

        Assert.Single(snapshot.Restrictions);

        Assert.Equal(
            AccountRestrictionEvaluationStatus.Blocked,
            result.Status);

        Assert.Equal(
            instruction.AccountRestrictionId,
            Assert.Single(result.BlockingRestrictionIds));
    }

    [Fact]
    public void Evaluate_RemainingSameTypeRestrictionStillBlocks()
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount();

        AccountRestriction first =
            AccountRestrictionTestData.CreateRestriction(
                restrictionId: 1001L);

        AccountRestriction second =
            AccountRestrictionTestData.CreateRestriction(
                restrictionId: 1002L);

        AccountRestrictionArchivalInstruction instruction =
            Evaluate(
                account,
                first.AccountRestrictionId,
                CreateSnapshot(
                    restrictions: [first, second]));

        // Synthetic authoritative snapshot after a future
        // successful persistence operation.
        AccountRestrictionSnapshot remainingSnapshot =
            CreateSnapshot(
                restrictions: [second]);

        AccountRestrictionEvaluationResult result =
            AccountRestrictionEvaluator.Evaluate(
                account,
                AccountRestrictionOperation.Deposit,
                remainingSnapshot,
                AccountRestrictionTestData.EffectiveAt);

        Assert.Equal(
            first.AccountRestrictionId,
            instruction.AccountRestrictionId);

        Assert.Equal(
            AccountRestrictionEvaluationStatus.Blocked,
            result.Status);

        Assert.Equal(
            second.AccountRestrictionId,
            Assert.Single(result.BlockingRestrictionIds));
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(long.MinValue)]
    public void Evaluate_RejectsInvalidRestrictionIdentity(
        long restrictionId)
    {
        ArgumentOutOfRangeException exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => Evaluate(
                    AccountRestrictionTestData.CreateAccount(),
                    restrictionId,
                    CreateSnapshot()));

        Assert.Equal(
            "accountRestrictionId",
            exception.ParamName);
    }

    [Fact]
    public void Evaluate_RejectsUnassignedAccount()
    {
        BankAccount existing =
            AccountRestrictionTestData.CreateAccount();

        BankAccount account = BankAccount.Create(
            "8102",
            existing.Product,
            AccountRestrictionTestData.Timestamp);

        ArgumentException exception =
            Assert.Throws<ArgumentException>(
                () => Evaluate(
                    account,
                    AccountRestrictionTestData.RestrictionId,
                    CreateSnapshot()));

        Assert.Equal("account", exception.ParamName);
    }

    [Fact]
    public void Evaluate_RejectsNullAccount()
    {
        ArgumentNullException exception =
            Assert.Throws<ArgumentNullException>(
                () => AccountRestrictionReleaseEvaluator.Evaluate(
                    null!,
                    AccountRestrictionTestData.RestrictionId,
                    CreateSnapshot(),
                    AccountRestrictionTestData.CreateContext()));

        Assert.Equal("account", exception.ParamName);
    }

    [Fact]
    public void Evaluate_RejectsNullSnapshot()
    {
        ArgumentNullException exception =
            Assert.Throws<ArgumentNullException>(
                () => AccountRestrictionReleaseEvaluator.Evaluate(
                    AccountRestrictionTestData.CreateAccount(),
                    AccountRestrictionTestData.RestrictionId,
                    null!,
                    AccountRestrictionTestData.CreateContext()));

        Assert.Equal("snapshot", exception.ParamName);
    }

    [Fact]
    public void Evaluate_RejectsNullChangeContext()
    {
        ArgumentNullException exception =
            Assert.Throws<ArgumentNullException>(
                () => AccountRestrictionReleaseEvaluator.Evaluate(
                    AccountRestrictionTestData.CreateAccount(),
                    AccountRestrictionTestData.RestrictionId,
                    CreateSnapshot(),
                    null!));

        Assert.Equal("changeContext", exception.ParamName);
    }

    [Fact]
    public void Evaluate_RejectsMissingRestriction()
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount();

        var before =
            AccountRestrictionTestData.CaptureAccountState(
                account);

        Assert.Throws<InvalidOperationException>(
            () => Evaluate(
                account,
                AccountRestrictionTestData.RestrictionId,
                CreateSnapshot(restrictions: [])));

        Assert.Equal(
            before,
            AccountRestrictionTestData.CaptureAccountState(
                account));
    }

    [Fact]
    public void Evaluate_RejectsReleaseWhenOtherRestrictionsExist()
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount();

        AccountRestriction other =
            AccountRestrictionTestData.CreateRestriction(
                restrictionId: 2001L);

        var before = CaptureState(other);

        Assert.Throws<InvalidOperationException>(
            () => Evaluate(
                account,
                1001L,
                CreateSnapshot(restrictions: [other])));

        Assert.Equal(before, CaptureState(other));
    }

    [Fact]
    public void Evaluate_RejectsSubsequentReleaseAfterRemoval()
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount();

        AccountRestriction restriction =
            AccountRestrictionTestData.CreateRestriction();

        AccountRestrictionArchivalInstruction instruction =
            Evaluate(
                account,
                restriction.AccountRestrictionId,
                CreateSnapshot(
                    restrictions: [restriction]));

        DateTimeOffset later =
            instruction.EffectiveTo.AddDays(1);

        // Simulated current snapshot after persistence.
        AccountRestrictionSnapshot currentSnapshot =
            CreateSnapshot(
                effectiveAt: later,
                restrictions: []);

        Assert.Throws<InvalidOperationException>(
            () => Evaluate(
                account,
                instruction.AccountRestrictionId,
                currentSnapshot,
                AccountRestrictionTestData.CreateContext(
                    effectiveAt: later)));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public void Evaluate_RejectsNonAuthoritativeSnapshot(
        bool isComplete,
        bool isVerified)
    {
        AccountRestriction restriction =
            AccountRestrictionTestData.CreateRestriction();

        AssertRejected(
            CreateSnapshot(
                restrictions: [restriction],
                isComplete: isComplete,
                isVerified: isVerified));
    }

    [Fact]
    public void Evaluate_RejectsSnapshotForDifferentAccount()
    {
        AssertRejected(
            CreateSnapshot(
                accountId:
                    AccountRestrictionTestData.AccountId + 1L));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void Evaluate_RejectsSnapshotTimestampMismatch(
        int offsetSeconds)
    {
        AssertRejected(
            CreateSnapshot(
                effectiveAt:
                    AccountRestrictionTestData.EffectiveAt
                        .AddSeconds(offsetSeconds)));
    }

    [Fact]
    public void Evaluate_RejectsForeignAccountRestriction()
    {
        AccountRestriction restriction =
            AccountRestrictionTestData.CreateRestriction(
                accountId:
                    AccountRestrictionTestData.AccountId + 1L);

        AssertRejected(
            CreateSnapshot(
                restrictions: [restriction]));
    }

    [Fact]
    public void Evaluate_RejectsDuplicateRestrictionIdentity()
    {
        AccountRestriction restriction =
            AccountRestrictionTestData.CreateRestriction();

        AssertRejected(
            CreateSnapshot(
                restrictions: [restriction, restriction]));
    }

    [Fact]
    public void Evaluate_RejectsMissingRestrictionType()
    {
        AccountRestriction restriction =
            AccountRestrictionTestData.CreateRestriction();

        AssertRejected(
            CreateSnapshot(
                restrictions: [restriction],
                restrictionTypes: []));
    }

    [Fact]
    public void Evaluate_RejectsConflictingRestrictionTypes()
    {
        RestrictionType first =
            AccountRestrictionTestData.CreateType(mask: 1);

        RestrictionType second =
            AccountRestrictionTestData.CreateType(mask: 2);

        AssertRejected(
            CreateSnapshot(
                restrictionTypes: [first, second]));
    }

    [Fact]
    public void Evaluate_RejectsNullRestrictionEntry()
    {
        AssertRejected(
            CreateSnapshot(
                restrictions: [null!]));
    }

    [Fact]
    public void Evaluate_RejectsNullRestrictionTypeEntry()
    {
        AssertRejected(
            CreateSnapshot(
                restrictionTypes: [null!]));
    }

    [Fact]
    public void Evaluate_RejectsFutureEffectiveRestriction()
    {
        AccountRestriction restriction =
            AccountRestrictionTestData.CreateRestriction(
                effectiveFrom:
                    AccountRestrictionTestData.EffectiveAt
                        .AddTicks(1));

        AssertRejected(
            CreateSnapshot(
                restrictions: [restriction]));
    }

    [Fact]
    public void Evaluate_RejectsFutureEffectiveRestrictionType()
    {
        RestrictionType restrictionType =
            AccountRestrictionTestData.CreateType(
                effectiveFrom:
                    AccountRestrictionTestData.EffectiveAt
                        .AddTicks(1));

        AssertRejected(
            CreateSnapshot(
                restrictionTypes: [restrictionType]));
    }

    [Fact]
    public void Evaluate_RejectsReleaseAtAssignmentTimestamp()
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount();

        AccountRestriction restriction =
            AccountRestrictionTestData.CreateRestriction(
                effectiveFrom:
                    AccountRestrictionTestData.EffectiveAt);

        var accountBefore =
            AccountRestrictionTestData.CaptureAccountState(
                account);

        var restrictionBefore =
            CaptureState(restriction);

        ArgumentException exception =
            Assert.Throws<ArgumentException>(
                () => Evaluate(
                    account,
                    restriction.AccountRestrictionId,
                    CreateSnapshot(
                        restrictions: [restriction])));

        Assert.Equal(
            "changeContext",
            exception.ParamName);

        Assert.Equal(
            accountBefore,
            AccountRestrictionTestData.CaptureAccountState(
                account));

        Assert.Equal(
            restrictionBefore,
            CaptureState(restriction));
    }

    [Fact]
    public void Evaluate_AllowsReleaseOneTickAfterAssignment()
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount();

        AccountRestriction restriction =
            AccountRestrictionTestData.CreateRestriction(
                effectiveFrom:
                    AccountRestrictionTestData.EffectiveAt
                        .AddTicks(-1));

        AccountRestrictionArchivalInstruction instruction =
            Evaluate(
                account,
                restriction.AccountRestrictionId,
                CreateSnapshot(
                    restrictions: [restriction]));

        Assert.Equal(
            TimeSpan.FromTicks(1),
            instruction.EffectiveTo -
                instruction.EffectiveFrom);
    }

    [Fact]
    public void Evaluate_RejectsReleaseBeforeAccountUpdatedAt()
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount(
                updatedAt:
                    AccountRestrictionTestData.EffectiveAt
                        .AddTicks(1));

        var before =
            AccountRestrictionTestData.CaptureAccountState(
                account);

        Assert.Throws<InvalidOperationException>(
            () => Evaluate(
                account,
                AccountRestrictionTestData.RestrictionId,
                CreateSnapshot()));

        Assert.Equal(
            before,
            AccountRestrictionTestData.CaptureAccountState(
                account));
    }

    private static AccountRestrictionArchivalInstruction Evaluate(
        BankAccount account,
        long restrictionId,
        AccountRestrictionSnapshot snapshot,
        AccountRestrictionChangeContext? context = null)
    {
        return AccountRestrictionReleaseEvaluator.Evaluate(
            account,
            restrictionId,
            snapshot,
            context ??
                AccountRestrictionTestData.CreateContext());
    }

    private static AccountRestrictionSnapshot CreateSnapshot(
        long accountId =
            AccountRestrictionTestData.AccountId,
        DateTimeOffset? effectiveAt = null,
        AccountRestriction[]? restrictions = null,
        RestrictionType[]? restrictionTypes = null,
        bool isComplete = true,
        bool isVerified = true)
    {
        return new AccountRestrictionSnapshot(
            accountId,
            effectiveAt ??
                AccountRestrictionTestData.EffectiveAt,
            restrictions ??
            [
                AccountRestrictionTestData.CreateRestriction()
            ],
            restrictionTypes ??
            [
                AccountRestrictionTestData.CreateType()
            ],
            isComplete,
            isVerified);
    }

    private static void AssertRejected(
        AccountRestrictionSnapshot snapshot)
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount();

        var before =
            AccountRestrictionTestData.CaptureAccountState(
                account);

        Assert.Throws<InvalidOperationException>(
            () => Evaluate(
                account,
                AccountRestrictionTestData.RestrictionId,
                snapshot));

        Assert.Equal(
            before,
            AccountRestrictionTestData.CaptureAccountState(
                account));
    }

    private static (
        long AccountRestrictionId,
        long AccountId,
        long RestrictionTypeId,
        DateTimeOffset EffectiveFrom,
        string Reason)
        CaptureState(AccountRestriction restriction)
    {
        return (
            restriction.AccountRestrictionId,
            restriction.AccountId,
            restriction.RestrictionTypeId,
            restriction.EffectiveFrom,
            restriction.Reason);
    }
}

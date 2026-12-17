using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.Services;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public class AccountRestrictionEvaluatorValidationTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void Evaluate_InadequateEmptySnapshotIsIndeterminate(
        bool isComplete,
        bool isVerified)
    {
        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                isComplete: isComplete,
                isVerified: isVerified);

        AssertIndeterminate(snapshot);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void Evaluate_InadequateNonemptySnapshotIsIndeterminate(
        bool isComplete,
        bool isVerified)
    {
        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                restrictions:
                [
                    AccountRestrictionTestData.CreateRestriction()
                ],
                restrictionTypes:
                [
                    AccountRestrictionTestData.CreateType()
                ],
                isComplete: isComplete,
                isVerified: isVerified);

        AssertIndeterminate(snapshot);
    }

    [Fact]
    public void Evaluate_RejectsSnapshotForDifferentAccount()
    {
        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                accountId: 8102L);

        AssertIndeterminate(snapshot);
    }

    [Fact]
    public void Evaluate_RejectsRestrictionForDifferentAccount()
    {
        AccountRestriction restriction =
            AccountRestrictionTestData.CreateRestriction(
                accountId: 8102L);

        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                restrictions: [restriction],
                restrictionTypes:
                [
                    AccountRestrictionTestData.CreateType()
                ]);

        AssertIndeterminate(snapshot);
    }

    [Fact]
    public void Evaluate_RejectsMissingTypeDefinition()
    {
        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                restrictions:
                [
                    AccountRestrictionTestData.CreateRestriction()
                ],
                restrictionTypes: []);

        AssertIndeterminate(snapshot);
    }

    [Fact]
    public void Evaluate_RejectsUnrelatedTypeDefinition()
    {
        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                restrictions:
                [
                    AccountRestrictionTestData.CreateRestriction()
                ],
                restrictionTypes:
                [
                    AccountRestrictionTestData.CreateType(
                        restrictionTypeId: 9102L)
                ]);

        AssertIndeterminate(snapshot);
    }

    [Fact]
    public void Evaluate_RejectsDuplicateRestrictionIdentity()
    {
        AccountRestriction restriction =
            AccountRestrictionTestData.CreateRestriction();

        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                restrictions:
                [
                    restriction,
                    restriction
                ],
                restrictionTypes:
                [
                    AccountRestrictionTestData.CreateType()
                ]);

        AssertIndeterminate(snapshot);
    }

    [Fact]
    public void Evaluate_RejectsConflictingRestrictionIdentity()
    {
        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                restrictions:
                [
                    AccountRestrictionTestData.CreateRestriction(
                        restrictionId: 1001L,
                        reason: "First reason"),

                    AccountRestrictionTestData.CreateRestriction(
                        restrictionId: 1001L,
                        reason: "Conflicting reason")
                ],
                restrictionTypes:
                [
                    AccountRestrictionTestData.CreateType()
                ]);

        AssertIndeterminate(snapshot);
    }

    [Theory]
    [InlineData(1, 2)]
    [InlineData(1, 3)]
    [InlineData(16, 32)]
    public void Evaluate_RejectsConflictingTypeFlags(
        int firstMask,
        int secondMask)
    {
        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                restrictions:
                [
                    AccountRestrictionTestData.CreateRestriction()
                ],
                restrictionTypes:
                [
                    AccountRestrictionTestData.CreateType(
                        mask: firstMask),

                    AccountRestrictionTestData.CreateType(
                        mask: secondMask)
                ]);

        AssertIndeterminate(snapshot);
    }

    [Fact]
    public void Evaluate_RejectsConflictingTypeAssignability()
    {
        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                restrictions:
                [
                    AccountRestrictionTestData.CreateRestriction()
                ],
                restrictionTypes:
                [
                    AccountRestrictionTestData.CreateType(
                        isAssignable: true),

                    AccountRestrictionTestData.CreateType(
                        isAssignable: false)
                ]);

        AssertIndeterminate(snapshot);
    }

    [Fact]
    public void Evaluate_RejectsConflictingTypeVersions()
    {
        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                restrictions:
                [
                    AccountRestrictionTestData.CreateRestriction()
                ],
                restrictionTypes:
                [
                    AccountRestrictionTestData.CreateType(
                        effectiveFrom:
                            AccountRestrictionTestData.Timestamp),

                    AccountRestrictionTestData.CreateType(
                        effectiveFrom:
                            AccountRestrictionTestData.EffectiveAt)
                ]);

        AssertIndeterminate(snapshot);
    }

    [Fact]
    public void Evaluate_RejectsConflictingTypeDescriptions()
    {
        RestrictionType original =
            AccountRestrictionTestData.CreateType();

        RestrictionType conflicting =
            RestrictionType.Reconstitute(
                restrictionTypeId:
                    original.RestrictionTypeId,

                restrictionCode:
                    original.RestrictionCode,

                description:
                    "Conflicting definition",

                effectiveFrom:
                    original.EffectiveFrom,

                createdAt:
                    original.CreatedAt,

                updatedAt:
                    original.UpdatedAt,

                blockDeposits: true,
                blockWithdrawals: false,
                blockTransfersIn: false,
                blockTransfersOut: false,
                blockAccountClosure: false,
                blockOwnershipChanges: false,
                isAssignable: true);

        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                restrictions:
                [
                    AccountRestrictionTestData.CreateRestriction()
                ],
                restrictionTypes:
                [
                    original,
                    conflicting
                ]);

        AssertIndeterminate(snapshot);
    }

    [Fact]
    public void Evaluate_RejectsNullRestrictionEntry()
    {
        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                restrictions: [null!]);

        AssertIndeterminate(snapshot);
    }

    [Fact]
    public void Evaluate_RejectsNullRestrictionTypeEntry()
    {
        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                restrictionTypes: [null!]);

        AssertIndeterminate(snapshot);
    }

    [Fact]
    public void Evaluate_RejectsUnpersistedRestriction()
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount();

        RestrictionType restrictionType =
            AccountRestrictionTestData.CreateType();

        AccountRestriction restriction =
            AccountRestriction.Create(
                account,
                restrictionType,
                "Synthetic assignment",
                AccountRestrictionTestData.CreateContext());

        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                restrictions: [restriction],
                restrictionTypes: [restrictionType]);

        AssertIndeterminate(snapshot, account);
    }

    [Fact]
    public void Evaluate_RejectsUnpersistedRestrictionType()
    {
        RestrictionType restrictionType =
            RestrictionType.Create(
                restrictionCode: "TEST",
                description: "Unpersisted restriction type",
                timestamp:
                    AccountRestrictionTestData.Timestamp,
                blockDeposits: true,
                blockWithdrawals: false,
                blockTransfersIn: false,
                blockTransfersOut: false,
                blockAccountClosure: false,
                blockOwnershipChanges: false);

        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                restrictionTypes: [restrictionType]);

        AssertIndeterminate(snapshot);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void Evaluate_RejectsMismatchedSnapshotTimestamp(
        int tickOffset)
    {
        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                effectiveAt:
                    AccountRestrictionTestData.EffectiveAt
                        .AddTicks(tickOffset));

        AssertIndeterminate(snapshot);
    }

    [Fact]
    public void Evaluate_RejectsFutureEffectiveRestriction()
    {
        AccountRestriction restriction =
            AccountRestrictionTestData.CreateRestriction(
                effectiveFrom:
                    AccountRestrictionTestData.EffectiveAt
                        .AddTicks(1));

        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                restrictions: [restriction],
                restrictionTypes:
                [
                    AccountRestrictionTestData.CreateType()
                ]);

        AssertIndeterminate(snapshot);
    }

    [Fact]
    public void Evaluate_RejectsRestrictionPredatingAccount()
    {
        AccountRestriction restriction =
            AccountRestrictionTestData.CreateRestriction(
                effectiveFrom:
                    AccountRestrictionTestData.Timestamp
                        .AddTicks(-1));

        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                restrictions: [restriction],
                restrictionTypes:
                [
                    AccountRestrictionTestData.CreateType()
                ]);

        AssertIndeterminate(snapshot);
    }

    [Fact]
    public void Evaluate_RejectsFutureEffectiveRestrictionType()
    {
        RestrictionType restrictionType =
            AccountRestrictionTestData.CreateType(
                effectiveFrom:
                    AccountRestrictionTestData.EffectiveAt
                        .AddTicks(1));

        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                restrictions:
                [
                    AccountRestrictionTestData.CreateRestriction()
                ],
                restrictionTypes: [restrictionType]);

        AssertIndeterminate(snapshot);
    }

    [Fact]
    public void Evaluate_RejectsTypeUpdatedAfterEvaluation()
    {
        RestrictionType restrictionType =
            RestrictionType.Reconstitute(
                restrictionTypeId:
                    AccountRestrictionTestData.RestrictionTypeId,

                restrictionCode: "TEST-RESTRICTION",

                description: "Future update",

                effectiveFrom:
                    AccountRestrictionTestData.Timestamp,

                createdAt:
                    AccountRestrictionTestData.Timestamp,

                updatedAt:
                    AccountRestrictionTestData.EffectiveAt
                        .AddTicks(1),

                blockDeposits: true,
                blockWithdrawals: false,
                blockTransfersIn: false,
                blockTransfersOut: false,
                blockAccountClosure: false,
                blockOwnershipChanges: false,
                isAssignable: true);

        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                restrictions:
                [
                    AccountRestrictionTestData.CreateRestriction()
                ],
                restrictionTypes: [restrictionType]);

        AssertIndeterminate(snapshot);
    }

    [Fact]
    public void Evaluate_RejectsSnapshotBeforeCurrentAccountState()
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount(
                updatedAt:
                    AccountRestrictionTestData.EffectiveAt
                        .AddTicks(1));

        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot();

        AssertIndeterminate(snapshot, account);
    }

    [Fact]
    public void Evaluate_RejectsEvaluationBeforeAccountCreation()
    {
        DateTimeOffset effectiveAt =
            AccountRestrictionTestData.Timestamp
                .AddTicks(-1);

        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                effectiveAt: effectiveAt);

        AssertIndeterminate(
            snapshot,
            effectiveAt: effectiveAt);
    }

    [Fact]
    public void Evaluate_AcceptsExactEffectiveTimestampBoundary()
    {
        DateTimeOffset effectiveAt =
            AccountRestrictionTestData.EffectiveAt;

        BankAccount account =
            AccountRestrictionTestData.CreateAccount(
                updatedAt: effectiveAt);

        AccountRestriction restriction =
            AccountRestrictionTestData.CreateRestriction(
                effectiveFrom: effectiveAt);

        RestrictionType restrictionType =
            AccountRestrictionTestData.CreateType(
                effectiveFrom: effectiveAt);

        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                effectiveAt: effectiveAt,
                restrictions: [restriction],
                restrictionTypes: [restrictionType]);

        AccountRestrictionEvaluationResult result =
            AccountRestrictionEvaluator.Evaluate(
                account,
                AccountRestrictionOperation.Deposit,
                snapshot,
                effectiveAt);

        Assert.Equal(
            AccountRestrictionEvaluationStatus.Blocked,
            result.Status);

        Assert.Single(result.BlockingRestrictionIds);
    }

    [Fact]
    public void Evaluate_InconsistentSnapshotReturnsNoPartialResults()
    {
        AccountRestriction validRestriction =
            AccountRestrictionTestData.CreateRestriction(
                restrictionId: 1001L);

        AccountRestriction invalidRestriction =
            AccountRestrictionTestData.CreateRestriction(
                restrictionId: 1002L,
                restrictionTypeId: 9102L);

        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                restrictions:
                [
                    validRestriction,
                    invalidRestriction
                ],
                restrictionTypes:
                [
                    AccountRestrictionTestData.CreateType()
                ]);

        AssertIndeterminate(snapshot);
    }

    [Theory]
    [InlineData(AccountRestrictionOperation.Unspecified)]
    [InlineData((AccountRestrictionOperation)(-1))]
    [InlineData((AccountRestrictionOperation)8)]
    [InlineData((AccountRestrictionOperation)999)]
    public void Evaluate_RejectsUnsupportedOperation(
        AccountRestrictionOperation operation)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            "operation",
            () => AccountRestrictionEvaluator.Evaluate(
                AccountRestrictionTestData.CreateAccount(),
                operation,
                AccountRestrictionEvaluationTestData.CreateSnapshot(),
                AccountRestrictionTestData.EffectiveAt));
    }

    [Fact]
    public void Evaluate_RejectsNullAccount()
    {
        Assert.Throws<ArgumentNullException>(
            "account",
            () => AccountRestrictionEvaluator.Evaluate(
                null!,
                AccountRestrictionOperation.Deposit,
                AccountRestrictionEvaluationTestData.CreateSnapshot(),
                AccountRestrictionTestData.EffectiveAt));
    }

    [Fact]
    public void Evaluate_RejectsNullSnapshot()
    {
        Assert.Throws<ArgumentNullException>(
            "snapshot",
            () => AccountRestrictionEvaluator.Evaluate(
                AccountRestrictionTestData.CreateAccount(),
                AccountRestrictionOperation.Deposit,
                null!,
                AccountRestrictionTestData.EffectiveAt));
    }

    [Fact]
    public void Evaluate_RejectsUnpersistedAccount()
    {
        AccountProduct product =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 5101L,
                effectiveFrom:
                    AccountRestrictionTestData.Timestamp);

        BankAccount account =
            BankAccount.Create(
                "00008101",
                product,
                AccountRestrictionTestData.Timestamp);

        Assert.Throws<ArgumentException>(
            "account",
            () => AccountRestrictionEvaluator.Evaluate(
                account,
                AccountRestrictionOperation.Deposit,
                AccountRestrictionEvaluationTestData.CreateSnapshot(),
                AccountRestrictionTestData.EffectiveAt));
    }

    [Fact]
    public void Evaluate_RejectsDefaultEffectiveTimestamp()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            "effectiveAt",
            () => AccountRestrictionEvaluator.Evaluate(
                AccountRestrictionTestData.CreateAccount(),
                AccountRestrictionOperation.Deposit,
                AccountRestrictionEvaluationTestData.CreateSnapshot(),
                DateTimeOffset.MinValue));
    }

    [Fact]
    public void Evaluate_AcceptsEquivalentNonUtcEvaluationInstant()
    {
        DateTimeOffset effectiveAt =
            AccountRestrictionTestData.EffectiveAt
                .ToOffset(TimeSpan.FromHours(8));

        AccountRestrictionEvaluationResult result =
            AccountRestrictionEvaluator.Evaluate(
                AccountRestrictionTestData.CreateAccount(),
                AccountRestrictionOperation.Deposit,
                AccountRestrictionEvaluationTestData.CreateSnapshot(),
                effectiveAt);

        Assert.Equal(
            AccountRestrictionEvaluationStatus.Clear,
            result.Status);

        Assert.Equal(
            AccountRestrictionTestData.EffectiveAt,
            result.EffectiveAt);

        Assert.Equal(
            TimeSpan.Zero,
            result.EffectiveAt.Offset);
    }

    private static void AssertIndeterminate(
        AccountRestrictionSnapshot snapshot,
        BankAccount? account = null,
        DateTimeOffset? effectiveAt = null)
    {
        BankAccount evaluatedAccount =
            account ??
                AccountRestrictionTestData.CreateAccount();

        var before =
            AccountRestrictionTestData.CaptureAccountState(
                evaluatedAccount);

        AccountRestrictionEvaluationResult result =
            AccountRestrictionEvaluator.Evaluate(
                evaluatedAccount,
                AccountRestrictionOperation.Deposit,
                snapshot,
                effectiveAt ??
                    AccountRestrictionTestData.EffectiveAt);

        Assert.Equal(
            AccountRestrictionEvaluationStatus.Indeterminate,
            result.Status);

        Assert.Empty(result.BlockingRestrictionIds);

        Assert.Equal(
            evaluatedAccount.AccountId,
            result.AccountId);

        Assert.Equal(
            AccountRestrictionOperation.Deposit,
            result.Operation);

        Assert.Equal(
            before,
            AccountRestrictionTestData.CaptureAccountState(
                evaluatedAccount));
    }
}

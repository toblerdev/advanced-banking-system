using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.Services;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public class AccountRestrictionEvaluatorTests
{
    public static IEnumerable<object[]> OperationFlagCombinations()
    {
        (AccountRestrictionOperation Operation, int Flag)[] operations =
        [
            (AccountRestrictionOperation.Deposit, 1),
            (AccountRestrictionOperation.Withdrawal, 2),
            (AccountRestrictionOperation.TransferIn, 4),
            (AccountRestrictionOperation.TransferOut, 8),
            (AccountRestrictionOperation.AccountClosure, 16),
            (AccountRestrictionOperation.AccountCancellation, 16),
            (AccountRestrictionOperation.OwnershipChange, 32)
        ];

        for (int mask = 1; mask <= 63; mask++)
        {
            foreach (var operation in operations)
            {
                yield return new object[]
                {
                    mask,
                    operation.Operation,
                    (mask & operation.Flag) != 0
                };
            }
        }
    }

    [Theory]
    [MemberData(nameof(OperationFlagCombinations))]
    public void Evaluate_EnforcesEveryFlagCombination(
        int mask,
        AccountRestrictionOperation operation,
        bool expectedBlocked)
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount();

        RestrictionType restrictionType =
            AccountRestrictionTestData.CreateType(mask: mask);

        AccountRestriction restriction =
            AccountRestrictionTestData.CreateRestriction();

        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                restrictions: [restriction],
                restrictionTypes: [restrictionType]);

        AccountRestrictionEvaluationResult result =
            AccountRestrictionEvaluator.Evaluate(
                account,
                operation,
                snapshot,
                AccountRestrictionTestData.EffectiveAt);

        Assert.Equal(
            expectedBlocked
                ? AccountRestrictionEvaluationStatus.Blocked
                : AccountRestrictionEvaluationStatus.Clear,
            result.Status);

        Assert.Equal(account.AccountId, result.AccountId);

        Assert.Equal(operation, result.Operation);

        Assert.Equal(
            AccountRestrictionTestData.EffectiveAt,
            result.EffectiveAt);

        if (expectedBlocked)
        {
            Assert.Equal(
                restriction.AccountRestrictionId,
                Assert.Single(result.BlockingRestrictionIds));
        }
        else
        {
            Assert.Empty(result.BlockingRestrictionIds);
        }
    }

    [Theory]
    [InlineData(AccountRestrictionOperation.Deposit)]
    [InlineData(AccountRestrictionOperation.Withdrawal)]
    [InlineData(AccountRestrictionOperation.TransferIn)]
    [InlineData(AccountRestrictionOperation.TransferOut)]
    [InlineData(AccountRestrictionOperation.AccountClosure)]
    [InlineData(AccountRestrictionOperation.AccountCancellation)]
    [InlineData(AccountRestrictionOperation.OwnershipChange)]
    public void Evaluate_VerifiedEmptySnapshotIsClear(
        AccountRestrictionOperation operation)
    {
        AccountRestrictionEvaluationResult result =
            Evaluate(
                operation,
                restrictions: [],
                restrictionTypes: []);

        Assert.Equal(
            AccountRestrictionEvaluationStatus.Clear,
            result.Status);

        Assert.Empty(result.BlockingRestrictionIds);
    }

    [Fact]
    public void Evaluate_SameTypeRestrictionsBlockIndependently()
    {
        RestrictionType restrictionType =
            AccountRestrictionTestData.CreateType(mask: 2);

        AccountRestriction first =
            AccountRestrictionTestData.CreateRestriction(
                restrictionId: 1001L);

        AccountRestriction second =
            AccountRestrictionTestData.CreateRestriction(
                restrictionId: 1002L);

        AccountRestrictionEvaluationResult result =
            Evaluate(
                AccountRestrictionOperation.Withdrawal,
                [first, second],
                [restrictionType]);

        Assert.Equal(
            AccountRestrictionEvaluationStatus.Blocked,
            result.Status);

        Assert.Equal(
            new long[] { 1001L, 1002L },
            result.BlockingRestrictionIds);
    }

    [Fact]
    public void Evaluate_RemovingOneInstancePreservesOtherBlock()
    {
        RestrictionType restrictionType =
            AccountRestrictionTestData.CreateType(mask: 2);

        AccountRestriction first =
            AccountRestrictionTestData.CreateRestriction(
                restrictionId: 1001L);

        AccountRestriction second =
            AccountRestrictionTestData.CreateRestriction(
                restrictionId: 1002L);

        AccountRestrictionEvaluationResult beforeRelease =
            Evaluate(
                AccountRestrictionOperation.Withdrawal,
                [first, second],
                [restrictionType]);

        AccountRestrictionEvaluationResult afterRelease =
            Evaluate(
                AccountRestrictionOperation.Withdrawal,
                [second],
                [restrictionType]);

        Assert.Equal(
            AccountRestrictionEvaluationStatus.Blocked,
            beforeRelease.Status);

        Assert.Equal(
            AccountRestrictionEvaluationStatus.Blocked,
            afterRelease.Status);

        Assert.Equal(
            new long[] { 1001L, 1002L },
            beforeRelease.BlockingRestrictionIds);

        Assert.Equal(
            1002L,
            Assert.Single(afterRelease.BlockingRestrictionIds));
    }

    [Fact]
    public void Evaluate_RemovingFinalBlockProducesClear()
    {
        RestrictionType restrictionType =
            AccountRestrictionTestData.CreateType(mask: 2);

        AccountRestriction restriction =
            AccountRestrictionTestData.CreateRestriction();

        AccountRestrictionEvaluationResult beforeRelease =
            Evaluate(
                AccountRestrictionOperation.Withdrawal,
                [restriction],
                [restrictionType]);

        AccountRestrictionEvaluationResult afterRelease =
            Evaluate(
                AccountRestrictionOperation.Withdrawal,
                [],
                []);

        Assert.Equal(
            AccountRestrictionEvaluationStatus.Blocked,
            beforeRelease.Status);

        Assert.Equal(
            AccountRestrictionEvaluationStatus.Clear,
            afterRelease.Status);

        Assert.Empty(afterRelease.BlockingRestrictionIds);
    }

    [Fact]
    public void Evaluate_CombinesDifferentRestrictionTypes()
    {
        RestrictionType withdrawalType =
            AccountRestrictionTestData.CreateType(
                restrictionTypeId: 9101L,
                mask: 2);

        RestrictionType closureType =
            AccountRestrictionTestData.CreateType(
                restrictionTypeId: 9102L,
                mask: 16);

        AccountRestriction withdrawalRestriction =
            AccountRestrictionTestData.CreateRestriction(
                restrictionId: 1001L,
                restrictionTypeId: 9101L);

        AccountRestriction closureRestriction =
            AccountRestrictionTestData.CreateRestriction(
                restrictionId: 1002L,
                restrictionTypeId: 9102L);

        AccountRestriction[] restrictions =
        [
            withdrawalRestriction,
            closureRestriction
        ];

        RestrictionType[] types =
        [
            withdrawalType,
            closureType
        ];

        AccountRestrictionEvaluationResult withdrawal =
            Evaluate(
                AccountRestrictionOperation.Withdrawal,
                restrictions,
                types);

        AccountRestrictionEvaluationResult closure =
            Evaluate(
                AccountRestrictionOperation.AccountClosure,
                restrictions,
                types);

        AccountRestrictionEvaluationResult deposit =
            Evaluate(
                AccountRestrictionOperation.Deposit,
                restrictions,
                types);

        Assert.Equal(
            AccountRestrictionEvaluationStatus.Blocked,
            withdrawal.Status);

        Assert.Equal(
            1001L,
            Assert.Single(withdrawal.BlockingRestrictionIds));

        Assert.Equal(
            AccountRestrictionEvaluationStatus.Blocked,
            closure.Status);

        Assert.Equal(
            1002L,
            Assert.Single(closure.BlockingRestrictionIds));

        Assert.Equal(
            AccountRestrictionEvaluationStatus.Clear,
            deposit.Status);

        Assert.Empty(deposit.BlockingRestrictionIds);
    }

    [Fact]
    public void Evaluate_ReturnsEveryApplicableBlockingIdentity()
    {
        RestrictionType firstType =
            AccountRestrictionTestData.CreateType(
                restrictionTypeId: 9101L,
                mask: 2);

        RestrictionType secondType =
            AccountRestrictionTestData.CreateType(
                restrictionTypeId: 9102L,
                mask: 10);

        RestrictionType thirdType =
            AccountRestrictionTestData.CreateType(
                restrictionTypeId: 9103L,
                mask: 16);

        AccountRestriction[] restrictions =
        [
            AccountRestrictionTestData.CreateRestriction(
                restrictionId: 1003L,
                restrictionTypeId: 9102L),

            AccountRestrictionTestData.CreateRestriction(
                restrictionId: 1004L,
                restrictionTypeId: 9103L),

            AccountRestrictionTestData.CreateRestriction(
                restrictionId: 1001L,
                restrictionTypeId: 9101L),

            AccountRestrictionTestData.CreateRestriction(
                restrictionId: 1002L,
                restrictionTypeId: 9101L)
        ];

        AccountRestrictionEvaluationResult result =
            Evaluate(
                AccountRestrictionOperation.Withdrawal,
                restrictions,
                [firstType, secondType, thirdType]);

        Assert.Equal(
            AccountRestrictionEvaluationStatus.Blocked,
            result.Status);

        Assert.Equal(
            new long[] { 1001L, 1002L, 1003L },
            result.BlockingRestrictionIds);
    }

    [Fact]
    public void Evaluate_IsIndependentOfInputOrdering()
    {
        RestrictionType firstType =
            AccountRestrictionTestData.CreateType(
                restrictionTypeId: 9101L,
                mask: 1);

        RestrictionType secondType =
            AccountRestrictionTestData.CreateType(
                restrictionTypeId: 9102L,
                mask: 3);

        AccountRestriction first =
            AccountRestrictionTestData.CreateRestriction(
                restrictionId: 1001L,
                restrictionTypeId: 9101L);

        AccountRestriction second =
            AccountRestrictionTestData.CreateRestriction(
                restrictionId: 1002L,
                restrictionTypeId: 9102L);

        AccountRestrictionEvaluationResult forward =
            Evaluate(
                AccountRestrictionOperation.Deposit,
                [first, second],
                [firstType, secondType]);

        AccountRestrictionEvaluationResult reverse =
            Evaluate(
                AccountRestrictionOperation.Deposit,
                [second, first],
                [secondType, firstType]);

        Assert.Equal(forward.Status, reverse.Status);

        Assert.Equal(
            forward.BlockingRestrictionIds.ToArray(),
            reverse.BlockingRestrictionIds.ToArray());

        Assert.Equal(
            new long[] { 1001L, 1002L },
            reverse.BlockingRestrictionIds);
    }

    [Fact]
    public void Evaluate_RetiredTypeContinuesBlocking()
    {
        RestrictionType restrictionType =
            AccountRestrictionTestData.CreateType(
                mask: 1,
                isAssignable: false);

        AccountRestrictionEvaluationResult result =
            Evaluate(
                AccountRestrictionOperation.Deposit,
                [AccountRestrictionTestData.CreateRestriction()],
                [restrictionType]);

        Assert.Equal(
            AccountRestrictionEvaluationStatus.Blocked,
            result.Status);

        Assert.Single(result.BlockingRestrictionIds);
    }

    [Fact]
    public void Evaluate_UsesCurrentApplicableTypeDefinition()
    {
        AccountRestriction restriction =
            AccountRestrictionTestData.CreateRestriction(
                effectiveFrom:
                    AccountRestrictionTestData.Timestamp);

        RestrictionType currentDefinition =
            RestrictionType.Reconstitute(
                restrictionTypeId:
                    restriction.RestrictionTypeId,

                restrictionCode: "REVISED-TYPE",

                description: "Revised restriction definition",

                effectiveFrom:
                    AccountRestrictionTestData.EffectiveAt,

                createdAt:
                    AccountRestrictionTestData.Timestamp,

                updatedAt:
                    AccountRestrictionTestData.EffectiveAt,

                blockDeposits: false,
                blockWithdrawals: true,
                blockTransfersIn: false,
                blockTransfersOut: false,
                blockAccountClosure: false,
                blockOwnershipChanges: false,
                isAssignable: false);

        AccountRestrictionEvaluationResult deposit =
            Evaluate(
                AccountRestrictionOperation.Deposit,
                [restriction],
                [currentDefinition]);

        AccountRestrictionEvaluationResult withdrawal =
            Evaluate(
                AccountRestrictionOperation.Withdrawal,
                [restriction],
                [currentDefinition]);

        Assert.Equal(
            AccountRestrictionEvaluationStatus.Clear,
            deposit.Status);

        Assert.Equal(
            AccountRestrictionEvaluationStatus.Blocked,
            withdrawal.Status);
    }

    [Fact]
    public void Evaluate_AcceptsEquivalentTypeDefinitions()
    {
        RestrictionType first =
            AccountRestrictionTestData.CreateType(mask: 1);

        RestrictionType second =
            AccountRestrictionTestData.CreateType(mask: 1);

        Assert.NotSame(first, second);

        AccountRestrictionEvaluationResult result =
            Evaluate(
                AccountRestrictionOperation.Deposit,
                [AccountRestrictionTestData.CreateRestriction()],
                [first, second]);

        Assert.Equal(
            AccountRestrictionEvaluationStatus.Blocked,
            result.Status);

        Assert.Single(result.BlockingRestrictionIds);
    }

    [Theory]
    [InlineData(AccountStatusConstants.PendingId)]
    [InlineData(AccountStatusConstants.OpenId)]
    [InlineData(AccountStatusConstants.DormantId)]
    [InlineData(AccountStatusConstants.ClosedId)]
    [InlineData(AccountStatusConstants.CancelledId)]
    public void Evaluate_RestrictionPolicyIsIndependentOfLifecycle(
        long statusId)
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount(
                status:
                    AccountRestrictionTestData.GetStatus(
                        statusId));

        AccountRestrictionEvaluationResult result =
            Evaluate(
                AccountRestrictionOperation.Withdrawal,
                [AccountRestrictionTestData.CreateRestriction()],
                [AccountRestrictionTestData.CreateType(mask: 2)],
                account: account);

        Assert.Equal(
            AccountRestrictionEvaluationStatus.Blocked,
            result.Status);
    }

    [Fact]
    public void Evaluate_TransferDirectionsRemainIndependent()
    {
        BankAccount sender =
            AccountRestrictionTestData.CreateAccount(
                accountId: 8101L);

        BankAccount recipient =
            AccountRestrictionTestData.CreateAccount(
                accountId: 8102L);

        RestrictionType outgoingType =
            AccountRestrictionTestData.CreateType(
                restrictionTypeId: 9101L,
                mask: 8);

        RestrictionType incomingType =
            AccountRestrictionTestData.CreateType(
                restrictionTypeId: 9102L,
                mask: 4);

        AccountRestriction senderRestriction =
            AccountRestrictionTestData.CreateRestriction(
                restrictionId: 1001L,
                accountId: sender.AccountId,
                restrictionTypeId: 9101L);

        AccountRestriction recipientRestriction =
            AccountRestrictionTestData.CreateRestriction(
                restrictionId: 1002L,
                accountId: recipient.AccountId,
                restrictionTypeId: 9102L);

        AccountRestrictionEvaluationResult outgoing =
            Evaluate(
                AccountRestrictionOperation.TransferOut,
                [senderRestriction],
                [outgoingType],
                sender);

        AccountRestrictionEvaluationResult incoming =
            Evaluate(
                AccountRestrictionOperation.TransferIn,
                [recipientRestriction],
                [incomingType],
                recipient);

        Assert.Equal(
            AccountRestrictionEvaluationStatus.Blocked,
            outgoing.Status);

        Assert.Equal(
            AccountRestrictionEvaluationStatus.Blocked,
            incoming.Status);

        Assert.Equal(
            1001L,
            Assert.Single(outgoing.BlockingRestrictionIds));

        Assert.Equal(
            1002L,
            Assert.Single(incoming.BlockingRestrictionIds));

        Assert.Equal(sender.AccountId, outgoing.AccountId);

        Assert.Equal(recipient.AccountId, incoming.AccountId);
    }

    [Theory]
    [InlineData(1, AccountRestrictionEvaluationStatus.Blocked)]
    [InlineData(2, AccountRestrictionEvaluationStatus.Clear)]
    public void Evaluate_DoesNotMutateSuppliedEntities(
        int mask,
        AccountRestrictionEvaluationStatus expectedStatus)
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount(
                balance: 250m);

        RestrictionType restrictionType =
            AccountRestrictionTestData.CreateType(mask: mask);

        AccountRestriction restriction =
            AccountRestrictionTestData.CreateRestriction();

        var accountBefore =
            AccountRestrictionTestData.CaptureAccountState(
                account);

        var typeBefore =
            AccountRestrictionTestData.CaptureTypeState(
                restrictionType);

        var restrictionBefore =
            AccountRestrictionEvaluationTestData
                .CaptureRestrictionState(restriction);

        AccountRestrictionEvaluationResult result =
            Evaluate(
                AccountRestrictionOperation.Deposit,
                [restriction],
                [restrictionType],
                account);

        Assert.Equal(expectedStatus, result.Status);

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
            AccountRestrictionEvaluationTestData
                .CaptureRestrictionState(restriction));
    }

    private static AccountRestrictionEvaluationResult Evaluate(
        AccountRestrictionOperation operation,
        AccountRestriction[] restrictions,
        RestrictionType[] restrictionTypes,
        BankAccount? account = null)
    {
        BankAccount evaluatedAccount =
            account ??
                AccountRestrictionTestData.CreateAccount();

        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                accountId: evaluatedAccount.AccountId,
                restrictions: restrictions,
                restrictionTypes: restrictionTypes);

        return AccountRestrictionEvaluator.Evaluate(
            evaluatedAccount,
            operation,
            snapshot,
            AccountRestrictionTestData.EffectiveAt);
    }
}

internal static class AccountRestrictionEvaluationTestData
{
    internal static AccountRestrictionSnapshot CreateSnapshot(
        long accountId =
            AccountRestrictionTestData.AccountId,

        DateTimeOffset? effectiveAt = null,

        IEnumerable<AccountRestriction>? restrictions = null,

        IEnumerable<RestrictionType>? restrictionTypes = null,

        bool isComplete = true,

        bool isVerified = true)
    {
        return new AccountRestrictionSnapshot(
            accountId,
            effectiveAt ??
                AccountRestrictionTestData.EffectiveAt,

            restrictions ??
                Array.Empty<AccountRestriction>(),

            restrictionTypes ??
                Array.Empty<RestrictionType>(),

            isComplete,
            isVerified);
    }

    internal static (
        long AccountRestrictionId,
        long AccountId,
        long RestrictionTypeId,
        DateTimeOffset EffectiveFrom,
        string Reason)
        CaptureRestrictionState(
            AccountRestriction restriction)
    {
        return (
            restriction.AccountRestrictionId,
            restriction.AccountId,
            restriction.RestrictionTypeId,
            restriction.EffectiveFrom,
            restriction.Reason);
    }
}

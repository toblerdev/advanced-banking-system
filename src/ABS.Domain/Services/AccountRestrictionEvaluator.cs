using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.Validation;
using ABS.Domain.ValueObjects;

namespace ABS.Domain.Services;

public static class AccountRestrictionEvaluator
{
    public static AccountRestrictionEvaluationResult Evaluate(
        BankAccount account,
        AccountRestrictionOperation operation,
        AccountRestrictionSnapshot snapshot,
        DateTimeOffset effectiveAt)
    {
        ArgumentNullException.ThrowIfNull(account);

        ArgumentNullException.ThrowIfNull(snapshot);

        if (account.AccountId <=
            BankAccountConstants.UnassignedAccountId)
        {
            throw new ArgumentException(
                "Restriction evaluation requires a persisted account.",
                nameof(account));
        }

        ValidateOperation(operation);

        DateTimeOffset utcEffectiveAt =
            AccountRestrictionValidator.NormalizeRequiredTimestamp(
                effectiveAt,
                nameof(effectiveAt));

        if (!AccountRestrictionSnapshotValidator.TryValidate(
            account,
            snapshot,
            utcEffectiveAt,
            out Dictionary<long, RestrictionType> restrictionTypes))
        {
            return new AccountRestrictionEvaluationResult(
                account.AccountId,
                operation,
                utcEffectiveAt,
                AccountRestrictionEvaluationStatus.Indeterminate,
                Array.Empty<long>());
        }

        List<long> blockingRestrictionIds = new();

        foreach (AccountRestriction restriction in
            snapshot.Restrictions)
        {
            RestrictionType restrictionType =
                restrictionTypes[restriction.RestrictionTypeId];

            if (BlocksOperation(
                restrictionType,
                operation))
            {
                blockingRestrictionIds.Add(
                    restriction.AccountRestrictionId);
            }
        }

        AccountRestrictionEvaluationStatus status =
            blockingRestrictionIds.Count == 0

                ? AccountRestrictionEvaluationStatus.Clear

                : AccountRestrictionEvaluationStatus.Blocked;

        return new AccountRestrictionEvaluationResult(
            account.AccountId,
            operation,
            utcEffectiveAt,
            status,
            blockingRestrictionIds);
    }

    private static void ValidateOperation(
        AccountRestrictionOperation operation)
    {
        if (operation is not
            (AccountRestrictionOperation.Deposit or
             AccountRestrictionOperation.Withdrawal or
             AccountRestrictionOperation.TransferIn or
             AccountRestrictionOperation.TransferOut or
             AccountRestrictionOperation.AccountClosure or
             AccountRestrictionOperation.AccountCancellation or
             AccountRestrictionOperation.OwnershipChange))
        {
            throw new ArgumentOutOfRangeException(
                nameof(operation),
                "Unsupported account restriction operation.");
        }
    }

    private static bool BlocksOperation(
        RestrictionType restrictionType,
        AccountRestrictionOperation operation)
    {
        return operation switch
        {
            AccountRestrictionOperation.Deposit =>
                restrictionType.BlockDeposits,

            AccountRestrictionOperation.Withdrawal =>
                restrictionType.BlockWithdrawals,

            AccountRestrictionOperation.TransferIn =>
                restrictionType.BlockTransfersIn,

            AccountRestrictionOperation.TransferOut =>
                restrictionType.BlockTransfersOut,

            AccountRestrictionOperation.AccountClosure =>
                restrictionType.BlockAccountClosure,

            AccountRestrictionOperation.AccountCancellation =>
                restrictionType.BlockAccountClosure,

            AccountRestrictionOperation.OwnershipChange =>
                restrictionType.BlockOwnershipChanges,

            _ => throw new ArgumentOutOfRangeException(
                nameof(operation))
        };
    }
}

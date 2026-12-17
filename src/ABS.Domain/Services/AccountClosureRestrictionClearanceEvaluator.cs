using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.ValueObjects;

namespace ABS.Domain.Services;

public static class AccountClosureRestrictionClearanceEvaluator
{
    public static AccountClosureRestrictionClearance Evaluate(
        BankAccount account,
        AccountRestrictionOperation operation,
        AccountRestrictionSnapshot snapshot,
        DateTimeOffset effectiveAt)
    {
        ArgumentNullException.ThrowIfNull(account);
        ArgumentNullException.ThrowIfNull(snapshot);

        if (operation is not
            (AccountRestrictionOperation.AccountClosure or
             AccountRestrictionOperation.AccountCancellation))
        {
            throw new ArgumentOutOfRangeException(
                nameof(operation),
                "Restriction clearance requires an account termination operation.");
        }

        AccountRestrictionEvaluationResult result =
            AccountRestrictionEvaluator.Evaluate(
                account,
                operation,
                snapshot,
                effectiveAt);

        if (result.Status is not
            (AccountRestrictionEvaluationStatus.Clear or
             AccountRestrictionEvaluationStatus.Blocked))
        {
            throw new InvalidOperationException(
                "Definitive restriction evaluation is required for account termination clearance.");
        }

        return new AccountClosureRestrictionClearance(
            accountId: result.AccountId,
            verifiedAt: result.EffectiveAt,
            hasClosureBlockingRestriction:
                result.Status ==
                    AccountRestrictionEvaluationStatus.Blocked,
            isComplete: true,
            isVerified: true);
    }
}

using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.Validation;
using ABS.Domain.ValueObjects;

namespace ABS.Domain.Services;

public static class AccountRestrictionReleaseEvaluator
{
    public static AccountRestrictionArchivalInstruction Evaluate(
        BankAccount account,
        long accountRestrictionId,
        AccountRestrictionSnapshot snapshot,
        AccountRestrictionChangeContext changeContext)
    {
        ArgumentNullException.ThrowIfNull(account);
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(changeContext);

        if (account.AccountId <=
            BankAccountConstants.UnassignedAccountId)
        {
            throw new ArgumentException(
                "The account must have an assigned identity.",
                nameof(account));
        }

        if (accountRestrictionId <=
            AccountRestrictionConstants
                .UnassignedAccountRestrictionId)
        {
            throw new ArgumentOutOfRangeException(
                nameof(accountRestrictionId),
                "The restriction must have a positive identity.");
        }

        if (!AccountRestrictionSnapshotValidator.TryValidate(
            account,
            snapshot,
            changeContext.EffectiveAt,
            out _))
        {
            throw new InvalidOperationException(
                "An authoritative current restriction snapshot is required.");
        }

        AccountRestriction? restriction =
            snapshot.Restrictions.FirstOrDefault(
                item => item.AccountRestrictionId ==
                    accountRestrictionId);

        if (restriction is null)
        {
            throw new InvalidOperationException(
                "The requested restriction does not exist in the current snapshot.");
        }

        if (changeContext.EffectiveAt <=
            restriction.EffectiveFrom)
        {
            throw new ArgumentException(
                "The release timestamp must be later than the restriction effective timestamp.",
                nameof(changeContext));
        }

        return new AccountRestrictionArchivalInstruction(
            restriction,
            changeContext);
    }
}

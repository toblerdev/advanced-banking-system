using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.ValueObjects;

namespace ABS.Domain.Validation;

internal static class AccountRestrictionSnapshotValidator
{
    internal static bool TryValidate(
        BankAccount account,
        AccountRestrictionSnapshot snapshot,
        DateTimeOffset effectiveAt,
        out Dictionary<long, RestrictionType> restrictionTypes)
    {
        restrictionTypes =
            new Dictionary<long, RestrictionType>();

        if (!snapshot.IsComplete ||
            !snapshot.IsVerified ||
            snapshot.AccountId != account.AccountId ||
            snapshot.EffectiveAt != effectiveAt ||
            effectiveAt < account.CreatedAt ||
            effectiveAt < account.UpdatedAt)
        {
            return false;
        }

        foreach (RestrictionType restrictionType in
            snapshot.RestrictionTypes)
        {
            if (restrictionType is null ||
                restrictionType.RestrictionTypeId <=
                    RestrictionTypeConstants.UnassignedRestrictionTypeId ||
                restrictionType.EffectiveFrom > effectiveAt ||
                restrictionType.UpdatedAt > effectiveAt)
            {
                return false;
            }

            if (restrictionTypes.TryGetValue(
                restrictionType.RestrictionTypeId,
                out RestrictionType? existingType))
            {
                if (!DefinitionsMatch(
                    existingType,
                    restrictionType))
                {
                    return false;
                }
            }
            else
            {
                restrictionTypes.Add(
                    restrictionType.RestrictionTypeId,
                    restrictionType);
            }
        }

        HashSet<long> restrictionIds = new();

        foreach (AccountRestriction restriction in
            snapshot.Restrictions)
        {
            if (restriction is null ||
                restriction.AccountRestrictionId <=
                    AccountRestrictionConstants.UnassignedAccountRestrictionId ||
                restriction.AccountId != account.AccountId ||
                restriction.RestrictionTypeId <=
                    RestrictionTypeConstants.UnassignedRestrictionTypeId ||
                restriction.EffectiveFrom < account.CreatedAt ||
                restriction.EffectiveFrom > effectiveAt)
            {
                return false;
            }

            if (!restrictionIds.Add(
                restriction.AccountRestrictionId))
            {
                return false;
            }

            if (!restrictionTypes.ContainsKey(
                restriction.RestrictionTypeId))
            {
                return false;
            }
        }

        return true;
    }

    private static bool DefinitionsMatch(
        RestrictionType first,
        RestrictionType second)
    {
        return
            first.RestrictionTypeId ==
                second.RestrictionTypeId &&

            first.RestrictionCode ==
                second.RestrictionCode &&

            first.Description ==
                second.Description &&

            first.BlockDeposits ==
                second.BlockDeposits &&

            first.BlockWithdrawals ==
                second.BlockWithdrawals &&

            first.BlockTransfersIn ==
                second.BlockTransfersIn &&

            first.BlockTransfersOut ==
                second.BlockTransfersOut &&

            first.BlockAccountClosure ==
                second.BlockAccountClosure &&

            first.BlockOwnershipChanges ==
                second.BlockOwnershipChanges &&

            first.IsAssignable ==
                second.IsAssignable &&

            first.EffectiveFrom ==
                second.EffectiveFrom &&

            first.CreatedAt ==
                second.CreatedAt &&

            first.UpdatedAt ==
                second.UpdatedAt;
    }
}

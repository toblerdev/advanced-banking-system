using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.ValueObjects;

namespace ABS.Domain.Services;

public static class AccountOwnershipChangeEvaluator
{
    public static AccountOwnershipValidationResult EvaluateChange(
        BankAccount account,
        IReadOnlyCollection<CustomerAccount> currentRelationships,
        IReadOnlyCollection<CustomerAccount> proposedRelationships,
        IReadOnlyCollection<RelationshipRole> relationshipRoles,
        BankConfiguration bankConfiguration,
        DateTimeOffset effectiveAt,
        bool grandfatheringEstablished)
    {
        return Evaluate(
            account,
            currentRelationships,
            proposedRelationships,
            relationshipRoles,
            bankConfiguration,
            effectiveAt,
            grandfatheringEstablished,
            requirePrimaryOwnerChange: false);
    }

    public static AccountOwnershipValidationResult
        EvaluatePrimaryOwnerReassignment(
            BankAccount account,
            IReadOnlyCollection<CustomerAccount> currentRelationships,
            IReadOnlyCollection<CustomerAccount> proposedRelationships,
            IReadOnlyCollection<RelationshipRole> relationshipRoles,
            BankConfiguration bankConfiguration,
            DateTimeOffset effectiveAt,
            bool grandfatheringEstablished)
    {
        return Evaluate(
            account,
            currentRelationships,
            proposedRelationships,
            relationshipRoles,
            bankConfiguration,
            effectiveAt,
            grandfatheringEstablished,
            requirePrimaryOwnerChange: true);
    }

    private static AccountOwnershipValidationResult Evaluate(
        BankAccount account,
        IReadOnlyCollection<CustomerAccount> currentRelationships,
        IReadOnlyCollection<CustomerAccount> proposedRelationships,
        IReadOnlyCollection<RelationshipRole> relationshipRoles,
        BankConfiguration bankConfiguration,
        DateTimeOffset effectiveAt,
        bool grandfatheringEstablished,
        bool requirePrimaryOwnerChange)
    {
        AccountOwnershipSnapshot current =
            AccountOwnershipSnapshot.Create(
                account,
                currentRelationships,
                relationshipRoles,
                effectiveAt,
                nameof(currentRelationships));

        AccountOwnershipSnapshot proposed =
            AccountOwnershipSnapshot.Create(
                account,
                proposedRelationships,
                relationshipRoles,
                effectiveAt,
                nameof(proposedRelationships));

        EffectiveProductConfiguration configuration =
            EffectiveProductConfigurationResolver.Resolve(
                account.Product,
                bankConfiguration,
                effectiveAt);

        if (!AccountOwnershipValidator.IsDepositAccount(account))
        {
            return AccountOwnershipValidationResult
                .UnsupportedAccountType;
        }

        if (!AccountOwnershipValidator.IsNonTerminalStatus(
                account.AccountStatusId))
        {
            return AccountOwnershipValidationResult
                .UnsupportedAccountStatus;
        }

        if (requirePrimaryOwnerChange &&
            !AccountOwnershipValidator.IsEstablishedStatus(
                account.AccountStatusId))
        {
            return AccountOwnershipValidationResult
                .UnsupportedAccountStatus;
        }

        AccountOwnershipValidationResult currentResult =
            AccountOwnershipValidator.ValidateArrangement(
                account,
                current,
                account.AccountStatusId,
                configuration.MaxJointOwners,
                grandfatheringEstablished);

        if (currentResult !=
                AccountOwnershipValidationResult.Valid &&
            currentResult !=
                AccountOwnershipValidationResult.ValidGrandfathered)
        {
            return AccountOwnershipValidationResult
                .CurrentOwnershipInvalid;
        }

        if (proposed.HasBorrowerRole)
        {
            return AccountOwnershipValidationResult
                .BorrowerRoleNotAllowed;
        }

        if (HasNonAssignableNewRole(current, proposed))
        {
            return AccountOwnershipValidationResult
                .RelationshipRoleNotAssignable;
        }

        bool currentIsGrandfathered =
            currentResult ==
                AccountOwnershipValidationResult.ValidGrandfathered;

        AccountOwnershipValidationResult proposedResult =
            AccountOwnershipValidator.ValidateArrangement(
                account,
                proposed,
                account.AccountStatusId,
                configuration.MaxJointOwners,
                currentIsGrandfathered);

        if (proposedResult ==
                AccountOwnershipValidationResult.PrimaryOwnerRequired ||
            proposedResult ==
                AccountOwnershipValidationResult.MultiplePrimaryOwners)
        {
            return proposedResult;
        }

        if (requirePrimaryOwnerChange &&
            current.PrimaryOwnerId == proposed.PrimaryOwnerId)
        {
            return AccountOwnershipValidationResult
                .PrimaryOwnerUnchanged;
        }

        if (HasInvalidChangeChronology(current, proposed))
        {
            return AccountOwnershipValidationResult
                .InvalidEffectiveTimestamp;
        }

        if (proposedResult !=
            AccountOwnershipValidationResult.ValidGrandfathered)
        {
            return proposedResult;
        }

        HashSet<long> currentJointOwners =
            current.JointOwnerIds.ToHashSet();

        HashSet<long> proposedJointOwners =
            proposed.JointOwnerIds.ToHashSet();

        if (proposedJointOwners.IsSubsetOf(currentJointOwners))
        {
            return AccountOwnershipValidationResult
                .ValidGrandfathered;
        }

        if (IsAdministrativeDesignationExchange(
                current,
                proposed))
        {
            return AccountOwnershipValidationResult
                .ValidGrandfathered;
        }

        return AccountOwnershipValidationResult
            .GrandfatheredOwnershipExpansionNotAllowed;
    }

    private static bool HasNonAssignableNewRole(
        AccountOwnershipSnapshot current,
        AccountOwnershipSnapshot proposed)
    {
        foreach (AccountOwnershipSnapshot.Entry entry
                 in proposed.Entries)
        {
            AccountOwnershipSnapshot.Entry? previous =
                current.Find(entry.Relationship.CustomerId);

            bool isNewAssignment =
                previous is null ||
                previous.Relationship.RelationshipRoleId !=
                    entry.Relationship.RelationshipRoleId;

            if (isNewAssignment && !entry.Role.IsAssignable)
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasInvalidChangeChronology(
        AccountOwnershipSnapshot current,
        AccountOwnershipSnapshot proposed)
    {
        DateTimeOffset effectiveAt =
            proposed.EffectiveAt;

        foreach (AccountOwnershipSnapshot.Entry entry
                 in proposed.Entries)
        {
            AccountOwnershipSnapshot.Entry? previous =
                current.Find(entry.Relationship.CustomerId);

            if (previous is null)
            {
                if (entry.Relationship.EffectiveFrom != effectiveAt)
                {
                    return true;
                }

                continue;
            }

            bool roleChanged =
                previous.Relationship.RelationshipRoleId !=
                    entry.Relationship.RelationshipRoleId;

            if (!roleChanged)
            {
                if (entry.Relationship.EffectiveFrom !=
                    previous.Relationship.EffectiveFrom)
                {
                    return true;
                }

                continue;
            }

            if (entry.Relationship.EffectiveFrom != effectiveAt ||
                effectiveAt <= previous.Relationship.EffectiveFrom)
            {
                return true;
            }
        }

        foreach (AccountOwnershipSnapshot.Entry entry
                 in current.Entries)
        {
            if (proposed.Find(entry.Relationship.CustomerId) is null &&
                effectiveAt <= entry.Relationship.EffectiveFrom)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsAdministrativeDesignationExchange(
        AccountOwnershipSnapshot current,
        AccountOwnershipSnapshot proposed)
    {
        if (current.PrimaryOwnerId is not long previousPrimaryId ||
            proposed.PrimaryOwnerId is not long replacementPrimaryId ||
            previousPrimaryId == replacementPrimaryId)
        {
            return false;
        }

        HashSet<long> currentJointOwners =
            current.JointOwnerIds.ToHashSet();

        HashSet<long> proposedJointOwners =
            proposed.JointOwnerIds.ToHashSet();

        if (!currentJointOwners.Contains(replacementPrimaryId) ||
            !proposedJointOwners.Contains(previousPrimaryId))
        {
            return false;
        }

        if (proposed.JointOwnerCount > current.JointOwnerCount)
        {
            return false;
        }

        HashSet<long> currentOwners =
            current.OwnerIds.ToHashSet();

        HashSet<long> proposedOwners =
            proposed.OwnerIds.ToHashSet();

        return currentOwners.SetEquals(proposedOwners);
    }
}

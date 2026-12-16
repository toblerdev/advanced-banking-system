using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.ValueObjects;

namespace ABS.Domain.Services;

public static class AccountOwnershipValidator
{
    public static AccountOwnershipValidationResult ValidateCurrent(
        BankAccount account,
        IReadOnlyCollection<CustomerAccount> relationships,
        IReadOnlyCollection<RelationshipRole> relationshipRoles,
        BankConfiguration bankConfiguration,
        DateTimeOffset effectiveAt,
        bool grandfatheringEstablished)
    {
        AccountOwnershipSnapshot snapshot =
            AccountOwnershipSnapshot.Create(
                account,
                relationships,
                relationshipRoles,
                effectiveAt,
                nameof(relationships));

        EffectiveProductConfiguration configuration =
            EffectiveProductConfigurationResolver.Resolve(
                account.Product,
                bankConfiguration,
                effectiveAt);

        return ValidateArrangement(
            account,
            snapshot,
            account.AccountStatusId,
            configuration.MaxJointOwners,
            grandfatheringEstablished);
    }

    public static AccountOwnershipValidationResult ValidateForOpening(
        BankAccount account,
        IReadOnlyCollection<CustomerAccount> relationships,
        IReadOnlyCollection<RelationshipRole> relationshipRoles,
        BankConfiguration bankConfiguration,
        DateTimeOffset effectiveAt)
    {
        AccountOwnershipSnapshot snapshot =
            AccountOwnershipSnapshot.Create(
                account,
                relationships,
                relationshipRoles,
                effectiveAt,
                nameof(relationships));

        EffectiveProductConfiguration configuration =
            EffectiveProductConfigurationResolver.Resolve(
                account.Product,
                bankConfiguration,
                effectiveAt);

        if (!IsDepositAccount(account))
        {
            return AccountOwnershipValidationResult
                .UnsupportedAccountType;
        }

        if (account.AccountStatusId !=
            AccountStatusConstants.PendingId)
        {
            return AccountOwnershipValidationResult
                .UnsupportedAccountStatus;
        }

        return ValidateArrangement(
            account,
            snapshot,
            AccountStatusConstants.OpenId,
            configuration.MaxJointOwners,
            grandfatheringEstablished: false);
    }

    public static AccountOwnershipValidationResult ValidateForTermination(
        BankAccount account,
        AccountStatus targetStatus,
        IReadOnlyCollection<CustomerAccount> proposedRelationships,
        IReadOnlyCollection<RelationshipRole> relationshipRoles,
        DateTimeOffset effectiveAt)
    {
        ArgumentNullException.ThrowIfNull(targetStatus);

        AccountOwnershipSnapshot snapshot =
            AccountOwnershipSnapshot.Create(
                account,
                proposedRelationships,
                relationshipRoles,
                effectiveAt,
                nameof(proposedRelationships));

        if (!IsDepositAccount(account))
        {
            return AccountOwnershipValidationResult
                .UnsupportedAccountType;
        }

        if (!IsNonTerminalStatus(account.AccountStatusId) ||
            !IsTerminalStatus(targetStatus.AccountStatusId))
        {
            return AccountOwnershipValidationResult
                .UnsupportedAccountStatus;
        }

        return ValidateArrangement(
            account,
            snapshot,
            targetStatus.AccountStatusId,
            maxJointOwners: 0,
            grandfatheringEstablished: false);
    }

    internal static AccountOwnershipValidationResult ValidateArrangement(
        BankAccount account,
        AccountOwnershipSnapshot snapshot,
        long accountStatusId,
        int maxJointOwners,
        bool grandfatheringEstablished)
    {
        if (!IsDepositAccount(account))
        {
            return AccountOwnershipValidationResult
                .UnsupportedAccountType;
        }

        if (!IsNonTerminalStatus(accountStatusId) &&
            !IsTerminalStatus(accountStatusId))
        {
            return AccountOwnershipValidationResult
                .UnsupportedAccountStatus;
        }

        if (IsTerminalStatus(accountStatusId))
        {
            if (snapshot.RelationshipCount != 0)
            {
                return AccountOwnershipValidationResult
                    .CurrentRelationshipsNotAllowed;
            }

            if (HasInvalidChronology(account, snapshot))
            {
                return AccountOwnershipValidationResult
                    .InvalidEffectiveTimestamp;
            }

            return AccountOwnershipValidationResult.Valid;
        }

        if (snapshot.HasBorrowerRole)
        {
            return AccountOwnershipValidationResult
                .BorrowerRoleNotAllowed;
        }

        if (snapshot.PrimaryOwnerCount > 1)
        {
            return AccountOwnershipValidationResult
                .MultiplePrimaryOwners;
        }

        if (IsEstablishedStatus(accountStatusId) &&
            snapshot.PrimaryOwnerCount == 0)
        {
            return AccountOwnershipValidationResult
                .PrimaryOwnerRequired;
        }

        if (HasInvalidChronology(account, snapshot))
        {
            return AccountOwnershipValidationResult
                .InvalidEffectiveTimestamp;
        }

        if (snapshot.JointOwnerCount > maxJointOwners)
        {
            if (IsEstablishedStatus(accountStatusId) &&
                grandfatheringEstablished)
            {
                return AccountOwnershipValidationResult
                    .ValidGrandfathered;
            }

            return AccountOwnershipValidationResult
                .JointOwnerLimitExceeded;
        }

        return AccountOwnershipValidationResult.Valid;
    }

    internal static bool IsDepositAccount(BankAccount account)
    {
        return account.AccountTypeId ==
                   AccountTypeConstants.CheckingId ||
               account.AccountTypeId ==
                   AccountTypeConstants.SavingsId;
    }

    internal static bool IsEstablishedStatus(long accountStatusId)
    {
        return accountStatusId ==
                   AccountStatusConstants.OpenId ||
               accountStatusId ==
                   AccountStatusConstants.DormantId;
    }

    internal static bool IsNonTerminalStatus(long accountStatusId)
    {
        return accountStatusId ==
                   AccountStatusConstants.PendingId ||
               IsEstablishedStatus(accountStatusId);
    }

    internal static bool IsTerminalStatus(long accountStatusId)
    {
        return accountStatusId ==
                   AccountStatusConstants.ClosedId ||
               accountStatusId ==
                   AccountStatusConstants.CancelledId;
    }

    internal static bool HasInvalidChronology(
        BankAccount account,
        AccountOwnershipSnapshot snapshot)
    {
        return snapshot.HasInvalidChronology ||
               snapshot.EffectiveAt <
                   account.StatusEffectiveFrom ||
               snapshot.EffectiveAt <
                   account.ProductEffectiveFrom;
    }
}

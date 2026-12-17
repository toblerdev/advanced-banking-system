using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.ValueObjects;

namespace ABS.Domain.Validation;

internal static class CustomerLifecycleValidator
{
    internal static void ValidateActivation(
        Customer customer,
        CustomerLifecycleReviewEvidence reviewEvidence,
        CustomerLifecycleChangeContext changeContext)
    {
        ArgumentNullException.ThrowIfNull(reviewEvidence);

        ValidateLifecycleChange(
            customer,
            changeContext,
            customer.CustomerStatusId ==
                CustomerStatusConstants.PendingId);

        ValidateReviewEvidence(
            customer,
            reviewEvidence,
            CustomerLifecycleReviewPurpose.OnboardingCompleted,
            changeContext);
    }

    internal static void ValidateReactivation(
        Customer customer,
        CustomerLifecycleReviewEvidence reviewEvidence,
        CustomerLifecycleChangeContext changeContext)
    {
        ArgumentNullException.ThrowIfNull(reviewEvidence);

        ValidateLifecycleChange(
            customer,
            changeContext,
            customer.CustomerStatusId ==
                CustomerStatusConstants.InactiveId);

        ValidateReviewEvidence(
            customer,
            reviewEvidence,
            CustomerLifecycleReviewPurpose.ReactivationApproved,
            changeContext);
    }

    internal static void ValidateDeactivation(
        Customer customer,
        IReadOnlyCollection<CustomerLifecycleRelationship> relationships,
        CustomerLifecycleChangeContext changeContext)
    {
        ArgumentNullException.ThrowIfNull(relationships);

        ValidateLifecycleChange(
            customer,
            changeContext,
            customer.CustomerStatusId ==
                CustomerStatusConstants.ActiveId);

        ValidateRelationships(
            customer,
            relationships,
            changeContext.EffectiveAt);
    }

    internal static void ValidateDeceasedDesignation(
        Customer customer,
        CustomerDeathConfirmation deathConfirmation,
        CustomerLifecycleChangeContext changeContext)
    {
        ArgumentNullException.ThrowIfNull(deathConfirmation);

        ValidateLifecycleChange(
            customer,
            changeContext,
            customer.CustomerStatusId ==
                CustomerStatusConstants.ActiveId ||
            customer.CustomerStatusId ==
                CustomerStatusConstants.InactiveId);

        if (deathConfirmation.CustomerId != customer.CustomerId)
        {
            throw new ArgumentException(
                "Death confirmation does not belong to the customer.",
                nameof(deathConfirmation));
        }

        if (deathConfirmation.ConfirmedAt < customer.CreatedAt ||
            deathConfirmation.ConfirmedAt > changeContext.EffectiveAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(deathConfirmation),
                "Death confirmation chronology is invalid.");
        }
    }

    private static void ValidateLifecycleChange(
        Customer customer,
        CustomerLifecycleChangeContext changeContext,
        bool transitionAllowed)
    {
        ArgumentNullException.ThrowIfNull(changeContext);

        if (customer.CustomerId <=
            CustomerConstants.UnassignedCustomerId)
        {
            throw new InvalidOperationException(
                "Customer must have a persistent identity.");
        }

        if (!transitionAllowed)
        {
            throw new InvalidOperationException(
                "The lifecycle operation is not permitted for the current customer status.");
        }

        DateTimeOffset effectiveAt =
            changeContext.EffectiveAt;

        if (effectiveAt < customer.CreatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(changeContext),
                "Effective timestamp cannot precede customer creation.");
        }

        if (effectiveAt <= customer.StatusEffectiveFrom)
        {
            throw new ArgumentOutOfRangeException(
                nameof(changeContext),
                "Effective timestamp must follow the current status effective timestamp.");
        }

        if (effectiveAt < customer.UpdatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(changeContext),
                "Effective timestamp cannot precede the last customer update.");
        }
    }

    private static void ValidateReviewEvidence(
        Customer customer,
        CustomerLifecycleReviewEvidence reviewEvidence,
        CustomerLifecycleReviewPurpose requiredPurpose,
        CustomerLifecycleChangeContext changeContext)
    {
        if (reviewEvidence.CustomerId != customer.CustomerId)
        {
            throw new ArgumentException(
                "Review evidence does not belong to the customer.",
                nameof(reviewEvidence));
        }

        if (reviewEvidence.ReviewPurpose != requiredPurpose)
        {
            throw new ArgumentException(
                "Review purpose does not satisfy the lifecycle operation.",
                nameof(reviewEvidence));
        }

        if (reviewEvidence.ReviewedAt <
                customer.StatusEffectiveFrom ||
            reviewEvidence.ReviewedAt >
                changeContext.EffectiveAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(reviewEvidence),
                "Review evidence chronology is invalid.");
        }
    }

    private static void ValidateRelationships(
        Customer customer,
        IReadOnlyCollection<CustomerLifecycleRelationship> relationships,
        DateTimeOffset effectiveAt)
    {
        var accountIds = new HashSet<long>();

        bool hasBlockingRelationship = false;

        foreach (CustomerLifecycleRelationship entry in relationships)
        {
            if (entry is null)
            {
                throw new ArgumentException(
                    "Relationship collection cannot contain null entries.",
                    nameof(relationships));
            }

            CustomerAccount relationship = entry.Relationship;
            BankAccount account = entry.Account;
            RelationshipRole role = entry.Role;

            if (relationship.CustomerId != customer.CustomerId ||
                account.AccountId <= 0 ||
                relationship.AccountId != account.AccountId ||
                role.RelationshipRoleId <= 0 ||
                relationship.RelationshipRoleId !=
                    role.RelationshipRoleId)
            {
                throw new ArgumentException(
                    "Relationship identities are inconsistent.",
                    nameof(relationships));
            }

            if (!accountIds.Add(account.AccountId))
            {
                throw new ArgumentException(
                    "Duplicate customer-account relationships are not permitted.",
                    nameof(relationships));
            }

            ValidateRelationshipChronology(
                customer,
                entry,
                effectiveAt,
                nameof(relationships));

            ValidateAccountStatus(
                account,
                nameof(relationships));

            if (role.IsPrimaryOwner ||
                role.IsJointOwner ||
                role.IsPrimaryBorrower ||
                role.IsCoBorrower)
            {
                hasBlockingRelationship = true;
            }
        }

        if (hasBlockingRelationship)
        {
            throw new InvalidOperationException(
                "Customer cannot be deactivated while current ownership or borrowing relationships exist.");
        }
    }

    private static void ValidateRelationshipChronology(
        Customer customer,
        CustomerLifecycleRelationship entry,
        DateTimeOffset effectiveAt,
        string parameterName)
    {
        CustomerAccount relationship = entry.Relationship;
        BankAccount account = entry.Account;
        RelationshipRole role = entry.Role;

        if (relationship.EffectiveFrom == DateTimeOffset.MinValue ||
            account.CreatedAt == DateTimeOffset.MinValue ||
            account.StatusEffectiveFrom == DateTimeOffset.MinValue ||
            role.EffectiveFrom == DateTimeOffset.MinValue ||
            relationship.EffectiveFrom < customer.CreatedAt ||
            relationship.EffectiveFrom < account.CreatedAt ||
            relationship.EffectiveFrom > effectiveAt ||
            account.StatusEffectiveFrom < account.CreatedAt ||
            account.StatusEffectiveFrom > effectiveAt ||
            role.EffectiveFrom > effectiveAt)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                "Relationship effective chronology is invalid.");
        }
    }

    private static void ValidateAccountStatus(
        BankAccount account,
        string parameterName)
    {
        if (account.AccountStatusId ==
                AccountStatusConstants.ClosedId ||
            account.AccountStatusId ==
                AccountStatusConstants.CancelledId)
        {
            throw new ArgumentException(
                "A current relationship cannot reference a terminal account.",
                parameterName);
        }

        if (account.AccountStatusId !=
                AccountStatusConstants.PendingId &&
            account.AccountStatusId !=
                AccountStatusConstants.OpenId &&
            account.AccountStatusId !=
                AccountStatusConstants.DormantId)
        {
            throw new ArgumentException(
                "The relationship references an unsupported account status.",
                parameterName);
        }
    }
}

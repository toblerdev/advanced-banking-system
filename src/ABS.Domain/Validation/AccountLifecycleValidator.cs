using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.Services;
using ABS.Domain.ValueObjects;

namespace ABS.Domain.Validation;

internal static class AccountLifecycleValidator
{
    internal static void ValidateOpening(
        BankAccount account,
        AccountLifecycleRelationshipSnapshot relationshipSnapshot,
        IReadOnlyCollection<Customer> customers,
        IReadOnlyCollection<RelationshipRole> relationshipRoles,
        BankConfiguration bankConfiguration,
        AccountOpeningFundingEvidence fundingEvidence,
        AccountLifecycleChangeContext changeContext)
    {
        ValidateLifecycleChange(
            account,
            AccountStatusConstants.OpenId,
            changeContext);

        if (account.AccountStatusId !=
            AccountStatusConstants.PendingId)
        {
            throw new InvalidOperationException(
                "Only pending accounts may be opened.");
        }

        if (!account.Product.IsAssignable)
        {
            throw new InvalidOperationException(
                "The assigned account product is not assignable.");
        }

        ValidateRelationshipSnapshot(
            account,
            relationshipSnapshot,
            changeContext,
            terminalTransition: false);

        ArgumentNullException.ThrowIfNull(customers);
        ArgumentNullException.ThrowIfNull(relationshipRoles);
        ArgumentNullException.ThrowIfNull(bankConfiguration);
        ArgumentNullException.ThrowIfNull(fundingEvidence);

        Customer[] customerItems =
            customers.ToArray();

        RelationshipRole[] roleItems =
            relationshipRoles.ToArray();

        AccountOwnershipValidationResult ownershipResult =
            AccountOwnershipValidator.ValidateForOpening(
                account,
                relationshipSnapshot.Relationships,
                roleItems,
                bankConfiguration,
                changeContext.EffectiveAt);

        if (ownershipResult !=
            AccountOwnershipValidationResult.Valid)
        {
            throw new InvalidOperationException(
                $"Account opening ownership validation failed: {ownershipResult}.");
        }

        ValidateOpeningCustomers(
            account,
            relationshipSnapshot,
            customerItems,
            changeContext.EffectiveAt);

        ValidateOpeningRoles(
            relationshipSnapshot,
            roleItems);

        if (!bankConfiguration.IsCurrencyEnabled(
                account.Currency))
        {
            throw new InvalidOperationException(
                "Account currency is not enabled for account opening.");
        }

        ValidateOpeningFunding(
            account,
            fundingEvidence,
            changeContext);
    }

    internal static void ValidateDormancyDesignation(
        BankAccount account,
        AccountLifecycleRelationshipSnapshot relationshipSnapshot,
        IReadOnlyCollection<RelationshipRole> relationshipRoles,
        BankConfiguration bankConfiguration,
        AccountQualifyingActivityEvidence activityEvidence,
        bool grandfatheringEstablished,
        AccountLifecycleChangeContext changeContext)
    {
        ValidateLifecycleChange(
            account,
            AccountStatusConstants.DormantId,
            changeContext);

        ArgumentNullException.ThrowIfNull(bankConfiguration);
        ArgumentNullException.ThrowIfNull(activityEvidence);

        EffectiveProductConfiguration configuration =
            EffectiveProductConfigurationResolver.Resolve(
                account.Product,
                bankConfiguration,
                changeContext.EffectiveAt);

        if (!configuration.DormancyEnabled)
        {
            throw new InvalidOperationException(
                "Dormancy is disabled for the effective account product configuration.");
        }

        if (activityEvidence.AccountId != account.AccountId)
        {
            throw new ArgumentException(
                "Activity evidence must correspond to the target account.",
                nameof(activityEvidence));
        }

        if (!activityEvidence.IsComplete ||
            !activityEvidence.IsVerified)
        {
            throw new InvalidOperationException(
                "Complete and verified qualifying activity evidence is required.");
        }

        DateTimeOffset inactivityBaseline =
            account.StatusEffectiveFrom;

        if (activityEvidence.LatestQualifyingActivityAt
            is DateTimeOffset latestActivity)
        {
            if (latestActivity < account.CreatedAt ||
                latestActivity > changeContext.EffectiveAt)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(activityEvidence),
                    "Qualifying activity timestamp is outside the applicable account lifecycle.");
            }

            if (latestActivity > inactivityBaseline)
            {
                inactivityBaseline = latestActivity;
            }
        }

        TimeSpan elapsedInactivity =
            changeContext.EffectiveAt - inactivityBaseline;

        if (elapsedInactivity.Days <
            configuration.DormancyThresholdDays)
        {
            throw new InvalidOperationException(
                "The account has not reached its effective dormancy threshold.");
        }

        ValidateExistingOwnership(
            account,
            relationshipSnapshot,
            relationshipRoles,
            bankConfiguration,
            grandfatheringEstablished,
            changeContext);
    }

    internal static void ValidateReactivation(
        BankAccount account,
        AccountLifecycleRelationshipSnapshot relationshipSnapshot,
        IReadOnlyCollection<RelationshipRole> relationshipRoles,
        BankConfiguration bankConfiguration,
        AccountReactivationReviewEvidence? reviewEvidence,
        bool grandfatheringEstablished,
        AccountLifecycleChangeContext changeContext)
    {
        ValidateLifecycleChange(
            account,
            AccountStatusConstants.OpenId,
            changeContext);

        if (account.AccountStatusId !=
            AccountStatusConstants.DormantId)
        {
            throw new InvalidOperationException(
                "Only dormant accounts may be reactivated.");
        }

        ArgumentNullException.ThrowIfNull(bankConfiguration);

        EffectiveProductConfiguration configuration =
            EffectiveProductConfigurationResolver.Resolve(
                account.Product,
                bankConfiguration,
                changeContext.EffectiveAt);

        if (configuration.RequireDormancyReactivation &&
            reviewEvidence is null)
        {
            throw new InvalidOperationException(
                "Formal reactivation review evidence is required.");
        }

        if (reviewEvidence is not null)
        {
            ValidateEvidenceChronology(
                account,
                reviewEvidence.AccountId,
                reviewEvidence.ReviewedAt,
                changeContext,
                nameof(reviewEvidence));
        }

        ValidateExistingOwnership(
            account,
            relationshipSnapshot,
            relationshipRoles,
            bankConfiguration,
            grandfatheringEstablished,
            changeContext);
    }

    private static void ValidateExistingOwnership(
        BankAccount account,
        AccountLifecycleRelationshipSnapshot relationshipSnapshot,
        IReadOnlyCollection<RelationshipRole> relationshipRoles,
        BankConfiguration bankConfiguration,
        bool grandfatheringEstablished,
        AccountLifecycleChangeContext changeContext)
    {
        ValidateRelationshipSnapshot(
            account,
            relationshipSnapshot,
            changeContext,
            terminalTransition: false);

        ArgumentNullException.ThrowIfNull(relationshipRoles);

        RelationshipRole[] roleItems =
            relationshipRoles.ToArray();

        AccountOwnershipValidationResult ownershipResult =
            AccountOwnershipValidator.ValidateCurrent(
                account,
                relationshipSnapshot.Relationships,
                roleItems,
                bankConfiguration,
                changeContext.EffectiveAt,
                grandfatheringEstablished);

        if (ownershipResult is not
            (AccountOwnershipValidationResult.Valid or
             AccountOwnershipValidationResult.ValidGrandfathered))
        {
            throw new InvalidOperationException(
                $"Existing account ownership validation failed: {ownershipResult}.");
        }
    }

    internal static
        IReadOnlyCollection<AccountRelationshipArchivalInstruction>
        ValidateAndPrepareTermination(
            BankAccount account,
            AccountStatus targetStatus,
            AccountLifecycleRelationshipSnapshot relationshipSnapshot,
            AccountClosureFinancialClearance financialClearance,
            AccountClosureRestrictionClearance restrictionClearance,
            AccountLifecycleChangeContext changeContext)
    {
        ArgumentNullException.ThrowIfNull(targetStatus);

        if (!AccountOwnershipValidator.IsTerminalStatus(
            targetStatus.AccountStatusId))
        {
            throw new ArgumentException(
                "A terminal account status is required.",
                nameof(targetStatus));
        }

        ValidateLifecycleChange(
            account,
            targetStatus.AccountStatusId,
            changeContext);

        ValidateRelationshipSnapshot(
            account,
            relationshipSnapshot,
            changeContext,
            terminalTransition: true);

        ValidateFinancialClearance(
            account,
            financialClearance,
            changeContext);

        ValidateRestrictionClearance(
            account,
            restrictionClearance,
            changeContext);

        AccountOwnershipValidationResult ownershipResult =
            AccountOwnershipValidator.ValidateForTermination(
                account,
                targetStatus,
                Array.Empty<CustomerAccount>(),
                Array.Empty<RelationshipRole>(),
                changeContext.EffectiveAt);

        if (ownershipResult !=
            AccountOwnershipValidationResult.Valid)
        {
            throw new InvalidOperationException(
                $"Account termination ownership validation failed: {ownershipResult}.");
        }

        return PrepareRelationshipArchival(
            relationshipSnapshot,
            changeContext.EffectiveAt);
    }

    private static void ValidateFinancialClearance(
        BankAccount account,
        AccountClosureFinancialClearance financialClearance,
        AccountLifecycleChangeContext changeContext)
    {
        ArgumentNullException.ThrowIfNull(financialClearance);

        ValidateEvidenceChronology(
            account,
            financialClearance.AccountId,
            financialClearance.VerifiedAt,
            changeContext,
            nameof(financialClearance));

        if (!financialClearance.IsComplete ||
            !financialClearance.IsVerified)
        {
            throw new InvalidOperationException(
                "Complete and verified financial clearance is required.");
        }

        if (!account.Currency.HasSameDefinition(
                financialClearance.Currency))
        {
            throw new InvalidOperationException(
                "Financial clearance currency does not match the account currency.");
        }

        if (!financialClearance.LedgerBalanceAmount.Equals(
                account.CurrentBalance))
        {
            throw new InvalidOperationException(
                "Verified financial clearance balance does not match the account ledger balance.");
        }

        if (!account.CurrentBalance.Equals(
                Money.Zero(account.Currency)))
        {
            throw new InvalidOperationException(
                "Account termination requires an exact zero ledger balance.");
        }

        if (financialClearance.HasPendingFinancialTransactions)
        {
            throw new InvalidOperationException(
                "Pending financial transactions prevent account termination.");
        }

        if (financialClearance.HasUnresolvedFinancialObligations)
        {
            throw new InvalidOperationException(
                "Unresolved financial obligations prevent account termination.");
        }

        if (financialClearance.HasUnresolvedMonetaryHolds)
        {
            throw new InvalidOperationException(
                "Unresolved monetary holds prevent account termination.");
        }

        if (financialClearance.HasOutstandingFundingArrangements)
        {
            throw new InvalidOperationException(
                "Outstanding funding arrangements prevent account termination.");
        }

        if (!financialClearance.RequiredExternalSettlementsConfirmed)
        {
            throw new InvalidOperationException(
                "Required external settlements must be confirmed before account termination.");
        }
    }

    private static void ValidateRestrictionClearance(
        BankAccount account,
        AccountClosureRestrictionClearance restrictionClearance,
        AccountLifecycleChangeContext changeContext)
    {
        ArgumentNullException.ThrowIfNull(restrictionClearance);

        ValidateEvidenceChronology(
            account,
            restrictionClearance.AccountId,
            restrictionClearance.VerifiedAt,
            changeContext,
            nameof(restrictionClearance));

        if (!restrictionClearance.IsComplete ||
            !restrictionClearance.IsVerified)
        {
            throw new InvalidOperationException(
                "Complete and verified restriction clearance is required.");
        }

        if (restrictionClearance.HasClosureBlockingRestriction)
        {
            throw new InvalidOperationException(
                "An applicable account restriction prevents account termination.");
        }
    }

    private static
        IReadOnlyCollection<AccountRelationshipArchivalInstruction>
        PrepareRelationshipArchival(
            AccountLifecycleRelationshipSnapshot relationshipSnapshot,
            DateTimeOffset effectiveAt)
    {
        AccountRelationshipArchivalInstruction[] instructions =
            relationshipSnapshot.Relationships
                .Select(relationship =>
                    new AccountRelationshipArchivalInstruction(
                        relationship.CustomerId,
                        relationship.AccountId,
                        relationship.RelationshipRoleId,
                        relationship.EffectiveFrom,
                        effectiveAt))
                .OrderBy(instruction => instruction.CustomerId)
                .ToArray();

        return Array.AsReadOnly(instructions);
    }

    private static void ValidateLifecycleChange(
        BankAccount account,
        long newAccountStatusId,
        AccountLifecycleChangeContext changeContext)
    {
        ArgumentNullException.ThrowIfNull(account);
        ArgumentNullException.ThrowIfNull(changeContext);

        if (account.AccountId <=
            BankAccountConstants.UnassignedAccountId)
        {
            throw new InvalidOperationException(
                "A positive assigned account identity is required.");
        }

        if (!AccountOwnershipValidator.IsDepositAccount(account))
        {
            throw new InvalidOperationException(
                "Account type is not supported for lifecycle management.");
        }

        if (!account.Currency.IsSupported)
        {
            throw new InvalidOperationException(
                "Account currency is not supported for lifecycle management.");
        }

        if (!account.Currency.HasSameDefinition(
                account.Product.Currency) ||
            !account.Currency.HasSameDefinition(
                account.CurrentBalance.Currency))
        {
            throw new InvalidOperationException(
                "Account currency definition is inconsistent with the assigned product or current balance.");
        }

        if (!AccountLifecycleTransitionPolicy.IsPermitted(
            account.AccountStatusId,
            newAccountStatusId))
        {
            throw new InvalidOperationException(
                "The requested account lifecycle transition is not permitted.");
        }

        DateTimeOffset effectiveAt =
            changeContext.EffectiveAt;

        if (account.StatusEffectiveFrom ==
                DateTimeOffset.MinValue ||
            effectiveAt <= account.StatusEffectiveFrom)
        {
            throw new ArgumentOutOfRangeException(
                nameof(changeContext),
                "Lifecycle effective timestamp must follow the current status effective timestamp.");
        }

        if (effectiveAt < account.CreatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(changeContext),
                "Lifecycle effective timestamp cannot precede account creation.");
        }

        if (effectiveAt < account.UpdatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(changeContext),
                "Lifecycle effective timestamp cannot precede UpdatedAt.");
        }

        if (effectiveAt < account.ProductEffectiveFrom)
        {
            throw new ArgumentOutOfRangeException(
                nameof(changeContext),
                "Lifecycle effective timestamp cannot precede the current product assignment.");
        }
    }

    private static void ValidateRelationshipSnapshot(
        BankAccount account,
        AccountLifecycleRelationshipSnapshot relationshipSnapshot,
        AccountLifecycleChangeContext changeContext,
        bool terminalTransition)
    {
        ArgumentNullException.ThrowIfNull(
            relationshipSnapshot);

        if (relationshipSnapshot.AccountId !=
            account.AccountId)
        {
            throw new ArgumentException(
                "Relationship snapshot must correspond to the target account.",
                nameof(relationshipSnapshot));
        }

        if (!relationshipSnapshot.IsComplete ||
            !relationshipSnapshot.IsVerified)
        {
            throw new InvalidOperationException(
                "A complete and verified relationship snapshot is required.");
        }

        foreach (CustomerAccount relationship in
            relationshipSnapshot.Relationships)
        {
            if (relationship.EffectiveFrom <
                    account.CreatedAt ||
                relationship.EffectiveFrom >
                    changeContext.EffectiveAt)
            {
                throw new ArgumentException(
                    "Relationship effective timestamp is outside the applicable account lifecycle.",
                    nameof(relationshipSnapshot));
            }

            if (terminalTransition &&
                relationship.EffectiveFrom ==
                    changeContext.EffectiveAt)
            {
                throw new ArgumentException(
                    "Relationship termination must follow its effective start.",
                    nameof(relationshipSnapshot));
            }
        }
    }

    private static void ValidateOpeningCustomers(
        BankAccount account,
        AccountLifecycleRelationshipSnapshot relationshipSnapshot,
        IReadOnlyCollection<Customer> customers,
        DateTimeOffset effectiveAt)
    {
        if (customers.Any(item => item is null))
        {
            throw new ArgumentException(
                "Customer collection cannot contain null entries.",
                nameof(customers));
        }

        if (customers.Any(item => item.CustomerId <= 0))
        {
            throw new ArgumentException(
                "Customer identifiers must be positive.",
                nameof(customers));
        }

        if (customers
            .GroupBy(item => item.CustomerId)
            .Any(group => group.Count() > 1))
        {
            throw new ArgumentException(
                "Ambiguous customer definitions are not permitted.",
                nameof(customers));
        }

        Dictionary<long, Customer> customersById =
            customers.ToDictionary(
                item => item.CustomerId);

        foreach (CustomerAccount relationship in
            relationshipSnapshot.Relationships)
        {
            if (!customersById.TryGetValue(
                relationship.CustomerId,
                out Customer? customer))
            {
                throw new ArgumentException(
                    "A matching customer definition is required for every relationship.",
                    nameof(customers));
            }

            if (relationship.EffectiveFrom <
                customer.CreatedAt)
            {
                throw new ArgumentException(
                    "Relationship effective timestamp cannot precede customer creation.",
                    nameof(customers));
            }

            if (customer.CustomerStatusId !=
                    CustomerStatusConstants.ActiveId ||
                customer.StatusEffectiveFrom > effectiveAt)
            {
                throw new InvalidOperationException(
                    "All related customers must be active at account opening.");
            }

            if (customer.CustomerTypeId !=
                CustomerTypeConstants.IndividualId)
            {
                throw new InvalidOperationException(
                    "Customer classification is not supported for account opening.");
            }

            if (!account.Product.AllowIndividualCustomers)
            {
                throw new InvalidOperationException(
                    "The account product does not permit the related customer classification.");
            }
        }
    }

    private static void ValidateOpeningRoles(
        AccountLifecycleRelationshipSnapshot relationshipSnapshot,
        IReadOnlyCollection<RelationshipRole> relationshipRoles)
    {
        Dictionary<long, RelationshipRole> rolesById =
            relationshipRoles.ToDictionary(
                item => item.RelationshipRoleId);

        foreach (CustomerAccount relationship in
            relationshipSnapshot.Relationships)
        {
            RelationshipRole role =
                rolesById[relationship.RelationshipRoleId];

            if (!role.IsAssignable)
            {
                throw new InvalidOperationException(
                    "All existing relationship roles must be assignable at account opening.");
            }
        }
    }

    private static void ValidateOpeningFunding(
        BankAccount account,
        AccountOpeningFundingEvidence fundingEvidence,
        AccountLifecycleChangeContext changeContext)
    {
        ValidateEvidenceChronology(
            account,
            fundingEvidence.AccountId,
            fundingEvidence.VerifiedAt,
            changeContext,
            nameof(fundingEvidence));

        if (!fundingEvidence.IsComplete ||
            !fundingEvidence.IsVerified)
        {
            throw new InvalidOperationException(
                "Complete and verified opening funding evidence is required.");
        }

        if (!account.Currency.HasSameDefinition(
                fundingEvidence.Currency))
        {
            throw new InvalidOperationException(
                "Opening funding evidence currency does not match the account currency.");
        }

        if (fundingEvidence.QualifyingOpeningFundingAmount
                .CompareTo(
                    account.Product.MinimumOpeningDepositAmount) < 0)
        {
            throw new InvalidOperationException(
                "Qualifying opening funding does not satisfy the minimum opening deposit.");
        }

        if (fundingEvidence.ResultingLedgerBalanceAmount
                .CompareTo(
                    account.Product.MinimumBalanceAmount) < 0)
        {
            throw new InvalidOperationException(
                "Resulting opening ledger balance does not satisfy the minimum balance.");
        }
    }

    private static void ValidateEvidenceChronology(
        BankAccount account,
        long evidenceAccountId,
        DateTimeOffset verifiedAt,
        AccountLifecycleChangeContext changeContext,
        string parameterName)
    {
        if (evidenceAccountId != account.AccountId)
        {
            throw new ArgumentException(
                "Lifecycle evidence must correspond to the target account.",
                parameterName);
        }

        if (verifiedAt == DateTimeOffset.MinValue ||
            verifiedAt < account.StatusEffectiveFrom ||
            verifiedAt > changeContext.EffectiveAt)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                "Lifecycle evidence timestamp is outside the applicable status period.");
        }
    }
}

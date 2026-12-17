using ABS.Domain.Entities;
using ABS.Domain.ValueObjects;

namespace ABS.UnitTests;

internal static class AccountLifecycleTestData
{
    internal const long AccountId = 1001L;

    internal const long CustomerId = 4201L;

    internal const long RelationshipRoleId = 3101L;

    internal const long ActorId = 9001L;

    internal const long ReviewerId = 9002L;

    internal static readonly DateTimeOffset Timestamp =
        ProductConfigurationTestData.Timestamp;

    internal static readonly DateTimeOffset EffectiveAt =
        Timestamp.AddDays(400);

    internal static BankAccount CreateAccount(
        AccountStatus? status = null,
        decimal balance = 0.00m,
        AccountProduct? product = null,
        long accountId = AccountId,
        DateTimeOffset? createdAt = null,
        DateTimeOffset? statusEffectiveFrom = null,
        DateTimeOffset? productEffectiveFrom = null,
        DateTimeOffset? updatedAt = null)
    {
        DateTimeOffset creationTimestamp =
            createdAt ?? Timestamp;

        DateTimeOffset statusTimestamp =
            statusEffectiveFrom ?? creationTimestamp;

        DateTimeOffset productTimestamp =
            productEffectiveFrom ?? creationTimestamp;

        DateTimeOffset latestEffectiveTimestamp =
            statusTimestamp > productTimestamp
                ? statusTimestamp
                : productTimestamp;

        return BankAccount.Reconstitute(
            accountId: accountId,
            accountNumber: "00001001",
            product: product ??
                ProductConfigurationTestData.CreateProduct(),
            status: status ?? AccountStatus.Pending,
            balance: balance,
            statusEffectiveFrom: statusTimestamp,
            productEffectiveFrom: productTimestamp,
            createdAt: creationTimestamp,
            updatedAt: updatedAt ?? latestEffectiveTimestamp);
    }

    internal static Customer CreateCustomer(
        long customerId = CustomerId)
    {
        return CustomerAccountTestData.CreateCustomer(
            customerId: customerId,
            timestamp: Timestamp);
    }

    internal static RelationshipRole CreateRole()
    {
        return CustomerAccountTestData.CreateRole(
            relationshipRoleId: RelationshipRoleId,
            timestamp: Timestamp);
    }

    internal static CustomerAccount CreateRelationship(
        long customerId = CustomerId,
        long accountId = AccountId,
        long relationshipRoleId = RelationshipRoleId,
        DateTimeOffset? effectiveFrom = null)
    {
        return CustomerAccount.Reconstitute(
            customerId,
            accountId,
            relationshipRoleId,
            effectiveFrom ?? Timestamp);
    }

    internal static AccountLifecycleRelationshipSnapshot
        CreateSnapshot(
            IReadOnlyCollection<CustomerAccount>? relationships = null,
            long accountId = AccountId,
            bool isComplete = true,
            bool isVerified = true)
    {
        return new AccountLifecycleRelationshipSnapshot(
            accountId,
            relationships ?? [CreateRelationship()],
            isComplete,
            isVerified);
    }

    internal static AccountLifecycleChangeContext CreateContext(
        DateTimeOffset? effectiveAt = null,
        long actorId = ActorId,
        string changeReason = "Approved lifecycle test operation")
    {
        return new AccountLifecycleChangeContext(
            actorId,
            changeReason,
            effectiveAt ?? EffectiveAt);
    }

    internal static AccountOpeningFundingEvidence CreateFunding(
        decimal qualifyingOpeningFunding = 0.00m,
        decimal resultingLedgerBalance = 0.00m,
        long accountId = AccountId,
        DateTimeOffset? verifiedAt = null,
        bool isComplete = true,
        bool isVerified = true)
    {
        return new AccountOpeningFundingEvidence(
            accountId,
            verifiedAt ?? EffectiveAt,
            qualifyingOpeningFunding,
            resultingLedgerBalance,
            isComplete,
            isVerified);
    }

    internal static AccountQualifyingActivityEvidence CreateActivity(
        DateTimeOffset? latestQualifyingActivityAt = null,
        long accountId = AccountId,
        bool isComplete = true,
        bool isVerified = true)
    {
        return new AccountQualifyingActivityEvidence(
            accountId,
            latestQualifyingActivityAt,
            isComplete,
            isVerified);
    }

    internal static AccountReactivationReviewEvidence CreateReview(
        long accountId = AccountId,
        long reviewedBy = ReviewerId,
        DateTimeOffset? reviewedAt = null)
    {
        return new AccountReactivationReviewEvidence(
            accountId,
            reviewedBy,
            reviewedAt ?? EffectiveAt);
    }

    internal static AccountClosureFinancialClearance
        CreateFinancialClearance(
            decimal ledgerBalance = 0.00m,
            long accountId = AccountId,
            DateTimeOffset? verifiedAt = null,
            bool hasPendingFinancialTransactions = false,
            bool hasUnresolvedFinancialObligations = false,
            bool hasUnresolvedMonetaryHolds = false,
            bool hasOutstandingFundingArrangements = false,
            bool requiredExternalSettlementsConfirmed = true,
            bool isComplete = true,
            bool isVerified = true)
    {
        return new AccountClosureFinancialClearance(
            accountId,
            verifiedAt ?? EffectiveAt,
            ledgerBalance,
            hasPendingFinancialTransactions,
            hasUnresolvedFinancialObligations,
            hasUnresolvedMonetaryHolds,
            hasOutstandingFundingArrangements,
            requiredExternalSettlementsConfirmed,
            isComplete,
            isVerified);
    }

    internal static AccountClosureRestrictionClearance
        CreateRestrictionClearance(
            long accountId = AccountId,
            DateTimeOffset? verifiedAt = null,
            bool hasClosureBlockingRestriction = false,
            bool isComplete = true,
            bool isVerified = true)
    {
        return new AccountClosureRestrictionClearance(
            accountId,
            verifiedAt ?? EffectiveAt,
            hasClosureBlockingRestriction,
            isComplete,
            isVerified);
    }

    internal static (
        long AccountId,
        string AccountNumber,
        AccountProduct Product,
        AccountStatus Status,
        decimal Balance,
        DateTimeOffset StatusEffectiveFrom,
        DateTimeOffset ProductEffectiveFrom,
        DateTimeOffset CreatedAt,
        DateTimeOffset UpdatedAt)
        CaptureState(BankAccount account)
    {
        return (
            account.AccountId,
            account.AccountNumber,
            account.Product,
            account.Status,
            account.Balance,
            account.StatusEffectiveFrom,
            account.ProductEffectiveFrom,
            account.CreatedAt,
            account.UpdatedAt);
    }
}

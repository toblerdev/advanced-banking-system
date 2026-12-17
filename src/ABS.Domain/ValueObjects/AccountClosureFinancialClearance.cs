namespace ABS.Domain.ValueObjects;

public sealed class AccountClosureFinancialClearance
{
    public long AccountId { get; }

    public DateTimeOffset VerifiedAt { get; }

    public decimal LedgerBalance { get; }

    public bool HasPendingFinancialTransactions { get; }

    public bool HasUnresolvedFinancialObligations { get; }

    public bool HasUnresolvedMonetaryHolds { get; }

    public bool HasOutstandingFundingArrangements { get; }

    public bool RequiredExternalSettlementsConfirmed { get; }

    public bool IsComplete { get; }

    public bool IsVerified { get; }

    public AccountClosureFinancialClearance(
        long accountId,
        DateTimeOffset verifiedAt,
        decimal ledgerBalance,
        bool hasPendingFinancialTransactions,
        bool hasUnresolvedFinancialObligations,
        bool hasUnresolvedMonetaryHolds,
        bool hasOutstandingFundingArrangements,
        bool requiredExternalSettlementsConfirmed,
        bool isComplete,
        bool isVerified)
    {
        if (accountId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(accountId),
                "Account identity must be greater than zero.");
        }

        DateTimeOffset utcVerifiedAt =
            verifiedAt.ToUniversalTime();

        if (utcVerifiedAt == DateTimeOffset.MinValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(verifiedAt),
                "Verification timestamp must be valid.");
        }

        AccountId = accountId;

        VerifiedAt = utcVerifiedAt;

        LedgerBalance = ledgerBalance;

        HasPendingFinancialTransactions =
            hasPendingFinancialTransactions;

        HasUnresolvedFinancialObligations =
            hasUnresolvedFinancialObligations;

        HasUnresolvedMonetaryHolds =
            hasUnresolvedMonetaryHolds;

        HasOutstandingFundingArrangements =
            hasOutstandingFundingArrangements;

        RequiredExternalSettlementsConfirmed =
            requiredExternalSettlementsConfirmed;

        IsComplete = isComplete;

        IsVerified = isVerified;
    }
}

namespace ABS.Domain.ValueObjects;

public sealed class AccountOpeningFundingEvidence
{
    public long AccountId { get; }

    public DateTimeOffset VerifiedAt { get; }

    public decimal QualifyingOpeningFunding { get; }

    public decimal ResultingLedgerBalance { get; }

    public bool IsComplete { get; }

    public bool IsVerified { get; }

    public AccountOpeningFundingEvidence(
        long accountId,
        DateTimeOffset verifiedAt,
        decimal qualifyingOpeningFunding,
        decimal resultingLedgerBalance,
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

        QualifyingOpeningFunding =
            qualifyingOpeningFunding;

        ResultingLedgerBalance =
            resultingLedgerBalance;

        IsComplete = isComplete;

        IsVerified = isVerified;
    }
}

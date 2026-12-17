namespace ABS.Domain.ValueObjects;

public sealed class AccountReactivationReviewEvidence
{
    public long AccountId { get; }

    public long ReviewedBy { get; }

    public DateTimeOffset ReviewedAt { get; }

    public AccountReactivationReviewEvidence(
        long accountId,
        long reviewedBy,
        DateTimeOffset reviewedAt)
    {
        if (accountId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(accountId),
                "Account identity must be greater than zero.");
        }

        if (reviewedBy <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(reviewedBy),
                "Reviewer identity must be greater than zero.");
        }

        DateTimeOffset utcReviewedAt =
            reviewedAt.ToUniversalTime();

        if (utcReviewedAt == DateTimeOffset.MinValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(reviewedAt),
                "Review timestamp must be valid.");
        }

        AccountId = accountId;

        ReviewedBy = reviewedBy;

        ReviewedAt = utcReviewedAt;
    }
}

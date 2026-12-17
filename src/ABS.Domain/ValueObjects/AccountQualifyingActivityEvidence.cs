namespace ABS.Domain.ValueObjects;

public sealed class AccountQualifyingActivityEvidence
{
    public long AccountId { get; }

    public DateTimeOffset? LatestQualifyingActivityAt { get; }

    public bool IsComplete { get; }

    public bool IsVerified { get; }

    public AccountQualifyingActivityEvidence(
        long accountId,
        DateTimeOffset? latestQualifyingActivityAt,
        bool isComplete,
        bool isVerified)
    {
        if (accountId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(accountId),
                "Account identity must be greater than zero.");
        }

        DateTimeOffset? utcLatestQualifyingActivityAt =
            latestQualifyingActivityAt?.ToUniversalTime();

        if (utcLatestQualifyingActivityAt ==
            DateTimeOffset.MinValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(latestQualifyingActivityAt),
                "Qualifying activity timestamp must be valid.");
        }

        AccountId = accountId;

        LatestQualifyingActivityAt =
            utcLatestQualifyingActivityAt;

        IsComplete = isComplete;

        IsVerified = isVerified;
    }
}

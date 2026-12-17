namespace ABS.Domain.ValueObjects;

public sealed class AccountClosureRestrictionClearance
{
    public long AccountId { get; }

    public DateTimeOffset VerifiedAt { get; }

    public bool HasClosureBlockingRestriction { get; }

    public bool IsComplete { get; }

    public bool IsVerified { get; }

    public AccountClosureRestrictionClearance(
        long accountId,
        DateTimeOffset verifiedAt,
        bool hasClosureBlockingRestriction,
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

        HasClosureBlockingRestriction =
            hasClosureBlockingRestriction;

        IsComplete = isComplete;

        IsVerified = isVerified;
    }
}

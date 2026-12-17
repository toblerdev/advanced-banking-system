using ABS.Domain.Enums;

namespace ABS.Domain.ValueObjects;

public sealed class CustomerLifecycleReviewEvidence
{
    public long CustomerId { get; }

    public CustomerLifecycleReviewPurpose ReviewPurpose { get; }

    public DateTimeOffset ReviewedAt { get; }

    public CustomerLifecycleReviewEvidence(
        long customerId,
        CustomerLifecycleReviewPurpose reviewPurpose,
        DateTimeOffset reviewedAt)
    {
        if (customerId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(customerId),
                "Customer identity must be greater than zero.");
        }

        if (reviewPurpose !=
                CustomerLifecycleReviewPurpose.OnboardingCompleted &&
            reviewPurpose !=
                CustomerLifecycleReviewPurpose.ReactivationApproved)
        {
            throw new ArgumentOutOfRangeException(
                nameof(reviewPurpose),
                "Review purpose is not supported.");
        }

        DateTimeOffset utcReviewedAt =
            reviewedAt.ToUniversalTime();

        if (utcReviewedAt == DateTimeOffset.MinValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(reviewedAt),
                "Review timestamp must be valid.");
        }

        CustomerId = customerId;
        ReviewPurpose = reviewPurpose;
        ReviewedAt = utcReviewedAt;
    }
}

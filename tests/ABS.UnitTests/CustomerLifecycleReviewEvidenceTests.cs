using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public class CustomerLifecycleReviewEvidenceTests
{
    [Theory]
    [InlineData(CustomerLifecycleReviewPurpose.OnboardingCompleted)]
    [InlineData(CustomerLifecycleReviewPurpose.ReactivationApproved)]
    public void Constructor_AcceptsSupportedReviewPurpose(
        CustomerLifecycleReviewPurpose purpose)
    {
        var evidence = new CustomerLifecycleReviewEvidence(
            long.MaxValue,
            purpose,
            CustomerLifecycleTestData.Timestamp);

        Assert.Equal(long.MaxValue, evidence.CustomerId);
        Assert.Equal(purpose, evidence.ReviewPurpose);

        Assert.Equal(
            CustomerLifecycleTestData.Timestamp,
            evidence.ReviewedAt);
    }

    [Theory]
    [InlineData(-5)]
    [InlineData(0)]
    [InlineData(8)]
    public void Constructor_NormalizesReviewTimestampToUtc(
        int offsetHours)
    {
        DateTimeOffset reviewedAt =
            CustomerLifecycleTestData.Timestamp.ToOffset(
                TimeSpan.FromHours(offsetHours));

        var evidence =
            CustomerLifecycleTestData.CreateReviewEvidence(
                reviewedAt: reviewedAt);

        Assert.Equal(
            CustomerLifecycleTestData.Timestamp,
            evidence.ReviewedAt);

        Assert.Equal(
            TimeSpan.Zero,
            evidence.ReviewedAt.Offset);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(long.MinValue)]
    public void Constructor_RejectsInvalidCustomerId(
        long customerId)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => CustomerLifecycleTestData.CreateReviewEvidence(
                customerId: customerId));

        Assert.Equal("customerId", exception.ParamName);
    }

    [Theory]
    [InlineData(CustomerLifecycleReviewPurpose.Unspecified)]
    [InlineData((CustomerLifecycleReviewPurpose)(-1))]
    [InlineData((CustomerLifecycleReviewPurpose)3)]
    [InlineData((CustomerLifecycleReviewPurpose)int.MaxValue)]
    public void Constructor_RejectsUnsupportedReviewPurpose(
        CustomerLifecycleReviewPurpose purpose)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => CustomerLifecycleTestData.CreateReviewEvidence(
                purpose: purpose));

        Assert.Equal("reviewPurpose", exception.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(8)]
    public void Constructor_RejectsMinimumReviewTimestamp(
        int offsetHours)
    {
        DateTimeOffset reviewedAt =
            DateTimeOffset.MinValue.ToOffset(
                TimeSpan.FromHours(offsetHours));

        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => CustomerLifecycleTestData.CreateReviewEvidence(
                reviewedAt: reviewedAt));

        Assert.Equal("reviewedAt", exception.ParamName);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReviewOperation_RejectsMissingEvidence(
        bool reactivate)
    {
        Customer customer = CreateCustomer(reactivate);

        var before =
            CustomerLifecycleTestData.CaptureState(customer);

        var exception = Assert.Throws<ArgumentNullException>(
            () => ExecuteOperation(
                customer,
                reactivate,
                null!));

        Assert.Equal("reviewEvidence", exception.ParamName);

        Assert.Equal(
            before,
            CustomerLifecycleTestData.CaptureState(customer));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReviewOperation_RejectsEvidenceForAnotherCustomer(
        bool reactivate)
    {
        Customer customer = CreateCustomer(reactivate);

        var before =
            CustomerLifecycleTestData.CaptureState(customer);

        var evidence =
            CustomerLifecycleTestData.CreateReviewEvidence(
                purpose: GetRequiredPurpose(reactivate),
                customerId: customer.CustomerId + 1L);

        var exception = Assert.Throws<ArgumentException>(
            () => ExecuteOperation(
                customer,
                reactivate,
                evidence));

        Assert.Equal("reviewEvidence", exception.ParamName);

        Assert.Equal(
            before,
            CustomerLifecycleTestData.CaptureState(customer));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReviewOperation_RejectsIncorrectReviewPurpose(
        bool reactivate)
    {
        Customer customer = CreateCustomer(reactivate);

        var before =
            CustomerLifecycleTestData.CaptureState(customer);

        CustomerLifecycleReviewPurpose incorrectPurpose =
            reactivate
                ? CustomerLifecycleReviewPurpose.OnboardingCompleted
                : CustomerLifecycleReviewPurpose.ReactivationApproved;

        var evidence =
            CustomerLifecycleTestData.CreateReviewEvidence(
                purpose: incorrectPurpose);

        var exception = Assert.Throws<ArgumentException>(
            () => ExecuteOperation(
                customer,
                reactivate,
                evidence));

        Assert.Equal("reviewEvidence", exception.ParamName);

        Assert.Equal(
            before,
            CustomerLifecycleTestData.CaptureState(customer));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReviewOperation_RejectsReviewBeforeCurrentStatus(
        bool reactivate)
    {
        Customer customer =
            CreateCustomer(reactivate);

        var before =
            CustomerLifecycleTestData.CaptureState(customer);

        var evidence =
            CustomerLifecycleTestData.CreateReviewEvidence(
                purpose: GetRequiredPurpose(reactivate),
                reviewedAt:
                    customer.StatusEffectiveFrom.AddTicks(-1));

        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => ExecuteOperation(
                customer,
                reactivate,
                evidence));

        Assert.Equal("reviewEvidence", exception.ParamName);

        Assert.Equal(
            before,
            CustomerLifecycleTestData.CaptureState(customer));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReviewOperation_RejectsReviewAfterEffectiveTimestamp(
        bool reactivate)
    {
        Customer customer = CreateCustomer(reactivate);

        var before =
            CustomerLifecycleTestData.CaptureState(customer);

        var evidence =
            CustomerLifecycleTestData.CreateReviewEvidence(
                purpose: GetRequiredPurpose(reactivate),
                reviewedAt:
                    CustomerLifecycleTestData.EffectiveAt.AddTicks(1));

        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => ExecuteOperation(
                customer,
                reactivate,
                evidence));

        Assert.Equal("reviewEvidence", exception.ParamName);

        Assert.Equal(
            before,
            CustomerLifecycleTestData.CaptureState(customer));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void ReviewOperation_AcceptsInclusiveReviewBoundaries(
        bool reactivate,
        bool reviewAtEffectiveTimestamp)
    {
        Customer customer = CreateCustomer(reactivate);

        DateTimeOffset reviewedAt =
            reviewAtEffectiveTimestamp
                ? CustomerLifecycleTestData.EffectiveAt
                : customer.StatusEffectiveFrom;

        var evidence =
            CustomerLifecycleTestData.CreateReviewEvidence(
                purpose: GetRequiredPurpose(reactivate),
                reviewedAt: reviewedAt);

        CustomerLifecycleTransition transition =
            ExecuteOperation(
                customer,
                reactivate,
                evidence);

        Assert.Equal(
            CustomerStatusConstants.ActiveId,
            customer.CustomerStatusId);

        Assert.Equal(
            CustomerStatusConstants.ActiveId,
            transition.NewCustomerStatusId);

        Assert.Equal(
            CustomerLifecycleTestData.EffectiveAt,
            transition.EffectiveAt);

        Assert.False(transition.RequiresManualReview);
    }

    private static Customer CreateCustomer(
        bool reactivate)
    {
        return CustomerLifecycleTestData.CreateCustomer(
            customerStatusId:
                reactivate
                    ? CustomerStatusConstants.InactiveId
                    : CustomerStatusConstants.PendingId);
    }

    private static CustomerLifecycleReviewPurpose GetRequiredPurpose(
        bool reactivate)
    {
        return reactivate
            ? CustomerLifecycleReviewPurpose.ReactivationApproved
            : CustomerLifecycleReviewPurpose.OnboardingCompleted;
    }

    private static CustomerLifecycleTransition ExecuteOperation(
        Customer customer,
        bool reactivate,
        CustomerLifecycleReviewEvidence evidence)
    {
        CustomerLifecycleChangeContext context =
            CustomerLifecycleTestData.CreateContext();

        return reactivate
            ? customer.Reactivate(evidence, context)
            : customer.Activate(evidence, context);
    }
}

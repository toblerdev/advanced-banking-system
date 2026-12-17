using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public class AccountLifecycleEvidenceTests
{
    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(long.MinValue)]
    public void ChangeContext_RejectsInvalidActorIdentity(
        long actorId)
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => AccountLifecycleTestData.CreateContext(
                    actorId: actorId));

        Assert.Equal("actorId", exception.ParamName);
    }

    [Fact]
    public void ChangeContext_RejectsNullReason()
    {
        var exception =
            Assert.Throws<ArgumentNullException>(
                () => AccountLifecycleTestData.CreateContext(
                    changeReason: null!));

        Assert.Equal("changeReason", exception.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("     ")]
    [InlineData("\u3000")]
    [InlineData("\u00A0")]
    public void ChangeContext_RejectsEmptyOrWhitespaceReason(
        string reason)
    {
        var exception =
            Assert.Throws<ArgumentException>(
                () => AccountLifecycleTestData.CreateContext(
                    changeReason: reason));

        Assert.Equal("changeReason", exception.ParamName);
    }

    [Fact]
    public void ChangeContext_TrimsSurroundingWhitespace()
    {
        AccountLifecycleChangeContext context =
            AccountLifecycleTestData.CreateContext(
                changeReason:
                    "\u3000  Approved account opening  \u3000");

        Assert.Equal(
            "Approved account opening",
            context.ChangeReason);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(254, true)]
    [InlineData(255, true)]
    [InlineData(256, false)]
    [InlineData(500, false)]
    public void ChangeContext_EnforcesMaximumReasonLength(
        int length,
        bool expectedSuccess)
    {
        string reason = new string('A', length);

        if (expectedSuccess)
        {
            AccountLifecycleChangeContext context =
                AccountLifecycleTestData.CreateContext(
                    changeReason: "  " + reason + "  ");

            Assert.Equal(reason, context.ChangeReason);

            return;
        }

        var exception =
            Assert.Throws<ArgumentException>(
                () => AccountLifecycleTestData.CreateContext(
                    changeReason: reason));

        Assert.Equal("changeReason", exception.ParamName);
    }

    [Theory]
    [InlineData(255, true)]
    [InlineData(256, false)]
    public void ChangeContext_CountsSupplementaryUnicodeScalars(
        int scalarCount,
        bool expectedSuccess)
    {
        string reason = string.Concat(
            Enumerable.Repeat("\U0001F600", scalarCount));

        if (expectedSuccess)
        {
            AccountLifecycleChangeContext context =
                AccountLifecycleTestData.CreateContext(
                    changeReason: reason);

            Assert.Equal(reason, context.ChangeReason);

            Assert.Equal(
                scalarCount * 2,
                context.ChangeReason.Length);

            return;
        }

        Assert.Throws<ArgumentException>(
            () => AccountLifecycleTestData.CreateContext(
                changeReason: reason));
    }

    [Fact]
    public void ChangeContext_AcceptsMixedUnicodeAtScalarLimit()
    {
        string reason =
            new string('A',
                BankAccountConstants.ChangeReasonMaxLength - 1)
            + "\U0001F600";

        AccountLifecycleChangeContext context =
            AccountLifecycleTestData.CreateContext(
                changeReason: reason);

        Assert.Equal(reason, context.ChangeReason);

        Assert.Equal(256, context.ChangeReason.Length);
    }

    [Theory]
    [InlineData(0x0000)]
    [InlineData(0x0001)]
    [InlineData(0x0009)]
    [InlineData(0x000A)]
    [InlineData(0x000D)]
    [InlineData(0x001F)]
    [InlineData(0x007F)]
    [InlineData(0x0085)]
    [InlineData(0x009F)]
    [InlineData(0x2028)]
    [InlineData(0x2029)]
    public void ChangeContext_RejectsControlAndLineSeparatorCharacters(
        int characterCode)
    {
        string reason =
            $"Invalid{(char)characterCode}Reason";

        var exception =
            Assert.Throws<ArgumentException>(
                () => AccountLifecycleTestData.CreateContext(
                    changeReason: reason));

        Assert.Equal("changeReason", exception.ParamName);

        Assert.DoesNotContain(reason, exception.Message);
    }

    [Theory]
    [InlineData("\tApproved")]
    [InlineData("Approved\n")]
    [InlineData("\rApproved")]
    [InlineData("Approved\u2028")]
    [InlineData("\u2029Approved")]
    public void ChangeContext_RejectsInvalidCharactersBeforeTrimming(
        string reason)
    {
        Assert.Throws<ArgumentException>(
            () => AccountLifecycleTestData.CreateContext(
                changeReason: reason));
    }

    [Theory]
    [InlineData(0xD800)]
    [InlineData(0xDBFF)]
    [InlineData(0xDC00)]
    [InlineData(0xDFFF)]
    public void ChangeContext_RejectsUnpairedUnicodeSurrogates(
        int surrogateCode)
    {
        string malformedReason =
            "Approved" + (char)surrogateCode;

        var exception =
            Assert.Throws<ArgumentException>(
                () => AccountLifecycleTestData.CreateContext(
                    changeReason: malformedReason));

        Assert.Equal("changeReason", exception.ParamName);
    }

    [Fact]
    public void ChangeContext_RejectsInvalidSurrogateSequence()
    {
        string malformedReason =
            new string(['\uD800', '\uD800']);

        Assert.Throws<ArgumentException>(
            () => AccountLifecycleTestData.CreateContext(
                changeReason: malformedReason));
    }

    [Fact]
    public void ChangeContext_DoesNotDiscloseRejectedReasonContent()
    {
        string reason =
            "Private test reason " + new string('X', 255);

        var exception =
            Assert.Throws<ArgumentException>(
                () => AccountLifecycleTestData.CreateContext(
                    changeReason: reason));

        Assert.DoesNotContain(
            "Private test reason",
            exception.Message);
    }

    [Fact]
    public void ChangeContext_RejectsMinimumTimestamp()
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => AccountLifecycleTestData.CreateContext(
                    effectiveAt: DateTimeOffset.MinValue));

        Assert.Equal("effectiveAt", exception.ParamName);
    }

    [Theory]
    [InlineData(-8)]
    [InlineData(0)]
    [InlineData(8)]
    [InlineData(14)]
    public void ChangeContext_NormalizesTimestampToUtc(
        int offsetHours)
    {
        DateTimeOffset input =
            new DateTimeOffset(
                2026, 12, 17, 12, 0, 0,
                TimeSpan.FromHours(offsetHours));

        AccountLifecycleChangeContext context =
            AccountLifecycleTestData.CreateContext(
                effectiveAt: input,
                actorId: long.MaxValue);

        Assert.Equal(
            input.ToUniversalTime(),
            context.EffectiveAt);

        Assert.Equal(
            TimeSpan.Zero,
            context.EffectiveAt.Offset);

        Assert.Equal(long.MaxValue, context.ActorId);
    }

    [Theory]
    [InlineData("opening", 0L)]
    [InlineData("opening", -1L)]
    [InlineData("activity", 0L)]
    [InlineData("activity", -1L)]
    [InlineData("review", 0L)]
    [InlineData("review", -1L)]
    [InlineData("financial", 0L)]
    [InlineData("financial", -1L)]
    [InlineData("restriction", 0L)]
    [InlineData("restriction", -1L)]
    public void Evidence_RejectsInvalidAccountIdentity(
        string evidenceType,
        long accountId)
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => CreateEvidence(
                    evidenceType,
                    accountId,
                    AccountLifecycleTestData.EffectiveAt));

        Assert.Equal("accountId", exception.ParamName);
    }

    [Theory]
    [InlineData("opening", "verifiedAt")]
    [InlineData("activity", "latestQualifyingActivityAt")]
    [InlineData("review", "reviewedAt")]
    [InlineData("financial", "verifiedAt")]
    [InlineData("restriction", "verifiedAt")]
    public void Evidence_RejectsMinimumTimestamp(
        string evidenceType,
        string expectedParameterName)
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => CreateEvidence(
                    evidenceType,
                    AccountLifecycleTestData.AccountId,
                    DateTimeOffset.MinValue));

        Assert.Equal(
            expectedParameterName,
            exception.ParamName);
    }

    [Theory]
    [InlineData("opening", 8)]
    [InlineData("opening", -5)]
    [InlineData("activity", 8)]
    [InlineData("activity", -5)]
    [InlineData("review", 8)]
    [InlineData("review", -5)]
    [InlineData("financial", 8)]
    [InlineData("financial", -5)]
    [InlineData("restriction", 8)]
    [InlineData("restriction", -5)]
    public void Evidence_NormalizesTimestampToUtc(
        string evidenceType,
        int offsetHours)
    {
        DateTimeOffset input =
            new DateTimeOffset(
                2026, 12, 17, 12, 0, 0,
                TimeSpan.FromHours(offsetHours));

        object evidence = CreateEvidence(
            evidenceType,
            AccountLifecycleTestData.AccountId,
            input);

        DateTimeOffset timestamp = evidence switch
        {
            AccountOpeningFundingEvidence item =>
                item.VerifiedAt,

            AccountQualifyingActivityEvidence item =>
                item.LatestQualifyingActivityAt
                    ?? throw new InvalidOperationException(),

            AccountReactivationReviewEvidence item =>
                item.ReviewedAt,

            AccountClosureFinancialClearance item =>
                item.VerifiedAt,

            AccountClosureRestrictionClearance item =>
                item.VerifiedAt,

            _ => throw new InvalidOperationException()
        };

        Assert.Equal(input.ToUniversalTime(), timestamp);

        Assert.Equal(TimeSpan.Zero, timestamp.Offset);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(long.MinValue)]
    public void ReactivationReview_RejectsInvalidReviewerIdentity(
        long reviewerId)
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => AccountLifecycleTestData.CreateReview(
                    reviewedBy: reviewerId));

        Assert.Equal("reviewedBy", exception.ParamName);
    }

    [Fact]
    public void ReactivationReview_PreservesEvidenceIdentity()
    {
        AccountReactivationReviewEvidence evidence =
            AccountLifecycleTestData.CreateReview(
                accountId: 1005L,
                reviewedBy: 9005L);

        Assert.Equal(1005L, evidence.AccountId);

        Assert.Equal(9005L, evidence.ReviewedBy);

        Assert.Equal(
            AccountLifecycleTestData.EffectiveAt,
            evidence.ReviewedAt);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Evidence_PreservesCompletenessAndVerificationFlags(
        bool isComplete,
        bool isVerified)
    {
        AccountOpeningFundingEvidence opening =
            AccountLifecycleTestData.CreateFunding(
                isComplete: isComplete,
                isVerified: isVerified);

        AccountQualifyingActivityEvidence activity =
            AccountLifecycleTestData.CreateActivity(
                isComplete: isComplete,
                isVerified: isVerified);

        AccountClosureFinancialClearance financial =
            AccountLifecycleTestData.CreateFinancialClearance(
                isComplete: isComplete,
                isVerified: isVerified);

        AccountClosureRestrictionClearance restriction =
            AccountLifecycleTestData.CreateRestrictionClearance(
                isComplete: isComplete,
                isVerified: isVerified);

        AccountLifecycleRelationshipSnapshot snapshot =
            AccountLifecycleTestData.CreateSnapshot(
                relationships: [],
                isComplete: isComplete,
                isVerified: isVerified);

        Assert.Equal(isComplete, opening.IsComplete);
        Assert.Equal(isVerified, opening.IsVerified);

        Assert.Equal(isComplete, activity.IsComplete);
        Assert.Equal(isVerified, activity.IsVerified);

        Assert.Equal(isComplete, financial.IsComplete);
        Assert.Equal(isVerified, financial.IsVerified);

        Assert.Equal(isComplete, restriction.IsComplete);
        Assert.Equal(isVerified, restriction.IsVerified);

        Assert.Equal(isComplete, snapshot.IsComplete);
        Assert.Equal(isVerified, snapshot.IsVerified);

        Assert.Null(activity.LatestQualifyingActivityAt);

        Assert.Empty(snapshot.Relationships);
    }

    [Fact]
    public void OpeningFunding_PreservesIneligibleFinancialValues()
    {
        AccountOpeningFundingEvidence evidence =
            AccountLifecycleTestData.CreateFunding(
                qualifyingOpeningFunding: -0.01m,
                resultingLedgerBalance: -0.02m);

        Assert.Equal(
            -0.01m,
            evidence.QualifyingOpeningFunding);

        Assert.Equal(
            -0.02m,
            evidence.ResultingLedgerBalance);
    }

    [Fact]
    public void FinancialClearance_PreservesUnresolvedConditions()
    {
        AccountClosureFinancialClearance evidence =
            AccountLifecycleTestData.CreateFinancialClearance(
                ledgerBalance: -50.00m,
                hasPendingFinancialTransactions: true,
                hasUnresolvedFinancialObligations: true,
                hasUnresolvedMonetaryHolds: true,
                hasOutstandingFundingArrangements: true,
                requiredExternalSettlementsConfirmed: false);

        Assert.Equal(-50.00m, evidence.LedgerBalance);

        Assert.True(evidence.HasPendingFinancialTransactions);

        Assert.True(evidence.HasUnresolvedFinancialObligations);

        Assert.True(evidence.HasUnresolvedMonetaryHolds);

        Assert.True(evidence.HasOutstandingFundingArrangements);

        Assert.False(
            evidence.RequiredExternalSettlementsConfirmed);
    }

    [Fact]
    public void RestrictionClearance_PreservesBlockingRestriction()
    {
        AccountClosureRestrictionClearance evidence =
            AccountLifecycleTestData.CreateRestrictionClearance(
                hasClosureBlockingRestriction: true);

        Assert.True(evidence.HasClosureBlockingRestriction);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    public void RelationshipSnapshot_RejectsInvalidAccountIdentity(
        long accountId)
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => AccountLifecycleTestData.CreateSnapshot(
                    relationships: [],
                    accountId: accountId));

        Assert.Equal("accountId", exception.ParamName);
    }

    [Fact]
    public void RelationshipSnapshot_RejectsNullCollection()
    {
        var exception =
            Assert.Throws<ArgumentNullException>(
                () => new AccountLifecycleRelationshipSnapshot(
                    AccountLifecycleTestData.AccountId,
                    null!,
                    isComplete: true,
                    isVerified: true));

        Assert.Equal("relationships", exception.ParamName);
    }

    [Fact]
    public void RelationshipSnapshot_RejectsNullEntry()
    {
        var exception =
            Assert.Throws<ArgumentException>(
                () => AccountLifecycleTestData.CreateSnapshot(
                    relationships: [null!]));

        Assert.Equal("relationships", exception.ParamName);
    }

    [Fact]
    public void RelationshipSnapshot_RejectsRelationshipForAnotherAccount()
    {
        CustomerAccount relationship =
            AccountLifecycleTestData.CreateRelationship(
                accountId:
                    AccountLifecycleTestData.AccountId + 1);

        var exception =
            Assert.Throws<ArgumentException>(
                () => AccountLifecycleTestData.CreateSnapshot(
                    relationships: [relationship]));

        Assert.Equal("relationships", exception.ParamName);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RelationshipSnapshot_RejectsDuplicateCustomerRelationships(
        bool differentRole)
    {
        CustomerAccount first =
            AccountLifecycleTestData.CreateRelationship();

        CustomerAccount second =
            AccountLifecycleTestData.CreateRelationship(
                relationshipRoleId:
                    first.RelationshipRoleId +
                        (differentRole ? 1L : 0L));

        var exception =
            Assert.Throws<ArgumentException>(
                () => AccountLifecycleTestData.CreateSnapshot(
                    relationships: [first, second]));

        Assert.Equal("relationships", exception.ParamName);
    }

    [Fact]
    public void RelationshipSnapshot_AcceptsDistinctCustomersWithSameRole()
    {
        CustomerAccount first =
            AccountLifecycleTestData.CreateRelationship();

        CustomerAccount second =
            AccountLifecycleTestData.CreateRelationship(
                customerId: first.CustomerId + 1);

        AccountLifecycleRelationshipSnapshot snapshot =
            AccountLifecycleTestData.CreateSnapshot(
                relationships: [first, second]);

        Assert.Equal(2, snapshot.Relationships.Count);
    }

    [Fact]
    public void RelationshipSnapshot_DefensivelyCopiesCallerCollection()
    {
        CustomerAccount relationship =
            AccountLifecycleTestData.CreateRelationship();

        var source =
            new List<CustomerAccount> { relationship };

        AccountLifecycleRelationshipSnapshot snapshot =
            AccountLifecycleTestData.CreateSnapshot(
                relationships: source);

        source.Clear();

        Assert.Same(
            relationship,
            Assert.Single(snapshot.Relationships));
    }

    [Fact]
    public void RelationshipSnapshot_ExposesReadOnlyCollection()
    {
        AccountLifecycleRelationshipSnapshot snapshot =
            AccountLifecycleTestData.CreateSnapshot();

        ICollection<CustomerAccount> collection =
            Assert.IsAssignableFrom<ICollection<CustomerAccount>>(
                snapshot.Relationships);

        Assert.True(collection.IsReadOnly);

        Assert.Throws<NotSupportedException>(
            () => collection.Clear());

        Assert.Single(snapshot.Relationships);
    }

    private static object CreateEvidence(
        string evidenceType,
        long accountId,
        DateTimeOffset timestamp)
    {
        return evidenceType switch
        {
            "opening" =>
                AccountLifecycleTestData.CreateFunding(
                    accountId: accountId,
                    verifiedAt: timestamp),

            "activity" =>
                AccountLifecycleTestData.CreateActivity(
                    accountId: accountId,
                    latestQualifyingActivityAt: timestamp),

            "review" =>
                AccountLifecycleTestData.CreateReview(
                    accountId: accountId,
                    reviewedAt: timestamp),

            "financial" =>
                AccountLifecycleTestData.CreateFinancialClearance(
                    accountId: accountId,
                    verifiedAt: timestamp),

            "restriction" =>
                AccountLifecycleTestData.CreateRestrictionClearance(
                    accountId: accountId,
                    verifiedAt: timestamp),

            _ => throw new ArgumentOutOfRangeException(
                nameof(evidenceType))
        };
    }
}

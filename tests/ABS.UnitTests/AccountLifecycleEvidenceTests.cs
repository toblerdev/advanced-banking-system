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

public sealed class AccountOpeningFundingMonetaryTests
{
    private static readonly DateTimeOffset Timestamp =
        new(2026, 12, 18, 0, 0, 0, TimeSpan.Zero);

    private const long AccountId = 1001L;

    [Theory]
    [InlineData("0.00")]
    [InlineData("0.01")]
    [InlineData("100.25")]
    [InlineData("100.2500")]
    [InlineData("-0.01")]
    [InlineData("999999999999999.99")]
    [InlineData("-999999999999999.99")]
    public void Constructor_PreservesValidUsdAmounts(
        string input)
    {
        decimal amount = decimal.Parse(
            input,
            System.Globalization.CultureInfo.InvariantCulture);

        var evidence = CreateLegacy(amount, amount);

        Assert.Equal(amount, evidence.QualifyingOpeningFunding);
        Assert.Equal(amount, evidence.ResultingLedgerBalance);

        Assert.Equal(
            amount,
            evidence.QualifyingOpeningFundingAmount.Amount);

        Assert.Equal(
            amount,
            evidence.ResultingLedgerBalanceAmount.Amount);

        Assert.Equal("USD", evidence.CurrencyCode);
        Assert.Equal(1L, evidence.CurrencyId);
        Assert.Equal(2, evidence.Currency.MinorUnitDigits);

        Assert.Same(
            evidence.QualifyingOpeningFundingAmount.Currency,
            evidence.ResultingLedgerBalanceAmount.Currency);
    }

    [Theory]
    [InlineData("0.001", true)]
    [InlineData("0.001", false)]
    [InlineData("100.251", true)]
    [InlineData("100.251", false)]
    [InlineData("-0.001", true)]
    [InlineData("-0.001", false)]
    [InlineData("0.00001", true)]
    [InlineData("0.00001", false)]
    public void Constructor_RejectsInvalidUsdPrecision(
        string input,
        bool invalidFunding)
    {
        decimal amount = decimal.Parse(
            input,
            System.Globalization.CultureInfo.InvariantCulture);

        var exception = Assert.Throws<ArgumentException>(
            () => CreateLegacy(
                invalidFunding ? amount : 0m,
                invalidFunding ? 0m : amount));

        Assert.Equal(
            invalidFunding
                ? "qualifyingOpeningFunding"
                : "resultingLedgerBalance",
            exception.ParamName);
    }

    [Theory]
    [InlineData("1000000000000000.00", true)]
    [InlineData("1000000000000000.00", false)]
    [InlineData("-1000000000000000.00", true)]
    [InlineData("-1000000000000000.00", false)]
    public void Constructor_RejectsAmountsOutsideStorageCapacity(
        string input,
        bool invalidFunding)
    {
        decimal amount = decimal.Parse(
            input,
            System.Globalization.CultureInfo.InvariantCulture);

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => CreateLegacy(
                    invalidFunding ? amount : 0m,
                    invalidFunding ? 0m : amount));

        Assert.Equal(
            invalidFunding
                ? "qualifyingOpeningFunding"
                : "resultingLedgerBalance",
            exception.ParamName);
    }

    [Theory]
    [InlineData("USD", "100.25", 2)]
    [InlineData("EUR", "100.25", 2)]
    [InlineData("JPY", "100", 0)]
    [InlineData("KWD", "100.125", 3)]
    public void Create_PreservesExplicitCurrencyAndMoney(
        string currencyCode,
        string input,
        int minorUnitDigits)
    {
        decimal amount = decimal.Parse(
            input,
            System.Globalization.CultureInfo.InvariantCulture);

        Currency currency =
            Currency.Resolve(currencyCode, Timestamp);

        Money funding = Money.Create(amount, currency);
        Money balance = Money.Create(amount, currency);

        var evidence = CreateTyped(funding, balance);

        Assert.Same(currency, evidence.Currency);

        Assert.Same(
            funding,
            evidence.QualifyingOpeningFundingAmount);

        Assert.Same(
            balance,
            evidence.ResultingLedgerBalanceAmount);

        Assert.Equal(currencyCode, evidence.CurrencyCode);
        Assert.Equal(currency.CurrencyId, evidence.CurrencyId);

        Assert.Equal(
            minorUnitDigits,
            evidence.Currency.MinorUnitDigits);

        Assert.Equal(amount, evidence.QualifyingOpeningFunding);
        Assert.Equal(amount, evidence.ResultingLedgerBalance);
    }

    [Theory]
    [InlineData("USD", "EUR")]
    [InlineData("EUR", "USD")]
    [InlineData("USD", "JPY")]
    [InlineData("JPY", "USD")]
    [InlineData("USD", "KWD")]
    [InlineData("KWD", "USD")]
    public void Create_RejectsMixedCurrencies(
        string fundingCurrencyCode,
        string balanceCurrencyCode)
    {
        Money funding = Money.Zero(
            Currency.Resolve(fundingCurrencyCode, Timestamp));

        Money balance = Money.Zero(
            Currency.Resolve(balanceCurrencyCode, Timestamp));

        var exception = Assert.Throws<ArgumentException>(
            () => CreateTyped(funding, balance));

        Assert.Equal(
            "resultingLedgerBalanceAmount",
            exception.ParamName);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Create_RejectsMissingMoney(
        bool missingFunding)
    {
        Money zero = Money.Zero(
            Currency.CreateUsd(Timestamp));

        var exception =
            Assert.Throws<ArgumentNullException>(
                () => CreateTyped(
                    missingFunding ? null! : zero,
                    missingFunding ? zero : null!));

        Assert.Equal(
            missingFunding
                ? "qualifyingOpeningFundingAmount"
                : "resultingLedgerBalanceAmount",
            exception.ParamName);
    }

    [Fact]
    public void Create_AcceptsEquivalentCurrencyDefinitions()
    {
        Currency first =
            Currency.CreateUsd(Timestamp);

        Currency second =
            Currency.CreateUsd(Timestamp.AddDays(-30));

        Money funding = Money.Create(100.25m, first);
        Money balance = Money.Create(120.50m, second);

        var evidence = CreateTyped(funding, balance);

        Assert.NotSame(first, second);
        Assert.True(first.HasSameDefinition(second));

        Assert.Same(first, evidence.Currency);

        Assert.Same(
            funding,
            evidence.QualifyingOpeningFundingAmount);

        Assert.Same(
            balance,
            evidence.ResultingLedgerBalanceAmount);

        Assert.Equal(100.25m, evidence.QualifyingOpeningFunding);
        Assert.Equal(120.50m, evidence.ResultingLedgerBalance);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Create_PreservesEvidenceFlags(
        bool isComplete,
        bool isVerified)
    {
        Money zero = Money.Zero(
            Currency.CreateUsd(Timestamp));

        var evidence = AccountOpeningFundingEvidence.Create(
            AccountId,
            Timestamp,
            zero,
            zero,
            isComplete,
            isVerified);

        Assert.Equal(isComplete, evidence.IsComplete);
        Assert.Equal(isVerified, evidence.IsVerified);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(long.MinValue)]
    public void Create_RejectsInvalidAccountIdentity(
        long accountId)
    {
        Money zero = Money.Zero(
            Currency.CreateUsd(Timestamp));

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => AccountOpeningFundingEvidence.Create(
                    accountId,
                    Timestamp,
                    zero,
                    zero,
                    true,
                    true));

        Assert.Equal("accountId", exception.ParamName);
    }

    [Fact]
    public void Create_RejectsMinimumVerificationTimestamp()
    {
        Money zero = Money.Zero(
            Currency.CreateUsd(Timestamp));

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => AccountOpeningFundingEvidence.Create(
                    AccountId,
                    DateTimeOffset.MinValue,
                    zero,
                    zero,
                    true,
                    true));

        Assert.Equal("verifiedAt", exception.ParamName);
    }

    [Theory]
    [InlineData(-8)]
    [InlineData(0)]
    [InlineData(8)]
    [InlineData(14)]
    public void Create_NormalizesVerificationTimestampToUtc(
        int offsetHours)
    {
        DateTimeOffset input = new(
            2026, 12, 18, 12, 0, 0,
            TimeSpan.FromHours(offsetHours));

        Money zero = Money.Zero(
            Currency.CreateUsd(Timestamp));

        var evidence = AccountOpeningFundingEvidence.Create(
            long.MaxValue,
            input,
            zero,
            zero,
            true,
            true);

        Assert.Equal(long.MaxValue, evidence.AccountId);
        Assert.Equal(input.ToUniversalTime(), evidence.VerifiedAt);
        Assert.Equal(TimeSpan.Zero, evidence.VerifiedAt.Offset);
    }

    [Fact]
    public void Evidence_ExposesOnlyReadOnlyProperties()
    {
        Type type = typeof(AccountOpeningFundingEvidence);

        Assert.True(type.IsSealed);

        var properties = type.GetProperties();

        Assert.Equal(11, properties.Length);

        Assert.All(
            properties,
            property => Assert.False(property.CanWrite));

        Assert.Equal(
            typeof(Money),
            type.GetProperty(
                "QualifyingOpeningFundingAmount")!.PropertyType);

        Assert.Equal(
            typeof(Money),
            type.GetProperty(
                "ResultingLedgerBalanceAmount")!.PropertyType);

        Assert.Equal(
            typeof(Currency),
            type.GetProperty("Currency")!.PropertyType);
    }

    [Fact]
    public void Evidence_HasNoIndependentDecimalBackingFields()
    {
        var fields = typeof(AccountOpeningFundingEvidence)
            .GetFields(
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic);

        Assert.DoesNotContain(
            fields,
            field => field.FieldType == typeof(decimal));

        Assert.All(
            fields,
            field => Assert.True(field.IsInitOnly));
    }

    [Fact]
    public void Evidence_HasOnlyApprovedConstructionContracts()
    {
        Type type = typeof(AccountOpeningFundingEvidence);

        var constructor = Assert.Single(
            type.GetConstructors());

        Assert.Equal(
            new[]
            {
                typeof(long),
                typeof(DateTimeOffset),
                typeof(decimal),
                typeof(decimal),
                typeof(bool),
                typeof(bool)
            },
            constructor.GetParameters()
                .Select(parameter => parameter.ParameterType)
                .ToArray());

        var factory = Assert.Single(
            type.GetMethods(
                System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.Static |
                System.Reflection.BindingFlags.DeclaredOnly));

        Assert.Equal("Create", factory.Name);
        Assert.Equal(type, factory.ReturnType);

        Assert.Equal(
            new[]
            {
                typeof(long),
                typeof(DateTimeOffset),
                typeof(Money),
                typeof(Money),
                typeof(bool),
                typeof(bool)
            },
            factory.GetParameters()
                .Select(parameter => parameter.ParameterType)
                .ToArray());

        Assert.All(
            factory.GetParameters(),
            parameter =>
            {
                Assert.False(parameter.IsOptional);
                Assert.False(parameter.HasDefaultValue);
                Assert.False(parameter.IsOut);
                Assert.False(parameter.ParameterType.IsByRef);
            });
    }

    [Fact]
    public void Constructor_ValidatesIdentityBeforeMoney()
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new AccountOpeningFundingEvidence(
                    0L,
                    Timestamp,
                    0.001m,
                    decimal.MaxValue,
                    true,
                    true));

        Assert.Equal("accountId", exception.ParamName);
    }

    [Fact]
    public void Constructor_ValidatesTimestampBeforeMoney()
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new AccountOpeningFundingEvidence(
                    AccountId,
                    DateTimeOffset.MinValue,
                    0.001m,
                    decimal.MaxValue,
                    true,
                    true));

        Assert.Equal("verifiedAt", exception.ParamName);
    }

    private static AccountOpeningFundingEvidence CreateLegacy(
        decimal funding,
        decimal balance)
    {
        return new AccountOpeningFundingEvidence(
            AccountId,
            Timestamp,
            funding,
            balance,
            true,
            true);
    }

    private static AccountOpeningFundingEvidence CreateTyped(
        Money funding,
        Money balance)
    {
        return AccountOpeningFundingEvidence.Create(
            AccountId,
            Timestamp,
            funding,
            balance,
            true,
            true);
    }
}

public sealed class AccountClosureFinancialClearanceMonetaryTests
{
    private static readonly DateTimeOffset Timestamp =
        new(2026, 12, 18, 0, 0, 0, TimeSpan.Zero);

    private const long AccountId = 1001L;

    [Theory]
    [InlineData("0.00")]
    [InlineData("0.0000")]
    [InlineData("0.01")]
    [InlineData("-0.01")]
    [InlineData("100.2500")]
    [InlineData("999999999999999.99")]
    [InlineData("-999999999999999.99")]
    public void Constructor_PreservesValidUsdAmounts(
        string input)
    {
        decimal amount = decimal.Parse(
            input,
            System.Globalization.CultureInfo.InvariantCulture);

        var evidence = CreateLegacy(amount);

        Assert.Equal(amount, evidence.LedgerBalance);

        Assert.Equal(
            amount,
            evidence.LedgerBalanceAmount.Amount);

        Assert.Equal("USD", evidence.CurrencyCode);
        Assert.Equal(1L, evidence.CurrencyId);
        Assert.Equal(2, evidence.Currency.MinorUnitDigits);

        Assert.Same(
            evidence.Currency,
            evidence.LedgerBalanceAmount.Currency);
    }

    [Theory]
    [InlineData("0.001")]
    [InlineData("-0.001")]
    [InlineData("100.251")]
    [InlineData("-100.251")]
    [InlineData("0.00001")]
    [InlineData("-0.00001")]
    public void Constructor_RejectsInvalidUsdPrecision(
        string input)
    {
        decimal amount = decimal.Parse(
            input,
            System.Globalization.CultureInfo.InvariantCulture);

        var exception = Assert.Throws<ArgumentException>(
            () => CreateLegacy(amount));

        Assert.Equal("ledgerBalance", exception.ParamName);
    }

    [Theory]
    [InlineData("1000000000000000.00")]
    [InlineData("-1000000000000000.00")]
    [InlineData("79228162514264337593543950335")]
    [InlineData("-79228162514264337593543950335")]
    public void Constructor_RejectsAmountsOutsideStorageCapacity(
        string input)
    {
        decimal amount = decimal.Parse(
            input,
            System.Globalization.CultureInfo.InvariantCulture);

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => CreateLegacy(amount));

        Assert.Equal("ledgerBalance", exception.ParamName);
    }

    [Theory]
    [InlineData("USD", "100.25", 2)]
    [InlineData("EUR", "-100.25", 2)]
    [InlineData("JPY", "100", 0)]
    [InlineData("KWD", "100.125", 3)]
    public void Create_PreservesExplicitCurrencyAndMoney(
        string currencyCode,
        string input,
        int minorUnitDigits)
    {
        decimal amount = decimal.Parse(
            input,
            System.Globalization.CultureInfo.InvariantCulture);

        Currency currency =
            Currency.Resolve(currencyCode, Timestamp);

        Money balance = Money.Create(amount, currency);

        var evidence = CreateTyped(balance);

        Assert.Same(currency, evidence.Currency);
        Assert.Same(balance, evidence.LedgerBalanceAmount);

        Assert.Equal(currencyCode, evidence.CurrencyCode);
        Assert.Equal(currency.CurrencyId, evidence.CurrencyId);

        Assert.Equal(
            minorUnitDigits,
            evidence.Currency.MinorUnitDigits);

        Assert.Equal(amount, evidence.LedgerBalance);
    }

    [Fact]
    public void Create_PreservesEquivalentCurrencyDefinition()
    {
        Currency first =
            Currency.CreateUsd(Timestamp);

        Currency second =
            Currency.CreateUsd(Timestamp.AddDays(-30));

        Money balance = Money.Zero(second);

        var evidence = CreateTyped(balance);

        Assert.NotSame(first, second);
        Assert.True(first.HasSameDefinition(second));

        Assert.Same(second, evidence.Currency);

        Assert.True(
            Money.Zero(first).Equals(
                evidence.LedgerBalanceAmount));
    }

    [Fact]
    public void Create_RejectsMissingMoney()
    {
        var exception =
            Assert.Throws<ArgumentNullException>(
                () => CreateTyped(null!));

        Assert.Equal(
            "ledgerBalanceAmount",
            exception.ParamName);
    }

    [Theory]
    [InlineData(false, false, false, false, true, true, true)]
    [InlineData(true, false, false, false, true, true, true)]
    [InlineData(false, true, false, false, true, true, true)]
    [InlineData(false, false, true, false, true, true, true)]
    [InlineData(false, false, false, true, true, true, true)]
    [InlineData(false, false, false, false, false, true, true)]
    [InlineData(false, false, false, false, true, false, true)]
    [InlineData(false, false, false, false, true, true, false)]
    [InlineData(true, true, true, true, false, false, false)]
    public void Construction_PreservesEveryFinancialClearanceFlag(
        bool pending,
        bool obligations,
        bool holds,
        bool funding,
        bool settlement,
        bool complete,
        bool verified)
    {
        Money zero = Money.Zero(
            Currency.CreateUsd(Timestamp));

        var typed = AccountClosureFinancialClearance.Create(
            AccountId,
            Timestamp,
            zero,
            pending,
            obligations,
            holds,
            funding,
            settlement,
            complete,
            verified);

        var legacy = new AccountClosureFinancialClearance(
            AccountId,
            Timestamp,
            0m,
            pending,
            obligations,
            holds,
            funding,
            settlement,
            complete,
            verified);

        foreach (var evidence in new[] { typed, legacy })
        {
            Assert.Equal(
                pending,
                evidence.HasPendingFinancialTransactions);

            Assert.Equal(
                obligations,
                evidence.HasUnresolvedFinancialObligations);

            Assert.Equal(
                holds,
                evidence.HasUnresolvedMonetaryHolds);

            Assert.Equal(
                funding,
                evidence.HasOutstandingFundingArrangements);

            Assert.Equal(
                settlement,
                evidence.RequiredExternalSettlementsConfirmed);

            Assert.Equal(complete, evidence.IsComplete);
            Assert.Equal(verified, evidence.IsVerified);

            Assert.Equal(0m, evidence.LedgerBalance);
        }
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(long.MinValue)]
    public void Create_RejectsInvalidAccountIdentity(
        long accountId)
    {
        Money zero = Money.Zero(
            Currency.CreateUsd(Timestamp));

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => AccountClosureFinancialClearance.Create(
                    accountId,
                    Timestamp,
                    zero,
                    false,
                    false,
                    false,
                    false,
                    true,
                    true,
                    true));

        Assert.Equal("accountId", exception.ParamName);
    }

    [Fact]
    public void Create_RejectsMinimumVerificationTimestamp()
    {
        Money zero = Money.Zero(
            Currency.CreateUsd(Timestamp));

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => AccountClosureFinancialClearance.Create(
                    AccountId,
                    DateTimeOffset.MinValue,
                    zero,
                    false,
                    false,
                    false,
                    false,
                    true,
                    true,
                    true));

        Assert.Equal("verifiedAt", exception.ParamName);
    }

    [Theory]
    [InlineData(-8)]
    [InlineData(0)]
    [InlineData(8)]
    [InlineData(14)]
    public void Create_NormalizesVerificationTimestampToUtc(
        int offsetHours)
    {
        DateTimeOffset input = new(
            2026, 12, 18, 12, 0, 0,
            TimeSpan.FromHours(offsetHours));

        Money zero = Money.Zero(
            Currency.CreateUsd(Timestamp));

        var evidence = AccountClosureFinancialClearance.Create(
            long.MaxValue,
            input,
            zero,
            false,
            false,
            false,
            false,
            true,
            true,
            true);

        Assert.Equal(long.MaxValue, evidence.AccountId);
        Assert.Equal(input.ToUniversalTime(), evidence.VerifiedAt);
        Assert.Equal(TimeSpan.Zero, evidence.VerifiedAt.Offset);
    }

    [Fact]
    public void Evidence_ExposesOnlyReadOnlyProperties()
    {
        Type type = typeof(AccountClosureFinancialClearance);

        Assert.True(type.IsSealed);

        var properties = type.GetProperties();

        Assert.Equal(14, properties.Length);

        Assert.All(
            properties,
            property => Assert.False(property.CanWrite));

        Assert.Equal(
            typeof(Money),
            type.GetProperty(
                "LedgerBalanceAmount")!.PropertyType);

        Assert.Equal(
            typeof(decimal),
            type.GetProperty(
                "LedgerBalance")!.PropertyType);

        Assert.Equal(
            typeof(Currency),
            type.GetProperty("Currency")!.PropertyType);
    }

    [Fact]
    public void Evidence_HasNoIndependentDecimalBackingFields()
    {
        var fields = typeof(AccountClosureFinancialClearance)
            .GetFields(
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic);

        Assert.DoesNotContain(
            fields,
            field => field.FieldType == typeof(decimal));

        Assert.All(
            fields,
            field => Assert.True(field.IsInitOnly));
    }

    [Fact]
    public void Evidence_HasOnlyApprovedConstructionContracts()
    {
        Type type = typeof(AccountClosureFinancialClearance);

        var constructor = Assert.Single(
            type.GetConstructors());

        Assert.Equal(
            new[]
            {
                typeof(long),
                typeof(DateTimeOffset),
                typeof(decimal),
                typeof(bool),
                typeof(bool),
                typeof(bool),
                typeof(bool),
                typeof(bool),
                typeof(bool),
                typeof(bool)
            },
            constructor.GetParameters()
                .Select(parameter => parameter.ParameterType)
                .ToArray());

        var factory = Assert.Single(
            type.GetMethods(
                System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.Static |
                System.Reflection.BindingFlags.DeclaredOnly));

        Assert.Equal("Create", factory.Name);
        Assert.Equal(type, factory.ReturnType);

        Assert.Equal(
            new[]
            {
                typeof(long),
                typeof(DateTimeOffset),
                typeof(Money),
                typeof(bool),
                typeof(bool),
                typeof(bool),
                typeof(bool),
                typeof(bool),
                typeof(bool),
                typeof(bool)
            },
            factory.GetParameters()
                .Select(parameter => parameter.ParameterType)
                .ToArray());

        Assert.All(
            constructor.GetParameters()
                .Concat(factory.GetParameters()),
            parameter =>
            {
                Assert.False(parameter.IsOptional);
                Assert.False(parameter.HasDefaultValue);
                Assert.False(parameter.IsOut);
                Assert.False(parameter.ParameterType.IsByRef);
            });
    }

    [Fact]
    public void Constructor_ValidatesIdentityBeforeMoney()
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new AccountClosureFinancialClearance(
                    0L,
                    Timestamp,
                    0.001m,
                    false,
                    false,
                    false,
                    false,
                    true,
                    true,
                    true));

        Assert.Equal("accountId", exception.ParamName);
    }

    [Fact]
    public void Constructor_ValidatesTimestampBeforeMoney()
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new AccountClosureFinancialClearance(
                    AccountId,
                    DateTimeOffset.MinValue,
                    decimal.MaxValue,
                    false,
                    false,
                    false,
                    false,
                    true,
                    true,
                    true));

        Assert.Equal("verifiedAt", exception.ParamName);
    }

    [Fact]
    public void Create_ValidatesIdentityBeforeMissingMoney()
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => AccountClosureFinancialClearance.Create(
                    0L,
                    Timestamp,
                    null!,
                    false,
                    false,
                    false,
                    false,
                    true,
                    true,
                    true));

        Assert.Equal("accountId", exception.ParamName);
    }

    [Fact]
    public void Create_ValidatesTimestampBeforeMissingMoney()
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => AccountClosureFinancialClearance.Create(
                    AccountId,
                    DateTimeOffset.MinValue,
                    null!,
                    false,
                    false,
                    false,
                    false,
                    true,
                    true,
                    true));

        Assert.Equal("verifiedAt", exception.ParamName);
    }

    private static AccountClosureFinancialClearance CreateLegacy(
        decimal balance)
    {
        return new AccountClosureFinancialClearance(
            AccountId,
            Timestamp,
            balance,
            false,
            false,
            false,
            false,
            true,
            true,
            true);
    }

    private static AccountClosureFinancialClearance CreateTyped(
        Money balance)
    {
        return AccountClosureFinancialClearance.Create(
            AccountId,
            Timestamp,
            balance,
            false,
            false,
            false,
            false,
            true,
            true,
            true);
    }
}

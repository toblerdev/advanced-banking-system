using ABS.Domain.Entities;

namespace ABS.Domain.ValueObjects;

public sealed class AccountOpeningFundingEvidence
{
    public long AccountId { get; }

    public DateTimeOffset VerifiedAt { get; }

    public Currency Currency =>
        QualifyingOpeningFundingAmount.Currency;

    public long CurrencyId => Currency.CurrencyId;

    public string CurrencyCode => Currency.CurrencyCode;

    public Money QualifyingOpeningFundingAmount { get; }

    public Money ResultingLedgerBalanceAmount { get; }

    public decimal QualifyingOpeningFunding =>
        QualifyingOpeningFundingAmount.Amount;

    public decimal ResultingLedgerBalance =>
        ResultingLedgerBalanceAmount.Amount;

    public bool IsComplete { get; }

    public bool IsVerified { get; }

    // Compatibility constructor for the initial USD-only release.
    public AccountOpeningFundingEvidence(
        long accountId,
        DateTimeOffset verifiedAt,
        decimal qualifyingOpeningFunding,
        decimal resultingLedgerBalance,
        bool isComplete,
        bool isVerified)
    {
        DateTimeOffset utcVerifiedAt =
            ValidateIdentityAndTimestamp(accountId, verifiedAt);

        Currency currency =
            Currency.CreateUsd(utcVerifiedAt);

        AccountId = accountId;

        VerifiedAt = utcVerifiedAt;

        QualifyingOpeningFundingAmount =
            CreateMonetaryAmount(
                qualifyingOpeningFunding,
                currency,
                nameof(qualifyingOpeningFunding));

        ResultingLedgerBalanceAmount =
            CreateMonetaryAmount(
                resultingLedgerBalance,
                currency,
                nameof(resultingLedgerBalance));

        IsComplete = isComplete;

        IsVerified = isVerified;
    }

    private AccountOpeningFundingEvidence(
        long accountId,
        DateTimeOffset verifiedAt,
        Money qualifyingOpeningFundingAmount,
        Money resultingLedgerBalanceAmount,
        bool isComplete,
        bool isVerified)
    {
        DateTimeOffset utcVerifiedAt =
            ValidateIdentityAndTimestamp(accountId, verifiedAt);

        ArgumentNullException.ThrowIfNull(
            qualifyingOpeningFundingAmount);

        ArgumentNullException.ThrowIfNull(
            resultingLedgerBalanceAmount);

        if (!qualifyingOpeningFundingAmount.Currency
            .HasSameDefinition(resultingLedgerBalanceAmount.Currency))
        {
            throw new ArgumentException(
                "Opening funding and resulting ledger balance " +
                "must use the same currency definition.",
                nameof(resultingLedgerBalanceAmount));
        }

        AccountId = accountId;

        VerifiedAt = utcVerifiedAt;

        QualifyingOpeningFundingAmount =
            qualifyingOpeningFundingAmount;

        ResultingLedgerBalanceAmount =
            resultingLedgerBalanceAmount;

        IsComplete = isComplete;

        IsVerified = isVerified;
    }

    public static AccountOpeningFundingEvidence Create(
        long accountId,
        DateTimeOffset verifiedAt,
        Money qualifyingOpeningFundingAmount,
        Money resultingLedgerBalanceAmount,
        bool isComplete,
        bool isVerified)
    {
        return new AccountOpeningFundingEvidence(
            accountId,
            verifiedAt,
            qualifyingOpeningFundingAmount,
            resultingLedgerBalanceAmount,
            isComplete,
            isVerified);
    }

    private static DateTimeOffset ValidateIdentityAndTimestamp(
        long accountId,
        DateTimeOffset verifiedAt)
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

        return utcVerifiedAt;
    }

    private static Money CreateMonetaryAmount(
        decimal amount,
        Currency currency,
        string parameterName)
    {
        try
        {
            return Money.Create(amount, currency);
        }
        catch (ArgumentOutOfRangeException exception)
            when (exception.ParamName == "amount")
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                "Financial evidence exceeds monetary storage capacity.");
        }
        catch (ArgumentException exception)
            when (exception.ParamName == "amount")
        {
            throw new ArgumentException(
                "Financial evidence does not conform to currency precision.",
                parameterName,
                exception);
        }
    }
}

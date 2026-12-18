using ABS.Domain.Entities;

namespace ABS.Domain.ValueObjects;

public sealed class AccountClosureFinancialClearance
{
    public long AccountId { get; }

    public DateTimeOffset VerifiedAt { get; }

    public Currency Currency => LedgerBalanceAmount.Currency;

    public long CurrencyId => Currency.CurrencyId;

    public string CurrencyCode => Currency.CurrencyCode;

    public Money LedgerBalanceAmount { get; }

    public decimal LedgerBalance => LedgerBalanceAmount.Amount;

    public bool HasPendingFinancialTransactions { get; }

    public bool HasUnresolvedFinancialObligations { get; }

    public bool HasUnresolvedMonetaryHolds { get; }

    public bool HasOutstandingFundingArrangements { get; }

    public bool RequiredExternalSettlementsConfirmed { get; }

    public bool IsComplete { get; }

    public bool IsVerified { get; }

    // Compatibility constructor for the initial USD-only release.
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
        DateTimeOffset utcVerifiedAt =
            ValidateIdentityAndTimestamp(accountId, verifiedAt);

        Currency currency =
            Currency.CreateUsd(utcVerifiedAt);

        AccountId = accountId;

        VerifiedAt = utcVerifiedAt;

        LedgerBalanceAmount =
            CreateMonetaryAmount(ledgerBalance, currency);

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

    private AccountClosureFinancialClearance(
        long accountId,
        DateTimeOffset verifiedAt,
        Money ledgerBalanceAmount,
        bool hasPendingFinancialTransactions,
        bool hasUnresolvedFinancialObligations,
        bool hasUnresolvedMonetaryHolds,
        bool hasOutstandingFundingArrangements,
        bool requiredExternalSettlementsConfirmed,
        bool isComplete,
        bool isVerified)
    {
        DateTimeOffset utcVerifiedAt =
            ValidateIdentityAndTimestamp(accountId, verifiedAt);

        ArgumentNullException.ThrowIfNull(ledgerBalanceAmount);

        AccountId = accountId;

        VerifiedAt = utcVerifiedAt;

        LedgerBalanceAmount = ledgerBalanceAmount;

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

    public static AccountClosureFinancialClearance Create(
        long accountId,
        DateTimeOffset verifiedAt,
        Money ledgerBalanceAmount,
        bool hasPendingFinancialTransactions,
        bool hasUnresolvedFinancialObligations,
        bool hasUnresolvedMonetaryHolds,
        bool hasOutstandingFundingArrangements,
        bool requiredExternalSettlementsConfirmed,
        bool isComplete,
        bool isVerified)
    {
        return new AccountClosureFinancialClearance(
            accountId,
            verifiedAt,
            ledgerBalanceAmount,
            hasPendingFinancialTransactions,
            hasUnresolvedFinancialObligations,
            hasUnresolvedMonetaryHolds,
            hasOutstandingFundingArrangements,
            requiredExternalSettlementsConfirmed,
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
        decimal ledgerBalance,
        Currency currency)
    {
        try
        {
            return Money.Create(ledgerBalance, currency);
        }
        catch (ArgumentOutOfRangeException exception)
            when (exception.ParamName == "amount")
        {
            throw new ArgumentOutOfRangeException(
                nameof(ledgerBalance),
                "Financial evidence exceeds monetary storage capacity.");
        }
        catch (ArgumentException exception)
            when (exception.ParamName == "amount")
        {
            throw new ArgumentException(
                "Financial evidence does not conform to currency precision.",
                nameof(ledgerBalance),
                exception);
        }
    }
}

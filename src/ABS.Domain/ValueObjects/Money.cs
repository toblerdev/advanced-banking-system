using ABS.Domain.Constants;
using ABS.Domain.Entities;

namespace ABS.Domain.ValueObjects;

public sealed class Money :
    IEquatable<Money>,
    IComparable<Money>
{
    public decimal Amount { get; }

    public Currency Currency { get; }

    public long CurrencyId => Currency.CurrencyId;

    public string CurrencyCode => Currency.CurrencyCode;

    private Money(
        decimal amount,
        Currency currency)
    {
        ArgumentNullException.ThrowIfNull(currency);

        ValidateStorageCapacity(amount);

        ValidateCurrencyPrecision(
            amount,
            currency);

        Amount = amount;
        Currency = currency;
    }

    public static Money Create(
        decimal amount,
        Currency currency)
    {
        return new Money(
            amount,
            currency);
    }

    public static Money Zero(
        Currency currency)
    {
        return Create(
            MoneyConstants.ZeroAmount,
            currency);
    }

    public Money Add(Money other)
    {
        ArgumentNullException.ThrowIfNull(other);

        EnsureCompatibleCurrency(other);

        decimal result = checked(
            Amount + other.Amount);

        return CreateArithmeticResult(result);
    }

    public Money Subtract(Money other)
    {
        ArgumentNullException.ThrowIfNull(other);

        EnsureCompatibleCurrency(other);

        decimal result = checked(
            Amount - other.Amount);

        return CreateArithmeticResult(result);
    }

    public int CompareTo(Money? other)
    {
        if (other is null)
        {
            return 1;
        }

        EnsureCompatibleCurrency(other);

        return Amount.CompareTo(other.Amount);
    }

    public bool Equals(Money? other)
    {
        return other is not null &&
            Currency.HasSameDefinition(
                other.Currency) &&
            Amount == other.Amount;
    }

    public override bool Equals(object? obj)
    {
        return obj is Money other &&
            Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(
            Amount,
            Currency.CurrencyId,
            Currency.CurrencyCode,
            Currency.CurrencyNumericCode,
            Currency.MinorUnitDigits);
    }

    private static void ValidateStorageCapacity(
        decimal amount)
    {
        if (amount < MoneyConstants.MinStorageAmount ||
            amount > MoneyConstants.MaxStorageAmount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(amount),
                "Monetary amount exceeds supported storage capacity.");
        }
    }

    private static void ValidateCurrencyPrecision(
        decimal amount,
        Currency currency)
    {
        decimal precisionCheck = decimal.Round(
            amount,
            currency.MinorUnitDigits,
            MidpointRounding.ToEven);

        if (precisionCheck != amount)
        {
            throw new ArgumentException(
                "Monetary amount exceeds the currency's minor-unit precision.",
                nameof(amount));
        }
    }

    private void EnsureCompatibleCurrency(
        Money other)
    {
        if (!Currency.HasSameDefinition(
            other.Currency))
        {
            throw new InvalidOperationException(
                "Monetary operations require compatible currency definitions.");
        }
    }

    private Money CreateArithmeticResult(
        decimal amount)
    {
        if (amount < MoneyConstants.MinStorageAmount ||
            amount > MoneyConstants.MaxStorageAmount)
        {
            throw new OverflowException(
                "Monetary arithmetic exceeds supported storage capacity.");
        }

        return Create(
            amount,
            Currency);
    }
}

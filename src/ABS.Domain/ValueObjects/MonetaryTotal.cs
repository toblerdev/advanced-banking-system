using System.Numerics;
using ABS.Domain.Entities;

namespace ABS.Domain.ValueObjects;

public sealed class MonetaryTotal :
    IEquatable<MonetaryTotal>
{
    private static readonly BigInteger MaxDecimalCoefficient =
        new(decimal.MaxValue);

    public BigInteger MinorUnits { get; }

    public Currency Currency { get; }

    public long CurrencyId => Currency.CurrencyId;

    public string CurrencyCode => Currency.CurrencyCode;

    private MonetaryTotal(
        BigInteger minorUnits,
        Currency currency)
    {
        ArgumentNullException.ThrowIfNull(currency);

        MinorUnits = minorUnits;
        Currency = currency;
    }

    public static MonetaryTotal Create(
        BigInteger minorUnits,
        Currency currency)
    {
        return new MonetaryTotal(
            minorUnits,
            currency);
    }

    public static MonetaryTotal FromMoney(
        Money money)
    {
        ArgumentNullException.ThrowIfNull(money);

        BigInteger minorUnits =
            ConvertToMinorUnits(
                money.Amount,
                money.Currency.MinorUnitDigits);

        return Create(
            minorUnits,
            money.Currency);
    }

    public static MonetaryTotal Zero(
        Currency currency)
    {
        return Create(
            BigInteger.Zero,
            currency);
    }

    public MonetaryTotal Add(
        MonetaryTotal other)
    {
        ArgumentNullException.ThrowIfNull(other);

        EnsureCompatibleCurrency(other);

        return Create(
            MinorUnits + other.MinorUnits,
            Currency);
    }

    public MonetaryTotal Subtract(
        MonetaryTotal other)
    {
        ArgumentNullException.ThrowIfNull(other);

        EnsureCompatibleCurrency(other);

        return Create(
            MinorUnits - other.MinorUnits,
            Currency);
    }

    public decimal ToDecimal()
    {
        BigInteger coefficient =
            BigInteger.Abs(MinorUnits);

        int scale = Currency.MinorUnitDigits;

        while (scale > 0 &&
               coefficient % 10 == BigInteger.Zero)
        {
            coefficient /= 10;
            scale--;
        }

        if (coefficient > MaxDecimalCoefficient)
        {
            throw new OverflowException(
                "The monetary total cannot be represented exactly as a decimal.");
        }

        uint low = (uint)(
            coefficient & uint.MaxValue);

        uint middle = (uint)(
            (coefficient >> 32) & uint.MaxValue);

        uint high = (uint)(
            (coefficient >> 64) & uint.MaxValue);

        return new decimal(
            unchecked((int)low),
            unchecked((int)middle),
            unchecked((int)high),
            MinorUnits.Sign < 0,
            (byte)scale);
    }

    public bool Equals(
        MonetaryTotal? other)
    {
        return other is not null &&
            Currency.HasSameDefinition(
                other.Currency) &&
            MinorUnits == other.MinorUnits;
    }

    public override bool Equals(
        object? obj)
    {
        return obj is MonetaryTotal other &&
            Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(
            MinorUnits,
            Currency.CurrencyId,
            Currency.CurrencyCode,
            Currency.CurrencyNumericCode,
            Currency.MinorUnitDigits);
    }

    private void EnsureCompatibleCurrency(
        MonetaryTotal other)
    {
        if (!Currency.HasSameDefinition(
            other.Currency))
        {
            throw new InvalidOperationException(
                "Monetary totals require compatible currency definitions.");
        }
    }

    private static BigInteger ConvertToMinorUnits(
        decimal amount,
        int minorUnitDigits)
    {
        int[] bits = decimal.GetBits(amount);

        BigInteger coefficient =
            new BigInteger((uint)bits[0]) |
            (new BigInteger((uint)bits[1]) << 32) |
            (new BigInteger((uint)bits[2]) << 64);

        int scale = (bits[3] >> 16) & 0xFF;

        bool isNegative =
            (bits[3] & int.MinValue) != 0;

        int scaleDifference =
            minorUnitDigits - scale;

        if (scaleDifference >= 0)
        {
            coefficient *= BigInteger.Pow(
                10,
                scaleDifference);
        }
        else
        {
            BigInteger divisor =
                BigInteger.Pow(
                    10,
                    -scaleDifference);

            coefficient = BigInteger.DivRem(
                coefficient,
                divisor,
                out BigInteger remainder);

            if (remainder != BigInteger.Zero)
            {
                throw new InvalidOperationException(
                    "The monetary amount cannot be represented as exact minor units.");
            }
        }

        return isNegative
            ? -coefficient
            : coefficient;
    }
}

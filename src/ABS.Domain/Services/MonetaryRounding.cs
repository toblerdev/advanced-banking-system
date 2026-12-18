using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.ValueObjects;

namespace ABS.Domain.Services;

public static class MonetaryRounding
{
    private const int MinimumCalculationPrecision = 0;

    private const int MaximumCalculationPrecision = 28;

    public static decimal Round(
        decimal amount,
        int decimalPlaces,
        MonetaryRoundingMethod roundingMethod)
    {
        if (decimalPlaces < MinimumCalculationPrecision ||
            decimalPlaces > MaximumCalculationPrecision)
        {
            throw new ArgumentOutOfRangeException(
                nameof(decimalPlaces),
                "Calculation precision must be between 0 and 28.");
        }

        MidpointRounding midpointRounding =
            ResolveRoundingMethod(roundingMethod);

        return decimal.Round(
            amount,
            decimalPlaces,
            midpointRounding);
    }

    public static Money RoundToMoney(
        decimal amount,
        Currency currency,
        MonetaryRoundingMethod roundingMethod)
    {
        ArgumentNullException.ThrowIfNull(currency);

        decimal roundedAmount = Round(
            amount,
            currency.MinorUnitDigits,
            roundingMethod);

        return Money.Create(
            roundedAmount,
            currency);
    }

    private static MidpointRounding ResolveRoundingMethod(
        MonetaryRoundingMethod roundingMethod)
    {
        return roundingMethod switch
        {
            MonetaryRoundingMethod.HalfToEven =>
                MidpointRounding.ToEven,

            MonetaryRoundingMethod.HalfAwayFromZero =>
                MidpointRounding.AwayFromZero,

            MonetaryRoundingMethod.TowardZero =>
                MidpointRounding.ToZero,

            MonetaryRoundingMethod.TowardPositiveInfinity =>
                MidpointRounding.ToPositiveInfinity,

            MonetaryRoundingMethod.TowardNegativeInfinity =>
                MidpointRounding.ToNegativeInfinity,

            _ => throw new ArgumentOutOfRangeException(
                nameof(roundingMethod),
                "The monetary rounding method is not recognized.")
        };
    }
}

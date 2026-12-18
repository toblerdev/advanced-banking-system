using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.Services;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public sealed class MonetaryRoundingTests
{
    private static readonly DateTimeOffset Timestamp =
        new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static readonly Currency Usd =
        Currency.CreateUsd(Timestamp);

    public static TheoryData<
        decimal, decimal, decimal, decimal, decimal, decimal>
        RoundingCases => new()
    {
        // Amount, half-even, half-away, toward zero,
        // toward positive infinity, toward negative infinity.

        { 10.124m, 10.12m, 10.12m, 10.12m, 10.13m, 10.12m },
        { 10.125m, 10.12m, 10.13m, 10.12m, 10.13m, 10.12m },
        { 10.126m, 10.13m, 10.13m, 10.12m, 10.13m, 10.12m },
        { 10.135m, 10.14m, 10.14m, 10.13m, 10.14m, 10.13m },
        { 10.145m, 10.14m, 10.15m, 10.14m, 10.15m, 10.14m },

        { -10.124m, -10.12m, -10.12m, -10.12m, -10.12m, -10.13m },
        { -10.125m, -10.12m, -10.13m, -10.12m, -10.12m, -10.13m },
        { -10.126m, -10.13m, -10.13m, -10.12m, -10.12m, -10.13m },
        { -10.135m, -10.14m, -10.14m, -10.13m, -10.13m, -10.14m },
        { -10.145m, -10.14m, -10.15m, -10.14m, -10.14m, -10.15m },

        { 0.004m, 0m, 0m, 0m, 0.01m, 0m },
        { 0.005m, 0m, 0.01m, 0m, 0.01m, 0m },
        { 0.006m, 0.01m, 0.01m, 0m, 0.01m, 0m },

        { -0.004m, 0m, 0m, 0m, 0m, -0.01m },
        { -0.005m, 0m, -0.01m, 0m, 0m, -0.01m },
        { -0.006m, -0.01m, -0.01m, 0m, 0m, -0.01m },

        { 9.995m, 10m, 10m, 9.99m, 10m, 9.99m },
        { -9.995m, -10m, -10m, -9.99m, -9.99m, -10m },

        { 10.12501m, 10.13m, 10.13m, 10.12m, 10.13m, 10.12m },
        { -10.12501m, -10.13m, -10.13m, -10.12m, -10.12m, -10.13m },

        { 100.25m, 100.25m, 100.25m, 100.25m, 100.25m, 100.25m },
        { -100.25m, -100.25m, -100.25m, -100.25m, -100.25m, -100.25m },
        { 0m, 0m, 0m, 0m, 0m, 0m }
    };

    [Theory]
    [MemberData(nameof(RoundingCases))]
    public void Round_ApprovedMethods_ReturnExpectedResults(
        decimal amount,
        decimal halfEven,
        decimal halfAway,
        decimal towardZero,
        decimal towardPositiveInfinity,
        decimal towardNegativeInfinity)
    {
        Assert.Equal(
            halfEven,
            MonetaryRounding.Round(
                amount, 2,
                MonetaryRoundingMethod.HalfToEven));

        Assert.Equal(
            halfAway,
            MonetaryRounding.Round(
                amount, 2,
                MonetaryRoundingMethod.HalfAwayFromZero));

        Assert.Equal(
            towardZero,
            MonetaryRounding.Round(
                amount, 2,
                MonetaryRoundingMethod.TowardZero));

        Assert.Equal(
            towardPositiveInfinity,
            MonetaryRounding.Round(
                amount, 2,
                MonetaryRoundingMethod.TowardPositiveInfinity));

        Assert.Equal(
            towardNegativeInfinity,
            MonetaryRounding.Round(
                amount, 2,
                MonetaryRoundingMethod.TowardNegativeInfinity));
    }

    public static TheoryData<
        string, decimal, MonetaryRoundingMethod, decimal>
        CurrencyRoundingCases => new()
    {
        { "USD", 100.125m,
            MonetaryRoundingMethod.HalfToEven, 100.12m },

        { "USD", 100.125m,
            MonetaryRoundingMethod.HalfAwayFromZero, 100.13m },

        { "USD", -100.125m,
            MonetaryRoundingMethod.HalfToEven, -100.12m },

        { "USD", -100.125m,
            MonetaryRoundingMethod.HalfAwayFromZero, -100.13m },

        { "EUR", 100.125m,
            MonetaryRoundingMethod.HalfToEven, 100.12m },

        { "EUR", 100.125m,
            MonetaryRoundingMethod.HalfAwayFromZero, 100.13m },

        { "JPY", 100.5m,
            MonetaryRoundingMethod.HalfToEven, 100m },

        { "JPY", 101.5m,
            MonetaryRoundingMethod.HalfToEven, 102m },

        { "JPY", -100.5m,
            MonetaryRoundingMethod.HalfAwayFromZero, -101m },

        { "JPY", 100.9m,
            MonetaryRoundingMethod.TowardZero, 100m },

        { "JPY", 100.1m,
            MonetaryRoundingMethod.TowardPositiveInfinity, 101m },

        { "JPY", -100.1m,
            MonetaryRoundingMethod.TowardNegativeInfinity, -101m },

        { "KWD", 100.1245m,
            MonetaryRoundingMethod.HalfToEven, 100.124m },

        { "KWD", 100.1255m,
            MonetaryRoundingMethod.HalfToEven, 100.126m },

        { "KWD", 100.1245m,
            MonetaryRoundingMethod.HalfAwayFromZero, 100.125m },

        { "KWD", -100.1245m,
            MonetaryRoundingMethod.HalfAwayFromZero, -100.125m },

        { "KWD", 100.1249m,
            MonetaryRoundingMethod.TowardZero, 100.124m },

        { "KWD", 100.1241m,
            MonetaryRoundingMethod.TowardPositiveInfinity, 100.125m },

        { "KWD", -100.1241m,
            MonetaryRoundingMethod.TowardNegativeInfinity, -100.125m }
    };

    [Theory]
    [MemberData(nameof(CurrencyRoundingCases))]
    public void RoundToMoney_UsesCurrencyMinorUnitPrecision(
        string currencyCode,
        decimal amount,
        MonetaryRoundingMethod roundingMethod,
        decimal expectedAmount)
    {
        Currency currency = Currency.Resolve(
            currencyCode,
            Timestamp);

        Money result = MonetaryRounding.RoundToMoney(
            amount,
            currency,
            roundingMethod);

        Assert.Equal(expectedAmount, result.Amount);
        Assert.Equal(currencyCode, result.CurrencyCode);
        Assert.Same(currency, result.Currency);

        Assert.Equal(
            Money.Create(expectedAmount, currency),
            result);
    }

    public static TheoryData<decimal, int, decimal>
        CalculationPrecisionCases => new()
    {
        { 10.5m, 0, 10m },
        { 10.25m, 1, 10.2m },
        { 10.125m, 2, 10.12m },
        { 10.1255m, 3, 10.126m },
        { 10.12555m, 4, 10.1256m },

        { 0.1234567890125m, 12, 0.123456789012m },

        { 0.1234567890123456789012345678m,
            28,
            0.1234567890123456789012345678m }
    };

    [Theory]
    [MemberData(nameof(CalculationPrecisionCases))]
    public void Round_SupportedCalculationPrecision_ReturnsExactResult(
        decimal amount,
        int decimalPlaces,
        decimal expectedAmount)
    {
        decimal result = MonetaryRounding.Round(
            amount,
            decimalPlaces,
            MonetaryRoundingMethod.HalfToEven);

        Assert.Equal(expectedAmount, result);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-100)]
    [InlineData(29)]
    [InlineData(100)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    public void Round_InvalidCalculationPrecision_Throws(
        int decimalPlaces)
    {
        ArgumentOutOfRangeException exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => MonetaryRounding.Round(
                    100.125m,
                    decimalPlaces,
                    MonetaryRoundingMethod.HalfToEven));

        Assert.Equal("decimalPlaces", exception.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(6)]
    [InlineData(100)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    public void Round_UndefinedRoundingMethod_Throws(
        int methodValue)
    {
        MonetaryRoundingMethod method =
            (MonetaryRoundingMethod)methodValue;

        ArgumentOutOfRangeException exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => MonetaryRounding.Round(
                    100.125m,
                    2,
                    method));

        Assert.Equal("roundingMethod", exception.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(6)]
    [InlineData(100)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    public void RoundToMoney_UndefinedRoundingMethod_Throws(
        int methodValue)
    {
        MonetaryRoundingMethod method =
            (MonetaryRoundingMethod)methodValue;

        ArgumentOutOfRangeException exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => MonetaryRounding.RoundToMoney(
                    100.125m,
                    Usd,
                    method));

        Assert.Equal("roundingMethod", exception.ParamName);
    }

    [Fact]
    public void RoundToMoney_NullCurrency_Throws()
    {
        ArgumentNullException exception =
            Assert.Throws<ArgumentNullException>(
                () => MonetaryRounding.RoundToMoney(
                    100.125m,
                    null!,
                    MonetaryRoundingMethod.HalfToEven));

        Assert.Equal("currency", exception.ParamName);
    }

    [Fact]
    public void Round_InvalidPrecisionAndMethod_RejectsPrecisionFirst()
    {
        ArgumentOutOfRangeException exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => MonetaryRounding.Round(
                    100.125m,
                    -1,
                    default));

        Assert.Equal("decimalPlaces", exception.ParamName);
    }

    [Fact]
    public void RoundToMoney_NullCurrencyAndInvalidMethod_RejectsCurrencyFirst()
    {
        ArgumentNullException exception =
            Assert.Throws<ArgumentNullException>(
                () => MonetaryRounding.RoundToMoney(
                    100.125m,
                    null!,
                    default));

        Assert.Equal("currency", exception.ParamName);
    }

    public static TheoryData<string, decimal, decimal>
        ValidCapacityBoundaryCases => new()
    {
        { "USD",
            999_999_999_999_999.994m,
            999_999_999_999_999.99m },

        { "USD",
            -999_999_999_999_999.994m,
            -999_999_999_999_999.99m },

        { "EUR",
            999_999_999_999_999.994m,
            999_999_999_999_999.99m },

        { "EUR",
            -999_999_999_999_999.994m,
            -999_999_999_999_999.99m },

        { "JPY",
            999_999_999_999_999.4m,
            999_999_999_999_999m },

        { "JPY",
            -999_999_999_999_999.4m,
            -999_999_999_999_999m },

        { "KWD",
            999_999_999_999_999.9994m,
            999_999_999_999_999.999m },

        { "KWD",
            -999_999_999_999_999.9994m,
            -999_999_999_999_999.999m }
    };

    [Theory]
    [MemberData(nameof(ValidCapacityBoundaryCases))]
    public void RoundToMoney_ValidCapacityBoundary_IsAccepted(
        string currencyCode,
        decimal amount,
        decimal expectedAmount)
    {
        Currency currency = Currency.Resolve(
            currencyCode,
            Timestamp);

        Money result = MonetaryRounding.RoundToMoney(
            amount,
            currency,
            MonetaryRoundingMethod.HalfToEven);

        Assert.Equal(expectedAmount, result.Amount);
    }

    public static TheoryData<string, decimal>
        InvalidCapacityBoundaryCases => new()
    {
        { "USD", 999_999_999_999_999.995m },
        { "USD", -999_999_999_999_999.995m },

        { "EUR", 999_999_999_999_999.995m },
        { "EUR", -999_999_999_999_999.995m },

        { "JPY", 999_999_999_999_999.5m },
        { "JPY", -999_999_999_999_999.5m },

        { "KWD", 999_999_999_999_999.9995m },
        { "KWD", -999_999_999_999_999.9995m },

        { "USD", decimal.MaxValue },
        { "USD", decimal.MinValue }
    };

    [Theory]
    [MemberData(nameof(InvalidCapacityBoundaryCases))]
    public void RoundToMoney_RoundedResultExceedsCapacity_Throws(
        string currencyCode,
        decimal amount)
    {
        Currency currency = Currency.Resolve(
            currencyCode,
            Timestamp);

        ArgumentOutOfRangeException exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => MonetaryRounding.RoundToMoney(
                    amount,
                    currency,
                    MonetaryRoundingMethod.HalfToEven));

        Assert.Equal("amount", exception.ParamName);
    }

    [Fact]
    public void Round_IntermediateAmountMayExceedMoneyCapacity()
    {
        decimal amount = 1_000_000_000_000_000.125m;

        decimal result = MonetaryRounding.Round(
            amount,
            2,
            MonetaryRoundingMethod.HalfToEven);

        Assert.Equal(
            1_000_000_000_000_000.12m,
            result);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => Money.Create(result, Usd));
    }

    [Fact]
    public void MoneyCreate_InvalidPrecision_DoesNotImplicitlyRound()
    {
        decimal amount = 100.125m;

        Assert.Throws<ArgumentException>(
            () => Money.Create(amount, Usd));

        Money rounded = MonetaryRounding.RoundToMoney(
            amount,
            Usd,
            MonetaryRoundingMethod.HalfToEven);

        Assert.Equal(100.12m, rounded.Amount);
        Assert.Equal(100.125m, amount);
    }

    [Fact]
    public void RoundToMoney_PreservesOriginalCalculatedAmount()
    {
        decimal calculatedAmount = 34.931506849315m;

        Money result = MonetaryRounding.RoundToMoney(
            calculatedAmount,
            Usd,
            MonetaryRoundingMethod.HalfToEven);

        Assert.Equal(34.93m, result.Amount);
        Assert.Equal(34.931506849315m, calculatedAmount);

        Assert.Equal(
            0.001506849315m,
            calculatedAmount - result.Amount);
    }

    [Fact]
    public void RoundToMoney_ExplicitRoundingBoundary_AvoidsDoubleRounding()
    {
        decimal calculatedAmount = 10.1251m;

        Money direct = MonetaryRounding.RoundToMoney(
            calculatedAmount,
            Usd,
            MonetaryRoundingMethod.HalfToEven);

        decimal intermediate = MonetaryRounding.Round(
            calculatedAmount,
            3,
            MonetaryRoundingMethod.HalfToEven);

        Money doubleRounded = MonetaryRounding.RoundToMoney(
            intermediate,
            Usd,
            MonetaryRoundingMethod.HalfToEven);

        Assert.Equal(10.13m, direct.Amount);
        Assert.Equal(10.125m, intermediate);
        Assert.Equal(10.12m, doubleRounded.Amount);
        Assert.NotEqual(direct, doubleRounded);
    }

    [Theory]
    [InlineData(MonetaryRoundingMethod.HalfToEven)]
    [InlineData(MonetaryRoundingMethod.HalfAwayFromZero)]
    [InlineData(MonetaryRoundingMethod.TowardZero)]
    [InlineData(MonetaryRoundingMethod.TowardPositiveInfinity)]
    [InlineData(MonetaryRoundingMethod.TowardNegativeInfinity)]
    public void RoundToMoney_RepeatedRounding_IsDeterministic(
        MonetaryRoundingMethod method)
    {
        Money first = MonetaryRounding.RoundToMoney(
            100.125m,
            Usd,
            method);

        Money second = MonetaryRounding.RoundToMoney(
            100.125m,
            Usd,
            method);

        Money repeated = MonetaryRounding.RoundToMoney(
            first.Amount,
            Usd,
            method);

        Assert.Equal(first, second);
        Assert.Equal(first, repeated);
    }

    [Theory]
    [InlineData("USD")]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void RoundToMoney_Zero_RetainsCurrency(
        string currencyCode)
    {
        Currency currency = Currency.Resolve(
            currencyCode,
            Timestamp);

        Money result = MonetaryRounding.RoundToMoney(
            0m,
            currency,
            MonetaryRoundingMethod.HalfToEven);

        Assert.Equal(0m, result.Amount);
        Assert.Equal(currencyCode, result.CurrencyCode);
        Assert.Equal(Money.Zero(currency), result);
    }
}

using ABS.Domain.Entities;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public sealed class MoneyArithmeticTests
{
    private const decimal MaxUsdAmount =
        999_999_999_999_999.99m;

    private const decimal MinUsdAmount =
        -MaxUsdAmount;

    private static readonly DateTimeOffset Timestamp =
        new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static readonly Currency Usd =
        Currency.CreateUsd(Timestamp);

    public static TheoryData<decimal, decimal, decimal>
        AdditionCases => new()
    {
        { 0.10m, 0.20m, 0.30m },
        { 2500.00m, 125.25m, 2625.25m },
        { 100m, 0m, 100m },
        { 0m, 100m, 100m },
        { 0m, 0m, 0m },
        { -100m, 25m, -75m },
        { 100m, -25m, 75m },
        { -100m, -25m, -125m },
        { 100m, -100m, 0m },
        { 102.4800m, 0.0200m, 102.50m },
        { MaxUsdAmount - 0.01m, 0.01m, MaxUsdAmount },
        { MinUsdAmount + 0.01m, -0.01m, MinUsdAmount },
        { MaxUsdAmount, MinUsdAmount, 0m },
        { MaxUsdAmount, 0m, MaxUsdAmount }
    };

    public static TheoryData<decimal, decimal, decimal>
        SubtractionCases => new()
    {
        { 0.30m, 0.10m, 0.20m },
        { 2500.00m, 125.25m, 2374.75m },
        { 100m, 0m, 100m },
        { 0m, 100m, -100m },
        { 0m, 0m, 0m },
        { 100m, 100m, 0m },
        { 25m, 100m, -75m },
        { -100m, 25m, -125m },
        { -100m, -25m, -75m },
        { 100m, -25m, 125m },
        { 102.4800m, 0.0200m, 102.46m },
        { MaxUsdAmount, 0.01m, MaxUsdAmount - 0.01m },
        { MinUsdAmount, -0.01m, MinUsdAmount + 0.01m },
        { MaxUsdAmount, MaxUsdAmount, 0m }
    };

    public static TheoryData<decimal, decimal>
        AdditionOverflowCases => new()
    {
        { MaxUsdAmount, 0.01m },
        { MinUsdAmount, -0.01m },
        { MaxUsdAmount, MaxUsdAmount },
        { MinUsdAmount, MinUsdAmount }
    };

    public static TheoryData<decimal, decimal>
        SubtractionOverflowCases => new()
    {
        { MaxUsdAmount, -0.01m },
        { MinUsdAmount, 0.01m },
        { MaxUsdAmount, MinUsdAmount },
        { MinUsdAmount, MaxUsdAmount }
    };

    public static TheoryData<decimal, decimal, int>
        ComparisonCases => new()
    {
        { 100m, 100m, 0 },
        { 100.00m, 100.0000m, 0 },
        { 100m, 101m, -1 },
        { 101m, 100m, 1 },
        { -100m, -50m, -1 },
        { -50m, -100m, 1 },
        { -100m, 0m, -1 },
        { 0m, -100m, 1 },
        { 0m, 0m, 0 },
        { 0.01m, 0m, 1 },
        { MaxUsdAmount, MinUsdAmount, 1 },
        { MinUsdAmount, MaxUsdAmount, -1 }
    };

    [Theory]
    [MemberData(nameof(AdditionCases))]
    public void Add_ValidAmounts_ReturnsExactResult(
        decimal leftAmount,
        decimal rightAmount,
        decimal expectedAmount)
    {
        Money left = Money.Create(leftAmount, Usd);
        Money right = Money.Create(rightAmount, Usd);

        Money result = left.Add(right);

        Assert.Equal(expectedAmount, result.Amount);
        Assert.Same(Usd, result.Currency);
        Assert.Equal("USD", result.CurrencyCode);

        Assert.Equal(leftAmount, left.Amount);
        Assert.Equal(rightAmount, right.Amount);

        Assert.NotSame(left, result);
        Assert.NotSame(right, result);
    }

    [Theory]
    [MemberData(nameof(SubtractionCases))]
    public void Subtract_ValidAmounts_ReturnsExactResult(
        decimal leftAmount,
        decimal rightAmount,
        decimal expectedAmount)
    {
        Money left = Money.Create(leftAmount, Usd);
        Money right = Money.Create(rightAmount, Usd);

        Money result = left.Subtract(right);

        Assert.Equal(expectedAmount, result.Amount);
        Assert.Same(Usd, result.Currency);
        Assert.Equal("USD", result.CurrencyCode);

        Assert.Equal(leftAmount, left.Amount);
        Assert.Equal(rightAmount, right.Amount);

        Assert.NotSame(left, result);
        Assert.NotSame(right, result);
    }

    [Theory]
    [MemberData(nameof(AdditionOverflowCases))]
    public void Add_ExceedsCapacity_ThrowsAndPreservesOperands(
        decimal leftAmount,
        decimal rightAmount)
    {
        Money left = Money.Create(leftAmount, Usd);
        Money right = Money.Create(rightAmount, Usd);

        Assert.Throws<OverflowException>(
            () => left.Add(right));

        Assert.Equal(leftAmount, left.Amount);
        Assert.Equal(rightAmount, right.Amount);
        Assert.Same(Usd, left.Currency);
        Assert.Same(Usd, right.Currency);
    }

    [Theory]
    [MemberData(nameof(SubtractionOverflowCases))]
    public void Subtract_ExceedsCapacity_ThrowsAndPreservesOperands(
        decimal leftAmount,
        decimal rightAmount)
    {
        Money left = Money.Create(leftAmount, Usd);
        Money right = Money.Create(rightAmount, Usd);

        Assert.Throws<OverflowException>(
            () => left.Subtract(right));

        Assert.Equal(leftAmount, left.Amount);
        Assert.Equal(rightAmount, right.Amount);
        Assert.Same(Usd, left.Currency);
        Assert.Same(Usd, right.Currency);
    }

    [Theory]
    [MemberData(nameof(ComparisonCases))]
    public void CompareTo_ValidAmounts_ReturnsExpectedOrdering(
        decimal leftAmount,
        decimal rightAmount,
        int expectedSign)
    {
        Money left = Money.Create(leftAmount, Usd);
        Money right = Money.Create(rightAmount, Usd);

        int result = left.CompareTo(right);

        Assert.Equal(expectedSign, Math.Sign(result));

        Assert.Equal(leftAmount, left.Amount);
        Assert.Equal(rightAmount, right.Amount);
    }

    [Fact]
    public void Add_EquivalentCurrencyDefinitions_IsAccepted()
    {
        Currency otherCurrency =
            Currency.CreateUsd(Timestamp.AddDays(30));

        Money left = Money.Create(100m, Usd);
        Money right = Money.Create(25.25m, otherCurrency);

        Money result = left.Add(right);

        Assert.Equal(125.25m, result.Amount);
        Assert.Same(Usd, result.Currency);
    }

    [Fact]
    public void Subtract_EquivalentCurrencyDefinitions_IsAccepted()
    {
        Currency otherCurrency =
            Currency.CreateUsd(Timestamp.AddDays(30));

        Money left = Money.Create(100m, Usd);
        Money right = Money.Create(25.25m, otherCurrency);

        Money result = left.Subtract(right);

        Assert.Equal(74.75m, result.Amount);
        Assert.Same(Usd, result.Currency);
    }

    [Fact]
    public void CompareTo_EquivalentCurrencyDefinitions_IsAccepted()
    {
        Currency otherCurrency =
            Currency.CreateUsd(Timestamp.AddDays(30));

        Money left = Money.Create(100m, Usd);
        Money right = Money.Create(100.00m, otherCurrency);

        Assert.Equal(0, left.CompareTo(right));
    }

    [Fact]
    public void Add_NullOperand_Throws()
    {
        Money money = Money.Create(100m, Usd);

        ArgumentNullException exception =
            Assert.Throws<ArgumentNullException>(
                () => money.Add(null!));

        Assert.Equal("other", exception.ParamName);
        Assert.Equal(100m, money.Amount);
    }

    [Fact]
    public void Subtract_NullOperand_Throws()
    {
        Money money = Money.Create(100m, Usd);

        ArgumentNullException exception =
            Assert.Throws<ArgumentNullException>(
                () => money.Subtract(null!));

        Assert.Equal("other", exception.ParamName);
        Assert.Equal(100m, money.Amount);
    }

    [Fact]
    public void CompareTo_NullOperand_ReturnsPositiveValue()
    {
        Money money = Money.Create(100m, Usd);

        Assert.Equal(1, money.CompareTo(null));
    }

    [Fact]
    public void Add_IsCommutativeForValidResults()
    {
        Money first = Money.Create(100.25m, Usd);
        Money second = Money.Create(25.75m, Usd);

        Assert.Equal(
            first.Add(second),
            second.Add(first));
    }

    [Fact]
    public void Add_IsAssociativeForValidIntermediateResults()
    {
        Money first = Money.Create(0.10m, Usd);
        Money second = Money.Create(0.20m, Usd);
        Money third = Money.Create(0.30m, Usd);

        Assert.Equal(
            first.Add(second).Add(third),
            first.Add(second.Add(third)));
    }

    [Fact]
    public void AddThenSubtract_RestoresOriginalValue()
    {
        Money original = Money.Create(2500.00m, Usd);
        Money adjustment = Money.Create(125.25m, Usd);

        Money result = original
            .Add(adjustment)
            .Subtract(adjustment);

        Assert.Equal(original, result);
    }

    [Fact]
    public void SubtractThenAdd_RestoresOriginalValue()
    {
        Money original = Money.Create(2500.00m, Usd);
        Money adjustment = Money.Create(125.25m, Usd);

        Money result = original
            .Subtract(adjustment)
            .Add(adjustment);

        Assert.Equal(original, result);
    }

    [Fact]
    public void Add_RepeatedMinorUnits_ProducesExactTotal()
    {
        Money total = Money.Zero(Usd);
        Money increment = Money.Create(0.01m, Usd);

        for (int index = 0; index < 1000; index++)
        {
            total = total.Add(increment);
        }

        Assert.Equal(10.00m, total.Amount);
        Assert.Equal(0.01m, increment.Amount);
    }

    [Fact]
    public void Subtract_RepeatedMinorUnits_ProducesExactTotal()
    {
        Money total = Money.Create(10.00m, Usd);
        Money decrement = Money.Create(0.01m, Usd);

        for (int index = 0; index < 1000; index++)
        {
            total = total.Subtract(decrement);
        }

        Assert.Equal(Money.Zero(Usd), total);
        Assert.Equal(0.01m, decrement.Amount);
    }

    [Fact]
    public void CompareTo_EqualValues_AgreesWithEquality()
    {
        Money first = Money.Create(102.48m, Usd);
        Money second = Money.Create(102.4800m, Usd);

        Assert.Equal(0, first.CompareTo(second));
        Assert.Equal(first, second);
    }

    [Fact]
    public void CompareTo_OrderingIsTransitive()
    {
        Money first = Money.Create(-100m, Usd);
        Money second = Money.Zero(Usd);
        Money third = Money.Create(100m, Usd);

        Assert.True(first.CompareTo(second) < 0);
        Assert.True(second.CompareTo(third) < 0);
        Assert.True(first.CompareTo(third) < 0);
    }

    public static TheoryData<string, string>
        IncompatibleCurrencyPairs => new()
    {
        { "USD", "EUR" },
        { "USD", "JPY" },
        { "USD", "KWD" },

        { "EUR", "USD" },
        { "EUR", "JPY" },
        { "EUR", "KWD" },

        { "JPY", "USD" },
        { "JPY", "EUR" },
        { "JPY", "KWD" },

        { "KWD", "USD" },
        { "KWD", "EUR" },
        { "KWD", "JPY" }
    };

    [Theory]
    [MemberData(nameof(IncompatibleCurrencyPairs))]
    public void Add_DifferentCurrencies_ThrowsAndPreservesOperands(
        string firstCode,
        string secondCode)
    {
        Money first = Money.Create(
            100m,
            Currency.Resolve(firstCode, Timestamp));

        Money second = Money.Create(
            50m,
            Currency.Resolve(secondCode, Timestamp));

        Assert.Throws<InvalidOperationException>(
            () => first.Add(second));

        Assert.Equal(100m, first.Amount);
        Assert.Equal(50m, second.Amount);
        Assert.Equal(firstCode, first.CurrencyCode);
        Assert.Equal(secondCode, second.CurrencyCode);
    }

    [Theory]
    [MemberData(nameof(IncompatibleCurrencyPairs))]
    public void Subtract_DifferentCurrencies_ThrowsAndPreservesOperands(
        string firstCode,
        string secondCode)
    {
        Money first = Money.Create(
            100m,
            Currency.Resolve(firstCode, Timestamp));

        Money second = Money.Create(
            50m,
            Currency.Resolve(secondCode, Timestamp));

        Assert.Throws<InvalidOperationException>(
            () => first.Subtract(second));

        Assert.Equal(100m, first.Amount);
        Assert.Equal(50m, second.Amount);
        Assert.Equal(firstCode, first.CurrencyCode);
        Assert.Equal(secondCode, second.CurrencyCode);
    }

    [Theory]
    [MemberData(nameof(IncompatibleCurrencyPairs))]
    public void CompareTo_DifferentCurrencies_Throws(
        string firstCode,
        string secondCode)
    {
        Money first = Money.Create(
            100m,
            Currency.Resolve(firstCode, Timestamp));

        Money second = Money.Create(
            100m,
            Currency.Resolve(secondCode, Timestamp));

        Assert.Throws<InvalidOperationException>(
            () => first.CompareTo(second));
    }

    [Theory]
    [MemberData(nameof(IncompatibleCurrencyPairs))]
    public void Arithmetic_DifferentCurrencyZeroAmounts_Throws(
        string firstCode,
        string secondCode)
    {
        Money first = Money.Zero(
            Currency.Resolve(firstCode, Timestamp));

        Money second = Money.Zero(
            Currency.Resolve(secondCode, Timestamp));

        Assert.Throws<InvalidOperationException>(
            () => first.Add(second));

        Assert.Throws<InvalidOperationException>(
            () => first.Subtract(second));

        Assert.Throws<InvalidOperationException>(
            () => first.CompareTo(second));
    }

    public static TheoryData<string, decimal, decimal, decimal>
        AdditionalCurrencyAdditionCases => new()
    {
        { "EUR", 100.25m, 0.75m, 101m },
        { "JPY", 100m, 25m, 125m },
        { "KWD", 100.125m, 0.875m, 101m },
        { "KWD", 0.001m, 0.002m, 0.003m }
    };

    [Theory]
    [MemberData(nameof(AdditionalCurrencyAdditionCases))]
    public void Add_CompatibleAdditionalCurrency_ReturnsExactResult(
        string currencyCode,
        decimal firstAmount,
        decimal secondAmount,
        decimal expectedAmount)
    {
        Currency currency = Currency.Resolve(
            currencyCode,
            Timestamp);

        Money first = Money.Create(firstAmount, currency);
        Money second = Money.Create(secondAmount, currency);

        Money result = first.Add(second);

        Assert.Equal(expectedAmount, result.Amount);
        Assert.Same(currency, result.Currency);
        Assert.Equal(firstAmount, first.Amount);
        Assert.Equal(secondAmount, second.Amount);
    }

    public static TheoryData<string, decimal, decimal, decimal>
        AdditionalCurrencySubtractionCases => new()
    {
        { "EUR", 100.25m, 0.25m, 100m },
        { "JPY", 100m, 25m, 75m },
        { "KWD", 100.125m, 0.125m, 100m },
        { "KWD", 0.003m, 0.002m, 0.001m }
    };

    [Theory]
    [MemberData(nameof(AdditionalCurrencySubtractionCases))]
    public void Subtract_CompatibleAdditionalCurrency_ReturnsExactResult(
        string currencyCode,
        decimal firstAmount,
        decimal secondAmount,
        decimal expectedAmount)
    {
        Currency currency = Currency.Resolve(
            currencyCode,
            Timestamp);

        Money first = Money.Create(firstAmount, currency);
        Money second = Money.Create(secondAmount, currency);

        Money result = first.Subtract(second);

        Assert.Equal(expectedAmount, result.Amount);
        Assert.Same(currency, result.Currency);
        Assert.Equal(firstAmount, first.Amount);
        Assert.Equal(secondAmount, second.Amount);
    }

    [Theory]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void CompareTo_CompatibleAdditionalCurrency_ReturnsOrdering(
        string currencyCode)
    {
        Currency currency = Currency.Resolve(
            currencyCode,
            Timestamp);

        Money first = Money.Create(100m, currency);
        Money second = Money.Create(101m, currency);

        Assert.True(first.CompareTo(second) < 0);
        Assert.True(second.CompareTo(first) > 0);
        Assert.Equal(0, first.CompareTo(first));
    }

    public static TheoryData<string, decimal, decimal>
        AdditionalCurrencyCapacityCases => new()
    {
        { "EUR", 999_999_999_999_999.99m, 0.01m },
        { "JPY", 999_999_999_999_999m, 1m },
        { "KWD", 999_999_999_999_999.999m, 0.001m }
    };

    [Theory]
    [MemberData(nameof(AdditionalCurrencyCapacityCases))]
    public void Arithmetic_AdditionalCurrencyCapacityExceeded_Throws(
        string currencyCode,
        decimal maximumAmount,
        decimal minorUnit)
    {
        Currency currency = Currency.Resolve(
            currencyCode,
            Timestamp);

        Money maximum = Money.Create(
            maximumAmount,
            currency);

        Money minimum = Money.Create(
            -maximumAmount,
            currency);

        Money increment = Money.Create(
            minorUnit,
            currency);

        Money negativeIncrement = Money.Create(
            -minorUnit,
            currency);

        Assert.Throws<OverflowException>(
            () => maximum.Add(increment));

        Assert.Throws<OverflowException>(
            () => minimum.Subtract(increment));

        Assert.Throws<OverflowException>(
            () => maximum.Subtract(negativeIncrement));

        Assert.Throws<OverflowException>(
            () => minimum.Add(negativeIncrement));

        Assert.Equal(maximumAmount, maximum.Amount);
        Assert.Equal(-maximumAmount, minimum.Amount);
    }
}

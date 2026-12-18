using System.Numerics;
using ABS.Domain.Entities;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public sealed class MonetaryTotalTests
{
    private static readonly DateTimeOffset Timestamp =
        new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static readonly Currency Usd =
        Currency.CreateUsd(Timestamp);

    private static readonly BigInteger MaxDecimalCoefficient =
        new(decimal.MaxValue);

    [Fact]
    public void Create_AssignsExactMinorUnitsAndCurrency()
    {
        BigInteger minorUnits = new(10248);

        MonetaryTotal total =
            MonetaryTotal.Create(minorUnits, Usd);

        Assert.Equal(minorUnits, total.MinorUnits);
        Assert.Same(Usd, total.Currency);
        Assert.Equal(Usd.CurrencyId, total.CurrencyId);
        Assert.Equal("USD", total.CurrencyCode);
    }

    [Fact]
    public void Create_NegativeMinorUnits_AreAccepted()
    {
        MonetaryTotal total =
            MonetaryTotal.Create(-10248, Usd);

        Assert.Equal(new BigInteger(-10248), total.MinorUnits);
        Assert.Equal(-102.48m, total.ToDecimal());
    }

    [Fact]
    public void Create_NullCurrency_Throws()
    {
        ArgumentNullException exception =
            Assert.Throws<ArgumentNullException>(
                () => MonetaryTotal.Create(100, null!));

        Assert.Equal("currency", exception.ParamName);
    }

    [Fact]
    public void Zero_NullCurrency_Throws()
    {
        ArgumentNullException exception =
            Assert.Throws<ArgumentNullException>(
                () => MonetaryTotal.Zero(null!));

        Assert.Equal("currency", exception.ParamName);
    }

    [Fact]
    public void FromMoney_NullMoney_Throws()
    {
        ArgumentNullException exception =
            Assert.Throws<ArgumentNullException>(
                () => MonetaryTotal.FromMoney(null!));

        Assert.Equal("money", exception.ParamName);
    }

    [Theory]
    [InlineData("USD")]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void Zero_RetainsCurrencyDefinition(
        string currencyCode)
    {
        Currency currency =
            Currency.Resolve(currencyCode, Timestamp);

        MonetaryTotal total =
            MonetaryTotal.Zero(currency);

        Assert.Equal(BigInteger.Zero, total.MinorUnits);
        Assert.Equal(0m, total.ToDecimal());
        Assert.Same(currency, total.Currency);
        Assert.Equal(currencyCode, total.CurrencyCode);
    }

    public static TheoryData<string, decimal, long>
        MinorUnitConversionCases => new()
    {
        { "USD", 102.48m, 10248L },
        { "USD", 102.4800m, 10248L },
        { "USD", -102.48m, -10248L },
        { "USD", -102.4800m, -10248L },
        { "USD", 0.01m, 1L },
        { "USD", -0.01m, -1L },
        { "USD", 100m, 10000L },
        { "USD", 100.0000m, 10000L },
        { "USD", 0m, 0L },
        { "USD", 0.0000m, 0L },

        { "EUR", 102.48m, 10248L },
        { "EUR", -102.48m, -10248L },
        { "EUR", 0.01m, 1L },
        { "EUR", 0m, 0L },

        { "JPY", 1500m, 1500L },
        { "JPY", 1500.0000m, 1500L },
        { "JPY", -1500m, -1500L },
        { "JPY", 1m, 1L },
        { "JPY", 0m, 0L },

        { "KWD", 102.485m, 102485L },
        { "KWD", 102.4850m, 102485L },
        { "KWD", -102.485m, -102485L },
        { "KWD", 0.001m, 1L },
        { "KWD", -0.001m, -1L },
        { "KWD", 100m, 100000L },
        { "KWD", 0m, 0L },

        { "USD", 999_999_999_999_999.99m,
            99_999_999_999_999_999L },

        { "USD", -999_999_999_999_999.99m,
            -99_999_999_999_999_999L },

        { "JPY", 999_999_999_999_999m,
            999_999_999_999_999L },

        { "KWD", 999_999_999_999_999.999m,
            999_999_999_999_999_999L },

        { "KWD", -999_999_999_999_999.999m,
            -999_999_999_999_999_999L }
    };

    [Theory]
    [MemberData(nameof(MinorUnitConversionCases))]
    public void FromMoney_ConvertsToExactMinorUnits(
        string currencyCode,
        decimal amount,
        long expectedMinorUnits)
    {
        Currency currency =
            Currency.Resolve(currencyCode, Timestamp);

        Money money =
            Money.Create(amount, currency);

        MonetaryTotal total =
            MonetaryTotal.FromMoney(money);

        Assert.Equal(
            new BigInteger(expectedMinorUnits),
            total.MinorUnits);

        Assert.Equal(amount, total.ToDecimal());
        Assert.Same(currency, total.Currency);
        Assert.Equal(currencyCode, total.CurrencyCode);
    }

    [Fact]
    public void FromMoney_HighDecimalScale_ConvertsExactly()
    {
        decimal amount =
            0.0100000000000000000000000000m;

        Money money =
            Money.Create(amount, Usd);

        MonetaryTotal total =
            MonetaryTotal.FromMoney(money);

        Assert.Equal(BigInteger.One, total.MinorUnits);
        Assert.Equal(0.01m, total.ToDecimal());
    }

    [Fact]
    public void FromMoney_NegativeZero_ProducesZeroMinorUnits()
    {
        decimal negativeZero =
            new decimal(0, 0, 0, true, 2);

        MonetaryTotal total =
            MonetaryTotal.FromMoney(
                Money.Create(negativeZero, Usd));

        Assert.Equal(BigInteger.Zero, total.MinorUnits);
        Assert.Equal(0m, total.ToDecimal());
        Assert.Equal(MonetaryTotal.Zero(Usd), total);
    }

    [Fact]
    public void Create_ExceedsIndividualMoneyCapacity_IsAccepted()
    {
        BigInteger minorUnits =
            BigInteger.Parse("100000000000000001");

        MonetaryTotal total =
            MonetaryTotal.Create(minorUnits, Usd);

        Assert.Equal(minorUnits, total.MinorUnits);

        Assert.Equal(
            1_000_000_000_000_000.01m,
            total.ToDecimal());

        Assert.Throws<ArgumentOutOfRangeException>(
            () => Money.Create(total.ToDecimal(), Usd));
    }

    [Fact]
    public void Create_ExceedsDecimalCapacity_RetainsExactValue()
    {
        BigInteger minorUnits =
            BigInteger.Pow(10, 100) + BigInteger.One;

        MonetaryTotal total =
            MonetaryTotal.Create(minorUnits, Usd);

        Assert.Equal(minorUnits, total.MinorUnits);

        Assert.Throws<OverflowException>(
            () => total.ToDecimal());

        Assert.Equal(minorUnits, total.MinorUnits);
    }

    [Theory]
    [InlineData("USD")]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void ToDecimal_MaximumDecimalValue_IsExact(
        string currencyCode)
    {
        Currency currency =
            Currency.Resolve(currencyCode, Timestamp);

        BigInteger minorUnits =
            MaxDecimalCoefficient *
            BigInteger.Pow(10, currency.MinorUnitDigits);

        MonetaryTotal total =
            MonetaryTotal.Create(minorUnits, currency);

        Assert.Equal(decimal.MaxValue, total.ToDecimal());
    }

    [Theory]
    [InlineData("USD")]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void ToDecimal_MinimumDecimalValue_IsExact(
        string currencyCode)
    {
        Currency currency =
            Currency.Resolve(currencyCode, Timestamp);

        BigInteger minorUnits =
            -MaxDecimalCoefficient *
            BigInteger.Pow(10, currency.MinorUnitDigits);

        MonetaryTotal total =
            MonetaryTotal.Create(minorUnits, currency);

        Assert.Equal(decimal.MinValue, total.ToDecimal());
    }

    [Fact]
    public void ToDecimal_MaximumCoefficientWithScale_IsExact()
    {
        MonetaryTotal total =
            MonetaryTotal.Create(
                MaxDecimalCoefficient,
                Usd);

        decimal expected =
            new decimal(-1, -1, -1, false, 2);

        Assert.Equal(expected, total.ToDecimal());
    }

    [Fact]
    public void ToDecimal_NegativeMaximumCoefficientWithScale_IsExact()
    {
        MonetaryTotal total =
            MonetaryTotal.Create(
                -MaxDecimalCoefficient,
                Usd);

        decimal expected =
            new decimal(-1, -1, -1, true, 2);

        Assert.Equal(expected, total.ToDecimal());
    }

    [Fact]
    public void ToDecimal_RemovableTrailingZero_PreservesExactValue()
    {
        BigInteger minorUnits =
            MaxDecimalCoefficient * 10;

        MonetaryTotal total =
            MonetaryTotal.Create(minorUnits, Usd);

        decimal expected =
            new decimal(-1, -1, -1, false, 1);

        Assert.Equal(expected, total.ToDecimal());
    }

    [Theory]
    [InlineData("USD")]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void ToDecimal_ExceedsMaximumValue_Throws(
        string currencyCode)
    {
        Currency currency =
            Currency.Resolve(currencyCode, Timestamp);

        BigInteger minorUnits =
            (MaxDecimalCoefficient + BigInteger.One) *
            BigInteger.Pow(10, currency.MinorUnitDigits);

        MonetaryTotal total =
            MonetaryTotal.Create(minorUnits, currency);

        Assert.Throws<OverflowException>(
            () => total.ToDecimal());
    }

    [Theory]
    [InlineData("USD")]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void ToDecimal_BelowMinimumValue_Throws(
        string currencyCode)
    {
        Currency currency =
            Currency.Resolve(currencyCode, Timestamp);

        BigInteger minorUnits =
            -(MaxDecimalCoefficient + BigInteger.One) *
            BigInteger.Pow(10, currency.MinorUnitDigits);

        MonetaryTotal total =
            MonetaryTotal.Create(minorUnits, currency);

        Assert.Throws<OverflowException>(
            () => total.ToDecimal());
    }

    [Theory]
    [InlineData("USD")]
    [InlineData("EUR")]
    [InlineData("KWD")]
    public void ToDecimal_InRangeButNotExactlyRepresentable_Throws(
        string currencyCode)
    {
        Currency currency =
            Currency.Resolve(currencyCode, Timestamp);

        BigInteger minorUnits =
            MaxDecimalCoefficient + 2;

        MonetaryTotal total =
            MonetaryTotal.Create(minorUnits, currency);

        Assert.Throws<OverflowException>(
            () => total.ToDecimal());

        Assert.Equal(minorUnits, total.MinorUnits);
    }

    [Theory]
    [InlineData("USD")]
    [InlineData("EUR")]
    [InlineData("KWD")]
    public void ToDecimal_NegativeInexactValue_Throws(
        string currencyCode)
    {
        Currency currency =
            Currency.Resolve(currencyCode, Timestamp);

        BigInteger minorUnits =
            -(MaxDecimalCoefficient + 2);

        MonetaryTotal total =
            MonetaryTotal.Create(minorUnits, currency);

        Assert.Throws<OverflowException>(
            () => total.ToDecimal());

        Assert.Equal(minorUnits, total.MinorUnits);
    }

    [Fact]
    public void ToDecimal_LargeAmountWithOneMinorUnit_RejectsPrecisionLoss()
    {
        BigInteger minorUnits =
            BigInteger.Pow(10, 29) + BigInteger.One;

        MonetaryTotal total =
            MonetaryTotal.Create(minorUnits, Usd);

        Assert.Throws<OverflowException>(
            () => total.ToDecimal());

        Assert.Equal(minorUnits, total.MinorUnits);
    }

    [Theory]
    [InlineData(100L, 200L, 300L)]
    [InlineData(100L, -200L, -100L)]
    [InlineData(-100L, -200L, -300L)]
    [InlineData(-100L, 200L, 100L)]
    [InlineData(100L, -100L, 0L)]
    [InlineData(0L, 100L, 100L)]
    [InlineData(100L, 0L, 100L)]
    [InlineData(0L, 0L, 0L)]
    public void Add_CompatibleTotals_ReturnExactResult(
        long left,
        long right,
        long expected)
    {
        MonetaryTotal first =
            MonetaryTotal.Create(left, Usd);

        MonetaryTotal second =
            MonetaryTotal.Create(right, Usd);

        MonetaryTotal result = first.Add(second);

        Assert.Equal(
            new BigInteger(expected),
            result.MinorUnits);

        Assert.Equal(new BigInteger(left), first.MinorUnits);
        Assert.Equal(new BigInteger(right), second.MinorUnits);
        Assert.Same(Usd, result.Currency);
    }

    [Theory]
    [InlineData(100L, 200L, -100L)]
    [InlineData(200L, 100L, 100L)]
    [InlineData(100L, -200L, 300L)]
    [InlineData(-100L, -200L, 100L)]
    [InlineData(-100L, 200L, -300L)]
    [InlineData(100L, 100L, 0L)]
    [InlineData(0L, 100L, -100L)]
    [InlineData(100L, 0L, 100L)]
    public void Subtract_CompatibleTotals_ReturnExactResult(
        long left,
        long right,
        long expected)
    {
        MonetaryTotal first =
            MonetaryTotal.Create(left, Usd);

        MonetaryTotal second =
            MonetaryTotal.Create(right, Usd);

        MonetaryTotal result = first.Subtract(second);

        Assert.Equal(
            new BigInteger(expected),
            result.MinorUnits);

        Assert.Equal(new BigInteger(left), first.MinorUnits);
        Assert.Equal(new BigInteger(right), second.MinorUnits);
        Assert.Same(Usd, result.Currency);
    }

    [Fact]
    public void Add_ArbitrarilyLargeTotals_PreservesMinorUnits()
    {
        BigInteger largeValue =
            BigInteger.Pow(10, 100);

        MonetaryTotal first =
            MonetaryTotal.Create(largeValue, Usd);

        MonetaryTotal second =
            MonetaryTotal.Create(1, Usd);

        MonetaryTotal result = first.Add(second);

        Assert.Equal(
            largeValue + BigInteger.One,
            result.MinorUnits);
    }

    [Fact]
    public void Subtract_ArbitrarilyLargeTotals_PreservesMinorUnits()
    {
        BigInteger largeValue =
            BigInteger.Pow(10, 100);

        MonetaryTotal first =
            MonetaryTotal.Create(largeValue + 1, Usd);

        MonetaryTotal second =
            MonetaryTotal.Create(largeValue, Usd);

        MonetaryTotal result = first.Subtract(second);

        Assert.Equal(BigInteger.One, result.MinorUnits);
        Assert.Equal(0.01m, result.ToDecimal());
    }

    [Fact]
    public void Add_LargePositiveAndNegativeTotals_CancelExactly()
    {
        BigInteger largeValue =
            BigInteger.Pow(10, 100);

        MonetaryTotal first =
            MonetaryTotal.Create(largeValue + 1, Usd);

        MonetaryTotal second =
            MonetaryTotal.Create(-largeValue, Usd);

        MonetaryTotal result = first.Add(second);

        Assert.Equal(BigInteger.One, result.MinorUnits);
        Assert.Equal(0.01m, result.ToDecimal());
    }

    [Fact]
    public void Add_EquivalentCurrencyDefinitions_AreCompatible()
    {
        Currency otherUsd =
            Currency.CreateUsd(Timestamp.AddDays(1));

        MonetaryTotal first =
            MonetaryTotal.Create(100, Usd);

        MonetaryTotal second =
            MonetaryTotal.Create(200, otherUsd);

        MonetaryTotal result = first.Add(second);

        Assert.Equal(new BigInteger(300), result.MinorUnits);
        Assert.Same(Usd, result.Currency);
    }

    [Fact]
    public void Subtract_EquivalentCurrencyDefinitions_AreCompatible()
    {
        Currency otherUsd =
            Currency.CreateUsd(Timestamp.AddDays(1));

        MonetaryTotal first =
            MonetaryTotal.Create(300, Usd);

        MonetaryTotal second =
            MonetaryTotal.Create(100, otherUsd);

        MonetaryTotal result = first.Subtract(second);

        Assert.Equal(new BigInteger(200), result.MinorUnits);
        Assert.Same(Usd, result.Currency);
    }

    [Theory]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void Add_IncompatibleCurrency_Throws(
        string currencyCode)
    {
        Currency currency =
            Currency.Resolve(currencyCode, Timestamp);

        MonetaryTotal first =
            MonetaryTotal.Create(100, Usd);

        MonetaryTotal second =
            MonetaryTotal.Create(100, currency);

        Assert.Throws<InvalidOperationException>(
            () => first.Add(second));
    }

    [Theory]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void Subtract_IncompatibleCurrency_Throws(
        string currencyCode)
    {
        Currency currency =
            Currency.Resolve(currencyCode, Timestamp);

        MonetaryTotal first =
            MonetaryTotal.Create(100, Usd);

        MonetaryTotal second =
            MonetaryTotal.Create(100, currency);

        Assert.Throws<InvalidOperationException>(
            () => first.Subtract(second));
    }

    [Fact]
    public void Add_NullTotal_Throws()
    {
        MonetaryTotal total =
            MonetaryTotal.Zero(Usd);

        ArgumentNullException exception =
            Assert.Throws<ArgumentNullException>(
                () => total.Add(null!));

        Assert.Equal("other", exception.ParamName);
    }

    [Fact]
    public void Subtract_NullTotal_Throws()
    {
        MonetaryTotal total =
            MonetaryTotal.Zero(Usd);

        ArgumentNullException exception =
            Assert.Throws<ArgumentNullException>(
                () => total.Subtract(null!));

        Assert.Equal("other", exception.ParamName);
    }

    [Fact]
    public void Add_IncompatibleZeroTotals_Throws()
    {
        Currency eur =
            Currency.Resolve("EUR", Timestamp);

        Assert.Throws<InvalidOperationException>(
            () => MonetaryTotal.Zero(Usd)
                .Add(MonetaryTotal.Zero(eur)));
    }

    [Fact]
    public void Subtract_IncompatibleZeroTotals_Throws()
    {
        Currency eur =
            Currency.Resolve("EUR", Timestamp);

        Assert.Throws<InvalidOperationException>(
            () => MonetaryTotal.Zero(Usd)
                .Subtract(MonetaryTotal.Zero(eur)));
    }

    [Fact]
    public void Equals_EquivalentValues_ReturnsTrue()
    {
        MonetaryTotal first =
            MonetaryTotal.Create(10248, Usd);

        MonetaryTotal second =
            MonetaryTotal.FromMoney(
                Money.Create(102.4800m, Usd));

        Assert.NotSame(first, second);
        Assert.Equal(first, second);
        Assert.True(first.Equals(second));
        Assert.True(first.Equals((object)second));
    }

    [Fact]
    public void Equals_EquivalentCurrencyDefinitions_ReturnsTrue()
    {
        Currency otherUsd =
            Currency.CreateUsd(Timestamp.AddDays(1));

        MonetaryTotal first =
            MonetaryTotal.Create(100, Usd);

        MonetaryTotal second =
            MonetaryTotal.Create(100, otherUsd);

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void Equals_DifferentMinorUnits_ReturnsFalse()
    {
        Assert.NotEqual(
            MonetaryTotal.Create(100, Usd),
            MonetaryTotal.Create(101, Usd));
    }

    [Theory]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void Equals_DifferentCurrencies_ReturnsFalse(
        string currencyCode)
    {
        Currency currency =
            Currency.Resolve(currencyCode, Timestamp);

        Assert.NotEqual(
            MonetaryTotal.Create(100, Usd),
            MonetaryTotal.Create(100, currency));
    }

    [Theory]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void Equals_DifferentCurrencyZeros_ReturnsFalse(
        string currencyCode)
    {
        Currency currency =
            Currency.Resolve(currencyCode, Timestamp);

        Assert.NotEqual(
            MonetaryTotal.Zero(Usd),
            MonetaryTotal.Zero(currency));
    }

    [Fact]
    public void Equals_NullTotal_ReturnsFalse()
    {
        MonetaryTotal total =
            MonetaryTotal.Zero(Usd);

        Assert.False(total.Equals((MonetaryTotal?)null));
    }

    [Fact]
    public void Equals_NullObject_ReturnsFalse()
    {
        MonetaryTotal total =
            MonetaryTotal.Zero(Usd);

        Assert.False(total.Equals((object?)null));
    }

    [Fact]
    public void Equals_MoneyObject_ReturnsFalse()
    {
        MonetaryTotal total =
            MonetaryTotal.Create(100, Usd);

        Money money =
            Money.Create(1m, Usd);

        Assert.False(total.Equals((object)money));
    }

    [Fact]
    public void GetHashCode_EquivalentTotals_AreConsistent()
    {
        MonetaryTotal first =
            MonetaryTotal.Create(10248, Usd);

        MonetaryTotal second =
            MonetaryTotal.FromMoney(
                Money.Create(102.4800m, Usd));

        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void HashSet_EquivalentTotals_AreDeduplicated()
    {
        HashSet<MonetaryTotal> totals = new()
        {
            MonetaryTotal.Create(100, Usd),
            MonetaryTotal.FromMoney(Money.Create(1m, Usd))
        };

        Assert.Single(totals);
    }

    [Fact]
    public void Dictionary_EquivalentTotalKey_ResolvesValue()
    {
        MonetaryTotal first =
            MonetaryTotal.Create(100, Usd);

        MonetaryTotal second =
            MonetaryTotal.FromMoney(
                Money.Create(1.0000m, Usd));

        Dictionary<MonetaryTotal, string> totals = new()
        {
            [first] = "Expected value"
        };

        Assert.Equal("Expected value", totals[second]);
    }

    [Fact]
    public void AddAndSubtract_RestoreOriginalValue()
    {
        MonetaryTotal first =
            MonetaryTotal.Create(
                BigInteger.Pow(10, 100),
                Usd);

        MonetaryTotal second =
            MonetaryTotal.Create(10248, Usd);

        MonetaryTotal result =
            first.Add(second).Subtract(second);

        Assert.Equal(first, result);
    }

    [Fact]
    public void Add_ReturnsIndependentImmutableResult()
    {
        MonetaryTotal first =
            MonetaryTotal.Create(100, Usd);

        MonetaryTotal second =
            MonetaryTotal.Create(200, Usd);

        MonetaryTotal result = first.Add(second);

        Assert.NotSame(first, result);
        Assert.NotSame(second, result);

        Assert.Equal(new BigInteger(100), first.MinorUnits);
        Assert.Equal(new BigInteger(200), second.MinorUnits);
        Assert.Equal(new BigInteger(300), result.MinorUnits);
    }
}

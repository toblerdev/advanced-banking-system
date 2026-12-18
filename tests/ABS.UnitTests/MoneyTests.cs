using ABS.Domain.Entities;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public sealed class MoneyTests
{
    private static readonly DateTimeOffset Timestamp =
        new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static readonly Currency Usd =
        Currency.CreateUsd(Timestamp);

    [Fact]
    public void Create_AssignsAmountAndCurrency()
    {
        Money money = Money.Create(102.48m, Usd);

        Assert.Equal(102.48m, money.Amount);
        Assert.Same(Usd, money.Currency);
        Assert.Equal(1L, money.CurrencyId);
        Assert.Equal("USD", money.CurrencyCode);
    }

    [Fact]
    public void Create_PreservesSuppliedDecimalRepresentation()
    {
        decimal amount = 102.4800m;

        Money money = Money.Create(amount, Usd);

        Assert.Equal(
            decimal.GetBits(amount),
            decimal.GetBits(money.Amount));
    }

    [Fact]
    public void Create_ZeroAmount_IsAccepted()
    {
        Money money = Money.Create(0m, Usd);

        Assert.Equal(0m, money.Amount);
        Assert.Same(Usd, money.Currency);
    }

    [Fact]
    public void Create_NegativeAmount_IsAccepted()
    {
        Money money = Money.Create(-102.48m, Usd);

        Assert.Equal(-102.48m, money.Amount);
        Assert.Equal("USD", money.CurrencyCode);
    }

    [Fact]
    public void Zero_RetainsCurrencyDefinition()
    {
        Money money = Money.Zero(Usd);

        Assert.Equal(0m, money.Amount);
        Assert.Same(Usd, money.Currency);
        Assert.Equal(1L, money.CurrencyId);
        Assert.Equal("USD", money.CurrencyCode);
    }

    [Fact]
    public void Create_EquivalentValues_AreIndependentInstances()
    {
        Money first = Money.Create(102.48m, Usd);
        Money second = Money.Create(102.48m, Usd);

        Assert.NotSame(first, second);
        Assert.True(first.Equals(second));
    }

    [Fact]
    public void Equals_SameAmountAndCurrency_ReturnsTrue()
    {
        Money first = Money.Create(102.48m, Usd);
        Money second = Money.Create(102.48m, Usd);

        Assert.True(first.Equals(second));
        Assert.True(second.Equals(first));
    }

    [Fact]
    public void Equals_DifferentDecimalScales_ReturnsTrue()
    {
        Money first = Money.Create(102.48m, Usd);
        Money second = Money.Create(102.4800m, Usd);

        Assert.True(first.Equals(second));
        Assert.True(second.Equals(first));
    }

    [Fact]
    public void Equals_EquivalentCurrencyDefinitions_ReturnsTrue()
    {
        Currency otherCurrency = Currency.CreateUsd(
            Timestamp.AddDays(30));

        Money first = Money.Create(102.48m, Usd);

        Money second = Money.Create(
            102.48m,
            otherCurrency);

        Assert.NotSame(first.Currency, second.Currency);
        Assert.True(first.Equals(second));
        Assert.True(second.Equals(first));
    }

    [Fact]
    public void Equals_DifferentAmounts_ReturnsFalse()
    {
        Money first = Money.Create(102.48m, Usd);
        Money second = Money.Create(102.49m, Usd);

        Assert.False(first.Equals(second));
        Assert.False(second.Equals(first));
    }

    [Fact]
    public void Equals_OppositeSigns_ReturnsFalse()
    {
        Money first = Money.Create(102.48m, Usd);
        Money second = Money.Create(-102.48m, Usd);

        Assert.False(first.Equals(second));
    }

    [Fact]
    public void Equals_DifferentZeroScales_ReturnsTrue()
    {
        Money first = Money.Zero(Usd);
        Money second = Money.Create(0.0000m, Usd);

        Assert.True(first.Equals(second));
    }

    [Fact]
    public void Equals_NullMoney_ReturnsFalse()
    {
        Money money = Money.Create(102.48m, Usd);

        Assert.False(money.Equals((Money?)null));
    }

    [Fact]
    public void Equals_NullObject_ReturnsFalse()
    {
        Money money = Money.Create(102.48m, Usd);

        Assert.False(money.Equals((object?)null));
    }

    [Fact]
    public void Equals_UnrelatedObject_ReturnsFalse()
    {
        Money money = Money.Create(102.48m, Usd);

        Assert.False(money.Equals((object)102.48m));
        Assert.False(money.Equals((object)"102.48"));
    }

    [Fact]
    public void Equals_EquivalentObject_ReturnsTrue()
    {
        Money first = Money.Create(102.48m, Usd);

        object second = Money.Create(
            102.4800m,
            Usd);

        Assert.True(first.Equals(second));
    }

    [Fact]
    public void Equals_EquivalentValues_IsTransitive()
    {
        Money first = Money.Create(102.48m, Usd);
        Money second = Money.Create(102.480m, Usd);
        Money third = Money.Create(102.4800m, Usd);

        Assert.True(first.Equals(second));
        Assert.True(second.Equals(third));
        Assert.True(first.Equals(third));
    }

    [Fact]
    public void GetHashCode_EquivalentValues_ReturnSameHash()
    {
        Money first = Money.Create(102.48m, Usd);
        Money second = Money.Create(102.48m, Usd);

        Assert.Equal(
            first.GetHashCode(),
            second.GetHashCode());
    }

    [Fact]
    public void GetHashCode_DifferentDecimalScales_ReturnSameHash()
    {
        Money first = Money.Create(102.48m, Usd);
        Money second = Money.Create(102.4800m, Usd);

        Assert.Equal(
            first.GetHashCode(),
            second.GetHashCode());
    }

    [Fact]
    public void GetHashCode_EquivalentCurrencyDefinitions_ReturnSameHash()
    {
        Currency otherCurrency = Currency.CreateUsd(
            Timestamp.AddDays(30));

        Money first = Money.Create(102.48m, Usd);

        Money second = Money.Create(
            102.48m,
            otherCurrency);

        Assert.Equal(
            first.GetHashCode(),
            second.GetHashCode());
    }

    [Fact]
    public void HashSet_EquivalentMoneyValues_AreDeduplicated()
    {
        HashSet<Money> values = new()
        {
            Money.Create(102.48m, Usd),
            Money.Create(102.4800m, Usd)
        };

        Assert.Single(values);
    }

    [Fact]
    public void Dictionary_EquivalentMoneyKey_ResolvesValue()
    {
        Dictionary<Money, string> values = new()
        {
            [Money.Create(102.48m, Usd)] = "Expected"
        };

        Money lookup = Money.Create(102.4800m, Usd);

        Assert.Equal("Expected", values[lookup]);
    }

    [Theory]
    [InlineData("USD", "EUR")]
    [InlineData("USD", "JPY")]
    [InlineData("USD", "KWD")]
    [InlineData("EUR", "JPY")]
    [InlineData("EUR", "KWD")]
    [InlineData("JPY", "KWD")]
    public void Equals_DifferentCurrenciesWithSameAmount_ReturnsFalse(
        string firstCode,
        string secondCode)
    {
        Currency firstCurrency = Currency.Resolve(
            firstCode,
            Timestamp);

        Currency secondCurrency = Currency.Resolve(
            secondCode,
            Timestamp);

        Money first = Money.Create(100m, firstCurrency);
        Money second = Money.Create(100m, secondCurrency);

        Assert.False(first.Equals(second));
        Assert.False(second.Equals(first));
        Assert.False(first.Equals((object)second));
        Assert.False(second.Equals((object)first));
    }

    [Theory]
    [InlineData("USD", "EUR")]
    [InlineData("USD", "JPY")]
    [InlineData("USD", "KWD")]
    [InlineData("EUR", "JPY")]
    [InlineData("EUR", "KWD")]
    [InlineData("JPY", "KWD")]
    public void Equals_ZeroAmountsInDifferentCurrencies_ReturnsFalse(
        string firstCode,
        string secondCode)
    {
        Money first = Money.Zero(
            Currency.Resolve(firstCode, Timestamp));

        Money second = Money.Zero(
            Currency.Resolve(secondCode, Timestamp));

        Assert.False(first.Equals(second));
        Assert.False(second.Equals(first));
    }

    [Theory]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void Equals_EquivalentAdditionalCurrencyValues_ReturnsTrue(
        string currencyCode)
    {
        Currency firstCurrency = Currency.Resolve(
            currencyCode,
            Timestamp);

        Currency secondCurrency = Currency.Resolve(
            currencyCode,
            Timestamp.AddDays(30));

        Money first = Money.Create(100m, firstCurrency);
        Money second = Money.Create(100.0000m, secondCurrency);

        Assert.Equal(first, second);

        Assert.Equal(
            first.GetHashCode(),
            second.GetHashCode());
    }

    [Fact]
    public void HashSet_SameAmountInDifferentCurrencies_RetainsAllValues()
    {
        HashSet<Money> values = new()
        {
            Money.Create(
                100m, Currency.Resolve("USD", Timestamp)),

            Money.Create(
                100m, Currency.Resolve("EUR", Timestamp)),

            Money.Create(
                100m, Currency.Resolve("JPY", Timestamp)),

            Money.Create(
                100m, Currency.Resolve("KWD", Timestamp))
        };

        Assert.Equal(4, values.Count);
    }

    [Fact]
    public void Dictionary_DifferentCurrencies_RemainDistinctKeys()
    {
        Money dollars = Money.Create(
            100m, Currency.Resolve("USD", Timestamp));

        Money euros = Money.Create(
            100m, Currency.Resolve("EUR", Timestamp));

        Dictionary<Money, string> values = new()
        {
            [dollars] = "USD",
            [euros] = "EUR"
        };

        Assert.Equal(2, values.Count);
        Assert.Equal("USD", values[dollars]);
        Assert.Equal("EUR", values[euros]);
    }
}

using System.Collections;
using System.Numerics;
using ABS.Domain.Entities;
using ABS.Domain.Services;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public sealed class MonetaryAggregationTests
{
    private static readonly DateTimeOffset Timestamp =
        new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static readonly Currency Usd =
        Currency.CreateUsd(Timestamp);

    private static readonly Currency Eur =
        Currency.Resolve("EUR", Timestamp);

    private static readonly Currency Jpy =
        Currency.Resolve("JPY", Timestamp);

    private static readonly Currency Kwd =
        Currency.Resolve("KWD", Timestamp);

    public static TheoryData<
        string, decimal, decimal, decimal, decimal>
        SingleCurrencyCases => new()
    {
        { "USD", 2500m, 5000m, 1250m, 8750m },
        { "USD", 0.10m, 0.20m, 0.30m, 0.60m },
        { "USD", 100.25m, -50.10m, 0.05m, 50.20m },
        { "USD", -100m, -200m, -300m, -600m },
        { "USD", 100m, -100m, 0m, 0m },
        { "USD", 0m, 0m, 0m, 0m },
        { "USD", 102.4800m, 0.0100m, 0.0100m, 102.50m },
        { "USD", -0.01m, -0.01m, 0.01m, -0.01m },

        { "EUR", 4000m, 7000m, 0m, 11000m },
        { "EUR", 0.01m, 0.02m, 0.03m, 0.06m },
        { "EUR", 100m, -100m, 0m, 0m },

        { "JPY", 50000m, 35000m, 1000m, 86000m },
        { "JPY", 100m, -50m, -25m, 25m },
        { "JPY", 1m, 2m, 3m, 6m },

        { "KWD", 100.125m, 200.250m, 0.001m, 300.376m },
        { "KWD", 0.001m, 0.002m, 0.003m, 0.006m },
        { "KWD", 100.125m, -100.125m, 0m, 0m }
    };

    [Theory]
    [MemberData(nameof(SingleCurrencyCases))]
    public void Sum_CompatibleAmounts_ReturnExactTotal(
        string currencyCode,
        decimal first,
        decimal second,
        decimal third,
        decimal expected)
    {
        Currency currency =
            Currency.Resolve(currencyCode, Timestamp);

        Money[] amounts =
        {
            Money.Create(first, currency),
            Money.Create(second, currency),
            Money.Create(third, currency)
        };

        MonetaryTotal result =
            MonetaryAggregation.Sum(amounts, currency);

        Assert.Equal(expected, result.ToDecimal());
        Assert.Equal(currencyCode, result.CurrencyCode);
        Assert.Same(currency, result.Currency);

        Assert.Equal(first, amounts[0].Amount);
        Assert.Equal(second, amounts[1].Amount);
        Assert.Equal(third, amounts[2].Amount);
    }

    [Theory]
    [InlineData("USD")]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void Sum_EmptyCollection_ReturnsCurrencySpecificZero(
        string currencyCode)
    {
        Currency currency =
            Currency.Resolve(currencyCode, Timestamp);

        MonetaryTotal result =
            MonetaryAggregation.Sum(
                Array.Empty<Money>(),
                currency);

        Assert.Equal(
            MonetaryTotal.Zero(currency),
            result);

        Assert.Same(currency, result.Currency);
    }

    [Theory]
    [InlineData("USD")]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void Sum_SingleAmount_ReturnsEquivalentTotal(
        string currencyCode)
    {
        Currency currency =
            Currency.Resolve(currencyCode, Timestamp);

        Money amount =
            Money.Create(100m, currency);

        MonetaryTotal result =
            MonetaryAggregation.Sum(
                new[] { amount },
                currency);

        Assert.Equal(
            MonetaryTotal.FromMoney(amount),
            result);
    }

    [Theory]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void Sum_MixedCurrencies_Throws(
        string currencyCode)
    {
        Currency otherCurrency =
            Currency.Resolve(currencyCode, Timestamp);

        Money[] amounts =
        {
            Money.Create(100m, Usd),
            Money.Create(100m, otherCurrency)
        };

        Assert.Throws<InvalidOperationException>(
            () => MonetaryAggregation.Sum(amounts, Usd));
    }

    [Theory]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void Sum_IncompatibleFirstAmount_Throws(
        string currencyCode)
    {
        Currency otherCurrency =
            Currency.Resolve(currencyCode, Timestamp);

        Money[] amounts =
        {
            Money.Create(100m, otherCurrency),
            Money.Create(100m, Usd)
        };

        Assert.Throws<InvalidOperationException>(
            () => MonetaryAggregation.Sum(amounts, Usd));
    }

    [Theory]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void Sum_IncompatibleZeroAmount_Throws(
        string currencyCode)
    {
        Currency otherCurrency =
            Currency.Resolve(currencyCode, Timestamp);

        Money[] amounts =
        {
            Money.Create(100m, Usd),
            Money.Zero(otherCurrency)
        };

        Assert.Throws<InvalidOperationException>(
            () => MonetaryAggregation.Sum(amounts, Usd));
    }

    [Fact]
    public void Sum_AllAmountsInWrongCurrency_Throws()
    {
        Money[] amounts =
        {
            Money.Create(100m, Eur),
            Money.Create(200m, Eur)
        };

        Assert.Throws<InvalidOperationException>(
            () => MonetaryAggregation.Sum(amounts, Usd));
    }

    [Fact]
    public void Sum_EquivalentCurrencyDefinitions_AreCompatible()
    {
        Currency otherUsd =
            Currency.CreateUsd(Timestamp.AddDays(1));

        Money[] amounts =
        {
            Money.Create(100.25m, Usd),
            Money.Create(200.50m, otherUsd)
        };

        MonetaryTotal result =
            MonetaryAggregation.Sum(amounts, Usd);

        Assert.Equal(300.75m, result.ToDecimal());
        Assert.Same(Usd, result.Currency);
    }

    [Fact]
    public void Sum_NullCollection_Throws()
    {
        ArgumentNullException exception =
            Assert.Throws<ArgumentNullException>(
                () => MonetaryAggregation.Sum(null!, Usd));

        Assert.Equal("amounts", exception.ParamName);
    }

    [Fact]
    public void Sum_NullCurrency_Throws()
    {
        ArgumentNullException exception =
            Assert.Throws<ArgumentNullException>(
                () => MonetaryAggregation.Sum(
                    Array.Empty<Money>(),
                    null!));

        Assert.Equal("currency", exception.ParamName);
    }

    [Fact]
    public void Sum_NullCollectionAndCurrency_RejectsCollectionFirst()
    {
        ArgumentNullException exception =
            Assert.Throws<ArgumentNullException>(
                () => MonetaryAggregation.Sum(null!, null!));

        Assert.Equal("amounts", exception.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Sum_NullCollectionElement_Throws(
        int nullIndex)
    {
        Money[] amounts =
        {
            Money.Create(100m, Usd),
            Money.Create(200m, Usd),
            Money.Create(300m, Usd)
        };

        amounts[nullIndex] = null!;

        ArgumentException exception =
            Assert.Throws<ArgumentException>(
                () => MonetaryAggregation.Sum(amounts, Usd));

        Assert.Equal("amounts", exception.ParamName);
    }

    [Fact]
    public void Sum_ExceedsIndividualMoneyCapacity_IsAccepted()
    {
        Money[] amounts =
        {
            Money.Create(500_000_000_000_000m, Usd),
            Money.Create(500_000_000_000_000m, Usd),
            Money.Create(500_000_000_000_000m, Usd)
        };

        MonetaryTotal result =
            MonetaryAggregation.Sum(amounts, Usd);

        Assert.Equal(
            1_500_000_000_000_000m,
            result.ToDecimal());

        Assert.Equal(
            BigInteger.Parse("150000000000000000"),
            result.MinorUnits);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => Money.Create(result.ToDecimal(), Usd));
    }

    [Fact]
    public void Sum_MaximumMoneyAmounts_PreservesMinorUnits()
    {
        Money maximum =
            Money.Create(
                999_999_999_999_999.99m,
                Usd);

        MonetaryTotal result =
            MonetaryAggregation.Sum(
                Enumerable.Repeat(maximum, 1000),
                Usd);

        Assert.Equal(
            999_999_999_999_999_990m,
            result.ToDecimal());

        Assert.Equal(
            BigInteger.Parse("99999999999999999000"),
            result.MinorUnits);
    }

    [Fact]
    public void Sum_RepeatedMinorUnits_RemainExact()
    {
        Money cent =
            Money.Create(0.01m, Usd);

        MonetaryTotal result =
            MonetaryAggregation.Sum(
                Enumerable.Repeat(cent, 10000),
                Usd);

        Assert.Equal(100m, result.ToDecimal());

        Assert.Equal(
            new BigInteger(10000),
            result.MinorUnits);
    }

    [Fact]
    public void Sum_LargePositiveAndNegativeAmounts_CancelExactly()
    {
        Money maximum =
            Money.Create(
                999_999_999_999_999.99m,
                Usd);

        Money minimum =
            Money.Create(
                -999_999_999_999_999.99m,
                Usd);

        IEnumerable<Money> amounts =
            Enumerable.Repeat(maximum, 1000)
                .Append(Money.Create(0.01m, Usd))
                .Concat(
                    Enumerable.Repeat(minimum, 1000));

        MonetaryTotal result =
            MonetaryAggregation.Sum(amounts, Usd);

        Assert.Equal(0.01m, result.ToDecimal());
        Assert.Equal(BigInteger.One, result.MinorUnits);
    }

    [Fact]
    public void Sum_InputOrder_DoesNotChangeResult()
    {
        Money[] amounts =
        {
            Money.Create(
                999_999_999_999_999.99m,
                Usd),

            Money.Create(0.01m, Usd),

            Money.Create(
                -999_999_999_999_999.99m,
                Usd)
        };

        MonetaryTotal forward =
            MonetaryAggregation.Sum(amounts, Usd);

        MonetaryTotal reverse =
            MonetaryAggregation.Sum(
                amounts.Reverse(),
                Usd);

        Assert.Equal(forward, reverse);
        Assert.Equal(0.01m, forward.ToDecimal());
    }

    [Fact]
    public void Sum_EnumeratesInputOnlyOnce()
    {
        SinglePassEnumerable amounts = new(
            new[]
            {
                Money.Create(100m, Usd),
                Money.Create(200m, Usd)
            });

        MonetaryTotal result =
            MonetaryAggregation.Sum(amounts, Usd);

        Assert.Equal(300m, result.ToDecimal());
        Assert.Equal(1, amounts.EnumerationCount);
    }

    [Fact]
    public void SumByCurrency_EmptyCollection_ReturnsEmptyResult()
    {
        IReadOnlyList<MonetaryTotal> result =
            MonetaryAggregation.SumByCurrency(
                Array.Empty<Money>());

        Assert.Empty(result);
    }

    [Theory]
    [InlineData("USD")]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void SumByCurrency_SingleCurrency_ReturnsOneGroup(
        string currencyCode)
    {
        Currency currency =
            Currency.Resolve(currencyCode, Timestamp);

        Money[] amounts =
        {
            Money.Create(100m, currency),
            Money.Create(200m, currency)
        };

        IReadOnlyList<MonetaryTotal> result =
            MonetaryAggregation.SumByCurrency(amounts);

        MonetaryTotal total = Assert.Single(result);

        Assert.Equal(currencyCode, total.CurrencyCode);
        Assert.Equal(300m, total.ToDecimal());
    }

    [Fact]
    public void SumByCurrency_MixedCurrencies_ReturnsIndependentTotals()
    {
        Money[] amounts =
        {
            Money.Create(2500m, Usd),
            Money.Create(4000m, Eur),
            Money.Create(50000m, Jpy),
            Money.Create(100.125m, Kwd),
            Money.Create(5000m, Usd),
            Money.Create(7000m, Eur),
            Money.Create(35000m, Jpy),
            Money.Create(200.250m, Kwd)
        };

        IReadOnlyList<MonetaryTotal> result =
            MonetaryAggregation.SumByCurrency(amounts);

        Assert.Collection(
            result,
            total => AssertTotal(total, "EUR", 11000m),
            total => AssertTotal(total, "JPY", 85000m),
            total => AssertTotal(total, "KWD", 300.375m),
            total => AssertTotal(total, "USD", 7500m));
    }

    [Fact]
    public void SumByCurrency_DifferentMinorUnits_RemainIndependent()
    {
        Money[] amounts =
        {
            Money.Create(0.01m, Usd),
            Money.Create(0.01m, Eur),
            Money.Create(1m, Jpy),
            Money.Create(0.001m, Kwd)
        };

        IReadOnlyList<MonetaryTotal> result =
            MonetaryAggregation.SumByCurrency(amounts);

        Assert.Equal(4, result.Count);

        Assert.All(result, total =>
            Assert.Equal(BigInteger.One, total.MinorUnits));

        Assert.Collection(
            result,
            total => AssertTotal(total, "EUR", 0.01m),
            total => AssertTotal(total, "JPY", 1m),
            total => AssertTotal(total, "KWD", 0.001m),
            total => AssertTotal(total, "USD", 0.01m));
    }

    [Fact]
    public void SumByCurrency_ZeroTotals_RetainCurrencyGroups()
    {
        Money[] amounts =
        {
            Money.Zero(Usd),
            Money.Zero(Eur),
            Money.Zero(Jpy),
            Money.Zero(Kwd)
        };

        IReadOnlyList<MonetaryTotal> result =
            MonetaryAggregation.SumByCurrency(amounts);

        Assert.Equal(4, result.Count);

        Assert.All(result, total =>
            Assert.Equal(BigInteger.Zero, total.MinorUnits));

        Assert.Equal(
            new[] { "EUR", "JPY", "KWD", "USD" },
            result.Select(total => total.CurrencyCode).ToArray());
    }

    [Fact]
    public void SumByCurrency_NegativeAndPositiveAmounts_AreIncluded()
    {
        Money[] amounts =
        {
            Money.Create(100m, Usd),
            Money.Create(-150m, Usd),
            Money.Create(200m, Eur),
            Money.Create(-200m, Eur),
            Money.Create(-100m, Jpy),
            Money.Create(0.125m, Kwd)
        };

        IReadOnlyList<MonetaryTotal> result =
            MonetaryAggregation.SumByCurrency(amounts);

        Assert.Collection(
            result,
            total => AssertTotal(total, "EUR", 0m),
            total => AssertTotal(total, "JPY", -100m),
            total => AssertTotal(total, "KWD", 0.125m),
            total => AssertTotal(total, "USD", -50m));
    }

    [Fact]
    public void SumByCurrency_EquivalentDefinitions_FormOneGroup()
    {
        Currency otherUsd =
            Currency.CreateUsd(Timestamp.AddDays(1));

        Money[] amounts =
        {
            Money.Create(100m, Usd),
            Money.Create(200m, otherUsd)
        };

        IReadOnlyList<MonetaryTotal> result =
            MonetaryAggregation.SumByCurrency(amounts);

        MonetaryTotal total = Assert.Single(result);

        Assert.Equal(300m, total.ToDecimal());
        Assert.Same(Usd, total.Currency);
    }

    [Fact]
    public void SumByCurrency_InputOrder_DoesNotChangeTotals()
    {
        Money[] amounts =
        {
            Money.Create(100m, Usd),
            Money.Create(200m, Jpy),
            Money.Create(300m, Eur),
            Money.Create(400m, Kwd),
            Money.Create(500m, Usd)
        };

        IReadOnlyList<MonetaryTotal> forward =
            MonetaryAggregation.SumByCurrency(amounts);

        IReadOnlyList<MonetaryTotal> reverse =
            MonetaryAggregation.SumByCurrency(
                amounts.Reverse());

        Assert.Equal(
            forward.ToArray(),
            reverse.ToArray());
    }

    [Fact]
    public void SumByCurrency_ReturnsOrdinalCurrencyCodeOrdering()
    {
        Money[] amounts =
        {
            Money.Create(100m, Usd),
            Money.Create(100m, Kwd),
            Money.Create(100m, Jpy),
            Money.Create(100m, Eur)
        };

        IReadOnlyList<MonetaryTotal> result =
            MonetaryAggregation.SumByCurrency(amounts);

        Assert.Equal(
            new[] { "EUR", "JPY", "KWD", "USD" },
            result.Select(total => total.CurrencyCode).ToArray());
    }

    [Fact]
    public void SumByCurrency_NullCollection_Throws()
    {
        ArgumentNullException exception =
            Assert.Throws<ArgumentNullException>(
                () => MonetaryAggregation.SumByCurrency(null!));

        Assert.Equal("amounts", exception.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void SumByCurrency_NullCollectionElement_Throws(
        int nullIndex)
    {
        Money[] amounts =
        {
            Money.Create(100m, Usd),
            Money.Create(200m, Eur),
            Money.Create(300m, Jpy)
        };

        amounts[nullIndex] = null!;

        ArgumentException exception =
            Assert.Throws<ArgumentException>(
                () => MonetaryAggregation.SumByCurrency(amounts));

        Assert.Equal("amounts", exception.ParamName);
    }

    [Fact]
    public void SumByCurrency_EnumeratesInputOnlyOnce()
    {
        SinglePassEnumerable amounts = new(
            new[]
            {
                Money.Create(100m, Usd),
                Money.Create(200m, Eur),
                Money.Create(300m, Usd)
            });

        IReadOnlyList<MonetaryTotal> result =
            MonetaryAggregation.SumByCurrency(amounts);

        Assert.Equal(2, result.Count);
        Assert.Equal(1, amounts.EnumerationCount);
    }

    [Fact]
    public void SumByCurrency_ReturnedCollection_IsReadOnly()
    {
        IReadOnlyList<MonetaryTotal> result =
            MonetaryAggregation.SumByCurrency(
                new[] { Money.Create(100m, Usd) });

        IList<MonetaryTotal> collection =
            Assert.IsAssignableFrom<IList<MonetaryTotal>>(result);

        Assert.True(collection.IsReadOnly);

        Assert.Throws<NotSupportedException>(
            () => collection.Add(MonetaryTotal.Zero(Eur)));

        Assert.Throws<NotSupportedException>(
            () => collection[0] = MonetaryTotal.Zero(Usd));

        Assert.Throws<NotSupportedException>(
            () => collection.RemoveAt(0));

        Assert.Throws<NotSupportedException>(
            () => collection.Clear());

        AssertTotal(Assert.Single(result), "USD", 100m);
    }

    [Fact]
    public void SumByCurrency_EmptyResult_IsReadOnly()
    {
        IReadOnlyList<MonetaryTotal> result =
            MonetaryAggregation.SumByCurrency(
                Array.Empty<Money>());

        IList<MonetaryTotal> collection =
            Assert.IsAssignableFrom<IList<MonetaryTotal>>(result);

        Assert.True(collection.IsReadOnly);

        Assert.Throws<NotSupportedException>(
            () => collection.Add(MonetaryTotal.Zero(Usd)));

        Assert.Empty(result);
    }

    [Fact]
    public void SumByCurrency_ResultIsIndependentOfInputCollection()
    {
        List<Money> amounts = new()
        {
            Money.Create(100m, Usd),
            Money.Create(200m, Eur)
        };

        IReadOnlyList<MonetaryTotal> result =
            MonetaryAggregation.SumByCurrency(amounts);

        amounts.Clear();
        amounts.Add(Money.Create(999m, Jpy));

        Assert.Collection(
            result,
            total => AssertTotal(total, "EUR", 200m),
            total => AssertTotal(total, "USD", 100m));
    }

    [Fact]
    public void SumByCurrency_LargeTotals_ExceedIndividualMoneyCapacity()
    {
        Money[] amounts =
        {
            Money.Create(900_000_000_000_000m, Usd),
            Money.Create(900_000_000_000_000m, Eur),
            Money.Create(900_000_000_000_000m, Usd),
            Money.Create(900_000_000_000_000m, Eur)
        };

        IReadOnlyList<MonetaryTotal> result =
            MonetaryAggregation.SumByCurrency(amounts);

        Assert.Collection(
            result,
            total => AssertTotal(
                total, "EUR", 1_800_000_000_000_000m),

            total => AssertTotal(
                total, "USD", 1_800_000_000_000_000m));
    }

    [Fact]
    public void SumByCurrency_MatchesIndependentSingleCurrencyTotals()
    {
        Money[] amounts =
        {
            Money.Create(100.25m, Usd),
            Money.Create(200.50m, Usd),
            Money.Create(300.75m, Eur),
            Money.Create(-100.25m, Eur),
            Money.Create(500m, Jpy),
            Money.Create(0.125m, Kwd)
        };

        IReadOnlyList<MonetaryTotal> grouped =
            MonetaryAggregation.SumByCurrency(amounts);

        Assert.Equal(4, grouped.Count);

        foreach (MonetaryTotal group in grouped)
        {
            MonetaryTotal independent =
                MonetaryAggregation.Sum(
                    amounts.Where(amount =>
                        amount.Currency.HasSameDefinition(
                            group.Currency)),
                    group.Currency);

            Assert.Equal(independent, group);
        }
    }

    [Fact]
    public void SumByCurrency_RecognizedUnsupportedCurrencies_CanBeRepresented()
    {
        Assert.False(Eur.IsSupported);
        Assert.False(Jpy.IsSupported);
        Assert.False(Kwd.IsSupported);

        Money[] amounts =
        {
            Money.Create(100m, Eur),
            Money.Create(200m, Jpy),
            Money.Create(0.125m, Kwd)
        };

        IReadOnlyList<MonetaryTotal> result =
            MonetaryAggregation.SumByCurrency(amounts);

        Assert.Equal(3, result.Count);

        Assert.All(result, total =>
            Assert.False(total.Currency.IsSupported));
    }

    [Fact]
    public void SumByCurrency_IndependentCalls_DoNotShareState()
    {
        IReadOnlyList<MonetaryTotal> first =
            MonetaryAggregation.SumByCurrency(
                new[] { Money.Create(100m, Usd) });

        IReadOnlyList<MonetaryTotal> second =
            MonetaryAggregation.SumByCurrency(
                new[] { Money.Create(200m, Eur) });

        AssertTotal(Assert.Single(first), "USD", 100m);
        AssertTotal(Assert.Single(second), "EUR", 200m);
    }

    private static void AssertTotal(
        MonetaryTotal total,
        string expectedCurrencyCode,
        decimal expectedAmount)
    {
        Assert.Equal(
            expectedCurrencyCode,
            total.CurrencyCode);

        Assert.Equal(
            expectedAmount,
            total.ToDecimal());
    }

    private sealed class SinglePassEnumerable :
        IEnumerable<Money>
    {
        private readonly IEnumerable<Money> _amounts;

        public int EnumerationCount { get; private set; }

        public SinglePassEnumerable(
            IEnumerable<Money> amounts)
        {
            _amounts = amounts;
        }

        public IEnumerator<Money> GetEnumerator()
        {
            EnumerationCount++;

            if (EnumerationCount > 1)
            {
                throw new InvalidOperationException(
                    "The monetary collection was enumerated more than once.");
            }

            return _amounts.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}

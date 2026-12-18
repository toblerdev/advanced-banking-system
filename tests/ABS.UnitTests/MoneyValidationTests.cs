using ABS.Domain.Entities;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public sealed class MoneyValidationTests
{
    private static readonly Currency Usd =
        Currency.CreateUsd(
            new DateTimeOffset(
                2026, 1, 1, 0, 0, 0, TimeSpan.Zero));

    public static TheoryData<decimal> ValidUsdAmounts => new()
    {
        0m,
        0.00m,
        0.0000m,
        0.01m,
        -0.01m,
        100m,
        100.25m,
        100.2500m,
        -100.25m,
        -100.2500m,
        102.48m,
        102.4800m,
        999_999_999_999_999.99m,
        -999_999_999_999_999.99m,
        999_999_999_999_999.9900m,
        -999_999_999_999_999.9900m
    };

    public static TheoryData<decimal> InvalidUsdPrecisionAmounts => new()
    {
        0.001m,
        -0.001m,
        0.0001m,
        -0.0001m,
        0.00001m,
        -0.00001m,
        0.0000000000000000000000000001m,
        -0.0000000000000000000000000001m,
        100.251m,
        -100.251m,
        102.485m,
        -102.485m,
        100.2501m,
        -100.2501m,
        999_999_999_999_999.9901m,
        -999_999_999_999_999.9901m,
        999_999_999_999_999.9999m,
        -999_999_999_999_999.9999m
    };

    public static TheoryData<decimal> InvalidStorageAmounts => new()
    {
        1_000_000_000_000_000m,
        -1_000_000_000_000_000m,
        1_000_000_000_000_000.01m,
        -1_000_000_000_000_000.01m,
        decimal.MaxValue,
        decimal.MinValue
    };

    [Theory]
    [MemberData(nameof(ValidUsdAmounts))]
    public void Create_ValidUsdAmount_IsAccepted(
        decimal amount)
    {
        Money money = Money.Create(amount, Usd);

        Assert.Equal(amount, money.Amount);
        Assert.Same(Usd, money.Currency);
        Assert.Equal("USD", money.CurrencyCode);
    }

    [Theory]
    [MemberData(nameof(InvalidUsdPrecisionAmounts))]
    public void Create_InvalidUsdPrecision_Throws(
        decimal amount)
    {
        ArgumentException exception =
            Assert.Throws<ArgumentException>(
                () => Money.Create(amount, Usd));

        Assert.Equal("amount", exception.ParamName);
    }

    [Theory]
    [MemberData(nameof(InvalidStorageAmounts))]
    public void Create_ExceedsStorageCapacity_Throws(
        decimal amount)
    {
        ArgumentOutOfRangeException exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => Money.Create(amount, Usd));

        Assert.Equal("amount", exception.ParamName);
    }

    [Fact]
    public void Create_NullCurrency_Throws()
    {
        ArgumentNullException exception =
            Assert.Throws<ArgumentNullException>(
                () => Money.Create(100m, null!));

        Assert.Equal("currency", exception.ParamName);
    }

    [Fact]
    public void Zero_NullCurrency_Throws()
    {
        ArgumentNullException exception =
            Assert.Throws<ArgumentNullException>(
                () => Money.Zero(null!));

        Assert.Equal("currency", exception.ParamName);
    }

    [Fact]
    public void Create_ZeroWithNullCurrency_Throws()
    {
        ArgumentNullException exception =
            Assert.Throws<ArgumentNullException>(
                () => Money.Create(0m, null!));

        Assert.Equal("currency", exception.ParamName);
    }

    [Fact]
    public void Create_InvalidAmountAndNullCurrency_RejectsCurrencyFirst()
    {
        ArgumentNullException exception =
            Assert.Throws<ArgumentNullException>(
                () => Money.Create(decimal.MaxValue, null!));

        Assert.Equal("currency", exception.ParamName);
    }

    [Fact]
    public void Create_InvalidCapacityAndPrecision_RejectsCapacityFirst()
    {
        ArgumentOutOfRangeException exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => Money.Create(
                    1_000_000_000_000_000.001m,
                    Usd));

        Assert.Equal("amount", exception.ParamName);
    }

    [Fact]
    public void Create_FractionalCent_DoesNotRound()
    {
        decimal amount = 102.485m;

        Assert.Throws<ArgumentException>(
            () => Money.Create(amount, Usd));

        Assert.Equal(102.485m, amount);
    }

    public static TheoryData<string, decimal>
        ValidAdditionalCurrencyAmounts => new()
    {
        { "EUR", 0m },
        { "EUR", 100.25m },
        { "EUR", -100.25m },
        { "EUR", 100.2500m },
        { "EUR", 999_999_999_999_999.99m },

        { "JPY", 0m },
        { "JPY", 100m },
        { "JPY", -100m },
        { "JPY", 100.0000m },
        { "JPY", 999_999_999_999_999m },
        { "JPY", -999_999_999_999_999m },

        { "KWD", 0m },
        { "KWD", 0.001m },
        { "KWD", 100.125m },
        { "KWD", -100.125m },
        { "KWD", 100.1250m },
        { "KWD", 999_999_999_999_999.999m },
        { "KWD", -999_999_999_999_999.999m }
    };

    public static TheoryData<string, decimal>
        InvalidAdditionalCurrencyAmounts => new()
    {
        { "EUR", 0.001m },
        { "EUR", 100.125m },
        { "EUR", -100.125m },
        { "EUR", 999_999_999_999_999.9999m },

        { "JPY", 0.01m },
        { "JPY", 100.01m },
        { "JPY", -100.01m },
        { "JPY", 0.0001m },
        { "JPY", 999_999_999_999_999.01m },

        { "KWD", 0.0001m },
        { "KWD", 100.1251m },
        { "KWD", -100.1251m },
        { "KWD", 999_999_999_999_999.9999m }
    };

    [Theory]
    [MemberData(nameof(ValidAdditionalCurrencyAmounts))]
    public void Create_ValidAdditionalCurrencyAmount_IsAccepted(
        string currencyCode,
        decimal amount)
    {
        Currency currency = Currency.Resolve(
            currencyCode,
            Usd.CreatedAt);

        Money money = Money.Create(amount, currency);

        Assert.Equal(amount, money.Amount);
        Assert.Equal(currencyCode, money.CurrencyCode);
        Assert.Same(currency, money.Currency);
        Assert.False(money.Currency.IsSupported);
    }

    [Theory]
    [MemberData(nameof(InvalidAdditionalCurrencyAmounts))]
    public void Create_InvalidAdditionalCurrencyPrecision_Throws(
        string currencyCode,
        decimal amount)
    {
        Currency currency = Currency.Resolve(
            currencyCode,
            Usd.CreatedAt);

        ArgumentException exception =
            Assert.Throws<ArgumentException>(
                () => Money.Create(amount, currency));

        Assert.Equal("amount", exception.ParamName);
    }

    [Theory]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void Create_AdditionalCurrencyExceedsStorageCapacity_Throws(
        string currencyCode)
    {
        Currency currency = Currency.Resolve(
            currencyCode,
            Usd.CreatedAt);

        ArgumentOutOfRangeException exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => Money.Create(
                    1_000_000_000_000_000m,
                    currency));

        Assert.Equal("amount", exception.ParamName);
    }
}

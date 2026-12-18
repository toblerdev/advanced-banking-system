using ABS.Domain.Constants;
using ABS.Domain.Entities;
using Xunit;

namespace ABS.UnitTests;

public sealed class CurrencyTests
{
    private static readonly DateTimeOffset Timestamp =
        new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void CreateUsd_AssignsApprovedReferenceValues()
    {
        Currency currency = Currency.CreateUsd(Timestamp);

        Assert.Equal(1L, currency.CurrencyId);
        Assert.Equal("USD", currency.CurrencyCode);
        Assert.Equal("840", currency.CurrencyNumericCode);
        Assert.Equal("US Dollar", currency.CurrencyName);
        Assert.Equal(2, currency.MinorUnitDigits);
        Assert.True(currency.IsSupported);
        Assert.True(currency.IsActive);
    }

    [Fact]
    public void CreateUsd_AssignsReferenceConstants()
    {
        Currency currency = Currency.CreateUsd(Timestamp);

        Assert.Equal(
            CurrencyConstants.UsdId,
            currency.CurrencyId);

        Assert.Equal(
            CurrencyConstants.UsdCode,
            currency.CurrencyCode);

        Assert.Equal(
            CurrencyConstants.UsdNumericCode,
            currency.CurrencyNumericCode);

        Assert.Equal(
            CurrencyConstants.UsdName,
            currency.CurrencyName);

        Assert.Equal(
            CurrencyConstants.UsdMinorUnitDigits,
            currency.MinorUnitDigits);
    }

    [Fact]
    public void CreateUsd_AssignsSuppliedTimestamps()
    {
        Currency currency = Currency.CreateUsd(Timestamp);

        Assert.Equal(Timestamp, currency.CreatedAt);
        Assert.Equal(Timestamp, currency.UpdatedAt);
    }

    [Theory]
    [InlineData(8)]
    [InlineData(-6)]
    [InlineData(0)]
    [InlineData(14)]
    [InlineData(-12)]
    public void CreateUsd_NormalizesTimestampsToUtc(
        int offsetHours)
    {
        DateTimeOffset timestamp = new(
            2026,
            1,
            2,
            12,
            30,
            0,
            TimeSpan.FromHours(offsetHours));

        Currency currency = Currency.CreateUsd(timestamp);

        Assert.Equal(
            timestamp.ToUniversalTime(),
            currency.CreatedAt);

        Assert.Equal(
            timestamp.ToUniversalTime(),
            currency.UpdatedAt);

        Assert.Equal(
            TimeSpan.Zero,
            currency.CreatedAt.Offset);

        Assert.Equal(
            TimeSpan.Zero,
            currency.UpdatedAt.Offset);
    }

    [Fact]
    public void CreateUsd_CreatesIndependentInstances()
    {
        Currency first = Currency.CreateUsd(Timestamp);
        Currency second = Currency.CreateUsd(Timestamp);

        Assert.NotSame(first, second);
        Assert.True(first.HasSameDefinition(second));
    }

    [Fact]
    public void Resolve_Usd_ReturnsApprovedDefinition()
    {
        Currency currency = Currency.Resolve(
            "USD",
            Timestamp);

        Assert.Equal(1L, currency.CurrencyId);
        Assert.Equal("USD", currency.CurrencyCode);
        Assert.Equal("840", currency.CurrencyNumericCode);
        Assert.Equal("US Dollar", currency.CurrencyName);
        Assert.Equal(2, currency.MinorUnitDigits);
        Assert.True(currency.IsSupported);
        Assert.True(currency.IsActive);
        Assert.Equal(Timestamp, currency.CreatedAt);
        Assert.Equal(Timestamp, currency.UpdatedAt);
    }

    [Fact]
    public void Resolve_Usd_MatchesFactoryDefinition()
    {
        Currency created = Currency.CreateUsd(Timestamp);

        Currency resolved = Currency.Resolve(
            "USD",
            Timestamp);

        Assert.True(
            created.HasSameDefinition(resolved));

        Assert.True(
            resolved.HasSameDefinition(created));
    }

    [Fact]
    public void HasSameDefinition_SameInstance_ReturnsTrue()
    {
        Currency currency = Currency.CreateUsd(Timestamp);

        Assert.True(
            currency.HasSameDefinition(currency));
    }

    [Fact]
    public void HasSameDefinition_DifferentTimestamps_ReturnsTrue()
    {
        Currency first = Currency.CreateUsd(Timestamp);

        Currency second = Currency.CreateUsd(
            Timestamp.AddDays(30));

        Assert.NotEqual(
            first.CreatedAt,
            second.CreatedAt);

        Assert.NotEqual(
            first.UpdatedAt,
            second.UpdatedAt);

        Assert.True(
            first.HasSameDefinition(second));

        Assert.True(
            second.HasSameDefinition(first));
    }

    [Fact]
    public void HasSameDefinition_EquivalentDefinitions_IsTransitive()
    {
        Currency first = Currency.CreateUsd(Timestamp);

        Currency second = Currency.CreateUsd(
            Timestamp.AddDays(1));

        Currency third = Currency.CreateUsd(
            Timestamp.AddDays(2));

        Assert.True(first.HasSameDefinition(second));
        Assert.True(second.HasSameDefinition(third));
        Assert.True(first.HasSameDefinition(third));
    }

    [Fact]
    public void HasSameDefinition_Null_ReturnsFalse()
    {
        Currency currency = Currency.CreateUsd(Timestamp);

        Assert.False(currency.HasSameDefinition(null));
    }

    [Theory]
    [InlineData("USD", 1L, "840", "US Dollar", 2, true)]
    [InlineData("EUR", 2L, "978", "Euro", 2, false)]
    [InlineData("JPY", 4L, "392", "Yen", 0, false)]
    [InlineData("KWD", 6L, "414", "Kuwaiti Dinar", 3, false)]
    public void Resolve_RecognizedCurrency_ReturnsApprovedDefinition(
        string currencyCode,
        long expectedId,
        string expectedNumericCode,
        string expectedName,
        int expectedMinorUnitDigits,
        bool expectedSupported)
    {
        Currency currency = Currency.Resolve(
            currencyCode,
            Timestamp);

        Assert.Equal(expectedId, currency.CurrencyId);
        Assert.Equal(currencyCode, currency.CurrencyCode);

        Assert.Equal(
            expectedNumericCode,
            currency.CurrencyNumericCode);

        Assert.Equal(expectedName, currency.CurrencyName);

        Assert.Equal(
            expectedMinorUnitDigits,
            currency.MinorUnitDigits);

        Assert.Equal(expectedSupported, currency.IsSupported);
        Assert.True(currency.IsActive);

        Assert.Equal(Timestamp, currency.CreatedAt);
        Assert.Equal(Timestamp, currency.UpdatedAt);
    }

    [Theory]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void Resolve_ReferenceOnlyCurrency_IsNotOperationallySupported(
        string currencyCode)
    {
        Currency currency = Currency.Resolve(
            currencyCode,
            Timestamp);

        Assert.False(currency.IsSupported);
        Assert.True(currency.IsActive);
    }

    [Theory]
    [InlineData("USD")]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void Resolve_EquivalentDefinitions_HaveSameIdentity(
        string currencyCode)
    {
        Currency first = Currency.Resolve(
            currencyCode,
            Timestamp);

        Currency second = Currency.Resolve(
            currencyCode,
            Timestamp.AddDays(30));

        Assert.NotSame(first, second);
        Assert.True(first.HasSameDefinition(second));
        Assert.True(second.HasSameDefinition(first));
    }

    [Theory]
    [InlineData("USD", "EUR")]
    [InlineData("USD", "JPY")]
    [InlineData("USD", "KWD")]
    [InlineData("EUR", "JPY")]
    [InlineData("EUR", "KWD")]
    [InlineData("JPY", "KWD")]
    public void HasSameDefinition_DifferentCurrencies_ReturnsFalse(
        string firstCode,
        string secondCode)
    {
        Currency first = Currency.Resolve(
            firstCode,
            Timestamp);

        Currency second = Currency.Resolve(
            secondCode,
            Timestamp);

        Assert.False(first.HasSameDefinition(second));
        Assert.False(second.HasSameDefinition(first));
    }

    [Theory]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void Resolve_AdditionalCurrency_NormalizesTimestampsToUtc(
        string currencyCode)
    {
        DateTimeOffset timestamp = new(
            2026, 1, 2, 12, 30, 0,
            TimeSpan.FromHours(8));

        Currency currency = Currency.Resolve(
            currencyCode,
            timestamp);

        Assert.Equal(
            timestamp.ToUniversalTime(),
            currency.CreatedAt);

        Assert.Equal(
            timestamp.ToUniversalTime(),
            currency.UpdatedAt);

        Assert.Equal(TimeSpan.Zero, currency.CreatedAt.Offset);
        Assert.Equal(TimeSpan.Zero, currency.UpdatedAt.Offset);
    }

    [Fact]
    public void Resolve_RecognizedCurrencies_HaveUniqueIdentifiers()
    {
        Currency[] currencies =
        {
            Currency.Resolve("USD", Timestamp),
            Currency.Resolve("EUR", Timestamp),
            Currency.Resolve("JPY", Timestamp),
            Currency.Resolve("KWD", Timestamp)
        };

        Assert.Equal(
            currencies.Length,
            currencies.Select(
                currency => currency.CurrencyId)
                .Distinct()
                .Count());

        Assert.Equal(
            currencies.Length,
            currencies.Select(
                currency => currency.CurrencyCode)
                .Distinct(StringComparer.Ordinal)
                .Count());

        Assert.Equal(
            currencies.Length,
            currencies.Select(
                currency => currency.CurrencyNumericCode)
                .Distinct(StringComparer.Ordinal)
                .Count());
    }

    [Fact]
    public void Resolve_OnlyUsd_IsOperationallySupported()
    {
        Currency[] currencies =
        {
            Currency.Resolve("USD", Timestamp),
            Currency.Resolve("EUR", Timestamp),
            Currency.Resolve("JPY", Timestamp),
            Currency.Resolve("KWD", Timestamp)
        };

        Currency supported = Assert.Single(
            currencies,
            currency => currency.IsSupported);

        Assert.Equal("USD", supported.CurrencyCode);
    }
}

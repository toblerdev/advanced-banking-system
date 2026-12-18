using ABS.Domain.Entities;
using Xunit;

namespace ABS.UnitTests;

public sealed class CurrencyValidationTests
{
    private static readonly DateTimeOffset Timestamp =
        new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    [InlineData("\t")]
    [InlineData("\n")]
    public void Resolve_MissingCurrencyCode_Throws(
        string? currencyCode)
    {
        ArgumentException exception =
            Assert.Throws<ArgumentException>(
                () => Currency.Resolve(
                    currencyCode!,
                    Timestamp));

        Assert.Equal(
            "currencyCode",
            exception.ParamName);
    }

    [Theory]
    [InlineData("usd")]
    [InlineData("Usd")]
    [InlineData("uSD")]
    [InlineData("USd")]
    [InlineData(" USD")]
    [InlineData("USD ")]
    [InlineData(" USD ")]
    [InlineData("USD\t")]
    [InlineData("USD\n")]
    public void Resolve_NonCanonicalCurrencyCode_Throws(
        string currencyCode)
    {
        ArgumentException exception =
            Assert.Throws<ArgumentException>(
                () => Currency.Resolve(
                    currencyCode,
                    Timestamp));

        Assert.Equal(
            "currencyCode",
            exception.ParamName);
    }

    [Theory]
    [InlineData("GBP")]
    [InlineData("TWD")]
    [InlineData("CAD")]
    [InlineData("AUD")]
    [InlineData("CHF")]
    [InlineData("CLF")]
    [InlineData("XXX")]
    public void Resolve_UnrecognizedCurrencyCode_Throws(
        string currencyCode)
    {
        ArgumentException exception =
            Assert.Throws<ArgumentException>(
                () => Currency.Resolve(
                    currencyCode,
                    Timestamp));

        Assert.Equal(
            "currencyCode",
            exception.ParamName);
    }

    [Theory]
    [InlineData("US")]
    [InlineData("USDD")]
    [InlineData("840")]
    [InlineData("US1")]
    [InlineData("U$D")]
    [InlineData("U-D")]
    [InlineData("ＵＳＤ")]
    public void Resolve_MalformedCurrencyCode_Throws(
        string currencyCode)
    {
        ArgumentException exception =
            Assert.Throws<ArgumentException>(
                () => Currency.Resolve(
                    currencyCode,
                    Timestamp));

        Assert.Equal(
            "currencyCode",
            exception.ParamName);
    }

    [Fact]
    public void CreateUsd_MinimumTimestamp_Throws()
    {
        ArgumentOutOfRangeException exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => Currency.CreateUsd(
                    DateTimeOffset.MinValue));

        Assert.Equal(
            "createdAt",
            exception.ParamName);
    }

    [Fact]
    public void Resolve_UsdWithMinimumTimestamp_Throws()
    {
        ArgumentOutOfRangeException exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => Currency.Resolve(
                    "USD",
                    DateTimeOffset.MinValue));

        Assert.Equal(
            "createdAt",
            exception.ParamName);
    }

    [Fact]
    public void CreateUsd_MaximumTimestamp_IsAccepted()
    {
        Currency currency = Currency.CreateUsd(
            DateTimeOffset.MaxValue);

        Assert.Equal(
            DateTimeOffset.MaxValue,
            currency.CreatedAt);

        Assert.Equal(
            DateTimeOffset.MaxValue,
            currency.UpdatedAt);

        Assert.Equal(
            TimeSpan.Zero,
            currency.CreatedAt.Offset);
    }

    [Fact]
    public void Resolve_InvalidCurrencyAndTimestamp_RejectsCurrencyFirst()
    {
        ArgumentException exception =
            Assert.Throws<ArgumentException>(
                () => Currency.Resolve(
                    "GBP",
                    DateTimeOffset.MinValue));

        Assert.Equal(
            "currencyCode",
            exception.ParamName);
    }

    [Theory]
    [InlineData("eur")]
    [InlineData("Eur")]
    [InlineData(" EUR")]
    [InlineData("EUR ")]
    [InlineData("jpy")]
    [InlineData("Jpy")]
    [InlineData(" JPY")]
    [InlineData("JPY ")]
    [InlineData("kwd")]
    [InlineData("Kwd")]
    [InlineData(" KWD")]
    [InlineData("KWD ")]
    public void Resolve_NonCanonicalAdditionalCurrency_Throws(
        string currencyCode)
    {
        ArgumentException exception =
            Assert.Throws<ArgumentException>(
                () => Currency.Resolve(
                    currencyCode,
                    Timestamp));

        Assert.Equal("currencyCode", exception.ParamName);
    }

    [Theory]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void Resolve_RecognizedCurrencyWithMinimumTimestamp_Throws(
        string currencyCode)
    {
        ArgumentOutOfRangeException exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => Currency.Resolve(
                    currencyCode,
                    DateTimeOffset.MinValue));

        Assert.Equal("createdAt", exception.ParamName);
    }
}

using ABS.Domain.Entities;
using Xunit;

namespace ABS.UnitTests.Entities;

public sealed class CurrencyReconstitutionTests
{
    private static readonly DateTimeOffset CreatedAt =
        new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset UpdatedAt =
        new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Reconstitute_ValidCurrency_PreservesAllFields()
    {
        Currency currency = CreateValidCurrency();

        Assert.Equal(1L, currency.CurrencyId);
        Assert.Equal("USD", currency.CurrencyCode);
        Assert.Equal("840", currency.CurrencyNumericCode);
        Assert.Equal("US Dollar", currency.CurrencyName);
        Assert.Equal(2, currency.MinorUnitDigits);
        Assert.True(currency.IsSupported);
        Assert.True(currency.IsActive);
        Assert.Equal(CreatedAt, currency.CreatedAt);
        Assert.Equal(UpdatedAt, currency.UpdatedAt);
    }

    [Fact]
    public void Reconstitute_UnsupportedInactiveCurrency_PreservesFlags()
    {
        Currency currency = Currency.Reconstitute(
            2L, "EUR", "978", "Euro", 2,
            false, false, CreatedAt, UpdatedAt);

        Assert.False(currency.IsSupported);
        Assert.False(currency.IsActive);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    public void Reconstitute_InvalidId_Throws(long currencyId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Currency.Reconstitute(
                currencyId, "USD", "840", "US Dollar", 2,
                true, true, CreatedAt, UpdatedAt));
    }

    [Theory]
    [InlineData("usd")]
    [InlineData("US")]
    [InlineData("U1D")]
    public void Reconstitute_InvalidCurrencyCode_Throws(string code)
    {
        Assert.Throws<ArgumentException>(() =>
            Currency.Reconstitute(
                1L, code, "840", "US Dollar", 2,
                true, true, CreatedAt, UpdatedAt));
    }

    [Theory]
    [InlineData("84")]
    [InlineData("84A")]
    [InlineData("8400")]
    public void Reconstitute_InvalidNumericCode_Throws(string code)
    {
        Assert.Throws<ArgumentException>(() =>
            Currency.Reconstitute(
                1L, "USD", code, "US Dollar", 2,
                true, true, CreatedAt, UpdatedAt));
    }

    [Fact]
    public void Reconstitute_InvalidPrecision_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Currency.Reconstitute(
                1L, "USD", "840", "US Dollar", -1,
                true, true, CreatedAt, UpdatedAt));
    }

    [Fact]
    public void Reconstitute_UpdatedBeforeCreated_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Currency.Reconstitute(
                1L, "USD", "840", "US Dollar", 2,
                true, true, UpdatedAt, CreatedAt));
    }

    [Fact]
    public void Reconstitute_NonUtcTimestamp_NormalizesToUtc()
    {
        DateTimeOffset localCreatedAt =
            new(2026, 1, 1, 8, 0, 0, TimeSpan.FromHours(8));

        Currency currency = Currency.Reconstitute(
            1L, "USD", "840", "US Dollar", 2,
            true, true, localCreatedAt, UpdatedAt);

        Assert.Equal(TimeSpan.Zero, currency.CreatedAt.Offset);
        Assert.Equal(CreatedAt, currency.CreatedAt);
    }

    private static Currency CreateValidCurrency()
    {
        return Currency.Reconstitute(
            1L, "USD", "840", "US Dollar", 2,
            true, true, CreatedAt, UpdatedAt);
    }
}

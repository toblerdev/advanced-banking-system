using System.Globalization;
using ABS.Domain.ValueObjects;
using System.Text.Json;
using ABS.Application.Models;
using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.UnitTests.TestData;

namespace ABS.UnitTests;

public sealed class PreviewInquiryContractTests
{
    [Fact]
    public void Customer_ExposesOnlyInquiryFields()
    {
        var now = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
        var customer = Customer.ReconstituteIndividual(
            42, "DEMO0001", CustomerTypeConstants.IndividualId,
            CustomerStatusConstants.ActiveId, "Demo", "Private", "One",
            new DateOnly(1990, 1, 1), new DateOnly(2026, 12, 1), now, now, now);

        var json = JsonSerializer.SerializeToElement(
            CustomerInquiryResult.FromDomain(customer), JsonSerializerOptions.Web);

        Assert.Equal(4, json.EnumerateObject().Count());
        Assert.Equal(42L, json.GetProperty("customerId").GetInt64());
        Assert.Equal("DEMO0001", json.GetProperty("customerNumber").GetString());
        Assert.Equal("Demo One", json.GetProperty("displayName").GetString());
        Assert.Equal(CustomerStatusConstants.ActiveId,
            json.GetProperty("customerStatusId").GetInt64());
    }

    [Theory]
    [InlineData(AccountTypeConstants.CheckingId, "Checking", "BASIC_CHECKING")]
    [InlineData(AccountTypeConstants.SavingsId, "Savings", "BASIC_SAVINGS")]
    public void Account_PreservesIdentifiersClassificationAndMoney(
        long typeId, string type, string product)
    {
        var account = BankAccountTestData.RestoreAccount(
            accountId: 3000000000L,
            product: BankAccountTestData.CreateProduct(typeId),
            balance: 123.45m);

        var json = JsonSerializer.SerializeToElement(
            AccountInquiryResult.FromDomain(account), JsonSerializerOptions.Web);

        Assert.Equal(7, json.EnumerateObject().Count());
        Assert.Equal(3000000000L, json.GetProperty("accountId").GetInt64());
        Assert.Equal("0000010001", json.GetProperty("accountNumber").GetString());
        Assert.Equal(product, json.GetProperty("productCode").GetString());
        Assert.Equal(type, json.GetProperty("accountType").GetString());
        Assert.Equal("OP", json.GetProperty("accountStatusCode").GetString());
        Assert.Equal("123.45", json.GetProperty("currentBalance").GetString());
        Assert.Equal("USD", json.GetProperty("currencyCode").GetString());
    }

    [Fact]
    public void Customer_RejectsUnassignedIdentity()
    {
        var customer = Customer.CreateIndividual(
            "DEMO0001", "Demo", null, "One", new DateOnly(1990, 1, 1),
            new DateOnly(2026, 12, 1), BankAccountTestData.AccountCreatedAt);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => CustomerInquiryResult.FromDomain(customer));
    }

    [Fact]
    public void Account_RejectsUnassignedIdentity()
    {
        var account = BankAccount.Create(
            BankAccountTestData.DefaultAccountNumber,
            BankAccountTestData.CreateProduct(), BankAccountTestData.AccountCreatedAt);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => AccountInquiryResult.FromDomain(account));
    }

    [Theory]
    [InlineData("0", "0.00")]
    [InlineData("2500", "2500.00")]
    [InlineData("999999999999999.99", "999999999999999.99")]
    public void Account_WritesExactUsdStringRegardlessOfCulture(
        string amount, string expected)
    {
        var account = BankAccountTestData.RestoreAccount(
            balance: decimal.Parse(amount, CultureInfo.InvariantCulture));
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            var json = JsonSerializer.SerializeToElement(
                AccountInquiryResult.FromDomain(account), JsonSerializerOptions.Web);

            var balance = json.GetProperty("currentBalance");
            Assert.Equal(JsonValueKind.String, balance.ValueKind);
            Assert.Equal(expected, balance.GetString());
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Theory]
    [InlineData("JPY", "100")]
    [InlineData("KWD", "100.000")]
    public void MoneyFormatter_UsesCurrencyMinorUnits(string code, string expected)
    {
        var currency = Currency.Resolve(code, BankAccountTestData.AccountCreatedAt);
        Assert.Equal(expected, MoneyFormatter.Format(Money.Create(100m, currency)));
    }
}

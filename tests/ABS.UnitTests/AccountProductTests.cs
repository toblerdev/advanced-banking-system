using ABS.Domain.Constants;
using ABS.Domain.Entities;
using Xunit;

namespace ABS.UnitTests;

public class AccountProductTests
{
    private static readonly DateTimeOffset TestTimestamp =
        new(2026, 12, 10, 10, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(AccountTypeConstants.CheckingId)]
    [InlineData(AccountTypeConstants.SavingsId)]
    public void Create_WithSupportedAccountType_CreatesProduct(
        long accountTypeId)
    {
        var product = AccountProduct.Create(
            accountTypeId,
            "BASIC",
            "Basic account product",
            "USD",
            TestTimestamp);

        Assert.Equal(accountTypeId, product.AccountTypeId);
        Assert.Equal("BASIC", product.ProductCode);
        Assert.Equal("Basic account product", product.Description);
        Assert.Equal("USD", product.CurrencyCode);
    }

    [Fact]
    public void Create_NewProduct_HasUnassignedIdentifier()
    {
        var product = CreateValidProduct();

        Assert.Equal(0L, product.AccountProductId);
    }

    [Theory]
    [InlineData("basic-ck", "BASIC-CK")]
    [InlineData("  premium-ck  ", "PREMIUM-CK")]
    [InlineData("student_ck", "STUDENT_CK")]
    [InlineData("checking123", "CHECKING123")]
    public void Create_WithValidProductCode_NormalizesCode(
        string input,
        string expected)
    {
        var product = AccountProduct.Create(
            AccountTypeConstants.CheckingId,
            input,
            "Checking product",
            "USD",
            TestTimestamp);

        Assert.Equal(expected, product.ProductCode);
    }

    [Fact]
    public void Create_WithMaximumLengthProductCode_AcceptsCode()
    {
        string code = new('A', 20);

        var product = AccountProduct.Create(
            AccountTypeConstants.CheckingId,
            code,
            "Checking product",
            "USD",
            TestTimestamp);

        Assert.Equal(code, product.ProductCode);
        Assert.Equal(20, product.ProductCode.Length);
    }

    [Fact]
    public void Create_WithDescriptionWhitespace_TrimsDescription()
    {
        var product = AccountProduct.Create(
            AccountTypeConstants.CheckingId,
            "BASIC-CK",
            "  Basic checking product  ",
            "USD",
            TestTimestamp);

        Assert.Equal("Basic checking product", product.Description);
    }

    [Fact]
    public void Create_WithMaximumLengthDescription_AcceptsDescription()
    {
        string description = new('A', 255);

        var product = AccountProduct.Create(
            AccountTypeConstants.CheckingId,
            "BASIC-CK",
            description,
            "USD",
            TestTimestamp);

        Assert.Equal(description, product.Description);
    }

    [Fact]
    public void Create_WithoutConfigurationOverrides_PreservesNulls()
    {
        var product = CreateValidProduct();

        Assert.Null(product.MaxJointOwners);
        Assert.Null(product.MaxCoBorrowers);
        Assert.Null(product.DormancyEnabled);
        Assert.Null(product.DormancyThresholdDays);
        Assert.Null(product.AllowDormantDeposits);
        Assert.Null(product.RequireDormancyReactivation);
    }

    [Fact]
    public void Create_WithZeroOwnershipOverrides_PreservesZero()
    {
        var product = AccountProduct.Create(
            AccountTypeConstants.CheckingId,
            "BASIC-CK",
            "Basic checking product",
            "USD",
            TestTimestamp,
            maxJointOwners: 0,
            maxCoBorrowers: 0);

        Assert.Equal(0, product.MaxJointOwners);
        Assert.Equal(0, product.MaxCoBorrowers);
    }

    [Fact]
    public void Create_WithFalseBooleanOverrides_PreservesFalse()
    {
        var product = AccountProduct.Create(
            AccountTypeConstants.CheckingId,
            "BASIC-CK",
            "Basic checking product",
            "USD",
            TestTimestamp,
            dormancyEnabled: false,
            allowDormantDeposits: false,
            requireDormancyReactivation: false);

        Assert.Equal(false, product.DormancyEnabled);
        Assert.Equal(false, product.AllowDormantDeposits);
        Assert.Equal(false, product.RequireDormancyReactivation);
    }

    [Fact]
    public void Create_WithExplicitConfigurationOverrides_PreservesValues()
    {
        var product = AccountProduct.Create(
            AccountTypeConstants.SavingsId,
            "PREMIUM-SV",
            "Premium savings product",
            "USD",
            TestTimestamp,
            maxJointOwners: 5,
            maxCoBorrowers: 2,
            dormancyEnabled: true,
            dormancyThresholdDays: 180,
            allowDormantDeposits: true,
            requireDormancyReactivation: true);

        Assert.Equal(5, product.MaxJointOwners);
        Assert.Equal(2, product.MaxCoBorrowers);
        Assert.Equal(true, product.DormancyEnabled);
        Assert.Equal(180, product.DormancyThresholdDays);
        Assert.Equal(true, product.AllowDormantDeposits);
        Assert.Equal(true, product.RequireDormancyReactivation);
    }

    [Fact]
    public void Create_WithMinimumDormancyThreshold_AcceptsOneDay()
    {
        var product = AccountProduct.Create(
            AccountTypeConstants.CheckingId,
            "BASIC-CK",
            "Basic checking product",
            "USD",
            TestTimestamp,
            dormancyThresholdDays: 1);

        Assert.Equal(1, product.DormancyThresholdDays);
    }

    [Fact]
    public void Create_WithMonetaryRequirements_PreservesValues()
    {
        var product = AccountProduct.Create(
            AccountTypeConstants.SavingsId,
            "PREMIUM-SV",
            "Premium savings product",
            "USD",
            TestTimestamp,
            minimumOpeningDeposit: 100.50m,
            minimumBalance: 500.25m);

        Assert.Equal(100.50m, product.MinimumOpeningDeposit);
        Assert.Equal(500.25m, product.MinimumBalance);
    }

    [Fact]
    public void Create_WithDefaultPolicies_InitializesExpectedValues()
    {
        var product = CreateValidProduct();

        Assert.Equal(0.00m, product.MinimumOpeningDeposit);
        Assert.Equal(0.00m, product.MinimumBalance);
        Assert.False(product.AllowOverdraft);
        Assert.True(product.AllowIndividualCustomers);
        Assert.False(product.AllowOrganizationCustomers);
        Assert.True(product.IsAssignable);
    }

    [Fact]
    public void Create_WithNonAssignableProduct_PreservesAssignability()
    {
        var product = AccountProduct.Create(
            AccountTypeConstants.CheckingId,
            "LEGACY-CK",
            "Legacy checking product",
            "USD",
            TestTimestamp,
            isAssignable: false);

        Assert.False(product.IsAssignable);
    }

    [Fact]
    public void Create_WithIndividualEligibilityDisabled_PreservesValue()
    {
        var product = AccountProduct.Create(
            AccountTypeConstants.CheckingId,
            "INACTIVE-CK",
            "Inactive checking product",
            "USD",
            TestTimestamp,
            allowIndividualCustomers: false,
            isAssignable: false);

        Assert.False(product.AllowIndividualCustomers);
    }

    [Fact]
    public void Create_WithTimestamp_InitializesLifecycleDates()
    {
        var product = CreateValidProduct();

        Assert.Equal(TestTimestamp, product.EffectiveFrom);
        Assert.Equal(TestTimestamp, product.CreatedAt);
        Assert.Equal(TestTimestamp, product.UpdatedAt);
    }

    [Fact]
    public void Create_WithNonUtcTimestamp_NormalizesAllDatesToUtc()
    {
        var timestamp = new DateTimeOffset(
            2026, 12, 10, 18, 0, 0,
            TimeSpan.FromHours(8));

        var product = AccountProduct.Create(
            AccountTypeConstants.CheckingId,
            "BASIC-CK",
            "Basic checking product",
            "USD",
            timestamp);

        Assert.Equal(TestTimestamp, product.EffectiveFrom);
        Assert.Equal(TestTimestamp, product.CreatedAt);
        Assert.Equal(TestTimestamp, product.UpdatedAt);

        Assert.Equal(TimeSpan.Zero, product.EffectiveFrom.Offset);
        Assert.Equal(TimeSpan.Zero, product.CreatedAt.Offset);
        Assert.Equal(TimeSpan.Zero, product.UpdatedAt.Offset);
    }

    private static AccountProduct CreateValidProduct()
    {
        return AccountProduct.Create(
            AccountTypeConstants.CheckingId,
            "BASIC-CK",
            "Basic checking product",
            "USD",
            TestTimestamp);
    }
}

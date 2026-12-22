using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Infrastructure.Persistence.Mappers;
using ABS.Infrastructure.Persistence.Models.Account;
using ABS.Infrastructure.Persistence.Models.Configuration;
using Xunit;

namespace ABS.UnitTests;

public sealed class AccountProductMapperTests
{
    private static readonly DateTimeOffset Timestamp =
        new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    private static CurrencyRecord CreateCurrencyRecord()
    {
        return new CurrencyRecord
        {
            CurrencyId = CurrencyConstants.UsdId,
            CurrencyCode = CurrencyConstants.UsdCode,
            CurrencyNumericCode = CurrencyConstants.UsdNumericCode,
            CurrencyName = CurrencyConstants.UsdName,
            MinorUnitDigits = 2,
            IsSupported = true,
            IsActive = true,
            CreatedAt = Timestamp,
            UpdatedAt = Timestamp
        };
    }

    private static AccountProductRecord CreateProductRecord()
    {
        return new AccountProductRecord
        {
            AccountProductId = 101,
            AccountTypeId = AccountTypeConstants.CheckingId,
            ProductCode = "CHECKING_STD        ",
            Description = "Standard Checking",
            CurrencyId = CurrencyConstants.UsdId,
            Currency = CreateCurrencyRecord(),
            MaxJointOwners = null,
            MaxCoBorrowers = 0,
            DormancyEnabled = null,
            DormancyThresholdDays = null,
            AllowDormantDeposits = null,
            RequireDormancyReactivation = null,
            MinimumOpeningDeposit = 25.00m,
            MinimumBalance = 10.00m,
            AllowOverdraft = false,
            AllowIndividualCustomers = true,
            AllowOrganizationCustomers = false,
            IsAssignable = true,
            EffectiveFrom = Timestamp,
            CreatedAt = Timestamp,
            UpdatedAt = Timestamp
        };
    }

    [Fact]
    public void ToDomain_ReconstructsProductAndTrimsFixedWidthCode()
    {
        AccountProduct product =
            AccountProductMapper.ToDomain(CreateProductRecord());

        Assert.Equal(101, product.AccountProductId);
        Assert.Equal("CHECKING_STD", product.ProductCode);
        Assert.Equal("Standard Checking", product.Description);
        Assert.Equal(25.00m, product.MinimumOpeningDeposit);
        Assert.Equal(10.00m, product.MinimumBalance);
    }

    [Fact]
    public void ToDomain_PreservesAuthoritativeCurrencyMetadata()
    {
        var record = CreateProductRecord();
        record.Currency!.CurrencyName = "US Dollar - Bank Reference";

        AccountProduct product = AccountProductMapper.ToDomain(record);

        Assert.Equal(record.CurrencyId, product.CurrencyId);
        Assert.Equal("US Dollar - Bank Reference", product.Currency.CurrencyName);
        Assert.Equal(record.Currency.CreatedAt, product.Currency.CreatedAt);
    }

    [Fact]
    public void ToDomain_PreservesNullableOverrides()
    {
        AccountProduct product =
            AccountProductMapper.ToDomain(CreateProductRecord());

        Assert.Null(product.MaxJointOwners);
        Assert.Equal(0, product.MaxCoBorrowers);
        Assert.Null(product.DormancyEnabled);
        Assert.Null(product.DormancyThresholdDays);
        Assert.Null(product.AllowDormantDeposits);
        Assert.Null(product.RequireDormancyReactivation);
    }

    [Fact]
    public void ToDomain_RejectsMissingCurrencyReference()
    {
        var record = CreateProductRecord();
        record.Currency = null;

        Assert.Throws<InvalidOperationException>(
            () => AccountProductMapper.ToDomain(record));
    }

    [Fact]
    public void ToDomain_RejectsCurrencyIdentityMismatch()
    {
        var record = CreateProductRecord();
        record.CurrencyId = 999;

        Assert.Throws<InvalidOperationException>(
            () => AccountProductMapper.ToDomain(record));
    }

    [Fact]
    public void ToDomain_RejectsInvalidMonetaryPrecision()
    {
        var record = CreateProductRecord();
        record.MinimumOpeningDeposit = 25.001m;

        Assert.Throws<ArgumentException>(
            () => AccountProductMapper.ToDomain(record));
    }

    [Fact]
    public void ToDomain_RejectsInvalidTimestampOrder()
    {
        var record = CreateProductRecord();
        record.UpdatedAt = Timestamp.AddMinutes(-1);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => AccountProductMapper.ToDomain(record));
    }

    [Fact]
    public void ToRecord_PreservesValuesWithoutCreatingCurrencyNavigation()
    {
        AccountProduct product =
            AccountProductMapper.ToDomain(CreateProductRecord());

        AccountProductRecord record =
            AccountProductMapper.ToRecord(product);

        Assert.Equal(product.AccountProductId, record.AccountProductId);
        Assert.Equal(product.ProductCode, record.ProductCode);
        Assert.Equal(product.CurrencyId, record.CurrencyId);
        Assert.Equal(product.MinimumOpeningDeposit, record.MinimumOpeningDeposit);
        Assert.Equal(product.MinimumBalance, record.MinimumBalance);
        Assert.Equal(product.CreatedAt, record.CreatedAt);
        Assert.Null(record.Currency);
    }
}

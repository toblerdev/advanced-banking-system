using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Infrastructure.Persistence.Mappers;
using ABS.Infrastructure.Persistence.Models.Configuration;
using Xunit;

namespace ABS.UnitTests;

public sealed class BankConfigurationMapperTests
{
    private static readonly DateTimeOffset Created =
        new(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset Effective =
        Created.AddDays(1);

    private static readonly DateTimeOffset Updated =
        Created.AddDays(2);

    private static CurrencyRecord CreateCurrencyRecord()
    {
        return new CurrencyRecord
        {
            CurrencyId = CurrencyConstants.UsdId,
            CurrencyCode = CurrencyConstants.UsdCode,
            CurrencyNumericCode = CurrencyConstants.UsdNumericCode,
            CurrencyName = CurrencyConstants.UsdName,
            MinorUnitDigits = CurrencyConstants.UsdMinorUnitDigits,
            IsSupported = true,
            IsActive = true,
            CreatedAt = Created,
            UpdatedAt = Updated
        };
    }

    private static BankConfigurationRecord CreateRecord()
    {
        return new BankConfigurationRecord
        {
            BankConfigurationId = BankConfigurationConstants.SingletonId,
            BaseCurrencyId = CurrencyConstants.UsdId,
            DefaultMaxJointOwners = 4,
            DefaultMaxCoBorrowers = 2,
            DefaultDormancyEnabled = true,
            DefaultDormancyThresholdDays = 180,
            DefaultAllowDormantDeposits = false,
            DefaultRequireDormancyReactivation = true,
            CreatedAt = Created,
            EffectiveFrom = Effective,
            UpdatedAt = Updated
        };
    }

    [Fact]
    public void ToDomain_PreservesSingletonAndCurrencyIdentity()
    {
        var result = BankConfigurationMapper.ToDomain(
            CreateRecord(), CreateCurrencyRecord());

        Assert.Equal(BankConfigurationConstants.SingletonId,
            result.BankConfigurationId);
        Assert.Equal(CurrencyConstants.UsdId, result.BaseCurrencyId);
        Assert.Equal(CurrencyConstants.UsdCode, result.BaseCurrencyCode);
    }

    [Fact]
    public void ToDomain_PreservesAllSettings()
    {
        var result = BankConfigurationMapper.ToDomain(
            CreateRecord(), CreateCurrencyRecord());

        Assert.Equal(4, result.DefaultMaxJointOwners);
        Assert.Equal(2, result.DefaultMaxCoBorrowers);
        Assert.True(result.DefaultDormancyEnabled);
        Assert.Equal(180, result.DefaultDormancyThresholdDays);
        Assert.False(result.DefaultAllowDormantDeposits);
        Assert.True(result.DefaultRequireDormancyReactivation);
    }

    [Fact]
    public void ToDomain_PreservesLifecycleTimestamps()
    {
        var result = BankConfigurationMapper.ToDomain(
            CreateRecord(), CreateCurrencyRecord());

        Assert.Equal(Created, result.CreatedAt);
        Assert.Equal(Effective, result.EffectiveFrom);
        Assert.Equal(Updated, result.UpdatedAt);
    }

    [Fact]
    public void ToDomain_EnablesOnlyPersistedUsd()
    {
        var result = BankConfigurationMapper.ToDomain(
            CreateRecord(), CreateCurrencyRecord());

        var enabled = Assert.Single(result.EnabledCurrencies);
        Assert.Same(result.BaseCurrency, enabled);
        Assert.True(result.IsCurrencyEnabled(result.BaseCurrency));
    }

    [Fact]
    public void RoundTrip_PreservesEveryScalarProperty()
    {
        var original = CreateRecord();

        var domain = BankConfigurationMapper.ToDomain(
            original, CreateCurrencyRecord());

        var result = BankConfigurationMapper.ToRecord(domain);

        Assert.Equal(original.BankConfigurationId, result.BankConfigurationId);
        Assert.Equal(original.BaseCurrencyId, result.BaseCurrencyId);
        Assert.Equal(original.DefaultMaxJointOwners,
            result.DefaultMaxJointOwners);
        Assert.Equal(original.DefaultMaxCoBorrowers,
            result.DefaultMaxCoBorrowers);
        Assert.Equal(original.DefaultDormancyEnabled,
            result.DefaultDormancyEnabled);
        Assert.Equal(original.DefaultDormancyThresholdDays,
            result.DefaultDormancyThresholdDays);
        Assert.Equal(original.DefaultAllowDormantDeposits,
            result.DefaultAllowDormantDeposits);
        Assert.Equal(original.DefaultRequireDormancyReactivation,
            result.DefaultRequireDormancyReactivation);
        Assert.Equal(original.EffectiveFrom, result.EffectiveFrom);
        Assert.Equal(original.CreatedAt, result.CreatedAt);
        Assert.Equal(original.UpdatedAt, result.UpdatedAt);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(-1)]
    public void ToDomain_RejectsInvalidSingletonIdentity(long id)
    {
        var record = CreateRecord();
        record.BankConfigurationId = id;

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            BankConfigurationMapper.ToDomain(
                record, CreateCurrencyRecord()));
    }

    [Fact]
    public void ToDomain_RejectsCurrencyForeignKeyMismatch()
    {
        var record = CreateRecord();
        record.BaseCurrencyId = 999;

        Assert.Throws<ArgumentException>(() =>
            BankConfigurationMapper.ToDomain(
                record, CreateCurrencyRecord()));
    }

    [Theory]
    [InlineData(2, "USD", "840", 2)]
    [InlineData(1, "EUR", "840", 2)]
    [InlineData(1, "USD", "978", 2)]
    [InlineData(1, "USD", "840", 3)]
    public void ToDomain_RejectsInvalidUsdDefinition(
        long id, string code, string numericCode, int minorDigits)
    {
        var record = CreateRecord();
        var currency = CreateCurrencyRecord();

        record.BaseCurrencyId = id;
        currency.CurrencyId = id;
        currency.CurrencyCode = code;
        currency.CurrencyNumericCode = numericCode;
        currency.MinorUnitDigits = minorDigits;

        Assert.Throws<ArgumentException>(() =>
            BankConfigurationMapper.ToDomain(record, currency));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void ToDomain_RejectsUnsupportedOrInactiveUsd(
        bool supported, bool active)
    {
        var currency = CreateCurrencyRecord();
        currency.IsSupported = supported;
        currency.IsActive = active;

        Assert.Throws<ArgumentException>(() =>
            BankConfigurationMapper.ToDomain(CreateRecord(), currency));
    }

    [Theory]
    [InlineData(-1, 2, 180)]
    [InlineData(4, -1, 180)]
    [InlineData(4, 2, 0)]
    public void ToDomain_RejectsInvalidConfigurationValues(
        int jointOwners, int coBorrowers, int threshold)
    {
        var record = CreateRecord();
        record.DefaultMaxJointOwners = jointOwners;
        record.DefaultMaxCoBorrowers = coBorrowers;
        record.DefaultDormancyThresholdDays = threshold;

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            BankConfigurationMapper.ToDomain(
                record, CreateCurrencyRecord()));
    }

    [Fact]
    public void ToDomain_RejectsEffectiveBeforeCreated()
    {
        var record = CreateRecord();
        record.EffectiveFrom = Created.AddSeconds(-1);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            BankConfigurationMapper.ToDomain(
                record, CreateCurrencyRecord()));
    }

    [Fact]
    public void ToDomain_RejectsUpdatedBeforeEffective()
    {
        var record = CreateRecord();
        record.UpdatedAt = Effective.AddSeconds(-1);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            BankConfigurationMapper.ToDomain(
                record, CreateCurrencyRecord()));
    }

    [Fact]
    public void ToDomain_RejectsMissingTimestamp()
    {
        var record = CreateRecord();
        record.CreatedAt = default;

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            BankConfigurationMapper.ToDomain(
                record, CreateCurrencyRecord()));
    }

    [Fact]
    public void ToDomain_RejectsNullConfigurationRecord()
    {
        Assert.Throws<ArgumentNullException>(() =>
            BankConfigurationMapper.ToDomain(
                null!, CreateCurrencyRecord()));
    }

    [Fact]
    public void ToDomain_RejectsNullCurrencyRecord()
    {
        Assert.Throws<ArgumentNullException>(() =>
            BankConfigurationMapper.ToDomain(
                CreateRecord(), null!));
    }

    [Fact]
    public void ToRecord_RejectsNullConfiguration()
    {
        Assert.Throws<ArgumentNullException>(() =>
            BankConfigurationMapper.ToRecord(null!));
    }

    [Fact]
    public void ToRecord_PreservesCreatedDomainConfiguration()
    {
        var configuration = BankConfiguration.Create(Created);

        var record = BankConfigurationMapper.ToRecord(configuration);

        Assert.Equal(BankConfigurationConstants.SingletonId,
            record.BankConfigurationId);
        Assert.Equal(CurrencyConstants.UsdId, record.BaseCurrencyId);
        Assert.Equal(BankConfigurationConstants.InitialMaxJointOwners,
            record.DefaultMaxJointOwners);
        Assert.Equal(BankConfigurationConstants.InitialDormancyThresholdDays,
            record.DefaultDormancyThresholdDays);
    }
}

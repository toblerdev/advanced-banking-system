using ABS.Domain.Constants;
using ABS.Domain.Entities;
using Xunit;

namespace ABS.UnitTests;

public sealed class BankConfigurationTests
{
    private static readonly DateTimeOffset Timestamp =
        new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Constants_MatchApprovedInstallationValues()
    {
        Assert.Equal(1L, BankConfigurationConstants.SingletonId);
        Assert.Equal(3, BankConfigurationConstants.InitialMaxJointOwners);
        Assert.Equal(3, BankConfigurationConstants.InitialMaxCoBorrowers);
        Assert.True(BankConfigurationConstants.InitialDormancyEnabled);
        Assert.Equal(365, BankConfigurationConstants.InitialDormancyThresholdDays);
        Assert.False(BankConfigurationConstants.InitialAllowDormantDeposits);
        Assert.True(BankConfigurationConstants.InitialRequireDormancyReactivation);
    }

    [Fact]
    public void Create_InitializesStandardConfiguration()
    {
        BankConfiguration configuration =
            BankConfiguration.Create(Timestamp);

        Assert.Equal(1L, configuration.BankConfigurationId);

        AssertSettings(
            configuration,
            3, 3, true, 365, false, true);

        AssertCreationTimestamps(
            configuration,
            Timestamp);
    }

    [Fact]
    public void Create_PreservesAllExplicitConfigurationValues()
    {
        BankConfiguration configuration =
            BankConfiguration.Create(
                Timestamp,
                defaultMaxJointOwners: 5,
                defaultMaxCoBorrowers: 4,
                defaultDormancyEnabled: false,
                defaultDormancyThresholdDays: 180,
                defaultAllowDormantDeposits: true,
                defaultRequireDormancyReactivation: false);

        Assert.Equal(1L, configuration.BankConfigurationId);

        AssertSettings(
            configuration,
            5, 4, false, 180, true, false);

        AssertCreationTimestamps(
            configuration,
            Timestamp);
    }

    [Fact]
    public void Create_AllowsIndividualJointOwnerOverride()
    {
        BankConfiguration configuration =
            BankConfiguration.Create(
                Timestamp,
                defaultMaxJointOwners: 5);

        AssertSettings(
            configuration,
            5, 3, true, 365, false, true);
    }

    [Fact]
    public void Create_AllowsIndividualCoBorrowerOverride()
    {
        BankConfiguration configuration =
            BankConfiguration.Create(
                Timestamp,
                defaultMaxCoBorrowers: 6);

        AssertSettings(
            configuration,
            3, 6, true, 365, false, true);
    }

    [Fact]
    public void Create_AllowsIndividualDormancyEnabledOverride()
    {
        BankConfiguration configuration =
            BankConfiguration.Create(
                Timestamp,
                defaultDormancyEnabled: false);

        AssertSettings(
            configuration,
            3, 3, false, 365, false, true);
    }

    [Fact]
    public void Create_AllowsIndividualDormancyThresholdOverride()
    {
        BankConfiguration configuration =
            BankConfiguration.Create(
                Timestamp,
                defaultDormancyThresholdDays: 180);

        AssertSettings(
            configuration,
            3, 3, true, 180, false, true);
    }

    [Fact]
    public void Create_AllowsIndividualDormantDepositOverride()
    {
        BankConfiguration configuration =
            BankConfiguration.Create(
                Timestamp,
                defaultAllowDormantDeposits: true);

        AssertSettings(
            configuration,
            3, 3, true, 365, true, true);
    }

    [Fact]
    public void Create_AllowsIndividualReactivationOverride()
    {
        BankConfiguration configuration =
            BankConfiguration.Create(
                Timestamp,
                defaultRequireDormancyReactivation: false);

        AssertSettings(
            configuration,
            3, 3, true, 365, false, false);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    [InlineData(false, true, true)]
    [InlineData(true, false, false)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    [InlineData(true, true, true)]
    public void Create_PreservesIndependentBooleanSettings(
        bool dormancyEnabled,
        bool allowDormantDeposits,
        bool requireDormancyReactivation)
    {
        BankConfiguration configuration =
            BankConfiguration.Create(
                Timestamp,
                defaultDormancyEnabled: dormancyEnabled,
                defaultDormancyThresholdDays: 180,
                defaultAllowDormantDeposits: allowDormantDeposits,
                defaultRequireDormancyReactivation:
                    requireDormancyReactivation);

        AssertSettings(
            configuration,
            3,
            3,
            dormancyEnabled,
            180,
            allowDormantDeposits,
            requireDormancyReactivation);
    }

    [Fact]
    public void Create_PreservesZeroOwnershipLimits()
    {
        BankConfiguration configuration =
            BankConfiguration.Create(
                Timestamp,
                defaultMaxJointOwners: 0,
                defaultMaxCoBorrowers: 0,
                defaultDormancyThresholdDays: 1);

        AssertSettings(
            configuration,
            0, 0, true, 1, false, true);
    }

    [Fact]
    public void Create_AcceptsMaximumInt32ConfigurationValues()
    {
        BankConfiguration configuration =
            BankConfiguration.Create(
                Timestamp,
                defaultMaxJointOwners: int.MaxValue,
                defaultMaxCoBorrowers: int.MaxValue,
                defaultDormancyThresholdDays: int.MaxValue);

        AssertSettings(
            configuration,
            int.MaxValue,
            int.MaxValue,
            true,
            int.MaxValue,
            false,
            true);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(330)]
    [InlineData(-420)]
    public void Create_NormalizesAllTimestampsToUtc(
        int offsetMinutes)
    {
        DateTimeOffset suppliedTimestamp =
            Timestamp.ToOffset(
                TimeSpan.FromMinutes(offsetMinutes));

        BankConfiguration configuration =
            BankConfiguration.Create(suppliedTimestamp);

        AssertCreationTimestamps(
            configuration,
            Timestamp);
    }

    [Theory]
    [InlineData(1900)]
    [InlineData(2099)]
    public void Create_DoesNotDependOnCurrentSystemTime(
        int year)
    {
        DateTimeOffset suppliedTimestamp =
            new(year, 1, 1, 0, 0, 0, TimeSpan.Zero);

        BankConfiguration configuration =
            BankConfiguration.Create(suppliedTimestamp);

        AssertCreationTimestamps(
            configuration,
            suppliedTimestamp);
    }

    [Fact]
    public void Create_ProducesIndependentConfigurationSnapshots()
    {
        BankConfiguration first =
            BankConfiguration.Create(
                Timestamp,
                defaultMaxJointOwners: 2);

        BankConfiguration second =
            BankConfiguration.Create(
                Timestamp,
                defaultMaxJointOwners: 5);

        Assert.NotSame(first, second);

        Assert.Equal(1L, first.BankConfigurationId);
        Assert.Equal(1L, second.BankConfigurationId);

        Assert.Equal(2, first.DefaultMaxJointOwners);
        Assert.Equal(5, second.DefaultMaxJointOwners);
    }

    private static void AssertSettings(
        BankConfiguration configuration,
        int expectedMaxJointOwners,
        int expectedMaxCoBorrowers,
        bool expectedDormancyEnabled,
        int expectedDormancyThresholdDays,
        bool expectedAllowDormantDeposits,
        bool expectedRequireDormancyReactivation)
    {
        Assert.Equal(
            expectedMaxJointOwners,
            configuration.DefaultMaxJointOwners);

        Assert.Equal(
            expectedMaxCoBorrowers,
            configuration.DefaultMaxCoBorrowers);

        Assert.Equal(
            expectedDormancyEnabled,
            configuration.DefaultDormancyEnabled);

        Assert.Equal(
            expectedDormancyThresholdDays,
            configuration.DefaultDormancyThresholdDays);

        Assert.Equal(
            expectedAllowDormantDeposits,
            configuration.DefaultAllowDormantDeposits);

        Assert.Equal(
            expectedRequireDormancyReactivation,
            configuration.DefaultRequireDormancyReactivation);
    }

    private static void AssertCreationTimestamps(
        BankConfiguration configuration,
        DateTimeOffset expectedTimestamp)
    {
        Assert.Equal(expectedTimestamp, configuration.CreatedAt);
        Assert.Equal(expectedTimestamp, configuration.EffectiveFrom);
        Assert.Equal(expectedTimestamp, configuration.UpdatedAt);

        Assert.Equal(TimeSpan.Zero, configuration.CreatedAt.Offset);
        Assert.Equal(TimeSpan.Zero, configuration.EffectiveFrom.Offset);
        Assert.Equal(TimeSpan.Zero, configuration.UpdatedAt.Offset);
    }
}

public sealed class BankConfigurationCurrencyTests
{
    private static readonly DateTimeOffset CurrencyTimestamp =
        new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_InitializesUsdAsBaseCurrency()
    {
        var configuration =
            BankConfiguration.Create(CurrencyTimestamp);

        Assert.Equal(1L, configuration.BaseCurrencyId);
        Assert.Equal("USD", configuration.BaseCurrencyCode);
        Assert.Equal("840",
            configuration.BaseCurrency.CurrencyNumericCode);
        Assert.Equal(2,
            configuration.BaseCurrency.MinorUnitDigits);
        Assert.True(configuration.BaseCurrency.IsSupported);
        Assert.True(configuration.BaseCurrency.IsActive);
    }

    [Fact]
    public void Create_EnablesExactlyOneCurrency()
    {
        var configuration =
            BankConfiguration.Create(CurrencyTimestamp);

        Currency enabled =
            Assert.Single(configuration.EnabledCurrencies);

        Assert.True(
            configuration.BaseCurrency.HasSameDefinition(enabled));
    }

    [Fact]
    public void Create_BaseCurrencyIsEnabled()
    {
        var configuration =
            BankConfiguration.Create(CurrencyTimestamp);

        Assert.True(
            configuration.IsCurrencyEnabled(
                configuration.BaseCurrency));
    }

    [Theory]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void Create_DoesNotEnableUnsupportedCurrencies(
        string currencyCode)
    {
        var configuration =
            BankConfiguration.Create(CurrencyTimestamp);

        var currency =
            Currency.Resolve(currencyCode, CurrencyTimestamp);

        Assert.False(configuration.IsCurrencyEnabled(currency));
    }

    [Theory]
    [InlineData(-365)]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(365)]
    public void IsCurrencyEnabled_AcceptsEquivalentDefinitions(
        int dayOffset)
    {
        var configuration =
            BankConfiguration.Create(CurrencyTimestamp);

        var equivalentCurrency =
            Currency.CreateUsd(
                CurrencyTimestamp.AddDays(dayOffset));

        Assert.True(
            configuration.IsCurrencyEnabled(equivalentCurrency));
    }

    [Fact]
    public void IsCurrencyEnabled_RejectsNullCurrency()
    {
        var configuration =
            BankConfiguration.Create(CurrencyTimestamp);

        var exception =
            Assert.Throws<ArgumentNullException>(
                () => configuration.IsCurrencyEnabled(null!));

        Assert.Equal("currency", exception.ParamName);
    }

    [Fact]
    public void Reconstitute_PreservesExplicitBaseCurrency()
    {
        var usd = Currency.CreateUsd(
            CurrencyTimestamp.AddDays(-30));

        var configuration =
            Restore(usd, new[] { usd });

        Assert.Same(usd, configuration.BaseCurrency);
        Assert.Equal(1L, configuration.BaseCurrencyId);
        Assert.Equal("USD", configuration.BaseCurrencyCode);
        Assert.Equal(
            CurrencyTimestamp.AddDays(-30),
            configuration.BaseCurrency.CreatedAt);
    }

    [Fact]
    public void Reconstitute_AcceptsEquivalentEnabledDefinition()
    {
        var baseCurrency =
            Currency.CreateUsd(CurrencyTimestamp);

        var enabledCurrency =
            Currency.CreateUsd(
                CurrencyTimestamp.AddDays(-1));

        var configuration =
            Restore(baseCurrency, new[] { enabledCurrency });

        Assert.Same(baseCurrency, configuration.BaseCurrency);

        Assert.Same(
            enabledCurrency,
            Assert.Single(configuration.EnabledCurrencies));

        Assert.True(
            configuration.IsCurrencyEnabled(baseCurrency));
    }

    [Fact]
    public void Reconstitute_CreatesDefensiveArraySnapshot()
    {
        var usd = Currency.CreateUsd(CurrencyTimestamp);

        Currency[] source = { usd };

        var configuration = Restore(usd, source);

        source[0] =
            Currency.Resolve("EUR", CurrencyTimestamp);

        Assert.Same(
            usd,
            Assert.Single(configuration.EnabledCurrencies));

        Assert.True(configuration.IsCurrencyEnabled(usd));
    }

    [Fact]
    public void Reconstitute_CreatesDefensiveListSnapshot()
    {
        var usd = Currency.CreateUsd(CurrencyTimestamp);

        var source = new List<Currency> { usd };

        var configuration = Restore(usd, source);

        source.Clear();

        source.Add(
            Currency.Resolve("JPY", CurrencyTimestamp));

        Assert.Same(
            usd,
            Assert.Single(configuration.EnabledCurrencies));
    }

    [Fact]
    public void EnabledCurrencies_RejectsCollectionMutation()
    {
        var configuration =
            BankConfiguration.Create(CurrencyTimestamp);

        var collection =
            Assert.IsAssignableFrom<IList<Currency>>(
                configuration.EnabledCurrencies);

        var usd = configuration.BaseCurrency;

        Assert.True(collection.IsReadOnly);

        Assert.Throws<NotSupportedException>(
            () => collection.Add(usd));

        Assert.Throws<NotSupportedException>(
            () => collection.RemoveAt(0));

        Assert.Throws<NotSupportedException>(
            () => collection.Clear());

        Assert.Throws<NotSupportedException>(
            () => { collection[0] = usd; });

        Assert.Same(
            usd,
            Assert.Single(configuration.EnabledCurrencies));
    }

    [Fact]
    public void Create_ProducesIndependentCurrencyCollections()
    {
        var first =
            BankConfiguration.Create(CurrencyTimestamp);

        var second =
            BankConfiguration.Create(CurrencyTimestamp);

        Assert.NotSame(
            first.EnabledCurrencies,
            second.EnabledCurrencies);

        Assert.True(
            first.BaseCurrency.HasSameDefinition(
                second.BaseCurrency));
    }

    [Fact]
    public void Reconstitute_RejectsNullBaseCurrency()
    {
        var usd = Currency.CreateUsd(CurrencyTimestamp);

        var exception =
            Assert.Throws<ArgumentNullException>(
                () => Restore(null!, new[] { usd }));

        Assert.Equal("baseCurrency", exception.ParamName);
    }

    [Fact]
    public void Reconstitute_RejectsNullEnabledCollection()
    {
        var usd = Currency.CreateUsd(CurrencyTimestamp);

        var exception =
            Assert.Throws<ArgumentNullException>(
                () => Restore(usd, null!));

        Assert.Equal("enabledCurrencies", exception.ParamName);
    }

    [Fact]
    public void Reconstitute_RejectsEmptyEnabledCollection()
    {
        var usd = Currency.CreateUsd(CurrencyTimestamp);

        var exception =
            Assert.Throws<ArgumentException>(
                () => Restore(usd, Array.Empty<Currency>()));

        Assert.Equal("enabledCurrencies", exception.ParamName);
    }

    [Fact]
    public void Reconstitute_RejectsNullCurrencyEntry()
    {
        var usd = Currency.CreateUsd(CurrencyTimestamp);

        var exception =
            Assert.Throws<ArgumentException>(
                () => Restore(
                    usd,
                    new Currency[] { usd, null! }));

        Assert.Equal("enabledCurrencies", exception.ParamName);
    }

    [Theory]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void Reconstitute_RejectsUnsupportedBaseCurrency(
        string currencyCode)
    {
        var currency =
            Currency.Resolve(currencyCode, CurrencyTimestamp);

        var exception =
            Assert.Throws<ArgumentException>(
                () => Restore(currency, new[] { currency }));

        Assert.Equal("baseCurrency", exception.ParamName);
    }

    [Theory]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void Reconstitute_RejectsUnsupportedEnabledCurrency(
        string currencyCode)
    {
        var usd = Currency.CreateUsd(CurrencyTimestamp);

        var unsupported =
            Currency.Resolve(currencyCode, CurrencyTimestamp);

        var exception =
            Assert.Throws<ArgumentException>(
                () => Restore(
                    usd,
                    new[] { usd, unsupported }));

        Assert.Equal("enabledCurrencies", exception.ParamName);
    }

    [Fact]
    public void Reconstitute_RejectsDuplicateCurrencyReference()
    {
        var usd = Currency.CreateUsd(CurrencyTimestamp);

        var exception =
            Assert.Throws<ArgumentException>(
                () => Restore(usd, new[] { usd, usd }));

        Assert.Equal("enabledCurrencies", exception.ParamName);
    }

    [Fact]
    public void Reconstitute_RejectsDuplicateCurrencyDefinition()
    {
        var usd = Currency.CreateUsd(CurrencyTimestamp);

        var duplicate =
            Currency.CreateUsd(
                CurrencyTimestamp.AddDays(1));

        var exception =
            Assert.Throws<ArgumentException>(
                () => Restore(
                    usd,
                    new[] { usd, duplicate }));

        Assert.Equal("enabledCurrencies", exception.ParamName);
    }

    [Fact]
    public void Reconstitute_PreservesExistingConfigurationSettings()
    {
        var usd = Currency.CreateUsd(CurrencyTimestamp);

        var configuration =
            Restore(usd, new[] { usd });

        Assert.Equal(1L, configuration.BankConfigurationId);
        Assert.Equal(4, configuration.DefaultMaxJointOwners);
        Assert.Equal(2, configuration.DefaultMaxCoBorrowers);
        Assert.True(configuration.DefaultDormancyEnabled);
        Assert.Equal(
            180,
            configuration.DefaultDormancyThresholdDays);
        Assert.True(configuration.DefaultAllowDormantDeposits);
        Assert.False(
            configuration.DefaultRequireDormancyReactivation);
    }

    [Fact]
    public void Reconstitute_PreservesConfigurationChronology()
    {
        var usd = Currency.CreateUsd(CurrencyTimestamp);

        var configuration =
            Restore(usd, new[] { usd });

        Assert.Equal(
            CurrencyTimestamp,
            configuration.CreatedAt);

        Assert.Equal(
            CurrencyTimestamp.AddDays(1),
            configuration.EffectiveFrom);

        Assert.Equal(
            CurrencyTimestamp.AddDays(2),
            configuration.UpdatedAt);
    }

    [Fact]
    public void Reconstitute_FailedValidationDoesNotModifyInput()
    {
        var usd = Currency.CreateUsd(CurrencyTimestamp);

        var unsupported =
            Currency.Resolve("EUR", CurrencyTimestamp);

        var source = new List<Currency>
        {
            usd,
            unsupported
        };

        Assert.Throws<ArgumentException>(
            () => Restore(usd, source));

        Assert.Equal(2, source.Count);
        Assert.Same(usd, source[0]);
        Assert.Same(unsupported, source[1]);
    }

    [Fact]
    public void Reconstitute_CanRecoverAfterInvalidConfiguration()
    {
        var usd = Currency.CreateUsd(CurrencyTimestamp);

        Assert.Throws<ArgumentException>(
            () => Restore(usd, Array.Empty<Currency>()));

        var configuration =
            Restore(usd, new[] { usd });

        Assert.True(configuration.IsCurrencyEnabled(usd));

        Assert.Single(configuration.EnabledCurrencies);
    }

    private static BankConfiguration Restore(
        Currency baseCurrency,
        IReadOnlyList<Currency> enabledCurrencies)
    {
        return BankConfiguration.Reconstitute(
            bankConfigurationId: 1L,
            defaultMaxJointOwners: 4,
            defaultMaxCoBorrowers: 2,
            defaultDormancyEnabled: true,
            defaultDormancyThresholdDays: 180,
            defaultAllowDormantDeposits: true,
            defaultRequireDormancyReactivation: false,
            effectiveFrom: CurrencyTimestamp.AddDays(1),
            createdAt: CurrencyTimestamp,
            updatedAt: CurrencyTimestamp.AddDays(2),
            baseCurrency: baseCurrency,
            enabledCurrencies: enabledCurrencies);
    }
}

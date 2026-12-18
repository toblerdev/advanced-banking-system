using ABS.Domain.Entities;
using Xunit;

namespace ABS.UnitTests;

public sealed class BankConfigurationReconstitutionTests
{
    private static readonly DateTimeOffset CreatedAt =
        new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset EffectiveFrom =
        new(2026, 3, 1, 10, 0, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset UpdatedAt =
        new(2026, 3, 5, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Reconstitute_RestoresStandardPersistedConfiguration()
    {
        BankConfiguration configuration =
            RestoreConfiguration();

        Assert.Equal(1L, configuration.BankConfigurationId);

        AssertSettings(
            configuration,
            3, 3, true, 365, false, true);

        AssertTimestamps(
            configuration,
            EffectiveFrom,
            CreatedAt,
            UpdatedAt);
    }

    [Fact]
    public void Reconstitute_PreservesNonDefaultPersistedValues()
    {
        BankConfiguration configuration =
            RestoreConfiguration(
                defaultMaxJointOwners: 5,
                defaultMaxCoBorrowers: 7,
                defaultDormancyEnabled: false,
                defaultDormancyThresholdDays: 180,
                defaultAllowDormantDeposits: true,
                defaultRequireDormancyReactivation: false);

        Assert.Equal(1L, configuration.BankConfigurationId);

        AssertSettings(
            configuration,
            5, 7, false, 180, true, false);

        AssertTimestamps(
            configuration,
            EffectiveFrom,
            CreatedAt,
            UpdatedAt);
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
    public void Reconstitute_PreservesIndependentBooleanSettings(
        bool dormancyEnabled,
        bool allowDormantDeposits,
        bool requireDormancyReactivation)
    {
        BankConfiguration configuration =
            RestoreConfiguration(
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
    public void Reconstitute_PreservesZeroOwnershipLimits()
    {
        BankConfiguration configuration =
            RestoreConfiguration(
                defaultMaxJointOwners: 0,
                defaultMaxCoBorrowers: 0,
                defaultDormancyThresholdDays: 1);

        AssertSettings(
            configuration,
            0, 0, true, 1, false, true);
    }

    [Fact]
    public void Reconstitute_PreservesMaximumInt32Values()
    {
        BankConfiguration configuration =
            RestoreConfiguration(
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
    [InlineData(0, 0)]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(1, 1)]
    public void Reconstitute_AcceptsValidChronologicalRelationships(
        int effectiveDelayDays,
        int updatedDelayDays)
    {
        DateTimeOffset effectiveFrom =
            CreatedAt.AddDays(effectiveDelayDays);

        DateTimeOffset updatedAt =
            effectiveFrom.AddDays(updatedDelayDays);

        BankConfiguration configuration =
            RestoreConfiguration(
                effectiveFrom: effectiveFrom,
                createdAt: CreatedAt,
                updatedAt: updatedAt);

        AssertTimestamps(
            configuration,
            effectiveFrom,
            CreatedAt,
            updatedAt);
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(330, -420, 480)]
    [InlineData(-420, 330, -300)]
    public void Reconstitute_NormalizesEachTimestampToUtc(
        int effectiveOffsetMinutes,
        int createdOffsetMinutes,
        int updatedOffsetMinutes)
    {
        BankConfiguration configuration =
            RestoreConfiguration(
                effectiveFrom: EffectiveFrom.ToOffset(
                    TimeSpan.FromMinutes(effectiveOffsetMinutes)),
                createdAt: CreatedAt.ToOffset(
                    TimeSpan.FromMinutes(createdOffsetMinutes)),
                updatedAt: UpdatedAt.ToOffset(
                    TimeSpan.FromMinutes(updatedOffsetMinutes)));

        AssertTimestamps(
            configuration,
            EffectiveFrom,
            CreatedAt,
            UpdatedAt);
    }

    [Theory]
    [InlineData(1900)]
    [InlineData(2099)]
    public void Reconstitute_DoesNotDependOnCurrentSystemTime(
        int year)
    {
        DateTimeOffset createdAt =
            new(year, 1, 1, 0, 0, 0, TimeSpan.Zero);

        DateTimeOffset effectiveFrom =
            createdAt.AddDays(1);

        DateTimeOffset updatedAt =
            effectiveFrom.AddDays(1);

        BankConfiguration configuration =
            RestoreConfiguration(
                effectiveFrom: effectiveFrom,
                createdAt: createdAt,
                updatedAt: updatedAt);

        AssertTimestamps(
            configuration,
            effectiveFrom,
            createdAt,
            updatedAt);
    }

    [Fact]
    public void Reconstitute_RestoresPreviouslyCreatedConfiguration()
    {
        BankConfiguration original =
            BankConfiguration.Create(
                CreatedAt,
                defaultMaxJointOwners: 4,
                defaultMaxCoBorrowers: 2,
                defaultDormancyEnabled: false,
                defaultDormancyThresholdDays: 90,
                defaultAllowDormantDeposits: true,
                defaultRequireDormancyReactivation: false);

        BankConfiguration restored =
            BankConfiguration.Reconstitute(
                bankConfigurationId: original.BankConfigurationId,
                defaultMaxJointOwners: original.DefaultMaxJointOwners,
                defaultMaxCoBorrowers: original.DefaultMaxCoBorrowers,
                defaultDormancyEnabled: original.DefaultDormancyEnabled,
                defaultDormancyThresholdDays:
                    original.DefaultDormancyThresholdDays,
                defaultAllowDormantDeposits:
                    original.DefaultAllowDormantDeposits,
                defaultRequireDormancyReactivation:
                    original.DefaultRequireDormancyReactivation,
                effectiveFrom: original.EffectiveFrom,
                createdAt: original.CreatedAt,
                updatedAt: original.UpdatedAt,
                baseCurrency: original.BaseCurrency,
                enabledCurrencies: original.EnabledCurrencies);

        Assert.NotSame(original, restored);

        Assert.Equal(
            original.BankConfigurationId,
            restored.BankConfigurationId);

        AssertSettings(
            restored,
            original.DefaultMaxJointOwners,
            original.DefaultMaxCoBorrowers,
            original.DefaultDormancyEnabled,
            original.DefaultDormancyThresholdDays,
            original.DefaultAllowDormantDeposits,
            original.DefaultRequireDormancyReactivation);

        AssertTimestamps(
            restored,
            original.EffectiveFrom,
            original.CreatedAt,
            original.UpdatedAt);
    }

    [Fact]
    public void Reconstitute_ProducesIndependentInstances()
    {
        BankConfiguration first =
            RestoreConfiguration();

        BankConfiguration second =
            RestoreConfiguration();

        Assert.NotSame(first, second);

        Assert.Equal(
            first.BankConfigurationId,
            second.BankConfigurationId);

        AssertSettings(
            second,
            first.DefaultMaxJointOwners,
            first.DefaultMaxCoBorrowers,
            first.DefaultDormancyEnabled,
            first.DefaultDormancyThresholdDays,
            first.DefaultAllowDormantDeposits,
            first.DefaultRequireDormancyReactivation);

        AssertTimestamps(
            second,
            first.EffectiveFrom,
            first.CreatedAt,
            first.UpdatedAt);
    }

    [Fact]
    public void Reconstitute_PreservesOriginalCreationAcrossSnapshots()
    {
        BankConfiguration original =
            RestoreConfiguration(
                defaultMaxJointOwners: 3,
                effectiveFrom: CreatedAt,
                createdAt: CreatedAt,
                updatedAt: CreatedAt);

        BankConfiguration subsequent =
            RestoreConfiguration(
                defaultMaxJointOwners: 2,
                effectiveFrom: EffectiveFrom,
                createdAt: CreatedAt,
                updatedAt: UpdatedAt);

        Assert.NotSame(original, subsequent);

        Assert.Equal(
            original.BankConfigurationId,
            subsequent.BankConfigurationId);

        Assert.Equal(
            original.CreatedAt,
            subsequent.CreatedAt);

        Assert.Equal(3, original.DefaultMaxJointOwners);
        Assert.Equal(2, subsequent.DefaultMaxJointOwners);

        AssertTimestamps(
            original,
            CreatedAt,
            CreatedAt,
            CreatedAt);

        AssertTimestamps(
            subsequent,
            EffectiveFrom,
            CreatedAt,
            UpdatedAt);
    }

    [Fact]
    public void Reconstitute_AcceptsMaximumTimestamp()
    {
        DateTimeOffset maximumTimestamp =
            DateTimeOffset.MaxValue;

        BankConfiguration configuration =
            RestoreConfiguration(
                effectiveFrom: maximumTimestamp,
                createdAt: maximumTimestamp,
                updatedAt: maximumTimestamp);

        AssertTimestamps(
            configuration,
            maximumTimestamp,
            maximumTimestamp,
            maximumTimestamp);
    }

    private static BankConfiguration RestoreConfiguration(
        long bankConfigurationId = 1L,
        int defaultMaxJointOwners = 3,
        int defaultMaxCoBorrowers = 3,
        bool defaultDormancyEnabled = true,
        int defaultDormancyThresholdDays = 365,
        bool defaultAllowDormantDeposits = false,
        bool defaultRequireDormancyReactivation = true,
        DateTimeOffset? effectiveFrom = null,
        DateTimeOffset? createdAt = null,
        DateTimeOffset? updatedAt = null)
    {
        return BankConfiguration.Reconstitute(
            bankConfigurationId: bankConfigurationId,
            defaultMaxJointOwners: defaultMaxJointOwners,
            defaultMaxCoBorrowers: defaultMaxCoBorrowers,
            defaultDormancyEnabled: defaultDormancyEnabled,
            defaultDormancyThresholdDays: defaultDormancyThresholdDays,
            defaultAllowDormantDeposits: defaultAllowDormantDeposits,
            defaultRequireDormancyReactivation:
                defaultRequireDormancyReactivation,
            effectiveFrom: effectiveFrom ?? EffectiveFrom,
            createdAt: createdAt ?? CreatedAt,
            updatedAt: updatedAt ?? UpdatedAt,
            baseCurrency: Currency.CreateUsd(CreatedAt),
            enabledCurrencies: new[] { Currency.CreateUsd(CreatedAt) });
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

    private static void AssertTimestamps(
        BankConfiguration configuration,
        DateTimeOffset expectedEffectiveFrom,
        DateTimeOffset expectedCreatedAt,
        DateTimeOffset expectedUpdatedAt)
    {
        Assert.Equal(
            expectedEffectiveFrom,
            configuration.EffectiveFrom);

        Assert.Equal(
            expectedCreatedAt,
            configuration.CreatedAt);

        Assert.Equal(
            expectedUpdatedAt,
            configuration.UpdatedAt);

        Assert.Equal(
            TimeSpan.Zero,
            configuration.EffectiveFrom.Offset);

        Assert.Equal(
            TimeSpan.Zero,
            configuration.CreatedAt.Offset);

        Assert.Equal(
            TimeSpan.Zero,
            configuration.UpdatedAt.Offset);
    }
}

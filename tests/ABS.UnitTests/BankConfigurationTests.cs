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

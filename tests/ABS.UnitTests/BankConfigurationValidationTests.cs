using ABS.Domain.Entities;
using Xunit;

namespace ABS.UnitTests;

public sealed class BankConfigurationValidationTests
{
    private static readonly DateTimeOffset Timestamp =
        new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void Create_RejectsNegativeJointOwnerLimit(
        int value)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => BankConfiguration.Create(
                Timestamp,
                defaultMaxJointOwners: value));

        Assert.Equal(
            "defaultMaxJointOwners",
            exception.ParamName);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void Create_RejectsNegativeCoBorrowerLimit(
        int value)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => BankConfiguration.Create(
                Timestamp,
                defaultMaxCoBorrowers: value));

        Assert.Equal(
            "defaultMaxCoBorrowers",
            exception.ParamName);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(-1, true)]
    [InlineData(int.MinValue, true)]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    [InlineData(int.MinValue, false)]
    public void Create_RejectsNonPositiveDormancyThreshold(
        int value,
        bool dormancyEnabled)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => BankConfiguration.Create(
                Timestamp,
                defaultDormancyEnabled: dormancyEnabled,
                defaultDormancyThresholdDays: value));

        Assert.Equal(
            "defaultDormancyThresholdDays",
            exception.ParamName);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void Reconstitute_RejectsNegativeJointOwnerLimit(
        int value)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => RestoreConfiguration(
                defaultMaxJointOwners: value));

        Assert.Equal(
            "defaultMaxJointOwners",
            exception.ParamName);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void Reconstitute_RejectsNegativeCoBorrowerLimit(
        int value)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => RestoreConfiguration(
                defaultMaxCoBorrowers: value));

        Assert.Equal(
            "defaultMaxCoBorrowers",
            exception.ParamName);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(-1, true)]
    [InlineData(int.MinValue, true)]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    [InlineData(int.MinValue, false)]
    public void Reconstitute_RejectsNonPositiveDormancyThreshold(
        int value,
        bool dormancyEnabled)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => RestoreConfiguration(
                defaultDormancyEnabled: dormancyEnabled,
                defaultDormancyThresholdDays: value));

        Assert.Equal(
            "defaultDormancyThresholdDays",
            exception.ParamName);
    }

    [Theory]
    [InlineData(long.MinValue)]
    [InlineData(-1L)]
    [InlineData(0L)]
    [InlineData(2L)]
    [InlineData(long.MaxValue)]
    public void Reconstitute_RejectsInvalidSingletonIdentity(
        long bankConfigurationId)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => RestoreConfiguration(
                bankConfigurationId: bankConfigurationId));

        Assert.Equal(
            "bankConfigurationId",
            exception.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(30)]
    [InlineData(840)]
    public void Create_RejectsTimestampRepresentingMinimumInstant(
        int offsetMinutes)
    {
        DateTimeOffset invalidTimestamp =
            DateTimeOffset.MinValue.ToOffset(
                TimeSpan.FromMinutes(offsetMinutes));

        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => BankConfiguration.Create(
                invalidTimestamp));

        Assert.Equal(
            "timestamp",
            exception.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(30)]
    [InlineData(840)]
    public void Reconstitute_RejectsInvalidEffectiveFrom(
        int offsetMinutes)
    {
        DateTimeOffset invalidTimestamp =
            DateTimeOffset.MinValue.ToOffset(
                TimeSpan.FromMinutes(offsetMinutes));

        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => RestoreConfiguration(
                effectiveFrom: invalidTimestamp));

        Assert.Equal(
            "effectiveFrom",
            exception.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(30)]
    [InlineData(840)]
    public void Reconstitute_RejectsInvalidCreatedAt(
        int offsetMinutes)
    {
        DateTimeOffset invalidTimestamp =
            DateTimeOffset.MinValue.ToOffset(
                TimeSpan.FromMinutes(offsetMinutes));

        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => RestoreConfiguration(
                createdAt: invalidTimestamp));

        Assert.Equal(
            "createdAt",
            exception.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(30)]
    [InlineData(840)]
    public void Reconstitute_RejectsInvalidUpdatedAt(
        int offsetMinutes)
    {
        DateTimeOffset invalidTimestamp =
            DateTimeOffset.MinValue.ToOffset(
                TimeSpan.FromMinutes(offsetMinutes));

        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => RestoreConfiguration(
                updatedAt: invalidTimestamp));

        Assert.Equal(
            "updatedAt",
            exception.ParamName);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(-420, 330)]
    [InlineData(330, -420)]
    public void Reconstitute_RejectsEffectiveFromBeforeCreatedAt(
        int createdOffsetMinutes,
        int effectiveOffsetMinutes)
    {
        DateTimeOffset createdAt =
            Timestamp.ToOffset(
                TimeSpan.FromMinutes(createdOffsetMinutes));

        DateTimeOffset effectiveFrom =
            Timestamp.AddTicks(-1).ToOffset(
                TimeSpan.FromMinutes(effectiveOffsetMinutes));

        DateTimeOffset updatedAt =
            Timestamp.AddDays(1);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => RestoreConfiguration(
                effectiveFrom: effectiveFrom,
                createdAt: createdAt,
                updatedAt: updatedAt));

        Assert.Equal(
            "effectiveFrom",
            exception.ParamName);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(-420, 330)]
    [InlineData(330, -420)]
    public void Reconstitute_RejectsUpdatedAtBeforeEffectiveFrom(
        int effectiveOffsetMinutes,
        int updatedOffsetMinutes)
    {
        DateTimeOffset createdAt =
            Timestamp.AddDays(-1);

        DateTimeOffset effectiveFrom =
            Timestamp.ToOffset(
                TimeSpan.FromMinutes(effectiveOffsetMinutes));

        DateTimeOffset updatedAt =
            Timestamp.AddTicks(-1).ToOffset(
                TimeSpan.FromMinutes(updatedOffsetMinutes));

        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => RestoreConfiguration(
                effectiveFrom: effectiveFrom,
                createdAt: createdAt,
                updatedAt: updatedAt));

        Assert.Equal(
            "updatedAt",
            exception.ParamName);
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
            effectiveFrom: effectiveFrom ?? Timestamp,
            createdAt: createdAt ?? Timestamp,
            updatedAt: updatedAt ?? Timestamp,
            baseCurrency: Currency.CreateUsd(Timestamp),
            enabledCurrencies: new[] { Currency.CreateUsd(Timestamp) });
    }
}

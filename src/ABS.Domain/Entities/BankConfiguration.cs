using ABS.Domain.Constants;

namespace ABS.Domain.Entities;

public sealed class BankConfiguration
{
    public long BankConfigurationId { get; private set; }

    public int DefaultMaxJointOwners { get; private set; }

    public int DefaultMaxCoBorrowers { get; private set; }

    public bool DefaultDormancyEnabled { get; private set; }

    public int DefaultDormancyThresholdDays { get; private set; }

    public bool DefaultAllowDormantDeposits { get; private set; }

    public bool DefaultRequireDormancyReactivation { get; private set; }

    public DateTimeOffset EffectiveFrom { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    private BankConfiguration(
        long bankConfigurationId,
        int defaultMaxJointOwners,
        int defaultMaxCoBorrowers,
        bool defaultDormancyEnabled,
        int defaultDormancyThresholdDays,
        bool defaultAllowDormantDeposits,
        bool defaultRequireDormancyReactivation,
        DateTimeOffset effectiveFrom,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt)
    {
        if (bankConfigurationId !=
            BankConfigurationConstants.SingletonId)
        {
            throw new ArgumentOutOfRangeException(
                nameof(bankConfigurationId),
                "Bank configuration identity must equal the singleton identity.");
        }

        ValidateConfigurationValues(
            defaultMaxJointOwners,
            defaultMaxCoBorrowers,
            defaultDormancyThresholdDays);

        ValidateChronology(
            effectiveFrom,
            createdAt,
            updatedAt);

        BankConfigurationId = bankConfigurationId;
        DefaultMaxJointOwners = defaultMaxJointOwners;
        DefaultMaxCoBorrowers = defaultMaxCoBorrowers;
        DefaultDormancyEnabled = defaultDormancyEnabled;
        DefaultDormancyThresholdDays = defaultDormancyThresholdDays;
        DefaultAllowDormantDeposits = defaultAllowDormantDeposits;
        DefaultRequireDormancyReactivation =
            defaultRequireDormancyReactivation;

        EffectiveFrom = effectiveFrom;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
    }

    public static BankConfiguration Create(
        DateTimeOffset timestamp,
        int defaultMaxJointOwners =
            BankConfigurationConstants.InitialMaxJointOwners,
        int defaultMaxCoBorrowers =
            BankConfigurationConstants.InitialMaxCoBorrowers,
        bool defaultDormancyEnabled =
            BankConfigurationConstants.InitialDormancyEnabled,
        int defaultDormancyThresholdDays =
            BankConfigurationConstants.InitialDormancyThresholdDays,
        bool defaultAllowDormantDeposits =
            BankConfigurationConstants.InitialAllowDormantDeposits,
        bool defaultRequireDormancyReactivation =
            BankConfigurationConstants.InitialRequireDormancyReactivation)
    {
        DateTimeOffset utcTimestamp =
            NormalizeTimestamp(
                timestamp,
                nameof(timestamp));

        return new BankConfiguration(
            BankConfigurationConstants.SingletonId,
            defaultMaxJointOwners,
            defaultMaxCoBorrowers,
            defaultDormancyEnabled,
            defaultDormancyThresholdDays,
            defaultAllowDormantDeposits,
            defaultRequireDormancyReactivation,
            utcTimestamp,
            utcTimestamp,
            utcTimestamp);
    }

    public static BankConfiguration Reconstitute(
        long bankConfigurationId,
        int defaultMaxJointOwners,
        int defaultMaxCoBorrowers,
        bool defaultDormancyEnabled,
        int defaultDormancyThresholdDays,
        bool defaultAllowDormantDeposits,
        bool defaultRequireDormancyReactivation,
        DateTimeOffset effectiveFrom,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt)
    {
        DateTimeOffset utcEffectiveFrom =
            NormalizeTimestamp(
                effectiveFrom,
                nameof(effectiveFrom));

        DateTimeOffset utcCreatedAt =
            NormalizeTimestamp(
                createdAt,
                nameof(createdAt));

        DateTimeOffset utcUpdatedAt =
            NormalizeTimestamp(
                updatedAt,
                nameof(updatedAt));

        return new BankConfiguration(
            bankConfigurationId,
            defaultMaxJointOwners,
            defaultMaxCoBorrowers,
            defaultDormancyEnabled,
            defaultDormancyThresholdDays,
            defaultAllowDormantDeposits,
            defaultRequireDormancyReactivation,
            utcEffectiveFrom,
            utcCreatedAt,
            utcUpdatedAt);
    }

    private static void ValidateConfigurationValues(
        int defaultMaxJointOwners,
        int defaultMaxCoBorrowers,
        int defaultDormancyThresholdDays)
    {
        if (defaultMaxJointOwners < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(defaultMaxJointOwners),
                "Maximum joint owners cannot be negative.");
        }

        if (defaultMaxCoBorrowers < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(defaultMaxCoBorrowers),
                "Maximum co-borrowers cannot be negative.");
        }

        if (defaultDormancyThresholdDays <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(defaultDormancyThresholdDays),
                "Dormancy threshold must be greater than zero.");
        }
    }

    private static DateTimeOffset NormalizeTimestamp(
        DateTimeOffset timestamp,
        string parameterName)
    {
        DateTimeOffset utcTimestamp =
            timestamp.ToUniversalTime();

        if (utcTimestamp == DateTimeOffset.MinValue)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                "Timestamp cannot be the minimum timestamp.");
        }

        return utcTimestamp;
    }

    private static void ValidateChronology(
        DateTimeOffset effectiveFrom,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt)
    {
        if (effectiveFrom < createdAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(effectiveFrom),
                "EffectiveFrom cannot precede CreatedAt.");
        }

        if (updatedAt < effectiveFrom)
        {
            throw new ArgumentOutOfRangeException(
                nameof(updatedAt),
                "UpdatedAt cannot precede EffectiveFrom.");
        }
    }
}

using ABS.Domain.Constants;

namespace ABS.Domain.Entities;

public sealed class BankConfiguration
{
    public long BankConfigurationId { get; private set; }

    public Currency BaseCurrency { get; }

    public long BaseCurrencyId => BaseCurrency.CurrencyId;

    public string BaseCurrencyCode => BaseCurrency.CurrencyCode;

    public IReadOnlyList<Currency> EnabledCurrencies { get; }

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
        DateTimeOffset updatedAt,
        Currency baseCurrency,
        IReadOnlyList<Currency> enabledCurrencies)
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

        IReadOnlyList<Currency> currencySnapshot =
            ValidateAndSnapshotCurrencies(
                baseCurrency,
                enabledCurrencies);

        BankConfigurationId = bankConfigurationId;

        BaseCurrency = baseCurrency;
        EnabledCurrencies = currencySnapshot;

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

        Currency usd = Currency.CreateUsd(utcTimestamp);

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
            utcTimestamp,
            usd,
            new[] { usd });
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
        DateTimeOffset updatedAt,
        Currency baseCurrency,
        IReadOnlyList<Currency> enabledCurrencies)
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
            utcUpdatedAt,
            baseCurrency,
            enabledCurrencies);
    }

    public bool IsCurrencyEnabled(Currency currency)
    {
        ArgumentNullException.ThrowIfNull(currency);

        if (!currency.IsSupported || !currency.IsActive)
        {
            return false;
        }

        return EnabledCurrencies.Any(
            enabledCurrency =>
                enabledCurrency.HasSameDefinition(currency));
    }

    private static IReadOnlyList<Currency>
        ValidateAndSnapshotCurrencies(
            Currency baseCurrency,
            IReadOnlyList<Currency> enabledCurrencies)
    {
        ArgumentNullException.ThrowIfNull(baseCurrency);
        ArgumentNullException.ThrowIfNull(enabledCurrencies);

        if (!baseCurrency.IsSupported || !baseCurrency.IsActive)
        {
            throw new ArgumentException(
                "Base currency must be supported and active.",
                nameof(baseCurrency));
        }

        Currency[] snapshot = enabledCurrencies.ToArray();

        if (snapshot.Length == 0)
        {
            throw new ArgumentException(
                "At least one currency must be enabled.",
                nameof(enabledCurrencies));
        }

        var currencyIds = new HashSet<long>();

        var currencyCodes =
            new HashSet<string>(StringComparer.Ordinal);

        foreach (Currency currency in snapshot)
        {
            if (currency is null)
            {
                throw new ArgumentException(
                    "Enabled currencies cannot contain null entries.",
                    nameof(enabledCurrencies));
            }

            if (!currency.IsSupported || !currency.IsActive)
            {
                throw new ArgumentException(
                    "Enabled currencies must be supported and active.",
                    nameof(enabledCurrencies));
            }

            if (!currencyIds.Add(currency.CurrencyId) ||
                !currencyCodes.Add(currency.CurrencyCode))
            {
                throw new ArgumentException(
                    "Enabled currencies cannot contain duplicate or conflicting identities.",
                    nameof(enabledCurrencies));
            }
        }

        if (!snapshot.Any(
                currency =>
                    currency.HasSameDefinition(baseCurrency)))
        {
            throw new ArgumentException(
                "Base currency must be enabled.",
                nameof(baseCurrency));
        }

        return Array.AsReadOnly(snapshot);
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

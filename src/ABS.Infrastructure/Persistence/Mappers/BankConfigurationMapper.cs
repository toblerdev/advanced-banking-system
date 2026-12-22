using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Infrastructure.Persistence.Models.Configuration;

namespace ABS.Infrastructure.Persistence.Mappers;

public static class BankConfigurationMapper
{
    public static BankConfiguration ToDomain(
        BankConfigurationRecord record,
        CurrencyRecord baseCurrencyRecord)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(baseCurrencyRecord);

        if (record.BaseCurrencyId != baseCurrencyRecord.CurrencyId)
        {
            throw new ArgumentException(
                "Bank configuration base currency does not match " +
                "the supplied currency record.",
                nameof(baseCurrencyRecord));
        }

        Currency baseCurrency = CurrencyMapper.ToDomain(
            baseCurrencyRecord);

        ValidatePreviewCurrency(baseCurrency);

        return BankConfiguration.Reconstitute(
            record.BankConfigurationId,
            record.DefaultMaxJointOwners,
            record.DefaultMaxCoBorrowers,
            record.DefaultDormancyEnabled,
            record.DefaultDormancyThresholdDays,
            record.DefaultAllowDormantDeposits,
            record.DefaultRequireDormancyReactivation,
            record.EffectiveFrom,
            record.CreatedAt,
            record.UpdatedAt,
            baseCurrency,
            new[] { baseCurrency });
    }

    public static BankConfigurationRecord ToRecord(
        BankConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        ValidatePreviewCurrency(configuration.BaseCurrency);

        if (configuration.EnabledCurrencies.Count != 1 ||
            !configuration.EnabledCurrencies[0].HasSameDefinition(
                configuration.BaseCurrency))
        {
            throw new ArgumentException(
                "January preview requires USD to be the sole " +
                "enabled currency.",
                nameof(configuration));
        }

        return new BankConfigurationRecord
        {
            BankConfigurationId = configuration.BankConfigurationId,
            BaseCurrencyId = configuration.BaseCurrencyId,
            DefaultMaxJointOwners =
                configuration.DefaultMaxJointOwners,
            DefaultMaxCoBorrowers =
                configuration.DefaultMaxCoBorrowers,
            DefaultDormancyEnabled =
                configuration.DefaultDormancyEnabled,
            DefaultDormancyThresholdDays =
                configuration.DefaultDormancyThresholdDays,
            DefaultAllowDormantDeposits =
                configuration.DefaultAllowDormantDeposits,
            DefaultRequireDormancyReactivation =
                configuration.DefaultRequireDormancyReactivation,
            EffectiveFrom = configuration.EffectiveFrom,
            CreatedAt = configuration.CreatedAt,
            UpdatedAt = configuration.UpdatedAt
        };
    }

    private static void ValidatePreviewCurrency(Currency currency)
    {
        ArgumentNullException.ThrowIfNull(currency);

        if (currency.CurrencyId != CurrencyConstants.UsdId ||
            currency.CurrencyCode != CurrencyConstants.UsdCode ||
            currency.CurrencyNumericCode !=
                CurrencyConstants.UsdNumericCode ||
            currency.MinorUnitDigits !=
                CurrencyConstants.UsdMinorUnitDigits ||
            !currency.IsSupported ||
            !currency.IsActive)
        {
            throw new ArgumentException(
                "January preview requires an active, supported " +
                "USD currency definition.",
                nameof(currency));
        }
    }
}

using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.ValueObjects;

namespace ABS.Domain.Services;

public static class EffectiveProductConfigurationResolver
{
    public static EffectiveProductConfiguration Resolve(
        AccountProduct product,
        BankConfiguration bankConfiguration,
        DateTimeOffset effectiveAt)
    {
        ArgumentNullException.ThrowIfNull(product);

        ArgumentNullException.ThrowIfNull(bankConfiguration);

        if (product.AccountProductId <= 0)
        {
            throw new ArgumentException(
                "Account product must have an assigned identity.",
                nameof(product));
        }

        if (bankConfiguration.BankConfigurationId !=
            BankConfigurationConstants.SingletonId)
        {
            throw new ArgumentException(
                "Bank configuration identity is invalid.",
                nameof(bankConfiguration));
        }

        DateTimeOffset utcEffectiveAt =
            effectiveAt.ToUniversalTime();

        if (utcEffectiveAt == DateTimeOffset.MinValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(effectiveAt),
                "Evaluation timestamp must be valid.");
        }

        if (product.EffectiveFrom == DateTimeOffset.MinValue)
        {
            throw new ArgumentException(
                "Account product effective timestamp is invalid.",
                nameof(product));
        }

        if (bankConfiguration.EffectiveFrom ==
            DateTimeOffset.MinValue)
        {
            throw new ArgumentException(
                "Bank configuration effective timestamp is invalid.",
                nameof(bankConfiguration));
        }

        if (product.EffectiveFrom > utcEffectiveAt)
        {
            throw new ArgumentException(
                "Account product is not effective at the evaluation timestamp.",
                nameof(product));
        }

        if (bankConfiguration.EffectiveFrom > utcEffectiveAt)
        {
            throw new ArgumentException(
                "Bank configuration is not effective at the evaluation timestamp.",
                nameof(bankConfiguration));
        }

        return new EffectiveProductConfiguration(
            maxJointOwners:
                product.MaxJointOwners ??
                bankConfiguration.DefaultMaxJointOwners,

            maxCoBorrowers:
                product.MaxCoBorrowers ??
                bankConfiguration.DefaultMaxCoBorrowers,

            dormancyEnabled:
                product.DormancyEnabled ??
                bankConfiguration.DefaultDormancyEnabled,

            dormancyThresholdDays:
                product.DormancyThresholdDays ??
                bankConfiguration.DefaultDormancyThresholdDays,

            allowDormantDeposits:
                product.AllowDormantDeposits ??
                bankConfiguration.DefaultAllowDormantDeposits,

            requireDormancyReactivation:
                product.RequireDormancyReactivation ??
                bankConfiguration.DefaultRequireDormancyReactivation);
    }
}

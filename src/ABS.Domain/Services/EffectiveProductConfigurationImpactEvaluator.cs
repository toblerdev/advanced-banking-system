using ABS.Domain.Enums;
using ABS.Domain.ValueObjects;

namespace ABS.Domain.Services;

public static class EffectiveProductConfigurationImpactEvaluator
{
    public static EffectiveProductConfigurationChanges Compare(
        EffectiveProductConfiguration current,
        EffectiveProductConfiguration proposed)
    {
        ArgumentNullException.ThrowIfNull(current);

        ArgumentNullException.ThrowIfNull(proposed);

        EffectiveProductConfigurationChanges changes =
            EffectiveProductConfigurationChanges.None;

        if (current.MaxJointOwners != proposed.MaxJointOwners)
        {
            changes |=
                EffectiveProductConfigurationChanges.MaxJointOwners;
        }

        if (current.MaxCoBorrowers != proposed.MaxCoBorrowers)
        {
            changes |=
                EffectiveProductConfigurationChanges.MaxCoBorrowers;
        }

        if (current.DormancyEnabled != proposed.DormancyEnabled)
        {
            changes |=
                EffectiveProductConfigurationChanges.DormancyEnabled;
        }

        if (current.DormancyThresholdDays !=
            proposed.DormancyThresholdDays)
        {
            changes |=
                EffectiveProductConfigurationChanges.DormancyThresholdDays;
        }

        if (current.AllowDormantDeposits !=
            proposed.AllowDormantDeposits)
        {
            changes |=
                EffectiveProductConfigurationChanges.AllowDormantDeposits;
        }

        if (current.RequireDormancyReactivation !=
            proposed.RequireDormancyReactivation)
        {
            changes |=
                EffectiveProductConfigurationChanges.RequireDormancyReactivation;
        }

        return changes;
    }
}

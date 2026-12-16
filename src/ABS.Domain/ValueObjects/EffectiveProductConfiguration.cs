namespace ABS.Domain.ValueObjects;

public sealed record EffectiveProductConfiguration
{
    public int MaxJointOwners { get; }

    public int MaxCoBorrowers { get; }

    public bool DormancyEnabled { get; }

    public int DormancyThresholdDays { get; }

    public bool AllowDormantDeposits { get; }

    public bool RequireDormancyReactivation { get; }

    internal EffectiveProductConfiguration(
        int maxJointOwners,
        int maxCoBorrowers,
        bool dormancyEnabled,
        int dormancyThresholdDays,
        bool allowDormantDeposits,
        bool requireDormancyReactivation)
    {
        if (maxJointOwners < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxJointOwners),
                "Maximum joint owners cannot be negative.");
        }

        if (maxCoBorrowers < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxCoBorrowers),
                "Maximum co-borrowers cannot be negative.");
        }

        if (dormancyThresholdDays <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(dormancyThresholdDays),
                "Dormancy threshold must be greater than zero.");
        }

        MaxJointOwners = maxJointOwners;
        MaxCoBorrowers = maxCoBorrowers;
        DormancyEnabled = dormancyEnabled;
        DormancyThresholdDays = dormancyThresholdDays;
        AllowDormantDeposits = allowDormantDeposits;
        RequireDormancyReactivation = requireDormancyReactivation;
    }
}

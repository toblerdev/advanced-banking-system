namespace ABS.Domain.Enums;

[Flags]
public enum EffectiveProductConfigurationChanges
{
    None = 0,
    MaxJointOwners = 1 << 0,
    MaxCoBorrowers = 1 << 1,
    DormancyEnabled = 1 << 2,
    DormancyThresholdDays = 1 << 3,
    AllowDormantDeposits = 1 << 4,
    RequireDormancyReactivation = 1 << 5
}

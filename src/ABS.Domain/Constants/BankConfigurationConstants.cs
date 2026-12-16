namespace ABS.Domain.Constants;

public static class BankConfigurationConstants
{
    public const long SingletonId = 1L;

    public const int InitialMaxJointOwners = 3;

    public const int InitialMaxCoBorrowers = 3;

    public const bool InitialDormancyEnabled = true;

    public const int InitialDormancyThresholdDays = 365;

    public const bool InitialAllowDormantDeposits = false;

    public const bool InitialRequireDormancyReactivation = true;
}

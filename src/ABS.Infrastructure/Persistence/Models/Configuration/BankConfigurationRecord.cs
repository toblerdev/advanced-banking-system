namespace ABS.Infrastructure.Persistence.Models.Configuration;

public sealed class BankConfigurationRecord
{
    public long BankConfigurationId { get; set; }

    public long BaseCurrencyId { get; set; }

    public int DefaultMaxJointOwners { get; set; }

    public int DefaultMaxCoBorrowers { get; set; }

    public bool DefaultDormancyEnabled { get; set; }

    public int DefaultDormancyThresholdDays { get; set; }

    public bool DefaultAllowDormantDeposits { get; set; }

    public bool DefaultRequireDormancyReactivation { get; set; }

    public DateTimeOffset EffectiveFrom { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}

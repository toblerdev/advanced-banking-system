using ABS.Infrastructure.Persistence.Models.Configuration;

namespace ABS.Infrastructure.Persistence.Models.Account;

public sealed class AccountProductRecord
{
    public long AccountProductId { get; set; }
    public long AccountTypeId { get; set; }
    public string ProductCode { get; set; } = null!;
    public string Description { get; set; } = null!;

    public long CurrencyId { get; set; }
    public CurrencyRecord? Currency { get; set; }

    public int? MaxJointOwners { get; set; }
    public int? MaxCoBorrowers { get; set; }
    public bool? DormancyEnabled { get; set; }
    public int? DormancyThresholdDays { get; set; }
    public bool? AllowDormantDeposits { get; set; }
    public bool? RequireDormancyReactivation { get; set; }

    public decimal MinimumOpeningDeposit { get; set; }
    public decimal MinimumBalance { get; set; }

    public bool AllowOverdraft { get; set; }
    public bool AllowIndividualCustomers { get; set; }
    public bool AllowOrganizationCustomers { get; set; }
    public bool IsAssignable { get; set; }

    public DateTimeOffset EffectiveFrom { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    // PostgreSQL xmin optimistic concurrency token.
    public uint Version { get; set; }
}

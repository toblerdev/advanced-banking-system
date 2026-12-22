namespace ABS.Infrastructure.Persistence.Models.Account;

public sealed class AccountRestrictionRecord
{
    public long AccountRestrictionId { get; set; }
    public long AccountId { get; set; }
    public long RestrictionTypeId { get; set; }

    public DateTimeOffset EffectiveFrom { get; set; }
    public string Reason { get; set; } = null!;
}

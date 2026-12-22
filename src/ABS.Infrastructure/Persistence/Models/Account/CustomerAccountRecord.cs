namespace ABS.Infrastructure.Persistence.Models.Account;

public sealed class CustomerAccountRecord
{
    public long CustomerId { get; set; }
    public long AccountId { get; set; }
    public long RelationshipRoleId { get; set; }

    public DateTimeOffset EffectiveFrom { get; set; }
}

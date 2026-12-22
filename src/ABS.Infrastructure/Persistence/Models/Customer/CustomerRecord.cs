namespace ABS.Infrastructure.Persistence.Models.Customer;

public sealed class CustomerRecord
{
    public long CustomerId { get; set; }
    public string CustomerNumber { get; set; } = null!;
    public long CustomerTypeId { get; set; }
    public long CustomerStatusId { get; set; }
    public DateTimeOffset StatusEffectiveFrom { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    // PostgreSQL xmin optimistic concurrency token.
    public uint Version { get; set; }

    public IndividualCustomerRecord? IndividualCustomer { get; set; }
}

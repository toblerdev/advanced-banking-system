namespace ABS.Infrastructure.Persistence.Models.Customer;

public sealed class CustomerTypeRecord
{
    public long CustomerTypeId { get; set; }

    public string CustomerTypeCode { get; set; } = null!;

    public string Description { get; set; } = null!;

    public bool IsAssignable { get; set; }
}

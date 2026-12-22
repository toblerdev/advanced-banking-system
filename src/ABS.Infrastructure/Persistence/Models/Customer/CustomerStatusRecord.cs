namespace ABS.Infrastructure.Persistence.Models.Customer;

public sealed class CustomerStatusRecord
{
    public long CustomerStatusId { get; set; }

    public string CustomerStatusCode { get; set; } = null!;

    public string Description { get; set; } = null!;
}

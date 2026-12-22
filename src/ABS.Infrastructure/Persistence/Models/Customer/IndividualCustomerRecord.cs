namespace ABS.Infrastructure.Persistence.Models.Customer;

public sealed class IndividualCustomerRecord
{
    public long CustomerId { get; set; }
    public string FirstName { get; set; } = null!;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = null!;
    public DateOnly DateOfBirth { get; set; }

    public CustomerRecord Customer { get; set; } = null!;
}

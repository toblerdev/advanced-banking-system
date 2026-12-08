using ABS.Domain.Constants;

namespace ABS.Domain.Entities;

public sealed class CustomerStatus
{
    public long CustomerStatusId { get; }
    public string CustomerStatusCode { get; }
    public string Description { get; }

    private CustomerStatus(
        long customerStatusId,
        string customerStatusCode,
        string description
    )
    {
        CustomerStatusId = customerStatusId;
        CustomerStatusCode = customerStatusCode;
        Description = description;
    }

    public static CustomerStatus Pending { get; } = new(
        CustomerStatusConstants.PendingId,
        CustomerStatusConstants.PendingCode,
        "Pending"
    );

    public static CustomerStatus Active { get; } = new(
        CustomerStatusConstants.ActiveId,
        CustomerStatusConstants.ActiveCode,
        "Active"
    );

    public static CustomerStatus Inactive { get; } = new(
        CustomerStatusConstants.InactiveId,
        CustomerStatusConstants.InactiveCode,
        "Inactive"
    );

    public static CustomerStatus Deceased { get; } = new(
        CustomerStatusConstants.DeceasedId,
        CustomerStatusConstants.DeceasedCode,
        "Deceased"
    );
}

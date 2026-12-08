using ABS.Domain.Constants;

namespace ABS.Domain.Entities;

public sealed class CustomerType
{
    public long CustomerTypeId { get; }
    public string CustomerTypeCode { get; }
    public string Description { get; }
    public bool IsAssignable { get; }

    private CustomerType(
        long customerTypeId,
        string customerTypeCode,
        string description,
        bool isAssignable
    )
    {
        CustomerTypeId = customerTypeId;
        CustomerTypeCode = customerTypeCode;
        Description = description;
        IsAssignable = isAssignable;
    }
    public static CustomerType Individual { get; } = new(
        CustomerTypeConstants.IndividualId,
        CustomerTypeConstants.IndividualCode,
        "Individual",
        true
    );

    public static CustomerType Organization { get; } = new(
        CustomerTypeConstants.OrganizationId,
        CustomerTypeConstants.OrganizationCode,
        "Organization",
        false
    );
}

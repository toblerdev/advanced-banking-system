using ABS.Domain.Entities;

namespace ABS.Application.Models;

/// <summary>
/// Minimal customer information approved for the synthetic preview.
/// Excludes birth dates, audit metadata, and internal relationships.
/// </summary>
public sealed record CustomerInquiryResult(
    long CustomerId,
    string CustomerNumber,
    string DisplayName,
    long CustomerStatusId)
{
    public static CustomerInquiryResult FromDomain(Customer customer)
    {
        ArgumentNullException.ThrowIfNull(customer);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(customer.CustomerId);

        var individual = customer.IndividualCustomer;
        return new CustomerInquiryResult(
            customer.CustomerId,
            customer.CustomerNumber,
            $"{individual.FirstName} {individual.LastName}",
            customer.CustomerStatusId);
    }
}

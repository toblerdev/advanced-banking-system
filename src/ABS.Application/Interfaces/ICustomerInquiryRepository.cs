using ABS.Domain.Entities;

namespace ABS.Application.Interfaces;

/// <summary>
/// Retrieves customer records for authorized application services.
/// Implementations must not interpret a missing ID as an unrestricted query.
/// </summary>
public interface ICustomerInquiryRepository
{
    Task<Customer?> GetByIdAsync(
        long customerId,
        CancellationToken cancellationToken = default);
}

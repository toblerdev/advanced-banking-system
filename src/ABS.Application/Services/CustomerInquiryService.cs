using ABS.Application.Interfaces;
using ABS.Application.Models;
using ABS.Domain.Entities;

namespace ABS.Application.Services;

/// <summary>
/// Provides scoped, minimized customer inquiries for the preview.
/// Authentication and permission checks must also be enforced by the API.
/// </summary>
public sealed class CustomerInquiryService
{
    private readonly ICustomerInquiryRepository _repository;
    private readonly ICustomerAccessScope _accessScope;

    public CustomerInquiryService(
        ICustomerInquiryRepository repository,
        ICustomerAccessScope accessScope)
    {
        _repository = repository ??
            throw new ArgumentNullException(nameof(repository));

        _accessScope = accessScope ??
            throw new ArgumentNullException(nameof(accessScope));
    }

    public async Task<CustomerInquiryResult?> GetByIdAsync(
        string operatorSubject,
        long customerId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(operatorSubject))
        {
            throw new ArgumentException(
                "An authenticated operator identity is required.",
                nameof(operatorSubject));
        }

        if (customerId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(customerId),
                "Customer ID must be greater than zero.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        bool authorized = await _accessScope.CanReadCustomerAsync(
            operatorSubject,
            customerId,
            cancellationToken);

        if (!authorized)
        {
            return null;
        }

        Customer? customer = await _repository.GetByIdAsync(
            customerId,
            cancellationToken);

        if (customer is null)
        {
            return null;
        }

        // Defense in depth: never return a mismatched repository record.
        if (customer.CustomerId != customerId)
        {
            throw new InvalidOperationException(
                "Customer repository returned a mismatched identity.");
        }

        return new CustomerInquiryResult(
            customer.CustomerId,
            customer.CustomerNumber,
            $"{customer.IndividualCustomer.FirstName} " +
            $"{customer.IndividualCustomer.LastName}",
            customer.CustomerStatusId);
    }
}

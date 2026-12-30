using ABS.Application.Interfaces;
using ABS.Domain.Entities;

namespace ABS.Application.Services;

/// <summary>
/// Orchestrates individual-customer creation.
/// The caller must enforce authorization and construct audit metadata
/// from a trusted server-side identity before invoking this service.
/// </summary>
public sealed class CustomerCreationService
{
    private readonly ICreationPersistence _persistence;

    public CustomerCreationService(ICreationPersistence persistence)
    {
        _persistence = persistence
            ?? throw new ArgumentNullException(nameof(persistence));
    }

    public async Task<long> CreateIndividualAsync(
        string customerNumber,
        string firstName,
        string? middleName,
        string lastName,
        DateOnly dateOfBirth,
        DateOnly currentDate,
        CreationAuditContext audit,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(audit);

        cancellationToken.ThrowIfCancellationRequested();

        Customer customer = Customer.CreateIndividual(
            customerNumber,
            firstName,
            middleName,
            lastName,
            dateOfBirth,
            currentDate,
            audit.OccurredAt);

        return await _persistence.CreateIndividualCustomerAsync(
            customer,
            audit,
            cancellationToken);
    }
}

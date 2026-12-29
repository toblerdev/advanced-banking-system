using ABS.Domain.Entities;

namespace ABS.Application.Interfaces;

/// <summary>
/// Internal persistence boundary for atomic customer and account creation.
/// Implementations must persist required creation history in the same
/// transaction as the created entity and its dependent records.
/// This interface must not be exposed through unauthenticated endpoints.
/// </summary>
public interface ICreationPersistence
{
    Task<long> CreateIndividualCustomerAsync(
        Customer customer,
        CreationAuditContext audit,
        CancellationToken cancellationToken = default);

    Task<long> CreateZeroBalanceAccountAsync(
        BankAccount account,
        long primaryCustomerId,
        long primaryRelationshipRoleId,
        CreationAuditContext audit,
        CancellationToken cancellationToken = default);
}

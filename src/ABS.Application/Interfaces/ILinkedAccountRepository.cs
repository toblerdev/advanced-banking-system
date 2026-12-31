using ABS.Application.Models;

namespace ABS.Application.Interfaces;

public interface ILinkedAccountRepository
{
    Task<IReadOnlyList<LinkedAccountResult>> GetLinkedAccountsAsync(
        long customerId, string customerNumber, CancellationToken cancellationToken);
}

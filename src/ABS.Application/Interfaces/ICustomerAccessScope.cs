namespace ABS.Application.Interfaces;

/// <summary>
/// Determines whether an authenticated operator may access a
/// specific customer within the controlled preview environment.
/// Implementations must deny unknown operators and customer IDs.
/// </summary>
public interface ICustomerAccessScope
{
    // Scopes supporting only individual lookups grant no search candidates.
    IEnumerable<long> GetSearchCandidates(string operatorSubject) => [];

    Task<bool> CanReadCustomerAsync(
        string operatorSubject,
        long customerId,
        CancellationToken cancellationToken = default);
}

namespace ABS.Application.Interfaces;

/// <summary>
/// Determines whether an authenticated operator may access a
/// specific customer within the controlled preview environment.
/// Implementations must deny unknown operators and customer IDs.
/// </summary>
public interface ICustomerAccessScope
{
    Task<bool> CanReadCustomerAsync(
        string operatorSubject,
        long customerId,
        CancellationToken cancellationToken = default);
}

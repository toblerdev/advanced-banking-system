using ABS.Application.Interfaces;

namespace ABS.Infrastructure.Security;

/// <summary>
/// Server-configured customer access boundaries for the synthetic preview.
/// An empty mapping denies all access.
/// </summary>
public sealed class PreviewCustomerAccessScope : ICustomerAccessScope
{
    private readonly IReadOnlyDictionary<string, HashSet<long>> _allowedCustomers;

    public PreviewCustomerAccessScope(
        IReadOnlyDictionary<string, IReadOnlyCollection<long>> allowedCustomers)
    {
        ArgumentNullException.ThrowIfNull(allowedCustomers);

        _allowedCustomers = allowedCustomers.ToDictionary(
            entry => entry.Key,
            entry => entry.Value.ToHashSet(),
            StringComparer.Ordinal);
    }

    public IEnumerable<long> GetSearchCandidates(string operatorSubject) =>
        _allowedCustomers.TryGetValue(operatorSubject, out var ids)
            ? ids.Order()
            : Enumerable.Empty<long>();

    public Task<bool> CanReadCustomerAsync(
        string operatorSubject,
        long customerId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        bool allowed =
            !string.IsNullOrWhiteSpace(operatorSubject) &&
            customerId > 0 &&
            _allowedCustomers.TryGetValue(
                operatorSubject,
                out HashSet<long>? customerIds) &&
            customerIds.Contains(customerId);

        return Task.FromResult(allowed);
    }
}

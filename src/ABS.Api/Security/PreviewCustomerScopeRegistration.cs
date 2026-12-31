using ABS.Application.Interfaces;
using ABS.Infrastructure.Security;

namespace ABS.Api.Security;

public static class PreviewCustomerScopeRegistration
{
    public static IServiceCollection AddPreviewCustomerScope(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Rebuild on each request so a revoked grant cannot survive a configuration reload.
        services.AddScoped<ICustomerAccessScope>(_ =>
        {
            var assignments = new Dictionary<string, IReadOnlyCollection<long>>(
                StringComparer.Ordinal);
            foreach (var grant in configuration.GetSection("Preview:CustomerAccess").GetChildren())
            {
                // HTTPS issuers contain ':' and must be values, not configuration keys.
                var issuer = grant["Issuer"];
                var subject = grant["Subject"];
                if (!Uri.TryCreate(issuer, UriKind.Absolute, out var uri) ||
                    uri.Scheme != Uri.UriSchemeHttps || issuer.Contains('|') ||
                    string.IsNullOrWhiteSpace(subject) || subject.Contains('|'))
                {
                    continue;
                }

                var ids = grant.GetSection("CustomerIds").GetChildren()
                    .Select(item => long.TryParse(item.Value, out var id) ? id : 0)
                    .ToArray();
                var key = $"{issuer}|{subject}";
                if (ids.Length == 0 || ids.Any(id => id <= 0) ||
                    !assignments.TryAdd(key, ids))
                {
                    assignments[key] = Array.Empty<long>();
                }
            }

            return new PreviewCustomerAccessScope(assignments);
        });

        return services;
    }
}

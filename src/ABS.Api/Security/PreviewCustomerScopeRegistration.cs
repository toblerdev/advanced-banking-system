using ABS.Application.Interfaces;
using ABS.Infrastructure.Security;

namespace ABS.Api.Security;

public static class PreviewCustomerScopeRegistration
{
    public static IServiceCollection AddPreviewCustomerScope(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<ICustomerAccessScope>(_ =>
        {
            var assignments = new Dictionary<
                string, IReadOnlyCollection<long>>(
                StringComparer.Ordinal);

            IConfigurationSection section =
                configuration.GetSection("Preview:CustomerAccess");

            foreach (IConfigurationSection operatorSection
                     in section.GetChildren())
            {
                string subject = operatorSection.Key;

                if (string.IsNullOrWhiteSpace(subject))
                {
                    continue;
                }

                string[] values = operatorSection
                    .GetChildren()
                    .Select(child => child.Value ?? "")
                    .ToArray();

                if (values.Length == 0 ||
                    values.Any(value =>
                        !long.TryParse(value, out long id) ||
                        id <= 0))
                {
                    continue;
                }

                assignments[subject] = values
                    .Select(long.Parse)
                    .ToArray();
            }

            return new PreviewCustomerAccessScope(assignments);
        });

        return services;
    }
}

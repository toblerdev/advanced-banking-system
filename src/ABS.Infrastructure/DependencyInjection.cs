using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ABS.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registers PostgreSQL account persistence for explicitly
    /// authorized consumers. Does not replace the public API's
    /// IAccountRepository registration.
    /// </summary>
    public static IServiceCollection AddBankingPersistence(
        this IServiceCollection services,
        string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<BankingDbContext>(
            options => options.UseNpgsql(connectionString));

        services.AddScoped<EfCoreAccountRepository>();

        return services;
    }
}

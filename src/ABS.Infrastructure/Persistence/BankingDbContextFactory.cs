using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ABS.Infrastructure.Persistence;

/// <summary>
/// Creates BankingDbContext for EF Core design-time operations.
/// Migration generation does not require a live database connection.
/// </summary>
public sealed class BankingDbContextFactory
    : IDesignTimeDbContextFactory<BankingDbContext>
{
    public BankingDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql(
                "Host=localhost;Port=5433;Database=abs_design_time;" +
                "Username=abs_design_time;Password=not-used")
            .Options;

        return new BankingDbContext(options);
    }
}

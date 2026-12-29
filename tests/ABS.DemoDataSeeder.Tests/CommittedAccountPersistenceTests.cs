using ABS.DemoDataSeeder;
using ABS.Infrastructure;
using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace ABS.DemoDataSeeder.Tests;

public sealed class CommittedAccountPersistenceTests
{
    [Fact]
    [Trait("Category", "CommittedDatabase")]
    public async Task CommittedAccounts_SurviveNewConnectionAndScope()
    {
        if (Environment.GetEnvironmentVariable(
                "ABS_RUN_COMMITTED_DATABASE_TESTS") != "YES")
        {
            throw new InvalidOperationException(
                "Explicit committed-database test opt-in is required.");
        }

        var configuration = new ConfigurationBuilder()
            .AddUserSecrets(
                "30e7fa79-d605-47a4-bb2b-a8292612ab28")
            .Build();

        string connectionString =
            configuration["ConnectionStrings:AbsPersistenceTest"]
            ?? throw new InvalidOperationException(
                "Isolated test connection is missing.");

        var settings = new NpgsqlConnectionStringBuilder(
            connectionString);

        if (settings.Host != "127.0.0.1" ||
            settings.Port != 5433 ||
            settings.Database != "abs_persistence_test" ||
            settings.Username != "abs_persistence_test")
        {
            throw new InvalidOperationException(
                "Unexpected database target.");
        }

        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        long[] originalAccountIds;

        await using (var db = new BankingDbContext(options))
        {
            await db.Database.OpenConnectionAsync();

            await using (var command =
                db.Database.GetDbConnection().CreateCommand())
            {
                command.CommandText =
                    "SELECT current_database(), current_user, inet_server_port()";

                await using var reader =
                    await command.ExecuteReaderAsync();

                if (!await reader.ReadAsync() ||
                    reader.GetString(0) != "abs_persistence_test" ||
                    reader.GetString(1) != "abs_persistence_test" ||
                    reader.GetInt32(2) != 5433)
                {
                    throw new InvalidOperationException(
                        "Actual database identity mismatch.");
                }
            }

            var state =
                await SyntheticDatasetInspector.InspectAsync(db);

            Assert.True(
                state == SyntheticDatasetState.Complete,
                "A complete, previously committed synthetic dataset " +
                "is required. No data was inserted.");

            var repository = new EfCoreAccountRepository(db);
            var accounts = await repository.GetAllAccountsAsync();

            Assert.Equal(13, accounts.Count);

            originalAccountIds = accounts
                .Select(x => x.AccountId)
                .OrderBy(x => x)
                .ToArray();
        }

        var services = new ServiceCollection();
        services.AddBankingPersistence(connectionString);

        using var provider = services.BuildServiceProvider(
            validateScopes: true);

        long[] firstScopeAccountIds;
        BankingDbContext firstContext;

        using (var firstScope = provider.CreateScope())
        {
            firstContext = firstScope.ServiceProvider
                .GetRequiredService<BankingDbContext>();

            var firstRepository = firstScope.ServiceProvider
                .GetRequiredService<EfCoreAccountRepository>();

            var firstAccounts =
                await firstRepository.GetAllAccountsAsync();

            Assert.Equal(13, firstAccounts.Count);

            firstScopeAccountIds = firstAccounts
                .Select(x => x.AccountId)
                .OrderBy(x => x)
                .ToArray();
        }

        using var secondScope = provider.CreateScope();

        var secondContext = secondScope.ServiceProvider
            .GetRequiredService<BankingDbContext>();

        Assert.NotSame(firstContext, secondContext);

        var secondRepository = secondScope.ServiceProvider
            .GetRequiredService<EfCoreAccountRepository>();

        var persistedAccounts =
            await secondRepository.GetAllAccountsAsync();

        Assert.Equal(
            firstScopeAccountIds,
            persistedAccounts
                .Select(x => x.AccountId)
                .OrderBy(x => x)
                .ToArray());

        Assert.Equal(13, persistedAccounts.Count);

        Assert.Equal(
            originalAccountIds,
            persistedAccounts
                .Select(x => x.AccountId)
                .OrderBy(x => x)
                .ToArray());

        Assert.All(persistedAccounts, account =>
        {
            Assert.Equal("USD", account.CurrencyCode);
            Assert.Equal(0.00m, account.Balance);
            Assert.NotNull(account.Product);
        });
    }
}

using System.Data;
using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace ABS.DemoDataSeeder.Tests;

public sealed class EfCoreAccountRepositoryDatabaseTests
{
    [Fact]
    [Trait("Category", "Database")]
    public async Task SeededAccounts_AreRetrievedWithProductAndCurrency()
    {
        if (Environment.GetEnvironmentVariable(
                "ABS_RUN_DEMO_DATABASE_TESTS") != "YES")
        {
            throw new InvalidOperationException(
                "Explicit database-test opt-in is required.");
        }

        var configuration = new ConfigurationBuilder()
            .AddUserSecrets(
                "30e7fa79-d605-47a4-bb2b-a8292612ab28")
            .Build();

        var connectionString =
            configuration["ConnectionStrings:AbsDemoSeedTest"]
            ?? throw new InvalidOperationException(
                "Isolated database-test connection is missing.");

        var settings =
            new NpgsqlConnectionStringBuilder(connectionString);

        if (settings.Host != "127.0.0.1" ||
            settings.Port != 5433 ||
            settings.Database != "abs_seed_test" ||
            settings.Username != "abs_demo_seed")
        {
            throw new InvalidOperationException(
                "Database connection is not an approved test target.");
        }

        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        await using var db = new BankingDbContext(options);

        await db.Database.OpenConnectionAsync();

        await using (var command =
            db.Database.GetDbConnection().CreateCommand())
        {
            command.CommandText =
                "SELECT current_database(), current_user, inet_server_port()";

            await using var reader =
                await command.ExecuteReaderAsync();

            if (!await reader.ReadAsync() ||
                reader.GetString(0) != "abs_seed_test" ||
                reader.GetString(1) != "abs_demo_seed" ||
                reader.GetInt32(2) != 5433)
            {
                throw new InvalidOperationException(
                    "Actual database identity verification failed.");
            }
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        try
        {
            await db.Database.ExecuteSqlRawAsync(
                "SELECT pg_advisory_xact_lock(270027, 1)");

            Assert.Empty(await db.Accounts.ToListAsync());

            await SyntheticDatasetSeeder.InsertDatasetAsync(db);

            db.ChangeTracker.Clear();

            var repository = new EfCoreAccountRepository(db);

            // Includes fixed-width PostgreSQL product codes and both joint-owner rows.
            var customers = await db.Customers.AsNoTracking().ToListAsync();
            Assert.Equal(10, customers.Count);
            foreach (var customer in customers)
            {
                var linked = await repository.GetLinkedAccountsAsync(
                    customer.CustomerId, customer.CustomerNumber, default);
                var expected = SyntheticDataset.Accounts.Where(account =>
                    account.PrimaryOwnerCustomerNumber == customer.CustomerNumber ||
                    account.JointOwnerCustomerNumber == customer.CustomerNumber).ToArray();
                Assert.Equal(expected.Length, linked.Count);
                foreach (var account in expected)
                {
                    var link = Assert.Single(linked, item =>
                        item.Account.AccountNumber == account.AccountNumber);
                    bool primary = account.PrimaryOwnerCustomerNumber == customer.CustomerNumber;
                    Assert.Equal(primary, link.IsPrimaryOwner);
                    Assert.Equal(!primary, link.IsJointOwner);
                    Assert.Equal(primary ? SyntheticDataset.PrimaryOwnerRoleCode :
                        SyntheticDataset.JointOwnerRoleCode, link.RoleCode);
                    Assert.Equal(account.ProductCode, link.Account.ProductCode);
                    Assert.Equal("0.00", link.Account.CurrentBalance);
                }
            }

            var accounts = await repository.GetAllAccountsAsync();

            Assert.Equal(13, accounts.Count);

            Assert.Equal(
                8,
                accounts.Count(account =>
                    account.AccountType == "Checking"));

            Assert.Equal(
                5,
                accounts.Count(account =>
                    account.AccountType == "Savings"));

            Assert.All(accounts, account =>
            {
                Assert.Equal("USD", account.CurrencyCode);
                Assert.Equal(0.00m, account.Balance);
                Assert.NotNull(account.Product);
            });

            var first = accounts.Single(account =>
                account.AccountNumber == "9000000001");

            var retrieved =
                await repository.GetAccountByIdAsync(first.AccountId);

            Assert.NotNull(retrieved);
            Assert.Equal(first.AccountNumber, retrieved.AccountNumber);
            Assert.Equal(first.AccountProductId, retrieved.AccountProductId);

            Assert.Null(
                await repository.GetAccountByIdAsync(long.MaxValue));

            Assert.Equal(
                0.00m,
                await repository.GetTotalBalanceByAccountTypeAsync(
                    "Checking"));

            Assert.Equal(
                0.00m,
                await repository.GetTotalBalanceByAccountTypeAsync(
                    "Savings"));

            Assert.Equal(
                0.00m,
                await repository.GetTotalBalanceByAccountTypeAsync(
                    "Unknown"));

            Assert.Equal(
                0.00m,
                await repository.GetTotalBalanceByAccountTypeAsync(
                    "checking"));

            // Verify retrieval through an independent EF Core context.
            // Both contexts share the verified connection and transaction,
            // so all synthetic records remain subject to rollback.
            var independentOptions =
                new DbContextOptionsBuilder<BankingDbContext>()
                    .UseNpgsql(db.Database.GetDbConnection())
                    .Options;

            await using var independentDb =
                new BankingDbContext(independentOptions);

            await independentDb.Database.UseTransactionAsync(
                transaction.GetDbTransaction());

            Assert.Empty(independentDb.ChangeTracker.Entries());

            var independentRepository =
                new EfCoreAccountRepository(independentDb);

            var independentAccounts =
                await independentRepository.GetAllAccountsAsync();

            Assert.Equal(13, independentAccounts.Count);

            Assert.Equal(
                8,
                independentAccounts.Count(account =>
                    account.AccountType == "Checking"));

            Assert.Equal(
                5,
                independentAccounts.Count(account =>
                    account.AccountType == "Savings"));

            Assert.All(independentAccounts, account =>
            {
                Assert.Equal("USD", account.CurrencyCode);
                Assert.Equal(0.00m, account.Balance);
            });

            Assert.Equal(
                accounts.Select(account => account.AccountId),
                independentAccounts.Select(account => account.AccountId));

            Assert.Empty(independentDb.ChangeTracker.Entries());
        }
        finally
        {
            await transaction.RollbackAsync();
        }
    }
}

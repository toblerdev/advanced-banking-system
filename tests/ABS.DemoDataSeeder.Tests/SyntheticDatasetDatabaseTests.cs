using ABS.Infrastructure.Persistence.Models.Customer;
using System.Data;
using ABS.DemoDataSeeder;
using ABS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace ABS.DemoDataSeeder.Tests;

public sealed class SyntheticDatasetDatabaseTests
{
    private static async Task<BankingDbContext> OpenVerifiedDatabaseAsync()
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

        string connectionString =
            configuration["ConnectionStrings:AbsDemoSeedTest"]
            ?? throw new InvalidOperationException(
                "Isolated demo-seed test connection is missing.");

        var settings = new NpgsqlConnectionStringBuilder(connectionString);

        if (settings.Host != "127.0.0.1" ||
            settings.Port != 5433 ||
            settings.Database != "abs_seed_test" ||
            settings.Username != "abs_demo_seed")
        {
            throw new InvalidOperationException(
                "Database test connection is not an approved target.");
        }

        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        var db = new BankingDbContext(options);

        try
        {
            await db.Database.OpenConnectionAsync();

            await using var command =
                db.Database.GetDbConnection().CreateCommand();

            command.CommandText =
                "SELECT current_database(), current_user, inet_server_port()";

            await using var reader = await command.ExecuteReaderAsync();

            if (!await reader.ReadAsync() ||
                reader.GetString(0) != "abs_seed_test" ||
                reader.GetString(1) != "abs_demo_seed" ||
                reader.GetInt32(2) != 5433)
            {
                throw new InvalidOperationException(
                    "Actual database identity verification failed.");
            }

            return db;
        }
        catch
        {
            await db.DisposeAsync();
            throw;
        }
    }

    private static async Task<IDbContextTransaction> BeginSafeTransactionAsync(
        BankingDbContext db)
    {
        var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable);

        await db.Database.ExecuteSqlRawAsync(
            "SELECT pg_advisory_xact_lock(270027, 1)");

        return transaction;
    }

    [Fact]
    [Trait("Category", "Database")]
    public async Task EmptyDataset_IsRecognized()
    {
        await using var db = await OpenVerifiedDatabaseAsync();
        await using var transaction =
            await BeginSafeTransactionAsync(db);

        try
        {
            Assert.Equal(
                SyntheticDatasetState.Empty,
                await SyntheticDatasetInspector.InspectAsync(db));
        }
        finally
        {
            await transaction.RollbackAsync();
        }
    }

    [Fact]
    [Trait("Category", "Database")]
    public async Task CompleteDataset_IsRecognized()
    {
        await using var db = await OpenVerifiedDatabaseAsync();
        await using var transaction =
            await BeginSafeTransactionAsync(db);

        try
        {
            Assert.Equal(
                SyntheticDatasetState.Empty,
                await SyntheticDatasetInspector.InspectAsync(db));

            await SyntheticDatasetSeeder.InsertDatasetAsync(db);

            db.ChangeTracker.Clear();

            Assert.Equal(
                SyntheticDatasetState.Complete,
                await SyntheticDatasetInspector.InspectAsync(db));
        }
        finally
        {
            await transaction.RollbackAsync();
        }
    }

    [Fact]
    [Trait("Category", "Database")]
    public async Task CommitDecision_IsIdempotent()
    {
        await using var db = await OpenVerifiedDatabaseAsync();
        await using var transaction =
            await BeginSafeTransactionAsync(db);

        try
        {
            Assert.Equal(
                SyntheticDatasetState.Empty,
                await SyntheticDatasetInspector.InspectAsync(db));

            bool firstInvocation =
                await SyntheticDatasetSeeder.ExecuteCommitDecisionAsync(db);

            Assert.True(firstInvocation);

            db.ChangeTracker.Clear();

            Assert.Equal(
                SyntheticDatasetState.Complete,
                await SyntheticDatasetInspector.InspectAsync(db));

            bool secondInvocation =
                await SyntheticDatasetSeeder.ExecuteCommitDecisionAsync(db);

            Assert.False(secondInvocation);

            db.ChangeTracker.Clear();

            Assert.Equal(
                SyntheticDatasetState.Complete,
                await SyntheticDatasetInspector.InspectAsync(db));
        }
        finally
        {
            await transaction.RollbackAsync();
        }
    }

    [Fact]
    [Trait("Category", "Database")]
    public async Task CommitDecision_RejectsPartialDataset()
    {
        await using var db = await OpenVerifiedDatabaseAsync();
        await using var transaction =
            await BeginSafeTransactionAsync(db);

        try
        {
            Assert.Equal(
                SyntheticDatasetState.Empty,
                await SyntheticDatasetInspector.InspectAsync(db));

            var expected = SyntheticDataset.Customers[0];
            var now = DateTimeOffset.UtcNow;

            db.Customers.Add(new CustomerRecord
            {
                CustomerNumber = expected.CustomerNumber,
                CustomerTypeId = 1,
                CustomerStatusId = 2,
                StatusEffectiveFrom = now,
                CreatedAt = now,
                UpdatedAt = now,
                IndividualCustomer = new IndividualCustomerRecord
                {
                    FirstName = expected.FirstName,
                    LastName = expected.LastName,
                    DateOfBirth = expected.DateOfBirth
                }
            });

            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            Assert.Equal(
                SyntheticDatasetState.Conflict,
                await SyntheticDatasetInspector.InspectAsync(db));

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => SyntheticDatasetSeeder.ExecuteCommitDecisionAsync(db));

            Assert.Contains(
                "conflict",
                exception.Message,
                StringComparison.OrdinalIgnoreCase);

            db.ChangeTracker.Clear();

            Assert.Equal(
                SyntheticDatasetState.Conflict,
                await SyntheticDatasetInspector.InspectAsync(db));
        }
        finally
        {
            await transaction.RollbackAsync();
        }
    }

    [Fact]
    [Trait("Category", "Database")]
    public async Task PartialDataset_IsRejected()
    {
        await using var db = await OpenVerifiedDatabaseAsync();
        await using var transaction =
            await BeginSafeTransactionAsync(db);

        try
        {
            Assert.Equal(
                SyntheticDatasetState.Empty,
                await SyntheticDatasetInspector.InspectAsync(db));

            var expected = SyntheticDataset.Customers[0];
            var now = DateTimeOffset.UtcNow;

            var customer = new CustomerRecord
            {
                CustomerNumber = expected.CustomerNumber,
                CustomerTypeId = 1,
                CustomerStatusId = 2,
                StatusEffectiveFrom = now,
                CreatedAt = now,
                UpdatedAt = now,
                IndividualCustomer = new IndividualCustomerRecord
                {
                    FirstName = expected.FirstName,
                    LastName = expected.LastName,
                    DateOfBirth = expected.DateOfBirth
                }
            };

            db.Customers.Add(customer);
            await db.SaveChangesAsync();

            db.ChangeTracker.Clear();

            Assert.Equal(
                SyntheticDatasetState.Conflict,
                await SyntheticDatasetInspector.InspectAsync(db));
        }
        finally
        {
            await transaction.RollbackAsync();
        }
    }

    [Fact]
    [Trait("Category", "Database")]
    public async Task UnexpectedAccountOwner_IsRejected()
    {
        await using var db = await OpenVerifiedDatabaseAsync();
        await using var transaction =
            await BeginSafeTransactionAsync(db);

        try
        {
            Assert.Equal(
                SyntheticDatasetState.Empty,
                await SyntheticDatasetInspector.InspectAsync(db));

            await SyntheticDatasetSeeder.InsertDatasetAsync(db);

            db.ChangeTracker.Clear();

            Assert.Equal(
                SyntheticDatasetState.Complete,
                await SyntheticDatasetInspector.InspectAsync(db));

            // Add an unauthorized extra ownership relationship.
            // This uses INSERT only; no UPDATE or DELETE privileges.
            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO account.customer_accounts
                    (customer_id, account_id, relationship_role_id,
                     effective_from)
                SELECT c.customer_id,
                       a.account_id,
                       r.relationship_role_id,
                       CURRENT_TIMESTAMP
                FROM customer.customers c
                CROSS JOIN account.accounts a
                CROSS JOIN account.relationship_roles r
                WHERE c.customer_number = 'DEMO0010'
                  AND a.account_number = '9000000001'
                  AND r.role_code = 'JOINT_OWNER'
                """);

            db.ChangeTracker.Clear();

            Assert.Equal(
                SyntheticDatasetState.Conflict,
                await SyntheticDatasetInspector.InspectAsync(db));
        }
        finally
        {
            await transaction.RollbackAsync();
        }
    }
}

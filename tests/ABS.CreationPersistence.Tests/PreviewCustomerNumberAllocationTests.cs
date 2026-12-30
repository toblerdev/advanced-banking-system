using ABS.Infrastructure.Numbering;
using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ABS.CreationPersistence.Tests;

public sealed class PreviewCustomerNumberAllocationTests
{
    [Fact]
    [Trait("Category", "CreationDatabase")]
    public async Task Allocation_WithoutAuthorization_IsDenied()
    {
        string connectionString =
            CreationDatabaseGuard.GetApprovedConnectionString();

        await using var connection =
            new NpgsqlConnection(connectionString);

        await connection.OpenAsync();
        await CreationDatabaseGuard.VerifyDatabaseIdentityAsync(connection);

        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        await using var dbContext = new BankingDbContext(options);

        async Task<(long LastValue, bool IsCalled)> ReadSequenceAsync()
        {
            await using var command = new NpgsqlCommand(
                """
                SELECT last_value, is_called
                FROM configuration.preview_customer_number_seq;
                """,
                connection);

            await using var reader = await command.ExecuteReaderAsync();

            Assert.True(await reader.ReadAsync());

            return (reader.GetInt64(0), reader.GetBoolean(1));
        }

        var before = await ReadSequenceAsync();

        await using var transaction =
            await dbContext.Database.BeginTransactionAsync();

        var allocator = new PreviewCustomerNumberAllocator(
            dbContext,
            "abs_creation_test",
            "abs_creation_test",
            "127.0.0.1",
            5433);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => allocator.AllocateAsync());

        await transaction.RollbackAsync();

        var after = await ReadSequenceAsync();

        Assert.Equal(before, after);
    }

    [Fact]
    [Trait("Category", "CreationDatabase")]
    public async Task Allocation_WithAuthorization_GeneratesUniqueNumbers()
    {
        string connectionString =
            CreationDatabaseGuard.GetApprovedConnectionString();

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await CreationDatabaseGuard.VerifyDatabaseIdentityAsync(connection);

        const string code =
            PreviewDatabaseAuthorizationPreflight.AuthorizationCode;
        const string owner = "ABS-171 sequence allocation test";

        await using (var check = new NpgsqlCommand(
            """
            SELECT COUNT(*)
            FROM configuration.synthetic_data_authorizations
            WHERE dataset_code = @code;
            """, connection))
        {
            check.Parameters.AddWithValue("code", code);
            Assert.Equal(0L, (long)(await check.ExecuteScalarAsync())!);
        }

        bool authorizationInserted = false;

        try
        {
            await using (var insert = new NpgsqlCommand(
                """
                INSERT INTO configuration.synthetic_data_authorizations
                    (dataset_code, is_authorized, authorized_at, authorized_by)
                VALUES (@code, TRUE, NOW(), @owner);
                """, connection))
            {
                insert.Parameters.AddWithValue("code", code);
                insert.Parameters.AddWithValue("owner", owner);
                Assert.Equal(1, await insert.ExecuteNonQueryAsync());
                authorizationInserted = true;
            }

            var options = new DbContextOptionsBuilder<BankingDbContext>()
                .UseNpgsql(connectionString)
                .Options;

            await using var dbContext = new BankingDbContext(options);
            await using var transaction =
                await dbContext.Database.BeginTransactionAsync();

            var allocator = new PreviewCustomerNumberAllocator(
                dbContext,
                "abs_creation_test",
                "abs_creation_test",
                "127.0.0.1",
                5433);

            string first = await allocator.AllocateAsync();
            string second = await allocator.AllocateAsync();

            Assert.Matches(@"^PREVIEW[0-9]{8}$", first);
            Assert.Matches(@"^PREVIEW[0-9]{8}$", second);
            Assert.NotEqual(first, second);

            long firstValue = long.Parse(first["PREVIEW".Length..]);
            long secondValue = long.Parse(second["PREVIEW".Length..]);

            Assert.Equal(firstValue + 1, secondValue);

            await transaction.RollbackAsync();
        }
        finally
        {
            if (authorizationInserted)
            {
                await CreationDatabaseGuard.VerifyDatabaseIdentityAsync(
                    connection);

                await using var delete = new NpgsqlCommand(
                    """
                    DELETE FROM configuration.synthetic_data_authorizations
                    WHERE dataset_code = @code
                      AND is_authorized = TRUE
                      AND authorized_by = @owner;
                    """, connection);

                delete.Parameters.AddWithValue("code", code);
                delete.Parameters.AddWithValue("owner", owner);

                Assert.Equal(1, await delete.ExecuteNonQueryAsync());
            }
        }

        await using var verify = new NpgsqlCommand(
            """
            SELECT COUNT(*)
            FROM configuration.synthetic_data_authorizations
            WHERE dataset_code = @code;
            """, connection);

        verify.Parameters.AddWithValue("code", code);
        Assert.Equal(0L, (long)(await verify.ExecuteScalarAsync())!);
    }
}

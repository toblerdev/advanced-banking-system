using Npgsql;

namespace ABS.CreationPersistence.Tests;

public sealed class CreationDatabaseConnectivityTests
{
    [Fact]
    [Trait("Category", "CreationDatabase")]
    public async Task ApprovedDatabase_ConnectionIdentityIsVerified()
    {
        string connectionString =
            CreationDatabaseGuard.GetApprovedConnectionString();

        await using var connection =
            new NpgsqlConnection(connectionString);

        await connection.OpenAsync();

        await CreationDatabaseGuard.VerifyDatabaseIdentityAsync(
            connection);
    }
}

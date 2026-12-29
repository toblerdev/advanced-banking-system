using Microsoft.Extensions.Configuration;
using Npgsql;

namespace ABS.CreationPersistence.Tests;

internal static class CreationDatabaseGuard
{
    internal static string GetApprovedConnectionString()
    {
        if (Environment.GetEnvironmentVariable(
                "ABS_RUN_CREATION_DATABASE_TESTS") != "YES")
        {
            throw new InvalidOperationException(
                "Explicit creation database-test opt-in is required.");
        }

        var configuration = new ConfigurationBuilder()
            .AddUserSecrets(
                "30e7fa79-d605-47a4-bb2b-a8292612ab28")
            .Build();

        string connectionString =
            configuration["ConnectionStrings:AbsCreationTest"]
            ?? throw new InvalidOperationException(
                "Isolated creation database connection is missing.");

        var settings =
            new NpgsqlConnectionStringBuilder(connectionString);

        if (settings.Host != "127.0.0.1" ||
            settings.Port != 5433 ||
            settings.Database != "abs_creation_test" ||
            settings.Username != "abs_creation_test")
        {
            throw new InvalidOperationException(
                "Database connection is not an approved creation-test target.");
        }

        return connectionString;
    }

    internal static async Task VerifyDatabaseIdentityAsync(
        NpgsqlConnection connection,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connection);

        if (connection.State != System.Data.ConnectionState.Open)
        {
            throw new InvalidOperationException(
                "Database connection must be open for identity verification.");
        }

        await using var command = connection.CreateCommand();

        command.CommandText =
            "SELECT current_database(), current_user, inet_server_port()";

        await using var reader =
            await command.ExecuteReaderAsync(cancellationToken);

        if (!await reader.ReadAsync(cancellationToken) ||
            reader.GetString(0) != "abs_creation_test" ||
            reader.GetString(1) != "abs_creation_test" ||
            reader.GetInt32(2) != 5433)
        {
            throw new InvalidOperationException(
                "Actual database identity verification failed.");
        }
    }
}

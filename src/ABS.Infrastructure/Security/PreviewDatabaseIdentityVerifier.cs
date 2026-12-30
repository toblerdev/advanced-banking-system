using Npgsql;

namespace ABS.Infrastructure.Security;

/// <summary>
/// Verifies the connected PostgreSQL identity.
/// This check alone does not establish synthetic-data isolation.
/// </summary>
public sealed class PreviewDatabaseIdentityVerifier
{
    public async Task<bool> VerifyAsync(
        string connectionString,
        string expectedDatabase,
        string expectedRole,
        string expectedHost,
        int expectedPort,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(connectionString) ||
            string.IsNullOrWhiteSpace(expectedDatabase) ||
            string.IsNullOrWhiteSpace(expectedRole) ||
            string.IsNullOrWhiteSpace(expectedHost) ||
            expectedPort is < 1 or > 65535)
        {
            return false;
        }

        try
        {
            var settings = new NpgsqlConnectionStringBuilder(
                connectionString);

            if (!string.Equals(
                    settings.Database,
                    expectedDatabase,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    settings.Username,
                    expectedRole,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    settings.Host,
                    expectedHost,
                    StringComparison.Ordinal) ||
                settings.Port != expectedPort)
            {
                return false;
            }

            await using var connection =
                new NpgsqlConnection(connectionString);

            await connection.OpenAsync(cancellationToken);

            const string sql = """
                SELECT current_database(),
                       current_user,
                       inet_server_port();
                """;

            await using var command =
                new NpgsqlCommand(sql, connection);

            await using var reader =
                await command.ExecuteReaderAsync(cancellationToken);

            if (!await reader.ReadAsync(cancellationToken))
            {
                return false;
            }

            return string.Equals(
                       reader.GetString(0),
                       expectedDatabase,
                       StringComparison.Ordinal) &&
                   string.Equals(
                       reader.GetString(1),
                       expectedRole,
                       StringComparison.Ordinal) &&
                   !reader.IsDBNull(2) &&
                   reader.GetInt32(2) == expectedPort;
        }
        catch (Exception exception) when (
            exception is ArgumentException or
            NpgsqlException or
            InvalidOperationException or
            TimeoutException)
        {
            return false;
        }
    }
}

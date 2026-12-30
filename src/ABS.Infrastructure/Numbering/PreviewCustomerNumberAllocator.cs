using System.Data;
using System.Globalization;
using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace ABS.Infrastructure.Numbering;

/// <summary>
/// Allocates synthetic customer numbers using a PostgreSQL sequence.
/// Must be invoked only after preview creation authorization succeeds.
/// </summary>
public sealed class PreviewCustomerNumberAllocator(
    BankingDbContext dbContext,
    PreviewDatabaseIdentity identity)
{
    private const long MaximumSequenceValue = 99999999;

    private readonly BankingDbContext _dbContext =
        dbContext ?? throw new ArgumentNullException(nameof(dbContext));

    private readonly PreviewDatabaseIdentity _identity =
        identity ?? throw new ArgumentNullException(nameof(identity));

    public PreviewCustomerNumberAllocator(
        BankingDbContext dbContext,
        string expectedDatabase,
        string expectedRole,
        string expectedHost,
        int expectedPort)
        : this(
            dbContext,
            new PreviewDatabaseIdentity(
                expectedDatabase,
                expectedRole,
                expectedHost,
                expectedPort))
    {
    }

    public async Task<string> AllocateAsync(
        CancellationToken cancellationToken = default)
    {
        var currentTransaction =
            _dbContext.Database.CurrentTransaction
            ?? throw new InvalidOperationException(
                "Preview numbering requires an active transaction.");

        var connection = _dbContext.Database.GetDbConnection();

        if (connection is not NpgsqlConnection npgsqlConnection)
        {
            throw new InvalidOperationException(
                "Preview numbering requires PostgreSQL.");
        }

        bool openedHere =
            npgsqlConnection.State != ConnectionState.Open;

        if (openedHere)
        {
            await npgsqlConnection.OpenAsync(cancellationToken);
        }

        try
        {
            var npgsqlTransaction =
                (NpgsqlTransaction)currentTransaction.GetDbTransaction();

            var settings = new NpgsqlConnectionStringBuilder(
                npgsqlConnection.ConnectionString);

            if (!string.Equals(settings.Database, _identity.Database,
                    StringComparison.Ordinal) ||
                !string.Equals(settings.Username, _identity.Role,
                    StringComparison.Ordinal) ||
                !string.Equals(settings.Host, _identity.Host,
                    StringComparison.Ordinal) ||
                settings.Port != _identity.Port)
            {
                throw new UnauthorizedAccessException(
                    "Preview database connection identity mismatch.");
            }

            await using (var identityCommand = new NpgsqlCommand(
                """
                SELECT current_database(),
                       current_user,
                       inet_server_port();
                """,
                npgsqlConnection,
                npgsqlTransaction))
            await using (var reader =
                await identityCommand.ExecuteReaderAsync(cancellationToken))
            {
                if (!await reader.ReadAsync(cancellationToken) ||
                    reader.GetString(0) != _identity.Database ||
                    reader.GetString(1) != _identity.Role ||
                    reader.IsDBNull(2) ||
                    reader.GetInt32(2) != _identity.Port)
                {
                    throw new UnauthorizedAccessException(
                        "Preview database server identity mismatch.");
                }
            }

            await using (var authorizationCommand = new NpgsqlCommand(
                """
                SELECT 1
                FROM configuration.synthetic_data_authorizations
                WHERE dataset_code = @code
                  AND is_authorized = TRUE
                  AND length(btrim(authorized_by)) > 0
                FOR SHARE;
                """,
                npgsqlConnection,
                npgsqlTransaction))
            {
                authorizationCommand.Parameters.AddWithValue(
                    "code",
                    PreviewDatabaseAuthorizationPreflight.AuthorizationCode);

                if (await authorizationCommand.ExecuteScalarAsync(
                    cancellationToken) is null)
                {
                    throw new UnauthorizedAccessException(
                        "Preview customer numbering is not authorized.");
                }
            }

            await using var command = new NpgsqlCommand(
                """
                SELECT nextval(
                    'configuration.preview_customer_number_seq'::regclass
                );
                """,
                npgsqlConnection,
                npgsqlTransaction);

            long value = Convert.ToInt64(
                await command.ExecuteScalarAsync(cancellationToken),
                CultureInfo.InvariantCulture);

            return Format(value);
        }
        finally
        {
            if (openedHere)
            {
                await npgsqlConnection.CloseAsync();
            }
        }
    }

    public static string Format(long sequenceValue)
    {
        if (sequenceValue is < 1 or > MaximumSequenceValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(sequenceValue));
        }

        return $"PREVIEW{sequenceValue:D8}";
    }
}

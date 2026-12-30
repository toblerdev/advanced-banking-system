using ABS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ABS.Infrastructure.Security;

/// <summary>
/// Read-only checks required before considering preview creation.
/// These checks do not establish database isolation or authorize writes.
/// </summary>
public sealed class PreviewDatabaseAuthorizationPreflight
{
    public const string AuthorizationCode = "ABS_PREVIEW_CREATE_V1";

    private const string RequiredMigration =
        "20261224060040_AddSyntheticDataAuthorization";

    public async Task<bool> VerifyAsync(
        BankingDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        try
        {
            string[] applied =
                (await dbContext.Database.GetAppliedMigrationsAsync(
                    cancellationToken)).ToArray();

            if (!applied.Contains(
                    RequiredMigration,
                    StringComparer.Ordinal))
            {
                return false;
            }

            string[] pending =
                (await dbContext.Database.GetPendingMigrationsAsync(
                    cancellationToken)).ToArray();

            if (pending.Length != 0)
            {
                return false;
            }

            return await dbContext.SyntheticDataAuthorizations
                .AsNoTracking()
                .AnyAsync(
                    authorization =>
                        authorization.DatasetCode == AuthorizationCode &&
                        authorization.IsAuthorized &&
                        authorization.AuthorizedBy != "",
                    cancellationToken);
        }
        catch (Exception exception) when (
            exception is DbUpdateException or
            InvalidOperationException or
            Npgsql.NpgsqlException or
            TimeoutException)
        {
            return false;
        }
    }
}

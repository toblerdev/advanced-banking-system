using ABS.Domain.Entities;
using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Persistence.Mappers;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ABS.CreationPersistence.Tests;

internal static class AccountCreationReferenceFixture
{
    internal sealed record References(
        long AccountProductId,
        long RelationshipRoleId,
        string ProductCode,
        string RoleCode);

    internal static async Task<References> CreateAsync(
        BankingDbContext db,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        await VerifyDatabaseAsync(db, cancellationToken);

        DateTimeOffset timestamp = DateTimeOffset.UtcNow;
        string suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();

        AccountProduct product = AccountProduct.Create(
            accountTypeId: 1L,
            productCode: $"TST{suffix}",
            description: "ABS account creation integration test checking",
            currencyCode: "USD",
            timestamp: timestamp,
            minimumOpeningDeposit: 0.00m,
            minimumBalance: 0.00m,
            allowIndividualCustomers: true,
            isAssignable: true);

        RelationshipRole role = RelationshipRole.Create(
            roleCode: $"TST_{suffix}",
            description: "ABS account creation integration test primary owner",
            timestamp: timestamp,
            isPrimaryOwner: true,
            canViewBalance: true,
            canViewTransactions: true,
            canDeposit: true,
            canWithdraw: true,
            isAssignable: true);

        var productRecord = AccountProductMapper.ToRecord(product);
        var roleRecord = RelationshipRoleMapper.ToRecord(role);

        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);

        db.AccountProducts.Add(productRecord);
        db.RelationshipRoles.Add(roleRecord);

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new References(
            productRecord.AccountProductId,
            roleRecord.RelationshipRoleId,
            productRecord.ProductCode,
            roleRecord.RoleCode);
    }

    internal static async Task CleanupAsync(
        BankingDbContext db,
        References references,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(references);

        await VerifyDatabaseAsync(db, cancellationToken);

        var product = await db.AccountProducts.SingleOrDefaultAsync(
            x => x.AccountProductId == references.AccountProductId &&
                 x.ProductCode == references.ProductCode,
            cancellationToken);

        var role = await db.RelationshipRoles.SingleOrDefaultAsync(
            x => x.RelationshipRoleId == references.RelationshipRoleId &&
                 x.RoleCode == references.RoleCode,
            cancellationToken);

        if (product is null || role is null)
        {
            throw new InvalidOperationException(
                "Fixture cleanup refused: reference identity mismatch.");
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);

        db.AccountProducts.Remove(product);
        db.RelationshipRoles.Remove(role);

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static async Task VerifyDatabaseAsync(
        BankingDbContext db,
        CancellationToken cancellationToken)
    {
        string approvedConnectionString =
            CreationDatabaseGuard.GetApprovedConnectionString();

        string actualConnectionString =
            db.Database.GetConnectionString()
            ?? throw new InvalidOperationException(
                "Database connection string is unavailable.");

        var approved = new NpgsqlConnectionStringBuilder(
            approvedConnectionString);

        var actual = new NpgsqlConnectionStringBuilder(
            actualConnectionString);

        if (approved.Host != actual.Host ||
            approved.Port != actual.Port ||
            approved.Database != actual.Database ||
            approved.Username != actual.Username)
        {
            throw new InvalidOperationException(
                "Fixture database does not match approved test database.");
        }

        var connection = db.Database.GetDbConnection();

        await db.Database.OpenConnectionAsync(cancellationToken);

        try
        {
            await CreationDatabaseGuard.VerifyDatabaseIdentityAsync(
                (NpgsqlConnection)connection);
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }
}

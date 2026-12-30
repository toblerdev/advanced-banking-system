using ABS.Application.Interfaces;
using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Repositories;
using ABS.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ABS.CreationPersistence.Tests;

public sealed class PreviewGeneratedCustomerIdentityTests
{
    [Fact]
    [Trait("Category", "CreationDatabase")]
    public async Task GeneratedCreation_WithWrongDatabaseIdentity_IsDenied()
    {
        string connectionString =
            CreationDatabaseGuard.GetApprovedConnectionString();

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await CreationDatabaseGuard.VerifyDatabaseIdentityAsync(connection);

        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        await using var dbContext = new BankingDbContext(options);

        var wrongIdentity = new PreviewDatabaseIdentity(
            "wrong_database",
            "abs_creation_test",
            "127.0.0.1",
            5433);

        var persistence = new PreviewCustomerCreationPersistence(
            dbContext,
            wrongIdentity);

        DateTimeOffset timestamp = DateTimeOffset.UtcNow;

        var audit = new CreationAuditContext(
            1,
            "ABS-171 identity mismatch test",
            Guid.NewGuid(),
            timestamp);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => persistence.CreateIndividualWithGeneratedNumberAsync(
                "Identity",
                null,
                "Mismatch",
                new DateOnly(1990, 1, 15),
                DateOnly.FromDateTime(timestamp.UtcDateTime),
                audit));
    }
}

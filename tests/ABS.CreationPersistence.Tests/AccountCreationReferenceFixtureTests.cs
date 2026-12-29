using ABS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ABS.CreationPersistence.Tests;

public sealed class AccountCreationReferenceFixtureTests
{
    [Fact]
    [Trait("Category", "CreationDatabase")]
    public async Task ReferenceFixture_CreatesAndCleansUpReferences()
    {
        string connectionString =
            CreationDatabaseGuard.GetApprovedConnectionString();

        await using (var connection = new NpgsqlConnection(connectionString))
        {
            await connection.OpenAsync();
            await CreationDatabaseGuard.VerifyDatabaseIdentityAsync(connection);
        }

        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        AccountCreationReferenceFixture.References references;

        await using (var createContext = new BankingDbContext(options))
        {
            references =
                await AccountCreationReferenceFixture.CreateAsync(createContext);
        }

        Assert.True(references.AccountProductId > 0);
        Assert.True(references.RelationshipRoleId > 0);

        await using (var verifyContext = new BankingDbContext(options))
        {
            Assert.True(await verifyContext.AccountProducts.AnyAsync(
                x => x.AccountProductId == references.AccountProductId));

            Assert.True(await verifyContext.RelationshipRoles.AnyAsync(
                x => x.RelationshipRoleId == references.RelationshipRoleId));
        }

        await using (var cleanupContext = new BankingDbContext(options))
        {
            await AccountCreationReferenceFixture.CleanupAsync(
                cleanupContext,
                references);
        }

        await using (var finalContext = new BankingDbContext(options))
        {
            Assert.False(await finalContext.AccountProducts.AnyAsync(
                x => x.AccountProductId == references.AccountProductId));

            Assert.False(await finalContext.RelationshipRoles.AnyAsync(
                x => x.RelationshipRoleId == references.RelationshipRoleId));
        }
    }
}

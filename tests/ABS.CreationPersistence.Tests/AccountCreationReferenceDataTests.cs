using ABS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ABS.CreationPersistence.Tests;

public sealed class AccountCreationReferenceDataTests
{
    [Fact]
    [Trait("Category", "CreationDatabase")]
    public async Task ReportEligibleAccountCreationReferences()
    {
        string connectionString =
            CreationDatabaseGuard.GetApprovedConnectionString();

        await using (var connection =
            new NpgsqlConnection(connectionString))
        {
            await connection.OpenAsync();
            await CreationDatabaseGuard.VerifyDatabaseIdentityAsync(
                connection);
        }

        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        await using var db = new BankingDbContext(options);

        var products = await db.AccountProducts
            .AsNoTracking()
            .Where(x => x.IsAssignable &&
                        x.AllowIndividualCustomers)
            .Select(x => new
            {
                x.AccountProductId,
                x.ProductCode,
                x.EffectiveFrom
            })
            .ToListAsync();

        var roles = await db.RelationshipRoles
            .AsNoTracking()
            .Where(x => x.IsAssignable && x.IsPrimaryOwner)
            .Select(x => new
            {
                x.RelationshipRoleId,
                x.RoleCode,
                x.EffectiveFrom
            })
            .ToListAsync();

        var customers = await db.Customers
            .AsNoTracking()
            .Where(x =>
                (x.CustomerStatusId == 1 ||
                 x.CustomerStatusId == 2) &&
                x.CustomerTypeId == 1 &&
                x.IndividualCustomer != null)
            .CountAsync();

        Console.WriteLine(
            $"Eligible account products: {products.Count}");
        Console.WriteLine(
            $"Eligible primary-owner roles: {roles.Count}");
        Console.WriteLine(
            $"Eligible individual customers: {customers}");

        foreach (var product in products)
        {
            Console.WriteLine(
                $"Product {product.AccountProductId}: " +
                $"{product.ProductCode.TrimEnd()}");
        }

        foreach (var role in roles)
        {
            Console.WriteLine(
                $"Role {role.RelationshipRoleId}: {role.RoleCode}");
        }

        // Diagnostic only: missing reference data is reported,
        // not treated as a persistence implementation failure.
        Console.WriteLine(
            $"Reference readiness: products={products.Count}, " +
            $"roles={roles.Count}, customers={customers}");

    }
}

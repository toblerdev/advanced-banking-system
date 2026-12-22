using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Persistence.Models.Account;
using ABS.Infrastructure.Persistence.Models.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace ABS.UnitTests;

public sealed class AccountProductPersistenceTests
{
    private static BankingDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql("Host=localhost;Database=abs_metadata_only")
            .Options;

        return new BankingDbContext(options);
    }

    [Fact]
    public void Product_UsesExpectedTableAndGeneratedIdentity()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(AccountProductRecord));

        Assert.NotNull(entity);
        Assert.Equal("account", entity.GetSchema());
        Assert.Equal("account_products", entity.GetTableName());

        var key = entity.FindPrimaryKey();
        Assert.NotNull(key);
        Assert.Equal(
            nameof(AccountProductRecord.AccountProductId),
            Assert.Single(key.Properties).Name);

        var id = entity.FindProperty(
            nameof(AccountProductRecord.AccountProductId));

        Assert.NotNull(id);
        Assert.Equal(ValueGenerated.OnAdd, id.ValueGenerated);
        Assert.Equal("bigint", id.GetColumnType());
    }

    [Fact]
    public void ProductCode_IsUniqueAndFixedWidth()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(AccountProductRecord));

        Assert.NotNull(entity);

        var code = entity.FindProperty(
            nameof(AccountProductRecord.ProductCode));

        Assert.NotNull(code);
        Assert.Equal("character(20)", code.GetColumnType());
        Assert.False(code.IsNullable);

        Assert.Contains(
            entity.GetIndexes(),
            index => index.IsUnique &&
                index.Properties.Count == 1 &&
                index.Properties[0].Name ==
                    nameof(AccountProductRecord.ProductCode));
    }

    [Fact]
    public void Product_HasRestrictiveAccountTypeAndCurrencyReferences()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(AccountProductRecord));

        Assert.NotNull(entity);

        Assert.Contains(
            entity.GetForeignKeys(),
            fk => fk.PrincipalEntityType.ClrType ==
                    typeof(AccountTypeRecord) &&
                fk.DeleteBehavior == DeleteBehavior.Restrict);

        Assert.Contains(
            entity.GetForeignKeys(),
            fk => fk.PrincipalEntityType.ClrType ==
                    typeof(CurrencyRecord) &&
                fk.DeleteBehavior == DeleteBehavior.Restrict);
    }

    [Fact]
    public void MonetaryRequirements_UseNumeric19Scale4()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(AccountProductRecord));

        Assert.NotNull(entity);

        foreach (var name in new[]
        {
            nameof(AccountProductRecord.MinimumOpeningDeposit),
            nameof(AccountProductRecord.MinimumBalance)
        })
        {
            var property = entity.FindProperty(name);
            Assert.NotNull(property);
            Assert.Equal("numeric(19,4)", property.GetColumnType());
            Assert.False(property.IsNullable);
        }
    }

    [Fact]
    public void ConfigurationOverrides_RemainNullable()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(AccountProductRecord));

        Assert.NotNull(entity);

        foreach (var name in new[]
        {
            nameof(AccountProductRecord.MaxJointOwners),
            nameof(AccountProductRecord.MaxCoBorrowers),
            nameof(AccountProductRecord.DormancyEnabled),
            nameof(AccountProductRecord.DormancyThresholdDays),
            nameof(AccountProductRecord.AllowDormantDeposits),
            nameof(AccountProductRecord.RequireDormancyReactivation)
        })
        {
            var property = entity.FindProperty(name);
            Assert.NotNull(property);
            Assert.True(property.IsNullable);
        }
    }

    [Fact]
    public void LifecycleTimestamps_UseUtcTimestampColumns()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(AccountProductRecord));

        Assert.NotNull(entity);

        foreach (var name in new[]
        {
            nameof(AccountProductRecord.EffectiveFrom),
            nameof(AccountProductRecord.CreatedAt),
            nameof(AccountProductRecord.UpdatedAt)
        })
        {
            var property = entity.FindProperty(name);
            Assert.NotNull(property);

            Assert.Equal(
                "timestamp(6) with time zone",
                property.GetColumnType());

            Assert.False(property.IsNullable);
        }
    }
}

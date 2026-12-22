using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Persistence.Models.Account;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace ABS.UnitTests;

public sealed class AccountPersistenceTests
{
    private static BankingDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql("Host=localhost;Database=abs_metadata_only")
            .Options;

        return new BankingDbContext(options);
    }

    [Fact]
    public void Account_UsesExpectedTableAndGeneratedIdentity()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(typeof(AccountRecord));
        Assert.NotNull(entity);

        Assert.Equal("account", entity.GetSchema());
        Assert.Equal("accounts", entity.GetTableName());

        var key = entity.FindPrimaryKey();
        Assert.NotNull(key);

        Assert.Equal(
            nameof(AccountRecord.AccountId),
            Assert.Single(key.Properties).Name);

        var id = entity.FindProperty(nameof(AccountRecord.AccountId));
        Assert.NotNull(id);

        Assert.Equal(ValueGenerated.OnAdd, id.ValueGenerated);
        Assert.Equal("bigint", id.GetColumnType());
    }

    [Fact]
    public void AccountNumber_PreservesLeadingZerosAndIsUnique()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(typeof(AccountRecord));
        Assert.NotNull(entity);

        var number = entity.FindProperty(
            nameof(AccountRecord.AccountNumber));

        Assert.NotNull(number);
        Assert.Equal("character varying(20)", number.GetColumnType());
        Assert.False(number.IsNullable);

        Assert.Contains(
            entity.GetIndexes(),
            index => index.IsUnique &&
                index.Properties.Count == 1 &&
                index.Properties[0].Name ==
                    nameof(AccountRecord.AccountNumber));
    }

    [Fact]
    public void Account_HasRestrictiveCompositeProductCurrencyReference()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(typeof(AccountRecord));
        Assert.NotNull(entity);

        Assert.Contains(
            entity.GetForeignKeys(),
            fk =>
                fk.PrincipalEntityType.ClrType ==
                    typeof(AccountProductRecord) &&
                fk.DeleteBehavior == DeleteBehavior.Restrict &&
                fk.Properties.Select(p => p.Name).SequenceEqual(
                    new[]
                    {
                        nameof(AccountRecord.AccountProductId),
                        nameof(AccountRecord.CurrencyId)
                    }) &&
                fk.PrincipalKey.Properties.Select(p => p.Name)
                    .SequenceEqual(
                        new[]
                        {
                            nameof(AccountProductRecord.AccountProductId),
                            nameof(AccountProductRecord.CurrencyId)
                        }));
    }

    [Fact]
    public void Product_HasCompositeAlternateKeyForCurrencyIntegrity()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(AccountProductRecord));

        Assert.NotNull(entity);

        Assert.Contains(
            entity.GetKeys(),
            key => key.Properties.Select(p => p.Name).SequenceEqual(
                new[]
                {
                    nameof(AccountProductRecord.AccountProductId),
                    nameof(AccountProductRecord.CurrencyId)
                }));
    }

    [Fact]
    public void AccountStatus_UsesRestrictiveReference()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(typeof(AccountRecord));
        Assert.NotNull(entity);

        Assert.Contains(
            entity.GetForeignKeys(),
            fk =>
                fk.PrincipalEntityType.ClrType ==
                    typeof(AccountStatusRecord) &&
                fk.DeleteBehavior == DeleteBehavior.Restrict &&
                fk.Properties.Count == 1 &&
                fk.Properties[0].Name ==
                    nameof(AccountRecord.AccountStatusId));
    }

    [Fact]
    public void CurrentBalance_UsesNumeric19Scale4()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(typeof(AccountRecord));
        Assert.NotNull(entity);

        var balance = entity.FindProperty(
            nameof(AccountRecord.CurrentBalance));

        Assert.NotNull(balance);
        Assert.Equal("numeric(19,4)", balance.GetColumnType());
        Assert.False(balance.IsNullable);
    }

    [Fact]
    public void LifecycleTimestamps_UseUtcTimestampColumns()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(typeof(AccountRecord));
        Assert.NotNull(entity);

        foreach (var name in new[]
        {
            nameof(AccountRecord.StatusEffectiveFrom),
            nameof(AccountRecord.ProductEffectiveFrom),
            nameof(AccountRecord.CreatedAt),
            nameof(AccountRecord.UpdatedAt)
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

using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Persistence.Models.Account;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Xunit;

namespace ABS.UnitTests;

public sealed class RelationshipPersistenceTests
{
    private static BankingDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql(
                "Host=localhost;Database=abs_metadata_only;Username=unused")
            .Options;

        return new BankingDbContext(options);
    }

    [Theory]
    [InlineData(typeof(RelationshipRoleRecord), "relationship_roles")]
    [InlineData(typeof(CustomerAccountRecord), "customer_accounts")]
    public void RelationshipEntities_UseAccountSchema(
        Type recordType,
        string expectedTable)
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(recordType);

        Assert.NotNull(entity);
        Assert.Equal("account", entity.GetSchema());
        Assert.Equal(expectedTable, entity.GetTableName());
    }

    [Fact]
    public void RelationshipRole_HasBankGeneratedPrimaryKey()
    {
        using var context = CreateContext();
        var entity = context.Model.FindEntityType(
            typeof(RelationshipRoleRecord))!;

        var key = entity.FindPrimaryKey()!;

        Assert.Single(key.Properties);
        Assert.Equal(
            nameof(RelationshipRoleRecord.RelationshipRoleId),
            key.Properties[0].Name);

        Assert.Equal(
            ValueGenerated.OnAdd,
            key.Properties[0].ValueGenerated);
    }

    [Fact]
    public void RelationshipRole_CodeIsUnique()
    {
        using var context = CreateContext();
        var entity = context.Model.FindEntityType(
            typeof(RelationshipRoleRecord))!;

        Assert.Contains(
            entity.GetIndexes(),
            index => index.IsUnique &&
                index.Properties.Count == 1 &&
                index.Properties[0].Name ==
                    nameof(RelationshipRoleRecord.RoleCode));
    }

    [Fact]
    public void RelationshipRole_HasOwnershipExclusivityConstraint()
    {
        using var context = CreateContext();
        var designTimeModel = context.GetService<IDesignTimeModel>().Model;
        var entity = designTimeModel.FindEntityType(
            typeof(RelationshipRoleRecord))!;

        Assert.Contains(
            entity.GetCheckConstraints(),
            constraint =>
                constraint.Name ==
                "ck_relationship_roles_ownership_exclusive" &&
                constraint.Sql.Contains("is_primary_owner") &&
                constraint.Sql.Contains("is_co_borrower"));
    }

    [Fact]
    public void CustomerAccount_HasCompositePrimaryKey()
    {
        using var context = CreateContext();
        var entity = context.Model.FindEntityType(
            typeof(CustomerAccountRecord))!;

        var properties = entity.FindPrimaryKey()!
            .Properties.Select(property => property.Name).ToArray();

        Assert.Equal(
            new[]
            {
                nameof(CustomerAccountRecord.CustomerId),
                nameof(CustomerAccountRecord.AccountId)
            },
            properties);

        Assert.All(
            entity.FindPrimaryKey()!.Properties,
            property => Assert.Equal(
                ValueGenerated.Never,
                property.ValueGenerated));
    }

    [Fact]
    public void CustomerAccount_HasThreeRestrictiveForeignKeys()
    {
        using var context = CreateContext();
        var entity = context.Model.FindEntityType(
            typeof(CustomerAccountRecord))!;

        var foreignKeys = entity.GetForeignKeys().ToArray();

        Assert.Equal(3, foreignKeys.Length);
        Assert.All(
            foreignKeys,
            foreignKey => Assert.Equal(
                DeleteBehavior.Restrict,
                foreignKey.DeleteBehavior));

        Assert.Contains(
            foreignKeys,
            foreignKey =>
                foreignKey.PrincipalEntityType.ClrType.Name ==
                "CustomerRecord" &&
                foreignKey.Properties.Single().Name ==
                nameof(CustomerAccountRecord.CustomerId));

        Assert.Contains(
            foreignKeys,
            foreignKey =>
                foreignKey.PrincipalEntityType.ClrType ==
                typeof(AccountRecord) &&
                foreignKey.Properties.Single().Name ==
                nameof(CustomerAccountRecord.AccountId));

        Assert.Contains(
            foreignKeys,
            foreignKey =>
                foreignKey.PrincipalEntityType.ClrType ==
                typeof(RelationshipRoleRecord) &&
                foreignKey.Properties.Single().Name ==
                nameof(CustomerAccountRecord.RelationshipRoleId));
    }

    [Fact]
    public void CustomerAccount_HasAccountAndRoleIndexes()
    {
        using var context = CreateContext();
        var entity = context.Model.FindEntityType(
            typeof(CustomerAccountRecord))!;

        var indexedProperties = entity.GetIndexes()
            .Select(index => index.Properties
                .Select(property => property.Name)
                .ToArray())
            .ToArray();

        Assert.Contains(
            indexedProperties,
            properties => properties.SequenceEqual(
                new[] { nameof(CustomerAccountRecord.AccountId) }));

        Assert.Contains(
            indexedProperties,
            properties => properties.SequenceEqual(
                new[] { nameof(CustomerAccountRecord.RelationshipRoleId) }));
    }

    [Fact]
    public void CustomerAccount_EffectiveDateUsesUtcTimestamp()
    {
        using var context = CreateContext();
        var entity = context.Model.FindEntityType(
            typeof(CustomerAccountRecord))!;

        var property = entity.FindProperty(
            nameof(CustomerAccountRecord.EffectiveFrom))!;

        Assert.Equal(
            "timestamp(6) with time zone",
            property.GetColumnType());

        Assert.False(property.IsNullable);
    }
}

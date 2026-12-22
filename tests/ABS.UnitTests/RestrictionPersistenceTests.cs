using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Persistence.Models.Account;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace ABS.UnitTests;

public sealed class RestrictionPersistenceTests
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
    [InlineData(typeof(RestrictionTypeRecord), "restriction_types")]
    [InlineData(typeof(AccountRestrictionRecord), "account_restrictions")]
    public void RestrictionEntities_UseAccountSchema(
        Type recordType,
        string expectedTable)
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(recordType);

        Assert.NotNull(entity);
        Assert.Equal("account", entity.GetSchema());
        Assert.Equal(expectedTable, entity.GetTableName());
    }

    [Theory]
    [InlineData(typeof(RestrictionTypeRecord), "RestrictionTypeId")]
    [InlineData(typeof(AccountRestrictionRecord), "AccountRestrictionId")]
    public void RestrictionEntities_HaveGeneratedPrimaryKeys(
        Type recordType,
        string expectedProperty)
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(recordType)!;
        var key = entity.FindPrimaryKey()!;

        Assert.Single(key.Properties);
        Assert.Equal(expectedProperty, key.Properties[0].Name);
        Assert.Equal(ValueGenerated.OnAdd, key.Properties[0].ValueGenerated);
    }

    [Fact]
    public void RestrictionType_CodeIsUnique()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(RestrictionTypeRecord))!;

        Assert.Contains(
            entity.GetIndexes(),
            index => index.IsUnique &&
                index.Properties.Count == 1 &&
                index.Properties[0].Name ==
                    nameof(RestrictionTypeRecord.RestrictionCode));
    }

    [Fact]
    public void RestrictionType_RequiresAtLeastOneBlockingFlag()
    {
        using var context = CreateContext();

        var model = context.GetService<IDesignTimeModel>().Model;
        var entity = model.FindEntityType(
            typeof(RestrictionTypeRecord))!;

        Assert.Contains(
            entity.GetCheckConstraints(),
            constraint =>
                constraint.Name == "ck_restriction_types_blocking_flags" &&
                constraint.Sql.Contains("block_deposits") &&
                constraint.Sql.Contains("block_withdrawals") &&
                constraint.Sql.Contains("block_transfers_in") &&
                constraint.Sql.Contains("block_transfers_out") &&
                constraint.Sql.Contains("block_account_closure") &&
                constraint.Sql.Contains("block_ownership_changes") &&
                constraint.Sql.Contains(">= 1"));
    }

    [Fact]
    public void RestrictionType_EnforcesLifecycleChronology()
    {
        using var context = CreateContext();

        var model = context.GetService<IDesignTimeModel>().Model;
        var entity = model.FindEntityType(
            typeof(RestrictionTypeRecord))!;

        Assert.Contains(
            entity.GetCheckConstraints(),
            constraint =>
                constraint.Name == "ck_restriction_types_timestamp_order" &&
                constraint.Sql.Contains("created_at <= effective_from") &&
                constraint.Sql.Contains("effective_from <= updated_at"));
    }

    [Fact]
    public void RestrictionType_HasSevenRequiredBooleanProperties()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(RestrictionTypeRecord))!;

        string[] properties =
        {
            nameof(RestrictionTypeRecord.BlockDeposits),
            nameof(RestrictionTypeRecord.BlockWithdrawals),
            nameof(RestrictionTypeRecord.BlockTransfersIn),
            nameof(RestrictionTypeRecord.BlockTransfersOut),
            nameof(RestrictionTypeRecord.BlockAccountClosure),
            nameof(RestrictionTypeRecord.BlockOwnershipChanges),
            nameof(RestrictionTypeRecord.IsAssignable)
        };

        foreach (var name in properties)
        {
            var property = entity.FindProperty(name)!;

            Assert.Equal("boolean", property.GetColumnType());
            Assert.False(property.IsNullable);
        }
    }

    [Fact]
    public void AccountRestriction_HasTwoRestrictiveForeignKeys()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(AccountRestrictionRecord))!;

        var foreignKeys = entity.GetForeignKeys().ToArray();

        Assert.Equal(2, foreignKeys.Length);

        Assert.All(
            foreignKeys,
            foreignKey => Assert.Equal(
                DeleteBehavior.Restrict,
                foreignKey.DeleteBehavior));

        Assert.Contains(
            foreignKeys,
            foreignKey =>
                foreignKey.PrincipalEntityType.ClrType ==
                    typeof(AccountRecord) &&
                foreignKey.Properties.Single().Name ==
                    nameof(AccountRestrictionRecord.AccountId));

        Assert.Contains(
            foreignKeys,
            foreignKey =>
                foreignKey.PrincipalEntityType.ClrType ==
                    typeof(RestrictionTypeRecord) &&
                foreignKey.Properties.Single().Name ==
                    nameof(AccountRestrictionRecord.RestrictionTypeId));
    }

    [Fact]
    public void AccountRestriction_HasAccountAndTypeIndexes()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(AccountRestrictionRecord))!;

        var indexedProperties = entity.GetIndexes()
            .Select(index => index.Properties
                .Select(property => property.Name)
                .ToArray())
            .ToArray();

        Assert.Contains(
            indexedProperties,
            properties => properties.SequenceEqual(
                new[] { nameof(AccountRestrictionRecord.AccountId) }));

        Assert.Contains(
            indexedProperties,
            properties => properties.SequenceEqual(
                new[] { nameof(AccountRestrictionRecord.RestrictionTypeId) }));
    }

    [Fact]
    public void AccountRestriction_ReasonHasRequiredMaximumLength()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(AccountRestrictionRecord))!;

        var property = entity.FindProperty(
            nameof(AccountRestrictionRecord.Reason))!;

        Assert.Equal("character varying(500)", property.GetColumnType());
        Assert.False(property.IsNullable);
    }

    [Fact]
    public void AccountRestriction_EnforcesCanonicalReason()
    {
        using var context = CreateContext();

        var model = context.GetService<IDesignTimeModel>().Model;
        var entity = model.FindEntityType(
            typeof(AccountRestrictionRecord))!;

        Assert.Contains(
            entity.GetCheckConstraints(),
            constraint =>
                constraint.Name ==
                    "ck_account_restrictions_reason_canonical" &&
                constraint.Sql.Contains("reason = btrim(reason)") &&
                constraint.Sql.Contains("[[:cntrl:]]"));
    }

    [Theory]
    [InlineData(typeof(RestrictionTypeRecord))]
    [InlineData(typeof(AccountRestrictionRecord))]
    public void RestrictionEntities_UseUtcEffectiveTimestamps(
        Type recordType)
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(recordType)!;
        var property = entity.FindProperty("EffectiveFrom")!;

        Assert.Equal(
            "timestamp(6) with time zone",
            property.GetColumnType());

        Assert.False(property.IsNullable);
    }
}

using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Persistence.Models.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace ABS.UnitTests;

public sealed class BankConfigurationPersistenceTests
{
    private static BankingDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql(
                "Host=localhost;Database=abs_metadata_only;Username=unused")
            .Options;

        return new BankingDbContext(options);
    }

    [Fact]
    public void BankConfiguration_UsesConfigurationSchema()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(BankConfigurationRecord));

        Assert.NotNull(entity);
        Assert.Equal("configuration", entity.GetSchema());
        Assert.Equal("bank_configuration", entity.GetTableName());
    }

    [Fact]
    public void BankConfiguration_HasNonGeneratedSingletonPrimaryKey()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(BankConfigurationRecord))!;

        var key = entity.FindPrimaryKey()!;

        Assert.Single(key.Properties);
        Assert.Equal(
            nameof(BankConfigurationRecord.BankConfigurationId),
            key.Properties[0].Name);
        Assert.Equal(
            ValueGenerated.Never,
            key.Properties[0].ValueGenerated);
    }

    [Fact]
    public void BankConfiguration_EnforcesSingletonIdentity()
    {
        using var context = CreateContext();

        var model = context.GetService<IDesignTimeModel>().Model;
        var entity = model.FindEntityType(
            typeof(BankConfigurationRecord))!;

        Assert.Contains(
            entity.GetCheckConstraints(),
            constraint =>
                constraint.Name == "ck_bank_configuration_singleton_id" &&
                constraint.Sql.Contains("bank_configuration_id = 1"));
    }

    [Fact]
    public void BankConfiguration_HasRestrictiveBaseCurrencyForeignKey()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(BankConfigurationRecord))!;

        var foreignKey = Assert.Single(entity.GetForeignKeys());

        Assert.Equal(
            typeof(CurrencyRecord),
            foreignKey.PrincipalEntityType.ClrType);

        Assert.Equal(
            nameof(BankConfigurationRecord.BaseCurrencyId),
            Assert.Single(foreignKey.Properties).Name);

        Assert.Equal(DeleteBehavior.Restrict, foreignKey.DeleteBehavior);
        Assert.True(foreignKey.IsRequired);
    }

    [Fact]
    public void BankConfiguration_HasRequiredBaseCurrencyIdentifier()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(BankConfigurationRecord))!;

        var property = entity.FindProperty(
            nameof(BankConfigurationRecord.BaseCurrencyId))!;

        Assert.Equal("bigint", property.GetColumnType());
        Assert.False(property.IsNullable);
    }

    [Theory]
    [InlineData("DefaultMaxJointOwners")]
    [InlineData("DefaultMaxCoBorrowers")]
    [InlineData("DefaultDormancyThresholdDays")]
    public void BankConfiguration_HasRequiredIntegerSettings(
        string propertyName)
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(BankConfigurationRecord))!;

        var property = entity.FindProperty(propertyName)!;

        Assert.Equal("integer", property.GetColumnType());
        Assert.False(property.IsNullable);
    }

    [Theory]
    [InlineData("DefaultDormancyEnabled")]
    [InlineData("DefaultAllowDormantDeposits")]
    [InlineData("DefaultRequireDormancyReactivation")]
    public void BankConfiguration_HasRequiredBooleanSettings(
        string propertyName)
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(BankConfigurationRecord))!;

        var property = entity.FindProperty(propertyName)!;

        Assert.Equal("boolean", property.GetColumnType());
        Assert.False(property.IsNullable);
    }

    [Theory]
    [InlineData("EffectiveFrom")]
    [InlineData("CreatedAt")]
    [InlineData("UpdatedAt")]
    public void BankConfiguration_HasRequiredUtcTimestamps(
        string propertyName)
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(BankConfigurationRecord))!;

        var property = entity.FindProperty(propertyName)!;

        Assert.Equal(
            "timestamp(6) with time zone",
            property.GetColumnType());
        Assert.False(property.IsNullable);
    }

    [Theory]
    [InlineData(
        "ck_bank_configuration_max_joint_owners",
        "default_max_joint_owners >= 0")]
    [InlineData(
        "ck_bank_configuration_max_co_borrowers",
        "default_max_co_borrowers >= 0")]
    [InlineData(
        "ck_bank_configuration_dormancy_threshold",
        "default_dormancy_threshold_days > 0")]
    public void BankConfiguration_EnforcesNumericSettings(
        string constraintName,
        string expectedSql)
    {
        using var context = CreateContext();

        var model = context.GetService<IDesignTimeModel>().Model;
        var entity = model.FindEntityType(
            typeof(BankConfigurationRecord))!;

        Assert.Contains(
            entity.GetCheckConstraints(),
            constraint =>
                constraint.Name == constraintName &&
                constraint.Sql.Contains(expectedSql));
    }

    [Fact]
    public void BankConfiguration_EnforcesTimestampChronology()
    {
        using var context = CreateContext();

        var model = context.GetService<IDesignTimeModel>().Model;
        var entity = model.FindEntityType(
            typeof(BankConfigurationRecord))!;

        Assert.Contains(
            entity.GetCheckConstraints(),
            constraint =>
                constraint.Name ==
                    "ck_bank_configuration_timestamp_order" &&
                constraint.Sql.Contains(
                    "created_at <= effective_from") &&
                constraint.Sql.Contains(
                    "effective_from <= updated_at"));
    }
}

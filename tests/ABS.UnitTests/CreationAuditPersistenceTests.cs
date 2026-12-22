using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Persistence.Models.Audit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace ABS.UnitTests;

public sealed class CreationAuditPersistenceTests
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
    public void CreationAudit_IsDiscoveredInAuditSchema()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(CreationAuditRecord));

        Assert.NotNull(entity);
        Assert.Equal("audit", entity.GetSchema());
        Assert.Equal("creation_audits", entity.GetTableName());
    }

    [Fact]
    public void CreationAudit_HasGeneratedPrimaryKey()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(CreationAuditRecord))!;

        var key = entity.FindPrimaryKey()!;
        var property = Assert.Single(key.Properties);

        Assert.Equal(
            nameof(CreationAuditRecord.CreationAuditId),
            property.Name);
        Assert.Equal(ValueGenerated.OnAdd, property.ValueGenerated);
        Assert.Equal("bigint", property.GetColumnType());
    }

    [Theory]
    [InlineData("EntityType", "entity_type", "character varying(8)")]
    [InlineData("EntityId", "entity_id", "bigint")]
    [InlineData("ActorId", "actor_id", "bigint")]
    [InlineData("CorrelationId", "correlation_id", "uuid")]
    [InlineData("Reason", "reason", "character varying(200)")]
    public void CreationAudit_HasRequiredProperties(
        string propertyName,
        string columnName,
        string columnType)
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(CreationAuditRecord))!;

        var property = entity.FindProperty(propertyName)!;

        Assert.Equal(columnName, property.GetColumnName());
        Assert.Equal(columnType, property.GetColumnType());
        Assert.False(property.IsNullable);
    }

    [Fact]
    public void CreationAudit_HasRequiredUtcTimestamp()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(CreationAuditRecord))!;

        var property = entity.FindProperty(
            nameof(CreationAuditRecord.OccurredAt))!;

        Assert.Equal("occurred_at", property.GetColumnName());
        Assert.Equal(
            "timestamp(6) with time zone",
            property.GetColumnType());
        Assert.False(property.IsNullable);
    }

    [Theory]
    [InlineData(
        "ck_creation_audits_entity_type",
        "entity_type IN ('CUSTOMER', 'ACCOUNT')")]
    [InlineData(
        "ck_creation_audits_entity_id",
        "entity_id > 0")]
    [InlineData(
        "ck_creation_audits_actor_id",
        "actor_id > 0")]
    [InlineData(
        "ck_creation_audits_correlation_id",
        "correlation_id <>")]
    [InlineData(
        "ck_creation_audits_reason",
        "length(btrim(reason)) > 0")]
    public void CreationAudit_HasExpectedCheckConstraints(
        string constraintName,
        string expectedSql)
    {
        using var context = CreateContext();

        var model = context.GetService<IDesignTimeModel>().Model;

        var entity = model.FindEntityType(
            typeof(CreationAuditRecord))!;

        Assert.Contains(
            entity.GetCheckConstraints(),
            constraint =>
                constraint.Name == constraintName &&
                constraint.Sql.Contains(expectedSql));
    }

    [Fact]
    public void CreationAudit_HasEntityHistoryIndex()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(CreationAuditRecord))!;

        Assert.Contains(
            entity.GetIndexes(),
            index =>
                index.GetDatabaseName() ==
                    "ix_creation_audits_entity_history" &&
                index.Properties.Count == 3 &&
                index.Properties[0].Name == "EntityType" &&
                index.Properties[1].Name == "EntityId" &&
                index.Properties[2].Name == "OccurredAt");
    }

    [Fact]
    public void CreationAudit_HasCorrelationIndex()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(CreationAuditRecord))!;

        Assert.Contains(
            entity.GetIndexes(),
            index =>
                index.GetDatabaseName() ==
                    "ix_creation_audits_correlation_id" &&
                index.Properties.Count == 1 &&
                index.Properties[0].Name == "CorrelationId");
    }

    [Fact]
    public void CreationAudit_HasNoForeignKeys()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(CreationAuditRecord))!;

        Assert.Empty(entity.GetForeignKeys());
    }
}

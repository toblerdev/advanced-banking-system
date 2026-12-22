using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Persistence.Models.Customer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace ABS.UnitTests;

public sealed class CustomerReferencePersistenceTests
{
    private static BankingDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql("Host=localhost;Database=abs_model_metadata")
            .Options;

        return new BankingDbContext(options);
    }

    [Fact]
    public void CustomerType_UsesApprovedSchemaAndFixedId()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(CustomerTypeRecord));

        Assert.NotNull(entity);
        Assert.Equal("customer", entity.GetSchema());
        Assert.Equal("customer_types", entity.GetTableName());

        Assert.Equal(
            ValueGenerated.Never,
            entity.FindProperty(nameof(CustomerTypeRecord.CustomerTypeId))!
                .ValueGenerated);

        Assert.Equal(
            "character(2)",
            entity.FindProperty(nameof(CustomerTypeRecord.CustomerTypeCode))!
                .GetColumnType());

        Assert.NotNull(
            entity.FindProperty(nameof(CustomerTypeRecord.IsAssignable)));
    }

    [Fact]
    public void CustomerStatus_UsesApprovedSchemaAndFixedId()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(CustomerStatusRecord));

        Assert.NotNull(entity);
        Assert.Equal("customer", entity.GetSchema());
        Assert.Equal("customer_statuses", entity.GetTableName());

        Assert.Equal(
            ValueGenerated.Never,
            entity.FindProperty(nameof(CustomerStatusRecord.CustomerStatusId))!
                .ValueGenerated);

        Assert.Equal(
            "character(2)",
            entity.FindProperty(nameof(CustomerStatusRecord.CustomerStatusCode))!
                .GetColumnType());
    }

    [Fact]
    public void CustomerReferenceCodes_HaveUniqueIndexes()
    {
        using var context = CreateContext();

        var customerType = context.Model.FindEntityType(
            typeof(CustomerTypeRecord))!;

        var customerStatus = context.Model.FindEntityType(
            typeof(CustomerStatusRecord))!;

        Assert.Contains(
            customerType.GetIndexes(),
            index => index.IsUnique &&
                index.Properties.Single().Name ==
                    nameof(CustomerTypeRecord.CustomerTypeCode));

        Assert.Contains(
            customerStatus.GetIndexes(),
            index => index.IsUnique &&
                index.Properties.Single().Name ==
                    nameof(CustomerStatusRecord.CustomerStatusCode));
    }
}

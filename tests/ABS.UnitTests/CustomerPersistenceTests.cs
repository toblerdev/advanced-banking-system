using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Persistence.Models.Customer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace ABS.UnitTests;

public sealed class CustomerPersistenceTests
{
    private static BankingDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql("Host=localhost;Database=abs_metadata_only")
            .Options;

        return new BankingDbContext(options);
    }

    [Fact]
    public void Customer_UsesExpectedTableAndGeneratedPrimaryKey()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(typeof(CustomerRecord));
        Assert.NotNull(entity);

        Assert.Equal("customer", entity.GetSchema());
        Assert.Equal("customers", entity.GetTableName());

        var key = entity.FindPrimaryKey();
        Assert.NotNull(key);
        Assert.Equal("CustomerId", Assert.Single(key.Properties).Name);

        var id = entity.FindProperty(nameof(CustomerRecord.CustomerId));
        Assert.NotNull(id);
        Assert.Equal(ValueGenerated.OnAdd, id.ValueGenerated);

        var number = entity.FindProperty(nameof(CustomerRecord.CustomerNumber));
        Assert.NotNull(number);
        Assert.Equal(20, number.GetMaxLength() ??
            ParseLength(number.GetColumnType()));

        Assert.Contains(
            entity.GetIndexes(),
            index => index.IsUnique &&
                index.Properties.Single().Name ==
                    nameof(CustomerRecord.CustomerNumber));
    }

    [Fact]
    public void IndividualCustomer_UsesSharedNonGeneratedPrimaryKey()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(IndividualCustomerRecord));

        Assert.NotNull(entity);
        Assert.Equal("customer", entity.GetSchema());
        Assert.Equal("individual_customers", entity.GetTableName());

        var key = entity.FindPrimaryKey();
        Assert.NotNull(key);

        Assert.Equal(
            nameof(IndividualCustomerRecord.CustomerId),
            Assert.Single(key.Properties).Name);

        var id = entity.FindProperty(
            nameof(IndividualCustomerRecord.CustomerId));

        Assert.NotNull(id);
        Assert.Equal(ValueGenerated.Never, id.ValueGenerated);

        var relationship = Assert.Single(
            entity.GetForeignKeys(),
            fk => fk.PrincipalEntityType.ClrType ==
                typeof(CustomerRecord));

        Assert.True(relationship.IsUnique);
        Assert.Equal(DeleteBehavior.Restrict, relationship.DeleteBehavior);
    }

    [Fact]
    public void Customer_HasRestrictiveReferenceRelationships()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(typeof(CustomerRecord));
        Assert.NotNull(entity);

        foreach (var propertyName in new[]
        {
            nameof(CustomerRecord.CustomerTypeId),
            nameof(CustomerRecord.CustomerStatusId)
        })
        {
            Assert.Contains(
                entity.GetForeignKeys(),
                fk => fk.Properties.Single().Name == propertyName &&
                    fk.DeleteBehavior == DeleteBehavior.Restrict);
        }
    }

    [Fact]
    public void IndividualCustomer_UsesDateAndBoundedNameColumns()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(IndividualCustomerRecord));

        Assert.NotNull(entity);

        Assert.Equal(
            "date",
            entity.FindProperty(
                nameof(IndividualCustomerRecord.DateOfBirth))!
                .GetColumnType());

        foreach (var propertyName in new[]
        {
            nameof(IndividualCustomerRecord.FirstName),
            nameof(IndividualCustomerRecord.MiddleName),
            nameof(IndividualCustomerRecord.LastName)
        })
        {
            var property = entity.FindProperty(propertyName);
            Assert.NotNull(property);

            Assert.Equal(
                "character varying(100)",
                property.GetColumnType());
        }
    }

    private static int ParseLength(string? columnType)
    {
        Assert.NotNull(columnType);

        int start = columnType.IndexOf('(');
        int end = columnType.IndexOf(')');

        Assert.True(start >= 0 && end > start);

        return int.Parse(
            columnType.Substring(start + 1, end - start - 1),
            System.Globalization.CultureInfo.InvariantCulture);
    }
}

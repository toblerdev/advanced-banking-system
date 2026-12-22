using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Persistence.Models.Account;
using ABS.Infrastructure.Persistence.Models.Customer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace ABS.UnitTests;

public sealed class OptimisticConcurrencyPersistenceTests
{
    public static TheoryData<Type> MutableRecords => new()
    {
        typeof(CustomerRecord),
        typeof(AccountRecord),
        typeof(AccountProductRecord)
    };

    [Theory]
    [MemberData(nameof(MutableRecords))]
    public void MutableRecord_UsesPostgreSqlXminConcurrencyToken(
        Type recordType)
    {
        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql(
                "Host=localhost;Database=abs_metadata_only;" +
                "Username=metadata_only;Password=metadata_only")
            .Options;

        using var context = new BankingDbContext(options);

        var entityType = context.Model.FindEntityType(recordType);

        Assert.NotNull(entityType);

        var property = entityType.FindProperty("Version");

        Assert.NotNull(property);
        Assert.Equal(typeof(uint), property.ClrType);
        Assert.True(property.IsConcurrencyToken);
        Assert.Equal(ValueGenerated.OnAddOrUpdate, property.ValueGenerated);
        Assert.Equal("xmin", property.GetColumnName());
    }
}

using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Persistence.Models.Account;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace ABS.UnitTests;

public sealed class AccountReferencePersistenceTests
{
    private static BankingDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql("Host=localhost;Database=abs_model_metadata")
            .Options;

        return new BankingDbContext(options);
    }

    [Fact]
    public void AccountType_UsesApprovedSchemaAndFixedId()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(AccountTypeRecord));

        Assert.NotNull(entity);
        Assert.Equal("account", entity.GetSchema());
        Assert.Equal("account_types", entity.GetTableName());

        Assert.Equal(
            ValueGenerated.Never,
            entity.FindProperty(nameof(AccountTypeRecord.AccountTypeId))!
                .ValueGenerated);

        Assert.Equal(
            "character(2)",
            entity.FindProperty(nameof(AccountTypeRecord.AccountTypeCode))!
                .GetColumnType());

        Assert.NotNull(
            entity.FindProperty(nameof(AccountTypeRecord.IsAssignable)));

        Assert.Equal(
            "timestamp(6) with time zone",
            entity.FindProperty(nameof(AccountTypeRecord.CreatedAt))!
                .GetColumnType());
    }

    [Fact]
    public void AccountStatus_UsesApprovedSchemaAndFixedId()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(AccountStatusRecord));

        Assert.NotNull(entity);
        Assert.Equal("account", entity.GetSchema());
        Assert.Equal("account_statuses", entity.GetTableName());

        Assert.Equal(
            ValueGenerated.Never,
            entity.FindProperty(nameof(AccountStatusRecord.AccountStatusId))!
                .ValueGenerated);

        Assert.Equal(
            "character(2)",
            entity.FindProperty(nameof(AccountStatusRecord.AccountStatusCode))!
                .GetColumnType());
    }

    [Fact]
    public void AccountReferenceCodes_HaveUniqueIndexes()
    {
        using var context = CreateContext();

        var accountType = context.Model.FindEntityType(
            typeof(AccountTypeRecord))!;

        var accountStatus = context.Model.FindEntityType(
            typeof(AccountStatusRecord))!;

        Assert.Contains(
            accountType.GetIndexes(),
            index => index.IsUnique &&
                index.Properties.Single().Name ==
                    nameof(AccountTypeRecord.AccountTypeCode));

        Assert.Contains(
            accountStatus.GetIndexes(),
            index => index.IsUnique &&
                index.Properties.Single().Name ==
                    nameof(AccountStatusRecord.AccountStatusCode));
    }
}

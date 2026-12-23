using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Persistence.Models.Account;
using ABS.Infrastructure.Persistence.Models.Customer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace ABS.UnitTests;

public sealed class ReferenceDataSeedingTests
{
    private static readonly DateTimeOffset SeedTimestamp =
        new(2026, 12, 21, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void CustomerTypes_HaveExactlyTwoApprovedSeedRecords()
    {
        using var context = CreateContext();

        var seeds = GetSeeds<CustomerTypeRecord>(context);

        Assert.Equal(2, seeds.Count);

        AssertSeed(seeds[0], 1L, "IN", "Individual", true);
        AssertSeed(seeds[1], 2L, "OR", "Organization", false);
    }

    [Fact]
    public void CustomerStatuses_HaveExactlyFourApprovedSeedRecords()
    {
        using var context = CreateContext();

        var seeds = GetSeeds<CustomerStatusRecord>(context);

        Assert.Equal(4, seeds.Count);

        AssertSeed(seeds[0], 1L, "PE", "Pending");
        AssertSeed(seeds[1], 2L, "AC", "Active");
        AssertSeed(seeds[2], 3L, "IA", "Inactive");
        AssertSeed(seeds[3], 4L, "DE", "Deceased");
    }

    [Fact]
    public void AccountTypes_HaveExactlyTwoApprovedSeedRecords()
    {
        using var context = CreateContext();

        var seeds = GetSeeds<AccountTypeRecord>(context);

        Assert.Equal(2, seeds.Count);

        AssertSeed(seeds[0], 1L, "CK", "Checking", true);
        AssertSeed(seeds[1], 2L, "SV", "Savings", true);

        foreach (var seed in seeds)
        {
            Assert.Equal(
                SeedTimestamp,
                (DateTimeOffset)seed[nameof(AccountTypeRecord.CreatedAt)]!);

            Assert.Equal(
                SeedTimestamp,
                (DateTimeOffset)seed[nameof(AccountTypeRecord.UpdatedAt)]!);
        }
    }

    [Fact]
    public void AccountStatuses_HaveExactlyFiveApprovedSeedRecords()
    {
        using var context = CreateContext();

        var seeds = GetSeeds<AccountStatusRecord>(context);

        Assert.Equal(5, seeds.Count);

        AssertSeed(seeds[0], 1L, "PE", "Pending");
        AssertSeed(seeds[1], 2L, "OP", "Open");
        AssertSeed(seeds[2], 3L, "DO", "Dormant");
        AssertSeed(seeds[3], 4L, "CL", "Closed");
        AssertSeed(seeds[4], 5L, "CA", "Cancelled");
    }

    [Fact]
    public void ReferenceData_HasExactlyThirteenSeedRecords()
    {
        using var context = CreateContext();

        int total =
            GetSeeds<CustomerTypeRecord>(context).Count +
            GetSeeds<CustomerStatusRecord>(context).Count +
            GetSeeds<AccountTypeRecord>(context).Count +
            GetSeeds<AccountStatusRecord>(context).Count;

        Assert.Equal(13, total);
    }

    private static BankingDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql(
                "Host=localhost;Database=abs_seed_metadata_test;" +
                "Username=unused;Password=unused")
            .Options;

        return new BankingDbContext(options);
    }

    private static List<Dictionary<string, object?>> GetSeeds<TEntity>(
        BankingDbContext context)
        where TEntity : class
    {
        var designTimeModel = context.GetService<IDesignTimeModel>().Model;
        var entityType = designTimeModel.FindEntityType(typeof(TEntity));

        Assert.NotNull(entityType);

        var primaryKey = entityType.FindPrimaryKey();

        Assert.NotNull(primaryKey);
        Assert.Single(primaryKey.Properties);

        string keyName = primaryKey.Properties[0].Name;

        return entityType.GetSeedData()
            .Select(seed => new Dictionary<string, object?>(seed))
            .OrderBy(seed => Convert.ToInt64(seed[keyName]))
            .ToList();
    }

    private static void AssertSeed(
        IReadOnlyDictionary<string, object?> seed,
        long id,
        string code,
        string description,
        bool? isAssignable = null)
    {
        string idProperty = seed.Keys.Single(
            key => key.EndsWith("Id", StringComparison.Ordinal));

        string codeProperty = seed.Keys.Single(
            key => key.EndsWith("Code", StringComparison.Ordinal));

        Assert.Equal(id, Convert.ToInt64(seed[idProperty]));
        Assert.Equal(code, seed[codeProperty]);
        Assert.Equal(description, seed["Description"]);

        if (isAssignable.HasValue)
        {
            Assert.Equal(isAssignable.Value, seed["IsAssignable"]);
        }
    }
}

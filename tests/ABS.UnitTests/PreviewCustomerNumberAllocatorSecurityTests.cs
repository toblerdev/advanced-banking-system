using ABS.Infrastructure.Numbering;
using ABS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ABS.UnitTests;

public sealed class PreviewCustomerNumberAllocatorSecurityTests
{
    private static BankingDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql(
                "Host=127.0.0.1;Port=1;Database=abs_creation_test;" +
                "Username=abs_creation_test;Password=unused;" +
                "Timeout=1;Pooling=false")
            .Options;

        return new BankingDbContext(options);
    }

    [Theory]
    [InlineData("", "role", "127.0.0.1", 5433)]
    [InlineData("database", "", "127.0.0.1", 5433)]
    [InlineData("database", "role", "", 5433)]
    [InlineData("database", "role", "127.0.0.1", 0)]
    [InlineData("database", "role", "127.0.0.1", 65536)]
    public void Constructor_InvalidIdentity_Throws(
        string database,
        string role,
        string host,
        int port)
    {
        using var context = CreateContext();

        Assert.ThrowsAny<ArgumentException>(() =>
            new PreviewCustomerNumberAllocator(
                context, database, role, host, port));
    }

    [Fact]
    public void Constructor_NullContext_Throws()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new PreviewCustomerNumberAllocator(
                null!, "database", "role", "127.0.0.1", 5433));
    }

    [Fact]
    public async Task Allocate_WithoutTransaction_RejectsBeforeConnecting()
    {
        using var context = CreateContext();

        var allocator = new PreviewCustomerNumberAllocator(
            context,
            "abs_creation_test",
            "abs_creation_test",
            "127.0.0.1",
            5433);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => allocator.AllocateAsync());
    }
}

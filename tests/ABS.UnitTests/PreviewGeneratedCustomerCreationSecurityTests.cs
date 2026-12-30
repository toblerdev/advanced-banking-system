using ABS.Application.Interfaces;
using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ABS.UnitTests;

public sealed class PreviewGeneratedCustomerCreationSecurityTests
{
    [Fact]
    public async Task GeneratedCreation_WithoutTrustedIdentity_IsDenied()
    {
        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql(
                "Host=localhost;Port=5433;" +
                "Database=unused;Username=unused;Password=unused")
            .Options;

        await using var dbContext = new BankingDbContext(options);

        var persistence =
            new PreviewCustomerCreationPersistence(dbContext);

        DateTimeOffset timestamp = DateTimeOffset.UtcNow;

        var audit = new CreationAuditContext(
            1,
            "Generated creation security test",
            Guid.NewGuid(),
            timestamp);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => persistence.CreateIndividualWithGeneratedNumberAsync(
                "Preview",
                null,
                "Security",
                new DateOnly(1990, 1, 15),
                DateOnly.FromDateTime(timestamp.UtcDateTime),
                audit));
    }
}

using ABS.Application.Interfaces;
using ABS.Domain.Entities;
using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ABS.IntegrationTests;

public sealed class PreviewLegacyCreationBlockedTests
{
    [Fact]
    public async Task CallerSuppliedCustomerNumber_IsAlwaysRejected()
    {
        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql(
                "Host=127.0.0.1;Port=1;Database=unused;" +
                "Username=unused;Password=unused")
            .Options;

        await using var db = new BankingDbContext(options);
        var persistence = new PreviewCustomerCreationPersistence(db);

        DateTimeOffset timestamp = DateTimeOffset.UtcNow;

        var customer = Customer.CreateIndividual(
            "PREVIEW00000001",
            "Legacy",
            null,
            "Blocked",
            new DateOnly(1990, 1, 15),
            DateOnly.FromDateTime(timestamp.UtcDateTime),
            timestamp);

        var audit = new CreationAuditContext(
            1,
            "ABS-171 legacy entry point security test",
            Guid.NewGuid(),
            timestamp);

        var exception = await Assert.ThrowsAsync<NotSupportedException>(
            () => persistence.CreateIndividualCustomerAsync(
                customer,
                audit));

        Assert.Contains(
            "Caller-supplied customer numbers are prohibited",
            exception.Message);
    }
}

using ABS.Application.Interfaces;
using ABS.Domain.Entities;
using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ABS.IntegrationTests;

public sealed class PreviewCustomerCreationPersistenceTests
{
    private static BankingDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql(
                "Host=127.0.0.1;Port=1;Database=unused;" +
                "Username=unused;Password=unused")
            .Options;

        return new BankingDbContext(options);
    }

    [Fact]
    public void NullContext_IsRejected()
    {
        Assert.Throws<ArgumentNullException>(
            () => new PreviewCustomerCreationPersistence(null!));
    }

    [Fact]
    public async Task AccountCreation_IsAlwaysProhibited()
    {
        await using var context = CreateContext();

        var persistence =
            new PreviewCustomerCreationPersistence(context);

        await Assert.ThrowsAsync<NotSupportedException>(
            () => persistence.CreateZeroBalanceAccountAsync(
                null!,
                1,
                1,
                null!));
    }

    [Fact]
    public async Task LegacyCreation_NullCustomer_IsBlocked()
    {
        await using var context = CreateContext();

        var persistence =
            new PreviewCustomerCreationPersistence(context);

        await Assert.ThrowsAsync<NotSupportedException>(
            () => persistence.CreateIndividualCustomerAsync(
                null!,
                null!));
    }

    [Fact]
    public async Task LegacyCreation_NullAudit_IsBlocked()
    {
        await using var context = CreateContext();

        var persistence =
            new PreviewCustomerCreationPersistence(context);

        DateTimeOffset timestamp = DateTimeOffset.UtcNow;

        var customer = Customer.CreateIndividual(
            "PREVIEW0001",
            "Test",
            null,
            "Customer",
            new DateOnly(1990, 1, 15),
            DateOnly.FromDateTime(timestamp.UtcDateTime),
            timestamp);

        await Assert.ThrowsAsync<NotSupportedException>(
            () => persistence.CreateIndividualCustomerAsync(
                customer,
                null!));
    }

    [Theory]
    [InlineData("DEMO0001")]
    [InlineData("CUSTOMER001")]
    [InlineData("preview0001")]
    [InlineData("TEST0001")]
    public async Task NonPreviewCustomerNumber_IsRejected(
        string customerNumber)
    {
        await using var context = CreateContext();

        var persistence =
            new PreviewCustomerCreationPersistence(context);

        DateTimeOffset timestamp = DateTimeOffset.UtcNow;

        var customer = Customer.CreateIndividual(
            customerNumber,
            "Test",
            null,
            "Customer",
            new DateOnly(1990, 1, 15),
            DateOnly.FromDateTime(timestamp.UtcDateTime),
            timestamp);

        var audit = new CreationAuditContext(
            1,
            "ABS-171 preview validation test",
            Guid.NewGuid(),
            timestamp);

        await Assert.ThrowsAsync<NotSupportedException>(
            () => persistence.CreateIndividualCustomerAsync(
                customer,
                audit));
    }


    [Theory]
    [InlineData("PREVIEW")]
    [InlineData("PREVIEW123")]
    [InlineData("PREVIEWABCDEFGH")]
    [InlineData("PREVIEW0000000A")]
    [InlineData("PREVIEW000000001")]
    public async Task MalformedPreviewCustomerNumber_IsRejected(
        string customerNumber)
    {
        await using var context = CreateContext();
        var persistence =
            new PreviewCustomerCreationPersistence(context);

        DateTimeOffset timestamp = DateTimeOffset.UtcNow;

        var customer = Customer.CreateIndividual(
            customerNumber,
            "Test",
            null,
            "Customer",
            new DateOnly(1990, 1, 15),
            DateOnly.FromDateTime(timestamp.UtcDateTime),
            timestamp);

        var audit = new CreationAuditContext(
            1,
            "ABS-171 preview validation test",
            Guid.NewGuid(),
            timestamp);

        await Assert.ThrowsAsync<NotSupportedException>(
            () => persistence.CreateIndividualCustomerAsync(
                customer,
                audit));
    }

    [Fact]
    public async Task ValidPreviewNumber_IsBlockedBeforeDatabaseAccess()
    {
        await using var context = CreateContext();
        var persistence =
            new PreviewCustomerCreationPersistence(context);

        DateTimeOffset timestamp = DateTimeOffset.UtcNow;

        var customer = Customer.CreateIndividual(
            "PREVIEW00000001",
            "Test",
            null,
            "Customer",
            new DateOnly(1990, 1, 15),
            DateOnly.FromDateTime(timestamp.UtcDateTime),
            timestamp);

        var audit = new CreationAuditContext(
            1,
            "ABS-171 preview validation test",
            Guid.NewGuid(),
            timestamp);

        await Assert.ThrowsAsync<NotSupportedException>(
            () => persistence.CreateIndividualCustomerAsync(
                customer,
                audit));
    }

}

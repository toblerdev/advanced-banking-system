using ABS.Application.Interfaces;

namespace ABS.UnitTests;

public sealed class CreationAuditContextTests
{
    [Fact]
    public void Constructor_WithValidValues_PreservesAuditMetadata()
    {
        var correlationId = Guid.NewGuid();
        var timestamp = new DateTimeOffset(
            2026, 12, 29, 0, 0, 0, TimeSpan.Zero);

        var audit = new CreationAuditContext(
            123,
            "  Customer onboarding  ",
            correlationId,
            timestamp);

        Assert.Equal(123, audit.ActorId);
        Assert.Equal("Customer onboarding", audit.Reason);
        Assert.Equal(correlationId, audit.CorrelationId);
        Assert.Equal(timestamp, audit.OccurredAt);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_WithInvalidActorId_Throws(long actorId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new CreationAuditContext(
                actorId,
                "Customer onboarding",
                Guid.NewGuid(),
                DateTimeOffset.UtcNow));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithMissingReason_Throws(string? reason)
    {
        Assert.Throws<ArgumentException>(() =>
            new CreationAuditContext(
                123,
                reason!,
                Guid.NewGuid(),
                DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Constructor_WithEmptyCorrelationId_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new CreationAuditContext(
                123,
                "Customer onboarding",
                Guid.Empty,
                DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Constructor_WithNonUtcTimestamp_Throws()
    {
        var timestamp = new DateTimeOffset(
            2026, 12, 29, 8, 0, 0,
            TimeSpan.FromHours(8));

        Assert.Throws<ArgumentException>(() =>
            new CreationAuditContext(
                123,
                "Customer onboarding",
                Guid.NewGuid(),
                timestamp));
    }

    [Fact]
    public void Constructor_WithDefaultTimestamp_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new CreationAuditContext(
                123,
                "Customer onboarding",
                Guid.NewGuid(),
                default));
    }
}

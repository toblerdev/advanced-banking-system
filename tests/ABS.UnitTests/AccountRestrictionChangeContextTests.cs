using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public class AccountRestrictionChangeContextTests
{
    [Fact]
    public void Constructor_InitializesNormalizedState()
    {
        AccountRestrictionChangeContext context =
            new(
                actorId: 501L,
                changeReason: "  Authorized release  ",
                effectiveAt:
                    AccountRestrictionTestData.EffectiveAt
                        .ToOffset(TimeSpan.FromHours(8)));

        Assert.Equal(501L, context.ActorId);

        Assert.Equal(
            "Authorized release",
            context.ChangeReason);

        Assert.Equal(
            AccountRestrictionTestData.EffectiveAt,
            context.EffectiveAt);

        Assert.Equal(
            TimeSpan.Zero,
            context.EffectiveAt.Offset);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(long.MinValue)]
    public void Constructor_RejectsInvalidActor(
        long actorId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            "actorId",
            () => AccountRestrictionTestData.CreateContext(
                actorId: actorId));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Invalid\nReason")]
    [InlineData("Invalid\rReason")]
    [InlineData("Invalid\tReason")]
    [InlineData("Invalid\0Reason")]
    [InlineData("Invalid\u2028Reason")]
    [InlineData("Invalid\u2029Reason")]
    [InlineData("\tReason")]
    [InlineData("Reason\n")]
    public void Constructor_RejectsInvalidChangeReason(
        string? reason)
    {
        Assert.Throws<ArgumentException>(
            "changeReason",
            () => AccountRestrictionTestData.CreateContext(
                changeReason: reason!));
    }

    [Fact]
    public void Constructor_RejectsInvalidUnicode()
    {
        string reason = "Invalid " + (char)0xD800;

        Assert.Throws<ArgumentException>(
            "changeReason",
            () => AccountRestrictionTestData.CreateContext(
                changeReason: reason));
    }

    [Fact]
    public void Constructor_Accepts255UnicodeScalars()
    {
        string changeReason =
            string.Concat(
                Enumerable.Repeat("\U0001F512", 255));

        AccountRestrictionChangeContext context =
            AccountRestrictionTestData.CreateContext(
                changeReason: changeReason);

        Assert.Equal(changeReason, context.ChangeReason);
    }

    [Fact]
    public void Constructor_Rejects256UnicodeScalars()
    {
        string changeReason =
            string.Concat(
                Enumerable.Repeat("\U0001F512", 256));

        Assert.Throws<ArgumentException>(
            "changeReason",
            () => AccountRestrictionTestData.CreateContext(
                changeReason: changeReason));
    }

    [Fact]
    public void Constructor_RejectsDefaultTimestamp()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            "effectiveAt",
            () => AccountRestrictionTestData.CreateContext(
                effectiveAt: DateTimeOffset.MinValue));
    }

    [Fact]
    public void Constructor_AcceptsMultilingualReason()
    {
        AccountRestrictionChangeContext context =
            AccountRestrictionTestData.CreateContext(
                changeReason: "  Review approved / 審查完成  ");

        Assert.Equal(
            "Review approved / 審查完成",
            context.ChangeReason);
    }
}

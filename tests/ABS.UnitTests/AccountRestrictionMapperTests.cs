using ABS.Infrastructure.Persistence.Mappers;
using ABS.Infrastructure.Persistence.Models.Account;
using Xunit;

namespace ABS.UnitTests;

public sealed class AccountRestrictionMapperTests
{
    private static readonly DateTimeOffset Effective =
        new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    private static AccountRestrictionRecord CreateRecord()
    {
        return new AccountRestrictionRecord
        {
            AccountRestrictionId = 501,
            AccountId = 1001,
            RestrictionTypeId = 101,
            EffectiveFrom = Effective,
            Reason = "Customer requested account hold"
        };
    }

    [Fact]
    public void ToDomain_PreservesIdentifiers()
    {
        var result = AccountRestrictionMapper.ToDomain(CreateRecord());

        Assert.Equal(501, result.AccountRestrictionId);
        Assert.Equal(1001, result.AccountId);
        Assert.Equal(101, result.RestrictionTypeId);
    }

    [Fact]
    public void ToDomain_PreservesEffectiveTimestampAndReason()
    {
        var result = AccountRestrictionMapper.ToDomain(CreateRecord());

        Assert.Equal(Effective, result.EffectiveFrom);
        Assert.Equal("Customer requested account hold", result.Reason);
    }

    [Fact]
    public void RoundTrip_PreservesEveryProperty()
    {
        var original = CreateRecord();

        var domain = AccountRestrictionMapper.ToDomain(original);
        var result = AccountRestrictionMapper.ToRecord(domain);

        Assert.Equal(original.AccountRestrictionId, result.AccountRestrictionId);
        Assert.Equal(original.AccountId, result.AccountId);
        Assert.Equal(original.RestrictionTypeId, result.RestrictionTypeId);
        Assert.Equal(original.EffectiveFrom, result.EffectiveFrom);
        Assert.Equal(original.Reason, result.Reason);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ToDomain_RejectsInvalidRestrictionId(long id)
    {
        var record = CreateRecord();
        record.AccountRestrictionId = id;

        Assert.Throws<ArgumentOutOfRangeException>(
            () => AccountRestrictionMapper.ToDomain(record));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ToDomain_RejectsInvalidAccountId(long id)
    {
        var record = CreateRecord();
        record.AccountId = id;

        Assert.Throws<ArgumentOutOfRangeException>(
            () => AccountRestrictionMapper.ToDomain(record));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ToDomain_RejectsInvalidRestrictionTypeId(long id)
    {
        var record = CreateRecord();
        record.RestrictionTypeId = id;

        Assert.Throws<ArgumentOutOfRangeException>(
            () => AccountRestrictionMapper.ToDomain(record));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" Customer requested account hold")]
    [InlineData("Customer requested account hold ")]
    [InlineData("Customer\nrequested account hold")]
    public void ToDomain_RejectsNoncanonicalReason(string reason)
    {
        var record = CreateRecord();
        record.Reason = reason;

        Assert.ThrowsAny<ArgumentException>(
            () => AccountRestrictionMapper.ToDomain(record));
    }

    [Fact]
    public void ToDomain_RejectsReasonExceedingMaximumLength()
    {
        var record = CreateRecord();
        record.Reason = new string('A', 501);

        Assert.ThrowsAny<ArgumentException>(
            () => AccountRestrictionMapper.ToDomain(record));
    }

    [Fact]
    public void ToDomain_RejectsMissingEffectiveTimestamp()
    {
        var record = CreateRecord();
        record.EffectiveFrom = default;

        Assert.ThrowsAny<ArgumentException>(
            () => AccountRestrictionMapper.ToDomain(record));
    }

    [Fact]
    public void ToDomain_RejectsNullRecord()
    {
        Assert.Throws<ArgumentNullException>(
            () => AccountRestrictionMapper.ToDomain(null!));
    }

    [Fact]
    public void ToRecord_RejectsNullDomain()
    {
        Assert.Throws<ArgumentNullException>(
            () => AccountRestrictionMapper.ToRecord(null!));
    }
}

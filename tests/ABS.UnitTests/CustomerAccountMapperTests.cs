using ABS.Infrastructure.Persistence.Mappers;
using ABS.Infrastructure.Persistence.Models.Account;
using Xunit;

namespace ABS.UnitTests;

public sealed class CustomerAccountMapperTests
{
    private static readonly DateTimeOffset Timestamp =
        new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    private static CustomerAccountRecord CreateRecord()
    {
        return new CustomerAccountRecord
        {
            CustomerId = 1001,
            AccountId = 2001,
            RelationshipRoleId = 101,
            EffectiveFrom = Timestamp
        };
    }

    [Fact]
    public void ToDomain_PreservesCompositeIdentity()
    {
        var relationship = CustomerAccountMapper.ToDomain(CreateRecord());

        Assert.Equal(1001, relationship.CustomerId);
        Assert.Equal(2001, relationship.AccountId);
    }

    [Fact]
    public void ToDomain_PreservesRoleAndEffectiveTimestamp()
    {
        var relationship = CustomerAccountMapper.ToDomain(CreateRecord());

        Assert.Equal(101, relationship.RelationshipRoleId);
        Assert.Equal(Timestamp, relationship.EffectiveFrom);
    }

    [Fact]
    public void ToRecord_PreservesAllProperties()
    {
        var original = CreateRecord();
        var relationship = CustomerAccountMapper.ToDomain(original);

        var result = CustomerAccountMapper.ToRecord(relationship);

        Assert.Equal(original.CustomerId, result.CustomerId);
        Assert.Equal(original.AccountId, result.AccountId);
        Assert.Equal(original.RelationshipRoleId, result.RelationshipRoleId);
        Assert.Equal(original.EffectiveFrom, result.EffectiveFrom);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ToDomain_RejectsInvalidCustomerId(long customerId)
    {
        var record = CreateRecord();
        record.CustomerId = customerId;

        Assert.Throws<ArgumentOutOfRangeException>(
            () => CustomerAccountMapper.ToDomain(record));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ToDomain_RejectsInvalidAccountId(long accountId)
    {
        var record = CreateRecord();
        record.AccountId = accountId;

        Assert.Throws<ArgumentOutOfRangeException>(
            () => CustomerAccountMapper.ToDomain(record));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ToDomain_RejectsInvalidRoleId(long roleId)
    {
        var record = CreateRecord();
        record.RelationshipRoleId = roleId;

        Assert.Throws<ArgumentOutOfRangeException>(
            () => CustomerAccountMapper.ToDomain(record));
    }

    [Fact]
    public void ToDomain_RejectsMissingEffectiveTimestamp()
    {
        var record = CreateRecord();
        record.EffectiveFrom = default;

        Assert.Throws<ArgumentOutOfRangeException>(
            () => CustomerAccountMapper.ToDomain(record));
    }

    [Fact]
    public void ToDomain_RejectsNonUtcEffectiveTimestamp()
    {
        var record = CreateRecord();
        record.EffectiveFrom = new DateTimeOffset(
            2026, 12, 21, 18, 0, 0, TimeSpan.FromHours(8));

        Assert.Throws<ArgumentException>(
            () => CustomerAccountMapper.ToDomain(record));
    }

    [Fact]
    public void ToDomain_RejectsNullRecord()
    {
        Assert.Throws<ArgumentNullException>(
            () => CustomerAccountMapper.ToDomain(null!));
    }

    [Fact]
    public void ToRecord_RejectsNullRelationship()
    {
        Assert.Throws<ArgumentNullException>(
            () => CustomerAccountMapper.ToRecord(null!));
    }
}

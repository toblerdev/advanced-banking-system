using ABS.Infrastructure.Persistence.Mappers;
using ABS.Infrastructure.Persistence.Models.Account;
using Xunit;

namespace ABS.UnitTests;

public sealed class RestrictionTypeMapperTests
{
    private static readonly DateTimeOffset Created =
        new(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset Effective =
        new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset Updated =
        new(2026, 12, 22, 10, 0, 0, TimeSpan.Zero);

    private static RestrictionTypeRecord CreateRecord()
    {
        return new RestrictionTypeRecord
        {
            RestrictionTypeId = 101,
            RestrictionCode = "ACCOUNT_HOLD",
            Description = "Account transaction hold",
            BlockDeposits = true,
            BlockWithdrawals = true,
            BlockTransfersIn = false,
            BlockTransfersOut = true,
            BlockAccountClosure = true,
            BlockOwnershipChanges = false,
            IsAssignable = true,
            EffectiveFrom = Effective,
            CreatedAt = Created,
            UpdatedAt = Updated
        };
    }

    [Fact]
    public void ToDomain_PreservesIdentityAndDescription()
    {
        var result = RestrictionTypeMapper.ToDomain(CreateRecord());

        Assert.Equal(101, result.RestrictionTypeId);
        Assert.Equal("ACCOUNT_HOLD", result.RestrictionCode);
        Assert.Equal("Account transaction hold", result.Description);
    }

    [Fact]
    public void ToDomain_PreservesAllBlockingFlags()
    {
        var result = RestrictionTypeMapper.ToDomain(CreateRecord());

        Assert.True(result.BlockDeposits);
        Assert.True(result.BlockWithdrawals);
        Assert.False(result.BlockTransfersIn);
        Assert.True(result.BlockTransfersOut);
        Assert.True(result.BlockAccountClosure);
        Assert.False(result.BlockOwnershipChanges);
    }

    [Fact]
    public void ToDomain_PreservesLifecycleAndAssignability()
    {
        var result = RestrictionTypeMapper.ToDomain(CreateRecord());

        Assert.True(result.IsAssignable);
        Assert.Equal(Created, result.CreatedAt);
        Assert.Equal(Effective, result.EffectiveFrom);
        Assert.Equal(Updated, result.UpdatedAt);
    }

    [Fact]
    public void ToDomain_PreservesNonAssignableStatus()
    {
        var record = CreateRecord();
        record.IsAssignable = false;

        var result = RestrictionTypeMapper.ToDomain(record);

        Assert.False(result.IsAssignable);
    }

    [Fact]
    public void RoundTrip_PreservesEveryProperty()
    {
        var original = CreateRecord();

        var domain = RestrictionTypeMapper.ToDomain(original);
        var result = RestrictionTypeMapper.ToRecord(domain);

        Assert.Equal(original.RestrictionTypeId, result.RestrictionTypeId);
        Assert.Equal(original.RestrictionCode, result.RestrictionCode);
        Assert.Equal(original.Description, result.Description);

        Assert.Equal(original.BlockDeposits, result.BlockDeposits);
        Assert.Equal(original.BlockWithdrawals, result.BlockWithdrawals);
        Assert.Equal(original.BlockTransfersIn, result.BlockTransfersIn);
        Assert.Equal(original.BlockTransfersOut, result.BlockTransfersOut);
        Assert.Equal(original.BlockAccountClosure, result.BlockAccountClosure);
        Assert.Equal(original.BlockOwnershipChanges, result.BlockOwnershipChanges);

        Assert.Equal(original.IsAssignable, result.IsAssignable);
        Assert.Equal(original.EffectiveFrom, result.EffectiveFrom);
        Assert.Equal(original.CreatedAt, result.CreatedAt);
        Assert.Equal(original.UpdatedAt, result.UpdatedAt);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ToDomain_RejectsInvalidIdentifier(long identifier)
    {
        var record = CreateRecord();
        record.RestrictionTypeId = identifier;

        Assert.Throws<ArgumentOutOfRangeException>(
            () => RestrictionTypeMapper.ToDomain(record));
    }

    [Theory]
    [InlineData("account_hold")]
    [InlineData(" ACCOUNT_HOLD")]
    [InlineData("ACCOUNT HOLD")]
    public void ToDomain_RejectsNoncanonicalCode(string code)
    {
        var record = CreateRecord();
        record.RestrictionCode = code;

        Assert.ThrowsAny<ArgumentException>(
            () => RestrictionTypeMapper.ToDomain(record));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" Account transaction hold")]
    [InlineData("Account\ntransaction hold")]
    public void ToDomain_RejectsInvalidDescription(string description)
    {
        var record = CreateRecord();
        record.Description = description;

        Assert.ThrowsAny<ArgumentException>(
            () => RestrictionTypeMapper.ToDomain(record));
    }

    [Fact]
    public void ToDomain_RejectsNoBlockingFlags()
    {
        var record = CreateRecord();

        record.BlockDeposits = false;
        record.BlockWithdrawals = false;
        record.BlockTransfersIn = false;
        record.BlockTransfersOut = false;
        record.BlockAccountClosure = false;
        record.BlockOwnershipChanges = false;

        Assert.ThrowsAny<ArgumentException>(
            () => RestrictionTypeMapper.ToDomain(record));
    }

    [Fact]
    public void ToDomain_RejectsUpdatedBeforeCreated()
    {
        var record = CreateRecord();
        record.UpdatedAt = Created.AddMinutes(-1);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => RestrictionTypeMapper.ToDomain(record));
    }

    [Fact]
    public void ToDomain_RejectsEffectiveBeforeCreated()
    {
        var record = CreateRecord();
        record.EffectiveFrom = Created.AddMinutes(-1);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => RestrictionTypeMapper.ToDomain(record));
    }

    [Fact]
    public void ToDomain_RejectsEffectiveAfterUpdated()
    {
        var record = CreateRecord();
        record.EffectiveFrom = Updated.AddMinutes(1);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => RestrictionTypeMapper.ToDomain(record));
    }

    [Fact]
    public void ToDomain_RejectsMissingTimestamp()
    {
        var record = CreateRecord();
        record.EffectiveFrom = default;

        Assert.ThrowsAny<ArgumentException>(
            () => RestrictionTypeMapper.ToDomain(record));
    }

    [Fact]
    public void ToDomain_RejectsNullRecord()
    {
        Assert.Throws<ArgumentNullException>(
            () => RestrictionTypeMapper.ToDomain(null!));
    }

    [Fact]
    public void ToRecord_RejectsNullDomain()
    {
        Assert.Throws<ArgumentNullException>(
            () => RestrictionTypeMapper.ToRecord(null!));
    }
}

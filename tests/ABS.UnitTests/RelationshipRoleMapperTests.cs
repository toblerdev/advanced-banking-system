using ABS.Infrastructure.Persistence.Mappers;
using ABS.Infrastructure.Persistence.Models.Account;
using Xunit;

namespace ABS.UnitTests;

public sealed class RelationshipRoleMapperTests
{
    private static readonly DateTimeOffset Timestamp =
        new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    private static RelationshipRoleRecord CreateRecord()
    {
        return new RelationshipRoleRecord
        {
            RelationshipRoleId = 101,
            RoleCode = "PRIMARY_OWNER",
            Description = "Primary account owner",
            IsPrimaryOwner = true,
            IsJointOwner = false,
            IsPrimaryBorrower = false,
            IsCoBorrower = false,
            CanViewBalance = true,
            CanViewTransactions = true,
            CanDeposit = true,
            CanWithdraw = true,
            CanTransfer = true,
            CanCloseAccount = true,
            CanManageSigners = true,
            CanManageBeneficiaries = true,
            IsAssignable = true,
            EffectiveFrom = Timestamp,
            CreatedAt = Timestamp,
            UpdatedAt = Timestamp
        };
    }

    [Fact]
    public void ToDomain_PreservesIdentityAndDescription()
    {
        var role = RelationshipRoleMapper.ToDomain(CreateRecord());

        Assert.Equal(101, role.RelationshipRoleId);
        Assert.Equal("PRIMARY_OWNER", role.RoleCode);
        Assert.Equal("Primary account owner", role.Description);
        Assert.True(role.IsAssignable);
    }

    [Fact]
    public void ToDomain_PreservesOwnershipIndicators()
    {
        var role = RelationshipRoleMapper.ToDomain(CreateRecord());

        Assert.True(role.IsPrimaryOwner);
        Assert.False(role.IsJointOwner);
        Assert.False(role.IsPrimaryBorrower);
        Assert.False(role.IsCoBorrower);
    }

    [Fact]
    public void ToDomain_PreservesAllPermissions()
    {
        var role = RelationshipRoleMapper.ToDomain(CreateRecord());

        Assert.True(role.CanViewBalance);
        Assert.True(role.CanViewTransactions);
        Assert.True(role.CanDeposit);
        Assert.True(role.CanWithdraw);
        Assert.True(role.CanTransfer);
        Assert.True(role.CanCloseAccount);
        Assert.True(role.CanManageSigners);
        Assert.True(role.CanManageBeneficiaries);
    }

    [Fact]
    public void ToDomain_PreservesLifecycleTimestamps()
    {
        var record = CreateRecord();
        record.EffectiveFrom = Timestamp.AddDays(1);
        record.UpdatedAt = Timestamp.AddDays(2);

        var role = RelationshipRoleMapper.ToDomain(record);

        Assert.Equal(record.EffectiveFrom, role.EffectiveFrom);
        Assert.Equal(record.CreatedAt, role.CreatedAt);
        Assert.Equal(record.UpdatedAt, role.UpdatedAt);
    }

    [Fact]
    public void ToDomain_RejectsInvalidRoleId()
    {
        var record = CreateRecord();
        record.RelationshipRoleId = 0;

        Assert.Throws<ArgumentOutOfRangeException>(
            () => RelationshipRoleMapper.ToDomain(record));
    }

    [Fact]
    public void ToDomain_RejectsConflictingOwnershipIndicators()
    {
        var record = CreateRecord();
        record.IsJointOwner = true;

        Assert.Throws<ArgumentException>(
            () => RelationshipRoleMapper.ToDomain(record));
    }

    [Fact]
    public void ToDomain_RejectsInvalidRoleCode()
    {
        var record = CreateRecord();
        record.RoleCode = "PRIMARY OWNER";

        Assert.Throws<ArgumentException>(
            () => RelationshipRoleMapper.ToDomain(record));
    }

    [Fact]
    public void ToDomain_RejectsUpdatedBeforeCreated()
    {
        var record = CreateRecord();
        record.UpdatedAt = Timestamp.AddMinutes(-1);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => RelationshipRoleMapper.ToDomain(record));
    }

    [Fact]
    public void ToDomain_RejectsEffectiveBeforeCreated()
    {
        var record = CreateRecord();
        record.EffectiveFrom = Timestamp.AddMinutes(-1);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => RelationshipRoleMapper.ToDomain(record));
    }

    [Fact]
    public void ToRecord_PreservesAllMappedProperties()
    {
        var original = CreateRecord();
        var role = RelationshipRoleMapper.ToDomain(original);

        var result = RelationshipRoleMapper.ToRecord(role);

        Assert.Equal(original.RelationshipRoleId, result.RelationshipRoleId);
        Assert.Equal(original.RoleCode, result.RoleCode);
        Assert.Equal(original.Description, result.Description);

        Assert.Equal(original.IsPrimaryOwner, result.IsPrimaryOwner);
        Assert.Equal(original.IsJointOwner, result.IsJointOwner);
        Assert.Equal(original.IsPrimaryBorrower, result.IsPrimaryBorrower);
        Assert.Equal(original.IsCoBorrower, result.IsCoBorrower);

        Assert.Equal(original.CanViewBalance, result.CanViewBalance);
        Assert.Equal(original.CanViewTransactions, result.CanViewTransactions);
        Assert.Equal(original.CanDeposit, result.CanDeposit);
        Assert.Equal(original.CanWithdraw, result.CanWithdraw);
        Assert.Equal(original.CanTransfer, result.CanTransfer);
        Assert.Equal(original.CanCloseAccount, result.CanCloseAccount);
        Assert.Equal(original.CanManageSigners, result.CanManageSigners);
        Assert.Equal(
            original.CanManageBeneficiaries,
            result.CanManageBeneficiaries);

        Assert.Equal(original.IsAssignable, result.IsAssignable);
        Assert.Equal(original.EffectiveFrom, result.EffectiveFrom);
        Assert.Equal(original.CreatedAt, result.CreatedAt);
        Assert.Equal(original.UpdatedAt, result.UpdatedAt);
    }

    [Fact]
    public void ToDomain_RejectsNullRecord()
    {
        Assert.Throws<ArgumentNullException>(
            () => RelationshipRoleMapper.ToDomain(null!));
    }

    [Fact]
    public void ToRecord_RejectsNullRole()
    {
        Assert.Throws<ArgumentNullException>(
            () => RelationshipRoleMapper.ToRecord(null!));
    }
}

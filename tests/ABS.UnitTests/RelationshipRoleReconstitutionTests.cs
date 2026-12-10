using ABS.Domain.Entities;

namespace ABS.UnitTests;

public class RelationshipRoleReconstitutionTests
{
    private static readonly DateTimeOffset CreatedAt =
        new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset EffectiveFrom =
        CreatedAt.AddDays(10);

    private static readonly DateTimeOffset UpdatedAt =
        CreatedAt.AddDays(20);

    private static RelationshipRole RestoreRole(
        long relationshipRoleId = 101L,
        string roleCode = "PRIMARY_OWNER",
        string description = "Primary account owner",
        DateTimeOffset? effectiveFrom = null,
        DateTimeOffset? createdAt = null,
        DateTimeOffset? updatedAt = null,
        bool isPrimaryOwner = true,
        bool isJointOwner = false,
        bool isPrimaryBorrower = false,
        bool isCoBorrower = false,
        bool canViewBalance = true,
        bool canViewTransactions = true,
        bool canDeposit = true,
        bool canWithdraw = true,
        bool canTransfer = true,
        bool canCloseAccount = false,
        bool canManageSigners = false,
        bool canManageBeneficiaries = false,
        bool isAssignable = true)
    {
        return RelationshipRole.Reconstitute(
            relationshipRoleId: relationshipRoleId,
            roleCode: roleCode,
            description: description,
            effectiveFrom: effectiveFrom ?? EffectiveFrom,
            createdAt: createdAt ?? CreatedAt,
            updatedAt: updatedAt ?? UpdatedAt,
            isPrimaryOwner: isPrimaryOwner,
            isJointOwner: isJointOwner,
            isPrimaryBorrower: isPrimaryBorrower,
            isCoBorrower: isCoBorrower,
            canViewBalance: canViewBalance,
            canViewTransactions: canViewTransactions,
            canDeposit: canDeposit,
            canWithdraw: canWithdraw,
            canTransfer: canTransfer,
            canCloseAccount: canCloseAccount,
            canManageSigners: canManageSigners,
            canManageBeneficiaries: canManageBeneficiaries,
            isAssignable: isAssignable);
    }

    [Theory]
    [InlineData(1L)]
    [InlineData(101L)]
    [InlineData(2147483648L)]
    [InlineData(long.MaxValue)]
    public void Reconstitute_ValidIdentity_PreservesIdentity(
        long relationshipRoleId)
    {
        RelationshipRole role = RestoreRole(
            relationshipRoleId: relationshipRoleId);

        Assert.Equal(
            relationshipRoleId,
            role.RelationshipRoleId);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(long.MinValue)]
    public void Reconstitute_InvalidIdentity_ThrowsArgumentOutOfRangeException(
        long relationshipRoleId)
    {
        ArgumentOutOfRangeException exception =
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                RestoreRole(
                    relationshipRoleId: relationshipRoleId));

        Assert.Equal(
            "relationshipRoleId",
            exception.ParamName);
    }

    [Fact]
    public void Reconstitute_ValidRole_PreservesDescriptionAndCode()
    {
        RelationshipRole role = RestoreRole();

        Assert.Equal("PRIMARY_OWNER", role.RoleCode);
        Assert.Equal("Primary account owner", role.Description);
    }

    [Fact]
    public void Reconstitute_UnnormalizedStrings_NormalizesStrings()
    {
        RelationshipRole role = RestoreRole(
            roleCode: "  primary_owner  ",
            description: "  Primary account owner  ");

        Assert.Equal("PRIMARY_OWNER", role.RoleCode);
        Assert.Equal("Primary account owner", role.Description);
    }

    [Fact]
    public void Reconstitute_IndependentTimestamps_PreservesTimestamps()
    {
        RelationshipRole role = RestoreRole();

        Assert.Equal(CreatedAt, role.CreatedAt);
        Assert.Equal(EffectiveFrom, role.EffectiveFrom);
        Assert.Equal(UpdatedAt, role.UpdatedAt);
    }

    [Fact]
    public void Reconstitute_NonUtcTimestamps_NormalizesToUtc()
    {
        RelationshipRole role = RestoreRole(
            createdAt: CreatedAt.ToOffset(
                TimeSpan.FromHours(8)),
            effectiveFrom: EffectiveFrom.ToOffset(
                TimeSpan.FromHours(-5)),
            updatedAt: UpdatedAt.ToOffset(
                TimeSpan.FromHours(9)));

        Assert.Equal(CreatedAt, role.CreatedAt);
        Assert.Equal(EffectiveFrom, role.EffectiveFrom);
        Assert.Equal(UpdatedAt, role.UpdatedAt);

        Assert.Equal(TimeSpan.Zero, role.CreatedAt.Offset);
        Assert.Equal(TimeSpan.Zero, role.EffectiveFrom.Offset);
        Assert.Equal(TimeSpan.Zero, role.UpdatedAt.Offset);
    }

    [Fact]
    public void Reconstitute_EqualTimestamps_IsAccepted()
    {
        RelationshipRole role = RestoreRole(
            createdAt: CreatedAt,
            effectiveFrom: CreatedAt,
            updatedAt: CreatedAt);

        Assert.Equal(CreatedAt, role.CreatedAt);
        Assert.Equal(CreatedAt, role.EffectiveFrom);
        Assert.Equal(CreatedAt, role.UpdatedAt);
    }

    [Fact]
    public void Reconstitute_EffectiveDateAfterUpdatedDate_IsAccepted()
    {
        DateTimeOffset laterEffectiveDate =
            UpdatedAt.AddDays(10);

        RelationshipRole role = RestoreRole(
            effectiveFrom: laterEffectiveDate);

        Assert.Equal(
            laterEffectiveDate,
            role.EffectiveFrom);

        Assert.Equal(UpdatedAt, role.UpdatedAt);
    }

    [Fact]
    public void Reconstitute_UpdatedBeforeCreated_ThrowsArgumentOutOfRangeException()
    {
        ArgumentOutOfRangeException exception =
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                RestoreRole(
                    updatedAt: CreatedAt.AddTicks(-1)));

        Assert.Equal("updatedAt", exception.ParamName);
    }

    [Fact]
    public void Reconstitute_EffectiveBeforeCreated_ThrowsArgumentOutOfRangeException()
    {
        ArgumentOutOfRangeException exception =
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                RestoreRole(
                    effectiveFrom: CreatedAt.AddTicks(-1)));

        Assert.Equal("effectiveFrom", exception.ParamName);
    }

    [Fact]
    public void Reconstitute_NonAssignableRole_PreservesExistingPermissions()
    {
        RelationshipRole role = RestoreRole(
            isAssignable: false);

        Assert.False(role.IsAssignable);
        Assert.True(role.IsPrimaryOwner);
        Assert.True(role.CanViewBalance);
        Assert.True(role.CanViewTransactions);
        Assert.True(role.CanDeposit);
        Assert.True(role.CanWithdraw);
        Assert.True(role.CanTransfer);
    }

    [Fact]
    public void Reconstitute_AssignableRole_PreservesAssignability()
    {
        RelationshipRole role = RestoreRole(
            isAssignable: true);

        Assert.True(role.IsAssignable);
    }

    [Theory]
    [InlineData(false, false, false, false)]
    [InlineData(true,  false, false, false)]
    [InlineData(false, true,  false, false)]
    [InlineData(false, false, true,  false)]
    [InlineData(false, false, false, true)]
    public void Reconstitute_ValidOwnershipCombination_PreservesIndicators(
        bool isPrimaryOwner,
        bool isJointOwner,
        bool isPrimaryBorrower,
        bool isCoBorrower)
    {
        RelationshipRole role = RestoreRole(
            isPrimaryOwner: isPrimaryOwner,
            isJointOwner: isJointOwner,
            isPrimaryBorrower: isPrimaryBorrower,
            isCoBorrower: isCoBorrower);

        Assert.Equal(isPrimaryOwner, role.IsPrimaryOwner);
        Assert.Equal(isJointOwner, role.IsJointOwner);
        Assert.Equal(isPrimaryBorrower, role.IsPrimaryBorrower);
        Assert.Equal(isCoBorrower, role.IsCoBorrower);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    public void Reconstitute_SinglePermissionEnabled_PreservesPermission(
        int enabledPermission)
    {
        RelationshipRole role = RestoreRole(
            canViewBalance: enabledPermission == 0,
            canViewTransactions: enabledPermission == 1,
            canDeposit: enabledPermission == 2,
            canWithdraw: enabledPermission == 3,
            canTransfer: enabledPermission == 4,
            canCloseAccount: enabledPermission == 5,
            canManageSigners: enabledPermission == 6,
            canManageBeneficiaries: enabledPermission == 7);

        bool[] actualPermissions =
        {
            role.CanViewBalance,
            role.CanViewTransactions,
            role.CanDeposit,
            role.CanWithdraw,
            role.CanTransfer,
            role.CanCloseAccount,
            role.CanManageSigners,
            role.CanManageBeneficiaries
        };

        for (int i = 0; i < actualPermissions.Length; i++)
        {
            Assert.Equal(
                i == enabledPermission,
                actualPermissions[i]);
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("INVALID ROLE")]
    [InlineData("123456789012345678901")]
    public void Reconstitute_InvalidRoleCode_ThrowsArgumentException(
        string? roleCode)
    {
        ArgumentException exception =
            Assert.Throws<ArgumentException>(() =>
                RestoreRole(roleCode: roleCode!));

        Assert.Equal("roleCode", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Reconstitute_InvalidDescription_ThrowsArgumentException(
        string? description)
    {
        ArgumentException exception =
            Assert.Throws<ArgumentException>(() =>
                RestoreRole(description: description!));

        Assert.Equal("description", exception.ParamName);
    }

    [Theory]
    [InlineData(true,  true,  false, false)]
    [InlineData(true,  false, true,  false)]
    [InlineData(true,  false, false, true)]
    [InlineData(false, true,  true,  false)]
    [InlineData(false, true,  false, true)]
    [InlineData(false, false, true,  true)]
    [InlineData(true,  true,  true,  false)]
    [InlineData(true,  true,  false, true)]
    [InlineData(true,  false, true,  true)]
    [InlineData(false, true,  true,  true)]
    [InlineData(true,  true,  true,  true)]
    public void Reconstitute_InvalidOwnershipCombination_ThrowsArgumentException(
        bool isPrimaryOwner,
        bool isJointOwner,
        bool isPrimaryBorrower,
        bool isCoBorrower)
    {
        ArgumentException exception =
            Assert.Throws<ArgumentException>(() =>
                RestoreRole(
                    isPrimaryOwner: isPrimaryOwner,
                    isJointOwner: isJointOwner,
                    isPrimaryBorrower: isPrimaryBorrower,
                    isCoBorrower: isCoBorrower));

        Assert.Contains(
            "mutually exclusive",
            exception.Message);
    }
}

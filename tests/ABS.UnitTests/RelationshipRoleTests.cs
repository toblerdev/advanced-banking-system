using ABS.Domain.Constants;
using ABS.Domain.Entities;

namespace ABS.UnitTests;

public class RelationshipRoleTests
{
    private static readonly DateTimeOffset Timestamp =
        new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_ValidRole_ReturnsUnassignedRole()
    {
        RelationshipRole role = RelationshipRole.Create(
            roleCode: "PRIMARY_OWNER",
            description: "Primary account owner",
            timestamp: Timestamp,
            isPrimaryOwner: true);

        Assert.Equal(
            RelationshipRoleConstants.UnassignedRelationshipRoleId,
            role.RelationshipRoleId);

        Assert.Equal("PRIMARY_OWNER", role.RoleCode);
        Assert.Equal("Primary account owner", role.Description);
        Assert.True(role.IsPrimaryOwner);
    }

    [Fact]
    public void Create_DefaultRole_DeniesAllPermissions()
    {
        RelationshipRole role = RelationshipRole.Create(
            "DEFAULT_ROLE",
            "Default relationship role",
            Timestamp);

        Assert.False(role.CanViewBalance);
        Assert.False(role.CanViewTransactions);
        Assert.False(role.CanDeposit);
        Assert.False(role.CanWithdraw);
        Assert.False(role.CanTransfer);
        Assert.False(role.CanCloseAccount);
        Assert.False(role.CanManageSigners);
        Assert.False(role.CanManageBeneficiaries);
    }

    [Fact]
    public void Create_DefaultRole_IsNotAssignable()
    {
        RelationshipRole role = RelationshipRole.Create(
            "DEFAULT_ROLE",
            "Default relationship role",
            Timestamp);

        Assert.False(role.IsAssignable);
    }

    [Fact]
    public void Create_ExplicitlyAssignableRole_IsAssignable()
    {
        RelationshipRole role = RelationshipRole.Create(
            "INQUIRY_ONLY",
            "Inquiry access",
            Timestamp,
            isAssignable: true);

        Assert.True(role.IsAssignable);
    }

    [Theory]
    [InlineData("primary_owner", "PRIMARY_OWNER")]
    [InlineData("  joint_owner  ", "JOINT_OWNER")]
    [InlineData("Signer-01", "SIGNER-01")]
    [InlineData("A", "A")]
    [InlineData("12345678901234567890", "12345678901234567890")]
    public void Create_ValidRoleCode_NormalizesCode(
        string input,
        string expected)
    {
        RelationshipRole role = RelationshipRole.Create(
            input,
            "Test role",
            Timestamp);

        Assert.Equal(expected, role.RoleCode);
    }

    [Fact]
    public void Create_DescriptionWithWhitespace_TrimsDescription()
    {
        RelationshipRole role = RelationshipRole.Create(
            "TEST_ROLE",
            "  Test description  ",
            Timestamp);

        Assert.Equal("Test description", role.Description);
    }

    [Fact]
    public void Create_MaximumLengthDescription_IsAccepted()
    {
        string description = new(
            'A',
            RelationshipRoleConstants.DescriptionMaxLength);

        RelationshipRole role = RelationshipRole.Create(
            "TEST_ROLE",
            description,
            Timestamp);

        Assert.Equal(description, role.Description);
    }

    [Fact]
    public void Create_UnicodeDescription_IsAccepted()
    {
        RelationshipRole role = RelationshipRole.Create(
            "TEST_ROLE",
            "Account owner - 帳戶持有人",
            Timestamp);

        Assert.Equal(
            "Account owner - 帳戶持有人",
            role.Description);
    }

    [Theory]
    [InlineData(false, false, false, false)]
    [InlineData(true,  false, false, false)]
    [InlineData(false, true,  false, false)]
    [InlineData(false, false, true,  false)]
    [InlineData(false, false, false, true)]
    public void Create_ValidOwnershipCombination_PreservesIndicators(
        bool isPrimaryOwner,
        bool isJointOwner,
        bool isPrimaryBorrower,
        bool isCoBorrower)
    {
        RelationshipRole role = RelationshipRole.Create(
            "TEST_ROLE",
            "Test ownership classification",
            Timestamp,
            isPrimaryOwner: isPrimaryOwner,
            isJointOwner: isJointOwner,
            isPrimaryBorrower: isPrimaryBorrower,
            isCoBorrower: isCoBorrower);

        Assert.Equal(isPrimaryOwner, role.IsPrimaryOwner);
        Assert.Equal(isJointOwner, role.IsJointOwner);
        Assert.Equal(isPrimaryBorrower, role.IsPrimaryBorrower);
        Assert.Equal(isCoBorrower, role.IsCoBorrower);
    }

    [Fact]
    public void Create_AllPermissionsEnabled_PreservesPermissions()
    {
        RelationshipRole role = RelationshipRole.Create(
            "FULL_ACCESS",
            "Full relationship permissions",
            Timestamp,
            isPrimaryOwner: true,
            canViewBalance: true,
            canViewTransactions: true,
            canDeposit: true,
            canWithdraw: true,
            canTransfer: true,
            canCloseAccount: true,
            canManageSigners: true,
            canManageBeneficiaries: true);

        Assert.True(role.CanViewBalance);
        Assert.True(role.CanViewTransactions);
        Assert.True(role.CanDeposit);
        Assert.True(role.CanWithdraw);
        Assert.True(role.CanTransfer);
        Assert.True(role.CanCloseAccount);
        Assert.True(role.CanManageSigners);
        Assert.True(role.CanManageBeneficiaries);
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
    public void Create_SinglePermissionEnabled_OtherPermissionsRemainDenied(
        int enabledPermission)
    {
        RelationshipRole role = RelationshipRole.Create(
            "TEST_ROLE",
            "Individual permission test",
            Timestamp,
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

    [Fact]
    public void Create_PrimaryOwner_DoesNotAutomaticallyGrantPermissions()
    {
        RelationshipRole role = RelationshipRole.Create(
            "PRIMARY_OWNER",
            "Primary owner without permissions",
            Timestamp,
            isPrimaryOwner: true);

        Assert.True(role.IsPrimaryOwner);

        Assert.False(role.CanViewBalance);
        Assert.False(role.CanViewTransactions);
        Assert.False(role.CanDeposit);
        Assert.False(role.CanWithdraw);
        Assert.False(role.CanTransfer);
        Assert.False(role.CanCloseAccount);
        Assert.False(role.CanManageSigners);
        Assert.False(role.CanManageBeneficiaries);
    }

    [Fact]
    public void Create_NonOwnerRole_CanHaveExplicitPermissions()
    {
        RelationshipRole role = RelationshipRole.Create(
            "AUTHORIZED_SIGNER",
            "Authorized signer",
            Timestamp,
            canViewBalance: true,
            canDeposit: true,
            canWithdraw: true,
            isAssignable: true);

        Assert.False(role.IsPrimaryOwner);
        Assert.False(role.IsJointOwner);
        Assert.False(role.IsPrimaryBorrower);
        Assert.False(role.IsCoBorrower);

        Assert.True(role.CanViewBalance);
        Assert.True(role.CanDeposit);
        Assert.True(role.CanWithdraw);
        Assert.True(role.IsAssignable);
    }

    [Fact]
    public void Create_ValidTimestamp_InitializesAuditFields()
    {
        RelationshipRole role = RelationshipRole.Create(
            "TEST_ROLE",
            "Test audit fields",
            Timestamp);

        Assert.Equal(Timestamp, role.EffectiveFrom);
        Assert.Equal(Timestamp, role.CreatedAt);
        Assert.Equal(Timestamp, role.UpdatedAt);
    }

    [Fact]
    public void Create_NonUtcTimestamp_NormalizesAllTimestamps()
    {
        DateTimeOffset localTimestamp = new(
            2026, 1, 1, 8, 0, 0,
            TimeSpan.FromHours(8));

        RelationshipRole role = RelationshipRole.Create(
            "TEST_ROLE",
            "UTC normalization test",
            localTimestamp);

        Assert.Equal(Timestamp, role.EffectiveFrom);
        Assert.Equal(Timestamp, role.CreatedAt);
        Assert.Equal(Timestamp, role.UpdatedAt);

        Assert.Equal(TimeSpan.Zero, role.EffectiveFrom.Offset);
        Assert.Equal(TimeSpan.Zero, role.CreatedAt.Offset);
        Assert.Equal(TimeSpan.Zero, role.UpdatedAt.Offset);
    }
}

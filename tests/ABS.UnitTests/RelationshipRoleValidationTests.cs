using ABS.Domain.Constants;
using ABS.Domain.Entities;

namespace ABS.UnitTests;

public class RelationshipRoleValidationTests
{
    private static readonly DateTimeOffset Timestamp =
        new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    public void Create_MissingRoleCode_ThrowsArgumentException(
        string? roleCode)
    {
        ArgumentException exception =
            Assert.Throws<ArgumentException>(() =>
                RelationshipRole.Create(
                    roleCode!,
                    "Test role",
                    Timestamp));

        Assert.Equal("roleCode", exception.ParamName);
    }

    [Fact]
    public void Create_RoleCodeExceedsMaximumLength_ThrowsArgumentException()
    {
        string roleCode = new(
            'A',
            RelationshipRoleConstants.RoleCodeMaxLength + 1);

        ArgumentException exception =
            Assert.Throws<ArgumentException>(() =>
                RelationshipRole.Create(
                    roleCode,
                    "Test role",
                    Timestamp));

        Assert.Equal("roleCode", exception.ParamName);
    }

    [Theory]
    [InlineData("PRIMARY OWNER")]
    [InlineData("PRIMARY.OWNER")]
    [InlineData("PRIMARY/OWNER")]
    [InlineData("PRIMARY@OWNER")]
    [InlineData("PRIMARY+OWNER")]
    [InlineData("PRIMARY\tOWNER")]
    [InlineData("OWNER\nROLE")]
    [InlineData("所有者")]
    [InlineData("RÔLE")]
    [InlineData("ROLE\0CODE")]
    public void Create_InvalidRoleCode_ThrowsArgumentException(
        string roleCode)
    {
        ArgumentException exception =
            Assert.Throws<ArgumentException>(() =>
                RelationshipRole.Create(
                    roleCode,
                    "Test role",
                    Timestamp));

        Assert.Equal("roleCode", exception.ParamName);
    }

    [Fact]
    public void Create_RoleCodeContainsInvalidUnicode_ThrowsArgumentException()
    {
        string roleCode = "ROLE" + '\uD800';

        ArgumentException exception =
            Assert.Throws<ArgumentException>(() =>
                RelationshipRole.Create(
                    roleCode,
                    "Test role",
                    Timestamp));

        Assert.Equal("roleCode", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    public void Create_MissingDescription_ThrowsArgumentException(
        string? description)
    {
        ArgumentException exception =
            Assert.Throws<ArgumentException>(() =>
                RelationshipRole.Create(
                    "TEST_ROLE",
                    description!,
                    Timestamp));

        Assert.Equal("description", exception.ParamName);
    }

    [Fact]
    public void Create_DescriptionExceedsMaximumLength_ThrowsArgumentException()
    {
        string description = new(
            'A',
            RelationshipRoleConstants.DescriptionMaxLength + 1);

        ArgumentException exception =
            Assert.Throws<ArgumentException>(() =>
                RelationshipRole.Create(
                    "TEST_ROLE",
                    description,
                    Timestamp));

        Assert.Equal("description", exception.ParamName);
    }

    [Fact]
    public void Create_DescriptionContainsNullCharacter_ThrowsArgumentException()
    {
        ArgumentException exception =
            Assert.Throws<ArgumentException>(() =>
                RelationshipRole.Create(
                    "TEST_ROLE",
                    "Invalid\0description",
                    Timestamp));

        Assert.Equal("description", exception.ParamName);
    }

    [Fact]
    public void Create_DescriptionContainsInvalidUnicode_ThrowsArgumentException()
    {
        string description = "Invalid description" + '\uD800';

        ArgumentException exception =
            Assert.Throws<ArgumentException>(() =>
                RelationshipRole.Create(
                    "TEST_ROLE",
                    description,
                    Timestamp));

        Assert.Equal("description", exception.ParamName);
    }

    [Theory]
    // Exactly two active indicators
    [InlineData(true,  true,  false, false)]
    [InlineData(true,  false, true,  false)]
    [InlineData(true,  false, false, true)]
    [InlineData(false, true,  true,  false)]
    [InlineData(false, true,  false, true)]
    [InlineData(false, false, true,  true)]

    // Exactly three active indicators
    [InlineData(true,  true,  true,  false)]
    [InlineData(true,  true,  false, true)]
    [InlineData(true,  false, true,  true)]
    [InlineData(false, true,  true,  true)]

    // All four active indicators
    [InlineData(true,  true,  true,  true)]
    public void Create_InvalidOwnershipCombination_ThrowsArgumentException(
        bool isPrimaryOwner,
        bool isJointOwner,
        bool isPrimaryBorrower,
        bool isCoBorrower)
    {
        ArgumentException exception =
            Assert.Throws<ArgumentException>(() =>
                RelationshipRole.Create(
                    "TEST_ROLE",
                    "Invalid ownership configuration",
                    Timestamp,
                    isPrimaryOwner: isPrimaryOwner,
                    isJointOwner: isJointOwner,
                    isPrimaryBorrower: isPrimaryBorrower,
                    isCoBorrower: isCoBorrower));

        Assert.Contains(
            "mutually exclusive",
            exception.Message);
    }
}

using ABS.Domain.Constants;
using ABS.Domain.Entities;
using Xunit;

namespace ABS.UnitTests;

public class RestrictionTypeTests
{
    private static readonly DateTimeOffset Timestamp =
        new(2026, 12, 17, 8, 0, 0, TimeSpan.Zero);

    public static IEnumerable<object[]> BlockingFlagCombinations()
    {
        return Enumerable.Range(0, 64)
            .Select(mask => new object[] { mask });
    }

    [Theory]
    [MemberData(nameof(BlockingFlagCombinations))]
    public void Create_ValidatesAllBlockingFlagCombinations(
        int mask)
    {
        if (mask == 0)
        {
            Assert.Throws<ArgumentException>(
                () => CreateRestrictionType(mask));

            return;
        }

        RestrictionType restrictionType =
            CreateRestrictionType(mask);

        AssertBlockingFlags(restrictionType, mask);
    }

    [Theory]
    [MemberData(nameof(BlockingFlagCombinations))]
    public void Reconstitute_ValidatesAllBlockingFlagCombinations(
        int mask)
    {
        if (mask == 0)
        {
            Assert.Throws<ArgumentException>(
                () => ReconstituteRestrictionType(mask));

            return;
        }

        RestrictionType restrictionType =
            ReconstituteRestrictionType(mask);

        AssertBlockingFlags(restrictionType, mask);
    }

    [Fact]
    public void Create_InitializesExpectedState()
    {
        RestrictionType restrictionType =
            RestrictionType.Create(
                restrictionCode: " debit-restriction ",
                description: "  Debit restriction  ",
                timestamp: Timestamp,
                blockDeposits: false,
                blockWithdrawals: true,
                blockTransfersIn: false,
                blockTransfersOut: true,
                blockAccountClosure: false,
                blockOwnershipChanges: false);

        Assert.Equal(
            RestrictionTypeConstants.UnassignedRestrictionTypeId,
            restrictionType.RestrictionTypeId);

        Assert.Equal(
            "DEBIT-RESTRICTION",
            restrictionType.RestrictionCode);

        Assert.Equal(
            "Debit restriction",
            restrictionType.Description);

        Assert.True(restrictionType.IsAssignable);

        Assert.Equal(Timestamp, restrictionType.EffectiveFrom);
        Assert.Equal(Timestamp, restrictionType.CreatedAt);
        Assert.Equal(Timestamp, restrictionType.UpdatedAt);

        AssertBlockingFlags(restrictionType, 10);
    }

    [Fact]
    public void Create_PermitsExplicitlyNonassignableType()
    {
        RestrictionType restrictionType =
            CreateRestrictionType(
                mask: 1,
                isAssignable: false);

        Assert.False(restrictionType.IsAssignable);
        Assert.True(restrictionType.BlockDeposits);
    }

    [Fact]
    public void Reconstitute_PreservesPersistedState()
    {
        DateTimeOffset effectiveFrom =
            Timestamp.AddDays(1);

        DateTimeOffset updatedAt =
            Timestamp.AddDays(2);

        RestrictionType restrictionType =
            ReconstituteRestrictionType(
                mask: 63,
                restrictionTypeId: 9101L,
                restrictionCode: "LEGAL-FREEZE",
                description: "Legal freeze",
                effectiveFrom: effectiveFrom,
                createdAt: Timestamp,
                updatedAt: updatedAt,
                isAssignable: false);

        Assert.Equal(9101L, restrictionType.RestrictionTypeId);

        Assert.Equal(
            "LEGAL-FREEZE",
            restrictionType.RestrictionCode);

        Assert.Equal(
            "Legal freeze",
            restrictionType.Description);

        Assert.Equal(
            effectiveFrom,
            restrictionType.EffectiveFrom);

        Assert.Equal(Timestamp, restrictionType.CreatedAt);
        Assert.Equal(updatedAt, restrictionType.UpdatedAt);

        Assert.False(restrictionType.IsAssignable);

        AssertBlockingFlags(restrictionType, 63);
    }

    [Theory]
    [InlineData("a", "A")]
    [InlineData(" debit ", "DEBIT")]
    [InlineData("freeze_01", "FREEZE_01")]
    [InlineData("AbC-123", "ABC-123")]
    [InlineData("12345678901234567890", "12345678901234567890")]
    public void Create_NormalizesValidRestrictionCode(
        string suppliedCode,
        string expectedCode)
    {
        RestrictionType restrictionType =
            CreateRestrictionType(
                mask: 1,
                restrictionCode: suppliedCode);

        Assert.Equal(
            expectedCode,
            restrictionType.RestrictionCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("DEBIT RESTRICTION")]
    [InlineData("DEBIT.RESTRICTION")]
    [InlineData("DEBIT/RESTRICTION")]
    [InlineData("DÉBIT")]
    [InlineData("限制")]
    [InlineData("DEBIT\nBLOCK")]
    [InlineData("123456789012345678901")]
    public void Create_RejectsInvalidRestrictionCode(
        string? restrictionCode)
    {
        Assert.Throws<ArgumentException>(
            "restrictionCode",
            () => CreateRestrictionType(
                mask: 1,
                restrictionCode: restrictionCode!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" debit")]
    [InlineData("DEBIT ")]
    [InlineData("debit")]
    [InlineData("Debit")]
    [InlineData("DEBIT BLOCK")]
    [InlineData("DEBIT.BLOCK")]
    [InlineData("DÉBIT")]
    [InlineData("123456789012345678901")]
    public void Reconstitute_RejectsNoncanonicalRestrictionCode(
        string? restrictionCode)
    {
        Assert.Throws<ArgumentException>(
            "restrictionCode",
            () => ReconstituteRestrictionType(
                mask: 1,
                restrictionCode: restrictionCode!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Invalid\nDescription")]
    [InlineData("Invalid\rDescription")]
    [InlineData("Invalid\tDescription")]
    [InlineData("\tDescription")]
    [InlineData("Description\n")]
    [InlineData("Invalid\0Description")]
    [InlineData("Invalid\u2028Description")]
    [InlineData("Invalid\u2029Description")]
    public void Create_RejectsInvalidDescription(
        string? description)
    {
        Assert.Throws<ArgumentException>(
            "description",
            () => CreateRestrictionType(
                mask: 1,
                description: description!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" Description")]
    [InlineData("Description ")]
    [InlineData("Invalid\nDescription")]
    [InlineData("Invalid\rDescription")]
    [InlineData("Invalid\tDescription")]
    [InlineData("Invalid\0Description")]
    [InlineData("Invalid\u2028Description")]
    [InlineData("Invalid\u2029Description")]
    public void Reconstitute_RejectsInvalidDescription(
        string? description)
    {
        Assert.Throws<ArgumentException>(
            "description",
            () => ReconstituteRestrictionType(
                mask: 1,
                description: description!));
    }

    [Fact]
    public void Create_AcceptsMultilingualDescription()
    {
        string description =
            "  Withdrawal restriction / 提款限制  ";

        RestrictionType restrictionType =
            CreateRestrictionType(
                mask: 2,
                description: description);

        Assert.Equal(
            "Withdrawal restriction / 提款限制",
            restrictionType.Description);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Factories_Accept255UnicodeScalars(
        bool reconstitute)
    {
        string description =
            string.Concat(
                Enumerable.Repeat("\U0001F512", 255));

        RestrictionType restrictionType =
            reconstitute
                ? ReconstituteRestrictionType(
                    mask: 1,
                    description: description)
                : CreateRestrictionType(
                    mask: 1,
                    description: description);

        Assert.Equal(
            description,
            restrictionType.Description);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Factories_Reject256UnicodeScalars(
        bool reconstitute)
    {
        string description =
            string.Concat(
                Enumerable.Repeat("\U0001F512", 256));

        Assert.Throws<ArgumentException>(
            "description",
            () =>
            {
                if (reconstitute)
                {
                    ReconstituteRestrictionType(
                        mask: 1,
                        description: description);
                }
                else
                {
                    CreateRestrictionType(
                        mask: 1,
                        description: description);
                }
            });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Factories_RejectInvalidUnicode(
        bool reconstitute)
    {
        string description =
            "Invalid " + (char)0xD800;

        Assert.Throws<ArgumentException>(
            "description",
            () =>
            {
                if (reconstitute)
                {
                    ReconstituteRestrictionType(
                        mask: 1,
                        description: description);
                }
                else
                {
                    CreateRestrictionType(
                        mask: 1,
                        description: description);
                }
            });
    }

    [Fact]
    public void Create_NormalizesTimestampToUtc()
    {
        DateTimeOffset timestamp =
            Timestamp.ToOffset(
                TimeSpan.FromHours(8));

        RestrictionType restrictionType =
            CreateRestrictionType(
                mask: 1,
                timestamp: timestamp);

        Assert.Equal(Timestamp, restrictionType.EffectiveFrom);
        Assert.Equal(Timestamp, restrictionType.CreatedAt);
        Assert.Equal(Timestamp, restrictionType.UpdatedAt);

        Assert.Equal(
            TimeSpan.Zero,
            restrictionType.EffectiveFrom.Offset);

        Assert.Equal(
            TimeSpan.Zero,
            restrictionType.CreatedAt.Offset);

        Assert.Equal(
            TimeSpan.Zero,
            restrictionType.UpdatedAt.Offset);
    }

    [Fact]
    public void Create_RejectsDefaultTimestamp()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            "timestamp",
            () => CreateRestrictionType(
                mask: 1,
                timestamp: DateTimeOffset.MinValue));
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(long.MinValue)]
    public void Reconstitute_RejectsInvalidIdentity(
        long restrictionTypeId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            "restrictionTypeId",
            () => ReconstituteRestrictionType(
                mask: 1,
                restrictionTypeId: restrictionTypeId));
    }

    [Fact]
    public void Reconstitute_NormalizesAllTimestampsToUtc()
    {
        RestrictionType restrictionType =
            ReconstituteRestrictionType(
                mask: 1,
                effectiveFrom:
                    Timestamp.ToOffset(TimeSpan.FromHours(8)),
                createdAt:
                    Timestamp.ToOffset(TimeSpan.FromHours(-5)),
                updatedAt:
                    Timestamp.ToOffset(TimeSpan.FromHours(3)));

        Assert.Equal(Timestamp, restrictionType.EffectiveFrom);
        Assert.Equal(Timestamp, restrictionType.CreatedAt);
        Assert.Equal(Timestamp, restrictionType.UpdatedAt);

        Assert.Equal(
            TimeSpan.Zero,
            restrictionType.EffectiveFrom.Offset);

        Assert.Equal(
            TimeSpan.Zero,
            restrictionType.CreatedAt.Offset);

        Assert.Equal(
            TimeSpan.Zero,
            restrictionType.UpdatedAt.Offset);
    }

    [Fact]
    public void Reconstitute_RejectsDefaultEffectiveFrom()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            "effectiveFrom",
            () => ReconstituteRestrictionType(
                mask: 1,
                effectiveFrom: DateTimeOffset.MinValue));
    }

    [Fact]
    public void Reconstitute_RejectsDefaultCreatedAt()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            "createdAt",
            () => ReconstituteRestrictionType(
                mask: 1,
                createdAt: DateTimeOffset.MinValue));
    }

    [Fact]
    public void Reconstitute_RejectsDefaultUpdatedAt()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            "updatedAt",
            () => ReconstituteRestrictionType(
                mask: 1,
                updatedAt: DateTimeOffset.MinValue));
    }

    [Fact]
    public void Reconstitute_RejectsUpdatedAtBeforeCreatedAt()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            "updatedAt",
            () => ReconstituteRestrictionType(
                mask: 1,
                updatedAt: Timestamp.AddTicks(-1)));
    }

    [Fact]
    public void Reconstitute_RejectsEffectiveFromBeforeCreatedAt()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            "effectiveFrom",
            () => ReconstituteRestrictionType(
                mask: 1,
                effectiveFrom: Timestamp.AddTicks(-1)));
    }

    [Fact]
    public void Reconstitute_RejectsEffectiveFromAfterUpdatedAt()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            "effectiveFrom",
            () => ReconstituteRestrictionType(
                mask: 1,
                effectiveFrom: Timestamp.AddTicks(1)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Reconstitute_AcceptsEffectiveTimestampBoundary(
        int boundary)
    {
        DateTimeOffset updatedAt =
            Timestamp.AddDays(1);

        DateTimeOffset effectiveFrom =
            boundary == 0
                ? Timestamp
                : updatedAt;

        RestrictionType restrictionType =
            ReconstituteRestrictionType(
                mask: 1,
                effectiveFrom: effectiveFrom,
                createdAt: Timestamp,
                updatedAt: updatedAt);

        Assert.Equal(
            effectiveFrom,
            restrictionType.EffectiveFrom);
    }

    [Fact]
    public void Create_ReturnsIndependentEntities()
    {
        RestrictionType first =
            CreateRestrictionType(mask: 1);

        RestrictionType second =
            CreateRestrictionType(mask: 2);

        Assert.NotSame(first, second);

        Assert.True(first.BlockDeposits);
        Assert.False(second.BlockDeposits);

        Assert.False(first.BlockWithdrawals);
        Assert.True(second.BlockWithdrawals);
    }

    private static RestrictionType CreateRestrictionType(
        int mask,
        string restrictionCode = "TEST-RESTRICTION",
        string description = "Synthetic restriction type",
        DateTimeOffset? timestamp = null,
        bool isAssignable = true)
    {
        return RestrictionType.Create(
            restrictionCode: restrictionCode,
            description: description,
            timestamp: timestamp ?? Timestamp,
            blockDeposits: (mask & 1) != 0,
            blockWithdrawals: (mask & 2) != 0,
            blockTransfersIn: (mask & 4) != 0,
            blockTransfersOut: (mask & 8) != 0,
            blockAccountClosure: (mask & 16) != 0,
            blockOwnershipChanges: (mask & 32) != 0,
            isAssignable: isAssignable);
    }

    private static RestrictionType ReconstituteRestrictionType(
        int mask,
        long restrictionTypeId = 9101L,
        string restrictionCode = "TEST-RESTRICTION",
        string description = "Synthetic restriction type",
        DateTimeOffset? effectiveFrom = null,
        DateTimeOffset? createdAt = null,
        DateTimeOffset? updatedAt = null,
        bool isAssignable = true)
    {
        return RestrictionType.Reconstitute(
            restrictionTypeId: restrictionTypeId,
            restrictionCode: restrictionCode,
            description: description,
            effectiveFrom: effectiveFrom ?? Timestamp,
            createdAt: createdAt ?? Timestamp,
            updatedAt: updatedAt ?? Timestamp,
            blockDeposits: (mask & 1) != 0,
            blockWithdrawals: (mask & 2) != 0,
            blockTransfersIn: (mask & 4) != 0,
            blockTransfersOut: (mask & 8) != 0,
            blockAccountClosure: (mask & 16) != 0,
            blockOwnershipChanges: (mask & 32) != 0,
            isAssignable: isAssignable);
    }

    private static void AssertBlockingFlags(
        RestrictionType restrictionType,
        int mask)
    {
        Assert.Equal(
            (mask & 1) != 0,
            restrictionType.BlockDeposits);

        Assert.Equal(
            (mask & 2) != 0,
            restrictionType.BlockWithdrawals);

        Assert.Equal(
            (mask & 4) != 0,
            restrictionType.BlockTransfersIn);

        Assert.Equal(
            (mask & 8) != 0,
            restrictionType.BlockTransfersOut);

        Assert.Equal(
            (mask & 16) != 0,
            restrictionType.BlockAccountClosure);

        Assert.Equal(
            (mask & 32) != 0,
            restrictionType.BlockOwnershipChanges);
    }
}

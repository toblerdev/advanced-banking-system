using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.Services;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public class AccountRestrictionSnapshotTests
{
    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(long.MinValue)]
    public void Constructor_RejectsInvalidAccountIdentity(
        long accountId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            "accountId",
            () => AccountRestrictionEvaluationTestData.CreateSnapshot(
                accountId: accountId));
    }

    [Fact]
    public void Constructor_RejectsDefaultTimestamp()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            "effectiveAt",
            () => AccountRestrictionEvaluationTestData.CreateSnapshot(
                effectiveAt: DateTimeOffset.MinValue));
    }

    [Fact]
    public void Constructor_RejectsMissingRestrictionCollection()
    {
        Assert.Throws<ArgumentNullException>(
            "restrictions",
            () => new AccountRestrictionSnapshot(
                AccountRestrictionTestData.AccountId,
                AccountRestrictionTestData.EffectiveAt,
                null!,
                Array.Empty<RestrictionType>(),
                true,
                true));
    }

    [Fact]
    public void Constructor_RejectsMissingTypeCollection()
    {
        Assert.Throws<ArgumentNullException>(
            "restrictionTypes",
            () => new AccountRestrictionSnapshot(
                AccountRestrictionTestData.AccountId,
                AccountRestrictionTestData.EffectiveAt,
                Array.Empty<AccountRestriction>(),
                null!,
                true,
                true));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Constructor_PreservesVerificationMetadata(
        bool isComplete,
        bool isVerified)
    {
        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                isComplete: isComplete,
                isVerified: isVerified);

        Assert.Equal(isComplete, snapshot.IsComplete);

        Assert.Equal(isVerified, snapshot.IsVerified);

        Assert.Equal(
            AccountRestrictionTestData.AccountId,
            snapshot.AccountId);
    }

    [Fact]
    public void Constructor_NormalizesTimestampToUtc()
    {
        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                effectiveAt:
                    AccountRestrictionTestData.EffectiveAt
                        .ToOffset(TimeSpan.FromHours(8)));

        Assert.Equal(
            AccountRestrictionTestData.EffectiveAt,
            snapshot.EffectiveAt);

        Assert.Equal(
            TimeSpan.Zero,
            snapshot.EffectiveAt.Offset);
    }

    [Fact]
    public void Constructor_DefensivelyCopiesInputArrays()
    {
        AccountRestriction originalRestriction =
            AccountRestrictionTestData.CreateRestriction();

        RestrictionType originalType =
            AccountRestrictionTestData.CreateType();

        AccountRestriction[] restrictions =
        [
            originalRestriction
        ];

        RestrictionType[] types =
        [
            originalType
        ];

        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                restrictions: restrictions,
                restrictionTypes: types);

        restrictions[0] =
            AccountRestrictionTestData.CreateRestriction(
                restrictionId: 1002L);

        types[0] =
            AccountRestrictionTestData.CreateType(
                mask: 2);

        Assert.Same(
            originalRestriction,
            Assert.Single(snapshot.Restrictions));

        Assert.Same(
            originalType,
            Assert.Single(snapshot.RestrictionTypes));
    }

    [Fact]
    public void Constructor_DefensivelyCopiesInputLists()
    {
        List<AccountRestriction> restrictions =
        [
            AccountRestrictionTestData.CreateRestriction()
        ];

        List<RestrictionType> types =
        [
            AccountRestrictionTestData.CreateType()
        ];

        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                restrictions: restrictions,
                restrictionTypes: types);

        restrictions.Clear();

        types.Clear();

        Assert.Single(snapshot.Restrictions);

        Assert.Single(snapshot.RestrictionTypes);
    }

    [Fact]
    public void Snapshot_RestrictionCollectionCannotBeModified()
    {
        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                restrictions:
                [
                    AccountRestrictionTestData.CreateRestriction()
                ]);

        IList<AccountRestriction> collection =
            Assert.IsAssignableFrom<IList<AccountRestriction>>(
                snapshot.Restrictions);

        Assert.Throws<NotSupportedException>(
            () => collection.Clear());

        Assert.Throws<NotSupportedException>(
            () => collection[0] =
                AccountRestrictionTestData.CreateRestriction(
                    restrictionId: 1002L));

        Assert.Single(snapshot.Restrictions);
    }

    [Fact]
    public void Snapshot_TypeCollectionCannotBeModified()
    {
        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                restrictionTypes:
                [
                    AccountRestrictionTestData.CreateType()
                ]);

        IList<RestrictionType> collection =
            Assert.IsAssignableFrom<IList<RestrictionType>>(
                snapshot.RestrictionTypes);

        Assert.Throws<NotSupportedException>(
            () => collection.Clear());

        Assert.Throws<NotSupportedException>(
            () => collection[0] =
                AccountRestrictionTestData.CreateType(mask: 2));

        Assert.Single(snapshot.RestrictionTypes);
    }

    [Fact]
    public void EvaluationResult_BlockingIdentitiesCannotBeModified()
    {
        AccountRestrictionSnapshot snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                restrictions:
                [
                    AccountRestrictionTestData.CreateRestriction()
                ],
                restrictionTypes:
                [
                    AccountRestrictionTestData.CreateType()
                ]);

        AccountRestrictionEvaluationResult result =
            AccountRestrictionEvaluator.Evaluate(
                AccountRestrictionTestData.CreateAccount(),
                AccountRestrictionOperation.Deposit,
                snapshot,
                AccountRestrictionTestData.EffectiveAt);

        Assert.Equal(
            AccountRestrictionEvaluationStatus.Blocked,
            result.Status);

        IList<long> collection =
            Assert.IsAssignableFrom<IList<long>>(
                result.BlockingRestrictionIds);

        Assert.Throws<NotSupportedException>(
            () => collection.Clear());

        Assert.Throws<NotSupportedException>(
            () => collection[0] = 9999L);

        Assert.Equal(
            AccountRestrictionTestData.RestrictionId,
            Assert.Single(result.BlockingRestrictionIds));
    }
}

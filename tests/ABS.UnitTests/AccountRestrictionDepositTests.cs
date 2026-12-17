using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public class AccountRestrictionDepositTests
{
    public static IEnumerable<object[]> BlockingFlagCases()
    {
        for (int mask = 1; mask <= 63; mask++)
        {
            yield return [mask, (mask & 1) != 0];
        }
    }

    [Theory]
    [InlineData(AccountTypeConstants.CheckingId)]
    [InlineData(AccountTypeConstants.SavingsId)]
    public void Deposit_AuthoritativeEmptySnapshot_AllowsDeposit(
        long accountTypeId)
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount(
                accountTypeId: accountTypeId,
                balance: 2500.00m);

        DateTimeOffset createdAt = account.CreatedAt;
        DateTimeOffset statusEffectiveFrom =
            account.StatusEffectiveFrom;
        DateTimeOffset productEffectiveFrom =
            account.ProductEffectiveFrom;

        AccountProduct product = account.Product;
        AccountStatus status = account.Status;

        account.Deposit(
            100.00m,
            AccountRestrictionTestData.EffectiveAt,
            CreateSnapshot());

        Assert.Equal(2600.00m, account.Balance);

        Assert.Equal(
            AccountRestrictionTestData.EffectiveAt,
            account.UpdatedAt);

        Assert.Equal(createdAt, account.CreatedAt);

        Assert.Equal(
            statusEffectiveFrom,
            account.StatusEffectiveFrom);

        Assert.Equal(
            productEffectiveFrom,
            account.ProductEffectiveFrom);

        Assert.Same(product, account.Product);
        Assert.Same(status, account.Status);
    }

    [Theory]
    [MemberData(nameof(BlockingFlagCases))]
    public void Deposit_RespectsAllRestrictionFlagCombinations(
        int mask,
        bool shouldBlock)
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount(
                balance: 2500.00m);

        RestrictionType restrictionType =
            AccountRestrictionTestData.CreateType(
                mask: mask);

        AccountRestriction restriction =
            AccountRestrictionTestData.CreateRestriction();

        AccountRestrictionSnapshot snapshot =
            CreateSnapshot(
                restrictions: [restriction],
                restrictionTypes: [restrictionType]);

        if (shouldBlock)
        {
            AssertRejected(account, snapshot, "Blocked");
        }
        else
        {
            account.Deposit(
                100.00m,
                AccountRestrictionTestData.EffectiveAt,
                snapshot);

            Assert.Equal(2600.00m, account.Balance);

            Assert.Equal(
                AccountRestrictionTestData.EffectiveAt,
                account.UpdatedAt);
        }
    }

    [Fact]
    public void Deposit_RetiredBlockingType_StillBlocksDeposit()
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount();

        RestrictionType restrictionType =
            AccountRestrictionTestData.CreateType(
                mask: 1,
                isAssignable: false);

        AssertRejected(
            account,
            CreateSnapshot(
                restrictions:
                [
                    AccountRestrictionTestData.CreateRestriction()
                ],
                restrictionTypes: [restrictionType]),
            "Blocked");
    }

    [Fact]
    public void Deposit_RetiredUnrelatedType_DoesNotBlockDeposit()
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount(
                balance: 2500.00m);

        RestrictionType restrictionType =
            AccountRestrictionTestData.CreateType(
                mask: 62,
                isAssignable: false);

        account.Deposit(
            100.00m,
            AccountRestrictionTestData.EffectiveAt,
            CreateSnapshot(
                restrictions:
                [
                    AccountRestrictionTestData.CreateRestriction()
                ],
                restrictionTypes: [restrictionType]));

        Assert.Equal(2600.00m, account.Balance);
    }

    [Fact]
    public void Deposit_OneBlockingRestrictionDeniesOperation()
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount();

        RestrictionType nonBlockingType =
            AccountRestrictionTestData.CreateType(
                restrictionTypeId: 9101L,
                mask: 2);

        RestrictionType blockingType =
            AccountRestrictionTestData.CreateType(
                restrictionTypeId: 9102L,
                mask: 1);

        AccountRestriction first =
            AccountRestrictionTestData.CreateRestriction(
                restrictionId: 1001L,
                restrictionTypeId: 9101L);

        AccountRestriction second =
            AccountRestrictionTestData.CreateRestriction(
                restrictionId: 1002L,
                restrictionTypeId: 9102L);

        AssertRejected(
            account,
            CreateSnapshot(
                restrictions: [first, second],
                restrictionTypes:
                [
                    nonBlockingType,
                    blockingType
                ]),
            "Blocked");
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public void Deposit_RejectsNonAuthoritativeSnapshot(
        bool isComplete,
        bool isVerified)
    {
        AssertRejected(
            AccountRestrictionTestData.CreateAccount(),
            CreateSnapshot(
                isComplete: isComplete,
                isVerified: isVerified),
            "Indeterminate");
    }

    [Fact]
    public void Deposit_RejectsNullSnapshot()
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount();

        var before =
            AccountRestrictionTestData.CaptureAccountState(
                account);

        ArgumentNullException exception =
            Assert.Throws<ArgumentNullException>(
                () => account.Deposit(
                    100.00m,
                    AccountRestrictionTestData.EffectiveAt,
                    null!));

        Assert.Equal(
            "restrictionSnapshot",
            exception.ParamName);

        Assert.Equal(
            before,
            AccountRestrictionTestData.CaptureAccountState(
                account));
    }

    [Fact]
    public void Deposit_RejectsSnapshotForDifferentAccount()
    {
        AssertRejected(
            AccountRestrictionTestData.CreateAccount(),
            CreateSnapshot(
                accountId:
                    AccountRestrictionTestData.AccountId + 1L),
            "Indeterminate");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void Deposit_RejectsMismatchedSnapshotTimestamp(
        int offsetSeconds)
    {
        AssertRejected(
            AccountRestrictionTestData.CreateAccount(),
            CreateSnapshot(
                effectiveAt:
                    AccountRestrictionTestData.EffectiveAt
                        .AddSeconds(offsetSeconds)),
            "Indeterminate");
    }

    [Fact]
    public void Deposit_RejectsMissingRestrictionType()
    {
        AssertRejected(
            AccountRestrictionTestData.CreateAccount(),
            CreateSnapshot(
                restrictions:
                [
                    AccountRestrictionTestData.CreateRestriction()
                ]),
            "Indeterminate");
    }

    [Fact]
    public void Deposit_RejectsForeignRestriction()
    {
        AssertRejected(
            AccountRestrictionTestData.CreateAccount(),
            CreateSnapshot(
                restrictions:
                [
                    AccountRestrictionTestData.CreateRestriction(
                        accountId:
                            AccountRestrictionTestData.AccountId + 1L)
                ],
                restrictionTypes:
                [
                    AccountRestrictionTestData.CreateType()
                ]),
            "Indeterminate");
    }

    [Fact]
    public void Deposit_RejectsDuplicateRestrictionIdentity()
    {
        AccountRestriction restriction =
            AccountRestrictionTestData.CreateRestriction();

        AssertRejected(
            AccountRestrictionTestData.CreateAccount(),
            CreateSnapshot(
                restrictions: [restriction, restriction],
                restrictionTypes:
                [
                    AccountRestrictionTestData.CreateType()
                ]),
            "Indeterminate");
    }

    [Fact]
    public void Deposit_RejectsConflictingRestrictionDefinitions()
    {
        AssertRejected(
            AccountRestrictionTestData.CreateAccount(),
            CreateSnapshot(
                restrictions:
                [
                    AccountRestrictionTestData.CreateRestriction()
                ],
                restrictionTypes:
                [
                    AccountRestrictionTestData.CreateType(
                        mask: 1),
                    AccountRestrictionTestData.CreateType(
                        mask: 2)
                ]),
            "Indeterminate");
    }

    [Fact]
    public void Deposit_RejectsFutureEffectiveRestriction()
    {
        AssertRejected(
            AccountRestrictionTestData.CreateAccount(),
            CreateSnapshot(
                restrictions:
                [
                    AccountRestrictionTestData.CreateRestriction(
                        effectiveFrom:
                            AccountRestrictionTestData.EffectiveAt
                                .AddTicks(1))
                ],
                restrictionTypes:
                [
                    AccountRestrictionTestData.CreateType()
                ]),
            "Indeterminate");
    }

    [Fact]
    public void Deposit_RejectsFutureEffectiveRestrictionType()
    {
        AssertRejected(
            AccountRestrictionTestData.CreateAccount(),
            CreateSnapshot(
                restrictions:
                [
                    AccountRestrictionTestData.CreateRestriction()
                ],
                restrictionTypes:
                [
                    AccountRestrictionTestData.CreateType(
                        effectiveFrom:
                            AccountRestrictionTestData.EffectiveAt
                                .AddTicks(1))
                ]),
            "Indeterminate");
    }

    [Fact]
    public void Deposit_AcceptsEquivalentNonUtcTimestamp()
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount();

        DateTimeOffset localTimestamp =
            AccountRestrictionTestData.EffectiveAt
                .ToOffset(TimeSpan.FromHours(8));

        account.Deposit(
            100.00m,
            localTimestamp,
            CreateSnapshot());

        Assert.Equal(100.00m, account.Balance);

        Assert.Equal(
            AccountRestrictionTestData.EffectiveAt,
            account.UpdatedAt);

        Assert.Equal(
            TimeSpan.Zero,
            account.UpdatedAt.Offset);
    }

    [Fact]
    public void Deposit_RestrictionEffectiveAtBoundary_Blocks()
    {
        AssertRejected(
            AccountRestrictionTestData.CreateAccount(),
            CreateSnapshot(
                restrictions:
                [
                    AccountRestrictionTestData.CreateRestriction(
                        effectiveFrom:
                            AccountRestrictionTestData.EffectiveAt)
                ],
                restrictionTypes:
                [
                    AccountRestrictionTestData.CreateType()
                ]),
            "Blocked");
    }

    [Fact]
    public void Deposit_RejectsOldSnapshotAtLaterOperation()
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount();

        AccountRestrictionSnapshot originalSnapshot =
            CreateSnapshot();

        account.Deposit(
            100.00m,
            AccountRestrictionTestData.EffectiveAt,
            originalSnapshot);

        DateTimeOffset later =
            AccountRestrictionTestData.EffectiveAt
                .AddMinutes(1);

        var before =
            AccountRestrictionTestData.CaptureAccountState(
                account);

        InvalidOperationException exception =
            Assert.Throws<InvalidOperationException>(
                () => account.Deposit(
                    200.00m,
                    later,
                    originalSnapshot));

        Assert.Contains(
            "Indeterminate",
            exception.Message);

        Assert.Equal(
            before,
            AccountRestrictionTestData.CaptureAccountState(
                account));

        account.Deposit(
            200.00m,
            later,
            CreateSnapshot(effectiveAt: later));

        Assert.Equal(300.00m, account.Balance);
        Assert.Equal(later, account.UpdatedAt);
    }

    private static void AssertRejected(
        BankAccount account,
        AccountRestrictionSnapshot snapshot,
        string expectedStatus)
    {
        var before =
            AccountRestrictionTestData.CaptureAccountState(
                account);

        InvalidOperationException exception =
            Assert.Throws<InvalidOperationException>(
                () => account.Deposit(
                    100.00m,
                    AccountRestrictionTestData.EffectiveAt,
                    snapshot));

        Assert.Contains(
            expectedStatus,
            exception.Message);

        Assert.Equal(
            before,
            AccountRestrictionTestData.CaptureAccountState(
                account));
    }

    private static AccountRestrictionSnapshot CreateSnapshot(
        long accountId =
            AccountRestrictionTestData.AccountId,
        DateTimeOffset? effectiveAt = null,
        AccountRestriction[]? restrictions = null,
        RestrictionType[]? restrictionTypes = null,
        bool isComplete = true,
        bool isVerified = true)
    {
        return new AccountRestrictionSnapshot(
            accountId,
            effectiveAt ??
                AccountRestrictionTestData.EffectiveAt,
            restrictions ?? [],
            restrictionTypes ?? [],
            isComplete,
            isVerified);
    }
}

using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public class AccountRestrictionTests
{
    [Theory]
    [InlineData(AccountStatusConstants.PendingId, true)]
    [InlineData(AccountStatusConstants.OpenId, true)]
    [InlineData(AccountStatusConstants.DormantId, true)]
    [InlineData(AccountStatusConstants.ClosedId, false)]
    [InlineData(AccountStatusConstants.CancelledId, false)]
    public void Create_EnforcesAccountLifecycleEligibility(
        long statusId,
        bool expectedSuccess)
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount(
                status: AccountRestrictionTestData.GetStatus(
                    statusId));

        var before =
            AccountRestrictionTestData.CaptureAccountState(
                account);

        if (expectedSuccess)
        {
            AccountRestriction restriction =
                CreateRestriction(account: account);

            Assert.Equal(
                account.AccountId,
                restriction.AccountId);
        }
        else
        {
            Assert.Throws<InvalidOperationException>(
                () => CreateRestriction(account: account));
        }

        Assert.Equal(
            before,
            AccountRestrictionTestData.CaptureAccountState(
                account));
    }

    [Theory]
    [InlineData(AccountTypeConstants.CheckingId)]
    [InlineData(AccountTypeConstants.SavingsId)]
    public void Create_SupportsDepositAccountTypes(
        long accountTypeId)
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount(
                accountTypeId: accountTypeId);

        AccountRestriction restriction =
            CreateRestriction(account: account);

        Assert.Equal(account.AccountId, restriction.AccountId);
    }

    [Fact]
    public void Create_InitializesExpectedState()
    {
        AccountRestriction restriction =
            CreateRestriction(
                reason: "  Synthetic investigation  ");

        Assert.Equal(
            AccountRestrictionConstants.UnassignedAccountRestrictionId,
            restriction.AccountRestrictionId);

        Assert.Equal(
            AccountRestrictionTestData.AccountId,
            restriction.AccountId);

        Assert.Equal(
            AccountRestrictionTestData.RestrictionTypeId,
            restriction.RestrictionTypeId);

        Assert.Equal(
            AccountRestrictionTestData.EffectiveAt,
            restriction.EffectiveFrom);

        Assert.Equal(
            "Synthetic investigation",
            restriction.Reason);
    }

    [Fact]
    public void Create_RejectsNullAccount()
    {
        Assert.Throws<ArgumentNullException>(
            "account",
            () => AccountRestriction.Create(
                null!,
                AccountRestrictionTestData.CreateType(),
                "Test reason",
                AccountRestrictionTestData.CreateContext()));
    }

    [Fact]
    public void Create_RejectsNullRestrictionType()
    {
        Assert.Throws<ArgumentNullException>(
            "restrictionType",
            () => AccountRestriction.Create(
                AccountRestrictionTestData.CreateAccount(),
                null!,
                "Test reason",
                AccountRestrictionTestData.CreateContext()));
    }

    [Fact]
    public void Create_RejectsNullContext()
    {
        Assert.Throws<ArgumentNullException>(
            "changeContext",
            () => AccountRestriction.Create(
                AccountRestrictionTestData.CreateAccount(),
                AccountRestrictionTestData.CreateType(),
                "Test reason",
                null!));
    }

    [Fact]
    public void Create_RejectsUnassignedAccount()
    {
        AccountProduct product =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 5101L,
                effectiveFrom:
                    AccountRestrictionTestData.Timestamp);

        BankAccount account =
            BankAccount.Create(
                "00008101",
                product,
                AccountRestrictionTestData.Timestamp);

        Assert.Throws<ArgumentException>(
            "account",
            () => CreateRestriction(account: account));
    }

    [Fact]
    public void Create_RejectsUnassignedRestrictionType()
    {
        RestrictionType restrictionType =
            RestrictionType.Create(
                restrictionCode: "TEST",
                description: "Synthetic type",
                timestamp:
                    AccountRestrictionTestData.Timestamp,
                blockDeposits: true,
                blockWithdrawals: false,
                blockTransfersIn: false,
                blockTransfersOut: false,
                blockAccountClosure: false,
                blockOwnershipChanges: false);

        Assert.Throws<ArgumentException>(
            "restrictionType",
            () => CreateRestriction(
                restrictionType: restrictionType));
    }

    [Fact]
    public void Create_RejectsNonassignableRestrictionType()
    {
        RestrictionType restrictionType =
            AccountRestrictionTestData.CreateType(
                isAssignable: false);

        Assert.Throws<InvalidOperationException>(
            () => CreateRestriction(
                restrictionType: restrictionType));
    }

    [Fact]
    public void Create_RejectsFutureEffectiveRestrictionType()
    {
        RestrictionType restrictionType =
            AccountRestrictionTestData.CreateType(
                effectiveFrom:
                    AccountRestrictionTestData.EffectiveAt
                        .AddTicks(1));

        Assert.Throws<ArgumentException>(
            "changeContext",
            () => CreateRestriction(
                restrictionType: restrictionType));
    }

    [Fact]
    public void Create_AcceptsTypeEffectiveAtAssignment()
    {
        RestrictionType restrictionType =
            AccountRestrictionTestData.CreateType(
                effectiveFrom:
                    AccountRestrictionTestData.EffectiveAt);

        AccountRestriction restriction =
            CreateRestriction(
                restrictionType: restrictionType);

        Assert.Equal(
            restrictionType.EffectiveFrom,
            restriction.EffectiveFrom);
    }

    [Fact]
    public void Create_RejectsAssignmentBeforeAccountCreation()
    {
        AccountRestrictionChangeContext context =
            AccountRestrictionTestData.CreateContext(
                effectiveAt:
                    AccountRestrictionTestData.Timestamp
                        .AddTicks(-1));

        RestrictionType restrictionType =
            AccountRestrictionTestData.CreateType(
                effectiveFrom: context.EffectiveAt);

        Assert.Throws<ArgumentException>(
            "changeContext",
            () => CreateRestriction(
                restrictionType: restrictionType,
                context: context));
    }

    [Fact]
    public void Create_RejectsAssignmentBeforeCurrentAccountState()
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount(
                updatedAt:
                    AccountRestrictionTestData.EffectiveAt
                        .AddTicks(1));

        Assert.Throws<ArgumentException>(
            "changeContext",
            () => CreateRestriction(account: account));
    }

    [Fact]
    public void Create_AcceptsAssignmentAtCurrentAccountTimestamp()
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount(
                updatedAt:
                    AccountRestrictionTestData.EffectiveAt);

        AccountRestriction restriction =
            CreateRestriction(account: account);

        Assert.Equal(
            account.UpdatedAt,
            restriction.EffectiveFrom);
    }

    [Fact]
    public void Create_AllowsIndependentSameTypeInstances()
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount();

        RestrictionType restrictionType =
            AccountRestrictionTestData.CreateType();

        AccountRestriction first =
            CreateRestriction(
                account: account,
                restrictionType: restrictionType,
                reason: "First investigation");

        AccountRestriction second =
            CreateRestriction(
                account: account,
                restrictionType: restrictionType,
                reason: "Second investigation");

        Assert.NotSame(first, second);

        Assert.Equal(first.AccountId, second.AccountId);

        Assert.Equal(
            first.RestrictionTypeId,
            second.RestrictionTypeId);

        Assert.NotEqual(first.Reason, second.Reason);
    }

    [Fact]
    public void Reconstitute_PreservesIndependentIdentities()
    {
        AccountRestriction first =
            AccountRestrictionTestData.CreateRestriction(
                restrictionId: 1001L);

        AccountRestriction second =
            AccountRestrictionTestData.CreateRestriction(
                restrictionId: 1002L);

        Assert.NotEqual(
            first.AccountRestrictionId,
            second.AccountRestrictionId);

        Assert.Equal(first.AccountId, second.AccountId);

        Assert.Equal(
            first.RestrictionTypeId,
            second.RestrictionTypeId);
    }

    [Fact]
    public void Reconstitute_PreservesOriginalState()
    {
        DateTimeOffset timestamp =
            AccountRestrictionTestData.Timestamp;

        AccountRestriction restriction =
            AccountRestriction.Reconstitute(
                accountRestrictionId: 1001L,
                accountId: 8101L,
                restrictionTypeId: 9101L,
                effectiveFrom: timestamp,
                reason: "Original assignment");

        Assert.Equal(1001L, restriction.AccountRestrictionId);
        Assert.Equal(8101L, restriction.AccountId);
        Assert.Equal(9101L, restriction.RestrictionTypeId);
        Assert.Equal(timestamp, restriction.EffectiveFrom);
        Assert.Equal("Original assignment", restriction.Reason);
    }

    [Theory]
    [InlineData(0L, 8101L, 9101L, "accountRestrictionId")]
    [InlineData(-1L, 8101L, 9101L, "accountRestrictionId")]
    [InlineData(1001L, 0L, 9101L, "accountId")]
    [InlineData(1001L, -1L, 9101L, "accountId")]
    [InlineData(1001L, 8101L, 0L, "restrictionTypeId")]
    [InlineData(1001L, 8101L, -1L, "restrictionTypeId")]
    public void Reconstitute_RejectsInvalidIdentities(
        long accountRestrictionId,
        long accountId,
        long restrictionTypeId,
        string parameterName)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            parameterName,
            () => AccountRestriction.Reconstitute(
                accountRestrictionId,
                accountId,
                restrictionTypeId,
                AccountRestrictionTestData.Timestamp,
                "Test reason"));
    }

    [Fact]
    public void Reconstitute_RejectsDefaultTimestamp()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            "effectiveFrom",
            () => AccountRestrictionTestData.CreateRestriction(
                effectiveFrom: DateTimeOffset.MinValue));
    }

    [Fact]
    public void Reconstitute_NormalizesTimestampToUtc()
    {
        DateTimeOffset timestamp =
            AccountRestrictionTestData.Timestamp.ToOffset(
                TimeSpan.FromHours(8));

        AccountRestriction restriction =
            AccountRestrictionTestData.CreateRestriction(
                effectiveFrom: timestamp);

        Assert.Equal(
            AccountRestrictionTestData.Timestamp,
            restriction.EffectiveFrom);

        Assert.Equal(
            TimeSpan.Zero,
            restriction.EffectiveFrom.Offset);
    }

    [Fact]
    public void Reconstitute_DoesNotReapplyTypeAssignability()
    {
        RestrictionType retiredType =
            AccountRestrictionTestData.CreateType(
                isAssignable: false,
                effectiveFrom:
                    AccountRestrictionTestData.EffectiveAt);

        AccountRestriction restriction =
            AccountRestrictionTestData.CreateRestriction(
                restrictionTypeId:
                    retiredType.RestrictionTypeId,
                effectiveFrom:
                    AccountRestrictionTestData.Timestamp);

        Assert.Equal(
            retiredType.RestrictionTypeId,
            restriction.RestrictionTypeId);

        Assert.True(
            restriction.EffectiveFrom <
            retiredType.EffectiveFrom);
    }

    [Fact]
    public void Reconstitute_DoesNotReapplyTerminalStatusEligibility()
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount(
                status: AccountStatus.Closed);

        AccountRestriction restriction =
            AccountRestrictionTestData.CreateRestriction(
                accountId: account.AccountId);

        Assert.Equal(account.AccountId, restriction.AccountId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Invalid\nReason")]
    [InlineData("Invalid\rReason")]
    [InlineData("Invalid\tReason")]
    [InlineData("Invalid\0Reason")]
    [InlineData("Invalid\u2028Reason")]
    [InlineData("Invalid\u2029Reason")]
    [InlineData("\tReason")]
    [InlineData("Reason\n")]
    public void Create_RejectsInvalidReason(
        string? reason)
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount();

        var before =
            AccountRestrictionTestData.CaptureAccountState(
                account);

        Assert.Throws<ArgumentException>(
            "reason",
            () => CreateRestriction(
                account: account,
                reason: reason!));

        Assert.Equal(
            before,
            AccountRestrictionTestData.CaptureAccountState(
                account));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" Reason")]
    [InlineData("Reason ")]
    [InlineData("Invalid\nReason")]
    [InlineData("Invalid\rReason")]
    [InlineData("Invalid\tReason")]
    [InlineData("Invalid\0Reason")]
    [InlineData("Invalid\u2028Reason")]
    [InlineData("Invalid\u2029Reason")]
    public void Reconstitute_RejectsInvalidOrNoncanonicalReason(
        string? reason)
    {
        Assert.Throws<ArgumentException>(
            "reason",
            () => AccountRestrictionTestData.CreateRestriction(
                reason: reason!));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Factories_Accept500UnicodeScalars(
        bool reconstitute)
    {
        string reason =
            string.Concat(
                Enumerable.Repeat("\U0001F512", 500));

        AccountRestriction restriction =
            ExecuteFactory(reconstitute, reason);

        Assert.Equal(reason, restriction.Reason);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Factories_Reject501UnicodeScalars(
        bool reconstitute)
    {
        string reason =
            string.Concat(
                Enumerable.Repeat("\U0001F512", 501));

        Assert.Throws<ArgumentException>(
            "reason",
            () => ExecuteFactory(reconstitute, reason));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Factories_RejectInvalidUnicode(
        bool reconstitute)
    {
        string reason = "Invalid " + (char)0xD800;

        Assert.Throws<ArgumentException>(
            "reason",
            () => ExecuteFactory(reconstitute, reason));
    }

    [Fact]
    public void Create_DoesNotModifyAccountOrRestrictionType()
    {
        BankAccount account =
            AccountRestrictionTestData.CreateAccount();

        RestrictionType restrictionType =
            AccountRestrictionTestData.CreateType();

        var accountBefore =
            AccountRestrictionTestData.CaptureAccountState(
                account);

        var typeBefore =
            AccountRestrictionTestData.CaptureTypeState(
                restrictionType);

        CreateRestriction(
            account: account,
            restrictionType: restrictionType);

        Assert.Equal(
            accountBefore,
            AccountRestrictionTestData.CaptureAccountState(
                account));

        Assert.Equal(
            typeBefore,
            AccountRestrictionTestData.CaptureTypeState(
                restrictionType));
    }

    private static AccountRestriction CreateRestriction(
        BankAccount? account = null,
        RestrictionType? restrictionType = null,
        string reason = "Synthetic investigation",
        AccountRestrictionChangeContext? context = null)
    {
        return AccountRestriction.Create(
            account ??
                AccountRestrictionTestData.CreateAccount(),
            restrictionType ??
                AccountRestrictionTestData.CreateType(),
            reason,
            context ??
                AccountRestrictionTestData.CreateContext());
    }

    private static AccountRestriction ExecuteFactory(
        bool reconstitute,
        string reason)
    {
        return reconstitute
            ? AccountRestrictionTestData.CreateRestriction(
                reason: reason)
            : CreateRestriction(reason: reason);
    }
}

internal static class AccountRestrictionTestData
{
    internal const long AccountId = 8101L;

    internal const long RestrictionTypeId = 9101L;

    internal const long RestrictionId = 1001L;

    internal static readonly DateTimeOffset Timestamp =
        new(2026, 12, 17, 8, 0, 0, TimeSpan.Zero);

    internal static readonly DateTimeOffset EffectiveAt =
        Timestamp.AddHours(1);

    internal static BankAccount CreateAccount(
        long accountId = AccountId,
        AccountStatus? status = null,
        long accountTypeId = AccountTypeConstants.CheckingId,
        DateTimeOffset? updatedAt = null,
        decimal balance = 0m)
    {
        AccountProduct product =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 5101L,
                accountTypeId: accountTypeId,
                effectiveFrom: Timestamp);

        return BankAccount.Reconstitute(
            accountId: accountId,
            accountNumber: "00008101",
            product: product,
            status: status ?? AccountStatus.Open,
            balance: balance,
            statusEffectiveFrom: Timestamp,
            productEffectiveFrom: Timestamp,
            createdAt: Timestamp,
            updatedAt: updatedAt ?? Timestamp);
    }

    internal static RestrictionType CreateType(
        long restrictionTypeId = RestrictionTypeId,
        int mask = 1,
        bool isAssignable = true,
        DateTimeOffset? effectiveFrom = null)
    {
        DateTimeOffset timestamp =
            effectiveFrom ?? Timestamp;

        return RestrictionType.Reconstitute(
            restrictionTypeId: restrictionTypeId,
            restrictionCode: $"TEST-{restrictionTypeId}",
            description: "Synthetic restriction type",
            effectiveFrom: timestamp,
            createdAt: timestamp,
            updatedAt: timestamp,
            blockDeposits: (mask & 1) != 0,
            blockWithdrawals: (mask & 2) != 0,
            blockTransfersIn: (mask & 4) != 0,
            blockTransfersOut: (mask & 8) != 0,
            blockAccountClosure: (mask & 16) != 0,
            blockOwnershipChanges: (mask & 32) != 0,
            isAssignable: isAssignable);
    }

    internal static AccountRestriction CreateRestriction(
        long restrictionId = RestrictionId,
        long accountId = AccountId,
        long restrictionTypeId = RestrictionTypeId,
        DateTimeOffset? effectiveFrom = null,
        string reason = "Synthetic restriction assignment")
    {
        return AccountRestriction.Reconstitute(
            accountRestrictionId: restrictionId,
            accountId: accountId,
            restrictionTypeId: restrictionTypeId,
            effectiveFrom: effectiveFrom ?? Timestamp,
            reason: reason);
    }

    internal static AccountRestrictionChangeContext CreateContext(
        long actorId = 501L,
        string changeReason = "Authorized restriction change",
        DateTimeOffset? effectiveAt = null)
    {
        return new AccountRestrictionChangeContext(
            actorId,
            changeReason,
            effectiveAt ?? EffectiveAt);
    }

    internal static AccountStatus GetStatus(long statusId)
    {
        return statusId switch
        {
            AccountStatusConstants.PendingId =>
                AccountStatus.Pending,

            AccountStatusConstants.OpenId =>
                AccountStatus.Open,

            AccountStatusConstants.DormantId =>
                AccountStatus.Dormant,

            AccountStatusConstants.ClosedId =>
                AccountStatus.Closed,

            AccountStatusConstants.CancelledId =>
                AccountStatus.Cancelled,

            _ => throw new ArgumentOutOfRangeException(
                nameof(statusId))
        };
    }

    internal static (
        long AccountId,
        string AccountNumber,
        AccountProduct Product,
        AccountStatus Status,
        decimal Balance,
        DateTimeOffset StatusEffectiveFrom,
        DateTimeOffset ProductEffectiveFrom,
        DateTimeOffset CreatedAt,
        DateTimeOffset UpdatedAt)
        CaptureAccountState(BankAccount account)
    {
        return (
            account.AccountId,
            account.AccountNumber,
            account.Product,
            account.Status,
            account.Balance,
            account.StatusEffectiveFrom,
            account.ProductEffectiveFrom,
            account.CreatedAt,
            account.UpdatedAt);
    }

    internal static (
        long RestrictionTypeId,
        string RestrictionCode,
        string Description,
        bool BlockDeposits,
        bool BlockWithdrawals,
        bool BlockTransfersIn,
        bool BlockTransfersOut,
        bool BlockAccountClosure,
        bool BlockOwnershipChanges,
        bool IsAssignable,
        DateTimeOffset EffectiveFrom,
        DateTimeOffset CreatedAt,
        DateTimeOffset UpdatedAt)
        CaptureTypeState(RestrictionType restrictionType)
    {
        return (
            restrictionType.RestrictionTypeId,
            restrictionType.RestrictionCode,
            restrictionType.Description,
            restrictionType.BlockDeposits,
            restrictionType.BlockWithdrawals,
            restrictionType.BlockTransfersIn,
            restrictionType.BlockTransfersOut,
            restrictionType.BlockAccountClosure,
            restrictionType.BlockOwnershipChanges,
            restrictionType.IsAssignable,
            restrictionType.EffectiveFrom,
            restrictionType.CreatedAt,
            restrictionType.UpdatedAt);
    }
}

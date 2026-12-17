using System.Reflection;
using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public class AccountLifecycleTransitionTests
{
    [Theory]
    [InlineData(1L, 1L, false)]
    [InlineData(1L, 2L, true)]
    [InlineData(1L, 3L, false)]
    [InlineData(1L, 4L, false)]
    [InlineData(1L, 5L, true)]
    [InlineData(2L, 1L, false)]
    [InlineData(2L, 2L, false)]
    [InlineData(2L, 3L, true)]
    [InlineData(2L, 4L, true)]
    [InlineData(2L, 5L, false)]
    [InlineData(3L, 1L, false)]
    [InlineData(3L, 2L, true)]
    [InlineData(3L, 3L, false)]
    [InlineData(3L, 4L, true)]
    [InlineData(3L, 5L, false)]
    [InlineData(4L, 1L, false)]
    [InlineData(4L, 2L, false)]
    [InlineData(4L, 3L, false)]
    [InlineData(4L, 4L, false)]
    [InlineData(4L, 5L, false)]
    [InlineData(5L, 1L, false)]
    [InlineData(5L, 2L, false)]
    [InlineData(5L, 3L, false)]
    [InlineData(5L, 4L, false)]
    [InlineData(5L, 5L, false)]
    public void TransitionPolicy_MatchesApprovedStatusMatrix(
        long previousStatusId,
        long newStatusId,
        bool expected)
    {
        Assert.Equal(
            expected,
            IsTransitionPermitted(
                previousStatusId,
                newStatusId));
    }

    [Theory]
    [InlineData(0L, 2L)]
    [InlineData(-1L, 2L)]
    [InlineData(6L, 2L)]
    [InlineData(7L, 2L)]
    [InlineData(1L, 0L)]
    [InlineData(1L, -1L)]
    [InlineData(2L, 6L)]
    [InlineData(2L, 7L)]
    [InlineData(999L, 2L)]
    [InlineData(2L, 999L)]
    public void TransitionPolicy_RejectsUnsupportedStatuses(
        long previousStatusId,
        long newStatusId)
    {
        Assert.False(
            IsTransitionPermitted(
                previousStatusId,
                newStatusId));
    }

    [Theory]
    [InlineData(1L, "OpenAccount", 2L)]
    [InlineData(1L, "MarkDormant", null)]
    [InlineData(1L, "Reactivate", null)]
    [InlineData(1L, "Close", null)]
    [InlineData(1L, "Cancel", 5L)]
    [InlineData(2L, "OpenAccount", null)]
    [InlineData(2L, "MarkDormant", 3L)]
    [InlineData(2L, "Reactivate", null)]
    [InlineData(2L, "Close", 4L)]
    [InlineData(2L, "Cancel", null)]
    [InlineData(3L, "OpenAccount", null)]
    [InlineData(3L, "MarkDormant", null)]
    [InlineData(3L, "Reactivate", 2L)]
    [InlineData(3L, "Close", 4L)]
    [InlineData(3L, "Cancel", null)]
    [InlineData(4L, "OpenAccount", null)]
    [InlineData(4L, "MarkDormant", null)]
    [InlineData(4L, "Reactivate", null)]
    [InlineData(4L, "Close", null)]
    [InlineData(4L, "Cancel", null)]
    [InlineData(5L, "OpenAccount", null)]
    [InlineData(5L, "MarkDormant", null)]
    [InlineData(5L, "Reactivate", null)]
    [InlineData(5L, "Close", null)]
    [InlineData(5L, "Cancel", null)]
    public void LifecycleOperation_EnforcesApprovedStartingStatus(
        long startingStatusId,
        string operation,
        long? expectedStatusId)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: GetStatus(startingStatusId));

        var before =
            AccountLifecycleTestData.CaptureState(account);

        AccountLifecycleChangeContext context =
            AccountLifecycleTestData.CreateContext();

        if (expectedStatusId is null)
        {
            Assert.Throws<InvalidOperationException>(
                () => ExecuteOperation(
                    account,
                    operation,
                    context));

            Assert.Equal(
                before,
                AccountLifecycleTestData.CaptureState(account));

            return;
        }

        AccountLifecycleTransition transition =
            ExecuteOperation(
                account,
                operation,
                context);

        Assert.Equal(
            expectedStatusId.Value,
            account.AccountStatusId);

        Assert.Equal(
            before.AccountId,
            account.AccountId);

        Assert.Equal(
            before.AccountNumber,
            account.AccountNumber);

        Assert.Same(
            before.Product,
            account.Product);

        Assert.Equal(
            before.Balance,
            account.Balance);

        Assert.Equal(
            before.CreatedAt,
            account.CreatedAt);

        Assert.Equal(
            before.ProductEffectiveFrom,
            account.ProductEffectiveFrom);

        Assert.Equal(
            context.EffectiveAt,
            account.StatusEffectiveFrom);

        Assert.Equal(
            context.EffectiveAt,
            account.UpdatedAt);

        Assert.Equal(
            account.AccountId,
            transition.AccountId);

        Assert.Equal(
            startingStatusId,
            transition.PreviousAccountStatusId);

        Assert.Equal(
            expectedStatusId.Value,
            transition.NewAccountStatusId);

        Assert.Equal(
            before.StatusEffectiveFrom,
            transition.PreviousStatusEffectiveFrom);

        Assert.Equal(
            context.EffectiveAt,
            transition.EffectiveAt);

        Assert.Equal(
            context.ActorId,
            transition.ActorId);

        Assert.Equal(
            context.ChangeReason,
            transition.ChangeReason);

        if (expectedStatusId.Value is
            AccountStatusConstants.ClosedId or
            AccountStatusConstants.CancelledId)
        {
            AccountRelationshipArchivalInstruction instruction =
                Assert.Single(
                    transition.RelationshipArchivalInstructions);

            Assert.Equal(
                AccountLifecycleTestData.CustomerId,
                instruction.CustomerId);

            Assert.Equal(
                account.AccountId,
                instruction.AccountId);

            Assert.Equal(
                AccountLifecycleTestData.RelationshipRoleId,
                instruction.RelationshipRoleId);

            Assert.Equal(
                AccountLifecycleTestData.Timestamp,
                instruction.EffectiveFrom);

            Assert.Equal(
                context.EffectiveAt,
                instruction.EffectiveTo);
        }
        else
        {
            Assert.Empty(
                transition.RelationshipArchivalInstructions);
        }
    }

    private static bool IsTransitionPermitted(
        long previousStatusId,
        long newStatusId)
    {
        Type policyType =
            typeof(BankAccount).Assembly.GetType(
                "ABS.Domain.Validation.AccountLifecycleTransitionPolicy",
                throwOnError: true)!;

        MethodInfo method =
            policyType.GetMethod(
                "IsPermitted",
                BindingFlags.Static |
                BindingFlags.NonPublic)!;

        return Assert.IsType<bool>(
            method.Invoke(
                null,
                [previousStatusId, newStatusId]));
    }

    private static AccountStatus GetStatus(long statusId)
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

    private static AccountLifecycleTransition ExecuteOperation(
        BankAccount account,
        string operation,
        AccountLifecycleChangeContext context)
    {
        AccountLifecycleRelationshipSnapshot snapshot =
            AccountLifecycleTestData.CreateSnapshot();

        RelationshipRole[] roles =
            [AccountLifecycleTestData.CreateRole()];

        BankConfiguration configuration =
            ProductConfigurationTestData.CreateBankConfiguration();

        return operation switch
        {
            "OpenAccount" => account.OpenAccount(
                snapshot,
                [AccountLifecycleTestData.CreateCustomer()],
                roles,
                configuration,
                AccountLifecycleTestData.CreateFunding(),
                context),

            "MarkDormant" => account.MarkDormant(
                snapshot,
                roles,
                configuration,
                AccountLifecycleTestData.CreateActivity(),
                grandfatheringEstablished: false,
                changeContext: context),

            "Reactivate" => account.Reactivate(
                snapshot,
                roles,
                configuration,
                AccountLifecycleTestData.CreateReview(),
                grandfatheringEstablished: false,
                changeContext: context),

            "Close" => account.Close(
                snapshot,
                AccountLifecycleTestData.CreateFinancialClearance(),
                AccountLifecycleTestData.CreateRestrictionClearance(),
                context),

            "Cancel" => account.Cancel(
                snapshot,
                AccountLifecycleTestData.CreateFinancialClearance(),
                AccountLifecycleTestData.CreateRestrictionClearance(),
                context),

            _ => throw new ArgumentOutOfRangeException(
                nameof(operation))
        };
    }
}

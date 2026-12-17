using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public class AccountLifecycleChronologyTests
{
    public static IEnumerable<object[]> InvalidChronologyCases()
    {
        string[] operations =
        [
            "OpenAccount",
            "MarkDormant",
            "Reactivate",
            "Close",
            "Cancel"
        ];

        string[] scenarios =
        [
            "before-creation",
            "before-status",
            "equal-status",
            "before-product-assignment",
            "before-update"
        ];

        foreach (string operation in operations)
        {
            foreach (string scenario in scenarios)
            {
                yield return [operation, scenario];
            }
        }
    }

    [Theory]
    [MemberData(nameof(InvalidChronologyCases))]
    public void LifecycleOperation_RejectsInvalidChronology(
        string operation,
        string scenario)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: GetStartingStatus(operation),
                statusEffectiveFrom:
                    AccountLifecycleTestData.Timestamp.AddDays(30),
                productEffectiveFrom:
                    AccountLifecycleTestData.Timestamp.AddDays(60),
                updatedAt:
                    AccountLifecycleTestData.EffectiveAt);

        DateTimeOffset invalidTimestamp =
            scenario switch
            {
                "before-creation" =>
                    account.CreatedAt.AddTicks(-1),

                "before-status" =>
                    account.StatusEffectiveFrom.AddTicks(-1),

                "equal-status" =>
                    account.StatusEffectiveFrom,

                "before-product-assignment" =>
                    account.ProductEffectiveFrom.AddTicks(-1),

                "before-update" =>
                    account.UpdatedAt.AddTicks(-1),

                _ => throw new ArgumentOutOfRangeException(
                    nameof(scenario))
            };

        AccountLifecycleChangeContext context =
            AccountLifecycleTestData.CreateContext(
                effectiveAt: invalidTimestamp);

        var before =
            AccountLifecycleTestData.CaptureState(account);

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => Execute(
                    account,
                    operation,
                    AccountLifecycleTestData.CreateSnapshot(),
                    context));

        Assert.Equal("changeContext", exception.ParamName);

        Assert.Equal(
            before,
            AccountLifecycleTestData.CaptureState(account));
    }

    [Theory]
    [InlineData("OpenAccount", -5)]
    [InlineData("OpenAccount", 8)]
    [InlineData("MarkDormant", -5)]
    [InlineData("MarkDormant", 8)]
    [InlineData("Reactivate", -5)]
    [InlineData("Reactivate", 8)]
    [InlineData("Close", -5)]
    [InlineData("Close", 8)]
    [InlineData("Cancel", -5)]
    [InlineData("Cancel", 8)]
    public void LifecycleOperation_AcceptsUpdatedAtEqualityAndUsesUtc(
        string operation,
        int offsetHours)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: GetStartingStatus(operation),
                updatedAt:
                    AccountLifecycleTestData.EffectiveAt);

        DateTimeOffset requestedTimestamp =
            account.UpdatedAt.ToOffset(
                TimeSpan.FromHours(offsetHours));

        AccountLifecycleChangeContext context =
            AccountLifecycleTestData.CreateContext(
                effectiveAt: requestedTimestamp);

        AccountLifecycleTransition transition =
            Execute(
                account,
                operation,
                AccountLifecycleTestData.CreateSnapshot(),
                context);

        Assert.Equal(
            requestedTimestamp.ToUniversalTime(),
            transition.EffectiveAt);

        Assert.Equal(
            transition.EffectiveAt,
            account.StatusEffectiveFrom);

        Assert.Equal(
            transition.EffectiveAt,
            account.UpdatedAt);

        Assert.Equal(
            TimeSpan.Zero,
            transition.EffectiveAt.Offset);

        Assert.Equal(
            TimeSpan.Zero,
            account.StatusEffectiveFrom.Offset);

        Assert.Equal(
            TimeSpan.Zero,
            account.UpdatedAt.Offset);
    }

    [Theory]
    [InlineData("OpenAccount")]
    [InlineData("MarkDormant")]
    [InlineData("Reactivate")]
    [InlineData("Close")]
    [InlineData("Cancel")]
    public void LifecycleOperation_RequiresExplicitChangeContext(
        string operation)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: GetStartingStatus(operation));

        var before =
            AccountLifecycleTestData.CaptureState(account);

        var exception =
            Assert.Throws<ArgumentNullException>(
                () => Execute(
                    account,
                    operation,
                    AccountLifecycleTestData.CreateSnapshot(),
                    null));

        Assert.Equal("changeContext", exception.ParamName);

        Assert.Equal(
            before,
            AccountLifecycleTestData.CaptureState(account));
    }

    [Theory]
    [InlineData("OpenAccount")]
    [InlineData("MarkDormant")]
    [InlineData("Reactivate")]
    [InlineData("Close")]
    [InlineData("Cancel")]
    public void LifecycleOperation_RequiresRelationshipSnapshot(
        string operation)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: GetStartingStatus(operation));

        var before =
            AccountLifecycleTestData.CaptureState(account);

        var exception =
            Assert.Throws<ArgumentNullException>(
                () => Execute(
                    account,
                    operation,
                    null!,
                    AccountLifecycleTestData.CreateContext()));

        Assert.Equal(
            "relationshipSnapshot",
            exception.ParamName);

        Assert.Equal(
            before,
            AccountLifecycleTestData.CaptureState(account));
    }

    [Theory]
    [InlineData("OpenAccount")]
    [InlineData("MarkDormant")]
    [InlineData("Reactivate")]
    [InlineData("Close")]
    [InlineData("Cancel")]
    public void LifecycleOperation_PreservesSuppliedRelationshipEntities(
        string operation)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: GetStartingStatus(operation));

        CustomerAccount relationship =
            AccountLifecycleTestData.CreateRelationship();

        var before = (
            relationship.CustomerId,
            relationship.AccountId,
            relationship.RelationshipRoleId,
            relationship.EffectiveFrom);

        AccountLifecycleRelationshipSnapshot snapshot =
            AccountLifecycleTestData.CreateSnapshot(
                relationships: [relationship]);

        Execute(
            account,
            operation,
            snapshot,
            AccountLifecycleTestData.CreateContext());

        Assert.Equal(
            before,
            (
                relationship.CustomerId,
                relationship.AccountId,
                relationship.RelationshipRoleId,
                relationship.EffectiveFrom
            ));

        Assert.Same(
            relationship,
            Assert.Single(snapshot.Relationships));
    }

    [Theory]
    [InlineData(AccountStatusConstants.PendingId)]
    [InlineData(AccountStatusConstants.OpenId)]
    [InlineData(AccountStatusConstants.DormantId)]
    [InlineData(AccountStatusConstants.ClosedId)]
    [InlineData(AccountStatusConstants.CancelledId)]
    public void Reconstitute_RestoresStatusWithoutReapplyingOpeningEligibility(
        long statusId)
    {
        AccountStatus status = statusId switch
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

        AccountProduct retiredProduct =
            ProductConfigurationTestData.CreateProduct(
                minimumOpeningDeposit: 100.00m,
                minimumBalance: 500.00m,
                isAssignable: false);

        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: status,
                product: retiredProduct);

        Assert.Equal(statusId, account.AccountStatusId);

        Assert.Same(status, account.Status);

        Assert.Same(retiredProduct, account.Product);

        Assert.Equal(0.00m, account.Balance);

        Assert.Equal(
            AccountLifecycleTestData.Timestamp,
            account.StatusEffectiveFrom);

        Assert.Equal(
            AccountLifecycleTestData.Timestamp,
            account.UpdatedAt);
    }

    private static AccountStatus GetStartingStatus(
        string operation)
    {
        return operation switch
        {
            "OpenAccount" or "Cancel" =>
                AccountStatus.Pending,

            "MarkDormant" or "Close" =>
                AccountStatus.Open,

            "Reactivate" =>
                AccountStatus.Dormant,

            _ => throw new ArgumentOutOfRangeException(
                nameof(operation))
        };
    }

    private static AccountLifecycleTransition Execute(
        BankAccount account,
        string operation,
        AccountLifecycleRelationshipSnapshot snapshot,
        AccountLifecycleChangeContext? context)
    {
        DateTimeOffset effectiveAt =
            context?.EffectiveAt ??
                AccountLifecycleTestData.EffectiveAt;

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
                AccountLifecycleTestData.CreateFunding(
                    verifiedAt: effectiveAt),
                context!),

            "MarkDormant" => account.MarkDormant(
                snapshot,
                roles,
                configuration,
                AccountLifecycleTestData.CreateActivity(),
                grandfatheringEstablished: false,
                changeContext: context!),

            "Reactivate" => account.Reactivate(
                snapshot,
                roles,
                configuration,
                AccountLifecycleTestData.CreateReview(
                    reviewedAt: effectiveAt),
                grandfatheringEstablished: false,
                changeContext: context!),

            "Close" => account.Close(
                snapshot,
                AccountLifecycleTestData.CreateFinancialClearance(
                    verifiedAt: effectiveAt),
                AccountLifecycleTestData.CreateRestrictionClearance(
                    verifiedAt: effectiveAt),
                context!),

            "Cancel" => account.Cancel(
                snapshot,
                AccountLifecycleTestData.CreateFinancialClearance(
                    verifiedAt: effectiveAt),
                AccountLifecycleTestData.CreateRestrictionClearance(
                    verifiedAt: effectiveAt),
                context!),

            _ => throw new ArgumentOutOfRangeException(
                nameof(operation))
        };
    }
}

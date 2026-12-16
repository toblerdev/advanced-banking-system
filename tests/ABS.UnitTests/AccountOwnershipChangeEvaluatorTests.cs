using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.Services;
using Xunit;

namespace ABS.UnitTests;

public class AccountOwnershipChangeEvaluatorTests
{
    [Theory]
    [InlineData(5, AccountOwnershipValidationResult.ValidGrandfathered)]
    [InlineData(4, AccountOwnershipValidationResult.ValidGrandfathered)]
    [InlineData(3, AccountOwnershipValidationResult.Valid)]
    [InlineData(2, AccountOwnershipValidationResult.Valid)]
    [InlineData(1, AccountOwnershipValidationResult.Valid)]
    [InlineData(0, AccountOwnershipValidationResult.Valid)]
    public void EvaluateChange_PermitsRetentionOrReductionOfGrandfatheredOwners(
        int remainingJointOwners,
        AccountOwnershipValidationResult expected)
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 5);

        CustomerAccount[] proposed =
            current.Take(1 + remainingJointOwners).ToArray();

        AccountOwnershipValidationResult result =
            Evaluate(
                current,
                proposed,
                grandfatheringEstablished: true);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void EvaluateChange_RequiresEstablishedGrandfatheringEligibility()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 5);

        Assert.Equal(
            AccountOwnershipValidationResult.CurrentOwnershipInvalid,
            Evaluate(
                current,
                current,
                grandfatheringEstablished: false));
    }

    [Theory]
    [InlineData(1, false, AccountOwnershipValidationResult.Valid)]
    [InlineData(1, true, AccountOwnershipValidationResult.Valid)]
    [InlineData(2, false,
        AccountOwnershipValidationResult.JointOwnerLimitExceeded)]
    [InlineData(2, true,
        AccountOwnershipValidationResult.JointOwnerLimitExceeded)]
    public void EvaluateChange_EnforcesLimitForCompliantAccounts(
        int additionalOwners,
        bool grandfatheringEstablished,
        AccountOwnershipValidationResult expected)
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 2);

        CustomerAccount[] additions =
            Enumerable.Range(0, additionalOwners)
                .Select(index =>
                    AccountOwnershipTestData.CreateRelationship(
                        customerId: 9001L + index,
                        relationshipRoleId:
                            AccountOwnershipTestData.JointRoleId,
                        effectiveFrom:
                            AccountOwnershipTestData.EffectiveAt))
                .ToArray();

        CustomerAccount[] proposed =
            [.. current, .. additions];

        Assert.Equal(
            expected,
            Evaluate(
                current,
                proposed,
                grandfatheringEstablished: grandfatheringEstablished));
    }

    [Theory]
    [InlineData(1,
        AccountOwnershipValidationResult
            .GrandfatheredOwnershipExpansionNotAllowed)]
    [InlineData(2,
        AccountOwnershipValidationResult
            .GrandfatheredOwnershipExpansionNotAllowed)]
    [InlineData(3, AccountOwnershipValidationResult.Valid)]
    public void EvaluateChange_RejectsSubstitutionWhileAboveLimit(
        int removedJointOwners,
        AccountOwnershipValidationResult expected)
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 5);

        CustomerAccount newJointOwner =
            AccountOwnershipTestData.CreateRelationship(
                customerId: 9001L,
                relationshipRoleId:
                    AccountOwnershipTestData.JointRoleId,
                effectiveFrom:
                    AccountOwnershipTestData.EffectiveAt);

        CustomerAccount[] proposed =
        [
            .. current.Take(current.Length - removedJointOwners),
            newJointOwner
        ];

        Assert.Equal(
            expected,
            Evaluate(
                current,
                proposed,
                grandfatheringEstablished: true));
    }

    [Fact]
    public void EvaluateChange_RejectsExpansionOfGrandfatheredOwnership()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 5);

        CustomerAccount[] proposed =
        [
            .. current,
            AccountOwnershipTestData.CreateRelationship(
                customerId: 9001L,
                relationshipRoleId:
                    AccountOwnershipTestData.JointRoleId,
                effectiveFrom:
                    AccountOwnershipTestData.EffectiveAt)
        ];

        Assert.Equal(
            AccountOwnershipValidationResult
                .GrandfatheredOwnershipExpansionNotAllowed,
            Evaluate(
                current,
                proposed,
                grandfatheringEstablished: true));
    }

    [Fact]
    public void EvaluateChange_PermitsGrandfatheredJointRoleVariantChange()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 5);

        CustomerAccount changedRelationship =
            AccountOwnershipTestData.CreateRelationship(
                customerId: current[1].CustomerId,
                relationshipRoleId:
                    AccountOwnershipTestData.AlternateJointRoleId,
                effectiveFrom:
                    AccountOwnershipTestData.EffectiveAt);

        CustomerAccount[] proposed =
        [
            current[0],
            changedRelationship,
            .. current.Skip(2)
        ];

        Assert.Equal(
            AccountOwnershipValidationResult.ValidGrandfathered,
            Evaluate(
                current,
                proposed,
                grandfatheringEstablished: true));
    }

    [Fact]
    public void EvaluateChange_RetainsExistingNonAssignableJointOwner()
    {
        CustomerAccount[] current =
        [
            AccountOwnershipTestData.CreateRelationship(
                4201L,
                AccountOwnershipTestData.PrimaryRoleId),

            AccountOwnershipTestData.CreateRelationship(
                4202L,
                AccountOwnershipTestData.RetiredJointRoleId)
        ];

        CustomerAccount[] proposed =
        [
            .. current,

            AccountOwnershipTestData.CreateRelationship(
                4203L,
                AccountOwnershipTestData.JointRoleId,
                AccountOwnershipTestData.EffectiveAt)
        ];

        Assert.Equal(
            AccountOwnershipValidationResult.Valid,
            Evaluate(current, proposed));
    }

    [Fact]
    public void EvaluateChange_NonOwnerDoesNotExpandGrandfatheredOwnership()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 5);

        CustomerAccount[] proposed =
        [
            .. current,

            AccountOwnershipTestData.CreateRelationship(
                customerId: 9001L,
                relationshipRoleId:
                    AccountOwnershipTestData.NonOwnerRoleId,
                effectiveFrom:
                    AccountOwnershipTestData.EffectiveAt)
        ];

        Assert.Equal(
            AccountOwnershipValidationResult.ValidGrandfathered,
            Evaluate(
                current,
                proposed,
                grandfatheringEstablished: true));
    }

    [Theory]
    [InlineData(0, 1, AccountOwnershipValidationResult.Valid)]
    [InlineData(1, 0, AccountOwnershipValidationResult.Valid)]
    [InlineData(2, 0,
        AccountOwnershipValidationResult.MultiplePrimaryOwners)]
    [InlineData(1, 4,
        AccountOwnershipValidationResult.JointOwnerLimitExceeded)]
    public void EvaluateChange_EnforcesPendingOwnershipRequirements(
        int primaryCount,
        int jointCount,
        AccountOwnershipValidationResult expected)
    {
        CustomerAccount[] proposed =
            AccountOwnershipTestData.CreateRelationships(
                    primaryCount,
                    jointCount)
                .Select(item =>
                    AccountOwnershipTestData.CreateRelationship(
                        item.CustomerId,
                        item.RelationshipRoleId,
                        AccountOwnershipTestData.EffectiveAt))
                .ToArray();

        Assert.Equal(
            expected,
            Evaluate(
                current: [],
                proposed: proposed,
                account: AccountOwnershipTestData.CreateAccount(
                    status: AccountStatus.Pending),
                grandfatheringEstablished: true));
    }

    [Fact]
    public void EvaluateChange_RejectsRemovalOfSolePrimaryOwner()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 2);

        CustomerAccount[] proposed =
            current.Skip(1).ToArray();

        Assert.Equal(
            AccountOwnershipValidationResult.PrimaryOwnerRequired,
            Evaluate(current, proposed));
    }

    [Fact]
    public void EvaluateChange_RejectsAdditionalPrimaryOwner()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 2);

        CustomerAccount[] proposed =
        [
            .. current,

            AccountOwnershipTestData.CreateRelationship(
                customerId: 9001L,
                relationshipRoleId:
                    AccountOwnershipTestData.PrimaryRoleId,
                effectiveFrom:
                    AccountOwnershipTestData.EffectiveAt)
        ];

        Assert.Equal(
            AccountOwnershipValidationResult.MultiplePrimaryOwners,
            Evaluate(current, proposed));
    }

    [Fact]
    public void EvaluateChange_RejectsInvalidCurrentOwnership()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(0, 2);

        CustomerAccount[] proposed =
        [
            .. current,

            AccountOwnershipTestData.CreateRelationship(
                customerId: 9001L,
                relationshipRoleId:
                    AccountOwnershipTestData.PrimaryRoleId,
                effectiveFrom:
                    AccountOwnershipTestData.EffectiveAt)
        ];

        Assert.Equal(
            AccountOwnershipValidationResult.CurrentOwnershipInvalid,
            Evaluate(current, proposed));
    }

    [Theory]
    [InlineData("Closed")]
    [InlineData("Cancelled")]
    public void EvaluateChange_RejectsTerminalAccount(
        string status)
    {
        Assert.Equal(
            AccountOwnershipValidationResult.UnsupportedAccountStatus,
            Evaluate(
                current: [],
                proposed: [],
                account: AccountOwnershipTestData.CreateAccount(
                    status: AccountOwnershipTestData.GetStatus(status))));
    }

    [Fact]
    public void EvaluateChange_PermitsDormantGrandfatheredOwnerReduction()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 5);

        CustomerAccount[] proposed =
            current.Take(5).ToArray();

        Assert.Equal(
            AccountOwnershipValidationResult.ValidGrandfathered,
            Evaluate(
                current,
                proposed,
                account: AccountOwnershipTestData.CreateAccount(
                    status: AccountStatus.Dormant),
                grandfatheringEstablished: true));
    }

    private static AccountOwnershipValidationResult Evaluate(
        CustomerAccount[] current,
        CustomerAccount[] proposed,
        BankAccount? account = null,
        bool grandfatheringEstablished = false)
    {
        return AccountOwnershipChangeEvaluator.EvaluateChange(
            account ?? AccountOwnershipTestData.CreateAccount(),
            current,
            proposed,
            AccountOwnershipTestData.CreateRoles(),
            ProductConfigurationTestData.CreateBankConfiguration(),
            AccountOwnershipTestData.EffectiveAt,
            grandfatheringEstablished);
    }
}

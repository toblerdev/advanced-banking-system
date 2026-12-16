using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.Services;
using Xunit;

namespace ABS.UnitTests;

public class PrimaryOwnershipReassignmentTests
{
    [Theory]
    [InlineData("Open")]
    [InlineData("Dormant")]
    public void Reassignment_PermitsExistingOwnerDesignationExchange(
        string status)
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 2);

        CustomerAccount[] proposed = CreateExchange(current);

        Assert.Equal(
            AccountOwnershipValidationResult.Valid,
            Evaluate(
                current,
                proposed,
                account: AccountOwnershipTestData.CreateAccount(
                    status: AccountOwnershipTestData.GetStatus(status))));
    }

    [Theory]
    [InlineData("Open")]
    [InlineData("Dormant")]
    public void Reassignment_PermitsGrandfatheredDesignationExchange(
        string status)
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 5);

        CustomerAccount[] proposed = CreateExchange(current);

        Assert.Equal(
            AccountOwnershipValidationResult.ValidGrandfathered,
            Evaluate(
                current,
                proposed,
                account: AccountOwnershipTestData.CreateAccount(
                    status: AccountOwnershipTestData.GetStatus(status)),
                grandfatheringEstablished: true));
    }

    [Fact]
    public void Reassignment_RequiresEstablishedGrandfatheringEligibility()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 5);

        CustomerAccount[] proposed = CreateExchange(current);

        Assert.Equal(
            AccountOwnershipValidationResult.CurrentOwnershipInvalid,
            Evaluate(
                current,
                proposed,
                grandfatheringEstablished: false));
    }

    [Fact]
    public void Reassignment_GeneralEvaluatorAppliesSameException()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 5);

        CustomerAccount[] proposed = CreateExchange(current);

        AccountOwnershipValidationResult explicitResult =
            Evaluate(
                current,
                proposed,
                grandfatheringEstablished: true);

        AccountOwnershipValidationResult generalResult =
            AccountOwnershipChangeEvaluator.EvaluateChange(
                AccountOwnershipTestData.CreateAccount(),
                current,
                proposed,
                AccountOwnershipTestData.CreateRoles(),
                ProductConfigurationTestData.CreateBankConfiguration(),
                AccountOwnershipTestData.EffectiveAt,
                grandfatheringEstablished: true);

        Assert.Equal(
            AccountOwnershipValidationResult.ValidGrandfathered,
            explicitResult);

        Assert.Equal(explicitResult, generalResult);
    }

    [Fact]
    public void Reassignment_RejectsUnchangedPrimaryOwner()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 2);

        Assert.Equal(
            AccountOwnershipValidationResult.PrimaryOwnerUnchanged,
            Evaluate(current, current));
    }

    [Theory]
    [InlineData("Pending")]
    [InlineData("Closed")]
    [InlineData("Cancelled")]
    public void Reassignment_RejectsUnsupportedLifecycleStatus(
        string status)
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 1);

        CustomerAccount[] proposed = CreateExchange(current);

        Assert.Equal(
            AccountOwnershipValidationResult.UnsupportedAccountStatus,
            Evaluate(
                current,
                proposed,
                account: AccountOwnershipTestData.CreateAccount(
                    status: AccountOwnershipTestData.GetStatus(status))));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void Reassignment_RejectsInvalidCurrentPrimaryOwnership(
        int primaryCount)
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(
                primaryCount,
                1);

        CustomerAccount[] proposed =
        [
            AccountOwnershipTestData.CreateRelationship(
                9001L,
                AccountOwnershipTestData.PrimaryRoleId,
                AccountOwnershipTestData.EffectiveAt)
        ];

        Assert.Equal(
            AccountOwnershipValidationResult.CurrentOwnershipInvalid,
            Evaluate(current, proposed));
    }

    [Fact]
    public void Reassignment_RejectsMissingFinalPrimaryOwner()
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
    public void Reassignment_RejectsMultipleFinalPrimaryOwners()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 1);

        CustomerAccount[] proposed =
        [
            current[0],

            ChangeRole(
                current[1],
                AccountOwnershipTestData.PrimaryRoleId)
        ];

        Assert.Equal(
            AccountOwnershipValidationResult.MultiplePrimaryOwners,
            Evaluate(current, proposed));
    }

    [Theory]
    [InlineData(2, false, AccountOwnershipValidationResult.Valid)]
    [InlineData(5, true,
        AccountOwnershipValidationResult.ValidGrandfathered)]
    public void Reassignment_PermitsPromotionAndRemovalOfFormerPrimary(
        int jointCount,
        bool grandfatheringEstablished,
        AccountOwnershipValidationResult expected)
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, jointCount);

        CustomerAccount[] proposed =
        [
            ChangeRole(
                current[1],
                AccountOwnershipTestData.PrimaryRoleId),

            .. current.Skip(2)
        ];

        Assert.Equal(
            expected,
            Evaluate(
                current,
                proposed,
                grandfatheringEstablished: grandfatheringEstablished));
    }

    [Fact]
    public void Reassignment_PermitsFormerPrimaryBecomingNonOwner()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 2);

        CustomerAccount[] proposed =
        [
            ChangeRole(
                current[0],
                AccountOwnershipTestData.NonOwnerRoleId),

            ChangeRole(
                current[1],
                AccountOwnershipTestData.PrimaryRoleId),

            current[2]
        ];

        Assert.Equal(
            AccountOwnershipValidationResult.Valid,
            Evaluate(current, proposed));
    }

    [Fact]
    public void Reassignment_PermitsEligibleNewPrimaryReplacingFormerOwner()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 2);

        CustomerAccount[] proposed =
        [
            AccountOwnershipTestData.CreateRelationship(
                9001L,
                AccountOwnershipTestData.PrimaryRoleId,
                AccountOwnershipTestData.EffectiveAt),

            .. current.Skip(1)
        ];

        Assert.Equal(
            AccountOwnershipValidationResult.Valid,
            Evaluate(current, proposed));
    }

    [Theory]
    [InlineData(2, AccountOwnershipValidationResult.Valid)]
    [InlineData(3,
        AccountOwnershipValidationResult.JointOwnerLimitExceeded)]
    public void Reassignment_NewPrimaryMustSatisfyJointLimit(
        int currentJointCount,
        AccountOwnershipValidationResult expected)
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(
                1,
                currentJointCount);

        CustomerAccount[] proposed =
        [
            ChangeRole(
                current[0],
                AccountOwnershipTestData.JointRoleId),

            .. current.Skip(1),

            AccountOwnershipTestData.CreateRelationship(
                9001L,
                AccountOwnershipTestData.PrimaryRoleId,
                AccountOwnershipTestData.EffectiveAt)
        ];

        Assert.Equal(
            expected,
            Evaluate(current, proposed));
    }

    [Fact]
    public void Reassignment_GrandfatheredExchangeCannotAddJointOwner()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 5);

        CustomerAccount[] proposed =
        [
            .. CreateExchange(current),

            AccountOwnershipTestData.CreateRelationship(
                9001L,
                AccountOwnershipTestData.JointRoleId,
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
    public void Reassignment_GrandfatheredExchangeCannotSubstituteOwner()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 5);

        CustomerAccount[] exchange = CreateExchange(current);

        CustomerAccount[] proposed =
        [
            .. exchange.Take(exchange.Length - 1),

            AccountOwnershipTestData.CreateRelationship(
                9001L,
                AccountOwnershipTestData.JointRoleId,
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
    public void Reassignment_GrandfatheredExceptionCannotPromoteNonOwner()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(
                primaryCount: 1,
                jointCount: 5,
                nonOwnerCount: 1);

        CustomerAccount[] proposed =
        [
            ChangeRole(
                current[0],
                AccountOwnershipTestData.JointRoleId),

            .. current.Skip(2).Take(4),

            ChangeRole(
                current[6],
                AccountOwnershipTestData.PrimaryRoleId)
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
    public void Reassignment_RejectsNonAssignableReplacementPrimaryRole()
    {
        const long retiredPrimaryRoleId = 3190L;

        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 1);

        CustomerAccount[] proposed =
        [
            ChangeRole(
                current[0],
                AccountOwnershipTestData.JointRoleId),

            ChangeRole(
                current[1],
                retiredPrimaryRoleId)
        ];

        RelationshipRole[] roles =
        [
            .. AccountOwnershipTestData.CreateRoles(),

            AccountOwnershipTestData.CreateRole(
                retiredPrimaryRoleId,
                isPrimaryOwner: true,
                isAssignable: false)
        ];

        Assert.Equal(
            AccountOwnershipValidationResult
                .RelationshipRoleNotAssignable,
            Evaluate(
                current,
                proposed,
                roles: roles));
    }

    [Fact]
    public void Reassignment_RejectsNonAssignableJointReplacementRole()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 5);

        CustomerAccount[] proposed =
        [
            ChangeRole(
                current[0],
                AccountOwnershipTestData.RetiredJointRoleId),

            ChangeRole(
                current[1],
                AccountOwnershipTestData.PrimaryRoleId),

            .. current.Skip(2)
        ];

        Assert.Equal(
            AccountOwnershipValidationResult
                .RelationshipRoleNotAssignable,
            Evaluate(
                current,
                proposed,
                grandfatheringEstablished: true));
    }

    [Fact]
    public void Reassignment_PermitsRelinquishingNonAssignablePrimaryRole()
    {
        const long alternatePrimaryRoleId = 3191L;

        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 1);

        RelationshipRole[] roles =
        [
            .. AccountOwnershipTestData.CreateRoles()
                .Where(role =>
                    role.RelationshipRoleId !=
                        AccountOwnershipTestData.PrimaryRoleId),

            AccountOwnershipTestData.CreateRole(
                AccountOwnershipTestData.PrimaryRoleId,
                isPrimaryOwner: true,
                isAssignable: false),

            AccountOwnershipTestData.CreateRole(
                alternatePrimaryRoleId,
                isPrimaryOwner: true)
        ];

        CustomerAccount[] proposed =
        [
            ChangeRole(
                current[0],
                AccountOwnershipTestData.JointRoleId),

            ChangeRole(
                current[1],
                alternatePrimaryRoleId)
        ];

        Assert.Equal(
            AccountOwnershipValidationResult.Valid,
            Evaluate(
                current,
                proposed,
                roles: roles));
    }

    [Fact]
    public void Reassignment_RequiresSharedEffectiveTransitionInstant()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 1);

        CustomerAccount[] proposed =
        [
            AccountOwnershipTestData.CreateRelationship(
                current[0].CustomerId,
                AccountOwnershipTestData.JointRoleId,
                AccountOwnershipTestData.EffectiveAt.AddTicks(-1)),

            ChangeRole(
                current[1],
                AccountOwnershipTestData.PrimaryRoleId)
        ];

        Assert.Equal(
            AccountOwnershipValidationResult.InvalidEffectiveTimestamp,
            Evaluate(current, proposed));
    }

    [Fact]
    public void Reassignment_ResultDoesNotDependOnCollectionOrder()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 5);

        CustomerAccount[] proposed = CreateExchange(current);

        RelationshipRole[] roles =
            AccountOwnershipTestData.CreateRoles();

        AccountOwnershipValidationResult first =
            Evaluate(
                current,
                proposed,
                roles: roles,
                grandfatheringEstablished: true);

        AccountOwnershipValidationResult second =
            Evaluate(
                current.Reverse().ToArray(),
                proposed.Reverse().ToArray(),
                roles: roles.Reverse().ToArray(),
                grandfatheringEstablished: true);

        Assert.Equal(
            AccountOwnershipValidationResult.ValidGrandfathered,
            first);

        Assert.Equal(first, second);
    }

    [Fact]
    public void Reassignment_EvaluationDoesNotModifyCurrentRelationships()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 2);

        CustomerAccount[] proposed = CreateExchange(current);

        Assert.Equal(
            AccountOwnershipValidationResult.Valid,
            Evaluate(current, proposed));

        Assert.Equal(
            AccountOwnershipTestData.PrimaryRoleId,
            current[0].RelationshipRoleId);

        Assert.Equal(
            AccountOwnershipTestData.JointRoleId,
            current[1].RelationshipRoleId);

        Assert.Equal(
            AccountOwnershipTestData.Timestamp,
            current[0].EffectiveFrom);

        Assert.Equal(
            AccountOwnershipTestData.Timestamp,
            current[1].EffectiveFrom);
    }

    private static CustomerAccount[] CreateExchange(
        CustomerAccount[] current)
    {
        return
        [
            ChangeRole(
                current[0],
                AccountOwnershipTestData.JointRoleId),

            ChangeRole(
                current[1],
                AccountOwnershipTestData.PrimaryRoleId),

            .. current.Skip(2)
        ];
    }

    private static CustomerAccount ChangeRole(
        CustomerAccount relationship,
        long relationshipRoleId)
    {
        return AccountOwnershipTestData.CreateRelationship(
            relationship.CustomerId,
            relationshipRoleId,
            AccountOwnershipTestData.EffectiveAt,
            relationship.AccountId);
    }

    private static AccountOwnershipValidationResult Evaluate(
        CustomerAccount[] current,
        CustomerAccount[] proposed,
        BankAccount? account = null,
        RelationshipRole[]? roles = null,
        bool grandfatheringEstablished = false)
    {
        return AccountOwnershipChangeEvaluator
            .EvaluatePrimaryOwnerReassignment(
                account ?? AccountOwnershipTestData.CreateAccount(),
                current,
                proposed,
                roles ?? AccountOwnershipTestData.CreateRoles(),
                ProductConfigurationTestData.CreateBankConfiguration(),
                AccountOwnershipTestData.EffectiveAt,
                grandfatheringEstablished);
    }
}

using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.Services;
using Xunit;

namespace ABS.UnitTests;

public class AccountOwnershipChangeEvaluatorValidationTests
{
    [Theory]
    [InlineData("account")]
    [InlineData("currentRelationships")]
    [InlineData("proposedRelationships")]
    [InlineData("relationshipRoles")]
    [InlineData("bankConfiguration")]
    public void EvaluateChange_RejectsNullArguments(
        string parameterName)
    {
        BankAccount account =
            AccountOwnershipTestData.CreateAccount();

        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 0);

        RelationshipRole[] roles =
            AccountOwnershipTestData.CreateRoles();

        BankConfiguration configuration =
            ProductConfigurationTestData.CreateBankConfiguration();

        var exception = Assert.Throws<ArgumentNullException>(
            () => AccountOwnershipChangeEvaluator.EvaluateChange(
                parameterName == "account" ? null! : account,
                parameterName == "currentRelationships"
                    ? null!
                    : current,
                parameterName == "proposedRelationships"
                    ? null!
                    : current,
                parameterName == "relationshipRoles"
                    ? null!
                    : roles,
                parameterName == "bankConfiguration"
                    ? null!
                    : configuration,
                AccountOwnershipTestData.EffectiveAt,
                grandfatheringEstablished: false));

        Assert.Equal(parameterName, exception.ParamName);
    }

    [Theory]
    [InlineData(true, "currentRelationships")]
    [InlineData(false, "proposedRelationships")]
    public void EvaluateChange_RejectsDifferentAccountIdentity(
        bool invalidCurrent,
        string parameterName)
    {
        CustomerAccount[] valid =
            AccountOwnershipTestData.CreateRelationships(1, 0);

        CustomerAccount[] invalid =
        [
            AccountOwnershipTestData.CreateRelationship(
                customerId: 4201L,
                accountId: 9999L)
        ];

        var exception = Assert.Throws<ArgumentException>(
            () => Evaluate(
                current: invalidCurrent ? invalid : valid,
                proposed: invalidCurrent ? valid : invalid));

        Assert.Equal(parameterName, exception.ParamName);
    }

    [Theory]
    [InlineData(true, "currentRelationships")]
    [InlineData(false, "proposedRelationships")]
    public void EvaluateChange_RejectsDuplicateCompositeIdentity(
        bool invalidCurrent,
        string parameterName)
    {
        CustomerAccount[] valid =
            AccountOwnershipTestData.CreateRelationships(1, 0);

        CustomerAccount[] invalid =
        [
            valid[0],

            AccountOwnershipTestData.CreateRelationship(
                valid[0].CustomerId,
                AccountOwnershipTestData.JointRoleId)
        ];

        var exception = Assert.Throws<ArgumentException>(
            () => Evaluate(
                current: invalidCurrent ? invalid : valid,
                proposed: invalidCurrent ? valid : invalid));

        Assert.Equal(parameterName, exception.ParamName);
    }

    [Theory]
    [InlineData(true, "currentRelationships")]
    [InlineData(false, "proposedRelationships")]
    public void EvaluateChange_RejectsNullRelationshipEntry(
        bool invalidCurrent,
        string parameterName)
    {
        CustomerAccount[] valid =
            AccountOwnershipTestData.CreateRelationships(1, 0);

        CustomerAccount[] invalid = [null!];

        var exception = Assert.Throws<ArgumentException>(
            () => Evaluate(
                current: invalidCurrent ? invalid : valid,
                proposed: invalidCurrent ? valid : invalid));

        Assert.Equal(parameterName, exception.ParamName);
    }

    [Fact]
    public void EvaluateChange_RejectsMissingCurrentRoleDefinition()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => Evaluate(roles: []));

        Assert.Equal("relationshipRoles", exception.ParamName);
    }

    [Fact]
    public void EvaluateChange_RejectsMissingProposedRoleDefinition()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 0);

        CustomerAccount[] proposed =
        [
            .. current,

            AccountOwnershipTestData.CreateRelationship(
                9001L,
                AccountOwnershipTestData.JointRoleId,
                AccountOwnershipTestData.EffectiveAt)
        ];

        RelationshipRole[] roles =
        [
            AccountOwnershipTestData.CreateRole(
                AccountOwnershipTestData.PrimaryRoleId,
                isPrimaryOwner: true)
        ];

        var exception = Assert.Throws<ArgumentException>(
            () => Evaluate(
                current: current,
                proposed: proposed,
                roles: roles));

        Assert.Equal("relationshipRoles", exception.ParamName);
    }

    [Fact]
    public void EvaluateChange_RejectsAmbiguousRoleDefinitions()
    {
        RelationshipRole[] roles =
        [
            .. AccountOwnershipTestData.CreateRoles(),

            AccountOwnershipTestData.CreateRole(
                AccountOwnershipTestData.PrimaryRoleId,
                isJointOwner: true)
        ];

        var exception = Assert.Throws<ArgumentException>(
            () => Evaluate(roles: roles));

        Assert.Equal("relationshipRoles", exception.ParamName);
    }

    [Fact]
    public void EvaluateChange_RejectsDefaultEvaluationTimestamp()
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => Evaluate(
                    effectiveAt: DateTimeOffset.MinValue));

        Assert.Equal("effectiveAt", exception.ParamName);
    }

    [Fact]
    public void EvaluateChange_RejectsMinimumUtcInstantWithOffset()
    {
        DateTimeOffset minimumInstant =
            new(
                1, 1, 1, 1, 0, 0,
                TimeSpan.FromHours(1));

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => Evaluate(
                    effectiveAt: minimumInstant));

        Assert.Equal("effectiveAt", exception.ParamName);
    }

    [Fact]
    public void EvaluateChange_RejectsNewNonAssignableRole()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 0);

        CustomerAccount[] proposed =
        [
            .. current,

            AccountOwnershipTestData.CreateRelationship(
                9001L,
                AccountOwnershipTestData.RetiredJointRoleId,
                AccountOwnershipTestData.EffectiveAt)
        ];

        Assert.Equal(
            AccountOwnershipValidationResult
                .RelationshipRoleNotAssignable,
            Evaluate(current, proposed));
    }

    [Fact]
    public void EvaluateChange_RejectsChangeToNonAssignableRole()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 1);

        CustomerAccount[] proposed =
        [
            current[0],

            AccountOwnershipTestData.CreateRelationship(
                current[1].CustomerId,
                AccountOwnershipTestData.RetiredJointRoleId,
                AccountOwnershipTestData.EffectiveAt)
        ];

        Assert.Equal(
            AccountOwnershipValidationResult
                .RelationshipRoleNotAssignable,
            Evaluate(current, proposed));
    }

    [Fact]
    public void EvaluateChange_RejectsBorrowerRoleBeforeAssignability()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 0);

        CustomerAccount[] proposed =
        [
            .. current,

            AccountOwnershipTestData.CreateRelationship(
                9001L,
                AccountOwnershipTestData.RetiredJointRoleId,
                AccountOwnershipTestData.EffectiveAt),

            AccountOwnershipTestData.CreateRelationship(
                9002L,
                AccountOwnershipTestData.PrimaryBorrowerRoleId,
                AccountOwnershipTestData.EffectiveAt)
        ];

        Assert.Equal(
            AccountOwnershipValidationResult.BorrowerRoleNotAllowed,
            Evaluate(current, proposed));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void EvaluateChange_RequiresNewRelationshipAtOperationInstant(
        int tickOffset)
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 0);

        CustomerAccount[] proposed =
        [
            .. current,

            AccountOwnershipTestData.CreateRelationship(
                9001L,
                AccountOwnershipTestData.JointRoleId,
                AccountOwnershipTestData.EffectiveAt.AddTicks(tickOffset))
        ];

        Assert.Equal(
            AccountOwnershipValidationResult.InvalidEffectiveTimestamp,
            Evaluate(current, proposed));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void EvaluateChange_RequiresReplacementAtOperationInstant(
        int tickOffset)
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 1);

        CustomerAccount[] proposed =
        [
            current[0],

            AccountOwnershipTestData.CreateRelationship(
                current[1].CustomerId,
                AccountOwnershipTestData.AlternateJointRoleId,
                AccountOwnershipTestData.EffectiveAt.AddTicks(tickOffset))
        ];

        Assert.Equal(
            AccountOwnershipValidationResult.InvalidEffectiveTimestamp,
            Evaluate(current, proposed));
    }

    [Fact]
    public void EvaluateChange_RejectsReplacementAtPreviousEffectiveInstant()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 1);

        CustomerAccount[] proposed =
        [
            current[0],

            AccountOwnershipTestData.CreateRelationship(
                current[1].CustomerId,
                AccountOwnershipTestData.AlternateJointRoleId,
                AccountOwnershipTestData.Timestamp)
        ];

        Assert.Equal(
            AccountOwnershipValidationResult.InvalidEffectiveTimestamp,
            Evaluate(
                current,
                proposed,
                effectiveAt: AccountOwnershipTestData.Timestamp));
    }

    [Fact]
    public void EvaluateChange_RejectsTimestampRewriteWithoutRoleChange()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 1);

        CustomerAccount[] proposed =
        [
            current[0],

            AccountOwnershipTestData.CreateRelationship(
                current[1].CustomerId,
                current[1].RelationshipRoleId,
                AccountOwnershipTestData.EffectiveAt)
        ];

        Assert.Equal(
            AccountOwnershipValidationResult.InvalidEffectiveTimestamp,
            Evaluate(current, proposed));
    }

    [Fact]
    public void EvaluateChange_RejectsTerminationAtPreviousEffectiveInstant()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 1);

        CustomerAccount[] proposed = [current[0]];

        Assert.Equal(
            AccountOwnershipValidationResult.InvalidEffectiveTimestamp,
            Evaluate(
                current,
                proposed,
                effectiveAt: AccountOwnershipTestData.Timestamp));
    }

    [Fact]
    public void EvaluateChange_RejectsProposedRoleNotYetEffective()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 0);

        CustomerAccount[] proposed =
        [
            .. current,

            AccountOwnershipTestData.CreateRelationship(
                9001L,
                AccountOwnershipTestData.JointRoleId,
                AccountOwnershipTestData.EffectiveAt)
        ];

        RelationshipRole[] roles =
        [
            AccountOwnershipTestData.CreateRole(
                AccountOwnershipTestData.PrimaryRoleId,
                isPrimaryOwner: true),

            AccountOwnershipTestData.CreateRole(
                AccountOwnershipTestData.JointRoleId,
                isJointOwner: true,
                timestamp:
                    AccountOwnershipTestData.EffectiveAt.AddTicks(1))
        ];

        var exception = Assert.Throws<ArgumentException>(
            () => Evaluate(
                current,
                proposed,
                roles: roles));

        Assert.Equal("relationshipRoles", exception.ParamName);
    }

    [Fact]
    public void EvaluateChange_RejectsInvalidCurrentChronology()
    {
        CustomerAccount[] current =
        [
            AccountOwnershipTestData.CreateRelationship(
                4201L,
                effectiveFrom:
                    AccountOwnershipTestData.EffectiveAt.AddTicks(1))
        ];

        Assert.Equal(
            AccountOwnershipValidationResult.CurrentOwnershipInvalid,
            Evaluate(current, current));
    }

    [Fact]
    public void EvaluateChange_AcceptsValidReplacementChronology()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 1);

        CustomerAccount[] proposed =
        [
            current[0],

            AccountOwnershipTestData.CreateRelationship(
                current[1].CustomerId,
                AccountOwnershipTestData.AlternateJointRoleId,
                AccountOwnershipTestData.EffectiveAt)
        ];

        Assert.Equal(
            AccountOwnershipValidationResult.Valid,
            Evaluate(current, proposed));
    }

    [Fact]
    public void EvaluateChange_PrimaryValidationPrecedesChangeChronology()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 0);

        CustomerAccount[] proposed =
        [
            .. current,

            AccountOwnershipTestData.CreateRelationship(
                9001L,
                AccountOwnershipTestData.PrimaryRoleId,
                AccountOwnershipTestData.Timestamp)
        ];

        Assert.Equal(
            AccountOwnershipValidationResult.MultiplePrimaryOwners,
            Evaluate(current, proposed));
    }

    [Fact]
    public void EvaluateChange_ChangeChronologyPrecedesJointLimit()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 3);

        CustomerAccount[] proposed =
        [
            .. current,

            AccountOwnershipTestData.CreateRelationship(
                9001L,
                AccountOwnershipTestData.JointRoleId,
                AccountOwnershipTestData.Timestamp)
        ];

        Assert.Equal(
            AccountOwnershipValidationResult.InvalidEffectiveTimestamp,
            Evaluate(current, proposed));
    }

    [Fact]
    public void EvaluateChange_ResultDoesNotDependOnCollectionOrder()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 2);

        CustomerAccount[] proposed =
        [
            .. current,

            AccountOwnershipTestData.CreateRelationship(
                9001L,
                AccountOwnershipTestData.RetiredJointRoleId,
                AccountOwnershipTestData.EffectiveAt),

            AccountOwnershipTestData.CreateRelationship(
                9002L,
                AccountOwnershipTestData.CoBorrowerRoleId,
                AccountOwnershipTestData.EffectiveAt)
        ];

        RelationshipRole[] roles =
            AccountOwnershipTestData.CreateRoles();

        AccountOwnershipValidationResult first =
            Evaluate(current, proposed, roles: roles);

        AccountOwnershipValidationResult second =
            Evaluate(
                current.Reverse().ToArray(),
                proposed.Reverse().ToArray(),
                roles: roles.Reverse().ToArray());

        Assert.Equal(
            AccountOwnershipValidationResult.BorrowerRoleNotAllowed,
            first);

        Assert.Equal(first, second);
    }

    [Fact]
    public void EvaluateChange_DoesNotMutateRelationshipArrangements()
    {
        CustomerAccount[] current =
            AccountOwnershipTestData.CreateRelationships(1, 1);

        CustomerAccount[] proposed =
        [
            current[0],

            AccountOwnershipTestData.CreateRelationship(
                current[1].CustomerId,
                AccountOwnershipTestData.AlternateJointRoleId,
                AccountOwnershipTestData.EffectiveAt)
        ];

        var before =
            current.Concat(proposed)
                .Select(item => (
                    item.CustomerId,
                    item.AccountId,
                    item.RelationshipRoleId,
                    item.EffectiveFrom))
                .ToArray();

        Assert.Equal(
            AccountOwnershipValidationResult.Valid,
            Evaluate(current, proposed));

        var after =
            current.Concat(proposed)
                .Select(item => (
                    item.CustomerId,
                    item.AccountId,
                    item.RelationshipRoleId,
                    item.EffectiveFrom))
                .ToArray();

        Assert.Equal(before, after);
    }

    private static AccountOwnershipValidationResult Evaluate(
        CustomerAccount[]? current = null,
        CustomerAccount[]? proposed = null,
        RelationshipRole[]? roles = null,
        DateTimeOffset? effectiveAt = null)
    {
        CustomerAccount[] currentRelationships =
            current ??
            AccountOwnershipTestData.CreateRelationships(1, 0);

        return AccountOwnershipChangeEvaluator.EvaluateChange(
            AccountOwnershipTestData.CreateAccount(),
            currentRelationships,
            proposed ?? currentRelationships,
            roles ?? AccountOwnershipTestData.CreateRoles(),
            ProductConfigurationTestData.CreateBankConfiguration(),
            effectiveAt ?? AccountOwnershipTestData.EffectiveAt,
            grandfatheringEstablished: false);
    }
}

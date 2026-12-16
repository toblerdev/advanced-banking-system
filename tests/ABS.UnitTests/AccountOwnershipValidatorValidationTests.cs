using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.Services;
using Xunit;

namespace ABS.UnitTests;

public class AccountOwnershipValidatorValidationTests
{
    [Theory]
    [InlineData("account")]
    [InlineData("relationships")]
    [InlineData("relationshipRoles")]
    [InlineData("bankConfiguration")]
    public void ValidateCurrent_RejectsNullArguments(
        string parameterName)
    {
        BankAccount account =
            AccountOwnershipTestData.CreateAccount();

        CustomerAccount[] relationships =
            AccountOwnershipTestData.CreateRelationships(1, 0);

        RelationshipRole[] roles =
            AccountOwnershipTestData.CreateRoles();

        BankConfiguration configuration =
            ProductConfigurationTestData.CreateBankConfiguration();

        var exception = Assert.Throws<ArgumentNullException>(
            () => AccountOwnershipValidator.ValidateCurrent(
                parameterName == "account" ? null! : account,
                parameterName == "relationships"
                    ? null!
                    : relationships,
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

    [Fact]
    public void ValidateCurrent_RejectsNullRelationshipEntry()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => Validate(
                relationships: [null!]));

        Assert.Equal("relationships", exception.ParamName);
    }

    [Fact]
    public void ValidateCurrent_RejectsNullRoleEntry()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => Validate(
                roles: [null!]));

        Assert.Equal("relationshipRoles", exception.ParamName);
    }

    [Fact]
    public void ValidateCurrent_RejectsDifferentAccountIdentity()
    {
        CustomerAccount relationship =
            AccountOwnershipTestData.CreateRelationship(
                customerId: 4201L,
                accountId: 9999L);

        var exception = Assert.Throws<ArgumentException>(
            () => Validate(
                relationships: [relationship]));

        Assert.Equal("relationships", exception.ParamName);
    }

    [Theory]
    [InlineData(AccountOwnershipTestData.PrimaryRoleId)]
    [InlineData(AccountOwnershipTestData.JointRoleId)]
    public void ValidateCurrent_RejectsDuplicateCustomerAccountIdentity(
        long duplicateRoleId)
    {
        CustomerAccount[] relationships =
        [
            AccountOwnershipTestData.CreateRelationship(
                4201L,
                AccountOwnershipTestData.PrimaryRoleId),

            AccountOwnershipTestData.CreateRelationship(
                4201L,
                duplicateRoleId)
        ];

        var exception = Assert.Throws<ArgumentException>(
            () => Validate(relationships: relationships));

        Assert.Equal("relationships", exception.ParamName);
    }

    [Fact]
    public void ValidateCurrent_RejectsMissingRoleDefinition()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => Validate(
                roles: []));

        Assert.Equal("relationshipRoles", exception.ParamName);
    }

    [Fact]
    public void ValidateCurrent_RejectsDuplicateRoleDefinition()
    {
        RelationshipRole role =
            AccountOwnershipTestData.CreateRole(
                AccountOwnershipTestData.PrimaryRoleId,
                isPrimaryOwner: true);

        var exception = Assert.Throws<ArgumentException>(
            () => Validate(
                roles: [role, role]));

        Assert.Equal("relationshipRoles", exception.ParamName);
    }

    [Fact]
    public void ValidateCurrent_RejectsConflictingRoleDefinitions()
    {
        RelationshipRole[] roles =
        [
            AccountOwnershipTestData.CreateRole(
                AccountOwnershipTestData.PrimaryRoleId,
                isPrimaryOwner: true),

            AccountOwnershipTestData.CreateRole(
                AccountOwnershipTestData.PrimaryRoleId,
                isJointOwner: true)
        ];

        var exception = Assert.Throws<ArgumentException>(
            () => Validate(roles: roles));

        Assert.Equal("relationshipRoles", exception.ParamName);
    }

    [Fact]
    public void ValidateCurrent_RejectsDefaultEvaluationTimestamp()
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => Validate(
                    effectiveAt: DateTimeOffset.MinValue));

        Assert.Equal("effectiveAt", exception.ParamName);
    }

    [Fact]
    public void ValidateCurrent_RejectsMinimumUtcInstantWithOffset()
    {
        DateTimeOffset minimumInstant =
            new(
                1, 1, 1, 1, 0, 0,
                TimeSpan.FromHours(1));

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => Validate(effectiveAt: minimumInstant));

        Assert.Equal("effectiveAt", exception.ParamName);
    }

    [Fact]
    public void ValidateCurrent_RejectsRoleNotYetEffective()
    {
        RelationshipRole[] roles =
        [
            AccountOwnershipTestData.CreateRole(
                AccountOwnershipTestData.PrimaryRoleId,
                isPrimaryOwner: true,
                timestamp:
                    AccountOwnershipTestData.EffectiveAt.AddTicks(1))
        ];

        var exception = Assert.Throws<ArgumentException>(
            () => Validate(roles: roles));

        Assert.Equal("relationshipRoles", exception.ParamName);
    }

    [Fact]
    public void ValidateCurrent_AcceptsRoleEffectiveAtEvaluationTime()
    {
        RelationshipRole[] roles =
        [
            AccountOwnershipTestData.CreateRole(
                AccountOwnershipTestData.PrimaryRoleId,
                isPrimaryOwner: true,
                timestamp: AccountOwnershipTestData.EffectiveAt)
        ];

        Assert.Equal(
            AccountOwnershipValidationResult.Valid,
            Validate(roles: roles));
    }

    [Fact]
    public void ValidateCurrent_RejectsBankConfigurationNotYetEffective()
    {
        BankConfiguration configuration =
            ProductConfigurationTestData.CreateBankConfiguration(
                effectiveFrom:
                    AccountOwnershipTestData.EffectiveAt.AddTicks(1));

        var exception = Assert.Throws<ArgumentException>(
            () => Validate(configuration: configuration));

        Assert.Equal("bankConfiguration", exception.ParamName);
    }

    [Fact]
    public void ValidateCurrent_RejectsProductNotYetEffective()
    {
        BankAccount account =
            AccountOwnershipTestData.CreateAccount(
                timestamp:
                    AccountOwnershipTestData.EffectiveAt.AddTicks(1));

        var exception = Assert.Throws<ArgumentException>(
            () => Validate(
                account: account,
                relationships: []));

        Assert.Equal("product", exception.ParamName);
    }

    [Fact]
    public void ValidateCurrent_RejectsRelationshipBeforeAccountCreation()
    {
        CustomerAccount[] relationships =
        [
            AccountOwnershipTestData.CreateRelationship(
                4201L,
                effectiveFrom:
                    AccountOwnershipTestData.Timestamp.AddTicks(-1))
        ];

        Assert.Equal(
            AccountOwnershipValidationResult.InvalidEffectiveTimestamp,
            Validate(relationships: relationships));
    }

    [Fact]
    public void ValidateCurrent_RejectsFutureRelationship()
    {
        CustomerAccount[] relationships =
        [
            AccountOwnershipTestData.CreateRelationship(
                4201L,
                effectiveFrom:
                    AccountOwnershipTestData.EffectiveAt.AddTicks(1))
        ];

        Assert.Equal(
            AccountOwnershipValidationResult.InvalidEffectiveTimestamp,
            Validate(relationships: relationships));
    }

    [Fact]
    public void ValidateCurrent_AcceptsRelationshipAtEvaluationInstant()
    {
        CustomerAccount[] relationships =
        [
            AccountOwnershipTestData.CreateRelationship(
                4201L,
                effectiveFrom: AccountOwnershipTestData.EffectiveAt)
        ];

        Assert.Equal(
            AccountOwnershipValidationResult.Valid,
            Validate(relationships: relationships));
    }

    [Fact]
    public void ValidateCurrent_NormalizesEvaluationTimestampToUtc()
    {
        DateTimeOffset offsetTimestamp =
            AccountOwnershipTestData.EffectiveAt.ToOffset(
                TimeSpan.FromHours(8));

        Assert.Equal(
            AccountOwnershipValidationResult.Valid,
            Validate(effectiveAt: offsetTimestamp));
    }

    [Fact]
    public void ValidateCurrent_RejectsAccountStatusNotYetEffective()
    {
        DateTimeOffset createdAt =
            AccountOwnershipTestData.Timestamp;

        DateTimeOffset futureStatus =
            AccountOwnershipTestData.EffectiveAt.AddDays(1);

        BankAccount account =
            BankAccount.Reconstitute(
                accountId: AccountOwnershipTestData.AccountId,
                accountNumber: "00008101",
                product: ProductConfigurationTestData.CreateProduct(
                    effectiveFrom: createdAt),
                status: AccountStatus.Open,
                balance: 0m,
                statusEffectiveFrom: futureStatus,
                productEffectiveFrom: createdAt,
                createdAt: createdAt,
                updatedAt: futureStatus);

        Assert.Equal(
            AccountOwnershipValidationResult.InvalidEffectiveTimestamp,
            Validate(account: account));
    }

    [Fact]
    public void ValidateCurrent_TerminalAccountRejectsNonOwnerRelationship()
    {
        CustomerAccount[] relationships =
        [
            AccountOwnershipTestData.CreateRelationship(
                4201L,
                AccountOwnershipTestData.NonOwnerRoleId)
        ];

        Assert.Equal(
            AccountOwnershipValidationResult.CurrentRelationshipsNotAllowed,
            Validate(
                account: AccountOwnershipTestData.CreateAccount(
                    status: AccountStatus.Closed),
                relationships: relationships));
    }

    [Fact]
    public void ValidateForOpening_RejectsNullAccount()
    {
        var exception = Assert.Throws<ArgumentNullException>(
            () => AccountOwnershipValidator.ValidateForOpening(
                null!,
                [],
                AccountOwnershipTestData.CreateRoles(),
                ProductConfigurationTestData.CreateBankConfiguration(),
                AccountOwnershipTestData.EffectiveAt));

        Assert.Equal("account", exception.ParamName);
    }

    [Fact]
    public void ValidateForTermination_RejectsNullTargetStatus()
    {
        var exception = Assert.Throws<ArgumentNullException>(
            () => AccountOwnershipValidator.ValidateForTermination(
                AccountOwnershipTestData.CreateAccount(),
                null!,
                [],
                AccountOwnershipTestData.CreateRoles(),
                AccountOwnershipTestData.EffectiveAt));

        Assert.Equal("targetStatus", exception.ParamName);
    }

    [Fact]
    public void ValidateForTermination_RejectsNullProposedRelationships()
    {
        var exception = Assert.Throws<ArgumentNullException>(
            () => AccountOwnershipValidator.ValidateForTermination(
                AccountOwnershipTestData.CreateAccount(),
                AccountStatus.Closed,
                null!,
                AccountOwnershipTestData.CreateRoles(),
                AccountOwnershipTestData.EffectiveAt));

        Assert.Equal("proposedRelationships", exception.ParamName);
    }

    [Fact]
    public void ValidateCurrent_BorrowerEligibilityPrecedesPrimaryCount()
    {
        CustomerAccount[] relationships =
        [
            AccountOwnershipTestData.CreateRelationship(1L),
            AccountOwnershipTestData.CreateRelationship(2L),
            AccountOwnershipTestData.CreateRelationship(
                3L,
                AccountOwnershipTestData.PrimaryBorrowerRoleId)
        ];

        Assert.Equal(
            AccountOwnershipValidationResult.BorrowerRoleNotAllowed,
            Validate(relationships: relationships));
    }

    [Fact]
    public void ValidateCurrent_PrimaryCountPrecedesJointLimit()
    {
        CustomerAccount[] relationships =
            AccountOwnershipTestData.CreateRelationships(
                primaryCount: 0,
                jointCount: 5);

        Assert.Equal(
            AccountOwnershipValidationResult.PrimaryOwnerRequired,
            Validate(relationships: relationships));
    }

    [Fact]
    public void ValidateCurrent_ChronologyPrecedesJointLimit()
    {
        CustomerAccount[] relationships =
        [
            AccountOwnershipTestData.CreateRelationship(
                4201L,
                effectiveFrom:
                    AccountOwnershipTestData.EffectiveAt.AddTicks(1)),

            AccountOwnershipTestData.CreateRelationship(
                4202L,
                AccountOwnershipTestData.JointRoleId)
        ];

        Assert.Equal(
            AccountOwnershipValidationResult.InvalidEffectiveTimestamp,
            Validate(
                account: AccountOwnershipTestData.CreateAccount(
                    maxJointOwners: 0),
                relationships: relationships));
    }

    [Fact]
    public void ValidateCurrent_ResultDoesNotDependOnCollectionOrder()
    {
        CustomerAccount[] relationships =
        [
            AccountOwnershipTestData.CreateRelationship(4201L),
            AccountOwnershipTestData.CreateRelationship(4202L),
            AccountOwnershipTestData.CreateRelationship(
                4203L,
                AccountOwnershipTestData.CoBorrowerRoleId)
        ];

        RelationshipRole[] roles =
            AccountOwnershipTestData.CreateRoles();

        AccountOwnershipValidationResult first =
            Validate(
                relationships: relationships,
                roles: roles);

        AccountOwnershipValidationResult second =
            Validate(
                relationships: relationships.Reverse().ToArray(),
                roles: roles.Reverse().ToArray());

        Assert.Equal(
            AccountOwnershipValidationResult.BorrowerRoleNotAllowed,
            first);

        Assert.Equal(first, second);
    }

    [Fact]
    public void ValidateCurrent_DoesNotModifyRelationshipState()
    {
        CustomerAccount[] relationships =
            AccountOwnershipTestData.CreateRelationships(1, 2);

        var before =
            relationships
                .Select(item => (
                    item.CustomerId,
                    item.AccountId,
                    item.RelationshipRoleId,
                    item.EffectiveFrom))
                .ToArray();

        Assert.Equal(
            AccountOwnershipValidationResult.Valid,
            Validate(relationships: relationships));

        var after =
            relationships
                .Select(item => (
                    item.CustomerId,
                    item.AccountId,
                    item.RelationshipRoleId,
                    item.EffectiveFrom))
                .ToArray();

        Assert.Equal(before, after);
    }

    private static AccountOwnershipValidationResult Validate(
        BankAccount? account = null,
        CustomerAccount[]? relationships = null,
        RelationshipRole[]? roles = null,
        BankConfiguration? configuration = null,
        DateTimeOffset? effectiveAt = null)
    {
        return AccountOwnershipValidator.ValidateCurrent(
            account ?? AccountOwnershipTestData.CreateAccount(),
            relationships ??
                AccountOwnershipTestData.CreateRelationships(1, 0),
            roles ?? AccountOwnershipTestData.CreateRoles(),
            configuration ??
                ProductConfigurationTestData.CreateBankConfiguration(),
            effectiveAt ?? AccountOwnershipTestData.EffectiveAt,
            grandfatheringEstablished: false);
    }
}

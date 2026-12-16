using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.Services;
using Xunit;

namespace ABS.UnitTests;

public sealed class ProductReassignmentOwnershipEvaluatorTests
{
    [Theory]
    [InlineData(0, AccountOwnershipValidationResult.JointOwnerLimitExceeded)]
    [InlineData(1, AccountOwnershipValidationResult.JointOwnerLimitExceeded)]
    [InlineData(2, AccountOwnershipValidationResult.JointOwnerLimitExceeded)]
    [InlineData(3, AccountOwnershipValidationResult.JointOwnerLimitExceeded)]
    [InlineData(4, AccountOwnershipValidationResult.JointOwnerLimitExceeded)]
    [InlineData(5, AccountOwnershipValidationResult.Valid)]
    [InlineData(6, AccountOwnershipValidationResult.Valid)]
    public void Evaluate_EnforcesDestinationJointOwnerLimit(
        int destinationLimit,
        AccountOwnershipValidationResult expected)
    {
        BankAccount account =
            AccountOwnershipTestData.CreateAccount(
                maxJointOwners: 3);

        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 5102L,
                maxJointOwners: destinationLimit);

        CustomerAccount[] relationships =
            AccountOwnershipTestData.CreateRelationships(1, 5);

        Assert.Equal(
            expected,
            Evaluate(
                account: account,
                destination: destination,
                relationships: relationships));
    }

    [Theory]
    [InlineData(0, 0, AccountOwnershipValidationResult.Valid)]
    [InlineData(0, 1, AccountOwnershipValidationResult.JointOwnerLimitExceeded)]
    [InlineData(2, 2, AccountOwnershipValidationResult.Valid)]
    [InlineData(2, 3, AccountOwnershipValidationResult.JointOwnerLimitExceeded)]
    [InlineData(3, 3, AccountOwnershipValidationResult.Valid)]
    public void Evaluate_InheritsBankDefaultWhenDestinationLimitIsNull(
        int bankLimit,
        int jointOwnerCount,
        AccountOwnershipValidationResult expected)
    {
        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 5102L,
                maxJointOwners: null);

        BankConfiguration configuration =
            ProductConfigurationTestData.CreateBankConfiguration(
                defaultMaxJointOwners: bankLimit);

        Assert.Equal(
            expected,
            Evaluate(
                destination: destination,
                relationships:
                    AccountOwnershipTestData.CreateRelationships(
                        1, jointOwnerCount),
                configuration: configuration));
    }

    [Fact]
    public void Evaluate_ExplicitZeroOverridesHigherBankDefault()
    {
        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 5102L,
                maxJointOwners: 0);

        BankConfiguration configuration =
            ProductConfigurationTestData.CreateBankConfiguration(
                defaultMaxJointOwners: 5);

        Assert.Equal(
            AccountOwnershipValidationResult.JointOwnerLimitExceeded,
            Evaluate(
                destination: destination,
                relationships:
                    AccountOwnershipTestData.CreateRelationships(1, 1),
                configuration: configuration));
    }

    [Fact]
    public void Evaluate_HigherProductOverridePermitsAdditionalJointOwners()
    {
        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 5102L,
                maxJointOwners: 5);

        BankConfiguration configuration =
            ProductConfigurationTestData.CreateBankConfiguration(
                defaultMaxJointOwners: 1);

        Assert.Equal(
            AccountOwnershipValidationResult.Valid,
            Evaluate(
                destination: destination,
                relationships:
                    AccountOwnershipTestData.CreateRelationships(1, 5),
                configuration: configuration));
    }

    [Fact]
    public void Evaluate_DoesNotTransferGrandfatheredOwnership()
    {
        BankAccount account =
            AccountOwnershipTestData.CreateAccount(
                maxJointOwners: 2);

        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 5102L,
                maxJointOwners: 2);

        CustomerAccount[] relationships =
            AccountOwnershipTestData.CreateRelationships(1, 3);

        BankConfiguration configuration =
            ProductConfigurationTestData.CreateBankConfiguration();

        RelationshipRole[] roles =
            AccountOwnershipTestData.CreateRoles();

        Assert.Equal(
            AccountOwnershipValidationResult.ValidGrandfathered,
            AccountOwnershipValidator.ValidateCurrent(
                account,
                relationships,
                roles,
                configuration,
                AccountOwnershipTestData.EffectiveAt,
                grandfatheringEstablished: true));

        Assert.Equal(
            AccountOwnershipValidationResult.JointOwnerLimitExceeded,
            Evaluate(
                account: account,
                destination: destination,
                relationships: relationships,
                roles: roles,
                configuration: configuration));
    }

    [Theory]
    [InlineData(0, AccountOwnershipValidationResult.PrimaryOwnerRequired)]
    [InlineData(1, AccountOwnershipValidationResult.Valid)]
    [InlineData(2, AccountOwnershipValidationResult.MultiplePrimaryOwners)]
    [InlineData(3, AccountOwnershipValidationResult.MultiplePrimaryOwners)]
    public void Evaluate_RequiresExactlyOnePrimaryOwner(
        int primaryOwnerCount,
        AccountOwnershipValidationResult expected)
    {
        Assert.Equal(
            expected,
            Evaluate(
                relationships:
                    AccountOwnershipTestData.CreateRelationships(
                        primaryOwnerCount, 0)));
    }

    [Theory]
    [InlineData(AccountOwnershipTestData.PrimaryBorrowerRoleId)]
    [InlineData(AccountOwnershipTestData.CoBorrowerRoleId)]
    public void Evaluate_RejectsBorrowerRelationships(
        long borrowerRoleId)
    {
        CustomerAccount[] relationships =
        [
            AccountOwnershipTestData.CreateRelationship(
                4201L,
                AccountOwnershipTestData.PrimaryRoleId),

            AccountOwnershipTestData.CreateRelationship(
                4202L,
                borrowerRoleId)
        ];

        Assert.Equal(
            AccountOwnershipValidationResult.BorrowerRoleNotAllowed,
            Evaluate(relationships: relationships));
    }

    [Fact]
    public void Evaluate_DoesNotCountNonOwnerRelationships()
    {
        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 5102L,
                maxJointOwners: 0);

        Assert.Equal(
            AccountOwnershipValidationResult.Valid,
            Evaluate(
                destination: destination,
                relationships:
                    AccountOwnershipTestData.CreateRelationships(
                        1, 0, 5)));
    }

    [Theory]
    [InlineData(0, AccountOwnershipValidationResult.JointOwnerLimitExceeded)]
    [InlineData(1, AccountOwnershipValidationResult.Valid)]
    public void Evaluate_CountsExistingNonassignableJointOwnerRoles(
        int destinationLimit,
        AccountOwnershipValidationResult expected)
    {
        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 5102L,
                maxJointOwners: destinationLimit);

        CustomerAccount[] relationships =
        [
            AccountOwnershipTestData.CreateRelationship(
                4201L,
                AccountOwnershipTestData.PrimaryRoleId),

            AccountOwnershipTestData.CreateRelationship(
                4202L,
                AccountOwnershipTestData.RetiredJointRoleId)
        ];

        Assert.Equal(
            expected,
            Evaluate(
                destination: destination,
                relationships: relationships));
    }

    [Theory]
    [InlineData("Pending")]
    [InlineData("Dormant")]
    [InlineData("Closed")]
    [InlineData("Cancelled")]
    public void Evaluate_RejectsNonOpenAccountStatuses(
        string statusName)
    {
        BankAccount account =
            AccountOwnershipTestData.CreateAccount(
                status:
                    AccountOwnershipTestData.GetStatus(statusName));

        Assert.Equal(
            AccountOwnershipValidationResult.UnsupportedAccountStatus,
            Evaluate(account: account));
    }

    [Theory]
    [InlineData(AccountTypeConstants.CheckingId)]
    [InlineData(AccountTypeConstants.SavingsId)]
    public void Evaluate_SupportsDepositAccountTypes(
        long accountTypeId)
    {
        BankAccount account =
            AccountOwnershipTestData.CreateAccount(
                accountTypeId: accountTypeId);

        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 5102L,
                accountTypeId: accountTypeId,
                maxJointOwners: 2);

        Assert.Equal(
            AccountOwnershipValidationResult.Valid,
            Evaluate(
                account: account,
                destination: destination,
                relationships:
                    AccountOwnershipTestData.CreateRelationships(1, 2)));
    }

    [Fact]
    public void Evaluate_RejectsFutureRelationshipTimestamp()
    {
        CustomerAccount[] relationships =
        [
            AccountOwnershipTestData.CreateRelationship(
                4201L,
                effectiveFrom:
                    AccountOwnershipTestData.EffectiveAt.AddSeconds(1))
        ];

        Assert.Equal(
            AccountOwnershipValidationResult.InvalidEffectiveTimestamp,
            Evaluate(relationships: relationships));
    }

    [Fact]
    public void Evaluate_RejectsDuplicateCustomerRelationships()
    {
        CustomerAccount[] relationships =
        [
            AccountOwnershipTestData.CreateRelationship(
                4201L,
                AccountOwnershipTestData.PrimaryRoleId),

            AccountOwnershipTestData.CreateRelationship(
                4201L,
                AccountOwnershipTestData.JointRoleId)
        ];

        var exception = Assert.Throws<ArgumentException>(
            () => Evaluate(relationships: relationships));

        Assert.Equal("relationships", exception.ParamName);
    }

    [Fact]
    public void Evaluate_RejectsRelationshipForDifferentAccount()
    {
        CustomerAccount[] relationships =
        [
            AccountOwnershipTestData.CreateRelationship(
                4201L,
                accountId:
                    AccountOwnershipTestData.AccountId + 1)
        ];

        var exception = Assert.Throws<ArgumentException>(
            () => Evaluate(relationships: relationships));

        Assert.Equal("relationships", exception.ParamName);
    }

    [Fact]
    public void Evaluate_RejectsMissingRelationshipRole()
    {
        CustomerAccount[] relationships =
        [
            AccountOwnershipTestData.CreateRelationship(
                4201L,
                relationshipRoleId: 99999L)
        ];

        Assert.Throws<ArgumentException>(
            () => Evaluate(relationships: relationships));
    }

    [Fact]
    public void Evaluate_RejectsNullDestinationProduct()
    {
        var exception = Assert.Throws<ArgumentNullException>(
            () => ProductReassignmentOwnershipEvaluator.Evaluate(
                AccountOwnershipTestData.CreateAccount(),
                null!,
                AccountOwnershipTestData.CreateRelationships(1, 0),
                AccountOwnershipTestData.CreateRoles(),
                ProductConfigurationTestData.CreateBankConfiguration(),
                AccountOwnershipTestData.EffectiveAt));

        Assert.Equal(
            "destinationProduct",
            exception.ParamName);
    }

    [Fact]
    public void Evaluate_StructuralCompatibilityDoesNotGuaranteeOwnershipCompatibility()
    {
        BankAccount account =
            AccountOwnershipTestData.CreateAccount();

        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 5102L,
                maxJointOwners: 0);

        Assert.Equal(
            ProductReassignmentCompatibilityResult.Compatible,
            ProductReassignmentCompatibilityEvaluator.Evaluate(
                account,
                destination,
                AccountOwnershipTestData.EffectiveAt));

        Assert.Equal(
            AccountOwnershipValidationResult.JointOwnerLimitExceeded,
            Evaluate(
                account: account,
                destination: destination,
                relationships:
                    AccountOwnershipTestData.CreateRelationships(1, 1)));
    }

    [Fact]
    public void Evaluate_OwnershipCompatibilityDoesNotGuaranteeStructuralCompatibility()
    {
        BankAccount account =
            AccountOwnershipTestData.CreateAccount(
                accountTypeId: AccountTypeConstants.CheckingId);

        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 5102L,
                accountTypeId: AccountTypeConstants.SavingsId,
                maxJointOwners: 2);

        Assert.Equal(
            AccountOwnershipValidationResult.Valid,
            Evaluate(
                account: account,
                destination: destination,
                relationships:
                    AccountOwnershipTestData.CreateRelationships(1, 2)));

        Assert.Equal(
            ProductReassignmentCompatibilityResult.AccountTypeMismatch,
            ProductReassignmentCompatibilityEvaluator.Evaluate(
                account,
                destination,
                AccountOwnershipTestData.EffectiveAt));
    }

    [Fact]
    public void Evaluate_DoesNotReplaceStructuralAssignabilityValidation()
    {
        BankAccount account =
            AccountOwnershipTestData.CreateAccount();

        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 5102L,
                isAssignable: false);

        Assert.Equal(
            AccountOwnershipValidationResult.Valid,
            Evaluate(
                account: account,
                destination: destination));

        Assert.Equal(
            ProductReassignmentCompatibilityResult.DestinationNotAssignable,
            ProductReassignmentCompatibilityEvaluator.Evaluate(
                account,
                destination,
                AccountOwnershipTestData.EffectiveAt));
    }

    [Fact]
    public void Evaluate_DoesNotMutateAccountOrRelationships()
    {
        BankAccount account =
            AccountOwnershipTestData.CreateAccount();

        AccountProduct originalProduct =
            account.Product;

        long originalProductId =
            account.AccountProductId;

        long originalStatusId =
            account.AccountStatusId;

        decimal originalBalance =
            account.Balance;

        DateTimeOffset originalProductEffectiveFrom =
            account.ProductEffectiveFrom;

        DateTimeOffset originalUpdatedAt =
            account.UpdatedAt;

        CustomerAccount[] relationships =
            AccountOwnershipTestData.CreateRelationships(1, 2);

        var originalRelationships = relationships
            .Select(item => (
                item.CustomerId,
                item.AccountId,
                item.RelationshipRoleId,
                item.EffectiveFrom))
            .ToArray();

        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 5102L,
                maxJointOwners: 3);

        Assert.Equal(
            AccountOwnershipValidationResult.Valid,
            Evaluate(
                account: account,
                destination: destination,
                relationships: relationships));

        Assert.Same(originalProduct, account.Product);

        Assert.Equal(
            originalProductId,
            account.AccountProductId);

        Assert.Equal(
            originalStatusId,
            account.AccountStatusId);

        Assert.Equal(
            originalBalance,
            account.Balance);

        Assert.Equal(
            originalProductEffectiveFrom,
            account.ProductEffectiveFrom);

        Assert.Equal(
            originalUpdatedAt,
            account.UpdatedAt);

        Assert.Equal(
            originalRelationships,
            relationships.Select(item => (
                item.CustomerId,
                item.AccountId,
                item.RelationshipRoleId,
                item.EffectiveFrom)).ToArray());
    }

    private static AccountOwnershipValidationResult Evaluate(
        BankAccount? account = null,
        AccountProduct? destination = null,
        CustomerAccount[]? relationships = null,
        RelationshipRole[]? roles = null,
        BankConfiguration? configuration = null,
        DateTimeOffset? effectiveAt = null)
    {
        return ProductReassignmentOwnershipEvaluator.Evaluate(
            account ??
                AccountOwnershipTestData.CreateAccount(),

            destination ??
                ProductConfigurationTestData.CreateProduct(
                    accountProductId: 5102L),

            relationships ??
                AccountOwnershipTestData.CreateRelationships(1, 0),

            roles ??
                AccountOwnershipTestData.CreateRoles(),

            configuration ??
                ProductConfigurationTestData.CreateBankConfiguration(),

            effectiveAt ??
                AccountOwnershipTestData.EffectiveAt);
    }
}

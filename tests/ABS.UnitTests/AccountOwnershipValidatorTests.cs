using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.Services;
using Xunit;

namespace ABS.UnitTests;

public class AccountOwnershipValidatorTests
{
    [Theory]
    [InlineData("Pending", 0, 0, false,
        AccountOwnershipValidationResult.Valid)]
    [InlineData("Pending", 0, 2, false,
        AccountOwnershipValidationResult.Valid)]
    [InlineData("Pending", 1, 0, false,
        AccountOwnershipValidationResult.Valid)]
    [InlineData("Pending", 2, 0, false,
        AccountOwnershipValidationResult.MultiplePrimaryOwners)]
    [InlineData("Pending", 1, 4, true,
        AccountOwnershipValidationResult.JointOwnerLimitExceeded)]
    [InlineData("Open", 0, 0, false,
        AccountOwnershipValidationResult.PrimaryOwnerRequired)]
    [InlineData("Open", 0, 2, false,
        AccountOwnershipValidationResult.PrimaryOwnerRequired)]
    [InlineData("Open", 1, 0, false,
        AccountOwnershipValidationResult.Valid)]
    [InlineData("Open", 1, 3, false,
        AccountOwnershipValidationResult.Valid)]
    [InlineData("Open", 2, 0, false,
        AccountOwnershipValidationResult.MultiplePrimaryOwners)]
    [InlineData("Open", 1, 4, false,
        AccountOwnershipValidationResult.JointOwnerLimitExceeded)]
    [InlineData("Open", 1, 4, true,
        AccountOwnershipValidationResult.ValidGrandfathered)]
    [InlineData("Dormant", 0, 0, false,
        AccountOwnershipValidationResult.PrimaryOwnerRequired)]
    [InlineData("Dormant", 1, 2, false,
        AccountOwnershipValidationResult.Valid)]
    [InlineData("Dormant", 2, 0, false,
        AccountOwnershipValidationResult.MultiplePrimaryOwners)]
    [InlineData("Dormant", 1, 4, false,
        AccountOwnershipValidationResult.JointOwnerLimitExceeded)]
    [InlineData("Dormant", 1, 4, true,
        AccountOwnershipValidationResult.ValidGrandfathered)]
    [InlineData("Closed", 0, 0, false,
        AccountOwnershipValidationResult.Valid)]
    [InlineData("Closed", 1, 0, false,
        AccountOwnershipValidationResult.CurrentRelationshipsNotAllowed)]
    [InlineData("Cancelled", 0, 0, false,
        AccountOwnershipValidationResult.Valid)]
    [InlineData("Cancelled", 0, 1, false,
        AccountOwnershipValidationResult.CurrentRelationshipsNotAllowed)]
    public void ValidateCurrent_EnforcesLifecycleRules(
        string status,
        int primaryCount,
        int jointCount,
        bool grandfatheringEstablished,
        AccountOwnershipValidationResult expected)
    {
        BankAccount account =
            AccountOwnershipTestData.CreateAccount(
                status: AccountOwnershipTestData.GetStatus(status));

        CustomerAccount[] relationships =
            AccountOwnershipTestData.CreateRelationships(
                primaryCount,
                jointCount);

        AccountOwnershipValidationResult result =
            AccountOwnershipValidator.ValidateCurrent(
                account,
                relationships,
                AccountOwnershipTestData.CreateRoles(),
                ProductConfigurationTestData.CreateBankConfiguration(),
                AccountOwnershipTestData.EffectiveAt,
                grandfatheringEstablished);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(null, 3, 3,
        AccountOwnershipValidationResult.Valid)]
    [InlineData(null, 2, 3,
        AccountOwnershipValidationResult.JointOwnerLimitExceeded)]
    [InlineData(null, 0, 1,
        AccountOwnershipValidationResult.JointOwnerLimitExceeded)]
    [InlineData(0, 3, 0,
        AccountOwnershipValidationResult.Valid)]
    [InlineData(0, 3, 1,
        AccountOwnershipValidationResult.JointOwnerLimitExceeded)]
    [InlineData(5, 3, 5,
        AccountOwnershipValidationResult.Valid)]
    [InlineData(5, 3, 6,
        AccountOwnershipValidationResult.JointOwnerLimitExceeded)]
    public void ValidateCurrent_UsesResolvedJointOwnerLimit(
        int? productLimit,
        int bankLimit,
        int jointCount,
        AccountOwnershipValidationResult expected)
    {
        BankAccount account =
            AccountOwnershipTestData.CreateAccount(
                maxJointOwners: productLimit);

        AccountOwnershipValidationResult result =
            AccountOwnershipValidator.ValidateCurrent(
                account,
                AccountOwnershipTestData.CreateRelationships(
                    primaryCount: 1,
                    jointCount: jointCount),
                AccountOwnershipTestData.CreateRoles(),
                ProductConfigurationTestData.CreateBankConfiguration(
                    defaultMaxJointOwners: bankLimit),
                AccountOwnershipTestData.EffectiveAt,
                grandfatheringEstablished: false);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void ValidateCurrent_NonOwnersDoNotConsumeJointOwnerLimit()
    {
        BankAccount account =
            AccountOwnershipTestData.CreateAccount(
                maxJointOwners: 0);

        CustomerAccount[] relationships =
            AccountOwnershipTestData.CreateRelationships(
                primaryCount: 1,
                jointCount: 0,
                nonOwnerCount: 5);

        AccountOwnershipValidationResult result =
            AccountOwnershipValidator.ValidateCurrent(
                account,
                relationships,
                AccountOwnershipTestData.CreateRoles(),
                ProductConfigurationTestData.CreateBankConfiguration(),
                AccountOwnershipTestData.EffectiveAt,
                grandfatheringEstablished: false);

        Assert.Equal(
            AccountOwnershipValidationResult.Valid,
            result);
    }

    [Fact]
    public void ValidateCurrent_CountsDifferentJointRoleVariants()
    {
        BankAccount account =
            AccountOwnershipTestData.CreateAccount(
                maxJointOwners: 1);

        CustomerAccount[] relationships =
        [
            AccountOwnershipTestData.CreateRelationship(
                1L,
                AccountOwnershipTestData.PrimaryRoleId),
            AccountOwnershipTestData.CreateRelationship(
                2L,
                AccountOwnershipTestData.JointRoleId),
            AccountOwnershipTestData.CreateRelationship(
                3L,
                AccountOwnershipTestData.AlternateJointRoleId)
        ];

        AccountOwnershipValidationResult result =
            AccountOwnershipValidator.ValidateCurrent(
                account,
                relationships,
                AccountOwnershipTestData.CreateRoles(),
                ProductConfigurationTestData.CreateBankConfiguration(),
                AccountOwnershipTestData.EffectiveAt,
                grandfatheringEstablished: false);

        Assert.Equal(
            AccountOwnershipValidationResult.JointOwnerLimitExceeded,
            result);
    }

    [Fact]
    public void ValidateCurrent_RetainsExistingNonAssignableRole()
    {
        CustomerAccount[] relationships =
        [
            AccountOwnershipTestData.CreateRelationship(
                1L,
                AccountOwnershipTestData.PrimaryRoleId),
            AccountOwnershipTestData.CreateRelationship(
                2L,
                AccountOwnershipTestData.RetiredJointRoleId)
        ];

        AccountOwnershipValidationResult result =
            AccountOwnershipValidator.ValidateCurrent(
                AccountOwnershipTestData.CreateAccount(),
                relationships,
                AccountOwnershipTestData.CreateRoles(),
                ProductConfigurationTestData.CreateBankConfiguration(),
                AccountOwnershipTestData.EffectiveAt,
                grandfatheringEstablished: false);

        Assert.Equal(
            AccountOwnershipValidationResult.Valid,
            result);
    }

    [Theory]
    [InlineData(AccountOwnershipTestData.PrimaryBorrowerRoleId)]
    [InlineData(AccountOwnershipTestData.CoBorrowerRoleId)]
    public void ValidateCurrent_RejectsBorrowerRelationships(
        long borrowerRoleId)
    {
        CustomerAccount[] relationships =
        [
            AccountOwnershipTestData.CreateRelationship(
                1L,
                AccountOwnershipTestData.PrimaryRoleId),
            AccountOwnershipTestData.CreateRelationship(
                2L,
                borrowerRoleId)
        ];

        AccountOwnershipValidationResult result =
            AccountOwnershipValidator.ValidateCurrent(
                AccountOwnershipTestData.CreateAccount(),
                relationships,
                AccountOwnershipTestData.CreateRoles(),
                ProductConfigurationTestData.CreateBankConfiguration(),
                AccountOwnershipTestData.EffectiveAt,
                grandfatheringEstablished: false);

        Assert.Equal(
            AccountOwnershipValidationResult.BorrowerRoleNotAllowed,
            result);
    }

    [Fact]
    public void ValidateCurrent_SupportsSavingsOwnership()
    {
        AccountOwnershipValidationResult result =
            AccountOwnershipValidator.ValidateCurrent(
                AccountOwnershipTestData.CreateAccount(
                    accountTypeId: AccountTypeConstants.SavingsId),
                AccountOwnershipTestData.CreateRelationships(1, 2),
                AccountOwnershipTestData.CreateRoles(),
                ProductConfigurationTestData.CreateBankConfiguration(),
                AccountOwnershipTestData.EffectiveAt,
                grandfatheringEstablished: false);

        Assert.Equal(
            AccountOwnershipValidationResult.Valid,
            result);
    }

    [Theory]
    [InlineData(0, 0,
        AccountOwnershipValidationResult.PrimaryOwnerRequired)]
    [InlineData(0, 2,
        AccountOwnershipValidationResult.PrimaryOwnerRequired)]
    [InlineData(1, 0,
        AccountOwnershipValidationResult.Valid)]
    [InlineData(1, 3,
        AccountOwnershipValidationResult.Valid)]
    [InlineData(2, 0,
        AccountOwnershipValidationResult.MultiplePrimaryOwners)]
    [InlineData(1, 4,
        AccountOwnershipValidationResult.JointOwnerLimitExceeded)]
    public void ValidateForOpening_RequiresCompleteOwnership(
        int primaryCount,
        int jointCount,
        AccountOwnershipValidationResult expected)
    {
        BankAccount account =
            AccountOwnershipTestData.CreateAccount(
                status: AccountStatus.Pending);

        AccountOwnershipValidationResult result =
            AccountOwnershipValidator.ValidateForOpening(
                account,
                AccountOwnershipTestData.CreateRelationships(
                    primaryCount,
                    jointCount),
                AccountOwnershipTestData.CreateRoles(),
                ProductConfigurationTestData.CreateBankConfiguration(),
                AccountOwnershipTestData.EffectiveAt);

        Assert.Equal(expected, result);
        Assert.Equal(
            AccountStatusConstants.PendingId,
            account.AccountStatusId);
    }

    [Theory]
    [InlineData("Open")]
    [InlineData("Dormant")]
    [InlineData("Closed")]
    [InlineData("Cancelled")]
    public void ValidateForOpening_RequiresPendingAccount(
        string status)
    {
        AccountOwnershipValidationResult result =
            AccountOwnershipValidator.ValidateForOpening(
                AccountOwnershipTestData.CreateAccount(
                    status: AccountOwnershipTestData.GetStatus(status)),
                AccountOwnershipTestData.CreateRelationships(1, 0),
                AccountOwnershipTestData.CreateRoles(),
                ProductConfigurationTestData.CreateBankConfiguration(),
                AccountOwnershipTestData.EffectiveAt);

        Assert.Equal(
            AccountOwnershipValidationResult.UnsupportedAccountStatus,
            result);
    }

    [Theory]
    [InlineData("Pending", "Cancelled")]
    [InlineData("Open", "Closed")]
    [InlineData("Dormant", "Closed")]
    public void ValidateForTermination_AcceptsEmptyFinalArrangement(
        string currentStatus,
        string targetStatus)
    {
        BankAccount account =
            AccountOwnershipTestData.CreateAccount(
                status: AccountOwnershipTestData.GetStatus(
                    currentStatus));

        AccountOwnershipValidationResult result =
            AccountOwnershipValidator.ValidateForTermination(
                account,
                AccountOwnershipTestData.GetStatus(targetStatus),
                [],
                AccountOwnershipTestData.CreateRoles(),
                AccountOwnershipTestData.EffectiveAt);

        Assert.Equal(
            AccountOwnershipValidationResult.Valid,
            result);

        Assert.Equal(
            AccountOwnershipTestData.GetStatus(currentStatus)
                .AccountStatusId,
            account.AccountStatusId);
    }

    [Theory]
    [InlineData(1, 0, 0)]
    [InlineData(0, 1, 0)]
    [InlineData(0, 0, 1)]
    public void ValidateForTermination_RejectsRemainingRelationships(
        int primaryCount,
        int jointCount,
        int nonOwnerCount)
    {
        AccountOwnershipValidationResult result =
            AccountOwnershipValidator.ValidateForTermination(
                AccountOwnershipTestData.CreateAccount(),
                AccountStatus.Closed,
                AccountOwnershipTestData.CreateRelationships(
                    primaryCount,
                    jointCount,
                    nonOwnerCount),
                AccountOwnershipTestData.CreateRoles(),
                AccountOwnershipTestData.EffectiveAt);

        Assert.Equal(
            AccountOwnershipValidationResult
                .CurrentRelationshipsNotAllowed,
            result);
    }

    [Theory]
    [InlineData("Pending")]
    [InlineData("Open")]
    [InlineData("Dormant")]
    public void ValidateForTermination_RequiresTerminalTarget(
        string targetStatus)
    {
        AccountOwnershipValidationResult result =
            AccountOwnershipValidator.ValidateForTermination(
                AccountOwnershipTestData.CreateAccount(),
                AccountOwnershipTestData.GetStatus(targetStatus),
                [],
                AccountOwnershipTestData.CreateRoles(),
                AccountOwnershipTestData.EffectiveAt);

        Assert.Equal(
            AccountOwnershipValidationResult.UnsupportedAccountStatus,
            result);
    }
}

internal static class AccountOwnershipTestData
{
    internal const long AccountId = 8101L;

    internal const long PrimaryRoleId = 3101L;
    internal const long JointRoleId = 3102L;
    internal const long NonOwnerRoleId = 3103L;
    internal const long PrimaryBorrowerRoleId = 3104L;
    internal const long CoBorrowerRoleId = 3105L;
    internal const long AlternateJointRoleId = 3106L;
    internal const long RetiredJointRoleId = 3107L;

    internal static readonly DateTimeOffset Timestamp =
        CustomerAccountTestData.Timestamp;

    internal static readonly DateTimeOffset EffectiveAt =
        Timestamp.AddDays(1);

    internal static AccountStatus GetStatus(string status)
    {
        return status switch
        {
            "Pending" => AccountStatus.Pending,
            "Open" => AccountStatus.Open,
            "Dormant" => AccountStatus.Dormant,
            "Closed" => AccountStatus.Closed,
            "Cancelled" => AccountStatus.Cancelled,
            _ => throw new ArgumentException(
                "Unsupported test account status.",
                nameof(status))
        };
    }

    internal static BankAccount CreateAccount(
        AccountStatus? status = null,
        int? maxJointOwners = null,
        long accountTypeId = AccountTypeConstants.CheckingId,
        long accountId = AccountId,
        DateTimeOffset? timestamp = null)
    {
        DateTimeOffset effectiveTimestamp =
            timestamp ?? Timestamp;

        AccountProduct product =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 5101L,
                accountTypeId: accountTypeId,
                maxJointOwners: maxJointOwners,
                effectiveFrom: effectiveTimestamp);

        return BankAccount.Reconstitute(
            accountId: accountId,
            accountNumber: "00008101",
            product: product,
            status: status ?? AccountStatus.Open,
            balance: 0m,
            statusEffectiveFrom: effectiveTimestamp,
            productEffectiveFrom: effectiveTimestamp,
            createdAt: effectiveTimestamp,
            updatedAt: effectiveTimestamp);
    }

    internal static CustomerAccount CreateRelationship(
        long customerId,
        long relationshipRoleId = PrimaryRoleId,
        DateTimeOffset? effectiveFrom = null,
        long accountId = AccountId)
    {
        return CustomerAccount.Reconstitute(
            customerId,
            accountId,
            relationshipRoleId,
            effectiveFrom ?? Timestamp);
    }

    internal static CustomerAccount[] CreateRelationships(
        int primaryCount,
        int jointCount,
        int nonOwnerCount = 0)
    {
        List<CustomerAccount> relationships = [];

        long customerId = 4201L;

        for (int index = 0; index < primaryCount; index++)
        {
            relationships.Add(
                CreateRelationship(customerId++, PrimaryRoleId));
        }

        for (int index = 0; index < jointCount; index++)
        {
            relationships.Add(
                CreateRelationship(customerId++, JointRoleId));
        }

        for (int index = 0; index < nonOwnerCount; index++)
        {
            relationships.Add(
                CreateRelationship(customerId++, NonOwnerRoleId));
        }

        return relationships.ToArray();
    }

    internal static RelationshipRole CreateRole(
        long relationshipRoleId,
        bool isPrimaryOwner = false,
        bool isJointOwner = false,
        bool isPrimaryBorrower = false,
        bool isCoBorrower = false,
        bool isAssignable = true,
        DateTimeOffset? timestamp = null)
    {
        DateTimeOffset effectiveTimestamp =
            timestamp ?? Timestamp;

        return RelationshipRole.Reconstitute(
            relationshipRoleId: relationshipRoleId,
            roleCode: $"ROLE-{relationshipRoleId}",
            description: "Synthetic ownership test role",
            effectiveFrom: effectiveTimestamp,
            createdAt: effectiveTimestamp,
            updatedAt: effectiveTimestamp,
            isPrimaryOwner: isPrimaryOwner,
            isJointOwner: isJointOwner,
            isPrimaryBorrower: isPrimaryBorrower,
            isCoBorrower: isCoBorrower,
            canViewBalance: false,
            canViewTransactions: false,
            canDeposit: false,
            canWithdraw: false,
            canTransfer: false,
            canCloseAccount: false,
            canManageSigners: false,
            canManageBeneficiaries: false,
            isAssignable: isAssignable);
    }

    internal static RelationshipRole[] CreateRoles()
    {
        return
        [
            CreateRole(
                PrimaryRoleId,
                isPrimaryOwner: true),

            CreateRole(
                JointRoleId,
                isJointOwner: true),

            CreateRole(NonOwnerRoleId),

            CreateRole(
                PrimaryBorrowerRoleId,
                isPrimaryBorrower: true),

            CreateRole(
                CoBorrowerRoleId,
                isCoBorrower: true),

            CreateRole(
                AlternateJointRoleId,
                isJointOwner: true),

            CreateRole(
                RetiredJointRoleId,
                isJointOwner: true,
                isAssignable: false)
        ];
    }
}

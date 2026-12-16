using System.Reflection;
using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.Services;
using Xunit;

namespace ABS.UnitTests;

public sealed class AccountOwnershipDomainIntegrityTests
{
    [Theory]
    [InlineData(typeof(AccountOwnershipValidator))]
    [InlineData(typeof(AccountOwnershipChangeEvaluator))]
    [InlineData(typeof(ProductReassignmentOwnershipEvaluator))]
    public void OwnershipService_IsPublicStaticClass(
        Type serviceType)
    {
        Assert.True(serviceType.IsPublic);
        Assert.True(serviceType.IsClass);
        Assert.True(serviceType.IsAbstract);
        Assert.True(serviceType.IsSealed);

        Assert.Empty(
            serviceType.GetConstructors(
                BindingFlags.Public |
                BindingFlags.Instance));
    }

    [Theory]
    [InlineData(typeof(AccountOwnershipValidator))]
    [InlineData(typeof(AccountOwnershipChangeEvaluator))]
    [InlineData(typeof(ProductReassignmentOwnershipEvaluator))]
    public void OwnershipService_ExposesNoPublicFieldsOrProperties(
        Type serviceType)
    {
        const BindingFlags flags =
            BindingFlags.Public |
            BindingFlags.Instance |
            BindingFlags.Static |
            BindingFlags.DeclaredOnly;

        Assert.Empty(serviceType.GetFields(flags));
        Assert.Empty(serviceType.GetProperties(flags));
        Assert.Empty(serviceType.GetEvents(flags));
    }

    [Fact]
    public void AccountOwnershipValidator_ExposesOnlyApprovedOperations()
    {
        AssertPublicOperations(
            typeof(AccountOwnershipValidator),
            nameof(AccountOwnershipValidator.ValidateCurrent),
            nameof(AccountOwnershipValidator.ValidateForOpening),
            nameof(AccountOwnershipValidator.ValidateForTermination));
    }

    [Fact]
    public void AccountOwnershipChangeEvaluator_ExposesOnlyApprovedOperations()
    {
        AssertPublicOperations(
            typeof(AccountOwnershipChangeEvaluator),
            nameof(AccountOwnershipChangeEvaluator.EvaluateChange),
            nameof(AccountOwnershipChangeEvaluator.EvaluatePrimaryOwnerReassignment));
    }

    [Fact]
    public void ProductReassignmentOwnershipEvaluator_ExposesOnlyApprovedOperation()
    {
        AssertPublicOperations(
            typeof(ProductReassignmentOwnershipEvaluator),
            nameof(ProductReassignmentOwnershipEvaluator.Evaluate));
    }

    [Fact]
    public void ValidateCurrent_RequiresExplicitGrandfatheringEvidence()
    {
        AssertMethodSignature(
            typeof(AccountOwnershipValidator),
            nameof(AccountOwnershipValidator.ValidateCurrent),
            ("account", typeof(BankAccount)),
            ("relationships", typeof(IReadOnlyCollection<CustomerAccount>)),
            ("relationshipRoles", typeof(IReadOnlyCollection<RelationshipRole>)),
            ("bankConfiguration", typeof(BankConfiguration)),
            ("effectiveAt", typeof(DateTimeOffset)),
            ("grandfatheringEstablished", typeof(bool)));
    }

    [Fact]
    public void ValidateForOpening_DoesNotAcceptGrandfatheringEvidence()
    {
        AssertMethodSignature(
            typeof(AccountOwnershipValidator),
            nameof(AccountOwnershipValidator.ValidateForOpening),
            ("account", typeof(BankAccount)),
            ("relationships", typeof(IReadOnlyCollection<CustomerAccount>)),
            ("relationshipRoles", typeof(IReadOnlyCollection<RelationshipRole>)),
            ("bankConfiguration", typeof(BankConfiguration)),
            ("effectiveAt", typeof(DateTimeOffset)));
    }

    [Fact]
    public void ValidateForTermination_HasApprovedSignature()
    {
        AssertMethodSignature(
            typeof(AccountOwnershipValidator),
            nameof(AccountOwnershipValidator.ValidateForTermination),
            ("account", typeof(BankAccount)),
            ("targetStatus", typeof(AccountStatus)),
            ("proposedRelationships", typeof(IReadOnlyCollection<CustomerAccount>)),
            ("relationshipRoles", typeof(IReadOnlyCollection<RelationshipRole>)),
            ("effectiveAt", typeof(DateTimeOffset)));
    }

    [Theory]
    [InlineData(nameof(AccountOwnershipChangeEvaluator.EvaluateChange))]
    [InlineData(nameof(AccountOwnershipChangeEvaluator.EvaluatePrimaryOwnerReassignment))]
    public void OwnershipChangeOperation_RequiresCurrentAndProposedRelationships(
        string methodName)
    {
        AssertMethodSignature(
            typeof(AccountOwnershipChangeEvaluator),
            methodName,
            ("account", typeof(BankAccount)),
            ("currentRelationships", typeof(IReadOnlyCollection<CustomerAccount>)),
            ("proposedRelationships", typeof(IReadOnlyCollection<CustomerAccount>)),
            ("relationshipRoles", typeof(IReadOnlyCollection<RelationshipRole>)),
            ("bankConfiguration", typeof(BankConfiguration)),
            ("effectiveAt", typeof(DateTimeOffset)),
            ("grandfatheringEstablished", typeof(bool)));
    }

    [Fact]
    public void ProductReassignmentOwnershipEvaluator_DoesNotAcceptGrandfatheringEvidence()
    {
        AssertMethodSignature(
            typeof(ProductReassignmentOwnershipEvaluator),
            nameof(ProductReassignmentOwnershipEvaluator.Evaluate),
            ("account", typeof(BankAccount)),
            ("destinationProduct", typeof(AccountProduct)),
            ("relationships", typeof(IReadOnlyCollection<CustomerAccount>)),
            ("relationshipRoles", typeof(IReadOnlyCollection<RelationshipRole>)),
            ("bankConfiguration", typeof(BankConfiguration)),
            ("effectiveAt", typeof(DateTimeOffset)));
    }

    [Fact]
    public void AccountOwnershipSnapshot_RemainsInternalImplementationDetail()
    {
        Type? snapshotType =
            typeof(AccountOwnershipValidator)
                .Assembly
                .GetType(
                    "ABS.Domain.Services.AccountOwnershipSnapshot");

        Assert.NotNull(snapshotType);

        Assert.True(snapshotType.IsClass);
        Assert.True(snapshotType.IsSealed);
        Assert.True(snapshotType.IsNotPublic);
        Assert.False(snapshotType.IsVisible);

        Assert.Empty(
            snapshotType.GetConstructors(
                BindingFlags.Public |
                BindingFlags.Instance));
    }

    [Fact]
    public void AccountOwnershipValidationResult_DefaultIsNotEvaluated()
    {
        Assert.Equal(
            AccountOwnershipValidationResult.NotEvaluated,
            default(AccountOwnershipValidationResult));

        Assert.NotEqual(
            AccountOwnershipValidationResult.Valid,
            default(AccountOwnershipValidationResult));

        Assert.NotEqual(
            AccountOwnershipValidationResult.ValidGrandfathered,
            default(AccountOwnershipValidationResult));
    }

    [Fact]
    public void AccountOwnershipValidationResult_IsNotFlagsEnum()
    {
        Type resultType =
            typeof(AccountOwnershipValidationResult);

        Assert.True(resultType.IsEnum);

        Assert.Equal(
            typeof(int),
            Enum.GetUnderlyingType(resultType));

        Assert.False(
            resultType.IsDefined(
                typeof(FlagsAttribute),
                inherit: false));
    }

    [Fact]
    public void AccountOwnershipValidationResult_HasOnlyApprovedMembers()
    {
        string[] expectedNames =
        [
            "NotEvaluated",
            "Valid",
            "ValidGrandfathered",
            "UnsupportedAccountType",
            "UnsupportedAccountStatus",
            "PrimaryOwnerRequired",
            "MultiplePrimaryOwners",
            "JointOwnerLimitExceeded",
            "BorrowerRoleNotAllowed",
            "RelationshipRoleNotAssignable",
            "GrandfatheredOwnershipExpansionNotAllowed",
            "CurrentOwnershipInvalid",
            "PrimaryOwnerUnchanged",
            "CurrentRelationshipsNotAllowed",
            "InvalidEffectiveTimestamp"
        ];

        Assert.Equal(
            expectedNames,
            Enum.GetNames<AccountOwnershipValidationResult>());
    }

    [Theory]
    [InlineData(AccountOwnershipValidationResult.NotEvaluated, 0)]
    [InlineData(AccountOwnershipValidationResult.Valid, 1)]
    [InlineData(AccountOwnershipValidationResult.ValidGrandfathered, 2)]
    [InlineData(AccountOwnershipValidationResult.UnsupportedAccountType, 3)]
    [InlineData(AccountOwnershipValidationResult.UnsupportedAccountStatus, 4)]
    [InlineData(AccountOwnershipValidationResult.PrimaryOwnerRequired, 5)]
    [InlineData(AccountOwnershipValidationResult.MultiplePrimaryOwners, 6)]
    [InlineData(AccountOwnershipValidationResult.JointOwnerLimitExceeded, 7)]
    [InlineData(AccountOwnershipValidationResult.BorrowerRoleNotAllowed, 8)]
    [InlineData(AccountOwnershipValidationResult.RelationshipRoleNotAssignable, 9)]
    [InlineData(AccountOwnershipValidationResult.GrandfatheredOwnershipExpansionNotAllowed, 10)]
    [InlineData(AccountOwnershipValidationResult.CurrentOwnershipInvalid, 11)]
    [InlineData(AccountOwnershipValidationResult.PrimaryOwnerUnchanged, 12)]
    [InlineData(AccountOwnershipValidationResult.CurrentRelationshipsNotAllowed, 13)]
    [InlineData(AccountOwnershipValidationResult.InvalidEffectiveTimestamp, 14)]
    public void AccountOwnershipValidationResult_HasStableNumericValues(
        AccountOwnershipValidationResult result,
        int expectedValue)
    {
        Assert.Equal(expectedValue, (int)result);
    }

    private static void AssertPublicOperations(
        Type serviceType,
        params string[] expectedNames)
    {
        MethodInfo[] methods =
            serviceType.GetMethods(
                BindingFlags.Public |
                BindingFlags.Static |
                BindingFlags.Instance |
                BindingFlags.DeclaredOnly);

        Assert.Equal(
            expectedNames.OrderBy(name => name, StringComparer.Ordinal).ToArray(),
            methods
                .Select(method => method.Name)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray());

        Assert.All(
            methods,
            method =>
            {
                Assert.True(method.IsStatic);

                Assert.False(method.IsGenericMethod);

                Assert.Equal(
                    typeof(AccountOwnershipValidationResult),
                    method.ReturnType);
            });
    }

    private static void AssertMethodSignature(
        Type serviceType,
        string methodName,
        params (string Name, Type Type)[] expectedParameters)
    {
        MethodInfo[] methods =
            serviceType.GetMethods(
                BindingFlags.Public |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly);

        MethodInfo method =
            Assert.Single(
                methods,
                candidate => candidate.Name == methodName);

        Assert.Equal(
            typeof(AccountOwnershipValidationResult),
            method.ReturnType);

        ParameterInfo[] parameters =
            method.GetParameters();

        Assert.Equal(
            expectedParameters.Length,
            parameters.Length);

        for (int index = 0; index < parameters.Length; index++)
        {
            ParameterInfo parameter = parameters[index];

            Assert.Equal(
                expectedParameters[index].Name,
                parameter.Name);

            Assert.Equal(
                expectedParameters[index].Type,
                parameter.ParameterType);

            Assert.False(parameter.IsOptional);
            Assert.False(parameter.HasDefaultValue);
            Assert.False(parameter.IsOut);
            Assert.False(parameter.ParameterType.IsByRef);
        }
    }
}

using System.Reflection;
using ABS.Domain.Entities;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public class AccountLifecycleAggregateIntegrityTests
{
    private const BindingFlags PublicInstance =
        BindingFlags.Public |
        BindingFlags.Instance |
        BindingFlags.DeclaredOnly;

    [Theory]
    [InlineData(typeof(BankAccount))]
    [InlineData(typeof(AccountLifecycleChangeContext))]
    [InlineData(typeof(AccountLifecycleRelationshipSnapshot))]
    [InlineData(typeof(AccountLifecycleTransition))]
    [InlineData(typeof(AccountOpeningFundingEvidence))]
    [InlineData(typeof(AccountQualifyingActivityEvidence))]
    [InlineData(typeof(AccountReactivationReviewEvidence))]
    [InlineData(typeof(AccountClosureFinancialClearance))]
    [InlineData(typeof(AccountClosureRestrictionClearance))]
    [InlineData(typeof(AccountRelationshipArchivalInstruction))]
    public void LifecycleType_IsSealed(
        Type type)
    {
        Assert.True(type.IsSealed);
    }

    [Theory]
    [InlineData(typeof(BankAccount))]
    [InlineData(typeof(AccountLifecycleChangeContext))]
    [InlineData(typeof(AccountLifecycleRelationshipSnapshot))]
    [InlineData(typeof(AccountLifecycleTransition))]
    [InlineData(typeof(AccountOpeningFundingEvidence))]
    [InlineData(typeof(AccountQualifyingActivityEvidence))]
    [InlineData(typeof(AccountReactivationReviewEvidence))]
    [InlineData(typeof(AccountClosureFinancialClearance))]
    [InlineData(typeof(AccountClosureRestrictionClearance))]
    [InlineData(typeof(AccountRelationshipArchivalInstruction))]
    public void LifecycleType_HasNoPublicPropertySetters(
        Type type)
    {
        Assert.All(
            type.GetProperties(PublicInstance),
            property => Assert.Null(
                property.GetSetMethod(nonPublic: false)));
    }

    [Theory]
    [InlineData(typeof(BankAccount))]
    [InlineData(typeof(AccountLifecycleChangeContext))]
    [InlineData(typeof(AccountLifecycleRelationshipSnapshot))]
    [InlineData(typeof(AccountLifecycleTransition))]
    [InlineData(typeof(AccountOpeningFundingEvidence))]
    [InlineData(typeof(AccountQualifyingActivityEvidence))]
    [InlineData(typeof(AccountReactivationReviewEvidence))]
    [InlineData(typeof(AccountClosureFinancialClearance))]
    [InlineData(typeof(AccountClosureRestrictionClearance))]
    [InlineData(typeof(AccountRelationshipArchivalInstruction))]
    public void LifecycleType_HasNoPublicInstanceFields(
        Type type)
    {
        Assert.Empty(
            type.GetFields(PublicInstance));
    }

    [Theory]
    [InlineData(typeof(BankAccount))]
    [InlineData(typeof(AccountLifecycleTransition))]
    [InlineData(typeof(AccountRelationshipArchivalInstruction))]
    public void ControlledLifecycleType_HasNoPublicConstructor(
        Type type)
    {
        Assert.Empty(
            type.GetConstructors(
                BindingFlags.Public |
                BindingFlags.Instance));
    }

    [Theory]
    [InlineData(typeof(AccountLifecycleTransition))]
    [InlineData(typeof(AccountRelationshipArchivalInstruction))]
    public void LifecycleResult_UsesInternalConstructor(
        Type type)
    {
        ConstructorInfo constructor =
            Assert.Single(
                type.GetConstructors(
                    BindingFlags.NonPublic |
                    BindingFlags.Instance));

        Assert.True(constructor.IsAssembly);
    }

    [Theory]
    [InlineData(typeof(AccountLifecycleChangeContext))]
    [InlineData(typeof(AccountLifecycleRelationshipSnapshot))]
    [InlineData(typeof(AccountOpeningFundingEvidence))]
    [InlineData(typeof(AccountQualifyingActivityEvidence))]
    [InlineData(typeof(AccountReactivationReviewEvidence))]
    [InlineData(typeof(AccountClosureFinancialClearance))]
    [InlineData(typeof(AccountClosureRestrictionClearance))]
    public void LifecycleInput_RequiresExplicitConstructorArguments(
        Type type)
    {
        ConstructorInfo constructor =
            Assert.Single(
                type.GetConstructors(
                    BindingFlags.Public |
                    BindingFlags.Instance));

        Assert.All(
            constructor.GetParameters(),
            parameter =>
            {
                Assert.False(parameter.IsOptional);
                Assert.False(parameter.HasDefaultValue);
                Assert.False(parameter.IsOut);
                Assert.False(parameter.ParameterType.IsByRef);
            });
    }

    [Fact]
    public void BankAccount_HasOnlyApprovedPublicFactories()
    {
        MethodInfo[] factories =
            typeof(BankAccount).GetMethods(
                BindingFlags.Public |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly);

        Assert.Equal(
            new[] { "Create", "Reconstitute" },
            factories
                .Select(method => method.Name)
                .OrderBy(
                    name => name,
                    StringComparer.Ordinal)
                .ToArray());

        Assert.All(
            factories,
            factory => Assert.Equal(
                typeof(BankAccount),
                factory.ReturnType));
    }

    [Fact]
    public void BankAccount_HasOnlyApprovedPublicOperations()
    {
        string[] actualOperations =
            typeof(BankAccount)
                .GetMethods(PublicInstance)
                .Where(method => !method.IsSpecialName)
                .Select(method => method.Name)
                .OrderBy(
                    name => name,
                    StringComparer.Ordinal)
                .ToArray();

        string[] expectedOperations =
        [
            "Cancel",
            "Close",
            "Deposit",
            "MarkDormant",
            "OpenAccount",
            "Reactivate"
        ];

        Assert.Equal(
            expectedOperations,
            actualOperations);
    }

    [Theory]
    [InlineData("OpenAccount")]
    [InlineData("MarkDormant")]
    [InlineData("Reactivate")]
    [InlineData("Close")]
    [InlineData("Cancel")]
    public void BankAccount_LifecycleMethodMatchesApprovedContract(
        string methodName)
    {
        MethodInfo method =
            typeof(BankAccount).GetMethod(
                methodName,
                PublicInstance)!;

        Assert.Equal(
            typeof(AccountLifecycleTransition),
            method.ReturnType);

        (string Name, Type Type)[] expected =
            methodName switch
            {
                "OpenAccount" =>
                [
                    (
                        "relationshipSnapshot",
                        typeof(AccountLifecycleRelationshipSnapshot)
                    ),
                    (
                        "customers",
                        typeof(IReadOnlyCollection<Customer>)
                    ),
                    (
                        "relationshipRoles",
                        typeof(IReadOnlyCollection<RelationshipRole>)
                    ),
                    (
                        "bankConfiguration",
                        typeof(BankConfiguration)
                    ),
                    (
                        "fundingEvidence",
                        typeof(AccountOpeningFundingEvidence)
                    ),
                    (
                        "changeContext",
                        typeof(AccountLifecycleChangeContext)
                    )
                ],

                "MarkDormant" =>
                [
                    (
                        "relationshipSnapshot",
                        typeof(AccountLifecycleRelationshipSnapshot)
                    ),
                    (
                        "relationshipRoles",
                        typeof(IReadOnlyCollection<RelationshipRole>)
                    ),
                    (
                        "bankConfiguration",
                        typeof(BankConfiguration)
                    ),
                    (
                        "activityEvidence",
                        typeof(AccountQualifyingActivityEvidence)
                    ),
                    ("grandfatheringEstablished", typeof(bool)),
                    (
                        "changeContext",
                        typeof(AccountLifecycleChangeContext)
                    )
                ],

                "Reactivate" =>
                [
                    (
                        "relationshipSnapshot",
                        typeof(AccountLifecycleRelationshipSnapshot)
                    ),
                    (
                        "relationshipRoles",
                        typeof(IReadOnlyCollection<RelationshipRole>)
                    ),
                    (
                        "bankConfiguration",
                        typeof(BankConfiguration)
                    ),
                    (
                        "reviewEvidence",
                        typeof(AccountReactivationReviewEvidence)
                    ),
                    ("grandfatheringEstablished", typeof(bool)),
                    (
                        "changeContext",
                        typeof(AccountLifecycleChangeContext)
                    )
                ],

                "Close" or "Cancel" =>
                [
                    (
                        "relationshipSnapshot",
                        typeof(AccountLifecycleRelationshipSnapshot)
                    ),
                    (
                        "financialClearance",
                        typeof(AccountClosureFinancialClearance)
                    ),
                    (
                        "restrictionClearance",
                        typeof(AccountClosureRestrictionClearance)
                    ),
                    (
                        "changeContext",
                        typeof(AccountLifecycleChangeContext)
                    )
                ],

                _ => throw new ArgumentOutOfRangeException(
                    nameof(methodName))
            };

        ParameterInfo[] parameters =
            method.GetParameters();

        Assert.Equal(
            expected.Length,
            parameters.Length);

        for (int index = 0; index < parameters.Length; index++)
        {
            ParameterInfo parameter = parameters[index];

            Assert.Equal(
                expected[index].Name,
                parameter.Name);

            Assert.Equal(
                expected[index].Type,
                parameter.ParameterType);

            Assert.False(parameter.IsOptional);

            Assert.False(parameter.HasDefaultValue);

            Assert.False(parameter.IsOut);

            Assert.False(parameter.ParameterType.IsByRef);
        }
    }

    [Fact]
    public void Reactivate_ReviewEvidenceIsNullableButNotOptional()
    {
        MethodInfo method =
            typeof(BankAccount).GetMethod(
                "Reactivate",
                PublicInstance)!;

        ParameterInfo reviewParameter =
            method.GetParameters().Single(
                parameter =>
                    parameter.Name == "reviewEvidence");

        var nullabilityContext =
            new NullabilityInfoContext();

        Assert.Equal(
            NullabilityState.Nullable,
            nullabilityContext.Create(reviewParameter).ReadState);

        Assert.False(reviewParameter.IsOptional);
    }

    [Theory]
    [InlineData("ABS.Domain.Validation.AccountLifecycleValidator")]
    [InlineData("ABS.Domain.Validation.AccountLifecycleTransitionPolicy")]
    public void LifecycleValidationComponent_RemainsInternal(
        string typeName)
    {
        Type type =
            typeof(BankAccount).Assembly.GetType(
                typeName,
                throwOnError: true)!;

        Assert.True(type.IsNotPublic);
    }

    [Fact]
    public void LifecycleTransition_ContainsNoMutableAggregateReference()
    {
        Assert.DoesNotContain(
            typeof(AccountLifecycleTransition)
                .GetProperties(PublicInstance),
            property =>
                property.PropertyType == typeof(BankAccount));
    }

    [Fact]
    public void LifecycleTransition_ExposesReadOnlyArchivalContract()
    {
        PropertyInfo property =
            typeof(AccountLifecycleTransition).GetProperty(
                "RelationshipArchivalInstructions")!;

        Assert.Equal(
            typeof(IReadOnlyCollection<
                AccountRelationshipArchivalInstruction>),
            property.PropertyType);

        Assert.Null(
            property.GetSetMethod(nonPublic: false));
    }

    [Fact]
    public void CustomerAccount_HasNoPublicMutationOperations()
    {
        Assert.DoesNotContain(
            typeof(CustomerAccount).GetMethods(PublicInstance),
            method => !method.IsSpecialName);
    }
}

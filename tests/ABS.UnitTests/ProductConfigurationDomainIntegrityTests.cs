using System.Reflection;
using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.Services;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public sealed class ProductConfigurationDomainIntegrityTests
{
    private const BindingFlags DeclaredMembers =
        BindingFlags.Public |
        BindingFlags.NonPublic |
        BindingFlags.Instance |
        BindingFlags.Static |
        BindingFlags.DeclaredOnly;

    [Fact]
    public void EffectiveConfiguration_ExposesOnlyApprovedReadOnlyProperties()
    {
        Type type = typeof(EffectiveProductConfiguration);

        Assert.True(type.IsSealed);
        Assert.True(type.IsClass);
        Assert.False(type.IsAbstract);

        (string Name, Type Type)[] expectedProperties =
        {
            ("MaxJointOwners", typeof(int)),
            ("MaxCoBorrowers", typeof(int)),
            ("DormancyEnabled", typeof(bool)),
            ("DormancyThresholdDays", typeof(int)),
            ("AllowDormantDeposits", typeof(bool)),
            ("RequireDormancyReactivation", typeof(bool))
        };

        PropertyInfo[] properties =
            type.GetProperties(
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly);

        Assert.Equal(
            expectedProperties
                .Select(property => property.Name)
                .OrderBy(name => name, StringComparer.Ordinal),
            properties
                .Select(property => property.Name)
                .OrderBy(name => name, StringComparer.Ordinal));

        foreach (var expected in expectedProperties)
        {
            PropertyInfo property = Assert.Single(
                properties,
                candidate => candidate.Name == expected.Name);

            Assert.Equal(
                expected.Type,
                property.PropertyType);

            Assert.NotNull(property.GetMethod);
            Assert.True(property.GetMethod!.IsPublic);
            Assert.False(property.GetMethod.IsStatic);
            Assert.Null(property.GetSetMethod(nonPublic: true));
            Assert.Empty(property.GetIndexParameters());
        }
    }

    [Fact]
    public void EffectiveConfiguration_HasOnlyPrivateReadOnlyBackingFields()
    {
        FieldInfo[] fields =
            typeof(EffectiveProductConfiguration)
                .GetFields(DeclaredMembers);

        string[] expectedFields =
        {
            "<MaxJointOwners>k__BackingField",
            "<MaxCoBorrowers>k__BackingField",
            "<DormancyEnabled>k__BackingField",
            "<DormancyThresholdDays>k__BackingField",
            "<AllowDormantDeposits>k__BackingField",
            "<RequireDormancyReactivation>k__BackingField"
        };

        Assert.Equal(
            expectedFields.OrderBy(
                name => name,
                StringComparer.Ordinal),
            fields.Select(field => field.Name).OrderBy(
                name => name,
                StringComparer.Ordinal));

        Assert.All(
            fields,
            field =>
            {
                Assert.True(field.IsPrivate);
                Assert.True(field.IsInitOnly);
                Assert.False(field.IsStatic);
            });
    }

    [Fact]
    public void EffectiveConfiguration_HasControlledInternalConstructor()
    {
        Type type = typeof(EffectiveProductConfiguration);

        ConstructorInfo[] constructors =
            type.GetConstructors(DeclaredMembers);

        Assert.Empty(type.GetConstructors());

        ConstructorInfo constructor = Assert.Single(
            constructors,
            candidate => candidate.IsAssembly);

        Assert.All(
            constructors,
            candidate => Assert.True(
                candidate.IsAssembly || candidate.IsPrivate));

        AssertParameters(
            constructor.GetParameters(),
            ("maxJointOwners", typeof(int)),
            ("maxCoBorrowers", typeof(int)),
            ("dormancyEnabled", typeof(bool)),
            ("dormancyThresholdDays", typeof(int)),
            ("allowDormantDeposits", typeof(bool)),
            ("requireDormancyReactivation", typeof(bool)));
    }

    [Theory]
    [InlineData(-1, 2, 365, "maxJointOwners")]
    [InlineData(3, -1, 365, "maxCoBorrowers")]
    [InlineData(3, 2, 0, "dormancyThresholdDays")]
    [InlineData(3, 2, -1, "dormancyThresholdDays")]
    public void EffectiveConfiguration_InternalConstructorRejectsInvalidValues(
        int maxJointOwners,
        int maxCoBorrowers,
        int dormancyThresholdDays,
        string expectedParameterName)
    {
        ConstructorInfo constructor = Assert.Single(
            typeof(EffectiveProductConfiguration)
                .GetConstructors(DeclaredMembers),
            candidate => candidate.IsAssembly);

        object[] arguments =
        {
            maxJointOwners,
            maxCoBorrowers,
            true,
            dormancyThresholdDays,
            false,
            true
        };

        var invocationException =
            Assert.Throws<TargetInvocationException>(
                () => constructor.Invoke(arguments));

        var exception =
            Assert.IsType<ArgumentOutOfRangeException>(
                invocationException.InnerException);

        Assert.Equal(
            expectedParameterName,
            exception.ParamName);
    }

    [Fact]
    public void ConfigurationResolver_ExposesOnlyApprovedServiceContract()
    {
        AssertServiceContract(
            typeof(EffectiveProductConfigurationResolver),
            "Resolve",
            typeof(EffectiveProductConfiguration),
            ("product", typeof(AccountProduct)),
            ("bankConfiguration", typeof(BankConfiguration)),
            ("effectiveAt", typeof(DateTimeOffset)));
    }

    [Fact]
    public void CompatibilityEvaluator_ExposesOnlyApprovedServiceContract()
    {
        AssertServiceContract(
            typeof(ProductReassignmentCompatibilityEvaluator),
            "Evaluate",
            typeof(ProductReassignmentCompatibilityResult),
            ("account", typeof(BankAccount)),
            ("destinationProduct", typeof(AccountProduct)),
            ("effectiveAt", typeof(DateTimeOffset)));
    }

    [Fact]
    public void ImpactEvaluator_ExposesOnlyApprovedServiceContract()
    {
        AssertServiceContract(
            typeof(EffectiveProductConfigurationImpactEvaluator),
            "Compare",
            typeof(EffectiveProductConfigurationChanges),
            ("current", typeof(EffectiveProductConfiguration)),
            ("proposed", typeof(EffectiveProductConfiguration)));
    }

    [Fact]
    public void CompatibilityResult_HasApprovedValuesAndSafeDefault()
    {
        Type type =
            typeof(ProductReassignmentCompatibilityResult);

        Assert.True(type.IsEnum);
        Assert.Equal(typeof(int), Enum.GetUnderlyingType(type));
        Assert.False(type.IsDefined(typeof(FlagsAttribute), false));

        Assert.Equal(
            ProductReassignmentCompatibilityResult.NotEvaluated,
            default(ProductReassignmentCompatibilityResult));

        ProductReassignmentCompatibilityResult[] expected =
        {
            ProductReassignmentCompatibilityResult.NotEvaluated,
            ProductReassignmentCompatibilityResult.Compatible,
            ProductReassignmentCompatibilityResult.SameProduct,
            ProductReassignmentCompatibilityResult.AccountNotOpen,
            ProductReassignmentCompatibilityResult
                .DestinationNotAssignable,
            ProductReassignmentCompatibilityResult
                .CurrentProductNotEffective,
            ProductReassignmentCompatibilityResult
                .DestinationProductNotEffective,
            ProductReassignmentCompatibilityResult.AccountTypeMismatch,
            ProductReassignmentCompatibilityResult.CurrencyMismatch,
            ProductReassignmentCompatibilityResult
                .IndividualCustomersNotAllowed,
            ProductReassignmentCompatibilityResult
                .InsufficientMinimumBalance,
            ProductReassignmentCompatibilityResult
                .EffectiveAtNotAfterCurrentAssignment,
            ProductReassignmentCompatibilityResult
                .EffectiveAtBeforeAccountUpdatedAt
        };

        ProductReassignmentCompatibilityResult[] actual =
            Enum.GetValues<ProductReassignmentCompatibilityResult>();

        Assert.Equal(expected, actual);

        Assert.Equal(
            Enumerable.Range(0, 13),
            actual.Select(value => (int)value));
    }

    [Fact]
    public void ConfigurationChanges_HasApprovedIndependentFlags()
    {
        Type type =
            typeof(EffectiveProductConfigurationChanges);

        Assert.True(type.IsEnum);
        Assert.Equal(typeof(int), Enum.GetUnderlyingType(type));
        Assert.True(type.IsDefined(typeof(FlagsAttribute), false));

        Assert.Equal(
            EffectiveProductConfigurationChanges.None,
            default(EffectiveProductConfigurationChanges));

        EffectiveProductConfigurationChanges[] expected =
        {
            EffectiveProductConfigurationChanges.None,
            EffectiveProductConfigurationChanges.MaxJointOwners,
            EffectiveProductConfigurationChanges.MaxCoBorrowers,
            EffectiveProductConfigurationChanges.DormancyEnabled,
            EffectiveProductConfigurationChanges.DormancyThresholdDays,
            EffectiveProductConfigurationChanges.AllowDormantDeposits,
            EffectiveProductConfigurationChanges
                .RequireDormancyReactivation
        };

        EffectiveProductConfigurationChanges[] actual =
            Enum.GetValues<EffectiveProductConfigurationChanges>();

        Assert.Equal(expected, actual);

        Assert.Equal(
            new[] { 0, 1, 2, 4, 8, 16, 32 },
            actual.Select(value => (int)value));
    }

    [Fact]
    public void DomainAssembly_HasNoApplicationOrInfrastructureDependencies()
    {
        AssemblyName[] references =
            typeof(EffectiveProductConfiguration)
                .Assembly.GetReferencedAssemblies();

        Assert.DoesNotContain(
            references,
            reference =>
                reference.Name is not null &&
                (
                    reference.Name.StartsWith(
                        "ABS.Application",
                        StringComparison.Ordinal) ||

                    reference.Name.StartsWith(
                        "ABS.Infrastructure",
                        StringComparison.Ordinal) ||

                    reference.Name.StartsWith(
                        "ABS.Api",
                        StringComparison.Ordinal) ||

                    reference.Name.StartsWith(
                        "Microsoft.EntityFrameworkCore",
                        StringComparison.Ordinal) ||

                    reference.Name.StartsWith(
                        "Npgsql",
                        StringComparison.Ordinal)
                ));
    }

    private static void AssertServiceContract(
        Type serviceType,
        string methodName,
        Type returnType,
        params (string Name, Type Type)[] expectedParameters)
    {
        Assert.True(serviceType.IsClass);
        Assert.True(serviceType.IsAbstract);
        Assert.True(serviceType.IsSealed);

        Assert.Empty(serviceType.GetConstructors(DeclaredMembers));
        Assert.Empty(serviceType.GetFields(DeclaredMembers));
        Assert.Empty(serviceType.GetProperties(DeclaredMembers));
        Assert.Empty(serviceType.GetEvents(DeclaredMembers));

        MethodInfo[] methods =
            serviceType.GetMethods(
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly);

        MethodInfo method = Assert.Single(methods);

        Assert.Equal(methodName, method.Name);
        Assert.True(method.IsStatic);
        Assert.False(method.IsGenericMethod);
        Assert.Equal(returnType, method.ReturnType);

        AssertParameters(
            method.GetParameters(),
            expectedParameters);
    }

    private static void AssertParameters(
        ParameterInfo[] actual,
        params (string Name, Type Type)[] expected)
    {
        Assert.Equal(expected.Length, actual.Length);

        for (int index = 0; index < actual.Length; index++)
        {
            Assert.Equal(
                expected[index].Name,
                actual[index].Name);

            Assert.Equal(
                expected[index].Type,
                actual[index].ParameterType);

            Assert.False(actual[index].IsOptional);
            Assert.False(actual[index].HasDefaultValue);
            Assert.False(actual[index].IsOut);
            Assert.False(actual[index].ParameterType.IsByRef);
        }
    }
}

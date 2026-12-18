using System.Reflection;
using ABS.Domain.Entities;
using Xunit;

namespace ABS.UnitTests;

public sealed class BankConfigurationAggregateIntegrityTests
{
    private static readonly Type EntityType =
        typeof(BankConfiguration);

    [Fact]
    public void BankConfiguration_IsSealed()
    {
        Assert.True(EntityType.IsSealed);
    }

    [Fact]
    public void BankConfiguration_HasOnlyApprovedInstanceProperties()
    {
        var expectedProperties =
            new Dictionary<string, Type>
            {
                ["BankConfigurationId"] = typeof(long),
                ["BaseCurrency"] = typeof(Currency),
                ["BaseCurrencyId"] = typeof(long),
                ["BaseCurrencyCode"] = typeof(string),
                ["EnabledCurrencies"] =
                    typeof(IReadOnlyList<Currency>),
                ["DefaultMaxJointOwners"] = typeof(int),
                ["DefaultMaxCoBorrowers"] = typeof(int),
                ["DefaultDormancyEnabled"] = typeof(bool),
                ["DefaultDormancyThresholdDays"] = typeof(int),
                ["DefaultAllowDormantDeposits"] = typeof(bool),
                ["DefaultRequireDormancyReactivation"] = typeof(bool),
                ["EffectiveFrom"] = typeof(DateTimeOffset),
                ["CreatedAt"] = typeof(DateTimeOffset),
                ["UpdatedAt"] = typeof(DateTimeOffset)
            };

        PropertyInfo[] properties =
            EntityType.GetProperties(
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.DeclaredOnly);

        Assert.Equal(
            expectedProperties.Count,
            properties.Length);

        foreach (PropertyInfo property in properties)
        {
            Assert.True(
                expectedProperties.ContainsKey(property.Name),
                $"Unexpected property: {property.Name}");

            Assert.Equal(
                expectedProperties[property.Name],
                property.PropertyType);

            Assert.Empty(property.GetIndexParameters());
        }
    }

    [Fact]
    public void BankConfiguration_PropertiesHaveApprovedAccessorVisibility()
    {
        PropertyInfo[] properties =
            EntityType.GetProperties(
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.DeclaredOnly);

        Assert.All(
            properties,
            property =>
            {
                MethodInfo? getter =
                    property.GetGetMethod(nonPublic: true);

                MethodInfo? setter =
                    property.GetSetMethod(nonPublic: true);

                Assert.NotNull(getter);
                Assert.True(getter.IsPublic);

                if (property.Name is
                    "BaseCurrency" or
                    "BaseCurrencyId" or
                    "BaseCurrencyCode" or
                    "EnabledCurrencies")
                {
                    Assert.Null(setter);
                    Assert.False(property.CanWrite);
                }
                else
                {
                    Assert.NotNull(setter);
                    Assert.True(setter.IsPrivate);
                }
            });
    }

    [Fact]
    public void BankConfiguration_HasOnePrivateCompleteStateConstructor()
    {
        ConstructorInfo[] constructors =
            EntityType.GetConstructors(
                BindingFlags.Public |
                BindingFlags.NonPublic |
                BindingFlags.Instance |
                BindingFlags.DeclaredOnly);

        ConstructorInfo constructor =
            Assert.Single(constructors);

        Assert.True(constructor.IsPrivate);

        AssertCompleteStateParameters(
            constructor.GetParameters());
    }

    [Fact]
    public void BankConfiguration_HasOnlyApprovedPublicFactories()
    {
        MethodInfo[] methods =
            EntityType.GetMethods(
                BindingFlags.Public |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly);

        Assert.Equal(
            new[] { "Create", "Reconstitute" },
            methods
                .Select(method => method.Name)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray());

        Assert.All(
            methods,
            method =>
            {
                Assert.Equal(
                    EntityType,
                    method.ReturnType);

                Assert.False(method.IsGenericMethod);
            });
    }

    [Fact]
    public void Create_HasApprovedParameterContractAndDefaults()
    {
        MethodInfo method =
            GetFactory("Create");

        ParameterInfo[] parameters =
            method.GetParameters();

        var expectedParameters =
            new (string Name, Type Type, object? DefaultValue)[]
            {
                ("timestamp", typeof(DateTimeOffset), null),
                ("defaultMaxJointOwners", typeof(int), 3),
                ("defaultMaxCoBorrowers", typeof(int), 3),
                ("defaultDormancyEnabled", typeof(bool), true),
                ("defaultDormancyThresholdDays", typeof(int), 365),
                ("defaultAllowDormantDeposits", typeof(bool), false),
                ("defaultRequireDormancyReactivation", typeof(bool), true)
            };

        Assert.Equal(
            expectedParameters.Length,
            parameters.Length);

        for (int index = 0; index < parameters.Length; index++)
        {
            ParameterInfo parameter =
                parameters[index];

            var expected =
                expectedParameters[index];

            Assert.Equal(
                expected.Name,
                parameter.Name);

            Assert.Equal(
                expected.Type,
                parameter.ParameterType);

            Assert.False(parameter.IsOut);
            Assert.False(parameter.ParameterType.IsByRef);

            if (index == 0)
            {
                Assert.False(parameter.IsOptional);
                Assert.False(parameter.HasDefaultValue);
            }
            else
            {
                Assert.True(parameter.IsOptional);
                Assert.True(parameter.HasDefaultValue);

                Assert.Equal(
                    expected.DefaultValue,
                    parameter.DefaultValue);
            }
        }
    }

    [Fact]
    public void Reconstitute_RequiresAllPersistedStateParameters()
    {
        MethodInfo method =
            GetFactory("Reconstitute");

        AssertCompleteStateParameters(
            method.GetParameters());
    }

    [Fact]
    public void BankConfiguration_HasOnlyApprovedPublicInstanceMethods()
    {
        MethodInfo[] methods =
            EntityType.GetMethods(
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.DeclaredOnly);

        MethodInfo method = Assert.Single(
            methods,
            candidate => !candidate.IsSpecialName);

        Assert.Equal("IsCurrencyEnabled", method.Name);
        Assert.Equal(typeof(bool), method.ReturnType);
        Assert.False(method.IsGenericMethod);

        ParameterInfo parameter =
            Assert.Single(method.GetParameters());

        Assert.Equal("currency", parameter.Name);
        Assert.Equal(typeof(Currency), parameter.ParameterType);
        Assert.False(parameter.IsOptional);
        Assert.False(parameter.HasDefaultValue);
        Assert.False(parameter.IsOut);
        Assert.False(parameter.ParameterType.IsByRef);
    }

    [Fact]
    public void BankConfiguration_HasNoExposedFieldsOrStaticProperties()
    {
        FieldInfo[] publicFields =
            EntityType.GetFields(
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly);

        PropertyInfo[] staticProperties =
            EntityType.GetProperties(
                BindingFlags.Public |
                BindingFlags.NonPublic |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly);

        Assert.Empty(publicFields);
        Assert.Empty(staticProperties);
    }

    [Fact]
    public void BankConfiguration_HasNoStaticConfigurationState()
    {
        FieldInfo[] staticFields =
            EntityType.GetFields(
                BindingFlags.Public |
                BindingFlags.NonPublic |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly);

        Assert.All(
            staticFields,
            field => Assert.True(
                field.IsLiteral,
                $"Unexpected static state: {field.Name}"));
    }

    private static MethodInfo GetFactory(
        string methodName)
    {
        MethodInfo[] methods =
            EntityType.GetMethods(
                BindingFlags.Public |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly);

        return Assert.Single(
            methods,
            method => method.Name == methodName);
    }

    private static void AssertCompleteStateParameters(
        ParameterInfo[] parameters)
    {
        var expectedParameters =
            new (string Name, Type Type)[]
            {
                ("bankConfigurationId", typeof(long)),
                ("defaultMaxJointOwners", typeof(int)),
                ("defaultMaxCoBorrowers", typeof(int)),
                ("defaultDormancyEnabled", typeof(bool)),
                ("defaultDormancyThresholdDays", typeof(int)),
                ("defaultAllowDormantDeposits", typeof(bool)),
                ("defaultRequireDormancyReactivation", typeof(bool)),
                ("effectiveFrom", typeof(DateTimeOffset)),
                ("createdAt", typeof(DateTimeOffset)),
                ("updatedAt", typeof(DateTimeOffset)),
                ("baseCurrency", typeof(Currency)),
                ("enabledCurrencies",
                    typeof(IReadOnlyList<Currency>))
            };

        Assert.Equal(
            expectedParameters.Length,
            parameters.Length);

        for (int index = 0; index < parameters.Length; index++)
        {
            ParameterInfo parameter =
                parameters[index];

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

using ABS.Domain.Services;
using ABS.Domain.Enums;
using System.Reflection;
using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public sealed partial class MonetaryDomainIntegrityTests
{
    private static readonly Type MoneyType = typeof(Money);

    private const BindingFlags PublicInstance =
        BindingFlags.Public |
        BindingFlags.Instance |
        BindingFlags.DeclaredOnly;

    private const BindingFlags PublicStatic =
        BindingFlags.Public |
        BindingFlags.Static |
        BindingFlags.DeclaredOnly;

    [Fact]
    public void Money_IsSealed()
    {
        Assert.True(MoneyType.IsSealed);
    }

    [Fact]
    public void Money_IsReferenceType()
    {
        Assert.True(MoneyType.IsClass);
        Assert.False(MoneyType.IsValueType);
    }

    [Fact]
    public void Money_InheritsDirectlyFromObject()
    {
        Assert.Equal(typeof(object), MoneyType.BaseType);
    }

    [Fact]
    public void Money_HasNoPublicConstructors()
    {
        ConstructorInfo[] constructors =
            MoneyType.GetConstructors(
                BindingFlags.Public |
                BindingFlags.Instance);

        Assert.Empty(constructors);
    }

    [Fact]
    public void Money_HasExactlyOnePrivateConstructor()
    {
        ConstructorInfo constructor = Assert.Single(
            MoneyType.GetConstructors(
                BindingFlags.NonPublic |
                BindingFlags.Instance));

        Assert.True(constructor.IsPrivate);

        ParameterInfo[] parameters =
            constructor.GetParameters();

        Assert.Equal(
            new[] { typeof(decimal), typeof(Currency) },
            parameters.Select(
                parameter => parameter.ParameterType)
                .ToArray());

        Assert.Equal(
            new[] { "amount", "currency" },
            parameters.Select(
                parameter => parameter.Name)
                .ToArray());
    }

    [Fact]
    public void Money_ExposesOnlyApprovedPublicProperties()
    {
        string[] expectedNames =
        {
            "Amount",
            "Currency",
            "CurrencyId",
            "CurrencyCode"
        };

        string[] actualNames = MoneyType
            .GetProperties(PublicInstance)
            .Select(property => property.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(
            expectedNames
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray(),
            actualNames);
    }

    [Theory]
    [InlineData("Amount", typeof(decimal))]
    [InlineData("Currency", typeof(Currency))]
    [InlineData("CurrencyId", typeof(long))]
    [InlineData("CurrencyCode", typeof(string))]
    public void Money_Property_HasApprovedTypeAndIsReadOnly(
        string propertyName,
        Type expectedType)
    {
        PropertyInfo property = Assert.Single(
            MoneyType.GetProperties(PublicInstance),
            candidate => candidate.Name == propertyName);

        Assert.Equal(expectedType, property.PropertyType);
        Assert.True(property.CanRead);
        Assert.False(property.CanWrite);
        Assert.Null(property.GetSetMethod(nonPublic: true));
    }

    [Fact]
    public void Money_HasNoPublicStaticProperties()
    {
        Assert.Empty(
            MoneyType.GetProperties(PublicStatic));
    }

    [Fact]
    public void Money_HasNoPublicFields()
    {
        Assert.Empty(
            MoneyType.GetFields(
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.Static));
    }

    [Fact]
    public void Money_InstanceFields_ArePrivateAndReadOnly()
    {
        FieldInfo[] fields = MoneyType.GetFields(
            BindingFlags.NonPublic |
            BindingFlags.Instance |
            BindingFlags.DeclaredOnly);

        Assert.Equal(2, fields.Length);

        Assert.All(fields, field =>
        {
            Assert.True(field.IsPrivate);
            Assert.True(field.IsInitOnly);
        });
    }

    [Fact]
    public void Money_ExposesOnlyApprovedStaticMethods()
    {
        string[] expectedNames =
        {
            "Create",
            "Zero"
        };

        string[] actualNames = MoneyType
            .GetMethods(PublicStatic)
            .Where(method => !method.IsSpecialName)
            .Select(method => method.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(expectedNames, actualNames);
    }

    [Fact]
    public void Money_Create_HasApprovedSignature()
    {
        MethodInfo method = Assert.Single(
            MoneyType.GetMethods(PublicStatic),
            candidate => candidate.Name == "Create");

        Assert.Equal(typeof(Money), method.ReturnType);

        ParameterInfo[] parameters =
            method.GetParameters();

        Assert.Equal(
            new[] { typeof(decimal), typeof(Currency) },
            parameters.Select(
                parameter => parameter.ParameterType)
                .ToArray());

        Assert.Equal(
            new[] { "amount", "currency" },
            parameters.Select(
                parameter => parameter.Name)
                .ToArray());

        Assert.All(parameters, parameter =>
        {
            Assert.False(parameter.IsOptional);
            Assert.False(parameter.HasDefaultValue);
        });
    }

    [Fact]
    public void Money_Zero_HasApprovedSignature()
    {
        MethodInfo method = Assert.Single(
            MoneyType.GetMethods(PublicStatic),
            candidate => candidate.Name == "Zero");

        Assert.Equal(typeof(Money), method.ReturnType);

        ParameterInfo parameter = Assert.Single(
            method.GetParameters());

        Assert.Equal(typeof(Currency), parameter.ParameterType);
        Assert.Equal("currency", parameter.Name);
        Assert.False(parameter.IsOptional);
    }

    [Fact]
    public void Money_ExposesOnlyApprovedInstanceMethods()
    {
        string[] expectedNames =
        {
            "Add",
            "CompareTo",
            "Equals",
            "Equals",
            "GetHashCode",
            "Subtract"
        };

        string[] actualNames = MoneyType
            .GetMethods(PublicInstance)
            .Where(method => !method.IsSpecialName)
            .Select(method => method.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(expectedNames, actualNames);
    }

    [Theory]
    [InlineData("Add", typeof(Money))]
    [InlineData("Subtract", typeof(Money))]
    [InlineData("CompareTo", typeof(int))]
    public void Money_ArithmeticMethod_HasApprovedSignature(
        string methodName,
        Type expectedReturnType)
    {
        MethodInfo method = Assert.Single(
            MoneyType.GetMethods(PublicInstance),
            candidate => candidate.Name == methodName);

        Assert.Equal(expectedReturnType, method.ReturnType);

        ParameterInfo parameter = Assert.Single(
            method.GetParameters());

        Assert.Equal(typeof(Money), parameter.ParameterType);
        Assert.Equal("other", parameter.Name);
        Assert.False(parameter.IsOptional);
    }

    [Fact]
    public void Money_HasApprovedEqualityInterfaces()
    {
        Type[] expectedInterfaces =
        {
            typeof(IEquatable<Money>),
            typeof(IComparable<Money>)
        };

        string[] expectedNames = expectedInterfaces
            .Select(type => type.FullName!)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        string[] actualNames = MoneyType
            .GetInterfaces()
            .Select(type => type.FullName!)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(expectedNames, actualNames);
    }

    [Fact]
    public void Money_HasNoConversionOrOperatorOverloads()
    {
        MethodInfo[] operators = MoneyType
            .GetMethods(PublicStatic)
            .Where(method => method.Name.StartsWith(
                "op_",
                StringComparison.Ordinal))
            .ToArray();

        Assert.Empty(operators);
    }

    [Fact]
    public void Money_HasNoPublicEvents()
    {
        Assert.Empty(
            MoneyType.GetEvents(
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.Static));
    }

    [Fact]
    public void MoneyConstants_ExposeOnlyApprovedFields()
    {
        string[] expectedNames =
        {
            "StoragePrecision",
            "StorageScale",
            "MaxIntegerDigits",
            "MaxStorageAmount",
            "MinStorageAmount",
            "ZeroAmount"
        };

        FieldInfo[] fields = typeof(MoneyConstants)
            .GetFields(PublicStatic);

        string[] actualNames = fields
            .Select(field => field.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(
            expectedNames
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray(),
            actualNames);
    }

    [Theory]
    [InlineData("StoragePrecision")]
    [InlineData("StorageScale")]
    [InlineData("MaxIntegerDigits")]
    public void MoneyConstants_IntegerFields_AreCompileTimeConstants(
        string fieldName)
    {
        FieldInfo field = Assert.Single(
            typeof(MoneyConstants).GetFields(PublicStatic),
            candidate => candidate.Name == fieldName);

        Assert.Equal(typeof(int), field.FieldType);
        Assert.True(field.IsLiteral);
        Assert.False(field.IsInitOnly);
    }

    [Theory]
    [InlineData("MaxStorageAmount")]
    [InlineData("MinStorageAmount")]
    [InlineData("ZeroAmount")]
    public void MoneyConstants_DecimalFields_AreImmutable(
        string fieldName)
    {
        FieldInfo field = Assert.Single(
            typeof(MoneyConstants).GetFields(PublicStatic),
            candidate => candidate.Name == fieldName);

        Assert.Equal(typeof(decimal), field.FieldType);

        Assert.True(field.IsLiteral || field.IsInitOnly);
    }

    [Fact]
    public void MoneyConstants_MatchApprovedStoragePrecision()
    {
        Assert.Equal(19, MoneyConstants.StoragePrecision);
        Assert.Equal(4, MoneyConstants.StorageScale);
        Assert.Equal(15, MoneyConstants.MaxIntegerDigits);

        Assert.Equal(
            999_999_999_999_999.9999m,
            MoneyConstants.MaxStorageAmount);

        Assert.Equal(
            -999_999_999_999_999.9999m,
            MoneyConstants.MinStorageAmount);

        Assert.Equal(0m, MoneyConstants.ZeroAmount);
    }

    [Fact]
    public void MonetaryDomain_HasNoInfrastructureDependencies()
    {
        AssemblyName[] references =
            MoneyType.Assembly.GetReferencedAssemblies();

        string[] prohibitedPrefixes =
        {
            "ABS.Application",
            "ABS.Infrastructure",
            "ABS.Api",
            "Microsoft.EntityFrameworkCore",
            "Microsoft.AspNetCore",
            "Npgsql"
        };

        Assert.All(references, reference =>
        {
            string referenceName =
                reference.Name ?? string.Empty;

            Assert.DoesNotContain(
                prohibitedPrefixes,
                prefix => referenceName.StartsWith(
                    prefix,
                    StringComparison.OrdinalIgnoreCase));
        });
    }

    [Fact]
    public void MonetaryRounding_IsStaticClass()
    {
        Type type = typeof(MonetaryRounding);

        Assert.True(type.IsClass);
        Assert.True(type.IsAbstract);
        Assert.True(type.IsSealed);
    }

    [Fact]
    public void MonetaryRounding_HasNoInstanceConstructors()
    {
        Assert.Empty(
            typeof(MonetaryRounding).GetConstructors(
                BindingFlags.Public |
                BindingFlags.NonPublic |
                BindingFlags.Instance));
    }

    [Fact]
    public void MonetaryRounding_HasNoPublicProperties()
    {
        Assert.Empty(
            typeof(MonetaryRounding).GetProperties(
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.Static));
    }

    [Fact]
    public void MonetaryRounding_HasNoPublicFields()
    {
        Assert.Empty(
            typeof(MonetaryRounding).GetFields(
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.Static));
    }

    [Fact]
    public void MonetaryRounding_HasNoMutableState()
    {
        FieldInfo[] fields =
            typeof(MonetaryRounding).GetFields(
                BindingFlags.Public |
                BindingFlags.NonPublic |
                BindingFlags.Instance |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly);

        Assert.All(fields, field =>
        {
            Assert.True(field.IsStatic);
            Assert.True(field.IsLiteral);
        });
    }

    [Fact]
    public void MonetaryRounding_HasNoPublicEvents()
    {
        Assert.Empty(
            typeof(MonetaryRounding).GetEvents(
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.Static));
    }

    [Fact]
    public void MonetaryRounding_ExposesOnlyApprovedPublicMethods()
    {
        string[] actualNames =
            typeof(MonetaryRounding)
                .GetMethods(PublicStatic)
                .Where(method => !method.IsSpecialName)
                .Select(method => method.Name)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();

        Assert.Equal(
            new[] { "Round", "RoundToMoney" },
            actualNames);
    }

    [Fact]
    public void MonetaryRounding_Round_HasApprovedSignature()
    {
        MethodInfo method = Assert.Single(
            typeof(MonetaryRounding).GetMethods(PublicStatic),
            candidate => candidate.Name == "Round");

        Assert.Equal(typeof(decimal), method.ReturnType);

        ParameterInfo[] parameters =
            method.GetParameters();

        Assert.Equal(
            new[]
            {
                typeof(decimal),
                typeof(int),
                typeof(MonetaryRoundingMethod)
            },
            parameters.Select(
                parameter => parameter.ParameterType)
                .ToArray());

        Assert.Equal(
            new[]
            {
                "amount",
                "decimalPlaces",
                "roundingMethod"
            },
            parameters.Select(
                parameter => parameter.Name)
                .ToArray());
    }

    [Fact]
    public void MonetaryRounding_RoundToMoney_HasApprovedSignature()
    {
        MethodInfo method = Assert.Single(
            typeof(MonetaryRounding).GetMethods(PublicStatic),
            candidate => candidate.Name == "RoundToMoney");

        Assert.Equal(typeof(Money), method.ReturnType);

        ParameterInfo[] parameters =
            method.GetParameters();

        Assert.Equal(
            new[]
            {
                typeof(decimal),
                typeof(Currency),
                typeof(MonetaryRoundingMethod)
            },
            parameters.Select(
                parameter => parameter.ParameterType)
                .ToArray());

        Assert.Equal(
            new[]
            {
                "amount",
                "currency",
                "roundingMethod"
            },
            parameters.Select(
                parameter => parameter.Name)
                .ToArray());
    }

    [Theory]
    [InlineData("Round")]
    [InlineData("RoundToMoney")]
    public void MonetaryRounding_AllParametersAreRequired(
        string methodName)
    {
        MethodInfo method = Assert.Single(
            typeof(MonetaryRounding).GetMethods(PublicStatic),
            candidate => candidate.Name == methodName);

        Assert.All(method.GetParameters(), parameter =>
        {
            Assert.False(parameter.IsOptional);
            Assert.False(parameter.HasDefaultValue);
            Assert.False(parameter.IsOut);
            Assert.False(parameter.ParameterType.IsByRef);
        });
    }

    [Fact]
    public void MonetaryRoundingMethod_IsInt32Enum()
    {
        Type type = typeof(MonetaryRoundingMethod);

        Assert.True(type.IsEnum);

        Assert.Equal(
            typeof(int),
            Enum.GetUnderlyingType(type));
    }

    [Fact]
    public void MonetaryRoundingMethod_ExposesOnlyApprovedNames()
    {
        string[] expectedNames =
        {
            "HalfToEven",
            "HalfAwayFromZero",
            "TowardZero",
            "TowardPositiveInfinity",
            "TowardNegativeInfinity"
        };

        string[] actualNames =
            Enum.GetNames<MonetaryRoundingMethod>();

        Assert.Equal(
            expectedNames
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray(),
            actualNames
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray());
    }

    [Theory]
    [InlineData(MonetaryRoundingMethod.HalfToEven, 1)]
    [InlineData(MonetaryRoundingMethod.HalfAwayFromZero, 2)]
    [InlineData(MonetaryRoundingMethod.TowardZero, 3)]
    [InlineData(MonetaryRoundingMethod.TowardPositiveInfinity, 4)]
    [InlineData(MonetaryRoundingMethod.TowardNegativeInfinity, 5)]
    public void MonetaryRoundingMethod_HasStableIdentifier(
        MonetaryRoundingMethod method,
        int expectedIdentifier)
    {
        Assert.Equal(expectedIdentifier, (int)method);
    }

    [Fact]
    public void MonetaryRoundingMethod_DefaultValueIsUndefined()
    {
        MonetaryRoundingMethod method = default;

        Assert.Equal(0, (int)method);
        Assert.False(Enum.IsDefined(method));
    }

    [Fact]
    public void MonetaryRoundingMethod_IsNotFlagsEnum()
    {
        Assert.False(
            typeof(MonetaryRoundingMethod).IsDefined(
                typeof(FlagsAttribute),
                inherit: false));
    }
}
public sealed partial class MonetaryDomainIntegrityTests
{
    [Fact]
    public void MonetaryTotal_IsSealed()
    {
        Assert.True(
            typeof(ABS.Domain.ValueObjects.MonetaryTotal)
                .IsSealed);
    }

    [Fact]
    public void MonetaryTotal_HasNoPublicConstructors()
    {
        Assert.Empty(
            typeof(ABS.Domain.ValueObjects.MonetaryTotal)
                .GetConstructors());
    }

    [Fact]
    public void MonetaryTotal_HasExactlyOnePrivateConstructor()
    {
        var constructors =
            typeof(ABS.Domain.ValueObjects.MonetaryTotal)
                .GetConstructors(
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic);

        var constructor = Assert.Single(constructors);

        Assert.True(constructor.IsPrivate);

        var parameters = constructor.GetParameters();

        Assert.Collection(
            parameters,
            parameter =>
            {
                Assert.Equal("minorUnits", parameter.Name);
                Assert.Equal(
                    typeof(System.Numerics.BigInteger),
                    parameter.ParameterType);
            },
            parameter =>
            {
                Assert.Equal("currency", parameter.Name);
                Assert.Equal(
                    typeof(ABS.Domain.Entities.Currency),
                    parameter.ParameterType);
            });
    }

    [Fact]
    public void MonetaryTotal_ExposesOnlyApprovedProperties()
    {
        Dictionary<string, Type> expected = new()
        {
            ["MinorUnits"] =
                typeof(System.Numerics.BigInteger),

            ["Currency"] =
                typeof(ABS.Domain.Entities.Currency),

            ["CurrencyId"] = typeof(long),

            ["CurrencyCode"] = typeof(string)
        };

        var properties =
            typeof(ABS.Domain.ValueObjects.MonetaryTotal)
                .GetProperties(
                    System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.DeclaredOnly);

        Assert.Equal(expected.Count, properties.Length);

        foreach (var property in properties)
        {
            Assert.True(
                expected.TryGetValue(
                    property.Name,
                    out Type? expectedType));

            Assert.Equal(
                expectedType,
                property.PropertyType);

            Assert.False(property.CanWrite);
        }
    }

    [Fact]
    public void MonetaryTotal_HasNoWritableInstanceFields()
    {
        var fields =
            typeof(ABS.Domain.ValueObjects.MonetaryTotal)
                .GetFields(
                    System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Instance);

        Assert.NotEmpty(fields);

        Assert.All(
            fields,
            field => Assert.True(field.IsInitOnly));
    }

    [Fact]
    public void MonetaryTotal_ImplementsValueEquality()
    {
        Assert.True(
            typeof(IEquatable<
                ABS.Domain.ValueObjects.MonetaryTotal>)
                .IsAssignableFrom(
                    typeof(
                        ABS.Domain.ValueObjects.MonetaryTotal)));
    }

    [Fact]
    public void MonetaryTotal_ExposesOnlyApprovedStaticFactories()
    {
        Type totalType =
            typeof(ABS.Domain.ValueObjects.MonetaryTotal);

        var methods = totalType.GetMethods(
            System.Reflection.BindingFlags.Public |
            System.Reflection.BindingFlags.Static |
            System.Reflection.BindingFlags.DeclaredOnly);

        Assert.Equal(3, methods.Length);

        Assert.Equal(
            new[] { "Create", "FromMoney", "Zero" },
            methods
                .Select(method => method.Name)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray());

        Assert.All(
            methods,
            method => Assert.Equal(
                totalType,
                method.ReturnType));
    }

    [Fact]
    public void MonetaryTotal_Create_HasApprovedSignature()
    {
        Type totalType =
            typeof(ABS.Domain.ValueObjects.MonetaryTotal);

        var method = totalType.GetMethod(
            "Create",
            new[]
            {
                typeof(System.Numerics.BigInteger),
                typeof(ABS.Domain.Entities.Currency)
            });

        Assert.NotNull(method);
        Assert.True(method.IsStatic);
        Assert.Equal(totalType, method.ReturnType);
    }

    [Fact]
    public void MonetaryTotal_FromMoney_HasApprovedSignature()
    {
        Type totalType =
            typeof(ABS.Domain.ValueObjects.MonetaryTotal);

        var method = totalType.GetMethod(
            "FromMoney",
            new[]
            {
                typeof(ABS.Domain.ValueObjects.Money)
            });

        Assert.NotNull(method);
        Assert.True(method.IsStatic);
        Assert.Equal(totalType, method.ReturnType);
    }

    [Fact]
    public void MonetaryTotal_Zero_HasApprovedSignature()
    {
        Type totalType =
            typeof(ABS.Domain.ValueObjects.MonetaryTotal);

        var method = totalType.GetMethod(
            "Zero",
            new[]
            {
                typeof(ABS.Domain.Entities.Currency)
            });

        Assert.NotNull(method);
        Assert.True(method.IsStatic);
        Assert.Equal(totalType, method.ReturnType);
    }

    [Theory]
    [InlineData("Add")]
    [InlineData("Subtract")]
    public void MonetaryTotal_Arithmetic_HasApprovedSignature(
        string methodName)
    {
        Type totalType =
            typeof(ABS.Domain.ValueObjects.MonetaryTotal);

        var method = totalType.GetMethod(
            methodName,
            new[] { totalType });

        Assert.NotNull(method);
        Assert.False(method.IsStatic);
        Assert.Equal(totalType, method.ReturnType);

        var parameter =
            Assert.Single(method.GetParameters());

        Assert.Equal("other", parameter.Name);
    }

    [Fact]
    public void MonetaryTotal_ToDecimal_HasApprovedSignature()
    {
        var method =
            typeof(ABS.Domain.ValueObjects.MonetaryTotal)
                .GetMethod(
                    "ToDecimal",
                    Type.EmptyTypes);

        Assert.NotNull(method);
        Assert.False(method.IsStatic);
        Assert.Equal(typeof(decimal), method.ReturnType);
    }

    [Fact]
    public void MonetaryTotal_HasNoConversionOperators()
    {
        var methods =
            typeof(ABS.Domain.ValueObjects.MonetaryTotal)
                .GetMethods(
                    System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.Static |
                    System.Reflection.BindingFlags.DeclaredOnly);

        Assert.DoesNotContain(
            methods,
            method =>
                method.Name == "op_Implicit" ||
                method.Name == "op_Explicit");
    }

    [Fact]
    public void MonetaryTotal_ExposesOnlyApprovedInstanceMethods()
    {
        var methods =
            typeof(ABS.Domain.ValueObjects.MonetaryTotal)
                .GetMethods(
                    System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.DeclaredOnly)
                .Where(method => !method.IsSpecialName)
                .Select(method => method.Name)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();

        Assert.Equal(
            new[]
            {
                "Add",
                "Equals",
                "Equals",
                "GetHashCode",
                "Subtract",
                "ToDecimal"
            },
            methods);
    }

    [Fact]
    public void MonetaryAggregation_IsStaticClass()
    {
        Type aggregationType =
            typeof(ABS.Domain.Services.MonetaryAggregation);

        Assert.True(aggregationType.IsAbstract);
        Assert.True(aggregationType.IsSealed);
    }

    [Fact]
    public void MonetaryAggregation_HasNoConstructors()
    {
        var constructors =
            typeof(ABS.Domain.Services.MonetaryAggregation)
                .GetConstructors(
                    System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Instance);

        Assert.Empty(constructors);
    }

    [Fact]
    public void MonetaryAggregation_HasNoFields()
    {
        var fields =
            typeof(ABS.Domain.Services.MonetaryAggregation)
                .GetFields(
                    System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Static |
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.DeclaredOnly);

        Assert.Empty(fields);
    }

    [Fact]
    public void MonetaryAggregation_HasNoProperties()
    {
        var properties =
            typeof(ABS.Domain.Services.MonetaryAggregation)
                .GetProperties(
                    System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Static |
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.DeclaredOnly);

        Assert.Empty(properties);
    }

    [Fact]
    public void MonetaryAggregation_ExposesOnlyApprovedMethods()
    {
        var methods =
            typeof(ABS.Domain.Services.MonetaryAggregation)
                .GetMethods(
                    System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.Static |
                    System.Reflection.BindingFlags.DeclaredOnly);

        Assert.Equal(2, methods.Length);

        Assert.Equal(
            new[] { "Sum", "SumByCurrency" },
            methods
                .Select(method => method.Name)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray());
    }

    [Fact]
    public void MonetaryAggregation_Sum_RequiresExplicitCurrency()
    {
        var method =
            typeof(ABS.Domain.Services.MonetaryAggregation)
                .GetMethod(
                    "Sum",
                    new[]
                    {
                        typeof(IEnumerable<
                            ABS.Domain.ValueObjects.Money>),

                        typeof(ABS.Domain.Entities.Currency)
                    });

        Assert.NotNull(method);
        Assert.True(method.IsStatic);

        Assert.Equal(
            typeof(ABS.Domain.ValueObjects.MonetaryTotal),
            method.ReturnType);

        Assert.Collection(
            method.GetParameters(),
            parameter =>
            {
                Assert.Equal("amounts", parameter.Name);
                Assert.False(parameter.IsOptional);
            },
            parameter =>
            {
                Assert.Equal("currency", parameter.Name);
                Assert.False(parameter.IsOptional);
            });
    }

    [Fact]
    public void MonetaryAggregation_SumByCurrency_ReturnsReadOnlyList()
    {
        var method =
            typeof(ABS.Domain.Services.MonetaryAggregation)
                .GetMethod(
                    "SumByCurrency",
                    new[]
                    {
                        typeof(IEnumerable<
                            ABS.Domain.ValueObjects.Money>)
                    });

        Assert.NotNull(method);
        Assert.True(method.IsStatic);

        Assert.Equal(
            typeof(IReadOnlyList<
                ABS.Domain.ValueObjects.MonetaryTotal>),
            method.ReturnType);

        var parameter =
            Assert.Single(method.GetParameters());

        Assert.Equal("amounts", parameter.Name);
        Assert.False(parameter.IsOptional);
    }

    [Fact]
    public void MonetaryAggregation_UsesDomainAssembly()
    {
        Assert.Same(
            typeof(ABS.Domain.ValueObjects.Money).Assembly,
            typeof(ABS.Domain.Services.MonetaryAggregation)
                .Assembly);

        Assert.Same(
            typeof(ABS.Domain.ValueObjects.Money).Assembly,
            typeof(ABS.Domain.ValueObjects.MonetaryTotal)
                .Assembly);
    }

    [Fact]
    public void MonetaryAggregation_DomainHasNoInfrastructureDependencies()
    {
        var references =
            typeof(ABS.Domain.Services.MonetaryAggregation)
                .Assembly
                .GetReferencedAssemblies();

        string[] prohibitedPrefixes =
        {
            "ABS.Api",
            "ABS.Application",
            "ABS.Infrastructure",
            "Microsoft.EntityFrameworkCore",
            "Npgsql",
            "Microsoft.AspNetCore"
        };

        Assert.DoesNotContain(
            references,
            reference => prohibitedPrefixes.Any(
                prefix => reference.Name?.StartsWith(
                    prefix,
                    StringComparison.Ordinal) == true));
    }
}

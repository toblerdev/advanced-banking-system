using System.Reflection;
using ABS.Domain.Entities;
using Xunit;

namespace ABS.UnitTests;

public sealed class CustomerAccountAggregateIntegrityTests
{
    [Fact]
    public void CustomerAccount_IsSealed()
    {
        Assert.True(
            typeof(CustomerAccount).IsSealed);
    }

    [Fact]
    public void CustomerAccount_HasOnlyApprovedPrivateConstructor()
    {
        ConstructorInfo[] constructors =
            typeof(CustomerAccount).GetConstructors(
                BindingFlags.Public |
                BindingFlags.NonPublic |
                BindingFlags.Instance |
                BindingFlags.DeclaredOnly);

        ConstructorInfo constructor =
            Assert.Single(constructors);

        Assert.True(constructor.IsPrivate);

        Type[] expectedParameterTypes =
        {
            typeof(long),
            typeof(long),
            typeof(long),
            typeof(DateTimeOffset)
        };

        Type[] actualParameterTypes =
            constructor.GetParameters()
                .Select(parameter => parameter.ParameterType)
                .ToArray();

        Assert.Equal(
            expectedParameterTypes,
            actualParameterTypes);
    }

    [Fact]
    public void CustomerAccount_HasOnlyApprovedPublicProperties()
    {
        PropertyInfo[] properties =
            typeof(CustomerAccount).GetProperties(
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.DeclaredOnly);

        string[] expectedPropertyNames =
        {
            "AccountId",
            "CustomerId",
            "EffectiveFrom",
            "RelationshipRoleId"
        };

        string[] actualPropertyNames =
            properties
                .Select(property => property.Name)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();

        Assert.Equal(
            expectedPropertyNames,
            actualPropertyNames);

        Assert.Equal(
            typeof(long),
            typeof(CustomerAccount)
                .GetProperty("CustomerId")!
                .PropertyType);

        Assert.Equal(
            typeof(long),
            typeof(CustomerAccount)
                .GetProperty("AccountId")!
                .PropertyType);

        Assert.Equal(
            typeof(long),
            typeof(CustomerAccount)
                .GetProperty("RelationshipRoleId")!
                .PropertyType);

        Assert.Equal(
            typeof(DateTimeOffset),
            typeof(CustomerAccount)
                .GetProperty("EffectiveFrom")!
                .PropertyType);
    }

    [Fact]
    public void CustomerAccount_HasPrivatePropertySetters()
    {
        PropertyInfo[] properties =
            typeof(CustomerAccount).GetProperties(
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.DeclaredOnly);

        Assert.All(
            properties,
            property =>
            {
                Assert.True(
                    property.GetMethod?.IsPublic == true);

                MethodInfo? setter =
                    property.GetSetMethod(nonPublic: true);

                Assert.NotNull(setter);

                Assert.True(setter.IsPrivate);

                Assert.Null(
                    property.GetSetMethod(nonPublic: false));
            });
    }

    [Fact]
    public void CustomerAccount_HasOnlyApprovedPublicFactories()
    {
        MethodInfo[] methods =
            typeof(CustomerAccount).GetMethods(
                BindingFlags.Public |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly);

        string[] expectedFactoryNames =
        {
            "Create",
            "Reconstitute"
        };

        string[] actualFactoryNames =
            methods
                .Select(method => method.Name)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();

        Assert.Equal(
            expectedFactoryNames,
            actualFactoryNames);

        Assert.All(
            methods,
            method =>
            {
                Assert.Equal(
                    typeof(CustomerAccount),
                    method.ReturnType);
            });

        MethodInfo create =
            Assert.Single(
                methods,
                method => method.Name == "Create");

        MethodInfo reconstitute =
            Assert.Single(
                methods,
                method => method.Name == "Reconstitute");

        Type[] expectedCreateParameters =
        {
            typeof(Customer),
            typeof(BankAccount),
            typeof(RelationshipRole),
            typeof(DateTimeOffset)
        };

        Type[] expectedReconstituteParameters =
        {
            typeof(long),
            typeof(long),
            typeof(long),
            typeof(DateTimeOffset)
        };

        Assert.Equal(
            expectedCreateParameters,
            create.GetParameters()
                .Select(parameter => parameter.ParameterType)
                .ToArray());

        Assert.Equal(
            expectedReconstituteParameters,
            reconstitute.GetParameters()
                .Select(parameter => parameter.ParameterType)
                .ToArray());
    }

    [Fact]
    public void CustomerAccount_HasNoPublicMutationMethods()
    {
        MethodInfo[] publicInstanceMethods =
            typeof(CustomerAccount).GetMethods(
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.DeclaredOnly);

        MethodInfo[] ordinaryMethods =
            publicInstanceMethods
                .Where(method => !method.IsSpecialName)
                .ToArray();

        Assert.Empty(ordinaryMethods);
    }

    [Fact]
    public void CustomerAccount_RetainsOnlyApprovedScalarState()
    {
        FieldInfo[] fields =
            typeof(CustomerAccount).GetFields(
                BindingFlags.Public |
                BindingFlags.NonPublic |
                BindingFlags.Instance |
                BindingFlags.DeclaredOnly);

        Assert.Equal(4, fields.Length);

        Assert.Equal(
            3,
            fields.Count(
                field => field.FieldType == typeof(long)));

        Assert.Single(
            fields,
            field => field.FieldType ==
                typeof(DateTimeOffset));

        Assert.All(
            fields,
            field =>
            {
                Assert.True(field.IsPrivate);
            });
    }

    [Fact]
    public void CustomerAccount_HasNoExposedFieldsOrStaticProperties()
    {
        FieldInfo[] publicFields =
            typeof(CustomerAccount).GetFields(
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly);

        PropertyInfo[] publicStaticProperties =
            typeof(CustomerAccount).GetProperties(
                BindingFlags.Public |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly);

        Assert.Empty(publicFields);

        Assert.Empty(publicStaticProperties);
    }
}

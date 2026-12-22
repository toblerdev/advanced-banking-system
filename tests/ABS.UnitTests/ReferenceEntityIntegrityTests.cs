using System.Reflection;
using ABS.Domain.Constants;
using ABS.Domain.Entities;
using Xunit;

namespace ABS.UnitTests;

public class ReferenceEntityIntegrityTests
{
    [Theory]
    [InlineData(typeof(CustomerType))]
    [InlineData(typeof(CustomerStatus))]
    [InlineData(typeof(AccountType))]
    [InlineData(typeof(AccountStatus))]
    [InlineData(typeof(Currency))]
    public void ReferenceEntity_IsSealed(Type entityType)
    {
        Assert.True(entityType.IsSealed);
    }

    [Theory]
    [InlineData(typeof(CustomerType))]
    [InlineData(typeof(CustomerStatus))]
    [InlineData(typeof(AccountType))]
    [InlineData(typeof(AccountStatus))]
    [InlineData(typeof(Currency))]
    public void ReferenceEntity_HasNoPublicConstructors(
        Type entityType)
    {
        ConstructorInfo[] constructors =
            entityType.GetConstructors(
                BindingFlags.Public |
                BindingFlags.Instance);

        Assert.Empty(constructors);
    }

    [Theory]
    [InlineData(typeof(CustomerType))]
    [InlineData(typeof(CustomerStatus))]
    [InlineData(typeof(AccountType))]
    [InlineData(typeof(AccountStatus))]
    [InlineData(typeof(Currency))]
    public void ReferenceEntity_HasNoWritablePublicProperties(
        Type entityType)
    {
        PropertyInfo[] properties =
            entityType.GetProperties(
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.Static);

        Assert.All(properties, property =>
        {
            Assert.False(property.CanWrite);
        });
    }

    [Theory]
    [InlineData(typeof(CustomerTypeConstants),
        "IndividualId", "IndividualCode",
        "OrganizationId", "OrganizationCode")]
    [InlineData(typeof(CustomerStatusConstants),
        "PendingId", "PendingCode",
        "ActiveId", "ActiveCode",
        "InactiveId", "InactiveCode",
        "DeceasedId", "DeceasedCode")]
    [InlineData(typeof(AccountTypeConstants),
        "CheckingId", "CheckingCode",
        "SavingsId", "SavingsCode")]
    [InlineData(typeof(AccountStatusConstants),
        "PendingId", "PendingCode",
        "OpenId", "OpenCode",
        "DormantId", "DormantCode",
        "ClosedId", "ClosedCode",
        "CancelledId", "CancelledCode")]
    [InlineData(typeof(CurrencyConstants),
        "UsdId",
        "UsdCode",
        "UsdNumericCode",
        "UsdName",
        "UsdMinorUnitDigits",
        "EurId",
        "EurCode",
        "EurNumericCode",
        "EurName",
        "EurMinorUnitDigits",
        "JpyId",
        "JpyCode",
        "JpyNumericCode",
        "JpyName",
        "JpyMinorUnitDigits",
        "KwdId",
        "KwdCode",
        "KwdNumericCode",
        "KwdName",
        "KwdMinorUnitDigits",
        "CurrencyCodeLength",
        "CurrencyNumericCodeLength",
        "MaxCurrencyNameLength",
        "MinMinorUnitDigits",
        "MaxMinorUnitDigits")]
    public void ReferenceConstants_ContainOnlyApprovedFields(
        Type constantsType,
        params string[] expectedNames)
    {
        FieldInfo[] fields =
            constantsType.GetFields(
                BindingFlags.Public |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly);

        Assert.All(fields, field =>
        {
            Assert.True(field.IsLiteral);
            Assert.False(field.IsInitOnly);
        });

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
    [InlineData(typeof(CustomerType),
        "Individual", "Organization")]
    [InlineData(typeof(CustomerStatus),
        "Pending", "Active", "Inactive", "Deceased")]
    [InlineData(typeof(AccountType))]
    [InlineData(typeof(AccountStatus),
        "Pending", "Open", "Dormant", "Closed", "Cancelled")]
    [InlineData(typeof(Currency))]
    public void ReferenceEntity_ExposesOnlyApprovedStaticProperties(
        Type entityType,
        params string[] expectedNames)
    {
        string[] actualNames = entityType
            .GetProperties(
                BindingFlags.Public |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly)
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
    [InlineData(typeof(CustomerType))]
    [InlineData(typeof(CustomerStatus))]
    [InlineData(typeof(AccountType),
        "CreateChecking", "CreateSavings")]
    [InlineData(typeof(AccountStatus))]
    [InlineData(typeof(Currency),
        "CreateUsd", "Reconstitute", "Resolve")]
    public void ReferenceEntity_ExposesOnlyApprovedStaticMethods(
        Type entityType,
        params string[] expectedNames)
    {
        string[] actualNames = entityType
            .GetMethods(
                BindingFlags.Public |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly)
            .Where(method => !method.IsSpecialName)
            .Select(method => method.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(
            expectedNames
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray(),
            actualNames);
    }

    [Fact]
    public void Currency_HasExactlyOnePrivateConstructor()
    {
        ConstructorInfo constructor = Assert.Single(
            typeof(Currency).GetConstructors(
                BindingFlags.Public |
                BindingFlags.NonPublic |
                BindingFlags.Instance));

        Assert.True(constructor.IsPrivate);
    }

    [Fact]
    public void Currency_ExposesOnlyApprovedInstanceProperties()
    {
        Dictionary<string, Type> expectedProperties = new()
        {
            ["CurrencyId"] = typeof(long),
            ["CurrencyCode"] = typeof(string),
            ["CurrencyNumericCode"] = typeof(string),
            ["CurrencyName"] = typeof(string),
            ["MinorUnitDigits"] = typeof(int),
            ["IsSupported"] = typeof(bool),
            ["IsActive"] = typeof(bool),
            ["CreatedAt"] = typeof(DateTimeOffset),
            ["UpdatedAt"] = typeof(DateTimeOffset)
        };

        PropertyInfo[] actualProperties =
            typeof(Currency).GetProperties(
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.DeclaredOnly);

        Assert.Equal(
            expectedProperties.Count,
            actualProperties.Length);

        Assert.All(actualProperties, property =>
        {
            Assert.True(
                expectedProperties.ContainsKey(property.Name));

            Assert.Equal(
                expectedProperties[property.Name],
                property.PropertyType);

            Assert.True(property.CanRead);
            Assert.False(property.CanWrite);
            Assert.NotNull(property.GetMethod);
            Assert.True(property.GetMethod!.IsPublic);
            Assert.Empty(property.GetIndexParameters());
        });
    }

    [Fact]
    public void Currency_StaticFactories_HaveApprovedSignatures()
    {
        MethodInfo createUsd = Assert.Single(
            typeof(Currency)
                .GetMethods(
                    BindingFlags.Public |
                    BindingFlags.Static |
                    BindingFlags.DeclaredOnly),
                method => method.Name == "CreateUsd");

        Assert.Equal(typeof(Currency), createUsd.ReturnType);
        Assert.False(createUsd.IsGenericMethod);

        ParameterInfo createParameter = Assert.Single(
            createUsd.GetParameters());

        Assert.Equal(
            typeof(DateTimeOffset),
            createParameter.ParameterType);

        Assert.Equal("timestamp", createParameter.Name);
        Assert.False(createParameter.IsOptional);

        MethodInfo resolve = Assert.Single(
            typeof(Currency)
                .GetMethods(
                    BindingFlags.Public |
                    BindingFlags.Static |
                    BindingFlags.DeclaredOnly),
                method => method.Name == "Resolve");

        Assert.Equal(typeof(Currency), resolve.ReturnType);
        Assert.False(resolve.IsGenericMethod);

        ParameterInfo[] resolveParameters =
            resolve.GetParameters();

        Assert.Equal(2, resolveParameters.Length);

        Assert.Equal(
            typeof(string),
            resolveParameters[0].ParameterType);

        Assert.Equal(
            "currencyCode",
            resolveParameters[0].Name);

        Assert.Equal(
            typeof(DateTimeOffset),
            resolveParameters[1].ParameterType);

        Assert.Equal(
            "timestamp",
            resolveParameters[1].Name);

        Assert.All(resolveParameters, parameter =>
        {
            Assert.False(parameter.IsOptional);
        });
    }

    [Fact]
    public void Currency_ExposesOnlyApprovedInstanceMethods()
    {
        MethodInfo method = Assert.Single(
            typeof(Currency)
                .GetMethods(
                    BindingFlags.Public |
                    BindingFlags.Instance |
                    BindingFlags.DeclaredOnly),
                method => !method.IsSpecialName);

        Assert.Equal("HasSameDefinition", method.Name);
        Assert.Equal(typeof(bool), method.ReturnType);
        Assert.False(method.IsGenericMethod);

        ParameterInfo parameter = Assert.Single(
            method.GetParameters());

        Assert.Equal(
            typeof(Currency),
            parameter.ParameterType);

        Assert.Equal("other", parameter.Name);
        Assert.False(parameter.IsOptional);
    }

    [Fact]
    public void CurrencyConstants_HaveApprovedFieldTypes()
    {
        Type constantsType = typeof(CurrencyConstants);

        Assert.True(constantsType.IsAbstract);
        Assert.True(constantsType.IsSealed);

        Dictionary<string, Type> expectedFields = new()
        {
            ["UsdId"] = typeof(long),
            ["UsdCode"] = typeof(string),
            ["UsdNumericCode"] = typeof(string),
            ["UsdName"] = typeof(string),
            ["UsdMinorUnitDigits"] = typeof(int),
            ["EurId"] = typeof(long),
            ["EurCode"] = typeof(string),
            ["EurNumericCode"] = typeof(string),
            ["EurName"] = typeof(string),
            ["EurMinorUnitDigits"] = typeof(int),
            ["JpyId"] = typeof(long),
            ["JpyCode"] = typeof(string),
            ["JpyNumericCode"] = typeof(string),
            ["JpyName"] = typeof(string),
            ["JpyMinorUnitDigits"] = typeof(int),
            ["KwdId"] = typeof(long),
            ["KwdCode"] = typeof(string),
            ["KwdNumericCode"] = typeof(string),
            ["KwdName"] = typeof(string),
            ["KwdMinorUnitDigits"] = typeof(int),
            ["CurrencyCodeLength"] = typeof(int),
            ["CurrencyNumericCodeLength"] = typeof(int),
            ["MaxCurrencyNameLength"] = typeof(int),
            ["MinMinorUnitDigits"] = typeof(int),
            ["MaxMinorUnitDigits"] = typeof(int)
        };

        FieldInfo[] actualFields =
            constantsType.GetFields(
                BindingFlags.Public |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly);

        Assert.Equal(
            expectedFields.Count,
            actualFields.Length);

        Assert.All(actualFields, field =>
        {
            Assert.True(
                expectedFields.ContainsKey(field.Name));

            Assert.Equal(
                expectedFields[field.Name],
                field.FieldType);

            Assert.True(field.IsLiteral);
            Assert.False(field.IsInitOnly);
        });
    }
}

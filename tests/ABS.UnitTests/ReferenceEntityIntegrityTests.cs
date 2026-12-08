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
    public void ReferenceEntity_IsSealed(Type entityType)
    {
        Assert.True(entityType.IsSealed);
    }

    [Theory]
    [InlineData(typeof(CustomerType))]
    [InlineData(typeof(CustomerStatus))]
    [InlineData(typeof(AccountType))]
    [InlineData(typeof(AccountStatus))]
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
}

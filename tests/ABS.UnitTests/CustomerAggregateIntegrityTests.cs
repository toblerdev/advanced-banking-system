
using System.Reflection;
using ABS.Domain.Entities;
using Xunit;

namespace ABS.UnitTests;

public class CustomerAggregateIntegrityTests
{
    [Theory]
    [InlineData(typeof(Customer))]
    [InlineData(typeof(IndividualCustomer))]
    public void CustomerEntity_IsSealed(Type entityType)
    {
        Assert.True(entityType.IsSealed);
    }

    [Theory]
    [InlineData(typeof(Customer))]
    [InlineData(typeof(IndividualCustomer))]
    public void CustomerEntity_HasNoPublicConstructors(
        Type entityType)
    {
        ConstructorInfo[] constructors =
            entityType.GetConstructors(
                BindingFlags.Public |
                BindingFlags.Instance);

        Assert.Empty(constructors);
    }

    [Theory]
    [InlineData(typeof(Customer))]
    [InlineData(typeof(IndividualCustomer))]
    public void CustomerEntity_HasNoPublicPropertySetters(
        Type entityType)
    {
        PropertyInfo[] properties =
            entityType.GetProperties(
                BindingFlags.Public |
                BindingFlags.Instance);

        Assert.All(properties, property =>
        {
            Assert.Null(
                property.GetSetMethod(nonPublic: false));
        });
    }

    [Theory]
    [InlineData(typeof(Customer))]
    [InlineData(typeof(IndividualCustomer))]
    public void CustomerEntity_HasNoPublicInstanceFields(
        Type entityType)
    {
        FieldInfo[] fields =
            entityType.GetFields(
                BindingFlags.Public |
                BindingFlags.Instance);

        Assert.Empty(fields);
    }

    [Fact]
    public void Customer_HasOnlyApprovedPublicFactories()
    {
        MethodInfo[] methods =
            typeof(Customer).GetMethods(
                BindingFlags.Public |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly);

        string[] expectedFactoryNames =
        [
            "CreateIndividual",
            "ReconstituteIndividual"
        ];

        string[] actualFactoryNames = methods
            .Select(method => method.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(expectedFactoryNames, actualFactoryNames);

        Assert.All(methods, method =>
        {
            Assert.Equal(typeof(Customer), method.ReturnType);
        });
    }

    [Fact]
    public void IndividualCustomer_HasNoPublicStaticFactory()
    {
        MethodInfo[] methods =
            typeof(IndividualCustomer).GetMethods(
                BindingFlags.Public |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly);

        Assert.Empty(methods);
    }

    [Fact]
    public void CreateIndividual_CreatesIndependentAggregates()
    {
        DateOnly currentDate = new(2026, 12, 8);

        DateTimeOffset timestamp =
            new(2026, 12, 8, 8, 0, 0, TimeSpan.Zero);

        Customer firstCustomer = Customer.CreateIndividual(
            "C0001001",
            "John",
            null,
            "Smith",
            new DateOnly(1985, 6, 15),
            currentDate,
            timestamp);

        Customer secondCustomer = Customer.CreateIndividual(
            "C0001002",
            "Jane",
            null,
            "Smith",
            new DateOnly(1987, 3, 20),
            currentDate,
            timestamp);

        Assert.NotSame(firstCustomer, secondCustomer);

        Assert.NotSame(
            firstCustomer.IndividualCustomer,
            secondCustomer.IndividualCustomer);

        Assert.NotEqual(
            firstCustomer.CustomerNumber,
            secondCustomer.CustomerNumber);
    }
}


using ABS.Domain.Entities;
using Xunit;

namespace ABS.UnitTests;

public class IndividualCustomerTests
{
    private static readonly DateOnly CurrentDate =
        new(2026, 12, 8);

    private static readonly DateTimeOffset Timestamp =
        new(2026, 12, 8, 8, 0, 0, TimeSpan.Zero);

    private static IndividualCustomer CreateIndividual(
        string firstName = "John",
        string? middleName = "Michael",
        string lastName = "Smith",
        DateOnly? dateOfBirth = null)
    {
        Customer customer = Customer.CreateIndividual(
            "C0001001",
            firstName,
            middleName,
            lastName,
            dateOfBirth ?? new DateOnly(1985, 6, 15),
            CurrentDate,
            Timestamp);

        return customer.IndividualCustomer;
    }

    [Fact]
    public void CreateIndividual_WithValidData_PreservesDetails()
    {
        IndividualCustomer individual = CreateIndividual();

        Assert.Equal("John", individual.FirstName);
        Assert.Equal("Michael", individual.MiddleName);
        Assert.Equal("Smith", individual.LastName);

        Assert.Equal(
            new DateOnly(1985, 6, 15),
            individual.DateOfBirth);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public void CreateIndividual_WithMissingFirstName_Throws(
        string? firstName)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => CreateIndividual(firstName: firstName!));

        Assert.Equal("firstName", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public void CreateIndividual_WithMissingLastName_Throws(
        string? lastName)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => CreateIndividual(lastName: lastName!));

        Assert.Equal("lastName", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public void CreateIndividual_WithMissingMiddleName_StoresNull(
        string? middleName)
    {
        IndividualCustomer individual = CreateIndividual(
            middleName: middleName);

        Assert.Null(individual.MiddleName);
    }

    [Fact]
    public void CreateIndividual_TrimsAllNames()
    {
        IndividualCustomer individual = CreateIndividual(
            firstName: "  John  ",
            middleName: "  Michael  ",
            lastName: "  Smith  ");

        Assert.Equal("John", individual.FirstName);
        Assert.Equal("Michael", individual.MiddleName);
        Assert.Equal("Smith", individual.LastName);
    }

    [Fact]
    public void CreateIndividual_AcceptsMaximumLengthNames()
    {
        string maximumLengthName = new('A', 100);

        IndividualCustomer individual = CreateIndividual(
            firstName: maximumLengthName,
            middleName: maximumLengthName,
            lastName: maximumLengthName);

        Assert.Equal(maximumLengthName, individual.FirstName);
        Assert.Equal(maximumLengthName, individual.MiddleName);
        Assert.Equal(maximumLengthName, individual.LastName);
    }

    [Fact]
    public void CreateIndividual_RejectsOversizedFirstName()
    {
        string oversizedName = new('A', 101);

        var exception = Assert.Throws<ArgumentException>(
            () => CreateIndividual(firstName: oversizedName));

        Assert.Equal("firstName", exception.ParamName);
    }

    [Fact]
    public void CreateIndividual_RejectsOversizedMiddleName()
    {
        string oversizedName = new('A', 101);

        var exception = Assert.Throws<ArgumentException>(
            () => CreateIndividual(middleName: oversizedName));

        Assert.Equal("middleName", exception.ParamName);
    }

    [Fact]
    public void CreateIndividual_RejectsOversizedLastName()
    {
        string oversizedName = new('A', 101);

        var exception = Assert.Throws<ArgumentException>(
            () => CreateIndividual(lastName: oversizedName));

        Assert.Equal("lastName", exception.ParamName);
    }

    [Theory]
    [InlineData("Jean-Pierre", "O'Connor")]
    [InlineData("José", "García")]
    [InlineData("美玲", "陳")]
    public void CreateIndividual_AcceptsInternationalNames(
        string firstName,
        string lastName)
    {
        IndividualCustomer individual = CreateIndividual(
            firstName: firstName,
            lastName: lastName);

        Assert.Equal(firstName, individual.FirstName);
        Assert.Equal(lastName, individual.LastName);
    }

    [Fact]
    public void CreateIndividual_AcceptsDateOfBirthToday()
    {
        IndividualCustomer individual = CreateIndividual(
            dateOfBirth: CurrentDate);

        Assert.Equal(CurrentDate, individual.DateOfBirth);
    }

    [Fact]
    public void CreateIndividual_RejectsFutureDateOfBirth()
    {
        DateOnly futureDate = CurrentDate.AddDays(1);

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => CreateIndividual(dateOfBirth: futureDate));

        Assert.Equal("dateOfBirth", exception.ParamName);
    }

    [Fact]
    public void CreateIndividual_RejectsDefaultDateOfBirth()
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => CreateIndividual(
                    dateOfBirth: default(DateOnly)));

        Assert.Equal("dateOfBirth", exception.ParamName);
    }

    [Fact]
    public void CreateIndividual_AcceptsLeapYearBirthday()
    {
        DateOnly leapYearBirthday = new(2000, 2, 29);

        IndividualCustomer individual = CreateIndividual(
            dateOfBirth: leapYearBirthday);

        Assert.Equal(leapYearBirthday, individual.DateOfBirth);
    }
}

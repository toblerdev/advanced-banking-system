using ABS.Domain.Entities;

namespace ABS.Infrastructure.Security;

/// <summary>Canonical identities shared by the seeder and preview publication checks.</summary>
public static class PreviewFixtures
{
    public const string DatasetCode = "ABS_DEMO_V1";

    public sealed record Customer(
        string CustomerNumber,
        string FirstName,
        string LastName,
        DateOnly DateOfBirth)
    {
        public bool Matches(IndividualCustomer person) =>
            person.FirstName == FirstName && person.LastName == LastName &&
            string.IsNullOrEmpty(person.MiddleName) && person.DateOfBirth == DateOfBirth;
    }

    public static readonly IReadOnlyList<Customer> Customers =
    [
        new("DEMO0001", "Olivia", "Parker", new(1985, 4, 12)),
        new("DEMO0002", "James", "Mitchell", new(1979, 8, 23)),
        new("DEMO0003", "Sophia", "Bennett", new(1992, 2, 17)),
        new("DEMO0004", "Ethan", "Collins", new(1988, 11, 5)),
        new("DEMO0005", "Ava", "Morgan", new(1995, 6, 30)),
        new("DEMO0006", "Noah", "Reed", new(1981, 9, 14)),
        new("DEMO0007", "Isabella", "Hayes", new(1990, 1, 26)),
        new("DEMO0008", "Liam", "Brooks", new(1987, 7, 8)),
        new("DEMO0009", "Mia", "Foster", new(1998, 3, 19)),
        new("DEMO0010", "Lucas", "Turner", new(1983, 12, 2))
    ];
}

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

    public const string CheckingProductCode = "DEMO_CHECKING";
    public const string SavingsProductCode = "DEMO_SAVINGS";

    public const string PrimaryOwnerRoleCode = "PRIMARY_OWNER";
    public const string JointOwnerRoleCode = "JOINT_OWNER";

    public sealed record Account(
        string AccountNumber,
        string ProductCode,
        string PrimaryOwnerCustomerNumber,
        string? JointOwnerCustomerNumber = null);

    public static readonly IReadOnlyList<Account> Accounts =
    [
        new("9000000001", CheckingProductCode, "DEMO0001", "DEMO0002"),
        new("9000000002", CheckingProductCode, "DEMO0002"),
        new("9000000003", CheckingProductCode, "DEMO0003"),
        new("9000000004", CheckingProductCode, "DEMO0004"),
        new("9000000005", CheckingProductCode, "DEMO0005", "DEMO0006"),
        new("9000000006", CheckingProductCode, "DEMO0006"),
        new("9000000007", CheckingProductCode, "DEMO0007"),
        new("9000000008", CheckingProductCode, "DEMO0008"),
        new("9000000009", SavingsProductCode, "DEMO0001"),
        new("9000000010", SavingsProductCode, "DEMO0003"),
        new("9000000011", SavingsProductCode, "DEMO0005"),
        new("9000000012", SavingsProductCode, "DEMO0009"),
        new("9000000013", SavingsProductCode, "DEMO0010")
    ];
}

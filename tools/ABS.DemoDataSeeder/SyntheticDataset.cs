namespace ABS.DemoDataSeeder;

internal static class SyntheticDataset
{
    public const string DatasetCode = "ABS_DEMO_V1";

    public const string CheckingProductCode = "DEMO_CHECKING";
    public const string SavingsProductCode = "DEMO_SAVINGS";

    public const string PrimaryOwnerRoleCode = "PRIMARY_OWNER";
    public const string JointOwnerRoleCode = "JOINT_OWNER";

    public sealed record Customer(
        string CustomerNumber,
        string FirstName,
        string LastName,
        DateOnly DateOfBirth);

    public sealed record Account(
        string AccountNumber,
        string ProductCode,
        string PrimaryOwnerCustomerNumber,
        string? JointOwnerCustomerNumber = null);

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

    public static void Validate()
    {
        if (Customers.Count != 10 ||
            Accounts.Count != 13 ||
            Accounts.Count(x => x.ProductCode == CheckingProductCode) != 8 ||
            Accounts.Count(x => x.ProductCode == SavingsProductCode) != 5 ||
            Accounts.Count(x => x.JointOwnerCustomerNumber is not null) != 2)
        {
            throw new InvalidOperationException(
                "Synthetic dataset counts do not match the approved design.");
        }

        if (Customers.Select(x => x.CustomerNumber).Distinct().Count() != Customers.Count ||
            Accounts.Select(x => x.AccountNumber).Distinct().Count() != Accounts.Count)
        {
            throw new InvalidOperationException(
                "Synthetic dataset contains duplicate identifiers.");
        }

        var customerNumbers = Customers
            .Select(x => x.CustomerNumber)
            .ToHashSet(StringComparer.Ordinal);

        foreach (Account account in Accounts)
        {
            if (!customerNumbers.Contains(account.PrimaryOwnerCustomerNumber) ||
                (account.JointOwnerCustomerNumber is not null &&
                 (!customerNumbers.Contains(account.JointOwnerCustomerNumber) ||
                  account.JointOwnerCustomerNumber == account.PrimaryOwnerCustomerNumber)))
            {
                throw new InvalidOperationException(
                    $"Invalid ownership assignment for account {account.AccountNumber}.");
            }
        }
    }
}

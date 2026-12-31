using ABS.Infrastructure.Security;

namespace ABS.DemoDataSeeder;

internal static class SyntheticDataset
{
    public const string DatasetCode = PreviewFixtures.DatasetCode;

    public const string CheckingProductCode = "DEMO_CHECKING";
    public const string SavingsProductCode = "DEMO_SAVINGS";

    public const string PrimaryOwnerRoleCode = "PRIMARY_OWNER";
    public const string JointOwnerRoleCode = "JOINT_OWNER";

    public sealed record Account(
        string AccountNumber,
        string ProductCode,
        string PrimaryOwnerCustomerNumber,
        string? JointOwnerCustomerNumber = null);

    public static IReadOnlyList<PreviewFixtures.Customer> Customers => PreviewFixtures.Customers;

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

using ABS.Infrastructure.Security;

namespace ABS.DemoDataSeeder;

internal static class SyntheticDataset
{
    public const string DatasetCode = PreviewFixtures.DatasetCode;

    public const string CheckingProductCode = PreviewFixtures.CheckingProductCode;
    public const string SavingsProductCode = PreviewFixtures.SavingsProductCode;
    public const string PrimaryOwnerRoleCode = PreviewFixtures.PrimaryOwnerRoleCode;
    public const string JointOwnerRoleCode = PreviewFixtures.JointOwnerRoleCode;

    public static IReadOnlyList<PreviewFixtures.Customer> Customers => PreviewFixtures.Customers;

    public static IReadOnlyList<PreviewFixtures.Account> Accounts => PreviewFixtures.Accounts;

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

        foreach (var account in Accounts)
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

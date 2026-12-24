using ABS.DemoDataSeeder;

namespace ABS.DemoDataSeeder.Tests;

public sealed class SyntheticDatasetTests
{
    [Fact]
    public void Dataset_Definitions_AreValid()
    {
        SyntheticDataset.Validate();
    }

    [Fact]
    public void Dataset_HasApprovedCustomerAndAccountCounts()
    {
        Assert.Equal(10, SyntheticDataset.Customers.Count);
        Assert.Equal(13, SyntheticDataset.Accounts.Count);

        Assert.Equal(
            8,
            SyntheticDataset.Accounts.Count(
                x => x.ProductCode == SyntheticDataset.CheckingProductCode));

        Assert.Equal(
            5,
            SyntheticDataset.Accounts.Count(
                x => x.ProductCode == SyntheticDataset.SavingsProductCode));
    }

    [Fact]
    public void Dataset_HasExactlyTwoJointlyOwnedAccounts()
    {
        Assert.Equal(
            2,
            SyntheticDataset.Accounts.Count(
                x => x.JointOwnerCustomerNumber is not null));
    }

    [Fact]
    public void EveryAccountOwner_ExistsInDataset()
    {
        var customerNumbers = SyntheticDataset.Customers
            .Select(x => x.CustomerNumber)
            .ToHashSet(StringComparer.Ordinal);

        foreach (var account in SyntheticDataset.Accounts)
        {
            Assert.Contains(
                account.PrimaryOwnerCustomerNumber,
                customerNumbers);

            if (account.JointOwnerCustomerNumber is not null)
            {
                Assert.Contains(
                    account.JointOwnerCustomerNumber,
                    customerNumbers);

                Assert.NotEqual(
                    account.PrimaryOwnerCustomerNumber,
                    account.JointOwnerCustomerNumber);
            }
        }
    }

    [Fact]
    public void CustomerAndAccountNumbers_AreUnique()
    {
        Assert.Equal(
            SyntheticDataset.Customers.Count,
            SyntheticDataset.Customers
                .Select(x => x.CustomerNumber)
                .Distinct(StringComparer.Ordinal)
                .Count());

        Assert.Equal(
            SyntheticDataset.Accounts.Count,
            SyntheticDataset.Accounts
                .Select(x => x.AccountNumber)
                .Distinct(StringComparer.Ordinal)
                .Count());
    }
}

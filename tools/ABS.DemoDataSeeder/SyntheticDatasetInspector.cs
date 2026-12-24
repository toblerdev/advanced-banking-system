using ABS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ABS.DemoDataSeeder;

internal enum SyntheticDatasetState
{
    Empty,
    Complete,
    Conflict
}

internal static class SyntheticDatasetInspector
{
    public static async Task<SyntheticDatasetState> InspectAsync(
        BankingDbContext db)
    {
        SyntheticDataset.Validate();

        var customerNumbers = SyntheticDataset.Customers
            .Select(x => x.CustomerNumber)
            .ToArray();

        var accountNumbers = SyntheticDataset.Accounts
            .Select(x => x.AccountNumber)
            .ToArray();

        string[] productCodes =
        [
            SyntheticDataset.CheckingProductCode,
            SyntheticDataset.SavingsProductCode
        ];

        string[] roleCodes =
        [
            SyntheticDataset.PrimaryOwnerRoleCode,
            SyntheticDataset.JointOwnerRoleCode
        ];

        var customers = await db.Customers
            .AsNoTracking()
            .Where(x => customerNumbers.Contains(x.CustomerNumber))
            .Include(x => x.IndividualCustomer)
            .ToListAsync();

        var accounts = await db.Accounts
            .AsNoTracking()
            .Where(x => accountNumbers.Contains(x.AccountNumber))
            .ToListAsync();

        var allProducts = await db.AccountProducts
            .AsNoTracking()
            .ToListAsync();

        var products = allProducts
            .Where(x => productCodes.Contains(x.ProductCode.Trim()))
            .ToList();

        var roles = await db.RelationshipRoles
            .AsNoTracking()
            .Where(x => roleCodes.Contains(x.RoleCode))
            .ToListAsync();

        int existingCount =
            customers.Count +
            accounts.Count +
            products.Count +
            roles.Count;

        if (existingCount == 0)
        {
            Console.WriteLine(
                "[PASS] Synthetic dataset state: Empty.");

            return SyntheticDatasetState.Empty;
        }

        if (customers.Count != 10 ||
            accounts.Count != 13 ||
            products.Count != 2 ||
            roles.Count != 2)
        {
            return Conflict("Incomplete synthetic dataset.");
        }

        var customerByNumber = customers.ToDictionary(
            x => x.CustomerNumber,
            StringComparer.Ordinal);

        foreach (var expected in SyntheticDataset.Customers)
        {
            if (!customerByNumber.TryGetValue(
                    expected.CustomerNumber, out var actual) ||
                actual.CustomerTypeId != 1 ||
                actual.CustomerStatusId != 2 ||
                actual.IndividualCustomer is null ||
                actual.IndividualCustomer.FirstName != expected.FirstName ||
                actual.IndividualCustomer.LastName != expected.LastName ||
                actual.IndividualCustomer.DateOfBirth != expected.DateOfBirth)
            {
                return Conflict("Customer identity mismatch.");
            }
        }

        var productByCode = products.ToDictionary(
            x => x.ProductCode.Trim(),
            StringComparer.Ordinal);

        foreach (var expected in new[]
        {
            (Code: SyntheticDataset.CheckingProductCode, TypeId: 1L),
            (Code: SyntheticDataset.SavingsProductCode, TypeId: 2L)
        })
        {
            if (!productByCode.TryGetValue(expected.Code, out var product) ||
                product.AccountTypeId != expected.TypeId ||
                product.CurrencyId != 1 ||
                product.MaxJointOwners != 1 ||
                product.MaxCoBorrowers != 0 ||
                product.MinimumOpeningDeposit != 0m ||
                product.MinimumBalance != 0m ||
                !product.AllowIndividualCustomers ||
                product.AllowOrganizationCustomers ||
                product.AllowOverdraft ||
                !product.IsAssignable)
            {
                return Conflict("Account product mismatch.");
            }
        }

        var roleByCode = roles.ToDictionary(
            x => x.RoleCode,
            StringComparer.Ordinal);

        if (!roleByCode.TryGetValue(
                SyntheticDataset.PrimaryOwnerRoleCode, out var primaryRole) ||
            !roleByCode.TryGetValue(
                SyntheticDataset.JointOwnerRoleCode, out var jointRole) ||
            !primaryRole.IsPrimaryOwner ||
            primaryRole.IsJointOwner ||
            !jointRole.IsJointOwner ||
            jointRole.IsPrimaryOwner ||
            !primaryRole.IsAssignable ||
            !jointRole.IsAssignable)
        {
            return Conflict("Relationship role mismatch.");
        }

        var accountByNumber = accounts.ToDictionary(
            x => x.AccountNumber,
            StringComparer.Ordinal);

        foreach (var expected in SyntheticDataset.Accounts)
        {
            if (!accountByNumber.TryGetValue(
                    expected.AccountNumber, out var actual) ||
                !productByCode.TryGetValue(
                    expected.ProductCode, out var expectedProduct) ||
                actual.AccountProductId != expectedProduct.AccountProductId ||
                actual.AccountStatusId != 2 ||
                actual.CurrencyId != 1 ||
                actual.CurrentBalance != 0m)
            {
                return Conflict("Account identity or product mismatch.");
            }
        }

        var accountIds = accounts.Select(x => x.AccountId).ToArray();

        var relationships = await db.CustomerAccounts
            .AsNoTracking()
            .Where(x => accountIds.Contains(x.AccountId))
            .ToListAsync();

        var expectedRelationships =
            new HashSet<(long CustomerId, long AccountId, long RoleId)>();

        foreach (var expected in SyntheticDataset.Accounts)
        {
            long accountId =
                accountByNumber[expected.AccountNumber].AccountId;

            expectedRelationships.Add((
                customerByNumber[expected.PrimaryOwnerCustomerNumber].CustomerId,
                accountId,
                primaryRole.RelationshipRoleId));

            if (expected.JointOwnerCustomerNumber is not null)
            {
                expectedRelationships.Add((
                    customerByNumber[expected.JointOwnerCustomerNumber].CustomerId,
                    accountId,
                    jointRole.RelationshipRoleId));
            }
        }

        var actualRelationships = relationships
            .Select(x => (
                x.CustomerId,
                x.AccountId,
                RoleId: x.RelationshipRoleId))
            .ToHashSet();

        if (relationships.Count != expectedRelationships.Count ||
            !actualRelationships.SetEquals(expectedRelationships))
        {
            return Conflict("Account ownership mismatch.");
        }

        Console.WriteLine(
            "[PASS] Synthetic dataset state: Complete and matching.");

        return SyntheticDatasetState.Complete;
    }

    private static SyntheticDatasetState Conflict(string reason)
    {
        Console.Error.WriteLine($"[REJECTED] {reason}");
        return SyntheticDatasetState.Conflict;
    }
}

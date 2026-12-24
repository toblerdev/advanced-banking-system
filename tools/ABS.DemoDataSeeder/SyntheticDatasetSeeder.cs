using System.Data;
using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Persistence.Models.Account;
using ABS.Infrastructure.Persistence.Models.Customer;
using Microsoft.EntityFrameworkCore;

namespace ABS.DemoDataSeeder;

internal static class SyntheticDatasetSeeder
{
    public static async Task RunRollbackTestAsync(string connectionString)
    {
        SyntheticDataset.Validate();

        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        await using var db = new BankingDbContext(options);
        await using var transaction = await db.Database
            .BeginTransactionAsync(IsolationLevel.Serializable);

        // Serialize concurrent invocations for this synthetic dataset.
        await db.Database.ExecuteSqlRawAsync(
            "SELECT pg_advisory_xact_lock(270027, 1)");

        await InsertDatasetAsync(db);

        // Mandatory rollback: this method never commits.
        await transaction.RollbackAsync();

        Console.WriteLine(
            "[SAFE] Transaction rolled back successfully.");
        Console.WriteLine(
            "[SAFE] No synthetic records permanently inserted.");
    }

    public static async Task RunCommitAsync(string connectionString)
    {
        SyntheticDataset.Validate();

        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        await using var db = new BankingDbContext(options);
        await using var transaction = await db.Database
            .BeginTransactionAsync(IsolationLevel.Serializable);

        await db.Database.ExecuteSqlRawAsync(
            "SELECT pg_advisory_xact_lock(270027, 1)");

        bool inserted = await ExecuteCommitDecisionAsync(db);

        if (!inserted)
        {
            await transaction.RollbackAsync();
            return;
        }

        await transaction.CommitAsync();

        Console.WriteLine(
            "[COMMITTED] Approved synthetic dataset inserted.");
    }

    internal static async Task<bool> ExecuteCommitDecisionAsync(
        BankingDbContext db)
    {
        bool authorized = await db.SyntheticDataAuthorizations
            .AsNoTracking()
            .AnyAsync(x =>
                x.DatasetCode == SyntheticDataset.DatasetCode &&
                x.IsAuthorized &&
                x.AuthorizedBy != "");

        if (!authorized)
        {
            throw new InvalidOperationException(
                "Synthetic dataset authorization is missing.");
        }

        await ReferenceDataValidator.ValidateAsync(db);

        SyntheticDatasetState state =
            await SyntheticDatasetInspector.InspectAsync(db);

        if (state == SyntheticDatasetState.Conflict)
        {
            throw new InvalidOperationException(
                "Synthetic dataset conflict detected. No changes made.");
        }

        if (state == SyntheticDatasetState.Complete)
        {
            Console.WriteLine(
                "[PASS] Synthetic dataset already complete.");
            Console.WriteLine(
                "[SAFE] No duplicate records inserted.");

            return false;
        }

        Console.WriteLine(
            "[MODE] Inserting approved synthetic dataset.");

        await InsertDatasetAsync(db);

        db.ChangeTracker.Clear();

        if (await SyntheticDatasetInspector.InspectAsync(db)
            != SyntheticDatasetState.Complete)
        {
            throw new InvalidOperationException(
                "Final synthetic dataset verification failed.");
        }

        return true;
    }

    internal static async Task InsertDatasetAsync(BankingDbContext db)
    {
        bool authorized = await db.SyntheticDataAuthorizations
            .AsNoTracking()
            .AnyAsync(x =>
                x.DatasetCode == SyntheticDataset.DatasetCode &&
                x.IsAuthorized &&
                x.AuthorizedBy != "");

        if (!authorized)
        {
            throw new InvalidOperationException(
                "Synthetic dataset authorization was not verified.");
        }

        Console.WriteLine(
            "[PASS] Transactional authorization verified.");

        await ReferenceDataValidator.ValidateAsync(db);

        SyntheticDatasetState datasetState =
            await SyntheticDatasetInspector.InspectAsync(db);

        if (datasetState == SyntheticDatasetState.Conflict)
        {
            throw new InvalidOperationException(
                "Synthetic dataset inspection rejected the operation.");
        }

        if (datasetState == SyntheticDatasetState.Complete)
        {
            throw new InvalidOperationException(
                "Synthetic dataset already exists. " +
                "Permanent insertion is not enabled.");
        }

        string[] customerNumbers = SyntheticDataset.Customers
            .Select(x => x.CustomerNumber)
            .ToArray();

        string[] accountNumbers = SyntheticDataset.Accounts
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

        bool conflictingCustomers = await db.Customers
            .AnyAsync(x => customerNumbers.Contains(x.CustomerNumber));

        bool conflictingAccounts = await db.Accounts
            .AnyAsync(x => accountNumbers.Contains(x.AccountNumber));

        bool conflictingProducts = await db.AccountProducts
            .AnyAsync(x => productCodes.Contains(x.ProductCode.Trim()));

        bool conflictingRoles = await db.RelationshipRoles
            .AnyAsync(x => roleCodes.Contains(x.RoleCode));

        if (conflictingCustomers || conflictingAccounts ||
            conflictingProducts || conflictingRoles)
        {
            throw new InvalidOperationException(
                "Existing records use reserved synthetic identifiers. " +
                "No changes will be made.");
        }

        Console.WriteLine(
            "[PASS] No conflicting synthetic identifiers.");

        var now = DateTimeOffset.UtcNow;

        var products = new[]
        {
            new AccountProductRecord
            {
                AccountTypeId = 1,
                ProductCode = SyntheticDataset.CheckingProductCode,
                Description = "Demo Checking",
                CurrencyId = 1,
                MaxJointOwners = 1,
                MaxCoBorrowers = 0,
                MinimumOpeningDeposit = 0m,
                MinimumBalance = 0m,
                AllowOverdraft = false,
                AllowIndividualCustomers = true,
                AllowOrganizationCustomers = false,
                IsAssignable = true,
                EffectiveFrom = now,
                CreatedAt = now,
                UpdatedAt = now
            },
            new AccountProductRecord
            {
                AccountTypeId = 2,
                ProductCode = SyntheticDataset.SavingsProductCode,
                Description = "Demo Savings",
                CurrencyId = 1,
                MaxJointOwners = 1,
                MaxCoBorrowers = 0,
                MinimumOpeningDeposit = 0m,
                MinimumBalance = 0m,
                AllowOverdraft = false,
                AllowIndividualCustomers = true,
                AllowOrganizationCustomers = false,
                IsAssignable = true,
                EffectiveFrom = now,
                CreatedAt = now,
                UpdatedAt = now
            }
        };

        var roles = new[]
        {
            new RelationshipRoleRecord
            {
                RoleCode = SyntheticDataset.PrimaryOwnerRoleCode,
                Description = "Primary Owner",
                IsPrimaryOwner = true,
                CanViewBalance = true,
                CanViewTransactions = true,
                CanDeposit = true,
                CanWithdraw = true,
                CanTransfer = true,
                CanCloseAccount = true,
                CanManageSigners = true,
                CanManageBeneficiaries = true,
                IsAssignable = true,
                EffectiveFrom = now,
                CreatedAt = now,
                UpdatedAt = now
            },
            new RelationshipRoleRecord
            {
                RoleCode = SyntheticDataset.JointOwnerRoleCode,
                Description = "Joint Owner",
                IsJointOwner = true,
                CanViewBalance = true,
                CanViewTransactions = true,
                CanDeposit = true,
                CanWithdraw = true,
                CanTransfer = true,
                CanCloseAccount = true,
                CanManageSigners = true,
                CanManageBeneficiaries = true,
                IsAssignable = true,
                EffectiveFrom = now,
                CreatedAt = now,
                UpdatedAt = now
            }
        };

        db.AccountProducts.AddRange(products);
        db.RelationshipRoles.AddRange(roles);
        await db.SaveChangesAsync();

        var customers = new Dictionary<string, CustomerRecord>();

        foreach (var definition in SyntheticDataset.Customers)
        {
            var customer = new CustomerRecord
            {
                CustomerNumber = definition.CustomerNumber,
                CustomerTypeId = 1,
                CustomerStatusId = 2,
                StatusEffectiveFrom = now,
                CreatedAt = now,
                UpdatedAt = now,
                IndividualCustomer = new IndividualCustomerRecord
                {
                    FirstName = definition.FirstName,
                    LastName = definition.LastName,
                    DateOfBirth = definition.DateOfBirth
                }
            };

            customers.Add(definition.CustomerNumber, customer);
            db.Customers.Add(customer);
        }

        await db.SaveChangesAsync();

        var productByCode = products.ToDictionary(
            x => x.ProductCode.Trim(),
            StringComparer.Ordinal);

        var accountRecords = new Dictionary<string, AccountRecord>();

        foreach (var definition in SyntheticDataset.Accounts)
        {
            var product = productByCode[definition.ProductCode];

            var account = new AccountRecord
            {
                AccountNumber = definition.AccountNumber,
                AccountProductId = product.AccountProductId,
                AccountStatusId = 2,
                CurrencyId = 1,
                CurrentBalance = 0m,
                StatusEffectiveFrom = now,
                ProductEffectiveFrom = now,
                CreatedAt = now,
                UpdatedAt = now
            };

            accountRecords.Add(definition.AccountNumber, account);
            db.Accounts.Add(account);
        }

        await db.SaveChangesAsync();

        foreach (var definition in SyntheticDataset.Accounts)
        {
            long accountId = accountRecords[definition.AccountNumber].AccountId;

            db.CustomerAccounts.Add(new CustomerAccountRecord
            {
                CustomerId = customers[
                    definition.PrimaryOwnerCustomerNumber].CustomerId,
                AccountId = accountId,
                RelationshipRoleId = roles[0].RelationshipRoleId,
                EffectiveFrom = now
            });

            if (definition.JointOwnerCustomerNumber is not null)
            {
                db.CustomerAccounts.Add(new CustomerAccountRecord
                {
                    CustomerId = customers[
                        definition.JointOwnerCustomerNumber].CustomerId,
                    AccountId = accountId,
                    RelationshipRoleId = roles[1].RelationshipRoleId,
                    EffectiveFrom = now
                });
            }
        }

        await db.SaveChangesAsync();

        long customerCount = await db.Customers
            .AsNoTracking()
            .LongCountAsync(x => customerNumbers.Contains(x.CustomerNumber));

        long accountCount = await db.Accounts
            .AsNoTracking()
            .LongCountAsync(x => accountNumbers.Contains(x.AccountNumber));

        var accountIds = accountRecords.Values
            .Select(x => x.AccountId)
            .ToArray();

        var relationships = await db.CustomerAccounts
            .AsNoTracking()
            .Where(x => accountIds.Contains(x.AccountId))
            .Select(x => new
            {
                x.AccountId,
                x.RelationshipRoleId
            })
            .ToListAsync();

        long primaryRoleId = roles[0].RelationshipRoleId;
        long jointRoleId = roles[1].RelationshipRoleId;

        bool validOwnership = accountIds.All(id =>
            relationships.Count(x =>
                x.AccountId == id &&
                x.RelationshipRoleId == primaryRoleId) == 1);

        long jointCount = relationships.Count(x =>
            x.RelationshipRoleId == jointRoleId);

        if (customerCount != 10 ||
            accountCount != 13 ||
            relationships.Count != 15 ||
            !validOwnership ||
            jointCount != 2)
        {
            throw new InvalidOperationException(
                "Inserted synthetic dataset failed integrity verification.");
        }

        Console.WriteLine("[PASS] 10 synthetic customers validated.");
        Console.WriteLine("[PASS] 13 synthetic accounts validated.");
        Console.WriteLine("[PASS] 15 ownership relationships validated.");
        Console.WriteLine("[PASS] Two joint ownership relationships validated.");

        // Verify the inserted dataset before rolling back.
        SyntheticDatasetState insertedState =
            await SyntheticDatasetInspector.InspectAsync(db);

        if (insertedState != SyntheticDatasetState.Complete)
        {
            throw new InvalidOperationException(
                "Inserted dataset was not recognized as complete.");
        }

        Console.WriteLine(
            "[PASS] Complete-dataset detection verified.");

    }
}

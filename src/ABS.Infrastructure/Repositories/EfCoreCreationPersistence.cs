using ABS.Application.Interfaces;
using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Persistence.Mappers;
using ABS.Infrastructure.Persistence.Models.Audit;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ABS.Infrastructure.Repositories;

/// <summary>
/// Internal-only atomic creation persistence.
/// Not registered with the public API.
/// </summary>
public sealed class EfCoreCreationPersistence(
    BankingDbContext dbContext) : ICreationPersistence
{
    private readonly BankingDbContext _dbContext = dbContext;

    public async Task<long> CreateIndividualCustomerAsync(
        Customer customer,
        CreationAuditContext audit,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(customer);
        ArgumentNullException.ThrowIfNull(audit);

        if (customer.CustomerId != CustomerConstants.UnassignedCustomerId)
        {
            throw new ArgumentException(
                "Customer must not already have a persistent identity.",
                nameof(customer));
        }

        if (audit.Reason.Length > 200)
        {
            throw new ArgumentException(
                "Audit reason cannot exceed 200 characters.",
                nameof(audit));
        }

        if (audit.OccurredAt != customer.CreatedAt)
        {
            throw new ArgumentException(
                "Audit timestamp must match customer creation timestamp.",
                nameof(audit));
        }

        var customerRecord = CustomerMapper.ToRecord(customer);

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        try
        {
            _dbContext.Customers.Add(customerRecord);

            await _dbContext.SaveChangesAsync(cancellationToken);

            long customerId = customerRecord.CustomerId;

            if (customerId <= 0)
            {
                throw new InvalidOperationException(
                    "Customer persistence did not generate a valid ID.");
            }

            _dbContext.CreationAudits.Add(new CreationAuditRecord
            {
                EntityType = "CUSTOMER",
                EntityId = customerId,
                ActorId = audit.ActorId,
                OccurredAt = audit.OccurredAt,
                CorrelationId = audit.CorrelationId,
                Reason = audit.Reason
            });

            await _dbContext.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return customerId;
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "uq_customers_customer_number"
            })
        {
            await transaction.RollbackAsync(CancellationToken.None);

            throw new InvalidOperationException(
                "A customer with this number already exists.",
                exception);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<long> CreateZeroBalanceAccountAsync(
        BankAccount account,
        long primaryCustomerId,
        long primaryRelationshipRoleId,
        CreationAuditContext audit,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(account);
        ArgumentNullException.ThrowIfNull(audit);

        if (account.AccountId != BankAccountConstants.UnassignedAccountId)
        {
            throw new ArgumentException(
                "Account must not already have a persistent identity.",
                nameof(account));
        }

        if (account.CurrentBalance.Amount != 0.00m)
        {
            throw new ArgumentException(
                "New accounts must have a zero balance.",
                nameof(account));
        }

        if (account.AccountStatusId != AccountStatusConstants.PendingId)
        {
            throw new ArgumentException(
                "New accounts must have Pending status.",
                nameof(account));
        }

        if (primaryCustomerId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(primaryCustomerId));
        }

        if (primaryRelationshipRoleId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(primaryRelationshipRoleId));
        }

        if (audit.Reason.Length > 200)
        {
            throw new ArgumentException(
                "Audit reason cannot exceed 200 characters.",
                nameof(audit));
        }

        if (audit.OccurredAt != account.CreatedAt)
        {
            throw new ArgumentException(
                "Audit timestamp must match account creation timestamp.",
                nameof(audit));
        }

        var customerRecord = await _dbContext.Customers
            .AsNoTracking()
            .Include(customer => customer.IndividualCustomer)
            .SingleOrDefaultAsync(
                customer => customer.CustomerId == primaryCustomerId,
                cancellationToken);

        if (customerRecord is null)
        {
            throw new InvalidOperationException(
                "The primary customer does not exist.");
        }

        if (customerRecord.CustomerTypeId != CustomerTypeConstants.IndividualId ||
            customerRecord.IndividualCustomer is null)
        {
            throw new InvalidOperationException(
                "The primary customer must be an individual.");
        }

        if (customerRecord.CustomerStatusId != CustomerStatusConstants.PendingId &&
            customerRecord.CustomerStatusId != CustomerStatusConstants.ActiveId)
        {
            throw new InvalidOperationException(
                "The primary customer is not eligible for account creation.");
        }

        if (customerRecord.CreatedAt > account.CreatedAt ||
            customerRecord.StatusEffectiveFrom > account.CreatedAt)
        {
            throw new InvalidOperationException(
                "The primary customer's effective chronology is invalid.");
        }

        var productRecord = await _dbContext.AccountProducts
            .AsNoTracking()
            .Include(product => product.Currency)
            .SingleOrDefaultAsync(
                product => product.AccountProductId == account.AccountProductId,
                cancellationToken);

        if (productRecord is null)
        {
            throw new InvalidOperationException(
                "The account product does not exist.");
        }

        AccountProduct persistedProduct =
            AccountProductMapper.ToDomain(productRecord);

        if (!persistedProduct.IsAssignable ||
            persistedProduct.EffectiveFrom > account.CreatedAt)
        {
            throw new InvalidOperationException(
                "The account product is not assignable or effective.");
        }

        if (!persistedProduct.AllowIndividualCustomers)
        {
            throw new InvalidOperationException(
                "The account product does not permit individual customers.");
        }

        if (persistedProduct.AccountTypeId != account.AccountTypeId ||
            !persistedProduct.Currency.HasSameDefinition(account.Currency))
        {
            throw new InvalidOperationException(
                "The account product definition does not match the account.");
        }

        var roleRecord = await _dbContext.RelationshipRoles
            .AsNoTracking()
            .SingleOrDefaultAsync(
                role => role.RelationshipRoleId == primaryRelationshipRoleId,
                cancellationToken);

        if (roleRecord is null)
        {
            throw new InvalidOperationException(
                "The primary relationship role does not exist.");
        }

        RelationshipRole primaryRole =
            RelationshipRoleMapper.ToDomain(roleRecord);

        if (!primaryRole.IsAssignable ||
            !primaryRole.IsPrimaryOwner)
        {
            throw new InvalidOperationException(
                "The relationship role must be an assignable primary-owner role.");
        }

        if (primaryRole.EffectiveFrom > account.CreatedAt)
        {
            throw new InvalidOperationException(
                "The primary-owner role is not yet effective.");
        }

        var accountRecord = AccountMapper.ToRecord(account);

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        try
        {
            _dbContext.Accounts.Add(accountRecord);
            await _dbContext.SaveChangesAsync(cancellationToken);

            long accountId = accountRecord.AccountId;

            if (accountId <= 0)
            {
                throw new InvalidOperationException(
                    "Account persistence did not generate a valid ID.");
            }

            BankAccount persistedAccount = BankAccount.Reconstitute(
                accountId,
                account.AccountNumber,
                persistedProduct,
                AccountStatus.Pending,
                account.CurrentBalance.Amount,
                account.StatusEffectiveFrom,
                account.ProductEffectiveFrom,
                account.CreatedAt,
                account.UpdatedAt);

            Customer persistedCustomer =
                CustomerMapper.ToDomain(
                    customerRecord,
                    DateOnly.FromDateTime(account.CreatedAt.UtcDateTime));

            CustomerAccount relationship = CustomerAccount.Create(
                persistedCustomer,
                persistedAccount,
                primaryRole,
                account.CreatedAt);

            _dbContext.CustomerAccounts.Add(
                CustomerAccountMapper.ToRecord(relationship));

            _dbContext.CreationAudits.Add(
                new CreationAuditRecord
                {
                    EntityType = "ACCOUNT",
                    EntityId = accountId,
                    ActorId = audit.ActorId,
                    OccurredAt = audit.OccurredAt,
                    CorrelationId = audit.CorrelationId,
                    Reason = audit.Reason
                });

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return accountId;
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "uq_accounts_account_number"
            })
        {
            await transaction.RollbackAsync(CancellationToken.None);

            throw new InvalidOperationException(
                "An account with this number already exists.",
                exception);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }
}

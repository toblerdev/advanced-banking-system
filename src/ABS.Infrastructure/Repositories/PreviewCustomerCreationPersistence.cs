using ABS.Application.Interfaces;
using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Infrastructure.Numbering;
using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Persistence.Mappers;
using ABS.Infrastructure.Persistence.Models.Audit;
using ABS.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace ABS.Infrastructure.Repositories;

/// <summary>
/// Restricted persistence for synthetic preview customer creation.
/// Not registered with the public API until deployment safeguards
/// and authorization tests are complete.
/// </summary>
public sealed class PreviewCustomerCreationPersistence(
    BankingDbContext dbContext) : ICreationPersistence
{
    private readonly BankingDbContext _dbContext =
        dbContext ?? throw new ArgumentNullException(nameof(dbContext));

    private PreviewCustomerNumberAllocator? _numberAllocator;

    public PreviewCustomerCreationPersistence(
        BankingDbContext dbContext,
        PreviewDatabaseIdentity identity)
        : this(dbContext)
    {
        ArgumentNullException.ThrowIfNull(identity);
        _numberAllocator = new PreviewCustomerNumberAllocator(
            dbContext,
            identity);
    }

    public Task<long> CreateIndividualCustomerAsync(
        Customer customer,
        CreationAuditContext audit,
        CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException(
            "Caller-supplied customer numbers are prohibited in preview mode. " +
            "Use generated-number customer creation.");
    }

    public async Task<(long CustomerId, string CustomerNumber)>
        CreateIndividualWithGeneratedNumberAsync(
            string firstName,
            string? middleName,
            string lastName,
            DateOnly dateOfBirth,
            DateOnly currentDate,
            CreationAuditContext audit,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(audit);

        var allocator = _numberAllocator
            ?? throw new InvalidOperationException(
                "Generated numbering requires trusted database identity.");

        if (audit.Reason.Length > 200)
        {
            throw new ArgumentException(
                "Customer creation audit reason exceeds 200 characters.",
                nameof(audit));
        }

        // Validate customer details before consuming a sequence value.
        _ = Customer.CreateIndividual(
            "PREVIEW00000001",
            firstName,
            middleName,
            lastName,
            dateOfBirth,
            currentDate,
            audit.OccurredAt);

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        try
        {
            // The allocator checks database identity and authorization
            // within this transaction before allocating a number.
            string customerNumber =
                await allocator.AllocateAsync(cancellationToken);

            var customer = Customer.CreateIndividual(
                customerNumber,
                firstName,
                middleName,
                lastName,
                dateOfBirth,
                currentDate,
                audit.OccurredAt);

            var record = CustomerMapper.ToRecord(customer);

            long customerId = await PersistCustomerAndAuditAsync(
                record,
                audit,
                cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return (customerId, customerNumber);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    private async Task<long> PersistCustomerAndAuditAsync(
        ABS.Infrastructure.Persistence.Models.Customer.CustomerRecord record,
        CreationAuditContext audit,
        CancellationToken cancellationToken)
    {
        _dbContext.Customers.Add(record);
        await _dbContext.SaveChangesAsync(cancellationToken);

        long customerId = record.CustomerId;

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
        return customerId;
    }

    public Task<long> CreateZeroBalanceAccountAsync(
        BankAccount account,
        long primaryCustomerId,
        long primaryRelationshipRoleId,
        CreationAuditContext audit,
        CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException(
            "Account creation is prohibited in preview mode.");
    }
}

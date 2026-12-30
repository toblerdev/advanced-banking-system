using ABS.Application.Interfaces;
using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Persistence.Mappers;
using Microsoft.EntityFrameworkCore;

namespace ABS.Infrastructure.Repositories;

/// <summary>
/// Read-only customer persistence for authorized application services.
/// Does not independently grant access to customer records.
/// </summary>
public sealed class EfCoreCustomerInquiryRepository
    : ICustomerInquiryRepository
{
    private readonly BankingDbContext _dbContext;

    public EfCoreCustomerInquiryRepository(BankingDbContext dbContext)
    {
        _dbContext = dbContext ??
            throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<Customer?> GetByIdAsync(
        long customerId,
        CancellationToken cancellationToken = default)
    {
        if (customerId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(customerId));
        }

        cancellationToken.ThrowIfCancellationRequested();

        const string datasetCode = "ABS_DEMO_V1";

        string[] approvedCustomerNumbers =
        [
            "DEMO0001", "DEMO0002", "DEMO0003", "DEMO0004",
            "DEMO0005", "DEMO0006", "DEMO0007", "DEMO0008",
            "DEMO0009", "DEMO0010"
        ];

        bool datasetAuthorized = await _dbContext
            .SyntheticDataAuthorizations
            .AsNoTracking()
            .AnyAsync(
                authorization =>
                    authorization.DatasetCode == datasetCode &&
                    authorization.IsAuthorized &&
                    authorization.AuthorizedBy != "",
                cancellationToken);

        if (!datasetAuthorized)
        {
            return null;
        }

        var record = await _dbContext.Customers
            .AsNoTracking()
            .Include(customer => customer.IndividualCustomer)
            .SingleOrDefaultAsync(
                customer =>
                    customer.CustomerId == customerId &&
                    customer.CustomerTypeId ==
                        CustomerTypeConstants.IndividualId &&
                    approvedCustomerNumbers.Contains(
                        customer.CustomerNumber),
                cancellationToken);

        if (record is null)
        {
            return null;
        }

        return CustomerMapper.ToDomain(
            record,
            DateOnly.FromDateTime(DateTime.UtcNow));
    }
}

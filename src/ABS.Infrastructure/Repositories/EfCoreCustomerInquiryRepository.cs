using ABS.Infrastructure.Security;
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

        var approvedCustomerNumbers = PreviewFixtures.Customers
            .Select(customer => customer.CustomerNumber).ToArray();

        bool datasetAuthorized = await _dbContext
            .SyntheticDataAuthorizations
            .AsNoTracking()
            .AnyAsync(
                authorization =>
                    authorization.DatasetCode == PreviewFixtures.DatasetCode &&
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

        var customer = CustomerMapper.ToDomain(
            record,
            DateOnly.FromDateTime(DateTime.UtcNow));

        // A reused business number alone is not evidence of synthetic identity.
        return PreviewFixtures.Customers.Any(fixture =>
            fixture.CustomerNumber == customer.CustomerNumber &&
            fixture.Matches(customer.IndividualCustomer)) ? customer : null;
    }
}

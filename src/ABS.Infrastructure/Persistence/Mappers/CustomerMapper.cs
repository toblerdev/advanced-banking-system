using ABS.Domain.Entities;
using ABS.Infrastructure.Persistence.Models.Customer;

namespace ABS.Infrastructure.Persistence.Mappers;

public static class CustomerMapper
{
    public static Customer ToDomain(
        CustomerRecord record,
        DateOnly currentDate)
    {
        ArgumentNullException.ThrowIfNull(record);

        IndividualCustomerRecord individual =
            record.IndividualCustomer
            ?? throw new InvalidOperationException(
                "Individual customer persistence record is missing.");

        if (individual.CustomerId != record.CustomerId)
        {
            throw new InvalidOperationException(
                "Customer and individual customer identities do not match.");
        }

        return Customer.ReconstituteIndividual(
            record.CustomerId,
            record.CustomerNumber,
            record.CustomerTypeId,
            record.CustomerStatusId,
            individual.FirstName,
            individual.MiddleName,
            individual.LastName,
            individual.DateOfBirth,
            currentDate,
            record.StatusEffectiveFrom,
            record.CreatedAt,
            record.UpdatedAt);
    }

    public static CustomerRecord ToRecord(Customer customer)
    {
        ArgumentNullException.ThrowIfNull(customer);

        return new CustomerRecord
        {
            CustomerId = customer.CustomerId,
            CustomerNumber = customer.CustomerNumber,
            CustomerTypeId = customer.CustomerTypeId,
            CustomerStatusId = customer.CustomerStatusId,
            StatusEffectiveFrom = customer.StatusEffectiveFrom,
            CreatedAt = customer.CreatedAt,
            UpdatedAt = customer.UpdatedAt,
            IndividualCustomer = new IndividualCustomerRecord
            {
                CustomerId = customer.CustomerId,
                FirstName = customer.IndividualCustomer.FirstName,
                MiddleName = customer.IndividualCustomer.MiddleName,
                LastName = customer.IndividualCustomer.LastName,
                DateOfBirth = customer.IndividualCustomer.DateOfBirth
            }
        };
    }
}

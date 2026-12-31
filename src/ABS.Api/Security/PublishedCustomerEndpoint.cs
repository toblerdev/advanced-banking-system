using ABS.Application.Interfaces;
using ABS.Application.Models;
using ABS.Infrastructure.Security;

namespace ABS.Api.Security;

public static class PublishedCustomerEndpoint
{
    public static void MapPublishedCustomer(this WebApplication app)
    {
        app.MapGet("/api/preview/customers/{number}", GetPublishedCustomer)
            .AllowAnonymous()
            .Produces<CustomerInquiryResult>()
            .Produces(404)
            .Produces(503);

        app.MapGet("/api/preview/customers/{number}/accounts", GetPublishedCustomer)
            .WithMetadata(new LinkedAccountsEndpoint())
            .AllowAnonymous()
            .Produces<LinkedAccountResult[]>()
            .Produces(404).Produces(503);
    }

    internal static bool TryGetPublishedId(IConfiguration configuration, string number, out long id) =>
        long.TryParse(configuration[$"Preview:PublishedCustomers:{number}"], out id) && id > 0;

    private static async Task<IResult> GetPublishedCustomer(
        string number, HttpContext context, IConfiguration configuration, IServiceProvider services,
        CancellationToken cancellationToken)
    {
        var fixture = PreviewFixtures.Customers.SingleOrDefault(c => c.CustomerNumber == number);
        if (fixture is null || !TryGetPublishedId(configuration, number, out var id))
        {
            return Results.NotFound();
        }

        // The EF repository also requires live dataset authorization.
        var repository = services.GetService<ICustomerInquiryRepository>();
        if (repository is null)
        {
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        var result = await ReadFixtureAsync(repository, fixture, id, cancellationToken);
        return await LinkedAccountsEndpoint.RespondAsync(context, result, publicAccess: true);
    }

    internal static async Task<CustomerInquiryResult?> ReadFixtureAsync(
        ICustomerInquiryRepository repository, PreviewFixtures.Customer fixture,
        long id, CancellationToken cancellationToken)
    {
        var customer = await repository.GetByIdAsync(id, cancellationToken);
        return customer is not null && customer.CustomerId == id &&
            customer.CustomerNumber == fixture.CustomerNumber &&
            fixture.Matches(customer.IndividualCustomer)
                ? CustomerInquiryResult.FromDomain(customer)
                : null;
    }
}

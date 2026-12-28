using ABS.Application.Interfaces;
using ABS.Infrastructure;
using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace ABS.UnitTests;

public sealed class BankingPersistenceRegistrationTests
{
    [Fact]
    public void AddBankingPersistence_RegistersScopedServices()
    {
        var services = new ServiceCollection();

        services.AddBankingPersistence(
            "Host=127.0.0.1;Port=5433;Database=abs_test;Username=test");

        var contextRegistration = Assert.Single(
            services,
            descriptor =>
                descriptor.ServiceType == typeof(BankingDbContext));

        Assert.Equal(
            ServiceLifetime.Scoped,
            contextRegistration.Lifetime);

        var repositoryRegistration = Assert.Single(
            services,
            descriptor =>
                descriptor.ServiceType == typeof(EfCoreAccountRepository));

        Assert.Equal(
            ServiceLifetime.Scoped,
            repositoryRegistration.Lifetime);

        Assert.DoesNotContain(
            services,
            descriptor =>
                descriptor.ServiceType == typeof(IAccountRepository));

        using var provider = services.BuildServiceProvider(
            validateScopes: true);

        using var scope = provider.CreateScope();

        var firstContext =
            scope.ServiceProvider.GetRequiredService<BankingDbContext>();

        var secondContext =
            scope.ServiceProvider.GetRequiredService<BankingDbContext>();

        Assert.Same(firstContext, secondContext);

        var firstRepository =
            scope.ServiceProvider.GetRequiredService<EfCoreAccountRepository>();

        var secondRepository =
            scope.ServiceProvider.GetRequiredService<EfCoreAccountRepository>();

        Assert.Same(firstRepository, secondRepository);
    }
}

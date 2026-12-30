using System.Net;
using System.Text.Json;
using ABS.Application.Interfaces;
using ABS.Domain.Constants;
using ABS.Domain.Entities;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ABS.IntegrationTests;

public class AccountEndpointTests
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public AccountEndpointTests(
        WebApplicationFactory<Program> factory)
    {
        _factory = factory;

        _client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });
    }

    [Fact]
    public async Task GetAllAccounts_ReturnsOk()
    {
        using var response =
            await _client.GetAsync("/api/accounts");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    [Fact]
    public async Task GetAllAccounts_ReturnsJsonContentType()
    {
        using var response =
            await _client.GetAsync("/api/accounts");

        Assert.Equal(
            "application/json",
            response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task GetAllAccounts_ReturnsExpectedJson()
    {
        using var response =
            await _client.GetAsync("/api/accounts");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var body =
            await response.Content.ReadAsStringAsync();

        using var document = JsonDocument.Parse(body);

        var accounts = document.RootElement;

        Assert.Equal(JsonValueKind.Array, accounts.ValueKind);
        Assert.Equal(2, accounts.GetArrayLength());

        var checkingAccount = accounts.EnumerateArray()
            .Single(account =>
                account.GetProperty("accountId")
                    .GetInt64() == 1001L);

        AssertAccountResponse(
            checkingAccount,
            1001L,
            "Checking",
            2500.00m);

        var savingsAccount = accounts.EnumerateArray()
            .Single(account =>
                account.GetProperty("accountId")
                    .GetInt64() == 1002L);

        AssertAccountResponse(
            savingsAccount,
            1002L,
            "Savings",
            5000.00m);
    }

    [Fact]
    public async Task GetAllAccounts_ExposesOnlyApprovedProperties()
    {
        using var response =
            await _client.GetAsync("/api/accounts");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var body =
            await response.Content.ReadAsStringAsync();

        using var document = JsonDocument.Parse(body);

        Assert.Equal(
            JsonValueKind.Array,
            document.RootElement.ValueKind);

        Assert.Equal(
            2,
            document.RootElement.GetArrayLength());

        foreach (var account in
            document.RootElement.EnumerateArray())
        {
            AssertApprovedProperties(account);
        }
    }

    [Theory]
    [InlineData(1001L)]
    [InlineData(1002L)]
    public async Task GetAccountById_ValidId_ReturnsOk(
        long accountId)
    {
        using var response =
            await _client.GetAsync(
                $"/api/accounts/{accountId}");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    [Theory]
    [InlineData(1001L, "Checking", 2500)]
    [InlineData(1002L, "Savings", 5000)]
    public async Task GetAccountById_ReturnsExpectedJson(
        long accountId,
        string expectedAccountType,
        int expectedBalance)
    {
        using var response =
            await _client.GetAsync(
                $"/api/accounts/{accountId}");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var body =
            await response.Content.ReadAsStringAsync();

        using var document = JsonDocument.Parse(body);

        AssertAccountResponse(
            document.RootElement,
            accountId,
            expectedAccountType,
            (decimal)expectedBalance);
    }

    [Theory]
    [InlineData(1001L)]
    [InlineData(1002L)]
    public async Task GetAccountById_ExposesOnlyApprovedProperties(
        long accountId)
    {
        using var response =
            await _client.GetAsync(
                $"/api/accounts/{accountId}");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var body =
            await response.Content.ReadAsStringAsync();

        using var document = JsonDocument.Parse(body);

        AssertApprovedProperties(document.RootElement);
    }

    [Theory]
    [InlineData(9999L)]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(2147483648L)]
    [InlineData(3000000000L)]
    [InlineData(long.MaxValue)]
    [InlineData(long.MinValue)]
    public async Task GetAccountById_NonexistentId_ReturnsNotFound(
        long accountId)
    {
        using var response =
            await _client.GetAsync(
                $"/api/accounts/{accountId}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);

        var body =
            await response.Content.ReadAsStringAsync();

        using var document = JsonDocument.Parse(body);

        Assert.Equal(
            $"Account with ID {accountId} not found.",
            document.RootElement.GetString());
    }

    [Theory]
    [InlineData("9223372036854775808")]
    [InlineData("-9223372036854775809")]
    [InlineData("abc")]
    [InlineData("1001.5")]
    public async Task GetAccountById_InvalidRouteId_ReturnsNotFound(
        string accountId)
    {
        using var response =
            await _client.GetAsync(
                $"/api/accounts/{accountId}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Theory]
    [InlineData(2147483648L)]
    [InlineData(3000000000L)]
    [InlineData(long.MaxValue)]
    public async Task GetAccountById_Existing64BitId_ReturnsExpectedJson(
        long accountId)
    {
        var account = Create64BitAccount(accountId);

        using var factory =
            _factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    services.RemoveAll<IAccountRepository>();

                    services.AddSingleton<IAccountRepository>(
                        new TestAccountRepository(account));
                });
            });

        using var client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });

        using var response =
            await client.GetAsync(
                $"/api/accounts/{accountId}");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var body =
            await response.Content.ReadAsStringAsync();

        using var document = JsonDocument.Parse(body);

        AssertAccountResponse(
            document.RootElement,
            accountId,
            "Checking",
            2500.00m);

        AssertApprovedProperties(document.RootElement);
    }

    [Theory]
    [InlineData("Checking", 2500)]
    [InlineData("Savings", 5000)]
    [InlineData("Mortgage", 0)]
    public async Task GetTotalBalance_ValidAccountType_ReturnsExpectedBalance(
        string accountType,
        int expectedBalance)
    {
        using var response =
            await _client.GetAsync(
                $"/api/accounts/total-balance?accountType={accountType}");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var body =
            await response.Content.ReadAsStringAsync();

        using var document = JsonDocument.Parse(body);

        var result = document.RootElement;

        Assert.Equal(
            accountType,
            result.GetProperty("accountType").GetString());

        Assert.Equal(
            (decimal)expectedBalance,
            result.GetProperty("totalBalance").GetDecimal());
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task GetTotalBalance_InvalidAccountType_ReturnsBadRequest(
        string accountType)
    {
        var encodedAccountType =
            Uri.EscapeDataString(accountType);

        using var response =
            await _client.GetAsync(
                $"/api/accounts/total-balance?accountType={encodedAccountType}");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    private static void AssertAccountResponse(
        JsonElement account,
        long expectedAccountId,
        string expectedAccountType,
        decimal expectedBalance)
    {
        Assert.Equal(
            JsonValueKind.Object,
            account.ValueKind);

        Assert.Equal(
            expectedAccountId,
            account.GetProperty("accountId").GetInt64());

        Assert.Equal(
            expectedAccountType,
            account.GetProperty("accountType").GetString());

        Assert.Equal(
            expectedBalance,
            account.GetProperty("balance").GetDecimal());
    }

    private static void AssertApprovedProperties(
        JsonElement account)
    {
        Assert.Equal(
            JsonValueKind.Object,
            account.ValueKind);

        string[] expectedProperties =
        {
            "accountId",
            "accountType",
            "balance"
        };

        var actualProperties = account.EnumerateObject()
            .Select(property => property.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(
            expectedProperties,
            actualProperties);
    }

    private static BankAccount Create64BitAccount(
        long accountId)
    {
        var timestamp = new DateTimeOffset(
            2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        var product = AccountProduct.Reconstitute(
            accountProductId: 101L,
            accountTypeId: AccountTypeConstants.CheckingId,
            productCode: "BASIC_CHECKING",
            description: "Basic Checking",
            currencyCode: "USD",
            effectiveFrom: timestamp,
            createdAt: timestamp,
            updatedAt: timestamp,
            maxJointOwners: null,
            maxCoBorrowers: null,
            dormancyEnabled: null,
            dormancyThresholdDays: null,
            allowDormantDeposits: null,
            requireDormancyReactivation: null,
            minimumOpeningDeposit: 0.00m,
            minimumBalance: 0.00m,
            allowOverdraft: false,
            allowIndividualCustomers: true,
            allowOrganizationCustomers: false,
            isAssignable: true);

        return BankAccount.Reconstitute(
            accountId: accountId,
            accountNumber: "0000010003",
            product: product,
            status: AccountStatus.Open,
            balance: 2500.00m,
            statusEffectiveFrom: timestamp,
            productEffectiveFrom: timestamp,
            createdAt: timestamp,
            updatedAt: timestamp);
    }

    private sealed class TestAccountRepository
        : IAccountRepository
    {
        private readonly BankAccount _account;

        public TestAccountRepository(BankAccount account)
        {
            _account = account;
        }

        public Task<IReadOnlyList<BankAccount>> GetAllAccountsAsync(
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<IReadOnlyList<BankAccount>>(
                new[] { _account });
        }

        public Task<BankAccount?> GetAccountByIdAsync(
            long accountId,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<BankAccount?>(
                _account.AccountId == accountId ? _account : null);
        }

        public Task<decimal> GetTotalBalanceByAccountTypeAsync(
            string accountType,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(
                _account.AccountType == accountType
                    ? _account.Balance : 0.00m);
        }
    }
}

public sealed class AccountEndpointMonetaryTests
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public AccountEndpointMonetaryTests(
        WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    public static TheoryData<decimal> ExactBalances =>
        new()
        {
            0.00m,
            0.01m,
            0.10m,
            0.30m,
            102.48m,
            2500.01m,
            2500.33m,
            999_999_999_999_999.99m
        };

    private static BankAccount CreateAccount(decimal balance)
    {
        var repository =
            new ABS.Infrastructure.Repositories
                .InMemoryAccountRepository();

        var seededAccount =
            repository.GetAccountByIdAsync(1001L).GetAwaiter().GetResult()
            ?? throw new InvalidOperationException(
                "Expected seeded account was not found.");

        return BankAccount.Reconstitute(
            accountId: seededAccount.AccountId,
            accountNumber: seededAccount.AccountNumber,
            product: seededAccount.Product,
            status: AccountStatus.Open,
            balance: balance,
            statusEffectiveFrom:
                seededAccount.StatusEffectiveFrom,
            productEffectiveFrom:
                seededAccount.ProductEffectiveFrom,
            createdAt: seededAccount.CreatedAt,
            updatedAt: seededAccount.UpdatedAt);
    }

    private WebApplicationFactory<Program> CreateFactory(
        decimal balance)
    {
        var account = CreateAccount(balance);

        return _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IAccountRepository>();

                services.AddSingleton<IAccountRepository>(
                    new MonetaryTestRepository(account));
            });
        });
    }

    [Theory]
    [MemberData(nameof(ExactBalances))]
    public async Task GetAccountById_PreservesExactBalance(
        decimal expectedBalance)
    {
        using var factory = CreateFactory(expectedBalance);

        using var client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });

        using var response =
            await client.GetAsync("/api/accounts/1001");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var result = document.RootElement;
        var balance = result.GetProperty("balance");

        Assert.Equal(JsonValueKind.Number, balance.ValueKind);

        Assert.Equal(
            expectedBalance,
            balance.GetDecimal());

        Assert.Equal(
            1001L,
            result.GetProperty("accountId").GetInt64());

        Assert.Equal(
            "Checking",
            result.GetProperty("accountType").GetString());

        Assert.Equal(
            3,
            result.EnumerateObject().Count());
    }

    [Theory]
    [MemberData(nameof(ExactBalances))]
    public async Task GetTotalBalance_PreservesExactTotal(
        decimal expectedBalance)
    {
        using var factory = CreateFactory(expectedBalance);

        using var client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });

        using var response = await client.GetAsync(
            "/api/accounts/total-balance?accountType=Checking");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var result = document.RootElement;
        var total = result.GetProperty("totalBalance");

        Assert.Equal(JsonValueKind.Number, total.ValueKind);

        Assert.Equal(
            expectedBalance,
            total.GetDecimal());

        Assert.Equal(
            "Checking",
            result.GetProperty("accountType").GetString());

        Assert.Equal(
            2,
            result.EnumerateObject().Count());
    }

    private sealed class MonetaryTestRepository
        : IAccountRepository
    {
        private readonly BankAccount _account;

        public MonetaryTestRepository(BankAccount account)
        {
            _account = account;
        }

        public Task<IReadOnlyList<BankAccount>> GetAllAccountsAsync(
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<IReadOnlyList<BankAccount>>(
                new[] { _account });
        }

        public Task<BankAccount?> GetAccountByIdAsync(
            long accountId,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<BankAccount?>(
                _account.AccountId == accountId ? _account : null);
        }

        public Task<decimal> GetTotalBalanceByAccountTypeAsync(
            string accountType,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var balances = new[] { _account }
                .Where(account =>
                    account.AccountType == accountType)
                .Select(account => account.CurrentBalance);

            return Task.FromResult(
                ABS.Domain.Services.MonetaryAggregation
                    .Sum(balances, _account.Currency)
                    .ToDecimal());
        }
    }
}

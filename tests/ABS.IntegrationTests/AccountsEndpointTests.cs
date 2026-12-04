using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Runtime.InteropServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ABS.IntegrationTests;

public class AccountEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public AccountEndpointTests(
        WebApplicationFactory<Program> factory)
    {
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
        // Act
        var response = await _client.GetAsync("/api/accounts");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetAllAccounts_ReturnsJsoncontentType()
    {
        // Act
        var response = await _client.GetAsync("/api/accounts");

        // Assert
        Assert.Equal(
            "application/json",
            response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task GetAllAccounts_ReturnsExpetedJson()
    {
        // Act
        var response = await _client.GetAsync("/api/accounts");
        var body = await response.Content.ReadAsStringAsync();

        using var document = JsonDocument.Parse(body);

        var accounts = document.RootElement;

        // Assert
        Assert.Equal(JsonValueKind.Array, accounts.ValueKind);
        Assert.Equal(2, accounts.GetArrayLength());

        var checkingAccount = accounts.EnumerateArray()
            .Single(account =>
                account.GetProperty("accountId").GetInt32() == 1001);
        Assert.Equal("Checking",
            checkingAccount.GetProperty("accountType").GetString());

        Assert.Equal(2500.00m,
            checkingAccount.GetProperty("balance").GetDecimal());

        var savingsAccount = accounts.EnumerateArray();

    }

    [Theory]
    [InlineData(1001)]
    [InlineData(1002)]
    public async Task GetAccountById_ValidId_ReturnsOk(int accountId)
    {
        // Act
        var response = await _client.GetAsync($"/api/accounts/{accountId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData(1001, "Checking", 2500)]
    [InlineData(1002, "Savings", 5000)]
    public async Task GetAccountById_ReturnsExpectedJson(
        int accountId,
        string expectedAccountType,
        decimal expectedBalance)
    {
        // Act
        var response = await _client.GetAsync($"/api/accounts/{accountId}");

        var body = await response.Content.ReadAsStringAsync();

        using var document = JsonDocument.Parse(body);

        var account = document.RootElement;

        // Assert
        Assert.Equal(JsonValueKind.Object, account.ValueKind);
        Assert.Equal(accountId, account.GetProperty("accountId").GetInt32());
        Assert.Equal(expectedAccountType, account.GetProperty("accountType").GetString());
        Assert.Equal(expectedBalance, account.GetProperty("balance").GetDecimal());
    }

    [Theory]
    [InlineData(9999)]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task GetAccountById_NonexistentId_ReturnsNotFound(int accountId)
    {
        // Act
        var response = await _client.GetAsync($"/api/accounts/{accountId}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("Checking", 2500)]
    [InlineData("Savings", 5000)]
    public async Task GetTotalBalance_ValidAccountType_ReturnsExpectedBalance(
        string accountType, decimal expectedBalance)
    {
        // Act
        var response = await _client.GetAsync($"/api/accounts/total-balance?accountType={accountType}");

        var body = await response.Content.ReadAsStringAsync();

        using var document = JsonDocument.Parse(body);

        var result = document.RootElement;

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(accountType, result.GetProperty("accountType").GetString());
        Assert.Equal(expectedBalance, result.GetProperty("totalBalance").GetDecimal());
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task GetTotalBalance_INvalidAccountType_ReturnsBadReques(string accountType)
    {
        // Arrange
        var encodedAccountType = Uri.EscapeDataString(accountType);

        // Act
        var response = await _client.GetAsync(
            $"/api/accounts/total-balance?accountType={encodedAccountType}");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }


}
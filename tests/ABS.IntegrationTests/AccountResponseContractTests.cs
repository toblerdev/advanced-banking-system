using System.Text.Json;
using ABS.Api.DTOS;

namespace ABS.IntegrationTests;

public sealed class AccountResponseContractTests
{
    private static readonly JsonSerializerOptions WebOptions =
        new(JsonSerializerDefaults.Web);

    [Theory]
    [InlineData(0.00)]
    [InlineData(0.01)]
    [InlineData(0.10)]
    [InlineData(0.30)]
    [InlineData(102.48)]
    [InlineData(2500.01)]
    [InlineData(2500.33)]
    public void AccountResponse_PreservesExactDecimalBalance(
        decimal balance)
    {
        var response = new AccountResponseDTO(
            1001L,
            "Checking",
            balance);

        var json = JsonSerializer.Serialize(response, WebOptions);

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        Assert.Equal(3, root.EnumerateObject().Count());
        Assert.Equal(1001L, root.GetProperty("accountId").GetInt64());
        Assert.Equal("Checking", root.GetProperty("accountType").GetString());
        Assert.Equal(balance, root.GetProperty("balance").GetDecimal());
    }

    [Theory]
    [InlineData(2147483648L)]
    [InlineData(3000000000L)]
    [InlineData(long.MaxValue)]
    public void AccountResponse_Preserves64BitIdentifiers(long accountId)
    {
        var response = new AccountResponseDTO(
            accountId,
            "Checking",
            2500.00m);

        var json = JsonSerializer.Serialize(response, WebOptions);

        using var document = JsonDocument.Parse(json);

        Assert.Equal(
            accountId,
            document.RootElement.GetProperty("accountId").GetInt64());
    }

    [Theory]
    [InlineData(0.00)]
    [InlineData(0.01)]
    [InlineData(0.10)]
    [InlineData(0.30)]
    [InlineData(102.48)]
    [InlineData(2500.01)]
    [InlineData(2500.33)]
    public void TotalBalanceResponse_PreservesExactDecimalTotal(
        decimal balance)
    {
        var response = new AccountTotalBalanceDTO(
            "Checking",
            balance);

        var json = JsonSerializer.Serialize(response, WebOptions);

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        Assert.Equal(2, root.EnumerateObject().Count());
        Assert.Equal("Checking", root.GetProperty("accountType").GetString());
        Assert.Equal(balance, root.GetProperty("totalBalance").GetDecimal());
    }
}

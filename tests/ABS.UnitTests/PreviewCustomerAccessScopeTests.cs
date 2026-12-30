using ABS.Application.Interfaces;
using ABS.Infrastructure.Security;

namespace ABS.UnitTests;

public sealed class PreviewCustomerAccessScopeTests
{
    private static ICustomerAccessScope CreateScope()
    {
        return new PreviewCustomerAccessScope(
            new Dictionary<string, IReadOnlyCollection<long>>
            {
                ["operator-a"] = new long[] { 1001, 1002 },
                ["operator-b"] = new long[] { 2001 }
            });
    }

    [Theory]
    [InlineData("operator-a", 1001)]
    [InlineData("operator-a", 1002)]
    [InlineData("operator-b", 2001)]
    public async Task AssignedCustomer_AllowsAccess(
        string operatorSubject,
        long customerId)
    {
        var scope = CreateScope();

        Assert.True(await scope.CanReadCustomerAsync(
            operatorSubject, customerId));
    }

    [Theory]
    [InlineData("operator-a", 2001)]
    [InlineData("operator-b", 1001)]
    [InlineData("operator-b", 1002)]
    [InlineData("unknown-operator", 1001)]
    [InlineData("", 1001)]
    [InlineData(" ", 1001)]
    [InlineData("operator-a", 0)]
    [InlineData("operator-a", -1)]
    [InlineData("operator-a", 999999)]
    public async Task UnassignedOrInvalidCustomer_DeniesAccess(
        string operatorSubject,
        long customerId)
    {
        var scope = CreateScope();

        Assert.False(await scope.CanReadCustomerAsync(
            operatorSubject, customerId));
    }

    [Fact]
    public async Task EmptyMapping_DeniesAllAccess()
    {
        var scope = new PreviewCustomerAccessScope(
            new Dictionary<string, IReadOnlyCollection<long>>());

        Assert.False(await scope.CanReadCustomerAsync(
            "operator-a", 1001));
    }

    [Fact]
    public async Task Cancellation_IsHonored()
    {
        var scope = CreateScope();

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => scope.CanReadCustomerAsync(
                "operator-a",
                1001,
                cancellation.Token));
    }
}

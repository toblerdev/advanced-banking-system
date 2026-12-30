using ABS.Infrastructure.Security;
using Xunit;

namespace ABS.IntegrationTests;

public sealed class PreviewDatabaseIdentityVerifierTests
{
    private readonly PreviewDatabaseIdentityVerifier _verifier = new();

    [Theory]
    [InlineData(null, "abs_demo", "abs_preview_write", "127.0.0.1", 5433)]
    [InlineData("", "abs_demo", "abs_preview_write", "127.0.0.1", 5433)]
    [InlineData(" ", "abs_demo", "abs_preview_write", "127.0.0.1", 5433)]
    [InlineData("Host=127.0.0.1;Port=5433;Database=abs_demo;Username=abs_preview_write",
        "", "abs_preview_write", "127.0.0.1", 5433)]
    [InlineData("Host=127.0.0.1;Port=5433;Database=abs_demo;Username=abs_preview_write",
        "abs_demo", "", "127.0.0.1", 5433)]
    [InlineData("Host=127.0.0.1;Port=5433;Database=abs_demo;Username=abs_preview_write",
        "abs_demo", "abs_preview_write", "", 5433)]
    [InlineData("Host=127.0.0.1;Port=5433;Database=abs_demo;Username=abs_preview_write",
        "abs_demo", "abs_preview_write", "127.0.0.1", 0)]
    [InlineData("Host=127.0.0.1;Port=5433;Database=abs_demo;Username=abs_preview_write",
        "abs_demo", "abs_preview_write", "127.0.0.1", 65536)]
    public async Task InvalidConfiguration_IsRejected(
        string? connectionString,
        string expectedDatabase,
        string expectedRole,
        string expectedHost,
        int expectedPort)
    {
        bool result = await _verifier.VerifyAsync(
            connectionString!,
            expectedDatabase,
            expectedRole,
            expectedHost,
            expectedPort);

        Assert.False(result);
    }

    [Theory]
    [InlineData("other_database", "abs_preview_write", "127.0.0.1", 5433)]
    [InlineData("abs_demo", "other_role", "127.0.0.1", 5433)]
    [InlineData("abs_demo", "abs_preview_write", "localhost", 5433)]
    [InlineData("abs_demo", "abs_preview_write", "127.0.0.1", 5432)]
    public async Task ConnectionIdentityMismatch_IsRejected(
        string expectedDatabase,
        string expectedRole,
        string expectedHost,
        int expectedPort)
    {
        const string connectionString =
            "Host=127.0.0.1;Port=5433;Database=abs_demo;" +
            "Username=abs_preview_write";

        bool result = await _verifier.VerifyAsync(
            connectionString,
            expectedDatabase,
            expectedRole,
            expectedHost,
            expectedPort);

        Assert.False(result);
    }

    [Fact]
    public async Task MalformedConnectionString_IsRejected()
    {
        bool result = await _verifier.VerifyAsync(
            "This is not a PostgreSQL connection string",
            "abs_demo",
            "abs_preview_write",
            "127.0.0.1",
            5433);

        Assert.False(result);
    }

    [Fact]
    public async Task UnavailableDatabase_IsRejected()
    {
        const string connectionString =
            "Host=127.0.0.1;Port=1;Database=abs_demo;" +
            "Username=abs_preview_write;Timeout=1;Pooling=false";

        bool result = await _verifier.VerifyAsync(
            connectionString,
            "abs_demo",
            "abs_preview_write",
            "127.0.0.1",
            1);

        Assert.False(result);
    }
}

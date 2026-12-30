using ABS.Infrastructure.Security;
using Xunit;

namespace ABS.IntegrationTests;

public sealed class PreviewDatabaseAuthorizationPreflightTests
{
    [Fact]
    public async Task NullDatabaseContext_IsRejected()
    {
        var preflight = new PreviewDatabaseAuthorizationPreflight();

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => preflight.VerifyAsync(null!));
    }

    [Fact]
    public void AuthorizationCode_IsSeparateFromSeederAuthorization()
    {
        Assert.Equal(
            "ABS_PREVIEW_CREATE_V1",
            PreviewDatabaseAuthorizationPreflight.AuthorizationCode);

        Assert.NotEqual(
            "ABS_DEMO_V1",
            PreviewDatabaseAuthorizationPreflight.AuthorizationCode);
    }
}

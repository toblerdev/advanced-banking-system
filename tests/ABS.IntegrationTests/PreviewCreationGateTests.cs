using ABS.Api.Security;
using Microsoft.Extensions.Configuration;

namespace ABS.IntegrationTests;

public sealed class PreviewCreationGateTests
{
    [Fact]
    public void MissingConfiguration_DisablesCreation()
    {
        var gate = CreateGate();

        Assert.False(gate.IsEnabled);
    }

    [Fact]
    public void EnabledWithoutDatabaseMode_DisablesCreation()
    {
        var gate = CreateGate(
            ("Preview:Creation:Enabled", "true"));

        Assert.False(gate.IsEnabled);
    }

    [Fact]
    public void DatabaseModeWithoutEnablement_DisablesCreation()
    {
        var gate = CreateGate(
            ("Preview:Creation:DatabaseMode", "IsolatedSynthetic"));

        Assert.False(gate.IsEnabled);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    [InlineData("isolatedsynthetic")]
    [InlineData("")]
    public void IncorrectDatabaseMode_DisablesCreation(string mode)
    {
        var gate = CreateGate(
            ("Preview:Creation:Enabled", "true"),
            ("Preview:Creation:DatabaseMode", mode));

        Assert.False(gate.IsEnabled);
    }

    [Fact]
    public void ExplicitValidConfiguration_EnablesPreliminaryGate()
    {
        var gate = CreateGate(
            ("Preview:Creation:Enabled", "true"),
            ("Preview:Creation:DatabaseMode", "IsolatedSynthetic"));

        Assert.True(gate.IsEnabled);
    }

    private static PreviewCreationGate CreateGate(
        params (string Key, string Value)[] settings)
    {
        var values = settings.ToDictionary(
            item => item.Key,
            item => (string?)item.Value);

        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();

        return new PreviewCreationGate(configuration);
    }
}

namespace ABS.Api.Security;

/// <summary>
/// Controls whether synthetic preview creation may be considered.
/// This is a preliminary gate, not proof of database isolation.
/// </summary>
public sealed class PreviewCreationGate
{
    public bool IsEnabled { get; }

    public PreviewCreationGate(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        IsEnabled =
            configuration.GetValue<bool>("Preview:Creation:Enabled") &&
            string.Equals(
                configuration["Preview:Creation:DatabaseMode"],
                "IsolatedSynthetic",
                StringComparison.Ordinal);
    }
}

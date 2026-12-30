namespace ABS.Infrastructure.Security;

/// <summary>
/// Expected identity of an explicitly approved preview database.
/// Values must come from trusted deployment configuration,
/// never from customer creation requests.
/// </summary>
public sealed record PreviewDatabaseIdentity
{
    public string Database { get; }
    public string Role { get; }
    public string Host { get; }
    public int Port { get; }

    public PreviewDatabaseIdentity(
        string database,
        string role,
        string host,
        int port)
    {
        if (string.IsNullOrWhiteSpace(database))
            throw new ArgumentException(
                "Database name is required.", nameof(database));

        if (string.IsNullOrWhiteSpace(role))
            throw new ArgumentException(
                "Database role is required.", nameof(role));

        if (string.IsNullOrWhiteSpace(host))
            throw new ArgumentException(
                "Database host is required.", nameof(host));

        if (port is < 1 or > 65535)
            throw new ArgumentOutOfRangeException(nameof(port));

        Database = database;
        Role = role;
        Host = host;
        Port = port;
    }
}

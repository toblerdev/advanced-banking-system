
using System.Xml.Linq;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Npgsql;

Console.WriteLine("========================================");
Console.WriteLine(" ToblerIQ | ABS Database Check");
Console.WriteLine("========================================");
Console.WriteLine();

const string expectedHost = "127.0.0.1";
const int expectedPort = 5433;
const string expectedDatabase = "abs_dev";
const string expectedUsername = "abs_app";

try
{
    // Locate the ABS.Api project file.

    string apiProjectPath = Path.Combine(
        Directory.GetCurrentDirectory(),
        "src",
        "ABS.Api",
        "ABS.Api.csproj"
    );

    if (!File.Exists(apiProjectPath))
    {
        Console.WriteLine(
            "[FAIL] Run this utility from the repository root."
        );

        return 1;
    }

    // Retrieve the existing User Secrets identifier.

    XDocument apiProject = XDocument.Load(apiProjectPath);

    string? userSecretsId = apiProject
        .Descendants("UserSecretsId")
        .FirstOrDefault()
        ?.Value;

    if (string.IsNullOrWhiteSpace(userSecretsId))
    {
        Console.WriteLine(
            "[FAIL] ABS.Api UserSecretsId was not found."
        );

        return 1;
    }

    // Load the existing User Secrets configuration.

    IConfiguration configuration = new ConfigurationBuilder()
        .AddUserSecrets(userSecretsId)
        .Build();

    string? connectionString =
        configuration.GetConnectionString("AbsDatabase");

    // DB-01: Verify connection configuration exists.

    if (!HasConnectionConfiguration(connectionString))
    {
        Console.WriteLine(
            "[FAIL] DB-01: Connection configuration missing."
        );

        return 1;
    }

    Console.WriteLine(
        "[PASS] DB-01: Connection configuration found."
    );

    // DB-02: Verify connection string syntax.

    NpgsqlConnectionStringBuilder connectionSettings;

    try
    {
        connectionSettings =
            new NpgsqlConnectionStringBuilder(connectionString!);
    }
    catch (ArgumentException)
    {
        Console.WriteLine(
            "[FAIL] DB-02: Invalid connection string."
        );

        return 1;
    }

    Console.WriteLine(
        "[PASS] DB-02: Connection string is valid."
    );

    // DB-03: Verify the intended database target.

    if (!IsExpectedDatabaseTarget(connectionSettings))
    {
        Console.WriteLine(
            "[FAIL] DB-03: Unexpected database target."
        );

        return 1;
    }

    Console.WriteLine(
        "[PASS] DB-03: Database target verified."
    );

    Console.WriteLine();
    Console.WriteLine($"Host:     {connectionSettings.Host}");
    Console.WriteLine($"Port:     {connectionSettings.Port}");
    Console.WriteLine($"Database: {connectionSettings.Database}");
    Console.WriteLine($"Username: {connectionSettings.Username}");

    Console.WriteLine();
    Console.WriteLine("Starting PostgreSQL connectivity tests...");
    Console.WriteLine();

    // DB-04: Establish an authenticated connection.

    await using (
        var connection = new NpgsqlConnection(
            connectionSettings.ConnectionString
        )
    )
    {
        await connection.OpenAsync();

        Console.WriteLine(
            "[PASS] DB-04: Npgsql connection successful."
        );

        // Execute a read-only verification query.

        const string verificationSql = """
            SELECT current_database(),
                   current_user,
                   inet_server_port(),
                   1;
            """;

        await using var command =
            new NpgsqlCommand(verificationSql, connection);

        await using var reader =
            await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
        {
            Console.WriteLine(
                "[FAIL] Verification query returned no results."
            );

            return 1;
        }

        string actualDatabase = reader.GetString(0);
        string actualUsername = reader.GetString(1);
        int actualPort = reader.GetInt32(2);
        int queryResult = reader.GetInt32(3);

        // DB-05: Verify the connected database.

        if (actualDatabase != expectedDatabase)
        {
            Console.WriteLine(
                "[FAIL] DB-05: Unexpected connected database."
            );

            return 1;
        }

        Console.WriteLine(
            $"[PASS] DB-05: Database: {actualDatabase}"
        );

        // DB-06: Verify the authenticated role.

        if (actualUsername != expectedUsername)
        {
            Console.WriteLine(
                "[FAIL] DB-06: Unexpected authenticated role."
            );

            return 1;
        }

        Console.WriteLine(
            $"[PASS] DB-06: Role: {actualUsername}"
        );

        // DB-07: Verify the actual server port.

        if (actualPort != expectedPort)
        {
            Console.WriteLine(
                "[FAIL] DB-07: Unexpected server port."
            );

            return 1;
        }

        Console.WriteLine(
            $"[PASS] DB-07: Server port: {actualPort}"
        );

        // DB-08: Verify successful SQL execution.

        if (queryResult != 1)
        {
            Console.WriteLine(
                "[FAIL] DB-08: Unexpected query result."
            );

            return 1;
        }

        Console.WriteLine(
            "[PASS] DB-08: Read-only query successful."
        );
    }

    Console.WriteLine();
    Console.WriteLine("Starting EF Core connectivity test...");
    Console.WriteLine();

    // DB-09: Verify EF Core database connectivity.

    var options =
        new DbContextOptionsBuilder<VerificationDbContext>()
            .UseNpgsql(connectionSettings.ConnectionString)
            .Options;

    await using (
        var dbContext = new VerificationDbContext(options)
    )
    {
        bool canConnect =
            await dbContext.Database.CanConnectAsync();

        if (!canConnect)
        {
            Console.WriteLine(
                "[FAIL] DB-09: EF Core connectivity failed."
            );

            return 1;
        }

        Console.WriteLine(
            "[PASS] DB-09: EF Core connectivity successful."
        );
    }

    Console.WriteLine();
    Console.WriteLine("Starting negative verification tests...");
    Console.WriteLine();

    // DB-10: Verify invalid password rejection.

    var invalidPasswordSettings =
        new NpgsqlConnectionStringBuilder(
            connectionSettings.ConnectionString
        )
        {
            Password = Guid.NewGuid().ToString("N"),
            Pooling = false
        };

    bool authenticationRejected = false;

    try
    {
        await using var invalidConnection =
            new NpgsqlConnection(
                invalidPasswordSettings.ConnectionString
            );

        await invalidConnection.OpenAsync();
    }
    catch (PostgresException exception)
        when (exception.SqlState ==
              PostgresErrorCodes.InvalidPassword)
    {
        authenticationRejected = true;
    }

    if (!authenticationRejected)
    {
        Console.WriteLine(
            "[FAIL] DB-10: Invalid credentials were accepted."
        );

        return 1;
    }

    Console.WriteLine(
        "[PASS] DB-10: Invalid credentials rejected."
    );

    // DB-11: Verify missing configuration rejection.

    bool missingConfigurationRejected =
        !HasConnectionConfiguration(null) &&
        !HasConnectionConfiguration(string.Empty) &&
        !HasConnectionConfiguration("   ");

    if (!missingConfigurationRejected)
    {
        Console.WriteLine(
            "[FAIL] DB-11: Missing configuration accepted."
        );

        return 1;
    }

    Console.WriteLine(
        "[PASS] DB-11: Missing configuration rejected."
    );

    // DB-12: Verify unexpected database target rejection.
    // These tests operate entirely in memory.

    var invalidHostSettings =
        new NpgsqlConnectionStringBuilder(
            connectionSettings.ConnectionString
        )
        {
            Host = "192.0.2.1"
        };

    var invalidPortSettings =
        new NpgsqlConnectionStringBuilder(
            connectionSettings.ConnectionString
        )
        {
            Port = 5432
        };

    var invalidDatabaseSettings =
        new NpgsqlConnectionStringBuilder(
            connectionSettings.ConnectionString
        )
        {
            Database = "unexpected_database"
        };

    var invalidRoleSettings =
        new NpgsqlConnectionStringBuilder(
            connectionSettings.ConnectionString
        )
        {
            Username = "unexpected_role"
        };

    bool invalidTargetsRejected =
        !IsExpectedDatabaseTarget(invalidHostSettings) &&
        !IsExpectedDatabaseTarget(invalidPortSettings) &&
        !IsExpectedDatabaseTarget(invalidDatabaseSettings) &&
        !IsExpectedDatabaseTarget(invalidRoleSettings);

    if (!invalidTargetsRejected)
    {
        Console.WriteLine(
            "[FAIL] DB-12: Unexpected database target accepted."
        );

        return 1;
    }

    Console.WriteLine(
        "[PASS] DB-12: Unexpected database targets rejected."
    );

    // Final verification results.

    Console.WriteLine();
    Console.WriteLine("Database connectivity verification completed.");
    Console.WriteLine("Results: 12 passed / 0 failed");

    return 0;
}
catch (Exception exception)
{
    // Do not expose raw exception messages or credentials.

    Console.WriteLine(
        $"[FAIL] Unexpected error: {exception.GetType().Name}"
    );

    return 1;
}

// Reusable configuration validation functions.

static bool HasConnectionConfiguration(
    string? connectionString
)
{
    return !string.IsNullOrWhiteSpace(connectionString);
}

bool IsExpectedDatabaseTarget(
    NpgsqlConnectionStringBuilder settings
)
{
    return
        settings.Host == expectedHost &&
        settings.Port == expectedPort &&
        settings.Database == expectedDatabase &&
        settings.Username == expectedUsername;
}

// Verification-only EF Core database context.
// The permanent ABS DbContext will be implemented in ABS-24.

internal sealed class VerificationDbContext : DbContext
{
    public VerificationDbContext(
        DbContextOptions<VerificationDbContext> options
    ) : base(options)
    {
    }
}

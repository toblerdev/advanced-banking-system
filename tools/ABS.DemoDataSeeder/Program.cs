using Npgsql;
using Microsoft.Extensions.Configuration;

Console.WriteLine("========================================");
Console.WriteLine(" ToblerIQ | ABS Synthetic Data Seeder");
Console.WriteLine("========================================");

const string confirmationFlag = "--confirm-synthetic-seed";
const string commitFlag = "--commit-synthetic-seed";
const string environmentOption = "--environment";
const string connectionOption = "--connection-env";

bool commitRequested = args.Contains(
    commitFlag, StringComparer.Ordinal);

var permittedArguments = new HashSet<string>(
    StringComparer.Ordinal)
{
    confirmationFlag,
    commitFlag,
    environmentOption,
    connectionOption
};

var seenOptions = new HashSet<string>(StringComparer.Ordinal);

for (int i = 0; i < args.Length; i++)
{
    string argument = args[i];

    if (!permittedArguments.Contains(argument))
    {
        Console.Error.WriteLine(
            $"[REJECTED] Unknown argument: {argument}");
        return 1;
    }

    if (!seenOptions.Add(argument))
    {
        Console.Error.WriteLine(
            $"[REJECTED] Duplicate argument: {argument}");
        return 1;
    }

    if (argument is "--environment" or "--connection-env")
    {
        if (i + 1 >= args.Length ||
            args[i + 1].StartsWith("--", StringComparison.Ordinal))
        {
            Console.Error.WriteLine(
                $"[REJECTED] Missing value for {argument}");
            return 1;
        }

        i++;
    }
}

static int Reject(string reason)
{
    Console.Error.WriteLine($"[REJECTED] {reason}");
    return 1;
}

static string? GetOption(string[] arguments, string name)
{
    int index = Array.IndexOf(arguments, name);

    if (index < 0 || index + 1 >= arguments.Length)
    {
        return null;
    }

    return arguments[index + 1];
}

if (!args.Contains(confirmationFlag, StringComparer.Ordinal))
{
    return Reject("Explicit confirmation is required.");
}

string? environment = GetOption(args, environmentOption);

if (environment is not ("Development" or "Demo" or "AcceptanceTest"))
{
    return Reject("Only Development, Demo, or AcceptanceTest is permitted.");
}

string? connectionVariable = GetOption(args, connectionOption);

if (string.IsNullOrWhiteSpace(connectionVariable) ||
    !connectionVariable.StartsWith(
        "ABS_DEMO_",
        StringComparison.Ordinal))
{
    return Reject("An ABS_DEMO_ connection variable is required.");
}

if (environment == "AcceptanceTest" &&
    connectionVariable != "ABS_DEMO_ACCEPTANCE_CONNECTION")
{
    return Reject(
        "AcceptanceTest requires ABS_DEMO_ACCEPTANCE_CONNECTION.");
}

string? connectionString =
    Environment.GetEnvironmentVariable(connectionVariable);

if (string.IsNullOrWhiteSpace(connectionString) &&
    connectionVariable == "ABS_DEMO_USER_SECRETS")
{
    const string userSecretsId =
        "30e7fa79-d605-47a4-bb2b-a8292612ab28";

    IConfiguration configuration = new ConfigurationBuilder()
        .AddUserSecrets(userSecretsId)
        .Build();

    connectionString =
        configuration.GetConnectionString("AbsDemoSeed");
}

if (string.IsNullOrWhiteSpace(connectionString))
{
    return Reject("The specified connection configuration is missing.");
}

NpgsqlConnectionStringBuilder settings;

try
{
    settings = new NpgsqlConnectionStringBuilder(connectionString);
}
catch (ArgumentException)
{
    return Reject("Invalid PostgreSQL connection configuration.");
}

string expectedDatabase = environment switch
{
    "Development" => "abs_dev",
    "Demo" => "abs_demo",
    "AcceptanceTest" => "abs_persistence_test",
    _ => throw new InvalidOperationException(
        "Unsupported environment.")
};

if (!string.Equals(
        settings.Database,
        expectedDatabase,
        StringComparison.Ordinal))
{
    return Reject("Unexpected database name.");
}

string expectedRole = environment == "AcceptanceTest"
    ? "abs_persistence_test"
    : "abs_demo_seed";

if (string.IsNullOrWhiteSpace(settings.Host) ||
    !string.Equals(
        settings.Username,
        expectedRole,
        StringComparison.Ordinal))
{
    return Reject($"The dedicated {expectedRole} role is required.");
}

if ((environment is "Development" or "AcceptanceTest") &&
    (!string.Equals(
        settings.Host,
        "127.0.0.1",
        StringComparison.Ordinal) ||
     settings.Port != 5433))
{
    return Reject("Unexpected development or acceptance database host or port.");
}

Console.WriteLine("[PASS] Explicit confirmation supplied.");
Console.WriteLine($"[PASS] Environment: {environment}");
Console.WriteLine($"[PASS] Database: {settings.Database}");
Console.WriteLine("[PASS] Connection configuration validated.");
Console.WriteLine(commitRequested
    ? "[MODE] Permanent insertion requested; commit safeguards required."
    : "[SAFE] Rollback-only execution mode.");

int expectedPort = environment is "Development" or "AcceptanceTest"
    ? 5433
    : settings.Port;

try
{
    bool verified = await ABS.DemoDataSeeder.DatabasePreflight.VerifyAsync(
        connectionString,
        expectedDatabase,
        expectedRole,
        expectedPort);

    if (!verified)
    {
        return 1;
    }
}
catch (PostgresException ex)
{
    Console.Error.WriteLine(
        $"[DIAGNOSTIC] SQLSTATE: {ex.SqlState}");

    Console.Error.WriteLine(
        $"[DIAGNOSTIC] Message: {ex.MessageText}");

    return Reject("PostgreSQL migration verification failed.");
}
catch (NpgsqlException ex)
{
    Console.Error.WriteLine(
        $"[DIAGNOSTIC] Exception type: {ex.GetType().Name}");

    return Reject("PostgreSQL connection or verification failed.");
}
catch (TimeoutException)
{
    return Reject("Database verification timed out.");
}

ABS.DemoDataSeeder.SyntheticDataset.Validate();

Console.WriteLine("[PASS] Synthetic dataset definitions validated.");
Console.WriteLine("[PASS] Read-only database preflight completed.");

if (commitRequested)
{
    Console.WriteLine("[MODE] Beginning authorized synthetic dataset insertion.");

    await ABS.DemoDataSeeder.SyntheticDatasetSeeder
        .RunCommitAsync(connectionString);

    Console.WriteLine("[PASS] Commit operation completed.");
}
else
{
    Console.WriteLine("[TEST] Beginning rollback-only synthetic dataset test.");

    await ABS.DemoDataSeeder.SyntheticDatasetSeeder
        .RunRollbackTestAsync(connectionString);

    Console.WriteLine("[PASS] Rollback-only synthetic dataset test completed.");
}

return 0;

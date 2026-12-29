using System.Diagnostics;

namespace ABS.DemoDataSeeder.Tests;

public sealed class SeederAcceptanceModeTests
{
    [Fact]
    public async Task AcceptanceTest_RejectsWrongConnectionVariable()
    {
        var result = await RunSeederAsync(
            "ABS_DEMO_WRONG_CONNECTION",
            null);

        Assert.NotEqual(0, result.ExitCode);
        Assert.Contains(
            "[REJECTED] AcceptanceTest requires ABS_DEMO_ACCEPTANCE_CONNECTION.",
            result.Output);
    }

    [Fact]
    public async Task AcceptanceTest_RejectsMissingConnection()
    {
        var result = await RunSeederAsync(
            "ABS_DEMO_ACCEPTANCE_CONNECTION",
            null);

        Assert.NotEqual(0, result.ExitCode);
        Assert.Contains(
            "[REJECTED] The specified connection configuration is missing.",
            result.Output);
    }

    [Theory]
    [InlineData(
        "Host=127.0.0.1;Port=5433;Database=abs_dev;Username=abs_persistence_test;Password=invalid",
        "Unexpected database name.")]
    [InlineData(
        "Host=127.0.0.1;Port=5433;Database=abs_persistence_test;Username=abs_demo_seed;Password=invalid",
        "The dedicated abs_persistence_test role is required.")]
    [InlineData(
        "Host=127.0.0.2;Port=5433;Database=abs_persistence_test;Username=abs_persistence_test;Password=invalid",
        "Unexpected development or acceptance database host or port.")]
    [InlineData(
        "Host=127.0.0.1;Port=5432;Database=abs_persistence_test;Username=abs_persistence_test;Password=invalid",
        "Unexpected development or acceptance database host or port.")]
    public async Task AcceptanceTest_RejectsInvalidDatabaseIdentity(
        string connectionString,
        string expectedMessage)
    {
        var result = await RunSeederAsync(
            "ABS_DEMO_ACCEPTANCE_CONNECTION",
            connectionString);

        Assert.NotEqual(0, result.ExitCode);
        Assert.Contains("[REJECTED] " + expectedMessage, result.Output);
    }

    private static async Task<(int ExitCode, string Output)> RunSeederAsync(
        string connectionVariable,
        string? connectionString)
    {
        string seederDll = Path.GetFullPath(
            Path.Combine(
                AppContext.BaseDirectory,
                "ABS.DemoDataSeeder.dll"));

        Assert.True(
            File.Exists(seederDll),
            $"Seeder assembly not found: {seederDll}");

        var startInfo = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        startInfo.ArgumentList.Add(seederDll);
        startInfo.ArgumentList.Add("--confirm-synthetic-seed");
        startInfo.ArgumentList.Add("--environment");
        startInfo.ArgumentList.Add("AcceptanceTest");
        startInfo.ArgumentList.Add("--connection-env");
        startInfo.ArgumentList.Add(connectionVariable);

        startInfo.Environment.Remove("ABS_DEMO_ACCEPTANCE_CONNECTION");
        startInfo.Environment.Remove("ABS_DEMO_WRONG_CONNECTION");
        startInfo.Environment.Remove("ABS_DEMO_USER_SECRETS");

        if (connectionString is not null)
        {
            startInfo.Environment["ABS_DEMO_ACCEPTANCE_CONNECTION"] =
                connectionString;
        }

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException(
                "Unable to start ABS demo data seeder.");

        Task<string> stdout = process.StandardOutput.ReadToEndAsync();
        Task<string> stderr = process.StandardError.ReadToEndAsync();

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));

        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException(
                "Seeder rejection test exceeded 15 seconds.");
        }

        string output = await stdout + await stderr;

        return (process.ExitCode, output);
    }
}

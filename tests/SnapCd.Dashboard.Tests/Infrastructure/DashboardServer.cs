// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Testcontainers.MsSql;

namespace SnapCd.Dashboard.Tests.Infrastructure;

/// <summary>
/// The real Server, started as its own process against an empty database in a throwaway SQL Server.
/// </summary>
public sealed class DashboardServer : IAsyncDisposable
{
    public const string AdminEmail = "dashboard-tests@snapcd.test";

    private static readonly TimeSpan StartupTimeout = TimeSpan.FromMinutes(5);

    private readonly MsSqlContainer _sql = new MsSqlBuilder().Build();
    private Process? _process;
    private StreamWriter? _console;

    public string BaseUrl { get; private set; } = "";
    public string ConnectionString { get; private set; } = "";
    public string AdminPassword { get; } = $"Pw-{Guid.NewGuid():N}-A1!";

    public async Task StartAsync(string artifactsDirectory)
    {
        await _sql.StartAsync();

        ConnectionString = _sql.GetConnectionString().Replace("Database=master", "Database=SnapCdDashboardTests");
        BaseUrl = $"http://127.0.0.1:{FreePort()}";

        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = Paths.HostProjectDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        start.ArgumentList.Add(Paths.HostAssembly);

        // Static Web Assets are only served from build output under this environment name.
        start.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        start.Environment["ASPNETCORE_URLS"] = BaseUrl;
        start.Environment["AllowHttp"] = "true";
        start.Environment["ConnectionString"] = ConnectionString;
        start.Environment["UseDebugDataSeeder"] = "false";
        start.Environment["Caching__Provider"] = "InMemory";
        start.Environment["SecretStore__Provider"] = "SqlServer";
        start.Environment["ServiceBus__BusType"] = "SqlServer";
        start.Environment["ServiceBus__TransportOptions__SqlServer__ConnectionString"] = ConnectionString;
        start.Environment["Logging__File__Path"] = Path.Combine(artifactsDirectory, "server.log");
        start.Environment["Logging__File__MinimumLevel"] = "Debug";
        start.Environment["Logging__LogLevel__Default"] = "Information";
        start.Environment["Logging__LogLevel__SnapCd"] = "Debug";
        start.Environment["Logging__LogLevel__Microsoft.AspNetCore.Components"] = "Debug";
        start.Environment["ProductionDataSeeder__Preseeded__Enabled"] = "true";
        start.Environment["ProductionDataSeeder__Preseeded__User__Email"] = AdminEmail;
        start.Environment["ProductionDataSeeder__Preseeded__User__Password"] = AdminPassword;

        _console = new StreamWriter(Path.Combine(artifactsDirectory, "server-console.log")) { AutoFlush = true };
        _process = new Process { StartInfo = start };
        _process.OutputDataReceived += (_, e) => WriteConsole(e.Data);
        _process.ErrorDataReceived += (_, e) => WriteConsole(e.Data);
        _process.Start();
        _process.BeginOutputReadLine();
        _process.BeginErrorReadLine();

        await WaitUntilServingAsync(artifactsDirectory);
    }

    private void WriteConsole(string? line)
    {
        if (line == null) return;
        lock (_console!) _console.WriteLine(line);
    }

    private async Task WaitUntilServingAsync(string artifactsDirectory)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        var deadline = DateTime.UtcNow + StartupTimeout;

        while (DateTime.UtcNow < deadline)
        {
            if (_process!.HasExited)
                throw new InvalidOperationException(
                    $"The Server exited with code {_process.ExitCode} before it was ready. See {artifactsDirectory}.");

            try
            {
                // Ready includes the message bus, which a save in the dashboard waits for.
                var response = await http.GetAsync($"{BaseUrl}/health/ready");
                if (response.StatusCode == HttpStatusCode.OK) return;
            }
            catch (HttpRequestException)
            {
            }
            catch (TaskCanceledException)
            {
            }

            await Task.Delay(TimeSpan.FromSeconds(1));
        }

        throw new TimeoutException($"The Server was not ready within {StartupTimeout}. See {artifactsDirectory}.");
    }

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    public async ValueTask DisposeAsync()
    {
        if (_process is { HasExited: false })
        {
            _process.Kill(entireProcessTree: true);
            await _process.WaitForExitAsync();
        }

        _process?.Dispose();
        if (_console != null) await _console.DisposeAsync();
        await _sql.DisposeAsync();
    }
}

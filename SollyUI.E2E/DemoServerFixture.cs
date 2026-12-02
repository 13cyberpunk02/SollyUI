using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace SollyUI.E2E;

/// <summary>
/// Starts the Blazor Server demo on a free port and a headless Chromium once per test run.
/// </summary>
public sealed class DemoServerFixture : IAsyncLifetime
{
    private static readonly TimeSpan StartupTimeout = TimeSpan.FromSeconds(60);

    private Process? _server;
    private readonly StringBuilder _serverLog = new();
    private IPlaywright? _playwright;

    public string BaseUrl { get; private set; } = "";
    public IBrowser Browser { get; private set; } = default!;

    public async Task InitializeAsync()
    {
        var port = FreePort();
        BaseUrl = $"http://127.0.0.1:{port}";
        StartServer(port);
        await WaitForServerAsync();

        // idempotent: a no-op when Chromium is already installed
        var exit = Microsoft.Playwright.Program.Main(["install", "chromium"]);
        if (exit != 0) throw new InvalidOperationException($"playwright install failed with exit code {exit}");

        _playwright = await Playwright.CreateAsync();
        Browser = await _playwright.Chromium.LaunchAsync(new()
        {
            Headless = Environment.GetEnvironmentVariable("HEADED") != "1",
        });
    }

    /// <summary>A fresh, isolated page (own storage and cookies).</summary>
    public async Task<IPage> NewPageAsync()
    {
        var context = await Browser.NewContextAsync(new() { ViewportSize = new() { Width = 1280, Height = 800 } });
        var page = await context.NewPageAsync();
        page.SetDefaultTimeout(10_000);
        return page;
    }

    private void StartServer(int port)
    {
        var demoDll = LocateDemo();
        var info = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = Path.GetDirectoryName(demoDll)!,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        info.ArgumentList.Add(demoDll);
        info.ArgumentList.Add("--urls");
        info.ArgumentList.Add(BaseUrl);
        // Development serves static web assets (solly.js, solly.css) straight from the projects
        info.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        info.Environment["Logging__LogLevel__Default"] = "Warning";

        _server = Process.Start(info) ?? throw new InvalidOperationException("Could not start the demo server.");
        _server.OutputDataReceived += (_, e) => { lock (_serverLog) _serverLog.AppendLine(e.Data); };
        _server.ErrorDataReceived += (_, e) => { lock (_serverLog) _serverLog.AppendLine(e.Data); };
        _server.BeginOutputReadLine();
        _server.BeginErrorReadLine();
    }

    /// <summary>The demo is built next to this project: .../SollyUI.Demo/bin/{config}/{tfm}/SollyUI.Demo.dll.</summary>
    private static string LocateDemo()
    {
        var here = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
        var tfm = Path.GetFileName(here);
        var config = Path.GetFileName(Path.GetDirectoryName(here)!);
        var repo = Path.GetFullPath(Path.Combine(here, "..", "..", "..", ".."));
        var dll = Path.Combine(repo, "SollyUI.Demo", "bin", config, tfm, "SollyUI.Demo.dll");

        return File.Exists(dll)
            ? dll
            : throw new FileNotFoundException($"Build SollyUI.Demo ({config}) before running the E2E tests.", dll);
    }

    private async Task WaitForServerAsync()
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
        var deadline = DateTime.UtcNow + StartupTimeout;

        while (DateTime.UtcNow < deadline)
        {
            if (_server!.HasExited)
                throw new InvalidOperationException($"The demo server exited ({_server.ExitCode}):\n{ServerLog}");
            try
            {
                if ((await http.GetAsync(BaseUrl)).StatusCode == HttpStatusCode.OK) return;
            }
            catch (HttpRequestException) { }
            catch (TaskCanceledException) { }

            await Task.Delay(250);
        }

        throw new TimeoutException($"The demo server did not start in {StartupTimeout}:\n{ServerLog}");
    }

    public string ServerLog { get { lock (_serverLog) return _serverLog.ToString(); } }

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    public async Task DisposeAsync()
    {
        if (Browser is not null) await Browser.DisposeAsync();
        _playwright?.Dispose();

        if (_server is { HasExited: false })
        {
            _server.Kill(entireProcessTree: true);
            await _server.WaitForExitAsync();
        }
        _server?.Dispose();
    }
}

[CollectionDefinition(Name)]
public sealed class DemoCollection : ICollectionFixture<DemoServerFixture>
{
    public const string Name = "Demo server";
}

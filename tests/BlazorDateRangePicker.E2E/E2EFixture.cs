using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;

[assembly: AssemblyFixture(typeof(BlazorDateRangePicker.E2E.E2EFixture))]

namespace BlazorDateRangePicker.E2E;

/// <summary>
/// Starts the browser and the applications one time for each test run.
/// The BROWSER variable selects the browser: chromium (default), firefox or webkit.
/// To run <see cref="WebAssemblyDemoTests"/> on a deployed demo, set the DEMO_URL variable.
/// </summary>
public sealed partial class E2EFixture : IAsyncLifetime
{
#if DEBUG
    private const string Configuration = "Debug";
#else
    private const string Configuration = "Release";
#endif

    private readonly WebApplicationFactory<TestHost.App> _testHost = new();
    private readonly WebApplicationFactory<Demo.ServerSideApp.App> _serverDemo = new();
    private IPlaywright _playwright;
    private Process _clientDemo;

    public IBrowser Browser { get; private set; }
    public string TestHostUrl { get; private set; }
    public string ServerDemoUrl { get; private set; }
    public string ClientDemoUrl { get; private set; }

    public async ValueTask InitializeAsync()
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("en-US");

        Environment.SetEnvironmentVariable("Logging__LogLevel__Default", "Warning");
        Environment.SetEnvironmentVariable("Logging__LogLevel__Microsoft.Hosting.Lifetime", "Information");

        TestHostUrl = Start(_testHost);
        ServerDemoUrl = Start(_serverDemo);
        ClientDemoUrl = Environment.GetEnvironmentVariable("DEMO_URL") is { Length: > 0 } deployed
            ? deployed.TrimEnd('/') + "/"
            : await StartClientDemo();

        // CI agents can be slow. A long timeout does not make the tests slower, because an assertion stops when it passes.
        SetDefaultExpectTimeout(15_000);
        _playwright = await Playwright.CreateAsync();
        var browser = Environment.GetEnvironmentVariable("BROWSER") is { Length: > 0 } name ? name : BrowserType.Chromium;
        Browser = await _playwright[browser].LaunchAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (Browser != null) await Browser.DisposeAsync();
        _playwright?.Dispose();
        await _testHost.DisposeAsync();
        await _serverDemo.DisposeAsync();
        if (_clientDemo is { HasExited: false }) _clientDemo.Kill(entireProcessTree: true);
        _clientDemo?.Dispose();
    }

    private static string Start<T>(WebApplicationFactory<T> factory) where T : class
    {
        factory.UseKestrel(0);
        factory.StartServer();
        return factory.ClientOptions.BaseAddress.ToString();
    }

    // A standalone WebAssembly application has no server that can run in this process. Thus, start its development server.
    private async Task<string> StartClientDemo()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root.FullName, "BlazorDateRangePicker.sln"))) root = root.Parent;

        var url = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var output = new System.Collections.Concurrent.ConcurrentQueue<string>();
        _clientDemo = new Process
        {
            StartInfo = new ProcessStartInfo("dotnet",
                ["run", "--no-build", "--no-launch-profile", "-c", Configuration,
                 "--project", Path.Combine(root.FullName, "Demo.ClientSideApp"), "--urls", "http://127.0.0.1:0"])
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true
            },
            EnableRaisingEvents = true
        };
        DataReceivedEventHandler read = (_, e) =>
        {
            if (e.Data == null) return;
            output.Enqueue(e.Data);
            if (ListeningOn().Match(e.Data) is { Success: true } match) url.TrySetResult(match.Groups[1].Value + "/");
        };
        _clientDemo.OutputDataReceived += read;
        _clientDemo.ErrorDataReceived += read;
        _clientDemo.Start();
        _clientDemo.BeginOutputReadLine();
        _clientDemo.BeginErrorReadLine();

        try
        {
            return await url.Task.WaitAsync(TimeSpan.FromMinutes(1));
        }
        catch (TimeoutException)
        {
            throw new InvalidOperationException("Demo.ClientSideApp did not start:\n" + string.Join('\n', output));
        }
    }

    [GeneratedRegex(@"Now listening on: (http://\S+)")]
    private static partial Regex ListeningOn();
}

using System.Collections.Concurrent;

namespace BlazorDateRangePicker.E2E;

/// <summary>
/// Gives each test an isolated browser context. If a test fails, saves a Playwright trace to TestResults/traces.
/// </summary>
public abstract class E2ETest(E2EFixture fixture) : IAsyncLifetime
{
    private IBrowserContext _context;

    protected E2EFixture Fixture { get; } = fixture;
    protected IPage Page { get; private set; }
    private ConcurrentQueue<string> BrowserErrors { get; } = [];

    protected ILocator Input => Page.Locator("#picker");
    protected ILocator Popup => Page.Locator(".daterangepicker");
    protected ILocator Start => Page.Locator("#start");
    protected ILocator End => Page.Locator("#end");
    protected ILocator Events => Page.Locator("#events");

    public async ValueTask InitializeAsync()
    {
        _context = await Fixture.Browser.NewContextAsync(new()
        {
            ViewportSize = new() { Width = 1280, Height = 900 }
        });
        await _context.Tracing.StartAsync(new() { Screenshots = true, Snapshots = true });
        Page = await _context.NewPageAsync();
        Page.PageError += (_, error) => BrowserErrors.Enqueue(error);
        Page.Console += (_, message) =>
        {
            // The development server requests optional hot reload settings. Ignore these errors.
            if (message.Type == "error" && !message.Location.Contains("favicon") && !message.Location.Contains("dotnet-browser-tools"))
                BrowserErrors.Enqueue($"{message.Text} ({message.Location})");
        };
    }

    public async ValueTask DisposeAsync()
    {
        var test = TestContext.Current;
        var testFailed = test.TestState?.Result == TestResult.Failed;
        var failed = testFailed || !BrowserErrors.IsEmpty;
        await _context.Tracing.StopAsync(new()
        {
            Path = failed ? Path.Combine("TestResults", "traces", $"{test.Test?.UniqueID}.zip") : null
        });
        await _context.DisposeAsync();
        GC.SuppressFinalize(this);

        // Examine the console after each test. A failed test already has its own message.
        if (!testFailed) AssertNoBrowserErrors();
    }

    protected async Task GoTo(string scenario)
    {
        await Page.GotoAsync(Fixture.TestHostUrl + scenario);
        // The page has no prerendering. Thus, the heading appears only when the page is interactive.
        await Expect(Page.Locator("#outside")).ToBeVisibleAsync();
    }

    protected async Task Open(string scenario)
    {
        await GoTo(scenario);
        await Input.ClickAsync();
        await Expect(Popup).ToBeVisibleAsync();
    }

    protected ILocator Day(int day, string side = "left") =>
        Page.Locator($".drp-calendar.{side} tbody td:not(.ends):not(.week)")
            .GetByText(day.ToString(), new() { Exact = true });

    /// <summary>Removes the collected errors. Use this method in a test that causes an error intentionally.</summary>
    protected void ForgetBrowserErrors() => BrowserErrors.Clear();

    protected void AssertNoBrowserErrors() => Assert.True(BrowserErrors.IsEmpty, string.Join(Environment.NewLine, BrowserErrors));

    protected ILocator Apply => Page.Locator(".applyBtn");
    protected ILocator Cancel => Page.Locator(".cancelBtn");
}

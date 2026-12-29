namespace BlazorDateRangePicker.E2E;

/// <summary>Every demo page has to open its picker without errors in the browser console.</summary>
public abstract class DemoTests(E2EFixture fixture) : E2ETest(fixture)
{
    public static TheoryData<string> Pages =>
    [
        "", "bothSidesSelection", "container", "customButtons", "customClickHandler", "customDate", "customDay", "customInput",
        "disable", "form", "handleEvents", "highlight", "inline", "limits", "localization", "positioning",
        "predefinedRanges", "single", "time"
    ];

    protected abstract string Url { get; }

    [Theory]
    [MemberData(nameof(Pages))]
    public async Task Demo_page_opens_without_errors(string path)
    {
        await Page.GotoAsync(Url + path);

        await Expect(Page.Locator(".daterangepicker").First).ToBeAttachedAsync(new() { Timeout = 30_000 });
        var input = Page.Locator("input.form-control");
        if (await input.CountAsync() > 0)
        {
            await input.First.FocusAsync();
            await Expect(Page.Locator(".daterangepicker-visibility-visible > .daterangepicker").First).ToBeVisibleAsync();
        }

        AssertNoBrowserErrors();
    }
}

public class ServerDemoTests(E2EFixture fixture) : DemoTests(fixture)
{
    protected override string Url => Fixture.ServerDemoUrl;
}

public class WebAssemblyDemoTests(E2EFixture fixture) : DemoTests(fixture)
{
    protected override string Url => Fixture.ClientDemoUrl;
}

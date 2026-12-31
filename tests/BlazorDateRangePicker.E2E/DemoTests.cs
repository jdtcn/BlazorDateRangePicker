namespace BlazorDateRangePicker.E2E;

/// <summary>Makes sure that the pickers of each demo page open without errors in the browser console.</summary>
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

        await Expect(Popup.First).ToBeAttachedAsync(new() { Timeout = 30_000 });
        var visible = Page.Locator(".daterangepicker-visibility-visible > .daterangepicker");
        if (path == "customInput")
        {
            // Use an exact match, because the source code on the page contains the same text.
            await Page.GetByText("Select dates...", new() { Exact = true }).ClickAsync();
        }
        else if (path != "inline")
        {
            var inputs = await Page.Locator("input.form-control").AllAsync();
            Assert.NotEmpty(inputs);
            for (var i = 0; i < inputs.Count; i++)
            {
                await inputs[i].FocusAsync();
                // FocusAsync does not close the pickers that are already open. But it stops an opening that is in progress.
                await Expect(visible).ToHaveCountAsync(i + 1);
            }
        }
        await Expect(visible.First).ToBeVisibleAsync();

        AssertNoBrowserErrors();
    }

    // WebAssembly closes the popup before the browser completes the move of the focus.
    [Fact]
    public async Task Tab_moves_the_focus_out_of_the_popup()
    {
        Assert.SkipWhen(Fixture.Browser.BrowserType.Name == BrowserType.Webkit, "In WebKit, the Tab key does not stop on buttons");
        await Page.GotoAsync(Url + "form");
        await Page.Locator("input.form-control").ClickAsync();
        await Expect(Popup).ToBeVisibleAsync();

        await Cancel.FocusAsync();
        await Page.Keyboard.PressAsync("Tab");

        await Expect(Popup).ToBeHiddenAsync();
        await Expect(Page.Locator("button[type=submit]")).ToBeFocusedAsync();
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

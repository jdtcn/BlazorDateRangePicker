namespace BlazorDateRangePicker.E2E;

/// <summary>Slow handlers on a real circuit.</summary>
public class ConcurrencyTests(E2EFixture fixture) : E2ETest(fixture)
{
    [Fact]
    public async Task Newer_apply_wins_over_a_slow_older_apply()
    {
        await Open("slow-apply");
        await Day(1).ClickAsync();
        await Day(3).ClickAsync();
        await Apply.ClickAsync();
        await Expect(Popup).ToBeHiddenAsync();
        await Input.ClickAsync();
        await Expect(Popup).ToBeVisibleAsync();
        await Day(25).ClickAsync();
        await Day(28).ClickAsync();
        await Apply.ClickAsync();
        await Expect(Events).ToHaveTextAsync("25-28");

        await Page.Locator("#release").ClickAsync();

        // The page shows the click only after the handler completes.
        await Page.WaitForTimeoutAsync(500);
        await Expect(Start).ToHaveTextAsync("2024-05-25 00:00");
        await Expect(End).ToHaveTextAsync("2024-05-28 23:59");
        await Expect(Input).ToHaveValueAsync("5/25/2024 - 5/28/2024");
    }

    [Fact]
    public async Task Page_operates_after_a_handler_of_a_removed_picker_fails()
    {
        await GoTo("removable-failure");
        await Day(3).ClickAsync();
        await Page.Locator("#remove").ClickAsync();
        await Expect(Popup).ToHaveCountAsync(0);

        await Page.Locator("#fail").ClickAsync();
        await Page.Locator("#ping").ClickAsync();

        await Expect(Events).ToHaveTextAsync("failed,ping");
        await Expect(Page.Locator("#error")).ToHaveCountAsync(0);
        AssertNoBrowserErrors();
    }

    [Fact]
    public async Task Slow_day_function_completes_when_the_page_renders_frequently()
    {
        await Open("clock");

        await Page.Locator(".right th.next").ClickAsync();

        await Expect(Page.Locator("td.available")).ToHaveCountAsync(84);
    }
}

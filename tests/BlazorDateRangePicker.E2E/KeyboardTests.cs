namespace BlazorDateRangePicker.E2E;

/// <summary>Tests for the keyboard, the focus and the accessibility tree.</summary>
public class KeyboardTests(E2EFixture fixture) : E2ETest(fixture)
{
    private ILocator Focused => Page.Locator("*:focus");

    private Task Press(string key) => Page.Keyboard.PressAsync(key);

    private Task FocusIsOn(string date) => Expect(Focused).ToHaveAttributeAsync("data-date", date);

    // The focus goes back to the input, and usually the input opens the popup when it gets the focus.
    // Make sure that this does not occur here.
    private async Task PopupStaysClosed()
    {
        await Expect(Popup).ToBeHiddenAsync();
        await Page.WaitForTimeoutAsync(300);
        await Expect(Popup).ToBeHiddenAsync();
    }

    [Fact]
    public async Task Keys_move_the_focus_over_the_days()
    {
        await Open("range");

        await Press("ArrowDown");
        await FocusIsOn("2024-05-10");
        foreach (var (key, date) in new[]
        {
            ("ArrowRight", "2024-05-11"), ("ArrowLeft", "2024-05-10"), ("ArrowDown", "2024-05-17"), ("ArrowUp", "2024-05-10"),
            ("Home", "2024-05-05"), ("End", "2024-05-11"), ("PageUp", "2024-04-11"), ("PageDown", "2024-05-11")
        })
        {
            await Press(key);
            await FocusIsOn(date);
        }

        await Expect(Page.Locator(".left [data-date][tabindex='0']")).ToHaveCountAsync(1);
        AssertNoBrowserErrors();
    }

    [Fact]
    public async Task Focus_crosses_to_the_other_calendar()
    {
        await Open("range?linked=true");

        await Press("ArrowDown");
        for (var i = 0; i < 3; i++) await Press("ArrowDown");
        await FocusIsOn("2024-05-31");
        await Press("ArrowRight");
        await FocusIsOn("2024-06-01");
        await Expect(Page.Locator(".right td:focus:not(.off)")).ToHaveCountAsync(1);

        await Press("ArrowLeft");
        await FocusIsOn("2024-05-31");
        await Expect(Page.Locator(".left td:focus")).ToHaveCountAsync(1);
    }

    // After a click, the focus can be on a grey day. Such a day is in the calendar of the adjacent month.
    [Theory]
    [InlineData("2024-04-28", "ArrowRight", "2024-04-29")]
    [InlineData("2024-04-30", "PageUp", "2024-04-30")]
    [InlineData("2024-04-30", "PageDown", "2024-06-30")]
    [InlineData("2024-06-05", "PageDown", "2024-06-05")]
    public async Task Keys_operate_on_a_day_of_the_adjacent_month(string day, string key, string expected)
    {
        await Open("range");
        await Page.Locator($".left [data-date='{day}']").ClickAsync();
        await FocusIsOn(day);

        await Press(key);

        await Expect(Page.Locator("[data-date]:focus:not(.off)")).ToHaveAttributeAsync("data-date", expected);
    }

    [Fact]
    public async Task Enter_has_no_effect_before_the_new_month_appears()
    {
        await Open("range");
        await Press("ArrowDown");
        await FocusIsOn("2024-05-10");

        // Send the two keys together. When the server gets the click of the Enter key, it already has April in this cell.
        await Page.EvaluateAsync("""
            for (const key of ['PageUp', 'Enter'])
                document.activeElement.dispatchEvent(new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true }));
            """);
        await FocusIsOn("2024-04-10");
        await Page.WaitForTimeoutAsync(500);
        await Expect(Apply).ToBeEnabledAsync();

        await Press("Enter");
        await Expect(Apply).ToBeDisabledAsync();
        await Expect(Page.Locator(".left td.start-date")).ToHaveAttributeAsync("data-date", "2024-04-10");
    }

    [Fact]
    public async Task Last_supported_day_is_the_end_of_the_calendar()
    {
        await Open("last-day");
        await Press("ArrowDown");
        await FocusIsOn("9999-12-31");

        await Press("ArrowRight");
        await Press("ArrowLeft");

        await FocusIsOn("9999-12-30");
    }

    [Fact]
    public async Task Escape_removes_incomplete_text()
    {
        await Open("range");
        await Input.FillAsync("5/1");

        await Press("Escape");

        await PopupStaysClosed();
        await Expect(Input).ToBeFocusedAsync();
        await Expect(Input).ToHaveValueAsync("5/10/2024 - 5/20/2024");
    }

    [Fact]
    public async Task Range_is_selected_and_applied()
    {
        await Open("range");

        await Press("ArrowDown");
        await Press("Enter");
        await Expect(Apply).ToBeDisabledAsync();
        await Press("ArrowRight");
        await Press("ArrowRight");
        await Press("Space");
        await Expect(Apply).ToBeEnabledAsync();
        await Expect(Page.Locator(".left [aria-selected=true]")).ToHaveCountAsync(3);
        await Apply.FocusAsync();
        await Press("Enter");

        await Expect(End).ToHaveTextAsync("2024-05-12 23:59");
        await Expect(Input).ToBeFocusedAsync();
        await PopupStaysClosed();
        await Expect(Events).ToHaveTextAsync("opened,closed,range");
    }

    [Fact]
    public async Task Focus_returns_after_auto_apply()
    {
        await Open("auto-apply");

        await Press("ArrowDown");
        await Press("Enter");
        await Press("ArrowRight");
        await Press("Enter");

        await Expect(End).ToHaveTextAsync("2024-05-11 23:59");
        await Expect(Input).ToBeFocusedAsync();
        await PopupStaysClosed();
    }

    [Fact]
    public async Task Closing_with_the_mouse_does_not_move_the_focus()
    {
        await Open("range");

        await Apply.ClickAsync();
        await PopupStaysClosed();

        await Expect(Input).Not.ToBeFocusedAsync();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Escape_cancels_the_selection(bool inside)
    {
        await Open("range");
        await Page.EvaluateAsync("""
            window.escapes = 0;
            document.addEventListener('keydown', e => { if (e.key === 'Escape') escapes++; });
            """);
        if (inside)
        {
            await Press("ArrowDown");
            await Press("Enter");
            await Expect(Apply).ToBeDisabledAsync();
        }

        await Press("Escape");
        await PopupStaysClosed();
        await Expect(Input).ToBeFocusedAsync();
        await Expect(Input).ToHaveValueAsync("5/10/2024 - 5/20/2024");

        // The page gets the Escape key only when the popup is closed.
        Assert.Equal(0, await Page.EvaluateAsync<int>("escapes"));
        await Press("Escape");
        Assert.Equal(1, await Page.EvaluateAsync<int>("escapes"));

        await Input.ClickAsync();
        await Expect(Popup).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Tab_out_closes_the_popup()
    {
        Assert.SkipWhen(Fixture.Browser.BrowserType.Name == BrowserType.Webkit, "In WebKit, the Tab key does not stop on buttons");
        await Open("range");

        await Apply.FocusAsync();
        await Press("Tab");

        await Expect(Page.Locator("#after")).ToBeFocusedAsync();
        await PopupStaysClosed();
        await Expect(Page.Locator("#after")).ToBeFocusedAsync();
        await Expect(Events).ToHaveTextAsync("opened,closed,outside");
    }

    [Fact]
    public async Task Unavailable_days_cannot_be_selected()
    {
        await Open("limits");

        await Press("ArrowDown");
        await Press("ArrowLeft");
        await FocusIsOn("2024-05-09");
        await Expect(Focused).ToHaveAttributeAsync("aria-disabled", "true");
        await Press("Enter");
        await Press("Home");
        await Press("ArrowLeft");
        await FocusIsOn("2024-05-04");
        // MinDate prevents a change to April.
        await Press("PageUp");
        await FocusIsOn("2024-05-04");

        await Expect(Apply).ToBeEnabledAsync();
        await Expect(Input).ToHaveValueAsync("5/10/2024 - 5/20/2024");
    }

    [Fact]
    public async Task Ranges_are_buttons()
    {
        await Open("ranges");

        await Press("ArrowDown");
        await Expect(Focused).ToHaveTextAsync("First week");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Custom Range" }).FocusAsync();
        await Press("Space");
        await Expect(Day(1)).ToBeVisibleAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "First week" }).FocusAsync();
        await Press("Enter");

        await Expect(End).ToHaveTextAsync("2024-05-07 23:59");
        await Expect(Input).ToBeFocusedAsync();
        await PopupStaysClosed();
    }

    [Theory]
    [InlineData("container", "#picker")]
    [InlineData("templates", ".toggle")]
    public async Task Focus_returns_to_the_element_that_opened_the_popup(string scenario, string anchor)
    {
        await GoTo(scenario);
        await Page.Locator(anchor).FocusAsync();
        if (scenario == "templates") await Press("Enter");
        await Expect(Popup).ToBeVisibleAsync();

        await Press("ArrowDown");
        await FocusIsOn("2024-05-10");
        await Press("Escape");

        await PopupStaysClosed();
        await Expect(Page.Locator(anchor)).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Inline_picker_has_the_keyboard()
    {
        // The picker loads the script after the first render.
        var script = Page.WaitForResponseAsync("**/clickAndPositionHandler*");
        await GoTo("inline");
        await script;
        await Expect(Popup).ToBeVisibleAsync();
        await Page.WaitForTimeoutAsync(500);

        await Page.Locator(".left [data-date][tabindex='0']").FocusAsync();
        await Press("PageUp");
        await FocusIsOn("2024-04-10");
        await Press("Enter");
        await Press("ArrowRight");
        await Press("Enter");

        await Expect(Start).ToHaveTextAsync("2024-04-10 00:00");
        await Expect(End).ToHaveTextAsync("2024-04-11 23:59");
        await FocusIsOn("2024-04-11");
        await Press("Escape");
        await Expect(Popup).ToBeVisibleAsync();
        AssertNoBrowserErrors();
    }

    [Fact]
    public async Task Calendars_are_grids_with_named_days()
    {
        await Open("range");

        await Expect(Page.GetByRole(AriaRole.Dialog)).ToHaveCountAsync(1);
        await Expect(Page.GetByRole(AriaRole.Grid)).ToHaveCountAsync(2);
        await Expect(Page.GetByRole(AriaRole.Grid, new() { Name = "May 2024" })).ToHaveCountAsync(1);
        await Expect(Page.GetByRole(AriaRole.Gridcell, new() { Name = "Friday, May 10, 2024" })).ToHaveCountAsync(1);
        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "April 2024" })).ToHaveCountAsync(1);
        await Expect(Page.GetByRole(AriaRole.Combobox, new() { Name = "Month" })).ToHaveCountAsync(2);
    }
}

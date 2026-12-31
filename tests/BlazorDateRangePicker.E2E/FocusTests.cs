namespace BlazorDateRangePicker.E2E;

/// <summary>Tests for the keys and the focus that the picker must not take from the page.</summary>
public class FocusTests(E2EFixture fixture) : E2ETest(fixture)
{
    private ILocator Focused => Page.Locator("*:focus");

    private Task Press(string key) => Page.Keyboard.PressAsync(key);

    private Task FocusIsOn(string date) => Expect(Focused).ToHaveAttributeAsync("data-date", date);

    private ILocator TabStops(string side = "left") => Page.Locator($".{side} [data-date][tabindex='0']");

    // The focus moves after the popup is hidden. Wait, and then make sure that the popup did not open again.
    private async Task PopupStaysClosed()
    {
        await Expect(Popup).ToBeHiddenAsync();
        await Page.WaitForTimeoutAsync(500);
        await Expect(Popup).ToBeHiddenAsync();
    }

    [Fact]
    public async Task Page_gets_the_escape_key_if_the_picker_does_not_use_it()
    {
        await Open("own-escape");

        await Press("Escape");

        await PopupStaysClosed();
        await Expect(Events).ToHaveTextAsync("Escape");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Escape_closes_the_dialog_only_if_it_does_not_close_the_popup(bool keepOpen)
    {
        await GoTo($"dialog?keepopen={keepOpen}");
        // The dialog moves the focus to the input, and the input opens the popup.
        await Page.Locator("#dialog").EvaluateAsync("dialog => dialog.showModal()");
        await Expect(Popup).ToBeVisibleAsync();

        await Press("Escape");

        if (!keepOpen) await PopupStaysClosed();
        await Expect(Page.Locator("#dialog")).ToHaveJSPropertyAsync("open", !keepOpen);
    }

    [Fact]
    public async Task Click_outside_after_the_keyboard_does_not_move_the_focus()
    {
        await Open("range?tall=true");
        await Press("ArrowDown");
        await Press("ArrowRight");
        await FocusIsOn("2024-05-11");
        await Page.EvaluateAsync("scrollTo(0, 600)");

        await Page.Mouse.ClickAsync(1200, 800);

        await PopupStaysClosed();
        await Expect(Input).Not.ToBeFocusedAsync();
        Assert.Equal(600, await Page.EvaluateAsync<int>("scrollY"));
    }

    [Fact]
    public async Task Escape_works_after_the_month_button_disappears()
    {
        await Open("limits");
        await Press("ArrowDown");
        await FocusIsOn("2024-05-10");
        await Page.Locator(".left th.next").FocusAsync();
        await Press("Enter");
        await Expect(Page.Locator(".left .monthselect")).ToHaveValueAsync("6");
        await Expect(Page.Locator(".left th.next")).ToHaveCountAsync(0);

        await Press("Escape");

        await PopupStaysClosed();
        await Expect(Input).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Escape_works_after_a_click_on_an_empty_part_of_the_popup()
    {
        await Open("range");
        await Popup.ClickAsync(new() { Position = new() { X = 3, Y = 3 } });

        await Press("Escape");

        await PopupStaysClosed();
        await Expect(Input).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Arrow_down_goes_to_the_selected_day_after_the_popup_opens_again()
    {
        await Open("range");
        await Press("ArrowDown");
        for (var i = 0; i < 8; i++) await Press("ArrowLeft");
        await Press("PageUp");
        await FocusIsOn("2024-04-02");
        await Press("Escape");
        await PopupStaysClosed();
        await Input.ClickAsync();
        await Expect(Popup).ToBeVisibleAsync();
        await Expect(Page.Locator(".left .monthselect")).ToHaveValueAsync("5");

        await Expect(TabStops()).ToHaveAttributeAsync("data-date", "2024-05-10");
        await Press("ArrowDown");

        await FocusIsOn("2024-05-10");
    }

    [Fact]
    public async Task Calendar_has_one_tab_stop_after_the_month_changes()
    {
        await Open("range");
        await Day(12).ClickAsync();
        await Day(22).ClickAsync();
        await FocusIsOn("2024-05-22");

        await Page.Locator(".left th.prev").ClickAsync();
        await Expect(Page.Locator(".left .monthselect")).ToHaveValueAsync("4");

        await Expect(TabStops()).ToHaveCountAsync(1);
        await Expect(TabStops("right")).ToHaveCountAsync(1);
    }

    [Fact]
    public async Task Range_is_selected_with_the_keyboard_inside_a_label()
    {
        await Open("label");

        await Press("ArrowDown");
        await Press("Enter");
        await Expect(Page.Locator(".left [aria-selected=true]")).ToHaveCountAsync(1);
        await FocusIsOn("2024-05-10");
        await Press("ArrowRight");
        await Press("Enter");

        await Expect(End).ToHaveTextAsync("2024-05-11 23:59");
        await PopupStaysClosed();
        await Expect(Events).ToHaveTextAsync("opened,closed");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Click_on_a_day_inside_a_label_does_not_click_the_input(bool template)
    {
        await Open($"label?bold={template}");

        await Day(12).ClickAsync();
        await Day(14).ClickAsync();

        await Expect(End).ToHaveTextAsync("2024-05-14 23:59");
        await PopupStaysClosed();
        await Expect(Events).ToHaveTextAsync("opened,closed");
    }

    // In these inputs, the Arrow Down key changes the value.
    [Theory]
    [InlineData("number")]
    [InlineData("range")]
    [InlineData("date")]
    public async Task Own_input_gets_the_arrow_down_key(string type)
    {
        // On Windows, the WebKit of Playwright shows a date input as a text input.
        Assert.SkipWhen(type == "date" && Fixture.Browser.BrowserType.Name == BrowserType.Webkit, "No date input");
        await GoTo($"own-input?type={type}");
        await Input.FocusAsync();
        await Expect(Popup).ToBeVisibleAsync();

        await Press("ArrowDown");

        await Expect(Popup).ToBeVisibleAsync();
        await Expect(Input).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Shift_and_arrow_down_select_the_text()
    {
        await Open("range");
        await Input.EvaluateAsync("input => input.setSelectionRange(0, 0)");

        await Press("Shift+ArrowDown");

        await Expect(Input).ToBeFocusedAsync();
        await Expect(Input).ToHaveJSPropertyAsync("selectionEnd", 21);
    }

    [Fact]
    public async Task Click_after_a_canceled_tab_key_toggles_the_popup()
    {
        await Open("code");
        await Input.EvaluateAsync("input => input.addEventListener('keydown', e => e.preventDefault())");
        await Press("Tab");
        await Expect(Input).ToBeFocusedAsync();

        await Page.Locator("#toggle").ClickAsync();

        await PopupStaysClosed();
    }

    [Fact]
    public async Task Modal_keeps_the_focus_after_a_selection_with_the_mouse()
    {
        await Open("modal");

        await Day(12).ClickAsync();
        await Day(14).ClickAsync();

        await Expect(End).ToHaveTextAsync("2024-05-14 23:59");
        await PopupStaysClosed();
        await Expect(Page.Locator("#modal")).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Click_from_code_closes_the_popup_after_a_right_click_inside()
    {
        await Open("range");
        await Popup.ClickAsync(new() { Button = MouseButton.Right, Position = new() { X = 3, Y = 3 } });

        await Page.Locator("#outside").EvaluateAsync("element => element.click()");

        await Expect(Popup).ToBeHiddenAsync();
    }

    [Theory]
    [InlineData("ArrowDown")]
    [InlineData("Escape")]
    public async Task Keys_of_an_input_method_stay_in_the_input(string key)
    {
        await Open("range");

        var allowed = await Input.EvaluateAsync<bool>(
            "(input, key) => input.dispatchEvent(new KeyboardEvent('keydown', { key, isComposing: true, bubbles: true, cancelable: true }))", key);

        Assert.True(allowed);
        await Expect(Input).ToBeFocusedAsync();
        await Expect(Popup).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Picker_that_becomes_inline_has_the_keyboard()
    {
        await GoTo("inline-later");
        await Page.Locator("#change").ClickAsync();
        await Expect(Popup).ToBeVisibleAsync();
        await Page.WaitForTimeoutAsync(500);

        await TabStops().FocusAsync();
        await Press("ArrowRight");

        await FocusIsOn("2024-05-11");
    }

    [Theory]
    [InlineData("toggle", ".toggle")]
    [InlineData("form", "#picker")]
    public async Task Held_enter_has_no_effect_on_the_anchor(string scenario, string anchor)
    {
        await GoTo(scenario);
        await Page.Locator(anchor).FocusAsync();
        if (scenario == "toggle") await Press("Enter");
        await Expect(Popup).ToBeVisibleAsync();
        await Press("ArrowDown");
        await Press("Enter");
        await Press("ArrowRight");
        await FocusIsOn("2024-05-11");

        // The second keydown is a repeated one, because the key is not released.
        await Page.Keyboard.DownAsync("Enter");
        await Expect(Page.Locator(anchor)).ToBeFocusedAsync();
        await Page.Keyboard.DownAsync("Enter");
        await Page.Keyboard.UpAsync("Enter");

        await PopupStaysClosed();
        await Expect(Events).ToHaveTextAsync(scenario == "toggle" ? "opened,closed" : "");
        // The next press is a new one. The anchor must get it.
        await Press("Enter");
        await Expect(Events).ToHaveTextAsync(scenario == "toggle" ? "opened,closed,opened" : "submit");
    }

    [Fact]
    public async Task Focus_returns_to_the_input_inside_the_template()
    {
        await Open("input-group");
        await Press("ArrowDown");
        await FocusIsOn("2024-05-10");

        await Press("Escape");

        await PopupStaysClosed();
        await Expect(Input).ToBeFocusedAsync();
    }
}

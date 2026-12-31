namespace BlazorDateRangePicker.E2E;

/// <summary>Tests for the behavior that depends on the browser layout and the script.</summary>
public class PopupTests(E2EFixture fixture) : E2ETest(fixture)
{
    private const float Gap = 7;

    [Fact]
    public async Task Outside_click_closes_the_popup()
    {
        await Open("range");

        await Popup.ClickAsync(new() { Position = new() { X = 3, Y = 3 } });
        await Input.ClickAsync();
        await Expect(Popup).ToBeVisibleAsync();
        await Page.Locator("#outside").ClickAsync();

        await Expect(Popup).ToBeHiddenAsync();
        await Expect(Events).ToHaveTextAsync("opened,closed,outside");
    }

    [Fact]
    public async Task Outside_click_can_be_disabled()
    {
        await Open("range?keepopen=true");

        await Page.Locator("#outside").ClickAsync();
        // Send one more event to the server. After its result, the server has also processed the outside click.
        await Day(12).ClickAsync();
        await Expect(Apply).ToBeDisabledAsync();

        await Expect(Popup).ToBeVisibleAsync();
        await Expect(Events).ToHaveTextAsync("opened");
    }

    [Fact]
    public async Task Popup_can_be_opened_again()
    {
        await Open("range");
        await Page.Locator("#outside").ClickAsync();
        await Expect(Popup).ToBeHiddenAsync();

        await Input.ClickAsync();

        await Expect(Popup).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData("Right", "Down")]
    [InlineData("Left", "Down")]
    [InlineData("Center", "Down")]
    [InlineData("Right", "Up")]
    [InlineData("Left", "Up")]
    [InlineData("Center", "Up")]
    public async Task Popup_is_aligned_with_the_input(string opens, string drops)
    {
        await Open($"position?opens={opens}&drops={drops}");

        var input = await Input.BoundingBoxAsync();
        var popup = await Popup.BoundingBoxAsync();

        if (drops == "Down") Near(input.Y + input.Height + Gap, popup.Y);
        else Near(input.Y - Gap, popup.Y + popup.Height);

        if (opens == "Right") Near(input.X, popup.X);
        else if (opens == "Left") Near(input.X + input.Width, popup.X + popup.Width);
        else Near(input.X + input.Width / 2, popup.X + popup.Width / 2);
    }

    [Theory]
    [InlineData("Right", 1050)]
    [InlineData("Center", 1050)]
    [InlineData("Center", 0)]
    [InlineData("Left", 0)]
    public async Task Popup_stays_inside_the_window(string opens, int left)
    {
        await Open($"position?opens={opens}&drops=Down&left={left}");

        var popup = await Popup.BoundingBoxAsync();

        Assert.InRange(popup.X, 0, 1280 - popup.Width + 1);
    }

    [Fact]
    public async Task Popup_follows_the_input_on_scroll()
    {
        await Open("position?opens=Right&drops=Down&tall=true");

        await Page.EvaluateAsync("window.scrollTo(0, 150)");
        await Page.WaitForFunctionAsync("window.scrollY === 150");

        await Page.WaitForFunctionAsync("""
            () => Math.abs(document.querySelector('#picker').getBoundingClientRect().bottom + 7
                - document.querySelector('.daterangepicker').getBoundingClientRect().top) <= 1
            """);
    }

    [Fact]
    public async Task Container_fixes_position_inside_a_transformed_parent()
    {
        await Open("container");

        var input = await Input.BoundingBoxAsync();
        var popup = await Popup.BoundingBoxAsync();

        Near(input.X, popup.X);
        Near(input.Y + input.Height + Gap, popup.Y);
    }

    [Fact]
    public async Task Without_prerender_the_popup_opens_and_selects()
    {
        await GoTo("no-prerender");
        await Expect(Popup).ToHaveCountAsync(0);

        await Input.ClickAsync();
        await Expect(Popup).ToBeVisibleAsync();
        await Day(3).ClickAsync();
        await Day(6).ClickAsync();
        await Apply.ClickAsync();

        await Expect(Input).ToHaveValueAsync("5/3/2024 - 5/6/2024");
    }

    [Fact]
    public async Task Opening_another_picker_closes_the_first()
    {
        await GoTo("two");
        await Input.ClickAsync();
        await Expect(Popup.Nth(0)).ToBeVisibleAsync();

        await Page.Locator("#second").ClickAsync();

        await Expect(Popup.Nth(1)).ToBeVisibleAsync();
        await Expect(Popup.Nth(0)).ToBeHiddenAsync();
    }

    [Fact]
    public async Task Removed_picker_leaves_no_errors()
    {
        await Open("removable");

        await Page.Locator("#remove").ClickAsync();
        await Expect(Popup).ToHaveCountAsync(0);
        await Page.Locator("#outside").ClickAsync();
        await Page.EvaluateAsync("window.dispatchEvent(new Event('resize'))");

        AssertNoBrowserErrors();
    }

    [Fact]
    public async Task Click_on_a_removed_element_is_not_an_outside_click()
    {
        await Open("range");
        await Popup.EvaluateAsync("""
            popup => {
                popup.insertAdjacentHTML('beforeend', '<button id="temporary">x</button>');
                document.querySelector('#temporary').addEventListener('click', e => e.target.remove());
            }
            """);

        await Page.Locator("#temporary").ClickAsync();
        await Expect(Page.Locator("#temporary")).ToHaveCountAsync(0);

        await PopupIsStillOpen();
    }

    [Fact]
    public async Task Press_inside_and_release_outside_is_not_an_outside_click()
    {
        await Open("range");
        var popup = await Popup.BoundingBoxAsync();

        await Page.Mouse.MoveAsync(popup.X + 3, popup.Y + 3);
        await Page.Mouse.DownAsync();
        await Page.Mouse.MoveAsync(popup.X - 100, popup.Y + 3);
        await Page.Mouse.UpAsync();

        await PopupIsStillOpen();
    }

    [Fact]
    public async Task Long_press_on_the_input_keeps_the_popup_open_in_a_small_window()
    {
        await Page.SetViewportSizeAsync(375, 500);
        await GoTo("range?top=200&left=20");
        var input = await Input.BoundingBoxAsync();

        await Page.Mouse.MoveAsync(input.X + 50, input.Y + 10);
        await Page.Mouse.DownAsync();
        await Expect(Popup).ToBeVisibleAsync();
        await Page.Mouse.UpAsync();

        await PopupIsStillOpen();
    }

    // Sends one more event to the server. After its result, a possible outside click is also processed.
    private async Task PopupIsStillOpen()
    {
        await Day(12).EvaluateAsync("day => day.click()");
        await Expect(Apply).ToBeDisabledAsync();
        await Expect(Popup).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Click_on_the_focused_input_opens_the_popup_again()
    {
        await Open("range");
        await Input.FillAsync("5/11/2024 - 5/12/2024");
        await Expect(Popup).ToBeHiddenAsync();

        await Input.ClickAsync();

        await Expect(Popup).ToBeVisibleAsync();
        await Expect(Events).ToHaveTextAsync("opened,closed,range,opened");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Popup_opened_from_code_is_under_the_input(bool prerender)
    {
        await GoTo($"code?prerender={prerender}");

        await Page.Locator("#open").ClickAsync();
        await Expect(Popup).ToBeVisibleAsync();

        var input = await Input.BoundingBoxAsync();
        var popup = await Popup.BoundingBoxAsync();
        Near(input.X, popup.X);
        Near(input.Y + input.Height + Gap, popup.Y);
    }

    [Theory]
    [InlineData("Down", 850, true)]
    [InlineData("Down", 100, false)]
    [InlineData("Up", 100, false)]
    [InlineData("Up", 700, true)]
    public async Task Popup_opens_on_the_side_with_enough_space(string drops, int top, bool above)
    {
        await Open($"position?opens=Right&drops={drops}&top={top}");

        var input = await Input.BoundingBoxAsync();
        var popup = await Popup.BoundingBoxAsync();
        if (above) Near(input.Y - Gap, popup.Y + popup.Height);
        else Near(input.Y + input.Height + Gap, popup.Y);

        // The arrow must point to the input. This must stay correct after Blazor changes the CSS classes.
        await Page.Locator(".left th.prev").ClickAsync();
        await Expect(Page.Locator(".left .month")).ToContainTextAsync("April");
        Assert.Equal(above ? "0px 7px" : "7px 0px", await Popup.EvaluateAsync<string>("""
            popup => {
                const arrow = getComputedStyle(popup, ':before');
                return arrow.borderBottomWidth + ' ' + arrow.borderTopWidth;
            }
            """));
    }

    [Fact]
    public async Task Popup_that_does_not_fit_can_be_scrolled_to()
    {
        await Page.SetViewportSizeAsync(375, 500);
        await Open("range?top=200&left=20&tall=true");

        await Page.EvaluateAsync("window.scrollTo(0, 300)");

        await Page.WaitForFunctionAsync("() => document.querySelector('.applyBtn').getBoundingClientRect().bottom <= 500");
    }

    [Theory]
    [InlineData("Down", 100, 1050)]
    [InlineData("Up", 600, 500)]
    public async Task Popup_is_moved_when_its_size_changes(string drops, int top, int left)
    {
        await Open($"ranges?drops={drops}&top={top}&left={left}");

        await Popup.GetByText("Custom Range").ClickAsync();
        await Expect(Day(1)).ToBeVisibleAsync();

        await Page.WaitForFunctionAsync("""
            drops => {
                const popup = document.querySelector('.daterangepicker').getBoundingClientRect();
                const input = document.querySelector('#picker').getBoundingClientRect();
                return popup.right <= 1281 && (drops === 'Down' || Math.abs(popup.bottom + 7 - input.top) <= 1.5);
            }
            """, drops);
        AssertNoBrowserErrors();
    }

    [Fact]
    public async Task Popup_follows_the_input_on_resize()
    {
        await Open("position?opens=Right&drops=Down&left=700");

        await Input.EvaluateAsync("input => input.parentElement.style.left = '300px'");
        await Page.SetViewportSizeAsync(1200, 900);

        await Page.WaitForFunctionAsync("""
            () => Math.abs(document.querySelector('#picker').getBoundingClientRect().left
                - document.querySelector('.daterangepicker').getBoundingClientRect().left) <= 1
            """);
    }

    [Fact]
    public async Task Scrollbar_does_not_shift_the_popup()
    {
        // The other browsers hide the scrollbar or show it on top of the page.
        Assert.SkipUnless(Fixture.Browser.BrowserType.Name == BrowserType.Chromium, "Chromium only");

        await using var browser = await Fixture.Browser.BrowserType.LaunchAsync(new() { IgnoreDefaultArgs = ["--hide-scrollbars"] });
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 1280, Height = 900 } });
        await page.GotoAsync(Fixture.TestHostUrl + "position?opens=Left&drops=Down&tall=true");
        await page.Locator("#picker").ClickAsync();
        await Expect(page.Locator(".daterangepicker")).ToBeVisibleAsync();

        Assert.True(await page.EvaluateAsync<int>("innerWidth - document.documentElement.clientWidth") > 0);
        var input = await page.Locator("#picker").BoundingBoxAsync();
        var popup = await page.Locator(".daterangepicker").BoundingBoxAsync();
        Near(input.X + input.Width, popup.X + popup.Width);
    }

    [Fact]
    public async Task Listeners_live_as_long_as_the_popup_is_open()
    {
        await Page.AddInitScriptAsync("""
            window.live = 0;
            const add = window.addEventListener.bind(window);
            window.addEventListener = (type, handler, options) => {
                if (options?.signal) {
                    live++;
                    options.signal.addEventListener('abort', () => live--);
                }
                return add(type, handler, options);
            };
            """);
        await GoTo("removable");

        for (var i = 0; i < 3; i++)
        {
            await Input.ClickAsync();
            await Expect(Popup).ToBeVisibleAsync();
            Assert.Equal(4, await Page.EvaluateAsync<int>("live"));
            await Page.Locator("#outside").ClickAsync();
            await Expect(Popup).ToBeHiddenAsync();
            await Page.WaitForFunctionAsync("live === 0");
        }

        await Input.ClickAsync();
        await Expect(Popup).ToBeVisibleAsync();
        await Page.Locator("#remove").EvaluateAsync("button => button.click()");
        await Page.WaitForFunctionAsync("live === 0");
        AssertNoBrowserErrors();
    }

    [Fact]
    public async Task Outside_click_works_after_the_id_has_changed()
    {
        await Open("changed-id");
        await Page.Locator("#outside").ClickAsync();
        await Expect(Popup).ToBeHiddenAsync();

        await Page.Locator("#change").ClickAsync();
        await Page.Locator("#picker2").ClickAsync();
        await Expect(Popup).ToBeVisibleAsync();
        await Page.Locator("#outside").ClickAsync();

        await Expect(Popup).ToBeHiddenAsync();
    }

    [Fact]
    public async Task Outside_click_works_when_the_id_changes_while_the_popup_is_open()
    {
        await Open("changed-id");
        await Page.Locator("#hover").HoverAsync();
        await Expect(Page.Locator("#picker2")).ToBeVisibleAsync();
        await Expect(Popup).ToBeVisibleAsync();

        await Page.Locator("#outside").ClickAsync();

        await Expect(Popup).ToBeHiddenAsync();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Fast_tab_on_a_slow_connection_does_not_leave_the_popup_open(bool afterTheScript)
    {
        // Each message to the server waits. Thus, the popup opens after the user leaves the input.
        await Page.AddInitScriptAsync("""
            const send = WebSocket.prototype.send;
            WebSocket.prototype.send = function (data) {
                const copy = typeof data === 'string' ? data : data.slice(0);
                setTimeout(() => { if (this.readyState === 1) send.call(this, copy); }, 300);
            };
            """);
        await GoTo("range");
        await Input.FocusAsync();
        // The script sets the position immediately before the server shows the popup.
        if (afterTheScript) await Page.WaitForFunctionAsync("document.querySelector('.daterangepicker').style.top !== ''");

        await Page.Keyboard.PressAsync("Tab");

        await Expect(Page.Locator("#after")).ToBeFocusedAsync();
        await Page.WaitForTimeoutAsync(2500);
        await Expect(Popup).ToBeHiddenAsync();
        await Expect(Page.Locator("#after")).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Popup_that_becomes_inline_is_a_part_of_the_page()
    {
        await GoTo("inline-later");
        await Page.Locator("input").ClickAsync();
        await Expect(Popup).ToBeVisibleAsync();
        await Page.Locator("#outside").ClickAsync();
        await Expect(Popup).ToBeHiddenAsync();

        await Page.Locator("#change").ClickAsync();

        await Expect(Popup).ToBeVisibleAsync();
        await Expect(Popup).Not.ToHaveCSSAsync("position", "fixed");
    }

    [Fact]
    public async Task Missing_id_in_the_template_is_reported()
    {
        await GoTo("template-without-id");

        var warning = await Page.RunAndWaitForConsoleMessageAsync(() => Page.Locator("#open").ClickAsync(),
            new() { Predicate = message => message.Type == "warning" && message.Text.Contains("context.Id") });

        Assert.NotNull(warning);
        await Expect(Popup).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Body_can_be_the_anchor()
    {
        await GoTo("body");
        await Page.EvaluateAsync("document.body.id = 'page'");

        await Page.Locator("#open").ClickAsync();

        await Expect(Popup).ToBeVisibleAsync();
        AssertNoBrowserErrors();
    }

    [Fact]
    public async Task Container_is_empty_after_the_picker_is_removed()
    {
        await Open("removable-container");

        await Page.Locator("#remove").EvaluateAsync("button => button.click()");

        await Expect(Popup).ToHaveCountAsync(0);
        AssertNoBrowserErrors();
    }

    [Fact]
    public async Task Script_is_loaded_again_after_a_network_failure()
    {
        var requests = 0;
        await Page.RouteAsync("**/clickAndPositionHandler*", route =>
            Interlocked.Increment(ref requests) == 1 ? route.AbortAsync() : route.ContinueAsync());
        await GoTo("retry");

        await Page.Locator("#open").ClickAsync();
        await Expect(Events).ToHaveTextAsync("JSException");
        ForgetBrowserErrors();
        await Page.Locator("#open").ClickAsync();

        await Expect(Popup).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Colors_can_be_changed_with_variables()
    {
        await GoTo("range");
        await Page.AddStyleTagAsync(new() { Content = ":root { --drp-bg: rgb(33, 37, 41); --drp-color: rgb(248, 249, 250); --drp-active-bg: rgb(200, 0, 0); }" });
        await Input.ClickAsync();
        await Expect(Popup).ToBeVisibleAsync();

        await Expect(Popup).ToHaveCSSAsync("background-color", "rgb(33, 37, 41)");
        await Expect(Day(2)).ToHaveCSSAsync("color", "rgb(248, 249, 250)");
        await Expect(Page.Locator(".left td.start-date")).ToHaveCSSAsync("background-color", "rgb(200, 0, 0)");
        await Expect(Page.Locator(".left td.off").First).ToHaveCSSAsync("background-color", "rgb(33, 37, 41)");
    }

    private static void Near(float expected, float actual) => Assert.InRange(actual, expected - 1.5f, expected + 1.5f);
}

namespace BlazorDateRangePicker.E2E;

/// <summary>Behaviour that depends on the browser layout and the JavaScript module.</summary>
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
        // A later round trip to the server proves that the outside click has been processed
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

    private static void Near(float expected, float actual) => Assert.InRange(actual, expected - 1.5f, expected + 1.5f);
}

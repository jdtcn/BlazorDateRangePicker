using System.Text.RegularExpressions;

namespace BlazorDateRangePicker.E2E;

public class SelectionTests(E2EFixture fixture) : E2ETest(fixture)
{
    [Fact]
    public async Task Range_across_two_calendars_is_applied()
    {
        await Open("range");

        await Day(12).ClickAsync();
        await Expect(Apply).ToBeDisabledAsync();
        await Day(7, "right").ClickAsync();
        await Apply.ClickAsync();

        await Expect(Popup).ToBeHiddenAsync();
        await Expect(Input).ToHaveValueAsync("5/12/2024 - 6/7/2024");
        await Expect(Start).ToHaveTextAsync("2024-05-12 00:00");
        await Expect(End).ToHaveTextAsync("2024-06-07 23:59");
        await Expect(Events).ToHaveTextAsync("opened,closed,range");
        AssertNoBrowserErrors();
    }

    [Fact]
    public async Task Cancel_keeps_the_previous_range()
    {
        await Open("range");

        await Day(2).ClickAsync();
        await Cancel.ClickAsync();

        await Expect(Popup).ToBeHiddenAsync();
        await Expect(Input).ToHaveValueAsync("5/10/2024 - 5/20/2024");
        await Expect(Events).ToHaveTextAsync("opened,closed,cancel");
    }

    [Fact]
    public async Task Hover_previews_the_range()
    {
        await Open("range");

        await Day(10).ClickAsync();
        await Day(14).HoverAsync();

        await Expect(Day(12)).ToHaveClassAsync(new Regex("in-range"));
        await Expect(Day(16)).Not.ToHaveClassAsync(new Regex("in-range"));
    }

    [Fact]
    public async Task AutoApply_closes_after_the_second_date()
    {
        await Open("auto-apply");
        await Expect(Apply).ToBeHiddenAsync();

        await Day(3).ClickAsync();
        await Day(6).ClickAsync();

        await Expect(Popup).ToBeHiddenAsync();
        await Expect(Input).ToHaveValueAsync("5/3/2024 - 5/6/2024");
    }

    [Fact]
    public async Task Single_date()
    {
        await Open("single");
        await Expect(Page.Locator(".drp-calendar")).ToHaveCountAsync(1);

        await Day(17).ClickAsync();

        await Expect(Popup).ToBeHiddenAsync();
        await Expect(Input).ToHaveValueAsync("5/17/2024");
    }

    [Fact]
    public async Task Predefined_and_custom_ranges()
    {
        await Open("ranges");
        await Expect(Page.Locator(".drp-calendar.left")).ToBeHiddenAsync();

        await Page.GetByText("Custom Range").ClickAsync();
        await Expect(Page.Locator(".drp-calendar.left")).ToBeVisibleAsync();
        await Page.GetByText("First week").ClickAsync();

        await Expect(Popup).ToBeHiddenAsync();
        await Expect(Input).ToHaveValueAsync("5/1/2024 - 5/7/2024");
    }

    [Fact]
    public async Task Limits_block_days_and_navigation()
    {
        await Open("limits");
        await Expect(Day(4)).ToHaveClassAsync(new Regex("disabled"));
        await Expect(Day(9)).ToHaveClassAsync(new Regex("disabled"));
        await Expect(Page.Locator(".left th.prev")).ToHaveCountAsync(0);

        await Day(12).ClickAsync();
        await Expect(Day(13)).ToHaveClassAsync(new Regex("disabled"));
        await Expect(Day(25)).ToHaveClassAsync(new Regex("disabled"));
        await Day(15).ClickAsync();
        await Apply.ClickAsync();

        await Expect(Input).ToHaveValueAsync("5/12/2024 - 5/15/2024");
    }

    [Fact]
    public async Task Time_is_applied_to_the_range()
    {
        await Open("time");

        await Day(12).ClickAsync();
        await Day(14).ClickAsync();
        await Page.Locator(".left .hourselect").SelectOptionAsync("7");
        await Page.Locator(".left .minuteselect").SelectOptionAsync("15");
        await Page.Locator(".right .hourselect").SelectOptionAsync("20");
        await Page.Locator(".right .minuteselect").SelectOptionAsync("30");
        await Apply.ClickAsync();

        await Expect(Start).ToHaveTextAsync("2024-05-12 07:15");
        await Expect(End).ToHaveTextAsync("2024-05-14 20:30");
    }

    [Fact]
    public async Task Months_are_changed_with_arrows_and_dropdowns()
    {
        await Open("range?linked=true");
        var month = Page.Locator(".left .monthselect");

        await Page.Locator(".left th.prev").ClickAsync();
        await Expect(month).ToHaveValueAsync("4");
        await Expect(Page.Locator(".right .monthselect")).ToHaveValueAsync("5");
        await month.SelectOptionAsync("2");
        await Expect(Page.Locator(".left tbody td:not(.ends)")).ToHaveCountAsync(29);
        await Expect(Page.Locator(".right .monthselect")).ToHaveValueAsync("3");
    }

    [Fact]
    public async Task Typed_range_is_applied_and_cleared()
    {
        await GoTo("range");

        await Input.FillAsync("6/1/2024 - 6/5/2024");
        await Expect(Start).ToHaveTextAsync("2024-06-01 00:00");
        await Input.FillAsync("");

        await Expect(Start).ToHaveTextAsync("none");
        await Expect(End).ToHaveTextAsync("none");
        await Expect(Events).ToHaveTextAsync(new Regex("reset$"));
    }

    [Fact]
    public async Task Invalid_text_is_restored_on_blur()
    {
        await GoTo("range");

        await Input.PressSequentiallyAsync("oops");
        await Expect(Popup).ToBeVisibleAsync();
        await Page.Locator("#outside").ClickAsync();

        await Expect(Input).ToHaveValueAsync("5/10/2024 - 5/20/2024");
    }

    [Fact]
    public async Task Inline_picker_works_without_an_input()
    {
        await GoTo("inline");
        await Expect(Popup).ToBeVisibleAsync();

        await Day(3).ClickAsync();
        await Day(6).ClickAsync();

        await Expect(Start).ToHaveTextAsync("2024-05-03 00:00");
        await Expect(Popup).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Templates_are_interactive()
    {
        await GoTo("templates");
        var toggle = Page.Locator(".toggle");
        await toggle.ClickAsync();
        await Expect(Popup).ToBeVisibleAsync();

        await Page.Locator(".left td:not(.ends)").GetByText("D12", new() { Exact = true }).ClickAsync();
        await Page.Locator(".left td:not(.ends)").GetByText("D14", new() { Exact = true }).ClickAsync();
        await Page.Locator(".save").ClickAsync();

        await Expect(Popup).ToBeHiddenAsync();
        await Expect(toggle).ToHaveTextAsync("5/12/2024 - 5/14/2024");
    }
}

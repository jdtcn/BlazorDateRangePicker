namespace BlazorDateRangePicker.Tests;

public class RangesTests : PickerTestBase
{
    private static Dictionary<string, DateRange> Ranges => new()
    {
        ["First week"] = new() { Start = D(2024, 5, 1), End = D(2024, 5, 7) },
        ["Selected"] = new() { Start = D(2024, 5, 10), End = D(2024, 5, 20) }
    };

    [Fact]
    public void Ranges_hide_calendars_until_custom_range_is_clicked()
    {
        var cut = RenderMay(p => p.Add(x => x.Ranges, Ranges).Add(x => x.CustomRangeLabel, "Other"));

        Assert.Equal(["First week", "Selected", "Other"], Texts(cut, ".ranges li"));
        Assert.Contains("show-ranges", cut.Find(".daterangepicker").ClassList);
        Assert.DoesNotContain("show-calendar", cut.Find(".daterangepicker").ClassList);

        cut.FindAll(".ranges li")[2].Click();

        Assert.Contains("show-calendar", cut.Find(".daterangepicker").ClassList);
        Assert.Equal("Other", cut.Find(".ranges li.active").TextContent);
    }

    [Fact]
    public void Calendars_are_shown_without_ranges() =>
        Assert.Contains("show-calendar", RenderMay().Find(".daterangepicker").ClassList);

    [Fact]
    public void AlwaysShowCalendars_shows_calendars_next_to_ranges() =>
        Assert.Contains("show-calendar", RenderMay(p => p
            .Add(x => x.Ranges, Ranges)
            .Add(x => x.AlwaysShowCalendars, true)).Find(".daterangepicker").ClassList);

    [Fact]
    public void Custom_range_label_can_be_hidden() =>
        Assert.Equal(2, RenderMay(p => p
            .Add(x => x.Ranges, Ranges)
            .Add(x => x.ShowCustomRangeLabel, false)).FindAll(".ranges li").Count);

    [Fact]
    public async Task Clicking_a_range_applies_it_and_closes_the_picker()
    {
        DateRange selected = null;
        var cut = RenderMay(p => p.Add(x => x.Ranges, Ranges).Add(x => x.OnRangeSelect, v => selected = v));
        await Open(cut);

        cut.FindAll(".ranges li")[0].Click();

        Assert.Equal(D(2024, 5, 1), selected.Start);
        Assert.Equal(D(2024, 5, 8).AddTicks(-1), selected.End);
        Assert.Equal("First week", cut.Instance.ChosenLabel);
        Assert.False(IsOpen(cut));
    }

    [Fact]
    public async Task Range_matching_the_selection_is_active_on_open()
    {
        var cut = RenderMay(p => p.Add(x => x.Ranges, Ranges));

        await Open(cut);

        Assert.Equal("Selected", cut.Find(".ranges li.active").TextContent);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Custom_label_is_active_for_an_unlisted_range(bool alwaysShowCalendars)
    {
        var cut = RenderMay(p => p.Add(x => x.Ranges, Ranges).Add(x => x.AlwaysShowCalendars, alwaysShowCalendars));
        await Open(cut);
        await cut.InvokeAsync(() => cut.Instance.Close());

        cut.Render(p => p.Add(x => x.StartDate, D(2024, 5, 3)));
        await Open(cut);

        Assert.Equal("Custom Range", cut.Find(".ranges li.active").TextContent);
    }

    [Theory]
    [InlineData(false, "Custom Range", "5/14/2024 - 5/16/2024")]
    [InlineData(true, "Custom Range", "5/14/2024 - 5/16/2024")]
    [InlineData(false, "Selected", "5/10/2024 - 5/20/2024")]
    public void Label_belongs_to_the_new_range_in_OnRangeSelect(bool click, string expected, string text)
    {
        string label = null;
        IRenderedComponent<DateRangePicker> cut = null;
        cut = RenderMay(p => p
            .Add(x => x.Ranges, Ranges)
            .Add(x => x.AlwaysShowCalendars, true)
            .Add(x => x.OnRangeSelect, _ => label = cut.Instance.ChosenLabel));
        cut.Find(".ranges li").Click();
        Assert.Equal("First week", label);

        if (click)
        {
            ClickDay(cut, 14);
            ClickDay(cut, 16);
            Apply(cut);
        }
        else
        {
            cut.Find("input").Input(text);
        }

        Assert.Equal(expected, label);
        Assert.Equal(expected, cut.Find(".ranges li.active").TextContent);
    }

    [Fact]
    public async Task Reset_removes_the_label()
    {
        var cut = RenderMay(p => p.Add(x => x.Ranges, Ranges));
        cut.Find(".ranges li").Click();

        await cut.InvokeAsync(() => cut.Instance.Reset());

        Assert.Null(cut.Instance.ChosenLabel);
    }

    [Fact]
    public async Task There_is_no_label_without_ranges()
    {
        var cut = RenderMay();

        await Open(cut);

        Assert.Null(cut.Instance.ChosenLabel);
    }

    [Fact]
    public async Task Chosen_range_stays_active_when_several_cover_the_same_days()
    {
        var cut = RenderMay(p => p
            .Add(x => x.TimePicker, true)
            .Add(x => x.Ranges, new()
            {
                ["Half an hour"] = new() { Start = D(2024, 5, 10, 10, 30), End = D(2024, 5, 10, 11) },
                ["Hour"] = new() { Start = D(2024, 5, 10, 10), End = D(2024, 5, 10, 11) }
            }));
        cut.FindAll(".ranges li")[1].Click();

        await Open(cut);

        Assert.Equal("Hour", cut.Find(".ranges li.active").TextContent);
    }

    [Fact]
    public void Range_time_is_used_with_the_time_picker()
    {
        DateRange selected = null;
        var cut = RenderMay(p => p
            .Add(x => x.TimePicker, true)
            .Add(x => x.Ranges, new() { ["Shift"] = new() { Start = D(2024, 5, 1, 9), End = D(2024, 5, 2, 18, 30) } })
            .Add(x => x.OnRangeSelect, v => selected = v));

        cut.FindAll(".ranges li")[0].Click();

        Assert.Equal(D(2024, 5, 1, 9), selected.Start);
        Assert.Equal(D(2024, 5, 2, 18, 30), selected.End);
    }
}

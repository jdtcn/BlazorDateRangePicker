using Microsoft.Extensions.DependencyInjection;

namespace BlazorDateRangePicker.Tests;

public class SelectionTests : PickerTestBase
{
    private static readonly TimeSpan EndOfDay = TimeSpan.FromDays(1) - TimeSpan.FromTicks(1);

    [Fact]
    public void Initial_range_is_highlighted()
    {
        var cut = RenderMay();

        Assert.Contains("start-date", Day(cut, 10).ClassList);
        Assert.Contains("active", Day(cut, 10).ClassList);
        Assert.Contains("in-range", Day(cut, 15).ClassList);
        Assert.Contains("end-date", Day(cut, 20).ClassList);
        Assert.DoesNotContain("in-range", Day(cut, 21).ClassList);
    }

    [Fact]
    public async Task Range_is_selected_and_applied()
    {
        DateTimeOffset? start = null, end = null;
        DateRange selected = null;
        var log = new List<string>();
        var cut = RenderMay(p => p
            .Add(x => x.StartDateChanged, v => start = v)
            .Add(x => x.EndDateChanged, v => end = v)
            .Add(x => x.OnSelectionStart, v => log.Add($"start {v:MM-dd}"))
            .Add(x => x.OnSelectionEnd, v => log.Add($"end {v:MM-dd}"))
            .Add(x => x.OnRangeSelect, v => { selected = v; log.Add("range"); }));
        await Open(cut);

        ClickDay(cut, 12);
        Assert.True(cut.Find(".applyBtn").HasAttribute("disabled"));
        ClickDay(cut, 7, "right");
        Assert.Null(selected);
        Apply(cut);

        Assert.Equal(["start 05-12", "end 06-07", "range"], log);
        Assert.Equal(D(2024, 5, 12), start);
        Assert.Equal(D(2024, 6, 7) + EndOfDay, end);
        Assert.Equal((start, end), (selected.Start, selected.End));
        Assert.Equal("5/12/2024 - 6/7/2024", cut.Find("input").GetAttribute("value"));
        Assert.False(IsOpen(cut));
    }

    [Fact]
    public void Clicking_before_the_start_restarts_the_selection()
    {
        var cut = RenderMay();

        ClickDay(cut, 15);
        ClickDay(cut, 8);

        Assert.Equal(D(2024, 5, 8), cut.Instance.TStartDate);
        Assert.Null(cut.Instance.TEndDate);
    }

    [Fact]
    public void Same_day_can_be_start_and_end()
    {
        var cut = RenderMay();

        ClickDay(cut, 15);
        ClickDay(cut, 15);

        Assert.Equal(D(2024, 5, 15), cut.Instance.TStartDate);
        Assert.Equal(D(2024, 5, 15) + EndOfDay, cut.Instance.TEndDate);
    }

    [Fact]
    public async Task Cancel_restores_the_previous_range()
    {
        bool? byButton = null;
        var cut = RenderMay(p => p.Add(x => x.OnCancel, v => byButton = v));
        await Open(cut);
        ClickDay(cut, 2);

        cut.Find(".cancelBtn").Click();

        Assert.True(byButton);
        Assert.False(IsOpen(cut));
        Assert.Equal("5/10/2024 - 5/20/2024", cut.Find("input").GetAttribute("value"));
        Assert.Contains("start-date", Day(cut, 10).ClassList);
    }

    // Start and end are the times of the time picker. The end keeps its day, but its time moves to the limit.
    [Theory]
    [InlineData(18, 23, null, 24, 11, 11, 18)]
    [InlineData(9, 8, 24, null, 11, 11, 9)]
    [InlineData(18, 23, 24, 24, 11, 11, 18)]
    [InlineData(6, 23, 24, 24, 11, 11, 6)]
    public void Clicked_range_is_in_the_spans(int start, int end, int? minHours, int? maxHours, int click, int endDay, int endHour)
    {
        var cut = Render<DateRangePicker>(p => p
            .Add(x => x.TimePicker, true)
            .Add(x => x.StartDate, D(2024, 5, 1, start))
            .Add(x => x.EndDate, D(2024, 5, 2, end))
            .Add(x => x.MinSpan, minHours.HasValue ? TimeSpan.FromHours(minHours.Value) : null)
            .Add(x => x.MaxSpan, maxHours.HasValue ? TimeSpan.FromHours(maxHours.Value) : null));

        ClickDay(cut, 10);
        ClickDay(cut, click);

        Assert.Equal((D(2024, 5, 10, start), D(2024, 5, endDay, endHour)), (cut.Instance.TStartDate, cut.Instance.TEndDate));
    }

    [Theory]
    [InlineData(1, 10)]
    [InlineData(7, 16)]
    public void Equal_spans_permit_one_end_day(int days, int endDay)
    {
        IRenderedComponent<DateRangePicker> RenderSpans() => RenderMay(p => p
            .Add(x => x.MinSpan, TimeSpan.FromDays(days))
            .Add(x => x.MaxSpan, TimeSpan.FromDays(days)));
        var clicked = RenderSpans();
        var typed = RenderSpans();

        ClickDay(clicked, 10);
        Assert.Equal([endDay], AvailableFrom(clicked, 10));
        ClickDay(clicked, endDay);
        Apply(clicked);
        typed.Find("input").Input($"5/10/2024 - 5/{endDay}/2024");

        var expected = (D(2024, 5, 10), D(2024, 5, endDay + 1).AddTicks(-1));
        Assert.Equal(expected, (clicked.Instance.StartDate, clicked.Instance.EndDate));
        Assert.Equal(expected, (typed.Instance.StartDate, typed.Instance.EndDate));
    }

    [Theory]
    [InlineData("range")]
    [InlineData("text")]
    [InlineData("parent")]
    public async Task Highlight_of_the_pointer_does_not_stay_after_a_different_selection(string action)
    {
        var cut = RenderMay(p => p
            .Add(x => x.AlwaysShowCalendars, true)
            .Add(x => x.Ranges, new() { ["Two days"] = new() { Start = D(2024, 5, 6), End = D(2024, 5, 7) } }));
        await Open(cut);
        ClickDay(cut, 14);
        Day(cut, 25).MouseOver();
        Assert.Contains("in-range", Day(cut, 20).ClassList);

        if (action == "range") cut.Find(".ranges li").Click();
        else if (action == "text") cut.Find("input").Input("5/6/2024 - 5/7/2024");
        else cut.Render(p => p.Add(x => x.StartDate, D(2024, 5, 6)).Add(x => x.EndDate, D(2024, 5, 7)));

        Assert.Equal(["6", "7"], Texts(cut, ".left tbody td.in-range"));
    }

    [Fact]
    public async Task Day_cannot_be_clicked_while_a_month_loads()
    {
        var gate = Task.CompletedTask;
        var cut = RenderMay(p => p.Add(x => x.OnMonthChangedAsync, (CancellationToken _) => gate));
        await Open(cut);
        var slow = new TaskCompletionSource();
        gate = slow.Task;
        cut.Find(".left .monthselect").Change("3");

        cut.FindAll(".left tbody td")[18].Click();
        Assert.Equal((10, 20), (cut.Instance.TStartDate?.Day, cut.Instance.TEndDate?.Day));

        await cut.InvokeAsync(slow.SetResult);
        ClickDay(cut, 14);
        Assert.Equal(D(2024, 3, 14), cut.Instance.TStartDate);
    }

    [Fact]
    public async Task Cancel_in_a_single_picker_ignores_EndDate()
    {
        var cut = RenderMay(p => p.Add(x => x.SingleDatePicker, true).Add(x => x.AutoApply, false));
        await Open(cut);
        ClickDay(cut, 15);

        cut.Find(".cancelBtn").Click();

        Assert.Equal((D(2024, 5, 10), D(2024, 5, 10)), (cut.Instance.TStartDate, cut.Instance.TEndDate));
    }

    [Fact]
    public async Task AutoApply_applies_after_the_second_click()
    {
        var applied = 0;
        var cut = RenderMay(p => p.Add(x => x.AutoApply, true).Add(x => x.OnRangeSelect, _ => applied++));
        await Open(cut);
        Assert.Contains("auto-apply", cut.Find(".daterangepicker").ClassList);

        ClickDay(cut, 3);
        Assert.Equal(0, applied);
        ClickDay(cut, 4);

        Assert.Equal(1, applied);
        Assert.False(IsOpen(cut));
    }

    [Fact]
    public async Task SingleDatePicker_selects_one_date_with_one_click()
    {
        DateRange selected = null;
        var cut = RenderMay(p => p
            .Add(x => x.SingleDatePicker, true)
            .Add(x => x.OnRangeSelect, v => selected = v));
        await Open(cut);
        Assert.Empty(cut.FindAll(".drp-calendar.right"));

        ClickDay(cut, 17);

        Assert.Equal(D(2024, 5, 17), selected.Start);
        Assert.Equal(selected.Start, selected.End);
        Assert.Equal("5/17/2024", cut.Find("input").GetAttribute("value"));
        Assert.False(IsOpen(cut));
    }

    // EndDate is null if the parent binds only StartDate, or if there is no selection.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SingleDatePicker_applies_once_when_EndDate_is_empty(bool fromConfig)
    {
        if (fromConfig) Services.AddDateRangePicker(c => c.SingleDatePicker = true);
        var log = new List<string>();
        var cut = Render<DateRangePicker>(p =>
        {
            if (!fromConfig) p.Add(x => x.SingleDatePicker, true).Add(x => x.EndDate, null);
            p.Add(x => x.StartDate, D(2024, 5, 10))
                .Add(x => x.OnSelectionStart, d => log.Add($"start {d:dd}"))
                .Add(x => x.OnSelectionEnd, d => log.Add($"end {d:dd}"))
                .Add(x => x.OnRangeSelect, r => log.Add($"range {r.Start:dd}-{r.End:dd}"));
        });

        ClickDay(cut, 15);

        Assert.Equal(["start 15", "range 15-15"], log);
    }

    [Fact]
    public void Single_picker_end_follows_a_new_start_from_the_parent()
    {
        var cut = Render<DateRangePicker>(p => p.Add(x => x.SingleDatePicker, true).Add(x => x.StartDate, D(2024, 5, 10)));

        cut.Render(p => p.Add(x => x.StartDate, D(2024, 5, 12)));

        Assert.Equal((D(2024, 5, 12), D(2024, 5, 12)), (cut.Instance.TStartDate, cut.Instance.TEndDate));
    }

    [Fact]
    public async Task SingleDatePicker_without_AutoApply_waits_for_the_button()
    {
        var applied = 0;
        var cut = RenderMay(p => p
            .Add(x => x.SingleDatePicker, true)
            .Add(x => x.AutoApply, false)
            .Add(x => x.OnRangeSelect, _ => applied++));
        await Open(cut);

        ClickDay(cut, 17);
        Assert.Equal(0, applied);
        Apply(cut);

        Assert.Equal(1, applied);
    }

    [Fact]
    public void SingleDatePicker_can_show_two_calendars() => Assert.Single(RenderMay(p => p
        .Add(x => x.SingleDatePicker, true)
        .Add(x => x.ShowOnlyOneCalendar, false)).FindAll(".drp-calendar.right"));

    [Fact]
    public void ShowOnlyOneCalendar_still_selects_a_range()
    {
        var cut = RenderMay(p => p.Add(x => x.ShowOnlyOneCalendar, true));
        Assert.Empty(cut.FindAll(".drp-calendar.right"));

        ClickDay(cut, 1);
        ClickDay(cut, 3);
        Apply(cut);

        Assert.Equal("5/1/2024 - 5/3/2024", cut.Instance.FormattedRange);
    }

    [Fact]
    public void Hover_highlights_the_future_range()
    {
        var cut = RenderMay();
        ClickDay(cut, 10);

        Day(cut, 14).MouseOver();

        Assert.Equal(14, cut.Instance.HoverDate?.Day);
        Assert.Contains("in-range", Day(cut, 12).ClassList);
        Assert.Contains("in-range", Day(cut, 14).ClassList);
        Assert.DoesNotContain("in-range", Day(cut, 15).ClassList);
    }

    [Fact]
    public void Click_clears_hover()
    {
        var cut = RenderMay();
        ClickDay(cut, 10);
        Day(cut, 14).MouseOver();

        ClickDay(cut, 12);

        Assert.Null(cut.Instance.HoverDate);
        Assert.DoesNotContain("in-range", Day(cut, 14).ClassList);
    }

    [Fact]
    public async Task Cancel_clears_hover()
    {
        var cut = RenderMay();
        await Open(cut);
        ClickDay(cut, 10);
        Day(cut, 25).MouseOver();

        cut.Find(".cancelBtn").Click();

        Assert.Null(cut.Instance.HoverDate);
        Assert.DoesNotContain("in-range", Day(cut, 25).ClassList);
    }

    [Fact]
    public async Task New_selection_does_not_change_the_range_that_is_being_applied()
    {
        var answer = new TaskCompletionSource<bool>();
        var slow = false;
        DateRange applied = null;
        var cut = RenderMay(p => p
            .Add(x => x.OnRangeSelect, v => applied = v)
            .Add(x => x.DaysEnabledFunctionAsync, _ => slow ? answer.Task : Task.FromResult(true)));
        await Open(cut);
        slow = true;
        var applying = cut.Find(".applyBtn").ClickAsync();
        slow = false;

        await Open(cut);
        await cut.InvokeAsync(() => cut.Instance.ClickDate(D(2024, 6, 5)));
        await cut.InvokeAsync(() => answer.SetResult(true));
        await applying;

        Assert.Equal((10, 20), (applied?.Start.Day, applied?.End.Day));
        Assert.Equal((D(2024, 6, 5), null), (cut.Instance.TStartDate, cut.Instance.TEndDate));
    }

    [Fact]
    public async Task OnClosed_handler_can_change_the_applied_dates()
    {
        IRenderedComponent<DateRangePicker> cut = null;
        cut = RenderMay(p => p.Add(x => x.OnClosed, () => cut.Instance.TEndDate = D(2024, 5, 18)));
        await Open(cut);

        Apply(cut);

        Assert.Equal(D(2024, 5, 18), cut.Instance.EndDate);
    }

    [Fact]
    public void Events_are_raised_in_order()
    {
        var log = new List<string>();
        var cut = RenderMay(p => p
            .Add(x => x.StartDateChanged, _ => log.Add("start"))
            .Add(x => x.EndDateChanged, _ => log.Add("end"))
            .Add(x => x.OnRangeSelect, _ => log.Add("range"))
            .Add(x => x.OnClosed, () => log.Add("closed")));

        ClickDay(cut, 1);
        ClickDay(cut, 2);
        Apply(cut);

        Assert.Equal(["closed", "start", "end", "range"], log);
    }

    [Fact]
    public void Hover_is_ignored_when_the_range_is_complete()
    {
        var calls = 0;
        var cut = RenderMay(p => p.Add(x => x.DaysEnabledFunction, _ =>
        {
            calls++;
            return true;
        }));
        calls = 0;

        Day(cut, 25).MouseOver();

        Assert.Null(cut.Instance.HoverDate);
        Assert.Equal(0, calls);
    }

    [Fact]
    public void Dates_outside_min_and_max_cannot_be_clicked()
    {
        var cut = RenderMay(p => p.Add(x => x.MinDate, D(2024, 5, 5)).Add(x => x.MaxDate, D(2024, 5, 25)));

        Assert.Contains("disabled", Day(cut, 4).ClassList);
        Assert.Contains("available", Day(cut, 5).ClassList);
        Assert.Contains("available", Day(cut, 25).ClassList);
        Assert.Contains("disabled", Day(cut, 26).ClassList);

        ClickDay(cut, 4);
        ClickDay(cut, 26);

        Assert.Equal(10, cut.Instance.TStartDate?.Day);
        Assert.Equal(20, cut.Instance.TEndDate?.Day);
    }

    [Fact]
    public void MinSpan_and_MaxSpan_limit_the_end_date()
    {
        var cut = RenderMay(p => p
            .Add(x => x.MinSpan, TimeSpan.FromDays(3))
            .Add(x => x.MaxSpan, TimeSpan.FromDays(7)));

        ClickDay(cut, 10);

        Assert.Contains("disabled", Day(cut, 12).ClassList);
        Assert.Contains("available", Day(cut, 13).ClassList);
        Assert.Contains("available", Day(cut, 16).ClassList);
        Assert.Contains("disabled", Day(cut, 17).ClassList);
        ClickDay(cut, 17);
        Assert.Null(cut.Instance.TEndDate);
    }

    // The user selects the time of the end date later. Thus, the limits must not disable a day too early.
    [Theory]
    [InlineData(0, 1, null, 10, 31)]
    [InlineData(18, 1, null, 10, 31)]
    [InlineData(0, null, 8, 10, 10)]
    [InlineData(9, null, 8, 10, 10)]
    [InlineData(18, 72, 168, 13, 17)]
    public void Span_limits_take_the_start_time_into_account(int startHour, int? minHours, int? maxHours, int first, int last)
    {
        var cut = Render<DateRangePicker>(p => p
            .Add(x => x.TimePicker, true)
            .Add(x => x.StartDate, D(2024, 5, 1, startHour))
            .Add(x => x.EndDate, D(2024, 5, 2, 17, 45))
            .Add(x => x.MinSpan, minHours.HasValue ? TimeSpan.FromHours(minHours.Value) : null)
            .Add(x => x.MaxSpan, maxHours.HasValue ? TimeSpan.FromHours(maxHours.Value) : null));

        ClickDay(cut, 10);

        Assert.Equal(Enumerable.Range(first, last - first + 1), AvailableFrom(cut, 10));
    }

    private static IEnumerable<int> AvailableFrom(IRenderedComponent<DateRangePicker> cut, int day) =>
        cut.FindAll(".left tbody td.available:not(.ends)").Select(td => int.Parse(td.TextContent)).Where(d => d >= day);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DaysEnabledFunction_disables_days(bool isAsync)
    {
        var cut = RenderMay(p =>
        {
            if (isAsync) p.Add(x => x.DaysEnabledFunctionAsync, d => Task.FromResult(d.Day != 15));
            else p.Add(x => x.DaysEnabledFunction, d => d.Day != 15);
        });

        Assert.Contains("disabled", Day(cut, 15).ClassList);
        Assert.Contains("available", Day(cut, 16).ClassList);
        ClickDay(cut, 15);
        Assert.Equal(10, cut.Instance.TStartDate?.Day);
    }

    public static TheoryData<string> CustomDateResults => ["string", "bool", "Task<string>", "Task<bool>", "Task<object> string", "Task<object> bool"];

    [Theory]
    [MemberData(nameof(CustomDateResults))]
    public void CustomDateFunction_adds_a_class(string kind)
    {
        var cut = RenderMay(p => p
            .Add(x => x.CustomDateClass, "special")
            .Add(x => x.CustomDateFunction, d =>
            {
                var match = d.Day == 15;
                var name = match ? "special" : null;
                return kind switch
                {
                    "string" => name,
                    "bool" => match,
                    "Task<string>" => Task.FromResult(name),
                    "Task<bool>" => Task.FromResult(match),
                    "Task<object> string" => Task.FromResult<object>(name),
                    _ => Task.FromResult<object>(match)
                };
            }));

        Assert.Contains("special", Day(cut, 15).ClassList);
        Assert.DoesNotContain("special", Day(cut, 16).ClassList);
    }

    [Fact]
    public void Dates_changed_by_the_parent_are_displayed()
    {
        var cut = RenderMay();

        cut.Render(p => p.Add(x => x.StartDate, D(2024, 5, 2)).Add(x => x.EndDate, D(2024, 5, 4)));

        Assert.Equal("5/2/2024 - 5/4/2024", cut.Find("input").GetAttribute("value"));
        Assert.Contains("start-date", Day(cut, 2).ClassList);
    }

    // The README uses this method for a custom reset button.
    [Fact]
    public async Task Reset_clears_dates_that_are_not_applied()
    {
        var cut = Render<DateRangePicker>(p => p.Add(x => x.StartDate, null).Add(x => x.EndDate, null));
        await Open(cut);
        ClickDay(cut, 10);
        ClickDay(cut, 12);

        await cut.InvokeAsync(() => cut.Instance.Reset());

        Assert.Equal(string.Empty, cut.Find("input").GetAttribute("value"));
        Assert.False(IsOpen(cut));
    }

    [Fact]
    public async Task Reset_clears_dates_and_raises_the_event()
    {
        var resets = 0;
        DateTimeOffset? start = D(2024, 5, 10);
        var cut = RenderMay(p => p
            .Add(x => x.OnReset, () => resets++)
            .Add(x => x.StartDateChanged, v => start = v));

        await cut.InvokeAsync(() => cut.Instance.Reset());

        Assert.Equal(1, resets);
        Assert.Null(start);
        Assert.Null(cut.Instance.EndDate);
        Assert.Equal(string.Empty, cut.Instance.FormattedRange);
    }
}

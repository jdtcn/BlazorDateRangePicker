namespace BlazorDateRangePicker.Tests;

/// <summary>
/// The corrections of the end date: the order of the dates and the spans, when the user changes the time in small steps.
/// </summary>
public class EndCorrectionTests : PickerTestBase
{
    // The end of the first range is 15 May 20:00.
    private IRenderedComponent<DateRangePicker> RenderDay(
        int? minHours = null, int? maxHours = null, bool hours24 = true, DateTimeOffset? start = null,
        Action<ComponentParameterCollectionBuilder<DateRangePicker>> configure = null) =>
        Render<DateRangePicker>(p =>
        {
            p.Add(x => x.TimePicker, true);
            p.Add(x => x.TimePicker24Hour, hours24);
            p.Add(x => x.StartDate, start ?? D(2024, 5, 15, 9));
            p.Add(x => x.EndDate, D(2024, 5, 15, 20));
            if (minHours.HasValue) p.Add(x => x.MinSpan, TimeSpan.FromHours(minHours.Value));
            if (maxHours.HasValue) p.Add(x => x.MaxSpan, TimeSpan.FromHours(maxHours.Value));
            configure?.Invoke(p);
        });

    private static string Range(IRenderedComponent<DateRangePicker> cut) =>
        FormattableString.Invariant($"{cut.Instance.TStartDate:dd HH:mm} - {cut.Instance.TEndDate:dd HH:mm}");

    private static string EndTime(IRenderedComponent<DateRangePicker> cut) =>
        string.Join(":", new[] { ".hourselect", ".minuteselect" }
            .Select(s => cut.Find($".right {s} option[selected]").GetAttribute("value").PadLeft(2, '0')));

    // From 09:00 AM to 01:00 PM, the user must change two select boxes. Between the two changes, the start is 09:00 PM.
    [Theory]
    [InlineData(null)]
    [InlineData(4)]
    public void Temporary_start_time_does_not_move_the_end(int? minHours)
    {
        var ends = new List<TimeSpan>();
        var cut = RenderDay(minHours, hours24: false, configure: p => p.Add(x => x.OnEndTimeChanged, v => ends.Add(v)));

        cut.Find(".left .ampmselect").Change("PM");
        cut.Find(".left .hourselect").Change("1");

        Assert.Equal("15 13:00 - 15 20:00", Range(cut));
        Assert.Contains("end-date", Day(cut, 15).ClassList);
        // The page gets the temporary end and then the end that the user selected.
        Assert.Equal(TimeSpan.FromHours(20), ends.LastOrDefault(TimeSpan.FromHours(20)));
    }

    // With the maximum span of 8 hours, the first change permits only 16:00. The second change permits 16:30.
    [Fact]
    public void Hour_and_then_minute_use_the_selected_end()
    {
        var cut = RenderDay(maxHours: 8);
        cut.Find(".right .hourselect").Change("17");

        cut.Find(".left .hourselect").Change("8");
        cut.Find(".left .minuteselect").Change("30");

        Assert.Equal("15 08:30 - 15 16:30", Range(cut));
    }

    // The user can also change the end before the start.
    [Fact]
    public void Selected_end_is_used_when_the_start_permits_it()
    {
        var cut = RenderDay(maxHours: 11);

        cut.Find(".right .hourselect").Change("22");
        Assert.Equal("15 09:00 - 15 20:00", Range(cut));
        cut.Find(".left .hourselect").Change("12");

        Assert.Equal("15 12:00 - 15 22:00", Range(cut));
    }

    // A new end time replaces the end from before the correction.
    [Fact]
    public void New_end_time_replaces_the_previous_selection()
    {
        var cut = RenderDay();
        cut.Find(".left .hourselect").Change("21");
        cut.Find(".right .hourselect").Change("22");

        cut.Find(".left .hourselect").Change("10");

        Assert.Equal("15 10:00 - 15 22:00", Range(cut));
    }

    [Theory]
    [InlineData("apply")]
    [InlineData("cancel")]
    public async Task Selected_end_is_not_used_after_apply_or_cancel(string action)
    {
        var cut = RenderDay(maxHours: 11);
        await Open(cut);
        cut.Find(".right .hourselect").Change("23");
        Assert.Equal("15 09:00 - 15 20:00", Range(cut));

        cut.Find($".{action}Btn").Click();
        await Open(cut);
        cut.Find(".left .hourselect").Change("10");

        Assert.Equal("15 10:00 - 15 20:00", Range(cut));
    }

    // The correction of the first range must not change the end time of the next range.
    [Theory]
    [InlineData(null, 10)]
    [InlineData(70, 13)]
    public void Next_range_uses_the_selected_end_time(int? maxHours, int end)
    {
        var cut = RenderDay(maxHours: maxHours, start: D(2024, 5, 14, 19));
        cut.Find(".right .hourselect").Change("18");
        ClickDay(cut, 10);
        ClickDay(cut, end);

        ClickDay(cut, 20);
        Assert.Equal("18:00", EndTime(cut));
        ClickDay(cut, 22);

        Assert.Equal("20 19:00 - 22 18:00", Range(cut));
    }

    // The user can select a day if the spans permit a time of this day. The end moves to this time.
    [Theory]
    [InlineData(22, null, 8, "15,16", 16, "16 06:00")] // A work shift.
    [InlineData(10, null, 24, "15,16", 16, "16 10:00")]
    [InlineData(14, 24, 48, "16,17", 17, "17 14:00")]
    [InlineData(22, 4, 12, "16", 16, "16 10:00")] // The start day is too short for the minimum span.
    [InlineData(6, 24, 24, "16", 16, "16 06:00")]
    [InlineData(0, null, 24, "15", 15, "15 20:00")] // Midnight only is not sufficient for the next day.
    [InlineData(0, 24, 24, "16", 16, "16 00:00")] // But for equal spans, midnight is the only permitted time.
    public void Days_with_a_permitted_time_are_available(int start, int? minHours, int? maxHours, string days, int click, string end)
    {
        var cut = RenderDay(minHours, maxHours, start: D(2024, 5, 14, start));

        ClickDay(cut, 15);
        Assert.Equal(days, string.Join(",", Texts(cut, ".left tbody td.available:not(.ends)").Where(d => int.Parse(d) >= 15)));
        ClickDay(cut, click);

        Assert.Equal($"15 {start:00}:00 - {end}", Range(cut));
    }

    [Fact]
    public void Click_does_not_move_the_end_to_a_disabled_day()
    {
        var cut = RenderDay(4, 12, configure: p => p.Add(x => x.DaysEnabledFunction, d => d.Day != 16));
        cut.Find(".left .hourselect").Change("22");

        ClickDay(cut, 15);
        ClickDay(cut, 15);

        Assert.Null(cut.Instance.TEndDate);
    }

    // No movement of the pointer occurs, for example when the user has only a keyboard.
    [Fact]
    public void Available_days_follow_the_start_time()
    {
        var cut = RenderDay(maxHours: 8);
        ClickDay(cut, 15);
        Assert.Contains("disabled", Day(cut, 16).ClassList);

        cut.Find(".left .hourselect").Change("22");

        Assert.Contains("available", Day(cut, 16).ClassList);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Rejected_range_does_not_keep_its_label(bool fails)
    {
        IRenderedComponent<DateRangePicker> cut = null;
        cut = RenderMay(p => p
            .Add(x => x.Inline, true)
            .Add(x => x.Ranges, new()
            {
                ["A"] = new() { Start = D(2024, 5, 10), End = D(2024, 5, 20) },
                ["B"] = new() { Start = D(2024, 5, 1), End = D(2024, 5, 2) }
            })
            .Add(x => x.EndDateChanged, (DateTimeOffset? _) =>
            {
                // The parent keeps its dates.
                cut.Render(q => q.Add(x => x.StartDate, D(2024, 5, 10)).Add(x => x.EndDate, D(2024, 5, 20)));
                if (fails) throw new InvalidOperationException();
            }));

        try
        {
            await cut.FindAll(".ranges li")[1].ClickAsync(new());
        }
        catch (InvalidOperationException) when (fails)
        {
        }

        Assert.Equal(10, cut.Instance.TStartDate?.Day);
        Assert.Equal("A", cut.Instance.ChosenLabel);
    }

    // For example, a check box "round trip" changes this parameter.
    [Fact]
    public void Range_becomes_one_date_when_SingleDatePicker_goes_on()
    {
        DateRange selected = null;
        var cut = RenderMay(p => p.Add(x => x.OnRangeSelect, v => selected = v));

        cut.Render(p => p.Add(x => x.SingleDatePicker, true));
        Apply(cut);

        Assert.Equal((D(2024, 5, 10), D(2024, 5, 10)), (selected.Start, selected.End));
    }

    [Fact]
    public void Single_picker_without_a_date_has_equal_times()
    {
        TimeSpan? end = null;
        var cut = Render<DateRangePicker>(p => p
            .Add(x => x.TimePicker, true)
            .Add(x => x.TimePicker24Hour, true)
            .Add(x => x.SingleDatePicker, true)
            .Add(x => x.OnEndTimeChanged, v => end = v));

        cut.Find(".left .hourselect").Change("7");

        Assert.Equal(TimeSpan.FromHours(7), end);
    }

    [Fact]
    public async Task Inline_picker_shows_the_typed_time()
    {
        var cut = RenderDay(configure: p => p.Add(x => x.Inline, true).Add(x => x.DateFormat, "yyyy/MM/dd HH:mm"));

        await cut.InvokeAsync(() => cut.Instance.OnTextInput(new() { Value = "2024/05/15 13:30 - 2024/05/16 14:00" }));
        cut.Find(".left .minuteselect").Change("45");

        Assert.Equal("15 13:45 - 16 14:00", Range(cut));
    }
}

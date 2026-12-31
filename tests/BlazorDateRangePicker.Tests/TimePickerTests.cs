using System.Globalization;

namespace BlazorDateRangePicker.Tests;

public class TimePickerTests : PickerTestBase
{
    private IRenderedComponent<DateRangePicker> RenderTime(
        Action<ComponentParameterCollectionBuilder<DateRangePicker>> configure = null, bool hours24 = true) =>
        RenderMay(p =>
        {
            p.Add(x => x.TimePicker, true);
            p.Add(x => x.TimePicker24Hour, hours24);
            p.Add(x => x.InitialStartTime, new TimeSpan(9, 15, 0));
            p.Add(x => x.InitialEndTime, new TimeSpan(18, 45, 0));
            configure?.Invoke(p);
        });

    private static string Selected(IRenderedComponent<DateRangePicker> cut, string selector) =>
        cut.Find($"{selector} option[selected]").GetAttribute("value");

    [Fact]
    public void Time_is_hidden_by_default() => Assert.Empty(RenderMay().FindAll(".calendar-time"));

    [Fact]
    public void TwentyFour_hour_mode()
    {
        var cut = RenderTime();

        Assert.Equal(24, cut.FindAll(".left .hourselect option").Count);
        Assert.Equal(60, cut.FindAll(".left .minuteselect option").Count);
        Assert.Empty(cut.FindAll(".ampmselect"));
    }

    [Fact]
    public void Initial_time_is_shown_when_nothing_is_selected()
    {
        var cut = Render<DateRangePicker>(p => p
            .Add(x => x.TimePicker, true)
            .Add(x => x.TimePicker24Hour, true)
            .Add(x => x.InitialStartTime, new TimeSpan(9, 15, 0))
            .Add(x => x.InitialEndTime, new TimeSpan(18, 45, 0)));

        Assert.Equal(("9", "15"), (Selected(cut, ".left .hourselect"), Selected(cut, ".left .minuteselect")));
        Assert.Equal(("18", "45"), (Selected(cut, ".right .hourselect"), Selected(cut, ".right .minuteselect")));
    }

    [Fact]
    public void Changed_time_is_applied_to_the_range_and_raises_events()
    {
        TimeSpan? start = null, end = null;
        DateRange selected = null;
        var cut = RenderTime(p => p
            .Add(x => x.OnStartTimeChanged, v => start = v)
            .Add(x => x.OnEndTimeChanged, v => end = v)
            .Add(x => x.OnRangeSelect, v => selected = v));
        ClickDay(cut, 12);
        ClickDay(cut, 14);

        cut.Find(".left .hourselect").Change("7");
        cut.Find(".left .minuteselect").Change("5");
        cut.Find(".right .hourselect").Change("20");
        cut.Find(".right .minuteselect").Change("30");
        Apply(cut);

        Assert.Equal(new TimeSpan(7, 5, 0), start);
        Assert.Equal(new TimeSpan(20, 30, 0), end);
        Assert.Equal(D(2024, 5, 12, 7, 5), selected.Start);
        Assert.Equal(D(2024, 5, 14, 20, 30), selected.End);
    }

    [Theory]
    [InlineData("12", "AM", 0)]
    [InlineData("1", "AM", 1)]
    [InlineData("12", "PM", 12)]
    [InlineData("11", "PM", 23)]
    public void Twelve_hour_mode_converts_hours(string hour, string amPm, int expected)
    {
        var time = TimeSpan.Zero;
        var cut = RenderTime(p => p.Add(x => x.OnStartTimeChanged, v => time = v), hours24: false);
        Assert.Equal(12, cut.FindAll(".left .hourselect option").Count);

        cut.Find(".left .ampmselect").Change(amPm);
        cut.Find(".left .hourselect").Change(hour);

        Assert.Equal(expected, time.Hours);
        Assert.Equal(hour, Selected(cut, ".left .hourselect"));
        Assert.Equal(amPm, Selected(cut, ".left .ampmselect"));
    }

    [Fact]
    public void Increment_limits_minutes() => Assert.Equal(["00", "15", "30", "45"],
        Texts(RenderTime(p => p.Add(x => x.TimePickerIncrement, 15)), ".left .minuteselect option"));

    [Fact]
    public void Seconds_can_be_selected()
    {
        var time = TimeSpan.Zero;
        var cut = RenderTime(p => p
            .Add(x => x.TimePickerSeconds, true)
            .Add(x => x.OnStartTimeChanged, v => time = v));

        cut.FindAll(".left .calendar-time select")[2].Change("42");

        Assert.Equal(42, time.Seconds);
    }

    [Fact]
    public void TimeEnabledFunction_limits_the_options()
    {
        var days = new List<DateTimeOffset?>();
        var cut = RenderTime(p => p
            .Add(x => x.TimePickerSeconds, true)
            .Add(x => x.TimeEnabledFunction, day =>
            {
                days.Add(day);
                return Task.FromResult(new TimeSettings { Hours = [9, 10], Minutes = [15, 45], Seconds = [0] });
            }));

        Assert.Equal(["09", "10"], Texts(cut, ".left .hourselect option"));
        Assert.Equal(["15", "45", "00"], Texts(cut, ".left .minuteselect option"));
        Assert.Contains(days, d => d?.Day == 10);
        Assert.Contains(days, d => d?.Day == 20);
    }

    [Fact]
    public void One_day_can_be_selected_when_the_end_time_is_before_the_start_time()
    {
        DateRange selected = null;
        var cut = Render<DateRangePicker>(p => p
            .Add(x => x.TimePicker, true)
            .Add(x => x.StartDate, D(2024, 5, 1, 18))
            .Add(x => x.EndDate, D(2024, 5, 2, 9))
            .Add(x => x.OnRangeSelect, v => selected = v));

        ClickDay(cut, 15);
        ClickDay(cut, 15);
        Apply(cut);

        Assert.Equal((D(2024, 5, 15, 18), D(2024, 5, 15, 18)), (selected.Start, selected.End));
    }

    [Theory]
    [InlineData(".left", "20", 20, 20)] // The new start is after the end. The end moves to the start.
    [InlineData(".right", "7", 9, 9)] // The new end is before the start. The end moves to the start.
    public void Range_of_one_day_does_not_end_before_it_starts(string side, string hour, int startHour, int endHour)
    {
        TimeSpan? end = null;
        var cut = Render<DateRangePicker>(p => p
            .Add(x => x.TimePicker, true)
            .Add(x => x.TimePicker24Hour, true)
            .Add(x => x.StartDate, D(2024, 5, 15, 9))
            .Add(x => x.EndDate, D(2024, 5, 15, 18))
            .Add(x => x.OnEndTimeChanged, v => end = v));

        cut.Find($"{side} .hourselect").Change(hour);

        Assert.Equal((D(2024, 5, 15, startHour), D(2024, 5, 15, endHour)), (cut.Instance.TStartDate, cut.Instance.TEndDate));
        Assert.Equal(TimeSpan.FromHours(endHour), end);
        Assert.Equal(endHour.ToString(), Selected(cut, ".right .hourselect"));
    }

    [Theory]
    [InlineData(".left")]
    [InlineData(".right")]
    public void Single_date_has_one_time(string side)
    {
        DateRange selected = null;
        var cut = Render<DateRangePicker>(p => p
            .Add(x => x.SingleDatePicker, true)
            .Add(x => x.ShowOnlyOneCalendar, false)
            .Add(x => x.TimePicker, true)
            .Add(x => x.TimePicker24Hour, true)
            .Add(x => x.StartDate, D(2024, 5, 10, 9))
            .Add(x => x.OnRangeSelect, v => selected = v));

        cut.Find($"{side} .hourselect").Change("14");
        Apply(cut);

        Assert.Equal((D(2024, 5, 10, 14), D(2024, 5, 10, 14)), (selected.Start, selected.End));
    }

    [Fact]
    public void Cancel_restores_the_time()
    {
        var cut = RenderTime(p => p.Add(x => x.Inline, true));
        cut.Find(".left .hourselect").Change("14");

        cut.Find(".cancelBtn").Click();

        Assert.Equal("0", Selected(cut, ".left .hourselect"));
    }

    [Fact]
    public async Task Initial_time_is_used_when_opened()
    {
        var cut = Render<DateRangePicker>(p => p
            .Add(x => x.TimePicker, true)
            .Add(x => x.TimePicker24Hour, true)
            .Add(x => x.InitialStartTime, new TimeSpan(9, 15, 0))
            .Add(x => x.InitialEndTime, new TimeSpan(18, 45, 0)));

        await Open(cut);

        Assert.Equal(("9", "18"), (Selected(cut, ".left .hourselect"), Selected(cut, ".right .hourselect")));
    }

    [Fact]
    public void Hidden_seconds_are_not_added_to_the_selected_time()
    {
        // The initial value is the end of the day, 23:59:59.
        TimeSpan? end = null;
        var cut = RenderMay(p => p.Add(x => x.TimePicker, true).Add(x => x.TimePicker24Hour, true).Add(x => x.OnEndTimeChanged, v => end = v));
        cut.Render(p => p.Add(x => x.EndDate, D(2024, 5, 21).AddTicks(-1)));

        cut.Find(".right .hourselect").Change("18");

        Assert.Equal(new TimeSpan(18, 59, 0), end);
    }

    // The first range is 15 May 09:00 - 20:00.
    [Theory]
    [InlineData(".right", "9", 2, null, null, 9, 15, 11)] // The end is too close. It moves to the minimum limit.
    [InlineData(".right", "23", null, 12, null, 9, 15, 21)] // The end is too far. It moves to the maximum limit.
    [InlineData(".left", "18", 10, null, null, 18, 16, 4)] // The new start moves the end to the next day.
    [InlineData(".left", "18", 10, null, 15, 18, 15, 20)] // MaxDate does not permit the next day.
    public void Changed_time_keeps_the_range_in_the_spans(
        string side, string hour, int? minHours, int? maxHours, int? maxDay, int startHour, int endDay, int endHour)
    {
        TimeSpan? reported = TimeSpan.FromHours(20);
        var cut = Render<DateRangePicker>(p => p
            .Add(x => x.TimePicker, true)
            .Add(x => x.TimePicker24Hour, true)
            .Add(x => x.StartDate, D(2024, 5, 15, 9))
            .Add(x => x.EndDate, D(2024, 5, 15, 20))
            .Add(x => x.MinSpan, minHours.HasValue ? TimeSpan.FromHours(minHours.Value) : null)
            .Add(x => x.MaxSpan, maxHours.HasValue ? TimeSpan.FromHours(maxHours.Value) : null)
            .Add(x => x.MaxDate, maxDay.HasValue ? D(2024, 5, maxDay.Value) : null)
            .Add(x => x.OnEndTimeChanged, v => reported = v));

        cut.Find($"{side} .hourselect").Change(hour);

        Assert.Equal((D(2024, 5, 15, startHour), D(2024, 5, endDay, endHour)), (cut.Instance.TStartDate, cut.Instance.TEndDate));
        Assert.Equal(TimeSpan.FromHours(endHour), reported);
        Assert.Equal(endHour.ToString(), Selected(cut, ".right .hourselect"));
        Assert.Contains("end-date", Day(cut, endDay).ClassList);
    }

    [Fact]
    public void OnEndTimeChanged_does_not_occur_if_a_new_start_time_does_not_move_the_end()
    {
        var starts = new List<TimeSpan>();
        var ends = new List<TimeSpan>();
        var cut = RenderTime(p => p.Add(x => x.OnStartTimeChanged, v => starts.Add(v)).Add(x => x.OnEndTimeChanged, v => ends.Add(v)));

        cut.Find(".left .hourselect").Change("7");

        Assert.Equal([TimeSpan.FromHours(7)], starts);
        Assert.Empty(ends);
    }

    [Fact]
    public void Spans_do_not_change_a_single_date()
    {
        var cut = RenderTime(p => p.Add(x => x.SingleDatePicker, true).Add(x => x.MinSpan, TimeSpan.FromDays(2)));

        cut.Find(".left .hourselect").Change("7");

        Assert.Equal((D(2024, 5, 10, 7), D(2024, 5, 10, 7)), (cut.Instance.TStartDate, cut.Instance.TEndDate));
    }

    [Fact]
    public void End_of_the_day_can_be_selected_again()
    {
        var cut = RenderMay(p => p.Add(x => x.TimePicker, true).Add(x => x.TimePicker24Hour, true));
        cut.Render(p => p.Add(x => x.EndDate, D(2024, 5, 21).AddTicks(-1)));

        cut.Find(".right .hourselect").Change("22");
        Assert.Equal(D(2024, 5, 20, 22, 59), cut.Instance.TEndDate);
        cut.Find(".right .hourselect").Change("23");

        Assert.Equal(D(2024, 5, 21).AddTicks(-1), cut.Instance.TEndDate);
    }

    [Theory]
    [InlineData(false, ".left")]
    [InlineData(true, ".right")]
    public void Last_minute_of_a_start_or_a_single_date_has_no_seconds(bool single, string side)
    {
        var cut = Render<DateRangePicker>(p => p
            .Add(x => x.TimePicker, true)
            .Add(x => x.TimePicker24Hour, true)
            .Add(x => x.SingleDatePicker, single)
            .Add(x => x.ShowOnlyOneCalendar, false)
            .Add(x => x.StartDate, D(2024, 5, 10, 22, 59))
            .Add(x => x.EndDate, D(2024, 5, 20)));

        cut.Find($"{side} .hourselect").Change("23");

        Assert.Equal(D(2024, 5, 10, 23, 59), cut.Instance.TStartDate);
    }

    [Theory]
    [InlineData(15, 5)] // The options are 00, 15, 30, 45 and the current minute, 59.
    [InlineData(0, 60)]
    public void Current_minute_is_shown_with_any_increment(int increment, int options)
    {
        var cut = Render<DateRangePicker>(p => p.Add(x => x.TimePicker, true).Add(x => x.TimePickerIncrement, increment));

        Assert.Equal("59", Selected(cut, ".right .minuteselect"));
        Assert.Equal(options, cut.FindAll(".right .minuteselect option").Count);
    }

    [Fact]
    public void TimeEnabledFunction_may_limit_hours_only()
    {
        var cut = RenderTime(p => p.Add(x => x.TimeEnabledFunction, _ => Task.FromResult(new TimeSettings { Hours = [9, 10] })));

        Assert.Equal(["09", "10"], Texts(cut, ".left .hourselect option"));
        Assert.Equal(60, cut.FindAll(".left .minuteselect option").Count);
    }

    [Fact]
    public async Task Slow_answer_about_a_previous_day_is_ignored()
    {
        var answers = new Dictionary<int, TaskCompletionSource<TimeSettings>>();
        var cut = RenderTime();
        cut.Render(p => p.Add(x => x.TimeEnabledFunction, day =>
        {
            if (day?.Day is not (12 or 15)) return Task.FromResult(new TimeSettings { Hours = [0] });
            if (!answers.TryGetValue(day.Value.Day, out var answer)) answers[day.Value.Day] = answer = new();
            return answer.Task;
        }));
        ClickDay(cut, 12);
        ClickDay(cut, 14);
        ClickDay(cut, 15);

        await cut.InvokeAsync(() => answers[15].SetResult(new() { Hours = [15] }));
        await cut.InvokeAsync(() => answers[12].SetResult(new() { Hours = [12] }));

        Assert.Equal(["15"], Texts(cut, ".left .hourselect option"));
    }

    [Fact]
    public void AutoApply_is_turned_off() =>
        Assert.False(RenderTime(p => p.Add(x => x.AutoApply, true)).Instance.AutoApply);

    [Theory]
    [InlineData("en-US", false)]
    [InlineData("de-DE", true)]
    public void Clock_format_follows_the_current_culture(string name, bool expected)
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(name);

        Assert.Equal(expected, Render<DateRangePicker>().Instance.TimePicker24Hour);
    }

    [Fact]
    public void Time_follows_the_dates_changed_by_the_parent()
    {
        var cut = RenderTime(p => p.Add(x => x.Inline, true));

        cut.Render(p => p.Add(x => x.StartDate, D(2024, 5, 3, 15, 20)));

        Assert.Equal(("15", "20"), (Selected(cut, ".left .hourselect"), Selected(cut, ".left .minuteselect")));
        ClickDay(cut, 12);
        Assert.Equal(D(2024, 5, 12, 15, 20), cut.Instance.TStartDate);
    }

    // In ko-KR and zh-TW, AM/PM is at the start. In my-MM, AM/PM occurs with a 24-hour clock. In fr-CA, "h" is quoted text.
    [Theory]
    [InlineData("en-US", false)]
    [InlineData("de-DE", true)]
    [InlineData("ko-KR", false)]
    [InlineData("zh-TW", false)]
    [InlineData("my-MM", true)]
    [InlineData("fr-CA", true)]
    public void Clock_format_follows_the_Culture_parameter(string name, bool expected) =>
        Assert.Equal(expected, Render<DateRangePicker>(p => p
            .Add(x => x.Culture, CultureInfo.GetCultureInfo(name))).Instance.TimePicker24Hour);
}

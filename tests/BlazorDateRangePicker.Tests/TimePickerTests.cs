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

    // AM/PM comes first in ko-KR and zh-TW, my-MM shows it with a 24-hour clock, "h" is quoted text in fr-CA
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

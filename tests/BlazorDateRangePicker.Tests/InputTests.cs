using System.Globalization;

namespace BlazorDateRangePicker.Tests;

public class InputTests : PickerTestBase
{
    private static string Value(IRenderedComponent<DateRangePicker> cut) => cut.Find("input").GetAttribute("value");

    [Fact]
    public void Empty_picker_has_an_empty_value() => Assert.Equal(string.Empty, Render<DateRangePicker>().Instance.FormattedRange);

    [Fact]
    public void DateFormat_is_used_for_display_and_parsing()
    {
        var cut = RenderMay(p => p.Add(x => x.DateFormat, "dd.MM.yyyy"));
        Assert.Equal("10.05.2024 - 20.05.2024", Value(cut));

        cut.Find("input").Input("01.05.2024 - 03.05.2024");

        Assert.Equal(D(2024, 5, 1), cut.Instance.StartDate);
        Assert.Equal(D(2024, 5, 4).AddTicks(-1), cut.Instance.EndDate);
    }

    [Fact]
    public void Typed_range_is_applied()
    {
        DateRange selected = null;
        var cut = RenderMay(p => p.Add(x => x.OnRangeSelect, v => selected = v));

        cut.Find("input").Input("6/1/2024 - 6/5/2024");

        Assert.Equal((6, 1), (selected.Start.Month, selected.Start.Day));
        Assert.Equal((6, 5), (selected.End.Month, selected.End.Day));
    }

    [Fact]
    public void Typed_single_date_is_applied()
    {
        var cut = RenderMay(p => p.Add(x => x.SingleDatePicker, true));

        cut.Find("input").Input("6/1/2024");

        Assert.Equal(D(2024, 6, 1), cut.Instance.StartDate);
        Assert.Equal(cut.Instance.StartDate, cut.Instance.EndDate);
    }

    [Theory]
    [InlineData("garbage")]
    [InlineData("6/1/2024")]
    [InlineData("6/5/2024 - 6/1/2024")]
    public void Invalid_text_is_kept_while_editing_and_dropped_on_blur(string text)
    {
        var applied = 0;
        var cut = RenderMay(p => p.Add(x => x.OnRangeSelect, _ => applied++));

        cut.Find("input").Input(text);
        Assert.Equal(text, cut.Instance.FormattedRange);
        cut.Find("input").FocusOut();

        Assert.Equal(0, applied);
        Assert.Equal("5/10/2024 - 5/20/2024", Value(cut));
    }

    [Fact]
    public void Typed_dates_are_clamped_to_min_and_max()
    {
        var cut = RenderMay(p => p.Add(x => x.MinDate, D(2024, 5, 5)).Add(x => x.MaxDate, D(2024, 5, 25)));

        cut.Find("input").Input("5/1/2024 - 5/30/2024");

        Assert.Equal("5/5/2024 - 5/25/2024", cut.Instance.FormattedRange);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Typed_range_is_applied_when_only_a_span_is_limited(bool min)
    {
        var cut = RenderMay(p =>
        {
            if (min) p.Add(x => x.MinSpan, TimeSpan.FromDays(2));
            else p.Add(x => x.MaxSpan, TimeSpan.FromDays(10));
        });

        cut.Find("input").Input("6/1/2024 - 6/5/2024");

        Assert.Equal(D(2024, 6, 1), cut.Instance.StartDate);
        Assert.Equal(D(2024, 6, 5).Date, cut.Instance.EndDate?.Date);
    }

    [Theory]
    [InlineData(true, "6/1/2024 - 6/2/2024", 6)]
    [InlineData(false, "6/1/2024 - 6/30/2024", 10)]
    public void Typed_range_is_adjusted_when_only_a_span_is_limited(bool min, string text, int expectedEndDay)
    {
        var cut = RenderMay(p =>
        {
            if (min) p.Add(x => x.MinSpan, TimeSpan.FromDays(5));
            else p.Add(x => x.MaxSpan, TimeSpan.FromDays(10));
        });

        cut.Find("input").Input(text);

        Assert.Equal(D(2024, 6, 1), cut.Instance.StartDate);
        Assert.Equal(D(2024, 6, expectedEndDay).Date, cut.Instance.EndDate?.Date);
    }

    [Fact]
    public void Typed_range_is_ignored_when_MinSpan_does_not_fit_before_MaxDate()
    {
        var cut = RenderMay(p => p.Add(x => x.MinSpan, TimeSpan.FromDays(5)).Add(x => x.MaxDate, D(2024, 6, 3)));

        cut.Find("input").Input("6/1/2024 - 6/2/2024");

        Assert.Equal(D(2024, 5, 10), cut.Instance.StartDate);
    }

    [Theory]
    [InlineData("yyyy-MM-dd", "2024-06-01 - 2024-06-05")]
    [InlineData("yyyy-MM-dd", "2024-06-01-2024-06-05")]
    [InlineData("dd-MM-yyyy", "01-06-2024 - 05-06-2024")]
    [InlineData("M/d/yyyy", "6/1/2024-6/5/2024")]
    public void Range_is_parsed_when_the_date_format_contains_dashes(string format, string text)
    {
        var cut = RenderMay(p => p.Add(x => x.DateFormat, format));

        cut.Find("input").Input(text);

        Assert.Equal((D(2024, 6, 1).Date, D(2024, 6, 5).Date), (cut.Instance.StartDate?.Date, cut.Instance.EndDate?.Date));
    }

    [Theory]
    [InlineData("nl-NL")]
    [InlineData("en-CA")]
    [InlineData("sv-SE")]
    [InlineData("de-DE")]
    public void Displayed_text_can_be_parsed_back(string name)
    {
        var culture = CultureInfo.GetCultureInfo(name);
        var cut = RenderMay(p => p.Add(x => x.Culture, culture));

        cut.Find("input").Input(Value(cut).Replace("10", "11"));

        Assert.Equal((D(2024, 5, 11).Date, D(2024, 5, 20).Date), (cut.Instance.StartDate?.Date, cut.Instance.EndDate?.Date));
    }

    [Theory]
    [InlineData("M/d/yyyy", "6/1/2024 - 6/5/2024")]
    [InlineData("yyyy-MM-dd", "2024-06-01")]
    public void Single_picker_takes_the_first_date(string format, string text)
    {
        var cut = RenderMay(p => p.Add(x => x.SingleDatePicker, true).Add(x => x.DateFormat, format));

        cut.Find("input").Input(text);

        Assert.Equal((D(2024, 6, 1), D(2024, 6, 1)), (cut.Instance.StartDate, cut.Instance.EndDate));
    }

    [Fact]
    public void Typed_single_date_is_clamped_to_MaxDate()
    {
        var cut = RenderMay(p => p.Add(x => x.SingleDatePicker, true).Add(x => x.MaxDate, D(2024, 5, 25, 14)));

        cut.Find("input").Input("12/31/2030");

        Assert.Equal(D(2024, 5, 25), cut.Instance.StartDate);
    }

    [Fact]
    public void MinDate_and_MaxDate_limit_days_whatever_their_time_is()
    {
        var cut = RenderMay(p => p.Add(x => x.MinDate, D(2024, 5, 5, 14)).Add(x => x.MaxDate, D(2024, 5, 25, 3)));

        cut.Find("input").Input("5/5/2024 - 5/25/2024");

        Assert.Equal("5/5/2024 - 5/25/2024", cut.Instance.FormattedRange);
        Assert.Equal(5, cut.Instance.StartDate?.Day);
    }

    [Theory]
    [InlineData(false, "5/15/2024 - 5/17/2024")]
    [InlineData(true, "5/15/2024 - 5/17/2024")]
    [InlineData(true, "5/13/2024 - 5/15/2024")]
    public async Task Typed_disabled_day_is_not_accepted(bool isAsync, string text)
    {
        var cut = RenderMay(p =>
        {
            if (isAsync) p.Add(x => x.DaysEnabledFunctionAsync, async d => { await Task.Yield(); return d.Day != 15; });
            else p.Add(x => x.DaysEnabledFunction, d => d.Day != 15);
        });

        await cut.Find("input").InputAsync(text);

        Assert.Equal(10, cut.Instance.StartDate?.Day);
    }

    [Theory]
    [InlineData("range")]
    [InlineData("day")]
    [InlineData("cancel")]
    public async Task Typed_dates_do_not_replace_a_newer_action(string action)
    {
        var answer = new TaskCompletionSource<bool>();
        var slow = false;
        var cut = RenderMay(p => p
            .Add(x => x.AlwaysShowCalendars, true)
            .Add(x => x.Ranges, new() { ["Week"] = new() { Start = D(2024, 5, 1), End = D(2024, 5, 7) } })
            .Add(x => x.DaysEnabledFunctionAsync, _ => slow ? answer.Task : Task.FromResult(true)));
        await Open(cut);
        slow = true;
        var typed = cut.Find("input").InputAsync("5/12/2024 - 5/14/2024");
        slow = false;

        if (action == "range") cut.Find(".ranges li").Click();
        else if (action == "day") ClickDay(cut, 3);
        else cut.Find(".cancelBtn").Click();
        var expected = (cut.Instance.TStartDate, cut.Instance.TEndDate, cut.Instance.StartDate, cut.Instance.EndDate);
        await cut.InvokeAsync(() => answer.SetResult(true));
        await typed;

        Assert.Equal(expected, (cut.Instance.TStartDate, cut.Instance.TEndDate, cut.Instance.StartDate, cut.Instance.EndDate));
        Assert.NotEqual(12, cut.Instance.StartDate?.Day);
    }

    [Fact]
    public void Typed_days_with_the_times_of_the_time_picker_are_not_shorter_than_MinSpan()
    {
        var cut = Render<DateRangePicker>(p => p
            .Add(x => x.TimePicker, true)
            .Add(x => x.InitialStartTime, TimeSpan.FromHours(18))
            .Add(x => x.InitialEndTime, TimeSpan.FromHours(9))
            .Add(x => x.MinSpan, TimeSpan.FromDays(1)));

        cut.Find("input").Input("5/15/2024 - 5/16/2024");

        Assert.Equal((D(2024, 5, 15, 18), D(2024, 5, 16, 18)), (cut.Instance.StartDate, cut.Instance.EndDate));
    }

    // The picker starts on 10 May at 18:00.
    [Theory]
    [InlineData(24, 12, "5/10/2024 - 5/11/2024", 11, 12)] // The calendar permits the same range.
    [InlineData(24, 12, "5/10/2024 - 5/20/2024", 11, 12)] // The end moves to the last day in the span and keeps its time.
    [InlineData(24, 20, "5/10/2024 - 5/11/2024", 11, 18)] // The end time is outside the span. Thus, the end is the limit.
    [InlineData(2, 12, "5/10/2024 - 5/11/2024", 10, 20)] // The end time is before the start. Thus, the end is the limit.
    public void MaxSpan_starts_at_the_time_of_the_time_picker(int maxHours, int endTime, string text, int endDay, int endHour)
    {
        var cut = Render<DateRangePicker>(p => p
            .Add(x => x.TimePicker, true)
            .Add(x => x.InitialStartTime, TimeSpan.FromHours(18))
            .Add(x => x.InitialEndTime, TimeSpan.FromHours(endTime))
            .Add(x => x.MaxSpan, TimeSpan.FromHours(maxHours)));

        cut.Find("input").Input(text);

        Assert.Equal((D(2024, 5, 10, 18), D(2024, 5, endDay, endHour)), (cut.Instance.StartDate, cut.Instance.EndDate));
    }

    [Fact]
    public async Task Typed_days_give_the_same_range_as_clicks()
    {
        IRenderedComponent<DateRangePicker> RenderTimes() => Render<DateRangePicker>(p => p
            .Add(x => x.TimePicker, true)
            .Add(x => x.MaxSpan, TimeSpan.FromDays(1))
            .Add(x => x.StartDate, D(2024, 5, 1, 18))
            .Add(x => x.EndDate, D(2024, 5, 2, 12)));
        var clicked = RenderTimes();
        var typed = RenderTimes();

        await Open(clicked);
        ClickDay(clicked, 10);
        ClickDay(clicked, 11);
        Apply(clicked);
        typed.Find("input").Input("5/10/2024 - 5/11/2024");

        Assert.Equal((D(2024, 5, 10, 18), D(2024, 5, 11, 12)), (clicked.Instance.StartDate, clicked.Instance.EndDate));
        Assert.Equal((clicked.Instance.StartDate, clicked.Instance.EndDate), (typed.Instance.StartDate, typed.Instance.EndDate));
    }

    [Fact]
    public async Task Slow_answer_about_an_older_text_is_ignored()
    {
        var first = new TaskCompletionSource<bool>();
        var slow = false;
        var cut = RenderMay(p => p.Add(x => x.DaysEnabledFunctionAsync,
            d => slow && d.Month == 6 && d.Day == 1 ? first.Task : Task.FromResult(true)));
        slow = true;

        var older = cut.Find("input").InputAsync("6/1/2024 - 6/2/2024");
        slow = false;
        await cut.Find("input").InputAsync("7/1/2024 - 7/2/2024");
        await cut.InvokeAsync(() => first.SetResult(true));
        await older;

        Assert.Equal(7, cut.Instance.StartDate?.Month);
    }

    [Theory]
    [InlineData(null, 8, "05/12/2024 10:00 - 05/12/2024 17:00", 12, 17)]
    [InlineData(null, 8, "05/12/2024 10:00 - 05/12/2024 18:00", 12, 18)]
    [InlineData(null, 8, "05/12/2024 10:00 - 05/12/2024 20:00", 12, 18)]
    [InlineData(null, 72, "05/12/2024 10:00 - 05/20/2024 20:00", 15, 10)]
    [InlineData(null, 38, "05/12/2024 10:00 - 05/20/2024 20:00", 14, 0)]
    [InlineData(48, null, "05/12/2024 10:00 - 05/13/2024 10:00", 14, 10)]
    public void Spans_limit_the_typed_end_to_the_time(int? minHours, int? maxHours, string text, int day, int hour)
    {
        var cut = RenderMay(p => p
            .Add(x => x.TimePicker, true)
            .Add(x => x.DateFormat, "MM/dd/yyyy HH:mm")
            .Add(x => x.MinSpan, minHours.HasValue ? TimeSpan.FromHours(minHours.Value) : null)
            .Add(x => x.MaxSpan, maxHours.HasValue ? TimeSpan.FromHours(maxHours.Value) : null));

        cut.Find("input").Input(text);

        Assert.Equal((D(2024, 5, 12, 10), D(2024, 5, day, hour)), (cut.Instance.StartDate, cut.Instance.EndDate));
    }

    [Theory]
    [InlineData(null, "05/20/2024 10:00 - 05/30/2024 18:00", 20, 23, 59)]
    [InlineData(17, "05/20/2024 10:00 - 05/30/2024 18:00", 20, 17, 0)]
    [InlineData(9, "05/25/2024 10:00 - 05/30/2024 18:00", 25, 10, 0)]
    public void MaxDate_does_not_move_the_typed_end_to_midnight(int? endHour, string text, int startDay, int hour, int minute)
    {
        var cut = Render<DateRangePicker>(p => p
            .Add(x => x.TimePicker, true)
            .Add(x => x.DateFormat, "MM/dd/yyyy HH:mm")
            .Add(x => x.InitialEndTime, endHour.HasValue ? TimeSpan.FromHours(endHour.Value) : null)
            .Add(x => x.MaxDate, D(2024, 5, 25)));

        cut.Find("input").Input(text);

        Assert.Equal(D(2024, 5, startDay, 10), cut.Instance.StartDate);
        var end = cut.Instance.EndDate.Value;
        Assert.Equal((25, hour, minute), (end.Day, end.Hour, end.Minute));
    }

    [Fact]
    public void Unlimited_MaxSpan_is_supported()
    {
        var cut = RenderMay(p => p.Add(x => x.MaxSpan, TimeSpan.MaxValue));

        cut.Find("input").Input("6/1/2024 - 6/5/2024");

        Assert.Equal(6, cut.Instance.StartDate?.Month);
    }

    [Fact]
    public void Typed_midnight_is_kept()
    {
        var cut = RenderMay(p => p.Add(x => x.TimePicker, true).Add(x => x.DateFormat, "MM/dd/yyyy HH:mm"));

        cut.Find("input").Input("05/12/2024 10:00 - 05/14/2024 00:00");

        Assert.Equal((D(2024, 5, 12, 10), D(2024, 5, 14)), (cut.Instance.StartDate, cut.Instance.EndDate));
    }

    [Fact]
    public void Typed_range_of_one_day_does_not_end_before_it_starts()
    {
        var cut = Render<DateRangePicker>(p => p
            .Add(x => x.TimePicker, true)
            .Add(x => x.InitialStartTime, TimeSpan.FromHours(18))
            .Add(x => x.InitialEndTime, TimeSpan.FromHours(9)));

        cut.Find("input").Input("5/15/2024 - 5/15/2024");

        Assert.Equal((D(2024, 5, 15, 18), D(2024, 5, 15, 18)), (cut.Instance.StartDate, cut.Instance.EndDate));
    }

    [Fact]
    public void Clearing_the_input_resets_the_picker()
    {
        var resets = 0;
        var cut = RenderMay(p => p.Add(x => x.OnReset, () => resets++));

        cut.Find("input").Input("");

        Assert.Equal(1, resets);
        Assert.Null(cut.Instance.StartDate);
        Assert.Null(cut.Instance.EndDate);
    }

    [Fact]
    public void ResetOnClear_can_be_disabled()
    {
        var cut = RenderMay(p => p.Add(x => x.ResetOnClear, false));

        cut.Find("input").Input("");

        Assert.Equal(D(2024, 5, 10), cut.Instance.StartDate);
    }

    [Fact]
    public void CustomParseFunction_is_used()
    {
        DateRangePicker.DateParsingDelegate parse = (string value, out DateTimeOffset start, out DateTimeOffset end) =>
        {
            start = D(2024, 7, 1);
            end = D(2024, 7, 31);
            return (value == "july", value == "july");
        };
        var cut = RenderMay(p => p.Add(x => x.CustomParseFunction, parse));

        cut.Find("input").Input("july");

        Assert.Equal("7/1/2024 - 7/31/2024", cut.Instance.FormattedRange);
    }

    [Theory]
    [InlineData(false, null)]
    [InlineData(true, null)]
    [InlineData(false, 2)]
    public void MaxDate_does_not_make_the_range_of_a_custom_parser_empty(bool timePicker, int? maxHours)
    {
        DateRangePicker.DateParsingDelegate parse = (string value, out DateTimeOffset start, out DateTimeOffset end) =>
        {
            start = D(2024, 5, 10, 9);
            end = D(2024, 5, 12, 17);
            return (true, true);
        };
        var cut = Render<DateRangePicker>(p => p
            .Add(x => x.TimePicker, timePicker)
            .Add(x => x.MaxDate, D(2024, 5, 10))
            .Add(x => x.MaxSpan, maxHours.HasValue ? TimeSpan.FromHours(maxHours.Value) : null)
            .Add(x => x.CustomParseFunction, parse));

        cut.Find("input").Input("may");

        var expectedEnd = maxHours.HasValue ? D(2024, 5, 10, 9 + maxHours.Value) : D(2024, 5, 11).AddTicks(-1);
        Assert.Equal((D(2024, 5, 10, 9), expectedEnd), (cut.Instance.StartDate, cut.Instance.EndDate));
    }
}

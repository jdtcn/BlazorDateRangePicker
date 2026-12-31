using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace BlazorDateRangePicker.Tests;

public class CalendarTests : PickerTestBase
{
    [Fact]
    public void Two_consecutive_months_with_six_full_weeks_are_shown()
    {
        var cut = RenderMay();

        Assert.Equal((2024, 5), Shown(cut.Instance.LeftCalendar));
        Assert.Equal((2024, 6), Shown(cut.Instance.RightCalendar));
        Assert.Equal(42, cut.FindAll(".left tbody td").Count);
        Assert.Equal(31, cut.FindAll(".left tbody td:not(.ends)").Count);
        Assert.Equal(30, cut.FindAll(".right tbody td:not(.ends)").Count);
    }

    [Theory]
    [InlineData(DayOfWeek.Sunday, "Su", 28)]
    [InlineData(DayOfWeek.Monday, "Mo", 29)]
    [InlineData(DayOfWeek.Saturday, "Sa", 27)]
    public void FirstDayOfWeek_shifts_header_and_grid(DayOfWeek first, string header, int firstCell)
    {
        var cut = RenderMay(p => p
            .Add(x => x.FirstDayOfWeek, first)
            .Add(x => x.Culture, new CultureInfo("en-US")
            {
                DateTimeFormat = { ShortestDayNames = ["Su", "Mo", "Tu", "We", "Th", "Fr", "Sa"] }
            }));

        Assert.Equal(header, Texts(cut, ".left thead tr:last-child th")[0]);
        Assert.Equal(firstCell.ToString(), Texts(cut, ".left tbody td")[0]);
    }

    [Fact]
    public void FirstDayOfWeek_can_be_changed_after_render()
    {
        var cut = RenderMay(p => p.Add(x => x.FirstDayOfWeek, DayOfWeek.Sunday));

        cut.Render(p => p.Add(x => x.FirstDayOfWeek, DayOfWeek.Monday));

        Assert.Equal("29", Texts(cut, ".left tbody td")[0]);
    }

    [Fact]
    public void Culture_can_be_changed_after_render()
    {
        var cut = RenderMay(p => p.Add(x => x.Culture, CultureInfo.GetCultureInfo("de-DE")));

        cut.Render(p => p.Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US")));

        Assert.Equal("5/10/2024 - 5/20/2024", cut.Find("input").GetAttribute("value"));
        Assert.Equal((DayOfWeek.Sunday, false), (cut.Instance.FirstDayOfWeek, cut.Instance.TimePicker24Hour));
        Assert.Equal("28", Texts(cut, ".left tbody td")[0]);
    }

    [Fact]
    public void Culture_sets_day_names_month_names_format_and_first_day()
    {
        var culture = CultureInfo.GetCultureInfo("de-DE");
        var cut = RenderMay(p => p.Add(x => x.Culture, culture));

        Assert.Equal(DayOfWeek.Monday, cut.Instance.FirstDayOfWeek);
        Assert.Equal("10.05.2024 - 20.05.2024", cut.Find("input").GetAttribute("value"));
        Assert.Equal(culture.DateTimeFormat.GetShortestDayName(DayOfWeek.Monday),
            Texts(cut, ".left thead tr:last-child th")[0]);
        Assert.Equal("Mai", cut.Find(".left .monthselect option[selected]").TextContent.Trim());
    }

    [Fact]
    public void CustomDayNames_replace_culture_names()
    {
        List<string> names = ["1", "2", "3", "4", "5", "6", "7"];

        Assert.Equal(names, Texts(RenderMay(p => p.Add(x => x.CustomDayNames, names)), ".left thead tr:last-child th"));
    }

    [Fact]
    public void CustomDayNames_are_ignored_when_not_seven()
    {
        var cut = RenderMay(p => p.Add(x => x.CustomDayNames, ["1", "2"]));

        Assert.Equal(7, cut.FindAll(".left thead tr:last-child th").Count);
    }

    [Fact]
    public void Week_numbers_use_culture_rules()
    {
        // 1 January 2023 is a Sunday. In en-US it is in week 1, but in ISO it is in week 52 of 2022.
        var cut = Render<DateRangePicker>(p => p
            .Add(x => x.StartDate, D(2023, 1, 10))
            .Add(x => x.EndDate, D(2023, 1, 10))
            .Add(x => x.ShowWeekNumbers, true)
            .Add(x => x.WeekAbbreviation, "Wk"));

        Assert.Equal("Wk", cut.Find(".left th.week").TextContent);
        Assert.Equal(["53", "1", "2", "3", "4", "5"], Texts(cut, ".left td.week"));
    }

    [Fact]
    public void ISO_week_numbers()
    {
        var cut = Render<DateRangePicker>(p => p
            .Add(x => x.StartDate, D(2023, 1, 10))
            .Add(x => x.EndDate, D(2023, 1, 10))
            .Add(x => x.FirstDayOfWeek, DayOfWeek.Monday)
            .Add(x => x.ShowISOWeekNumbers, true));

        Assert.Equal(["52", "1", "2", "3", "4", "5"], Texts(cut, ".left td.week"));
    }

    [Fact]
    public void ISO_week_is_the_one_with_most_of_the_days_when_the_week_starts_on_Sunday()
    {
        // In the row with 5-11 May, Sunday is in week 18. The other days are in week 19.
        var cut = RenderMay(p => p.Add(x => x.ShowISOWeekNumbers, true));

        Assert.Equal(["18", "19", "20", "21", "22", "23"], Texts(cut, ".left td.week"));
    }

    [Fact]
    public void ISO_week_of_the_last_days_of_December()
    {
        // 30 December 2024 is the Monday of week 1 of 2025.
        var cut = Render<DateRangePicker>(p => p
            .Add(x => x.StartDate, D(2024, 12, 10))
            .Add(x => x.EndDate, D(2024, 12, 10))
            .Add(x => x.FirstDayOfWeek, DayOfWeek.Monday)
            .Add(x => x.ShowISOWeekNumbers, true));

        Assert.Equal(["48", "49", "50", "51", "52", "1"], Texts(cut, ".left td.week"));
    }

    [Fact]
    public void Week_numbers_are_hidden_by_default() => Assert.Empty(RenderMay().FindAll(".week"));

    [Fact]
    public void Today_and_weekends_are_marked()
    {
        var cut = Render<DateRangePicker>();

        Assert.Contains("today", Day(cut, DateTime.Today.Day).ClassList);
        Assert.Contains("weekend", Day(RenderMay(), 11).ClassList);
        Assert.DoesNotContain("weekend", Day(RenderMay(), 13).ClassList);
    }

    [Fact]
    public void Independent_calendars_are_navigated_separately()
    {
        var cut = RenderMay();

        cut.Find(".left th.prev").Click();
        Assert.Equal((2024, 4), Shown(cut.Instance.LeftCalendar));
        Assert.Equal((2024, 6), Shown(cut.Instance.RightCalendar));

        cut.Find(".right th.next").Click();
        cut.Find(".left th.next").Click();
        Assert.Equal((2024, 5), Shown(cut.Instance.LeftCalendar));
        Assert.Equal((2024, 7), Shown(cut.Instance.RightCalendar));
    }

    [Fact]
    public void LinkedCalendars_move_together()
    {
        var cut = RenderMay(p => p.Add(x => x.LinkedCalendars, true));

        Assert.Empty(cut.FindAll(".left th.next"));
        Assert.Empty(cut.FindAll(".right th.prev"));

        cut.Find(".right th.next").Click();
        Assert.Equal((2024, 6), Shown(cut.Instance.LeftCalendar));
        Assert.Equal((2024, 7), Shown(cut.Instance.RightCalendar));

        cut.Find(".left th.prev").Click();
        Assert.Equal((2024, 5), Shown(cut.Instance.LeftCalendar));
        Assert.Equal((2024, 6), Shown(cut.Instance.RightCalendar));
    }

    [Fact]
    public void Dropdowns_jump_to_month_and_year()
    {
        var cut = RenderMay();

        cut.Find(".left .monthselect").Change("2");
        cut.Find(".left .yearselect").Change("2020");

        Assert.Equal((2020, 2), Shown(cut.Instance.LeftCalendar));
        Assert.Equal(29, cut.FindAll(".left tbody td:not(.ends)").Count);
    }

    [Fact]
    public void Dropdowns_can_be_hidden()
    {
        var cut = RenderMay(p => p.Add(x => x.ShowDropdowns, false));

        Assert.Empty(cut.FindAll("select"));
        Assert.Contains("May", cut.Find(".left th.month").TextContent);
        Assert.Contains("2024", cut.Find(".left th.month").TextContent);
    }

    [Fact]
    public void Min_and_max_date_limit_navigation_and_dropdowns()
    {
        var cut = RenderMay(p => p
            .Add(x => x.MinDate, D(2024, 5, 5))
            .Add(x => x.MaxDate, D(2024, 6, 15)));

        Assert.Empty(cut.FindAll(".left th.prev"));
        Assert.Empty(cut.FindAll(".right th.next"));
        Assert.Equal(["2024"], Texts(cut, ".left .yearselect option"));
        Assert.Equal(["5", "6"], cut.FindAll(".left .monthselect option:not([disabled])").Select(o => o.GetAttribute("value")));
    }

    [Fact]
    public void Arrows_do_not_lead_to_fully_disabled_months()
    {
        var cut = RenderMay(p => p
            .Add(x => x.ShowOnlyOneCalendar, true)
            .Add(x => x.MinDate, D(2024, 5, 1))
            .Add(x => x.MaxDate, D(2024, 5, 31, 23, 59, 59)));

        Assert.Empty(cut.FindAll(".left th.prev"));
        Assert.Empty(cut.FindAll(".left th.next"));
    }

    [Theory]
    [InlineData(2020, 2021, 2021)]
    [InlineData(2200, 2201, 2200)]
    public void Empty_picker_shows_the_nearest_available_month(int minYear, int maxYear, int expectedYear)
    {
        var cut = Render<DateRangePicker>(p => p
            .Add(x => x.MinDate, D(minYear, 5, 5))
            .Add(x => x.MaxDate, D(maxYear, 5, 25)));

        Assert.Equal((expectedYear, 5), Shown(cut.Instance.LeftCalendar));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(9999, 12)]
    public void Linked_calendars_stop_at_the_supported_dates(int year, int month)
    {
        var cut = Render<DateRangePicker>(p => p
            .Add(x => x.LinkedCalendars, true)
            .Add(x => x.StartDate, D(year, month, 15))
            .Add(x => x.EndDate, D(year, month, 16)));

        Assert.Equal((year, month), Shown(cut.Instance.LeftCalendar));
    }

    [Theory]
    [InlineData(1900)]
    [InlineData(1950)]
    [InlineData(2200)]
    public void Dropdowns_show_years_outside_the_default_list(int year)
    {
        var cut = Render<DateRangePicker>(p => p
            .Add(x => x.StartDate, D(year, 1, 10))
            .Add(x => x.EndDate, D(year, 1, 12)));

        Assert.Equal(year.ToString(), cut.Find(".left .yearselect option[selected]").GetAttribute("value"));
        Assert.Equal(12, cut.FindAll(".left .monthselect option:not([disabled])").Count);
    }

    [Fact]
    public void Calendar_is_complete_while_an_asynchronous_day_function_is_running()
    {
        var answer = new TaskCompletionSource<bool>();

        var cut = RenderMay(p => p
            .Add(x => x.ShowISOWeekNumbers, true)
            .Add(x => x.DaysEnabledFunctionAsync, _ => answer.Task));

        Assert.Equal(84, cut.FindAll("tbody td:not(.week)").Count);
        Assert.Empty(cut.FindAll("td.available"));

        answer.SetResult(true);
        cut.WaitForAssertion(() => Assert.Equal(84, cut.FindAll("td.available").Count));
    }

    [Fact]
    public async Task Slow_calculation_of_a_previous_month_does_not_touch_the_calendar()
    {
        var march = new TaskCompletionSource();
        var slow = false;
        var cut = RenderMay(p => p.Add(x => x.DaysEnabledFunctionAsync, async d =>
        {
            if (slow && d.Month == 3) await march.Task;
            return true;
        }));
        slow = true;

        cut.Find(".left .monthselect").Change("3");
        cut.Find(".left .monthselect").Change("6");
        await cut.InvokeAsync(() => march.SetResult());

        cut.WaitForAssertion(() => Assert.Equal(84, cut.FindAll("td.available").Count));
        Assert.Equal((2024, 6), Shown(cut.Instance.LeftCalendar));
        Assert.All(cut.Instance.LeftCalendar.Calendar, row => Assert.Equal(DayOfWeek.Sunday, row[0].Day.DayOfWeek));
    }

    [Fact]
    public async Task Old_calculation_does_not_change_the_cells_and_stops()
    {
        var old = new TaskCompletionSource<bool>();
        var cut = RenderMay(p => p.Add(x => x.DaysEnabledFunctionAsync, _ => old.Task));
        var days = new List<DateTimeOffset>();
        Func<DateTimeOffset, Task<bool>> enabled = d => { days.Add(d); return Task.FromResult(true); };
        cut.Render(p => p.Add(x => x.DaysEnabledFunctionAsync, enabled));
        days.Clear();

        // The old calculation waits for the first cell. Its result is out of date.
        await cut.InvokeAsync(() => old.SetResult(false));

        // The old calculations of the left calendar stop. After this, they can continue with the right calendar.
        // Only the left calendar shows the first half of May.
        await cut.InvokeAsync(() => Assert.DoesNotContain(days, d => d.Month == 5 && d.Day < 15));
        Assert.All(cut.Instance.LeftCalendar.Calendar.SelectMany(row => row), item => Assert.False(item.Disabled));
    }

    [Fact]
    public async Task New_dates_are_disabled_until_the_day_function_returns()
    {
        var answer = Task.FromResult(true);
        var cut = RenderMay(p => p.Add(x => x.DaysEnabledFunctionAsync, _ => answer));
        var slow = new TaskCompletionSource<bool>();
        answer = slow.Task;

        var changing = cut.InvokeAsync(() => cut.Instance.LeftCalendar.ChangeMonth(D(2024, 9, 1)));

        Assert.All(cut.Instance.LeftCalendar.Calendar.SelectMany(row => row), item => Assert.True(item.Disabled));
        slow.SetResult(true);
        await changing;
        Assert.All(cut.Instance.LeftCalendar.Calendar.SelectMany(row => row), item => Assert.False(item.Disabled));
    }

    [Fact]
    public void Year_dropdown_clamps_month_to_the_allowed_period()
    {
        var cut = RenderMay(p => p
            .Add(x => x.MinDate, D(2022, 8, 5))
            .Add(x => x.MaxDate, D(2025, 2, 15)));

        cut.Find(".left .yearselect").Change("2025");
        Assert.Equal((2025, 2), Shown(cut.Instance.LeftCalendar));

        cut.Find(".left .yearselect").Change("2022");
        Assert.Equal((2022, 8), Shown(cut.Instance.LeftCalendar));
    }

    [Fact]
    public async Task First_and_last_supported_months_do_not_overflow()
    {
        var cut = RenderMay();

        await cut.InvokeAsync(() => cut.Instance.LeftCalendar.ChangeMonth(new DateTimeOffset(1, 1, 1, 12, 0, 0, TimeSpan.Zero)));
        await cut.InvokeAsync(() => cut.Instance.RightCalendar.ChangeMonth(new DateTimeOffset(9999, 12, 1, 12, 0, 0, TimeSpan.Zero)));

        Assert.Contains(cut.Instance.LeftCalendar.Calendar.SelectMany(r => r), d => d.OutOfRange);
        Assert.Contains(cut.Instance.RightCalendar.Calendar.SelectMany(r => r), d => d.OutOfRange);
    }

    [Fact]
    public void Month_change_events_are_raised()
    {
        var sync = 0;
        var async = 0;
        var cut = RenderMay(p => p
            .Add(x => x.OnMonthChanged, () => sync++)
            .Add(x => x.OnMonthChangedAsync, (CancellationToken _) => async++));
        (sync, async) = (0, 0);

        cut.Find(".left th.prev").Click();

        Assert.Equal((1, 1), (sync, async));
    }

    [Fact]
    public void Loading_state_lasts_until_the_latest_month_handler_completes()
    {
        var calls = new List<(CancellationToken Token, TaskCompletionSource Done)>();
        var cut = RenderMay(p => p.Add(x => x.OnMonthChangedAsync, (CancellationToken ct) =>
        {
            calls.Add((ct, new TaskCompletionSource()));
            return calls[^1].Done.Task;
        }));
        cut.InvokeAsync(() => calls[0].Done.SetResult());
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(".daterangepicker.loading")));

        _ = cut.Find(".left th.prev").ClickAsync();
        _ = cut.Find(".left th.prev").ClickAsync();

        Assert.True(calls[1].Token.IsCancellationRequested);
        Assert.False(calls[2].Token.IsCancellationRequested);
        Assert.Single(cut.FindAll(".daterangepicker.loading"));

        cut.InvokeAsync(() => calls[1].Done.SetResult());
        Assert.Single(cut.FindAll(".daterangepicker.loading"));

        cut.InvokeAsync(() => calls[2].Done.SetResult());
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(".daterangepicker.loading")));
    }

    [Fact]
    public void Linked_calendars_start_on_consecutive_months()
    {
        var cut = Render<DateRangePicker>(p => p
            .Add(x => x.LinkedCalendars, true)
            .Add(x => x.StartDate, D(2024, 5, 10))
            .Add(x => x.EndDate, D(2024, 9, 1)));

        Assert.Equal(((2024, 5), (2024, 6)), (Shown(cut.Instance.LeftCalendar), Shown(cut.Instance.RightCalendar)));
    }

    [Fact]
    public void First_render_shows_the_selected_month_and_raises_one_event()
    {
        var months = new List<(int, int)>();
        var events = 0;

        RenderMay(p => p
            .Add(x => x.OnMonthChanged, () => events++)
            .Add(x => x.ButtonsTemplate, picker =>
            {
                months.Add(Shown(picker.LeftCalendar));
                return "<i></i>";
            }));

        Assert.Equal((2024, 5), months[0]);
        Assert.Equal(1, events);
    }

    [Fact]
    public void Cells_are_disabled_while_loading()
    {
        var loading = Task.CompletedTask;
        var cut = RenderMay(p => p.Add(x => x.OnMonthChangedAsync, (CancellationToken _) => loading));
        var done = new TaskCompletionSource();
        loading = done.Task;

        _ = cut.Find(".left th.prev").ClickAsync();
        Assert.Equal(84, cut.FindAll("tbody td.disabled").Count);

        cut.InvokeAsync(() => done.SetResult());
        cut.WaitForAssertion(() => Assert.Equal(84, cut.FindAll("tbody td.available").Count));
    }

    [Fact]
    public async Task Loading_ends_when_the_handler_throws()
    {
        var fail = false;
        var cut = RenderMay(p => p.Add(x => x.OnMonthChangedAsync,
            (CancellationToken _) => fail ? throw new InvalidOperationException("handler") : Task.CompletedTask));
        fail = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => cut.Find(".left th.prev").ClickAsync());

        Assert.Empty(cut.FindAll(".daterangepicker.loading"));
    }

    [Fact]
    public async Task Loading_ends_when_the_handler_is_canceled()
    {
        var cancel = false;
        var cut = RenderMay(p => p.Add(x => x.OnMonthChangedAsync,
            (CancellationToken _) => cancel ? Task.FromCanceled(new CancellationToken(true)) : Task.CompletedTask));
        cancel = true;

        try { await cut.Find(".left th.prev").ClickAsync(); }
        catch (OperationCanceledException) { }

        Assert.Empty(cut.FindAll(".daterangepicker.loading"));
    }

    [Fact]
    public void Days_are_recalculated_after_the_month_handler()
    {
        // This handler has no component. Thus, only the picker can update the calendar.
        var enabled = false;
        var picker = RenderMay(p => p
            .Add(x => x.DaysEnabledFunction, _ => enabled)
            .Add(x => x.OnMonthChangedAsync, new EventCallback<CancellationToken>(null, (CancellationToken _) => { enabled = true; })));

        Assert.Equal(84, picker.FindAll("tbody td.available").Count);
    }

    [Fact]
    public async Task Older_month_change_does_not_cancel_the_latest_one()
    {
        var march = new TaskCompletionSource();
        var slow = false;
        var loads = new List<(int Month, CancellationToken Token)>();
        var cut = RenderMay(p => p.Add(x => x.LinkedCalendars, true));
        cut.Render(p => p
            .Add(x => x.DaysEnabledFunctionAsync, async d =>
            {
                if (slow && d.Month == 3) await march.Task;
                return true;
            })
            .Add(x => x.OnMonthChangedAsync, (CancellationToken token) => loads.Add((cut.Instance.LeftCalendar.Month.Month, token))));
        slow = true;

        cut.Find(".left .monthselect").Change("3");
        cut.Find(".left .monthselect").Change("6");
        await cut.InvokeAsync(() => march.SetResult());

        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(".daterangepicker.loading")));
        var load = Assert.Single(loads);
        Assert.Equal((6, false), (load.Month, load.Token.IsCancellationRequested));
        Assert.Equal(((2024, 6), (2024, 7)), (Shown(cut.Instance.LeftCalendar), Shown(cut.Instance.RightCalendar)));
    }

    // The function can be slow, and the user cannot select a day before it completes.
    [Theory]
    [InlineData(false, 42)]
    [InlineData(true, 84)]
    public void Month_change_calls_the_day_function_only_for_the_changed_calendars(bool linked, int expected)
    {
        var calls = 0;
        var cut = RenderMay(p => p
            .Add(x => x.LinkedCalendars, linked)
            .Add(x => x.DaysEnabledFunctionAsync, _ => { calls++; return Task.FromResult(true); }));
        calls = 0;

        cut.Find(".left th.prev").Click();

        Assert.Equal(expected, calls);
        Assert.Equal(84, cut.FindAll("tbody td.available").Count);
    }

    [Theory]
    [InlineData("next", 1, 0, 10, 6)]
    [InlineData("prev", 1, 0, 10, 4)]
    [InlineData("next", 31, 23, -10, 6)]
    [InlineData("prev", 31, 23, -10, 4)]
    public async Task Month_arrows_do_not_depend_on_the_UTC_offset(string arrow, int day, int hour, int offset, int expected)
    {
        var cut = RenderMay();
        var month = new DateTimeOffset(2024, 5, day, hour, 0, 0, TimeSpan.FromHours(offset));
        await cut.InvokeAsync(() => cut.Instance.LeftCalendar.ChangeMonth(month));
        cut.Render();

        cut.Find($".left th.{arrow}").Click();

        Assert.Equal((2024, expected), Shown(cut.Instance.LeftCalendar));
    }
}

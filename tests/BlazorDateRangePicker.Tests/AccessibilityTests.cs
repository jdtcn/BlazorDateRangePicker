using System.Globalization;
using Microsoft.JSInterop;

namespace BlazorDateRangePicker.Tests;

/// <summary>Tests for ARIA roles, names and states. The script processes the keys, and the E2E tests include them.</summary>
public class AccessibilityTests : PickerTestBase
{
    [Fact]
    public void Selected_days_and_the_tab_stop_are_marked()
    {
        var cut = RenderMay();

        Assert.Equal(11, cut.FindAll(".left [aria-selected=true]").Count);
        Assert.Equal("2024-05-10", Assert.Single(cut.FindAll(".left [tabindex='0'][data-date]")).GetAttribute("data-date"));
        Assert.Single(cut.FindAll(".right [tabindex='0'][data-date]"));
        Assert.Equal("Friday, May 10, 2024", Day(cut, 10).GetAttribute("aria-label"));
        Assert.Equal("true", cut.Find(".left tbody").GetAttribute("aria-multiselectable"));
    }

    // The default calendar of a culture depends on the operating system. Thus, the tests set the calendar.
    private static CultureInfo CultureWithCalendar(string name)
    {
        var culture = new CultureInfo(name);
        culture.DateTimeFormat.Calendar = name switch
        {
            "ar-SA" => new UmAlQuraCalendar(),
            "fa-IR" => new PersianCalendar(),
            _ => new ThaiBuddhistCalendar()
        };
        return culture;
    }

    [Theory]
    [InlineData("ar-SA")]
    [InlineData("fa-IR")]
    [InlineData("th-TH")]
    public void Labels_of_the_days_are_Gregorian_dates(string name)
    {
        var culture = CultureWithCalendar(name);

        var cut = RenderMay(p => p.Add(x => x.Culture, culture).Add(x => x.DateFormat, "yyyy"));

        var label = Day(cut, 10).GetAttribute("aria-label");
        Assert.Contains("10", label);
        Assert.Contains(culture.DateTimeFormat.GetMonthName(5), label);
        Assert.EndsWith("2024", label);
    }

    [Fact]
    public async Task Labels_do_not_fail_for_days_that_the_calendar_of_the_culture_does_not_support()
    {
        var cut = Render<DateRangePicker>(p => p.Add(x => x.Culture, CultureWithCalendar("ar-SA")));

        await cut.InvokeAsync(() => cut.Instance.LeftCalendar.ChangeMonth(D(1890, 5, 1)));
        cut.Render();

        Assert.EndsWith("1890", Day(cut, 10).GetAttribute("aria-label"));
    }

    [Fact]
    public void Unavailable_days_are_marked()
    {
        var cut = RenderMay(p => p.Add(x => x.MinDate, D(2024, 5, 5)));

        Assert.Equal("true", Day(cut, 4).GetAttribute("aria-disabled"));
        Assert.False(Day(cut, 5).HasAttribute("aria-disabled"));
    }

    [Fact]
    public void Content_of_the_day_template_is_not_replaced_by_a_label()
    {
        var cut = RenderMay(p => p.Add(x => x.DayTemplate, item => $"<u>D{item.Day.Day}</u>"));

        Assert.Empty(cut.FindAll("td[aria-label]"));
    }

    [Fact]
    public void Arrows_are_buttons_only_when_they_work()
    {
        var cut = RenderMay(p => p.Add(x => x.MinDate, D(2024, 5, 5)));

        Assert.Equal("June 2024", cut.Find(".left th.next").GetAttribute("aria-label"));
        var arrows = cut.FindAll(".left thead tr:first-child th:not(.month)");
        Assert.Equal([null, "button"], arrows.Select(x => x.GetAttribute("role")));
        Assert.Equal(["-1", "0"], arrows.Select(x => x.GetAttribute("tabindex")));
    }

    [Fact]
    public void Select_boxes_have_names_that_can_be_translated()
    {
        var cut = RenderMay(p => p
            .Add(x => x.TimePicker, true).Add(x => x.TimePickerSeconds, true).Add(x => x.TimePicker24Hour, false)
            .Add(x => x.MonthLabel, "Monat"));

        Assert.Equal(["Monat", "Year", "Hour", "Minute", "Second", "AM/PM"],
            cut.FindAll(".left select").Select(x => x.GetAttribute("aria-label")));
    }

    [Fact]
    public void Attributes_of_the_input_can_be_replaced()
    {
        var cut = RenderMay(p => p.AddUnmatched("aria-haspopup", "grid"));

        Assert.Equal("grid", cut.Find("input").GetAttribute("aria-haspopup"));
        Assert.Equal(cut.Instance.ContainerId, cut.Find("input").GetAttribute("aria-controls"));
    }

    [Fact]
    public void Inline_picker_works_when_the_script_cannot_be_loaded()
    {
        JSInterop.SetupModule(_ => true).SetupVoid("addKeyboard", _ => true).SetException(new JSException("Failed to fetch"));

        var cut = RenderMay(p => p.Add(x => x.Inline, true));
        ClickDay(cut, 12);

        Assert.Equal(12, cut.Instance.TStartDate?.Day);
        Assert.Equal("group", cut.Find(".daterangepicker").GetAttribute("role"));
    }
}

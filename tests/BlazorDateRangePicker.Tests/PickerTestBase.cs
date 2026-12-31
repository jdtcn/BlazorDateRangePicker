using System.Globalization;

namespace BlazorDateRangePicker.Tests;

/// <summary>
/// The common setup of the tests. Most tests show May 2024 in the left calendar and June 2024 in the right calendar.
/// </summary>
public abstract class PickerTestBase : BunitContext
{
    protected BunitJSModuleInterop Module { get; }

    protected PickerTestBase()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        JSInterop.Mode = JSRuntimeMode.Loose;
        Module = JSInterop.SetupModule();
        Module.Mode = JSRuntimeMode.Loose;
    }

    protected static DateTimeOffset D(int year, int month, int day, int hour = 0, int minute = 0, int second = 0) =>
        new(new DateTime(year, month, day, hour, minute, second));

    /// <summary>Renders a picker with the range 10-20 May 2024.</summary>
    protected IRenderedComponent<DateRangePicker> RenderMay(
        Action<ComponentParameterCollectionBuilder<DateRangePicker>> configure = null) =>
        Render<DateRangePicker>(p =>
        {
            p.Add(x => x.StartDate, D(2024, 5, 10));
            p.Add(x => x.EndDate, D(2024, 5, 20));
            configure?.Invoke(p);
        });

    protected static Task Open(IRenderedComponent<DateRangePicker> cut) => cut.InvokeAsync(() => cut.Instance.Open());

    protected static bool IsOpen(IRenderedComponent<DateRangePicker> cut) =>
        cut.FindAll(".daterangepicker-visibility-visible").Count == 1;

    /// <summary>Finds a day cell of the month that the calendar shows. Ignores the days of the adjacent months.</summary>
    protected static IElement Day(IRenderedComponent<DateRangePicker> cut, int day, string side = "left") =>
        cut.FindAll($".drp-calendar.{side} tbody td:not(.week):not(.ends)")
            .First(td => td.TextContent.Trim() == day.ToString(CultureInfo.InvariantCulture));

    protected static void ClickDay(IRenderedComponent<DateRangePicker> cut, int day, string side = "left") =>
        Day(cut, day, side).Click();

    protected static void Apply(IRenderedComponent<DateRangePicker> cut) => cut.Find(".applyBtn").Click();

    protected static (int Year, int Month) Shown(CalendarType calendar) => (calendar.Month.Year, calendar.Month.Month);

    protected static string[] Texts(IRenderedComponent<DateRangePicker> cut, string selector) =>
        cut.FindAll(selector).Select(e => e.TextContent.Trim()).ToArray();
}

using System.Reflection;

namespace BlazorDateRangePicker.Tests;

/// <summary>All tests of the process share the local time zone. Thus, these tests must not run at the same time as other tests.</summary>
[CollectionDefinition(nameof(TimeZoneTests), DisableParallelization = true)]
public class TimeZoneCollection;

[Collection(nameof(TimeZoneTests))]
public class TimeZoneTests : PickerTestBase
{
    public static TheoryData<int> Offsets => [-10, 0, 3, 13, 14];

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        TimeZoneInfo.ClearCachedData();
    }

    // .NET has no public API to replace the local time zone. On Windows, you can change it only for the full system.
    private static void SetLocalOffset(int hours)
    {
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        var zone = TimeZoneInfo.CreateCustomTimeZone($"Test {hours}", TimeSpan.FromHours(hours), null, null);
        var cache = typeof(TimeZoneInfo).GetField("s_cachedData", flags).GetValue(null);
        cache.GetType().GetField("_localTimeZone", flags).SetValue(cache, zone);
        Assert.Equal(TimeSpan.FromHours(hours), D(2024, 5, 1).Offset);
    }

    private static int[] Days(IRenderedComponent<DateRangePicker> cut, string className) =>
        cut.FindAll($".left tbody td.{className}:not(.ends)").Select(td => int.Parse(td.TextContent)).ToArray();

    [Theory]
    [MemberData(nameof(Offsets))]
    public void Range_is_highlighted_from_its_first_to_its_last_day(int offset)
    {
        SetLocalOffset(offset);

        Assert.Equal(Enumerable.Range(10, 11), Days(RenderMay(), "in-range"));
    }

    [Theory]
    [MemberData(nameof(Offsets))]
    public void First_and_last_supported_dates_can_be_passed(int offset)
    {
        SetLocalOffset(offset);

        var picker = Render<DateRangePicker>(p => p
            .Add(x => x.StartDate, DateTimeOffset.MinValue)
            .Add(x => x.EndDate, DateTimeOffset.MaxValue)).Instance;

        Assert.Equal((DateTime.MinValue, DateTime.MaxValue), (picker.TStartDate?.DateTime, picker.TEndDate?.DateTime));
    }

    [Theory]
    [MemberData(nameof(Offsets))]
    public async Task First_and_last_supported_days_can_be_clicked(int offset)
    {
        SetLocalOffset(offset);
        var cut = Render<DateRangePicker>();

        foreach (var day in new[] { DateTime.MinValue.Date, DateTime.MaxValue.Date })
        {
            var cell = new DateTimeOffset(day.AddHours(12), TimeSpan.Zero);
            await cut.InvokeAsync(() => cut.Instance.ClickDate(cell));
            await cut.InvokeAsync(() => cut.Instance.ClickDate(cell));

            Assert.Equal((day, day), (cut.Instance.TStartDate?.Date, cut.Instance.TEndDate?.Date));
        }
    }

    [Theory]
    [MemberData(nameof(Offsets))]
    public void Typed_time_is_local(int offset)
    {
        SetLocalOffset(offset);
        var cut = RenderMay(p => p.Add(x => x.TimePicker, true).Add(x => x.DateFormat, "MM/dd/yyyy HH:mm"));

        cut.Find("input").Input("05/12/2024 10:00 - 05/14/2024 18:30");

        Assert.Equal((D(2024, 5, 12, 10), D(2024, 5, 14, 18, 30)), (cut.Instance.StartDate, cut.Instance.EndDate));
    }

    [Theory]
    [MemberData(nameof(Offsets))]
    public void First_supported_day_can_be_typed(int offset)
    {
        SetLocalOffset(offset);
        var cut = RenderMay();

        cut.Find("input").Input("1/1/0001 - 5/1/2024");

        Assert.Equal(DateTime.MinValue, cut.Instance.StartDate?.DateTime);
    }

    [Theory]
    [MemberData(nameof(Offsets))]
    public void Offset_in_the_format_is_kept(int offset)
    {
        SetLocalOffset(offset);
        var cut = RenderMay(p => p.Add(x => x.SingleDatePicker, true).Add(x => x.DateFormat, "MM/dd/yyyy HH:mm zzz"));

        cut.Find("input").Input("05/12/2024 10:00 +05:00");

        Assert.Equal(TimeSpan.FromHours(5), cut.Instance.StartDate?.Offset);
    }

    [Theory]
    [MemberData(nameof(Offsets))]
    public void Span_limits_do_not_depend_on_the_offset(int offset)
    {
        SetLocalOffset(offset);
        var cut = RenderMay(p => p
            .Add(x => x.MinSpan, TimeSpan.FromDays(3))
            .Add(x => x.MaxSpan, TimeSpan.FromDays(7)));

        ClickDay(cut, 10);

        Assert.Equal([13, 14, 15, 16], Days(cut, "available").Where(d => d >= 10));
    }

    [Theory]
    [MemberData(nameof(Offsets))]
    public void Arrows_do_not_depend_on_the_offset(int offset)
    {
        SetLocalOffset(offset);
        var cut = RenderMay(p => p
            .Add(x => x.ShowOnlyOneCalendar, true)
            .Add(x => x.MinDate, D(2024, 5, 1))
            .Add(x => x.MaxDate, D(2024, 5, 31, 23, 59, 59)));

        Assert.Empty(cut.FindAll(".left th.prev"));
        Assert.Empty(cut.FindAll(".left th.next"));
    }
}

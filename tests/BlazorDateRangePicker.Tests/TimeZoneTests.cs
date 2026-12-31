using System.Reflection;

namespace BlazorDateRangePicker.Tests;

/// <summary>The local time zone belongs to the whole process, no other test may run at the same time.</summary>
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

    // .NET has no public way to replace the local zone, on Windows it can only be changed for the whole system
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

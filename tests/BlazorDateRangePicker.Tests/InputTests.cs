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
}

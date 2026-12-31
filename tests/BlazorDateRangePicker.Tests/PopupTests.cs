namespace BlazorDateRangePicker.Tests;

public class PopupTests : PickerTestBase
{
    [Fact]
    public async Task Focus_opens_the_popup_and_events_are_raised()
    {
        var log = new List<string>();
        var cut = RenderMay(p => p
            .Add(x => x.OnOpened, () => log.Add("opened"))
            .Add(x => x.OnClosed, () => log.Add("closed")));
        Assert.False(IsOpen(cut));

        await cut.Find("input").FocusInAsync(new());
        Assert.True(IsOpen(cut));
        await cut.InvokeAsync(() => cut.Instance.Close());

        Assert.False(IsOpen(cut));
        Assert.Equal(["opened", "closed"], log);
    }

    [Fact]
    public async Task Open_is_ignored_when_already_open()
    {
        var opened = 0;
        var cut = RenderMay(p => p.Add(x => x.OnOpened, () => opened++));

        await Open(cut);
        await Open(cut);

        Assert.Equal(1, opened);
    }

    [Fact]
    public async Task Toggle_switches_visibility()
    {
        var picker = RenderMay();

        await picker.InvokeAsync(() => picker.Instance.Toggle());
        Assert.True(picker.Instance.Visible);
        await picker.InvokeAsync(() => picker.Instance.Toggle());
        Assert.False(picker.Instance.Visible);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task Outside_click_respects_CloseOnOutsideClick(bool enabled, bool staysOpen)
    {
        var cancels = new List<bool>();
        var cut = RenderMay(p => p
            .Add(x => x.CloseOnOutsideClick, enabled)
            .Add(x => x.OnCancel, v => cancels.Add(v)));
        await Open(cut);

        await cut.InvokeAsync(() => cut.Instance.InvokeClickOutside());

        Assert.Equal(staysOpen, IsOpen(cut));
        Assert.Equal(enabled ? [false] : [], cancels);
    }

    [Theory]
    [InlineData(SideType.Left, DropsType.Down, "opensleft")]
    [InlineData(SideType.Center, DropsType.Up, "openscenter")]
    [InlineData(SideType.Right, DropsType.Up, "opensright")]
    public async Task Position_is_passed_to_the_script_and_css(SideType opens, DropsType drops, string css)
    {
        var cut = RenderMay(p => p.Add(x => x.Id, "anchor").Add(x => x.Opens, opens).Add(x => x.Drops, drops));

        await Open(cut);

        var call = Assert.Single(Module.Invocations["getPickerPosition"]);
        Assert.Equal([cut.Instance.ContainerId, "anchor", drops.ToString().ToLowerInvariant(), opens.ToString().ToLowerInvariant()], call.Arguments);
        Assert.Contains(css, cut.Find(".daterangepicker").ClassList);
        Assert.Equal(drops == DropsType.Up, cut.Find(".daterangepicker").ClassList.Contains("drop-up"));
    }

    [Fact]
    public async Task Without_prerender_markup_appears_on_first_open()
    {
        var cut = RenderMay(p => p.Add(x => x.Prerender, false));
        Assert.Empty(cut.FindAll(".daterangepicker"));

        await Open(cut);

        Assert.True(IsOpen(cut));
        Assert.Equal((2024, 5), Shown(cut.Instance.LeftCalendar));
    }

    [Fact]
    public void Inline_picker_is_always_visible_and_has_no_input()
    {
        var cut = RenderMay(p => p.Add(x => x.Inline, true));

        Assert.True(IsOpen(cut));
        Assert.Empty(cut.FindAll("input"));
        Assert.Contains("inline", cut.Find(".daterangepicker").ClassList);
    }

    [Fact]
    public void Inline_picker_ignores_disabled_prerender()
    {
        var cut = RenderMay(p => p.Add(x => x.Inline, true).Add(x => x.Prerender, false));

        Assert.Single(cut.FindAll(".daterangepicker"));
    }

    [Fact]
    public async Task Removed_picker_releases_its_dotnet_reference()
    {
        var cut = RenderMay(p => p.Add(x => x.Id, "anchor"));
        await Open(cut);
        var call = Assert.Single(Module.Invocations["addClickOutsideEvent"]);
        Assert.Equal([cut.Instance.ContainerId, "anchor"], call.Arguments.Take(2));
        var reference = Assert.IsType<Microsoft.JSInterop.DotNetObjectReference<DateRangePicker>>(call.Arguments[2]);
        Assert.Same(cut.Instance, reference.Value);

        await DisposeComponentsAsync();

        Assert.Throws<ObjectDisposedException>(() => reference.Value);
    }

    [Theory]
    [InlineData(true, 5)]
    [InlineData(false, 3)]
    public async Task AutoAdjustCalendars_returns_to_the_selected_month(bool adjust, int month)
    {
        var cut = RenderMay(p => p.Add(x => x.AutoAdjustCalendars, adjust));
        cut.Find(".left .monthselect").Change("3");

        await Open(cut);

        Assert.Equal((2024, month), Shown(cut.Instance.LeftCalendar));
    }

    [Fact]
    public async Task PickerTemplate_replaces_the_input()
    {
        var cut = RenderMay(p => p.Add(x => x.PickerTemplate, picker => $"<b id=\"{picker.Id}\">{picker.FormattedRange}</b>"));

        Assert.Empty(cut.FindAll("input"));
        cut.Find("b").MarkupMatches($"<b id=\"{cut.Instance.Id}\">5/10/2024 - 5/20/2024</b>");
        await Open(cut);
        Assert.True(IsOpen(cut));
    }

    [Fact]
    public void ButtonsTemplate_replaces_the_buttons()
    {
        var cut = RenderMay(p => p.Add(x => x.ButtonsTemplate, picker => $"<i>{picker.TStartDate:yyyy-MM-dd}</i>"));

        Assert.Empty(cut.FindAll(".applyBtn, .cancelBtn"));
        Assert.Equal("2024-05-10", cut.Find(".drp-buttons i").TextContent);
    }

    [Fact]
    public void DayTemplate_replaces_the_cell_content()
    {
        var cut = RenderMay(p => p.Add(x => x.DayTemplate, item => $"<u>D{item.Day.Day}</u>"));

        Assert.Equal(84, cut.FindAll("td u").Count);
        Assert.Equal("D1", cut.Find(".left td:not(.ends) u").TextContent);
    }

    [Fact]
    public void Cells_after_the_last_supported_day_are_not_passed_to_the_template()
    {
        var last = new DateTimeOffset(9999, 12, 10, 0, 0, 0, TimeSpan.Zero);
        var cut = Render<DateRangePicker>(p => p
            .Add(x => x.StartDate, last)
            .Add(x => x.EndDate, last)
            .Add(x => x.DayTemplate, item => $"<u>{item.Day.Day}</u>"));

        Assert.All(cut.FindAll("tbody tr"), row => Assert.Equal(7, row.QuerySelectorAll(":scope > td").Length));
        Assert.NotEmpty(cut.FindAll("td.disabled:not(:has(u))"));
    }

    [Fact]
    public void Container_receives_the_popup()
    {
        var container = Render<PickerContainer>();

        var cut = RenderMay(p => p.Add(x => x.Container, container.Instance));

        Assert.Empty(cut.FindAll(".daterangepicker"));
        Assert.Single(container.FindAll(".daterangepicker"));
    }
}

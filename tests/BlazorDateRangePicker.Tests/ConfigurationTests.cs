using System.Globalization;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace BlazorDateRangePicker.Tests;

public class ConfigurationTests : PickerTestBase
{
    [Fact]
    public void Defaults_are_applied_without_registered_config()
    {
        var picker = Render<DateRangePicker>().Instance;

        Assert.Equal("Apply", picker.ApplyLabel);
        Assert.Equal("Cancel", picker.CancelLabel);
        Assert.Equal("Custom Range", picker.CustomRangeLabel);
        Assert.True(picker.ShowDropdowns);
        Assert.True(picker.ShowCustomRangeLabel);
        Assert.True(picker.CloseOnOutsideClick);
        Assert.True(picker.AutoAdjustCalendars);
        Assert.True(picker.ResetOnClear);
        Assert.True(picker.Prerender);
        Assert.False(picker.Inline);
        Assert.False(picker.TimePicker);
        Assert.False(picker.TimePickerSeconds);
        Assert.Equal(1, picker.TimePickerIncrement);
        Assert.Equal(SideType.Right, picker.Opens);
        Assert.Equal(DropsType.Down, picker.Drops);
        Assert.Equal("M/d/yyyy", picker.DateFormat);
        Assert.Equal(DayOfWeek.Sunday, picker.FirstDayOfWeek);
    }

    [Fact]
    public void Global_config_is_used_and_parameters_override_it()
    {
        Services.AddDateRangePicker(c => { c.ApplyLabel = "OK"; c.CancelLabel = "Back"; });

        var cut = Render<DateRangePicker>(p => p.Add(x => x.CancelLabel, "Dismiss"));

        Assert.Equal("OK", cut.Find(".applyBtn").TextContent);
        Assert.Equal("Dismiss", cut.Find(".cancelBtn").TextContent);
    }

    [Theory]
    [InlineData("second", "Two")]
    [InlineData("missing", "One")]
    [InlineData(null, "One")]
    public void Config_is_selected_by_name_and_falls_back_to_the_first(string name, string expected)
    {
        Services.AddDateRangePicker(c => c.ApplyLabel = "One", "first");
        Services.AddDateRangePicker(new DateRangePickerConfig { ApplyLabel = "Two" }, "second");

        var cut = Render<DateRangePicker>(p => p.Add(x => x.Config, name));

        Assert.Equal(expected, cut.Find(".applyBtn").TextContent);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("missing")]
    public void Unnamed_config_is_the_default_one(string name)
    {
        Services.AddDateRangePicker(c => c.ApplyLabel = "Named", "special");
        Services.AddDateRangePicker(c => c.ApplyLabel = "Default");

        var cut = Render<DateRangePicker>(p => p.Add(x => x.Config, name));

        Assert.Equal("Default", cut.Find(".applyBtn").TextContent);
    }

    [Fact]
    public void Config_name_can_be_set_as_a_property()
    {
        Services.AddDateRangePicker(c => c.ApplyLabel = "One");
        Services.AddDateRangePicker(c => { c.Name = "second"; c.ApplyLabel = "Two"; });

        Assert.Equal("Two", Render<DateRangePicker>(p => p.Add(x => x.Config, "second")).Find(".applyBtn").TextContent);
    }

    [Fact]
    public void Name_is_the_attribute_of_the_input()
    {
        Services.AddDateRangePicker(_ => { }, "config");

        Assert.Equal("period", Render<DateRangePicker>(p => p.Add(x => x.Name, "period")).Find("input").GetAttribute("name"));
        Assert.False(Render<DateRangePicker>(p => p.Add(x => x.Config, "config")).Find("input").HasAttribute("name"));
    }

    [Fact]
    public void Config_follows_the_culture_of_the_user()
    {
        // The application registers the config when it starts. The requests of the users can have different cultures.
        CultureInfo inConfigure = null;
        Services.AddDateRangePicker(c => inConfigure = c.Culture);
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

        var picker = RenderMay().Instance;

        Assert.Equal("en-US", inConfigure.Name);
        Assert.Equal("de-DE", picker.Culture.Name);
        Assert.Equal("10.05.2024 - 20.05.2024", picker.FormattedRange);
        Assert.Equal(DayOfWeek.Monday, picker.FirstDayOfWeek);
        Assert.True(picker.TimePicker24Hour);
    }

    // Only the derived pickers below call this method.
#pragma warning disable BL0005
    private static void SetGerman(DateRangePicker picker)
    {
        picker.Culture = CultureInfo.GetCultureInfo("de-DE");
        picker.DateFormat = "yyyy-MM-dd";
        picker.FirstDayOfWeek = DayOfWeek.Saturday;
        picker.TimePicker24Hour = false;
    }
#pragma warning restore BL0005

    private class InitializedPicker : DateRangePicker
    {
        protected override void OnInitialized()
        {
            base.OnInitialized();
            SetGerman(this);
        }
    }

    private class UpdatedPicker : DateRangePicker
    {
        protected override void OnParametersSet() => SetGerman(this);
    }

    [Fact]
    public void Culture_of_a_derived_picker_does_not_replace_its_own_values()
    {
        AssertOwnValues<InitializedPicker>();
        AssertOwnValues<UpdatedPicker>();

        void AssertOwnValues<T>() where T : DateRangePicker
        {
            var picker = Render<T>(p => p.Add(x => x.StartDate, D(2024, 5, 10)).Add(x => x.EndDate, D(2024, 5, 20))).Instance;

            Assert.Equal("2024-05-10 - 2024-05-20", picker.FormattedRange);
            Assert.Equal(DayOfWeek.Saturday, picker.FirstDayOfWeek);
            Assert.False(picker.TimePicker24Hour);
        }
    }

    private class ReadingPicker : DateRangePicker
    {
        public (string, DayOfWeek?, bool?) Values { get; private set; }

        protected override void OnParametersSet() => Values = (DateFormat, FirstDayOfWeek, TimePicker24Hour);
    }

    [Fact]
    public void Derived_picker_can_read_the_values_of_a_new_culture_in_OnParametersSet()
    {
        var cut = Render<ReadingPicker>(p => p.Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US")));
        Assert.Equal(("M/d/yyyy", DayOfWeek.Sunday, false), cut.Instance.Values);

        cut.Render(p => p.Add(x => x.Culture, CultureInfo.GetCultureInfo("de-DE")));

        Assert.Equal(("dd.MM.yyyy", DayOfWeek.Monday, true), cut.Instance.Values);
    }

    [Fact]
    public void Culture_from_config_is_kept()
    {
        Services.AddDateRangePicker(c => c.Culture = CultureInfo.GetCultureInfo("fr-FR"));

        Assert.Equal("fr-FR", Render<DateRangePicker>().Instance.Culture.Name);
    }

    [Fact]
    public void Culture_parameter_does_not_override_the_config()
    {
        Services.AddDateRangePicker(c => { c.DateFormat = "yyyy.MM.dd"; c.FirstDayOfWeek = DayOfWeek.Saturday; c.TimePicker24Hour = false; });
        var cut = RenderMay(p => p.Add(x => x.Culture, CultureInfo.GetCultureInfo("de-DE")));
        AssertConfigIsUsed();

        cut.Render(p => p.Add(x => x.Culture, CultureInfo.GetCultureInfo("fr-FR")));
        AssertConfigIsUsed();

        void AssertConfigIsUsed()
        {
            Assert.Equal("2024.05.10 - 2024.05.20", cut.Instance.FormattedRange);
            Assert.Equal(DayOfWeek.Saturday, cut.Instance.FirstDayOfWeek);
            Assert.False(cut.Instance.TimePicker24Hour);
        }
    }

    public static TheoryData<string> OptionalParameters =>
    [
        nameof(DateRangePicker.Opens), nameof(DateRangePicker.Drops), nameof(DateRangePicker.Culture),
        nameof(DateRangePicker.FirstDayOfWeek), nameof(DateRangePicker.DateFormat), nameof(DateRangePicker.ApplyLabel),
        nameof(DateRangePicker.TimePicker24Hour), nameof(DateRangePicker.ShowDropdowns),
        nameof(DateRangePicker.CloseOnOutsideClick), nameof(DateRangePicker.TimePickerIncrement)
    ];

    // A component can contain a picker and pass its own optional parameters to it. A parameter without a value is null.
    [Theory]
    [MemberData(nameof(OptionalParameters))]
    public void Null_means_the_default_value_on_every_render(string name)
    {
        var property = typeof(DateRangePicker).GetProperty(name);
        var expected = property.GetValue(RenderMay().Instance);
        var cut = RenderMay(p => p.TryAdd<object>(name, null));
        Assert.Equal(expected, property.GetValue(cut.Instance));

        cut.Render(p =>
        {
            p.TryAdd<object>(name, null);
            p.Add(x => x.StartDate, D(2024, 5, 11));
        });

        Assert.Equal(expected, property.GetValue(cut.Instance));
        Assert.Equal("5/11/2024 - 5/20/2024", cut.Find("input").GetAttribute("value"));
    }

    [Fact]
    public void MaxDate_can_be_cleared()
    {
        var cut = RenderMay(p => p.Add(x => x.MaxDate, D(2024, 5, 25)));

        cut.Render(p => p.Add(x => x.MaxDate, null));

        Assert.Contains("available", Day(cut, 26).ClassList);
    }

    // The README has the same list.
    private static readonly string[] RemovedByNull =
    [
        nameof(DateRangePicker.StartDate), nameof(DateRangePicker.EndDate), nameof(DateRangePicker.MinDate), nameof(DateRangePicker.MaxDate),
        nameof(DateRangePicker.MinSpan), nameof(DateRangePicker.MaxSpan), nameof(DateRangePicker.InitialStartTime), nameof(DateRangePicker.InitialEndTime),
        nameof(DateRangePicker.Ranges), nameof(DateRangePicker.CustomDayNames), nameof(DateRangePicker.CustomDateClass),
        nameof(DateRangePicker.DaysEnabledFunction), nameof(DateRangePicker.DaysEnabledFunctionAsync),
        nameof(DateRangePicker.TimeEnabledFunction), nameof(DateRangePicker.CustomParseFunction)
    ];

    private static object ConfigValue(PropertyInfo property) => property.Name switch
    {
        nameof(DateRangePicker.DateFormat) => "yyyy/MM/dd",
        nameof(DateRangePicker.Ranges) => new Dictionary<string, DateRange> { ["Day"] = new() { Start = D(2024, 5, 1), End = D(2024, 5, 1) } },
        nameof(DateRangePicker.CustomDayNames) => new List<string> { "1", "2", "3", "4", "5", "6", "7" },
        nameof(DateRangePicker.DaysEnabledFunction) => (Func<DateTimeOffset, bool>)(_ => true),
        nameof(DateRangePicker.DaysEnabledFunctionAsync) => (Func<DateTimeOffset, Task<bool>>)(_ => Task.FromResult(true)),
        nameof(DateRangePicker.CustomDateFunction) => (Func<DateTimeOffset, object>)(_ => true),
        nameof(DateRangePicker.TimeEnabledFunction) => (Func<DateTimeOffset?, Task<TimeSettings>>)(_ => Task.FromResult(new TimeSettings())),
        nameof(DateRangePicker.CustomParseFunction) => (DateRangePicker.DateParsingDelegate)((string _, out DateTimeOffset start, out DateTimeOffset end) =>
        {
            start = end = default;
            return (false, false);
        }),
        _ when property.PropertyType == typeof(string) => "text",
        _ when property.PropertyType == typeof(bool?) => !((bool?)property.GetValue(new DateRangePickerConfig()) ?? false),
        _ when property.PropertyType == typeof(TimeSpan?) => TimeSpan.FromHours(9),
        _ when property.PropertyType == typeof(DateTimeOffset?) => D(2024, 5, 10, 9),
        _ when property.PropertyType == typeof(int?) => 5,
        _ when property.PropertyType == typeof(DayOfWeek?) => DayOfWeek.Wednesday,
        _ when property.PropertyType == typeof(SideType?) => SideType.Left,
        _ when property.PropertyType == typeof(DropsType?) => DropsType.Up,
        _ when property.PropertyType == typeof(CultureInfo) => CultureInfo.GetCultureInfo("de-DE"),
        _ => throw new InvalidOperationException($"Add a value for {property.Name}.")
    };

    public static TheoryData<string> ConfigProperties => new(typeof(DateRangePickerConfig).GetProperties()
        .Select(p => p.Name)
        .Where(n => n is not (nameof(DateRangePickerConfig.Name) or nameof(DateRangePickerConfig.Attributes))));

    [Theory]
    [MemberData(nameof(ConfigProperties))]
    public void Null_after_the_first_render_removes_only_the_documented_values_of_the_config(string name)
    {
        var inConfig = typeof(DateRangePickerConfig).GetProperty(name);
        var value = ConfigValue(inConfig);
        Services.AddDateRangePicker(c => inConfig.SetValue(c, value));
        var inPicker = typeof(DateRangePicker).GetProperty(name);

        var cut = Render<DateRangePicker>(p => p.TryAdd<object>(name, null));
        Assert.Equal(value, inPicker.GetValue(cut.Instance));
        cut.Render(p => p.TryAdd<object>(name, null));

        Assert.Equal(RemovedByNull.Contains(name) ? null : value, inPicker.GetValue(cut.Instance));
    }

    [Theory]
    [InlineData(9, 30, 17, 0, "09:30:00", "17:00:00")]
    [InlineData(0, 0, 0, 0, "00:00:00", "23:59:59.9999999")]
    public void Time_of_dates_in_config_is_used(int startHour, int startMinute, int endHour, int endMinute, string start, string end)
    {
        Services.AddDateRangePicker(c =>
        {
            c.TimePicker = true;
            c.StartDate = D(2024, 5, 10, startHour, startMinute);
            c.EndDate = D(2024, 5, 11, endHour, endMinute);
        });

        var picker = Render<DateRangePicker>().Instance;

        Assert.Equal((D(2024, 5, 10) + TimeSpan.Parse(start), D(2024, 5, 11) + TimeSpan.Parse(end)), (picker.TStartDate, picker.TEndDate));
    }

    [Fact]
    public void Registration_rejects_null()
    {
        Assert.Throws<ArgumentNullException>(() => Services.AddDateRangePicker((DateRangePickerConfig)null));
        Assert.Throws<ArgumentNullException>(() => Services.AddDateRangePicker((Action<DateRangePickerConfig>)null));
    }

    [Fact]
    public void Attributes_from_config_and_tag_are_merged_on_the_input()
    {
        Services.AddDateRangePicker(c => c.Attributes = new() { ["class"] = "from-config", ["title"] = "hint" });

        var input = Render<DateRangePicker>(p => p
            .Add(x => x.Id, "my-picker")
            .AddUnmatched("class", "from-tag")
            .AddUnmatched("placeholder", "Select")).Find("input");

        Assert.Equal("my-picker", input.Id);
        Assert.Equal("from-tag", input.ClassName);
        Assert.Equal("hint", input.GetAttribute("title"));
        Assert.Equal("Select", input.GetAttribute("placeholder"));
    }

    [Fact]
    public void Button_labels_and_classes_are_rendered()
    {
        var cut = Render<DateRangePicker>(p => p
            .Add(x => x.ApplyLabel, "Да")
            .Add(x => x.CancelLabel, "Нет")
            .Add(x => x.ButtonClasses, "both")
            .Add(x => x.ApplyButtonClasses, "yes")
            .Add(x => x.CancelButtonClasses, "no"));

        Assert.Equal("Да", cut.Find("button.both.yes").TextContent);
        Assert.Equal("Нет", cut.Find("button.both.no").TextContent);
    }
}

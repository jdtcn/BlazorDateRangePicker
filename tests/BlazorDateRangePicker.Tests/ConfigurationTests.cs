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

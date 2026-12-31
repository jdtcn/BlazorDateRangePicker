Date Range Picker for [Blazor](https://blazor.net/)
=====================

[![Nuget (with prereleases)](https://img.shields.io/nuget/vpre/BlazorDateRangePicker.svg)](https://www.nuget.org/packages/BlazorDateRangePicker/)

![https://github.com/jdtcn/BlazorDateRangePicker](https://habrastorage.org/webt/ku/ye/jt/kuyejt2khntesrw6asg9hvwiri0.png)

## [Live Demo](https://blazordaterangepicker.azurewebsites.net/)

This date range picker component is a port of js [DateRangePicker](https://github.com/dangrossman/daterangepicker/), rewritten using C# as a Razor Component.
It creates a dropdown menu from which a user can select a range of dates.

There is no dependency with jquery, moment, or bootstrap

Features include limiting the selectable date range, localizable strings and date formats,
a single date picker mode, and predefined date ranges.

JS Interop is used for popup positioning, outside click handling and the keyboard. The script is loaded automatically.

Supported frameworks: net6 - net11. The net6 and net7 builds are not covered by automated tests.

## Get Started

Download library from NuGet in the NuGet Package Manager, or by executing the following command in the Package Manager Console:
````shell
Install-Package BlazorDateRangePicker
````

The component uses [css and js isolation](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/css-isolation), you don't need to add anything to your _Host.cshtml or index.html, just make sure the isolated styles are connected:

````html
<link href="{ASSEMBLY NAME}.styles.css" rel="stylesheet">
````

### Use the component:

````C#
@using BlazorDateRangePicker

<DateRangePicker/>
````
Gives you:
````HTML
<input type="text"/>
````
### Tag attributes will be passed to input field:

````C#
@using BlazorDateRangePicker

<DateRangePicker class="form-control form-control-sm" placeholder="Select dates..." />
````
Gives you:
````HTML
<input type="text" class="form-control form-control-sm" placeholder="Select dates..."/>
````

### Setting properties:
````C#
@using BlazorDateRangePicker

<DateRangePicker MinDate="DateTimeOffset.Now.AddYears(-10)" MaxDate="DateTimeOffset.Now" />
````

### Two-way data binding:
````C#
@using BlazorDateRangePicker

<DateRangePicker @bind-StartDate="StartDate" @bind-EndDate="EndDate" />

@code {
    DateTimeOffset? StartDate { get; set; } = DateTime.Today.AddMonths(-1);
    DateTimeOffset? EndDate { get; set; } = DateTime.Today.AddDays(1).AddTicks(-1);
}
````

### Handle selection event:
````C#
@using BlazorDateRangePicker

<DateRangePicker OnRangeSelect="OnRangeSelect" />

@code {
    public void OnRangeSelect(DateRange range)
    {
        //Use range.Start and range.End here
    }
}
````

### More complex usage:
Using custom markup for picker.
````C#
@using BlazorDateRangePicker

<DateRangePicker Culture="@(System.Globalization.CultureInfo.GetCultureInfo("en-US"))">
    <PickerTemplate>
        <button type="button" id="@context.Id" @onclick="context.Toggle" style="background: #fff; cursor: pointer; padding: 5px 10px; width: 250px; border: 1px solid #ccc; text-align: left;">
            <i class="oi oi-calendar"></i>&nbsp;
            <span>@context.FormattedRange @(string.IsNullOrEmpty(context.FormattedRange) ? "Choose dates..." : "")</span>
            <i class="oi oi-chevron-bottom float-right"></i>
        </button>
    </PickerTemplate>
</DateRangePicker>
````
Set id="@context.Id" to the root element, it is used for the position and outside click handling. Use an element that can be focused, such as a button, to open the picker from the keyboard.

Custom buttons:

````C#
<DateRangePicker @bind-StartDate="StartDate" @bind-EndDate="EndDate">
    <ButtonsTemplate>
        <button class="cancelBtn btn btn-sm btn-default"
            @onclick="@context.ClickCancel" type="button">Cancel</button>
        <button class="cancelBtn btn btn-sm btn-default"
            @onclick="@(e => ResetClick(e, context))" type="button">Reset</button>
        <button class="applyBtn btn btn-sm btn-primary" @onclick="@context.ClickApply"
            disabled="@(context.TStartDate == null || context.TEndDate == null)"
            type="button">Apply</button>
    </ButtonsTemplate>
</DateRangePicker>

@code {
    DateTimeOffset? StartDate { get; set; }
    DateTimeOffset? EndDate { get; set; }

    async Task ResetClick(MouseEventArgs e, DateRangePicker picker)
    {
        StartDate = null;
        EndDate = null;
        // Close the picker
        await picker.Close();
        // Fire OnRangeSelectEvent
        await picker.OnRangeSelect.InvokeAsync(new DateRange());
    }
}
````

Use Picker.TStartDate and Picker.TEndDate properties to get current picker state before a user clicks the 'apply' button.

### One configuration for all pickers

````C#
#Startup.cs

using BlazorDateRangePicker;

//ConfigureServices
services.AddDateRangePicker(config =>
{
    config.Attributes = new Dictionary<string, object>
    {
        { "class", "form-control form-control-sm" }
    };
});
````
It's possible to create multiple named config instances and bind it to picker with "Config" property.

````C#
services.AddDateRangePicker(config => ..., configName: "CustomConfig");

<DateRangePicker Config="CustomConfig" />
````

A property that is null in the markup takes its value from the config, so `MinDate="null"` does not remove the limit set there.
`Culture` is `CultureInfo.CurrentCulture` of the user who opens the page, unless the config or the picker sets it.

### Colors

The colors are CSS variables, set them on the page or on any parent of the picker. For example, for a dark page:

````CSS
:root {
    --drp-bg: #212529;
    --drp-color: #f8f9fa;
    --drp-border: #495057;
    --drp-muted: #8a9198;
    --drp-hover-bg: #343a40;
    --drp-active-bg: #0d6efd;
    --drp-active-color: #fff;
    --drp-range-bg: #1c3a5e;
}
````
By default the text has the color of the page and the background is white.

### Keyboard

| Key | Action |
|-----|--------|
|Arrow Down in the input|Move to the calendar or to the predefined ranges|
|Arrows, Home, End|Move over the days|
|Page Up, Page Down|Previous or next month|
|Enter, Space|Select a day or a range, press an arrow of the calendar|
|Escape, Tab out of the picker|Close it the same way as an outside click, see `CloseOnOutsideClick`|

### Good to know

* `StartDate` and `EndDate` work like parameters of other Blazor components: without `@bind-` a render of the parent with another value replaces the selection.
* `MinDate` and `MaxDate` limit days, their time is ignored. They do not change the predefined `Ranges`.
* `DaysEnabledFunctionAsync` and `CustomDateFunction` are called for every visible day, one after another, on each update of the calendars. Load the data in `OnMonthChangedAsync` and only look it up in these functions.
* In the 12-hour mode the hours returned by `TimeEnabledFunction` are 1-12, the same for AM and PM.
* The calendars are Gregorian. For a culture with another default calendar set it explicitly:
````C#
var culture = new CultureInfo("fa-IR");
culture.DateTimeFormat.Calendar = new GregorianCalendar();
````

## Properties

| Name | Type | DefaultValue |  Description |
|------|------|--------------|--------------|
|StartDate|DateTimeOffset?|null|The beginning date of the initially selected date range.|
|EndDate|DateTimeOffset?|null|The end date of the initially selected date range.|
|MinDate|DateTimeOffset?|null|The earliest date a user may select.|
|MaxDate|DateTimeOffset?|null|The latest date a user may select.|
|MinSpan|TimeSpan?|null|The minimum span between the selected start and end dates.|
|MaxSpan|TimeSpan?|null|The maximum span between the selected start and end dates.|
|ShowDropdowns|bool|true|Show year and month select boxes above calendars to jump to a specific month and year.|
|ShowWeekNumbers|bool|false|Show localized week numbers at the start of each week on the calendars.|
|ShowISOWeekNumbers|bool|false|Show ISO week numbers at the start of each week on the calendars.|
|Ranges|`Dictionary<string, DateRange>`|null|Set predefined date ranges the user can select from. Each key is the label for the range.|
|ShowCustomRangeLabel|bool|true|Displays "Custom Range" at the end of the list of predefined ranges, when the ranges option is used. This option will be highlighted whenever the current date range selection does not match one of the predefined ranges. Clicking it will display the calendars to select a new range.|
|AlwaysShowCalendars|bool|false|Normally, if you use the ranges option to specify pre-defined date ranges, calendars for choosing a custom date range are not shown until the user clicks "Custom Range". When this option is set to true, the calendars for choosing a custom date range are always shown instead.|
|Opens|SideType enum: Left/Right/Center|Right|Whether the picker appears aligned to the left, to the right, or centered under the HTML element it's attached to.|
|Drops|DropsType enum: Down/Up|Down|Whether the picker appears below (default) or above the HTML element it's attached to.|
|ButtonClasses|string|btn btn-sm|CSS class names that will be added to both the apply and cancel buttons.|
|ApplyButtonClasses|string|btn-primary|CSS class names that will be added only to the apply button.|
|CancelButtonClasses|string|btn-default|CSS class names that will be added only to the cancel button.|
|Culture|CultureInfo|CultureInfo.CurrentCulture|Allows you to provide localized strings for buttons and labels, customize the date format, and change the first day of week for the calendars.|
|SingleDatePicker|bool|false|Show only a single calendar to choose one date, instead of a range picker with two calendars. The start and end dates provided to your callback will be the same single date chosen.|
|AutoApply|bool|false|Hide the apply and cancel buttons, and automatically apply a new date range as soon as two dates are clicked.|
|LinkedCalendars|bool|false|When enabled, the two calendars displayed will always be for two sequential months (i.e. January and February), and both will be advanced when clicking the left or right arrows above the calendars. When disabled, the two calendars can be individually advanced and display any month/year.|
|DaysEnabledFunction|`Func<DateTimeOffset, bool>`|null, all days are enabled|A function that is passed each date in the two calendars before they are displayed, and may return true or false to indicate whether that date should be available for selection or not.|
|DaysEnabledFunctionAsync|`Func<DateTimeOffset, Task<bool>>`|null, all days are enabled|Same as DaysEnabledFunction but with async support.|
|CustomDateFunction|`Func<DateTimeOffset, object>`|`_ => false`|A function to which each date from the calendars is passed before they are displayed, may return a bool value indicates whether `CustomDateClass` will be added to the cell, or a string with CSS class name to add to that date's calendar cell. May return `string`, `bool`, `Task<string>`, `Task<bool>`|
|CustomDateClass|string|string.Empty|String of CSS class name to apply to that custom date's calendar cell.|
|ApplyLabel|string|"Apply"|Apply button text.|
|CancelLabel|string|"Cancel"|Cancel button text.|
|CustomRangeLabel|string|"Custom Range"|Custom range label at the end of the list of predefined ranges.|
|MonthLabel, YearLabel, HourLabel, MinuteLabel, SecondLabel, AmPmLabel|string|"Month", "Year", "Hour", "Minute", "Second", "AM/PM"|Names of the select boxes for screen readers.|
|DateFormat|string|CultureInfo.DateTimeFormat.ShortDatePattern|Enforces the desired format for formatting the date, ignoring the settings of the current CultureInfo.|
|Config|string|null|Name of the named configuration to use with this picker instance.|
|ShowOnlyOneCalendar|bool|false|Show only one calendar in the picker instead of two calendars.|
|CloseOnOutsideClick|bool|true|Whether the picker should close on outside click.|
|AutoAdjustCalendars|bool|true|Whether the picker should pick the months based on selected range.|
|PickerTemplate|`RenderFragment<DateRangePicker>`|null|Custom input field template|
|ButtonsTemplate|`RenderFragment<DateRangePicker>`|null|Custom picker buttons template|
|DayTemplate|`RenderFragment<CalendarItem>`|null|Custom day cell template|
|Container|PickerContainer|null|Place where the popup is rendered, for example at the end of the page, if a parent of the input cuts or moves it. One picker per container.|
|Inline|bool|false|Inline mode if true.|
|ResetOnClear|bool|true|Whether the picker should set dates to null when the user clears the input.|
|TimePicker|bool|false|Adds select boxes to choose times in addition to dates.|
|TimePicker24Hour|bool|Depends on Culture|Use 24-hour instead of 12-hour times, removing the AM/PM selection.|
|TimePickerIncrement|int|1|Increment of the minutes selection list for times (i.e. 30 to allow only selection of times ending in 0 or 30).|
|TimePickerSeconds|bool|false|Show seconds in the timePicker.|
|InitialStartTime|TimeSpan|TimeSpan.Zero|Initial start time value to show in the picker before any date selected|
|InitialEndTime|TimeSpan|TimeSpan.FromDays(1).AddTicks(-1)|Initial end time value to show in the picker before any date selected|
|TimeEnabledFunction|`Func<DateTimeOffset?, Task<TimeSettings>>`|null|Returns time available for selection.|
|FirstDayOfWeek|DayOfWeek?|Depends on Culture|The day of the week to start from.|
|CustomDayNames|`List<string>`|null|List of 7 day names to be displayed instead of those defined in the Culture.|
|WeekAbbreviation|string|string.Empty|The text to display on the week number heading.|
|CustomParseFunction|DateParsingDelegate|null|Custom function to parse the text typed into the input.|
|Prerender|bool|true|Render the picker html before it is opened. When false, it is rendered on the first opening.|
|Id|string|New Guid|The `id` attribute of the input field.|
|Name|string|null|The `name` attribute of the input field. In a config it is the name of the config.|
|Attributes|`Dictionary<string, object>`|null|Attributes of the input field, all unknown attributes of the tag are collected here.|

## Events

| Name | Type | Description |
|------|------|-------------|
|OnRangeSelect|DateRange|Triggered when the apply button is clicked, or when a predefined range is clicked.|
|OnOpened|void|An event that is invoked when the DatePicker is opened.|
|OnClosed|void|An event that is invoked when the DatePicker is closed.|
|OnCancel|bool|An event that is invoked when user cancels the selection (`true` if by pressing "Cancel" button, `false` if by backdrop click).|
|OnReset|void|An event that is invoked when the DatePicker is cleared.|
|OnMonthChanged|void|An event that is invoked when left or right calendar's month changed.|
|OnMonthChangedAsync|Task|An event that is invoked when left or right calendar's month changed and supports CancellationToken. Use this event handler to prepare the data for CustomDateFunction.|
|OnSelectionStart|DateTimeOffset|An event that is invoked when StartDate is selected|
|OnSelectionEnd|DateTimeOffset|An event that is invoked when EndDate is selected but before "Apply" button is clicked|
|OnStartTimeChanged|TimeSpan|An event that is invoked when the start time is changed in the time picker|
|OnEndTimeChanged|TimeSpan|An event that is invoked when the end time is changed in the time picker|

## Methods

| Name |Description |
|------|------------|
|Open|Show picker popup.|
|Close|Close picker popup.|
|Toggle|Toggle picker popup state.|
|Reset|Clear the selection.|
|virtual InvokeClickOutside|A JSInvocable callback to handle outside click. When inherited can be overridden to modify outside click closing behavior.|

## Types

DateRange:
````C#
public class DateRange
{
    public DateTimeOffset Start { get; set; }
    public DateTimeOffset End { get; set; }
}
````

>Note:
>DateRange Start and End is in local timezone. On Blazor Server it is the time zone of the server, "today" is taken from there too.
>
>The Start property is the start of a selected day (dateTime.Date).
>
>The End property is the end of a selected day (dateTime.Date.AddDays(1).AddTicks(-1)).

## Changelog

### 6.4.0

New:

1. Keyboard navigation and ARIA roles, names and states
2. CSS variables for the colors, see [Colors](#colors)
3. The popup opens on the other side of the input when it only fits there
4. The package contains XML documentation and this readme, is marked as compatible with trimming and AOT, its symbols are published too

Fixed:

1. Dates: limits, highlighting and `MaxSpan` were off by a day in some time zones, 01/01/0001 and 31/12/9999 could not be selected
2. Typed dates: formats with dashes were not parsed, `MinDate`, `MaxDate`, spans and disabled days were not checked in all cases
3. Time: the end could be before the start on the same day, cancel did not restore the time, wrong values with a custom `TimeEnabledFunction`
4. Popup: `Open`, `Close` and `Toggle` called from code did not update the picker, the popup stayed at the old place when its size changed, a click on the focused input did not open it again
5. Removed pickers did not release their script handlers and stayed in `PickerContainer`
6. Calendars mixed months or stayed in the loading state when an asynchronous handler was slow or failed, asynchronous day functions together with week numbers threw an exception
7. A property set to null by the parent caused an exception or lost its default value on the second render
8. ISO week numbers when the week does not start on Monday

Changed behavior, please check if you rely on it:

1. Exceptions of your handlers for a click on a day, a change of month, year or time are not hidden any more, they reach `ErrorBoundary`
2. The culture of a config is the current culture of the user, not the one the application was started with. Set `Culture` in the config to keep it fixed
3. A picker without `Config` uses the config without a name, if there is one
4. In the single date mode `OnSelectionStart` is raised for every date and `OnSelectionEnd` is not raised
5. `OnMonthChanged` is not raised for a month that has already been replaced by the next one
6. Typed dates that are disabled are ignored
7. `ChosenLabel` is "Custom Range" when the selected dates do not match any of the `Ranges`
8. Tab out of the picker closes it like an outside click
9. The picker implements `IAsyncDisposable`. A derived class with its own `DisposeAsync` should call `base.DisposeAsync()`
10. `DayTemplate` is not called for the cells after 31/12/9999 and before 01/01/0001
11. On net10 `Microsoft.Extensions.Validation` 10.0.16 is required, on net7 `Microsoft.AspNetCore.Components.Web` 7.0.14, the older versions have known vulnerabilities. If restore reports NU1605, raise the version of the package it names

### 6.3.0

1. Added net11 support, net10 dependencies updated from RC to release versions
2. Fixed month arrows staying on the same month or skipping one, depending on the time zone
3. Fixed the 12/24 hour format being inverted when `Culture` is passed as a parameter. If you set `TimePicker24Hour` only to work around it, you can remove it
4. Fixed a typed range being ignored when only `MinSpan` or `MaxSpan` is set

### 6.2.0

1. Fixed calendars behavior when setting MaxDate (#115)
2. Added net10 support

### 6.1.0

1. Added OnStartTimeChanged and OnEndTimeChanged events (#112)

### 6.0.0

1. Replaced reflection usage with source generators, the library is now NativeAOT-compatible
2. Fixed NRE when SingleDatePicker is set to `null` (#111)

### 5.4.0

1. Added CustomParseFunction callback (#108)
2. Added net9 support

### 5.3.0

1. Fixed the issue with TimePicker24Hour not working on left calendar (#104)

### 5.2.0

1. Fixed the issue with caching of clickAndPositionHandler.js (#96)

### 5.1.0

1. Fixed the issue with clickAndPositionHandler.js (#96, #97)

### 5.0.0

1. Removed inline style usage to make CSP work (#95)
2. Fixed awaiting change handlers before closing (#91)
3. Switched the component to use css and js isolation, you don't need to add js and css links to your _Host.cshtml manually anymore (#66)
4. Removed NET Core 3.1 and NET 5 support

### 4.5.0

1. Added net 8 support
2. Fixed TimePicker24Hour has wrong value issue (#90)
3. Added the ability to display two calendars in single date select mode (#87)

### 4.4.0

1. Made it possible to change culture on the fly (#89)
2. Added net 8 rc1 support

### 4.3.0

1. Updated to net 7

### 4.2.0

1. Fixed same date selection issue when TimePicker is enabled
2. Fixed predefined date ranges with time
3. Made `ChosenLabel` property public
4. Added net7 support

### 4.1.0

1. Fixed months adjustment issue (#69)
2. Fixed problems with dates 01/01/0001 and 31/12/9999

### 4.0.0

1. Updated to NET 6
2. Fixed issue with handling of DateTime.MinValue and DateTime.MaxValue dates (#65)

### 3.6.0

1. Disable AutoApply when TimePicker is enabled (#57)

### 3.5.0

1. Added time picker
2. Added Prerender property (ability to render DOM only after click on the input) (#52)

### 3.4.0

1. Added net 6 support

### 3.3.0

1. Fixed issue with month & year selection (#45)

### 3.2.0

1. Added ability to reset the picker by clearing the picker input (#42)
2. Added `ResetOnClear` property
3. Added `OnReset` event
4. Added `Reset` method

###  2.13.0

1. Added ability to change input field `id` attribute (#41)

###  2.12.0

1. Added new `OnSelectionEnd` event
2. Added new demo example which demonstrates how to override day click handlers
3. Exposed some internals that might be useful for picker customization

### 2.11.0

1. Fix month/year select box issue (#34, #35)

### 2.10.0

1. Add `DayTemplate` property to customize picker day cell

2. Demo applications refactored and updated with new examples

### 2.9.0

1. Fix issue with two-way dates binding (#32)
2. Fix issue with date range label selection
3. Fix issue with single date selection mode
4. `OnSelectionStart` event now returns selected start date

### 2.8.0

1. Add OnSelectionStart event (#29)
2. Add MinSpan property (#29)

### 2.7.0

1. Breaking change! CustomDateFunction changed from Func<DateTimeOffset, bool> to Func<DateTimeOffset, object> so that it can return string, bool, Task<string>, Task<bool>.
2. OnMonthChangedAsync event added to support data loading indication.
3. Fixed issue with compilerconfig.json file (#27).

### 2.6.0

1. Add inline mode (see `Inline` property, and last example in demo application) (#20)

### 2.5.0

1. Add `OnMonthChanged` event (#19)

### 2.4.0

1. Add `ButtonsTemplate` property to make custom picker buttons possible (#17)

### 2.3.0

1. Fix an issue with month selection in calendars (#14).
2. Add AutoAdjustCalendars property.
3. Expose LeftCalendar and RightCalendar DateRangePicker options (ability to select the months manually).
4. Fix an issue with FirstDayOfWeek property when the first day is not sunday or monday.

### 2.2.0

1. Fixed performance issue with js outside click handler.

### 2.1.0

1. OnCancel event added.

### 2.0.0

1. Updated to support .NET Core 3.1.0 projects
2. Now in Blazor WebAssembly we need to add library static assets manually

In .NET Core 3.0.0 projects you should stay on 1.\*.\* version

## License

The MIT License (MIT)

Copyright (c) 2019-2024 Sergey Zaikin

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in
all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
THE SOFTWARE.
Date Range Picker for [Blazor](https://blazor.net/)
=====================

[![Nuget (with prereleases)](https://img.shields.io/nuget/vpre/BlazorDateRangePicker.svg)](https://www.nuget.org/packages/BlazorDateRangePicker/)

![Date range picker with two calendars and a selected range](https://raw.githubusercontent.com/jdtcn/BlazorDateRangePicker/master/images/screenshot.png)

## [Live Demo](https://blazordaterangepicker.azurewebsites.net/)

This component is a port of the JavaScript library [DateRangePicker](https://github.com/dangrossman/daterangepicker/). It is a Razor component in C#.
The component opens a popup in which the user selects a range of dates.

The component does not use jQuery, Moment.js or Bootstrap.

You can set limits for the dates, add predefined ranges, and change the text and the date format.
There is also a mode for a single date.

The component uses a script for the position of the popup, for clicks outside the popup and for the keyboard. It loads the script automatically.

The component supports net6 to net11. There are no automated tests for net6 and net7.

## Get Started

Install the package with the NuGet Package Manager. As an alternative, run this command in the Package Manager Console:
````shell
Install-Package BlazorDateRangePicker
````

The component uses [CSS isolation and JavaScript isolation](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/css-isolation). Make sure that your page contains a link to the isolated styles. No other change of _Host.cshtml or index.html is necessary.

````html
<link href="{ASSEMBLY NAME}.styles.css" rel="stylesheet">
````

### Use the component:

````C#
@using BlazorDateRangePicker

<DateRangePicker/>
````
The result is:
````HTML
<input type="text"/>
````
### Add attributes to the input:

````C#
@using BlazorDateRangePicker

<DateRangePicker class="form-control form-control-sm" placeholder="Select dates..." />
````
The result is:
````HTML
<input type="text" class="form-control form-control-sm" placeholder="Select dates..."/>
````

### Set properties:
````C#
@using BlazorDateRangePicker

<DateRangePicker MinDate="DateTimeOffset.Now.AddYears(-10)" MaxDate="DateTimeOffset.Now" />
````

### Bind the dates:
````C#
@using BlazorDateRangePicker

<DateRangePicker @bind-StartDate="StartDate" @bind-EndDate="EndDate" />

@code {
    DateTimeOffset? StartDate { get; set; } = DateTime.Today.AddMonths(-1);
    DateTimeOffset? EndDate { get; set; } = DateTime.Today.AddDays(1).AddTicks(-1);
}
````

### Handle the selection event:
````C#
@using BlazorDateRangePicker

<DateRangePicker OnRangeSelect="OnRangeSelect" />

@code {
    public void OnRangeSelect(DateRange range)
    {
        // Use range.Start and range.End here.
    }
}
````

### Use templates:
This example replaces the input.
````C#
@using BlazorDateRangePicker

<DateRangePicker Culture="@(System.Globalization.CultureInfo.GetCultureInfo("en-US"))">
    <PickerTemplate>
        <button type="button" id="@context.Id" @onclick="context.Toggle" style="background: #fff; cursor: pointer; padding: 5px 10px; width: 250px; border: 1px solid #ccc; text-align: left;">
            <i class="oi oi-calendar"></i>&nbsp;
            <span>@context.FormattedRange @(string.IsNullOrEmpty(context.FormattedRange) ? "Select dates..." : "")</span>
            <i class="oi oi-chevron-bottom float-right"></i>
        </button>
    </PickerTemplate>
</DateRangePicker>
````
Set `id="@context.Id"` on the root element. The script uses this id to calculate the position of the popup and to find clicks outside the picker.
Use an element that can get the focus, for example a button. Then the user can open the picker with the keyboard.

This example replaces the buttons.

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
        // Clear the dates and close the picker.
        await picker.Reset();
        // Raise the OnRangeSelect event.
        await picker.OnRangeSelect.InvokeAsync(new DateRange());
    }
}
````

The `TStartDate` and `TEndDate` properties contain the selected dates before the user clicks the apply button.

### Use one config for all pickers

````C#
// Program.cs or Startup.cs

using BlazorDateRangePicker;

services.AddDateRangePicker(config =>
{
    config.Attributes = new Dictionary<string, object>
    {
        { "class", "form-control form-control-sm" }
    };
});
````
You can add more than one config. Give each config a name, and set this name in the `Config` property of the picker.

````C#
services.AddDateRangePicker(config => ..., configName: "CustomConfig");

<DateRangePicker Config="CustomConfig" />
````

To use a value from the config, do not set the property in the markup. If a property is null in the markup, the result is different for two groups of properties:

* Null removes the value of the config when the parent renders the picker again: `StartDate`, `EndDate`, `MinDate`, `MaxDate`, `MinSpan`, `MaxSpan`, `InitialStartTime`, `InitialEndTime`, `Ranges`, `CustomDayNames`, `CustomDateClass`, `DaysEnabledFunction`, `DaysEnabledFunctionAsync`, `TimeEnabledFunction` and `CustomParseFunction`. Only the first render uses the value from the config.
* For all other properties of the config, the picker uses the value from the config on each render.

If the config and the picker do not set `Culture`, the picker uses `CultureInfo.CurrentCulture` of the user.

### Colors

The picker uses CSS variables for the colors. Set them for the page or for a parent element of the picker. This example is for a dark page:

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
By default, the background is white and the text has the color of the page.

### Keyboard

| Key | Action |
|-----|--------|
|Arrow Down in the input|Moves the focus to the calendar or to the predefined ranges.|
|Arrow keys, Home, End|Move the focus to a different day.|
|Page Up, Page Down|Show the previous month or the next month.|
|Enter, Space|Select the day or the range, or click the arrow of the calendar.|
|Escape|Closes the picker in the same way as a click outside it. See `CloseOnOutsideClick`. If this option is off, the picker does not use the key.|
|Tab to an element outside the picker|Closes the picker in the same way as a click outside it.|

When the picker uses a key, the page does not get it. This includes your `onkeydown` handler for the input. If you close the picker with the keyboard, the focus goes back to the input or to the element in your template that had it before.

Give the input a label or an `aria-label`. If the input is empty, this is also the name of the popup for screen readers.

### Important information

* If you do not use `@bind-StartDate` and `@bind-EndDate`, the parent component can replace the selected dates when it renders with different values.
* `MinDate` and `MaxDate` are limits for days. The picker ignores their time. These limits do not change the predefined `Ranges`.
* If `TimePicker` is on, `MinSpan` and `MaxSpan` include the time. The user can select a day if the spans permit a time of this day. If the end is before the start or outside the spans, the picker shows the nearest permitted end. When the start changes again, the picker uses the end that the user selected, until the user applies or cancels. The end does not move after `MaxDate`.
* A new start time can move the end to a different day. This correction does not use `DaysEnabledFunction` and `TimeEnabledFunction`. If you use them together with `MinSpan` or `MaxSpan`, examine the dates in your application.
* The picker calls `DaysEnabledFunctionAsync` and `CustomDateFunction` for each date, one date after the other, each time it updates the calendars. Make these functions fast. Load the data in `OnMonthChangedAsync`.
* With the 12-hour clock, `TimeEnabledFunction` must return hours from 1 to 12. These hours are the same for AM and PM.
* The picker shows only the Gregorian calendar. If the culture has a different default calendar, set the Gregorian calendar:
````C#
var culture = new CultureInfo("fa-IR");
culture.DateTimeFormat.Calendar = new GregorianCalendar();
````

## Properties

| Name | Type | Default value | Description |
|------|------|--------------|--------------|
|StartDate|DateTimeOffset?|null|The start date of the range.|
|EndDate|DateTimeOffset?|null|The end date of the range.|
|MinDate|DateTimeOffset?|null|The first date that the user can select.|
|MaxDate|DateTimeOffset?|null|The last date that the user can select.|
|MinSpan|TimeSpan?|null|The minimum time between the start date and the end date.|
|MaxSpan|TimeSpan?|null|The maximum time between the start date and the end date.|
|ShowDropdowns|bool|true|Shows the year and month select boxes above the calendars.|
|ShowWeekNumbers|bool|false|Shows the week numbers of the culture at the start of each week.|
|ShowISOWeekNumbers|bool|false|Shows the ISO week numbers at the start of each week.|
|Ranges|`Dictionary<string, DateRange>`|null|The predefined date ranges that the user can select. The key is the label of the range.|
|ShowCustomRangeLabel|bool|true|Shows "Custom Range" at the end of the list of predefined ranges. This item is active when the selected dates do not match a predefined range. A click on it shows the calendars.|
|AlwaysShowCalendars|bool|false|Always shows the calendars together with the predefined ranges. If this option is off, the picker shows the calendars only after the user clicks "Custom Range".|
|Opens|SideType enum: Left/Right/Center|Right|The horizontal position of the popup: aligned with the left side, the right side or the center of the input.|
|Drops|DropsType enum: Down/Up|Down|The vertical position of the popup: below the input or above it.|
|ButtonClasses|string|btn btn-sm|The CSS classes of the apply button and the cancel button.|
|ApplyButtonClasses|string|btn-primary|The CSS classes of the apply button only.|
|CancelButtonClasses|string|btn-default|The CSS classes of the cancel button only.|
|Culture|CultureInfo|CultureInfo.CurrentCulture|The culture of the dates. It sets the names of the months and days, the date format, the clock and the first day of the week.|
|SingleDatePicker|bool|false|Shows one calendar to select one date, not a range. The start date and the end date are then the same date.|
|AutoApply|bool|false|Hides the apply and cancel buttons. The picker applies the new range immediately after the user clicks two dates.|
|LinkedCalendars|bool|false|The two calendars always show two consecutive months, for example January and February. The arrows move the two calendars together. If this option is off, each calendar can show any month.|
|DaysEnabledFunction|`Func<DateTimeOffset, bool>`|null, all days are enabled|The picker calls this function for each date before it shows the calendars. The function returns true if the user can select the date.|
|DaysEnabledFunctionAsync|`Func<DateTimeOffset, Task<bool>>`|null, all days are enabled|An asynchronous version of `DaysEnabledFunction`.|
|CustomDateFunction|`Func<DateTimeOffset, object>`|`_ => false`|The picker calls this function for each date before it shows the calendars. If the function returns true, the cell gets the class from `CustomDateClass`. If the function returns a string, the cell gets this string as a CSS class. The result can be a `string`, a `bool`, a `Task<string>` or a `Task<bool>`.|
|CustomDateClass|string|string.Empty|The CSS class of a calendar cell for which `CustomDateFunction` returns true.|
|ApplyLabel|string|"Apply"|The text of the apply button.|
|CancelLabel|string|"Cancel"|The text of the cancel button.|
|CustomRangeLabel|string|"Custom Range"|The label of the last item in the list of predefined ranges.|
|MonthLabel, YearLabel, HourLabel, MinuteLabel, SecondLabel, AmPmLabel|string|"Month", "Year", "Hour", "Minute", "Second", "AM/PM"|The names of the select boxes for screen readers.|
|DateFormat|string|CultureInfo.DateTimeFormat.ShortDatePattern|The format of the dates. It replaces the format of the culture.|
|Config|string|null|The name of the config that this picker uses.|
|ShowOnlyOneCalendar|bool|false|Shows one calendar in the picker, not two.|
|CloseOnOutsideClick|bool|true|Closes the picker when the user clicks outside it.|
|AutoAdjustCalendars|bool|true|Shows the months of the selected range when the picker opens.|
|PickerTemplate|`RenderFragment<DateRangePicker>`|null|The template that replaces the input.|
|ButtonsTemplate|`RenderFragment<DateRangePicker>`|null|The template that replaces the buttons.|
|DayTemplate|`RenderFragment<CalendarItem>`|null|The template for the content of a day cell.|
|Container|PickerContainer|null|The component that renders the popup in a different part of the page. Use it if a parent element of the input hides a part of the popup or moves it. Each picker must have its own container.|
|Inline|bool|false|Shows the picker as a part of the page, without an input and a popup.|
|ResetOnClear|bool|true|Sets the dates to null when the user clears the input.|
|TimePicker|bool|false|Adds select boxes to select the time.|
|TimePicker24Hour|bool|From the culture|Uses the 24-hour clock and removes the AM/PM select box.|
|TimePickerIncrement|int|1|The increment of the minutes in the select box. For example, with 30 the user can select only 0 or 30 minutes.|
|TimePickerSeconds|bool|false|Shows the seconds in the time picker.|
|InitialStartTime|TimeSpan|TimeSpan.Zero|The start time that the picker shows before the user selects a date.|
|InitialEndTime|TimeSpan|TimeSpan.FromDays(1).AddTicks(-1)|The end time that the picker shows before the user selects a date.|
|TimeEnabledFunction|`Func<DateTimeOffset?, Task<TimeSettings>>`|null|A function that returns the hours, minutes and seconds that the user can select.|
|FirstDayOfWeek|DayOfWeek?|From the culture|The first day of the week.|
|CustomDayNames|`List<string>`|null|The names of the seven days. They replace the names from the culture.|
|WeekAbbreviation|string|string.Empty|The heading of the column with the week numbers.|
|CustomParseFunction|DateParsingDelegate|null|A function that parses the text from the input.|
|Prerender|bool|true|Renders the HTML of the popup before the picker opens. If this option is off, the picker renders the popup when it opens for the first time.|
|Id|string|New Guid|The `id` attribute of the input.|
|Name|string|null|The `name` attribute of the input. In a config, it is the name of the config.|
|Attributes|`Dictionary<string, object>`|null|The attributes of the input. The picker collects all unknown attributes of the tag here.|

## Events

| Name | Type | Description |
|------|------|-------------|
|OnRangeSelect|DateRange|Occurs when the picker applies a new range, for example after a click on the apply button or on a predefined range.|
|OnOpened|void|Occurs when the picker opens.|
|OnClosed|void|Occurs when the picker closes.|
|OnCancel|bool|Occurs when the user cancels the selection. The value is `true` for the cancel button and `false` for a click outside the picker.|
|OnReset|void|Occurs when the user clears the dates.|
|OnMonthChanged|void|Occurs when the month of the left or right calendar changes.|
|OnMonthChangedAsync|Task|Occurs when the month of the left or right calendar changes. The handler gets a CancellationToken. Use this event to prepare the data for `CustomDateFunction`. The picker shows the loading state until the handler completes.|
|OnSelectionStart|DateTimeOffset|Occurs when the user selects the start date.|
|OnSelectionEnd|DateTimeOffset|Occurs when the user selects the end date, before the picker applies the range.|
|OnStartTimeChanged|TimeSpan|Occurs when the start time changes in the time picker.|
|OnEndTimeChanged|TimeSpan|Occurs when the end time changes in the time picker.|

## Methods

| Name |Description |
|------|------------|
|Open|Opens the popup.|
|Close|Closes the popup.|
|Toggle|Opens the popup if it is closed. Closes the popup if it is open.|
|Reset|Clears the dates.|
|virtual InvokeClickOutside|The script calls this method when the user clicks outside the picker. To change this behavior, override the method in a derived class. Add the `[JSInvokable]` attribute to the override. If not, the script cannot call it.|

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
>The Start and End properties use the local time zone. On Blazor Server, this is the time zone of the server. The current day is also the current day of the server.
>
>The Start property is the start of the selected day (dateTime.Date).
>
>The End property is the end of the selected day (dateTime.Date.AddDays(1).AddTicks(-1)).

## Changelog

### 6.4.0

New features:

1. You can operate the picker with the keyboard. The picker has ARIA roles, names and states.
2. You can change the colors with CSS variables. See [Colors](#colors).
3. If there is sufficient space only on the other side of the input, the popup opens on that side.
4. The package contains XML documentation and this readme. The package is compatible with trimming and AOT. The symbols of the package are also available.

Corrections:

1. Dates: In some time zones, the limits, the highlighted days and `MaxSpan` were incorrect by one day. The user could not select 01/01/0001 and 31/12/9999.
2. Dates in the input: The picker could not parse formats with dashes. In some cases, it did not apply `MinDate`, `MaxDate`, the span limits and the disabled days.
3. Time: On the same day, the end could be before the start. The cancel button did not restore the time. With a custom `TimeEnabledFunction`, some values were incorrect.
4. Popup: `Open`, `Close` and `Toggle` did not update the picker when code called them. The popup did not move when its size changed. A click on the input did not open the popup again if the input had the focus.
5. When Blazor removed a picker, its event listeners stayed in the browser and its popup stayed in `PickerContainer`.
6. When an asynchronous handler was slow or failed, a calendar could show days of different months or stay in the loading state. Week numbers caused an exception when a day function was asynchronous.
7. When the parent set a property to null, the second render caused an exception or removed the default value. For the properties that null can still remove, see [Use one config for all pickers](#use-one-config-for-all-pickers).
8. ISO week numbers were incorrect when the first day of the week was not Monday.
9. If `MinSpan` and `MaxSpan` were equal, the user could not select an end date in the calendar.
10. In `OnRangeSelect`, `ChosenLabel` could be the label of the previous range.
11. The days between the start date and the pointer stayed highlighted after the user selected a predefined range.
12. If `Id` changed while the popup was open, a click outside did not close the popup.
13. On a slow connection, the popup stayed open if the user left the input with the Tab key before the popup opened.
14. If the user selected new dates while a slow handler saved the previous dates, the picker mixed the two ranges.

Changes of behavior. Make sure that they do not cause problems in your application:

1. `ErrorBoundary` now catches the exceptions of your handlers for a click on a day and for a change of the month, year or time. Before, these exceptions were lost. If there is no `ErrorBoundary`, such an exception ends the circuit on Blazor Server, and WebAssembly shows the error message of the page.
2. The culture of a config is now the current culture of the user. Before, it was the culture of the application at startup. To always use the same culture, set `Culture` in the config.
3. If a picker has no `Config`, it uses the config that has no name.
4. If `SingleDatePicker` is on, `OnSelectionStart` occurs for each selected date, and `OnSelectionEnd` does not occur.
5. If the month changes again before the first change is completed, `OnMonthChanged` occurs only for the last month.
6. The picker ignores a disabled date in the input.
7. If the selected dates do not match one of the `Ranges`, `ChosenLabel` is "Custom Range".
8. When the user moves the focus out of the picker with the Tab key, the picker closes in the same way as after a click outside it. If the focus is in the input or in the open popup, the Escape key closes the picker, and the page does not get this key.
9. The picker implements `IAsyncDisposable`. If a derived class has its own `DisposeAsync`, it must call `base.DisposeAsync()`.
10. The picker does not use `DayTemplate` for the cells before 01/01/0001 and after 31/12/9999.
11. If `TimePickerSeconds` is off, the time that the user selects has zero seconds. The only exception is 23:59 for the end date, which means the end of the day.
12. The picker has new parameters: `MonthLabel`, `YearLabel`, `HourLabel`, `MinuteLabel`, `SecondLabel` and `AmPmLabel`. If a derived class has its own parameter with one of these names, Blazor throws an exception. Give the parameter of the derived class a different name.
13. The `Name` parameter now sets the `name` attribute of the input. Thus, a form can send the text of the input. The `Name` property does not contain the name of the config. If you set `Name` in the object of a config, `Config` can find it.
14. `OnEndTimeChanged` also occurs when a new start time moves the end time. If `SingleDatePicker` is on, the two times are always the same.
15. The picker uses the time of `StartDate` and `EndDate` from the config. Before, it ignored this time.
16. If there is no selected date and the current month is outside the limits, the picker shows the nearest month in the limits.
17. If the parent renders and passes `Visible="false"` again, an open popup stays open.
18. `OnClosed` occurs immediately after the popup is hidden. It does not wait for asynchronous day functions.
19. The picker calls more functions of its script: `removeListeners` when the popup closes, and `addKeyboard` for an inline picker. If your tests use bUnit in strict mode, add these calls. The HTML also has new attributes, thus update your snapshots.
20. If `TimePicker` is on, `MinSpan` and `MaxSpan` also apply to the time. See [Important information](#important-information). Because of this, the user can select more days than before.
21. The user cannot select a day while the picker shows the loading state.
22. If the focus leaves the input before the popup opens, the popup does not open. This does not apply if `CloseOnOutsideClick` is off.
23. If a picker sets `Culture`, the picker now uses `DateFormat`, `FirstDayOfWeek` and `TimePicker24Hour` from the config. Before, the values of the culture replaced them. To use different values in one picker, set these properties in the picker.
24. A time that the user types in the input is now a local time. Before, its offset was zero. Thus, the UTC value of the date is different.
25. For some cultures, for example ko-KR and zh-TW, the default is now the 12-hour clock. If you use `TimeEnabledFunction` with hours from 0 to 23, set `TimePicker24Hour` to `true`.

### 6.3.0

1. Added support for net11. The net10 dependencies are now release versions.
2. In some time zones, the month arrows did not change the month or moved by two months. This is corrected.
3. When `Culture` was a parameter, the picker used the incorrect clock (12-hour or 24-hour). This is corrected. If you set `TimePicker24Hour` only because of this problem, you can remove it.
4. When only `MinSpan` or `MaxSpan` was set, the picker ignored a range from the input. This is corrected.

### 6.2.0

1. Corrected the behavior of the calendars with MaxDate (#115)
2. Added support for net10

### 6.1.0

1. Added the OnStartTimeChanged and OnEndTimeChanged events (#112)

### 6.0.0

1. Source generators replace reflection. The library is now compatible with NativeAOT
2. Corrected a NullReferenceException when SingleDatePicker is `null` (#111)

### 5.4.0

1. Added the CustomParseFunction callback (#108)
2. Added support for net9

### 5.3.0

1. TimePicker24Hour did not operate in the left calendar. This is corrected (#104)

### 5.2.0

1. Corrected a problem with the cache of clickAndPositionHandler.js (#96)

### 5.1.0

1. Corrected a problem with clickAndPositionHandler.js (#96, #97)

### 5.0.0

1. Removed inline styles to make the component compatible with CSP (#95)
2. The picker now waits for the change handlers before it closes (#91)
3. The component now uses CSS isolation and JavaScript isolation. Links to the script and to the CSS file in _Host.cshtml are not necessary (#66)
4. Removed support for .NET Core 3.1 and .NET 5

### 4.5.0

1. Added support for net8
2. Corrected an incorrect value of TimePicker24Hour (#90)
3. The picker can show two calendars when the user selects a single date (#87)

### 4.4.0

1. You can change the culture after the first render (#89)
2. Added support for net8 RC1

### 4.3.0

1. Updated to net7

### 4.2.0

1. Corrected the selection of one day as a range when TimePicker is on
2. Corrected predefined date ranges with time
3. The `ChosenLabel` property is now public
4. Added support for net7

### 4.1.0

1. Corrected a problem with the selection of the months (#69)
2. Corrected problems with the dates 01/01/0001 and 31/12/9999

### 4.0.0

1. Updated to .NET 6
2. Corrected a problem with DateTime.MinValue and DateTime.MaxValue (#65)

### 3.6.0

1. AutoApply is off when TimePicker is on (#57)

### 3.5.0

1. Added the time picker
2. Added the Prerender property. If it is off, the picker renders the popup only after a click on the input (#52)

### 3.4.0

1. Added support for net6

### 3.3.0

1. Corrected a problem with the selection of the month and the year (#45)

### 3.2.0

1. The user can clear the input to reset the picker (#42)
2. Added the `ResetOnClear` property
3. Added the `OnReset` event
4. Added the `Reset` method

###  2.13.0

1. You can change the `id` attribute of the input (#41)

###  2.12.0

1. Added the `OnSelectionEnd` event
2. Added a demo that shows how to replace the click handlers of the days
3. Some internal members are now public. You can use them to customize the picker

### 2.11.0

1. Corrected a problem with the month and year select boxes (#34, #35)

### 2.10.0

1. Added the `DayTemplate` property to customize the day cells

2. Updated the demo applications and added new examples

### 2.9.0

1. Corrected a problem with the two-way binding of the dates (#32)
2. Corrected a problem with the selection of the range label
3. Corrected a problem with the selection of a single date
4. The `OnSelectionStart` event now returns the selected start date

### 2.8.0

1. Added the OnSelectionStart event (#29)
2. Added the MinSpan property (#29)

### 2.7.0

1. Breaking change! The type of CustomDateFunction was `Func<DateTimeOffset, bool>` and is now `Func<DateTimeOffset, object>`. The function can return `string`, `bool`, `Task<string>` or `Task<bool>`.
2. Added the OnMonthChangedAsync event. The picker shows the loading state until the handler completes.
3. Corrected a problem with the compilerconfig.json file (#27).

### 2.6.0

1. Added the inline mode. See the `Inline` property and the demo application (#20)

### 2.5.0

1. Added the `OnMonthChanged` event (#19)

### 2.4.0

1. Added the `ButtonsTemplate` property to customize the buttons (#17)

### 2.3.0

1. Corrected a problem with the selection of the month in the calendars (#14).
2. Added the AutoAdjustCalendars property.
3. The LeftCalendar and RightCalendar properties are now public. You can use them to select the months.
4. Corrected a problem with the FirstDayOfWeek property when the first day is not Sunday or Monday.

### 2.2.0

1. Improved the performance of the JavaScript handler for clicks outside the picker.

### 2.1.0

1. Added the OnCancel event.

### 2.0.0

1. Added support for .NET Core 3.1.0
2. In Blazor WebAssembly, you must add the static assets of the library manually

In .NET Core 3.0.0 projects, use version 1.\*.\*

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

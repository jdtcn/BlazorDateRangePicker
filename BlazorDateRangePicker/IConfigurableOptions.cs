/**
* @author: Sergey Zaikin zaikinsr@yandex.ru
* @copyright: Copyright (c) 2019 Sergey Zaikin. All rights reserved.
* @license: Licensed under the MIT license. See http://www.opensource.org/licenses/mit-license.php
*/

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using static BlazorDateRangePicker.DateRangePicker;

namespace BlazorDateRangePicker
{
    internal interface IConfigurableOptions
    {
        /// <summary>
        /// In a config: the unique name of the config. See the Config parameter of the picker.
        /// In a picker: the name attribute of the input.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// The attributes of the input. The picker collects all unknown attributes of the tag here.
        /// </summary>
        public Dictionary<string, object> Attributes { get; set; }

        /// <summary>
        /// The predefined date ranges that the user can select. The key is the label of the range.
        /// </summary>
        public Dictionary<string, DateRange> Ranges { get; set; }

        /// <summary>
        /// Hides the apply and cancel buttons. The picker applies the new range immediately after the user clicks two dates.
        /// </summary>
        public bool? AutoApply { get; set; }

        /// <summary>
        /// Shows one calendar to select one date, not a range. The start date and the end date are then the same date.
        /// </summary>
        public bool? SingleDatePicker { get; set; }

        /// <summary>
        /// Shows one calendar in the picker, not two.
        /// </summary>
        public bool? ShowOnlyOneCalendar { get; set; }

        /// <summary>
        /// Always shows the calendars together with the predefined ranges.
        /// If this option is off, the picker shows the calendars only after the user clicks "Custom Range".
        /// </summary>
        public bool? AlwaysShowCalendars { get; set; }

        /// <summary>
        /// The CSS classes of the apply button and the cancel button.
        /// </summary>
        public string ButtonClasses { get; set; }

        /// <summary>
        /// The CSS classes of the apply button only.
        /// </summary>
        public string ApplyButtonClasses { get; set; }

        /// <summary>
        /// The CSS classes of the cancel button only.
        /// </summary>
        public string CancelButtonClasses { get; set; }

        /// <summary>
        /// The text of the apply button.
        /// </summary>
        public string ApplyLabel { get; set; }

        /// <summary>
        /// The text of the cancel button.
        /// </summary>
        public string CancelLabel { get; set; }

        /// <summary>
        /// The label of the last item in the list of predefined ranges.
        /// </summary>
        public string CustomRangeLabel { get; set; }

        /// <summary>
        /// The name of the month select box for screen readers. The default is "Month".
        /// </summary>
        public string MonthLabel { get; set; }

        /// <summary>
        /// The name of the year select box for screen readers. The default is "Year".
        /// </summary>
        public string YearLabel { get; set; }

        /// <summary>
        /// The name of the hour select box for screen readers. The default is "Hour".
        /// </summary>
        public string HourLabel { get; set; }

        /// <summary>
        /// The name of the minute select box for screen readers. The default is "Minute".
        /// </summary>
        public string MinuteLabel { get; set; }

        /// <summary>
        /// The name of the second select box for screen readers. The default is "Second".
        /// </summary>
        public string SecondLabel { get; set; }

        /// <summary>
        /// The name of the AM/PM select box for screen readers. The default is "AM/PM".
        /// </summary>
        public string AmPmLabel { get; set; }

        /// <summary>
        /// The start date of the initial range.
        /// </summary>
        public DateTimeOffset? StartDate { get; set; }

        /// <summary>
        /// The end date of the initial range.
        /// </summary>
        public DateTimeOffset? EndDate { get; set; }

        /// <summary>
        /// The format of the dates. The default is Culture.DateTimeFormat.ShortDatePattern.
        /// </summary>
        public string DateFormat { get; set; }

        /// <summary>
        /// Shows the week numbers of the culture at the start of each week.
        /// </summary>
        public bool? ShowWeekNumbers { get; set; }

        /// <summary>
        /// Shows the ISO week numbers at the start of each week.
        /// </summary>
        public bool? ShowISOWeekNumbers { get; set; }

        /// <summary>
        /// The two calendars always show two consecutive months, for example January and February. The arrows move the two calendars together.
        /// If this option is off, each calendar can show any month.
        /// </summary>
        public bool? LinkedCalendars { get; set; }

        /// <summary>
        /// Shows the year and month select boxes above the calendars.
        /// </summary>
        public bool? ShowDropdowns { get; set; }

        /// <summary>
        /// Shows "Custom Range" at the end of the list of predefined ranges.
        /// This item is active when the selected dates do not match a predefined range. A click on it shows the calendars.
        /// </summary>
        public bool? ShowCustomRangeLabel { get; set; }

        /// <summary>
        /// Shows the picker as a part of the page, without an input and a popup.
        /// </summary>
        public bool? Inline { get; set; }

        /// <summary>
        /// Closes the picker when the user clicks outside it.
        /// </summary>
        public bool? CloseOnOutsideClick { get; set; }

        /// <summary>
        /// Shows the months of the selected range when the picker opens.
        /// </summary>
        public bool? AutoAdjustCalendars { get; set; }

        /// <summary>
        /// The culture of the dates and the text. The default is CultureInfo.CurrentCulture.
        /// </summary>
        public CultureInfo Culture { get; set; }

        /// <summary>
        /// The heading of the column with the week numbers.
        /// </summary>
        public string WeekAbbreviation { get; set; }

        /// <summary>
        /// The first day of the week.
        /// </summary>
        public DayOfWeek? FirstDayOfWeek { get; set; }

        /// <summary>
        /// The first date that the user can select. If the value is null, there is no minimum date.
        /// </summary>
        public DateTimeOffset? MinDate { get; set; }

        /// <summary>
        /// The last date that the user can select. If the value is null, there is no maximum date.
        /// </summary>
        public DateTimeOffset? MaxDate { get; set; }

        /// <summary>
        /// The maximum time between the start date and the end date. If the value is null, there is no limit.
        /// </summary>
        public TimeSpan? MaxSpan { get; set; }

        /// <summary>
        /// The minimum time between the start date and the end date. If the value is null, there is no limit.
        /// </summary>
        public TimeSpan? MinSpan { get; set; }

        /// <summary>
        /// The horizontal position of the popup: aligned with the left side, the right side or the center of the input.
        /// </summary>
        public SideType? Opens { get; set; }

        /// <summary>
        /// The vertical position of the popup: below the input (default) or above it.
        /// </summary>
        public DropsType? Drops { get; set; }

        /// <summary>
        /// The picker calls this function for each date before it shows the calendars.
        /// The function returns true if the user can select the date.
        /// </summary>
        public Func<DateTimeOffset, bool> DaysEnabledFunction { get; set; }

        /// <summary>
        /// The picker calls this asynchronous function for each date before it shows the calendars.
        /// The function returns true if the user can select the date.
        /// </summary>
        public Func<DateTimeOffset, Task<bool>> DaysEnabledFunctionAsync { get; set; }

        /// <summary>
        /// The CSS class of a calendar cell for which <seealso cref="CustomDateFunction"/> returns true.
        /// </summary>
        public string CustomDateClass { get; set; }

        /// <summary>
        /// The picker calls this function for each date before it shows the calendars.
        /// If the function returns true, the cell gets the class from <seealso cref="CustomDateClass"/>.
        /// If the function returns a string, the cell gets this string as a CSS class.
        /// The function can also return a task with one of these values.
        /// </summary>
        public Func<DateTimeOffset, object> CustomDateFunction { get; set; }

        /// <summary>
        /// Sets the dates to null when the user clears the input.
        /// </summary>
        public bool? ResetOnClear { get; set; }

        /// <summary>
        /// Adds select boxes to select the time.
        /// </summary>
        public bool? TimePicker { get; set; }

        /// <summary>
        /// Uses the 24-hour clock and removes the AM/PM select box.
        /// </summary>
        public bool? TimePicker24Hour { get; set; }

        /// <summary>
        /// The increment of the minutes in the select box. For example, with 30 the user can select only 0 or 30 minutes.
        /// </summary>
        public int? TimePickerIncrement { get; set; }

        /// <summary>
        /// Shows the seconds in the time picker.
        /// </summary>
        public bool? TimePickerSeconds { get; set; }

        /// <summary>
        /// The start time that the picker shows before the user selects a date.
        /// </summary>
        public TimeSpan? InitialStartTime { get; set; }

        /// <summary>
        /// The end time that the picker shows before the user selects a date.
        /// </summary>
        public TimeSpan? InitialEndTime { get; set; }

        /// <summary>
        /// Renders the HTML of the popup before the picker opens.
        /// </summary>
        public bool? Prerender { get; set; }

        /// <summary>
        /// The names of the seven days. They replace the names from the culture.
        /// </summary>
        public List<string> CustomDayNames { get; set; }

        /// <summary>
        /// A function that parses the text from the input.
        /// </summary>
        public DateParsingDelegate CustomParseFunction { get; set; }

        /// <summary>
        /// A function that returns the hours, minutes and seconds that the user can select.
        /// </summary>
        public Func<DateTimeOffset?, Task<TimeSettings>> TimeEnabledFunction { get; set; }
    }
}

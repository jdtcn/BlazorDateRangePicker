/**
* @author: Sergey Zaikin zaikinsr@yandex.ru
* @copyright: Copyright (c) 2019 Sergey Zaikin. All rights reserved.
* @license: Licensed under the MIT license. See http://www.opensource.org/licenses/mit-license.php
*/

using System;
using System.Linq;
using System.Globalization;
using System.Threading.Tasks;
using System.Collections.Generic;
using Microsoft.AspNetCore.Components;

namespace BlazorDateRangePicker
{
    public partial class Calendar : ComponentBase
    {

        [CascadingParameter] public DateRangePicker Picker { get; set; }
        [Parameter] public CalendarType CalendarData { get; set; }
        [Parameter] public List<string> CustomDayNames { get; set; }

        [Parameter] public SideType? Side { get; set; }
        [Parameter] public EventCallback<DateTimeOffset> OnMonthChanged { get; set; }
        [Parameter] public EventCallback<DateTimeOffset> OnClickDate { get; set; }
        [Parameter] public EventCallback<DateTimeOffset> OnHoverDate { get; set; }

        private int MinYear => Picker.MinDate?.Year ?? 1950;
        private int MaxYear => Picker.MaxDate?.Year ?? DateTime.Now.AddYears(50).Year;

        private int CurrentMonth
        {
            get => CalendarData.Month.Month;
            set => Picker.Observe(MonthSelected(value));
        }

        private int CurrentYear
        {
            get => CalendarData.Month.Year;
            set => Picker.Observe(YearSelected(value));
        }

        private bool PrevBtnVisible =>
            (!Picker.MinDate.HasValue || Picker.MinDate.Value.Date < CalendarData.FirstDay.Date)
            && CalendarData.FirstDay.Date > DateTime.MinValue.Date
            && (Picker.LinkedCalendars != true || Side == SideType.Left);
        private bool NextBtnVisible =>
            (!Picker.MaxDate.HasValue || Picker.MaxDate.Value.Date > CalendarData.LastDay.Date)
            && CalendarData.LastDay.Date < DateTime.MaxValue.Date
            && (Picker.LinkedCalendars != true || Side == SideType.Right || Picker.ShowOnlyOneCalendar == true);

        private List<string> DayNames => GetDayNames();

        private List<string> GetDayNames()
        {
            if (CustomDayNames?.Count == 7) return CustomDayNames;

            var dayNames = Picker.Culture.DateTimeFormat.ShortestDayNames.ToList();
            var firstDayNumber = (int)Picker.FirstDayOfWeek;
            if (firstDayNumber > 0)
            {
                for (int i = 0; i < firstDayNumber; i++)
                {
                    var item = dayNames[0];
                    dayNames.Insert(dayNames.Count, item);
                    dayNames.RemoveAt(0);
                }
            }
            return dayNames;
        }

        private Task PreviousMonth(bool enabled)
        {
            if (!enabled) return Task.CompletedTask;
            return OnMonthChanged.InvokeAsync(AddMonths(-1));
        }

        private Task NextMonth(bool enabled)
        {
            if (!enabled) return Task.CompletedTask;
            return OnMonthChanged.InvokeAsync(AddMonths(1));
        }

        /// <summary>
        /// Counts from the month on the screen. The UTC offset of the date has no effect.
        /// </summary>
        private DateTimeOffset AddMonths(int months) =>
            new DateTimeOffset(CalendarData.Month.DateTime, TimeSpan.Zero).AddMonths(months);

        private string MonthName(int offset)
        {
            var month = AddMonths(offset);
            return $"{Picker.Culture.DateTimeFormat.GetMonthName(month.Month)} {month.Year}";
        }

        /// <summary>
        /// The cells show Gregorian days. If the culture has a different default calendar, its long date is a different date.
        /// Also, that calendar does not support all days.
        /// </summary>
        private string DayLabel(DateTimeOffset day)
        {
            var format = Picker.Culture.DateTimeFormat;
            return format.Calendar is GregorianCalendar
                ? day.ToString("D", Picker.Culture)
                : $"{format.GetDayName(day.DayOfWeek)}, {day.Day} {format.GetMonthName(day.Month)} {day.Year}";
        }

        private bool IsSelected(CalendarItem item) =>
            item.Day.Date == Picker.TStartDate?.Date
            || (item.Day.Date > Picker.TStartDate?.Date && item.Day.Date <= Picker.TEndDate?.Date);

        /// <summary>
        /// Returns the day that gets the focus when the user moves into the calendar with the Tab key.
        /// </summary>
        private CalendarItem GetTabStop()
        {
            var days = CalendarData.Calendar.SelectMany(row => row)
                .Where(d => !d.OutOfRange && d.Day.Month == CalendarData.Month.Month).ToList();

            return days.Find(d => d.Day.Date == Picker.TStartDate?.Date)
                ?? days.Find(d => d.Day.Date == Picker.TEndDate?.Date)
                ?? days.Find(d => d.Day.Date == DateTime.Today)
                ?? days.Find(d => !d.Disabled)
                ?? days.FirstOrDefault();
        }

        private Task MonthSelected(int month)
        {
            var d = CalendarData.Month;
            return OnMonthChanged.InvokeAsync(new DateTime(d.Year, month, 1, 12, 0, 0));
        }

        private Task YearSelected(int year)
        {
            var d = CalendarData.Month;
            var newMonth = new DateTimeOffset(year, d.Month, 1, 12, 0, 0, d.Offset);
            if (newMonth > Picker.MaxDate) newMonth = Picker.MaxDate.Value;
            else if (newMonth < Picker.MinDate) newMonth = Picker.MinDate.Value;
            return OnMonthChanged.InvokeAsync(newMonth);
        }

        private Task ClickDate(CalendarItem dt)
        {
            // While the picker loads a month, it shows all days as disabled.
            if (dt.Disabled || Picker.Loading) return Task.CompletedTask;
            return OnClickDate.InvokeAsync(dt.Day);
        }

        private Task OnMouseOverDate(DateTimeOffset date)
        {
            // Highlight the range only while the user selects it.
            if (!Picker.TEndDate.HasValue && Picker.HoverDate != date)
            {
                return OnHoverDate.InvokeAsync(date);
            }
            return Task.CompletedTask;
        }

        private int GetWeekOfYear(DateTime time)
        {
            var weekRule = Picker.Culture.DateTimeFormat.CalendarWeekRule;
            var firstDayOfWeek = CalendarData.FirstDayOfWeek;
            return Picker.Culture.DateTimeFormat.Calendar.GetWeekOfYear(time, weekRule, firstDayOfWeek);
        }

        /// <summary>
        /// A row can start on any day and contain days of two ISO weeks. The Thursday is in the week that has the most days of the row.
        /// </summary>
        private static int? GetIsoWeek(List<CalendarItem> row)
        {
            var days = row.Where(d => !d.OutOfRange).ToList();
            var day = days.Find(d => d.Day.DayOfWeek == DayOfWeek.Thursday) ?? days.FirstOrDefault();
            return day == null ? null : ISOWeek.GetWeekOfYear(day.Day.DateTime);
        }
    }
}

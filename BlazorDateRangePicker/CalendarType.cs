/**
* author: Sergey Zaikin zaikinsr@yandex.ru
* copyright: Copyright (c) 2019 Sergey Zaikin. All rights reserved.
* license: Licensed under the MIT license. See http://www.opensource.org/licenses/mit-license.php
*/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BlazorDateRangePicker
{
    public class CalendarType
    {
        private int DaysInMonth => DateTime.DaysInMonth(Month.Year, Month.Month);
        private DayOfWeek DayOfWeek => FirstDay.DayOfWeek;
        internal DayOfWeek FirstDayOfWeek { get; set; }

        internal SideType Side { get; private set; }

        internal DateTimeOffset FirstDay => new(Month.Year, Month.Month, 1, 0, 0, 0, TimeSpan.Zero);
        internal DateTimeOffset LastDay => new DateTime(Month.Year, Month.Month, DaysInMonth);

        public DateTimeOffset Month { get; private set; } = DateTime.Today;

        public List<List<CalendarItem>> Calendar { get; set; } = [];
        private DateRangePicker Picker { get; set; }

        public CalendarType(DateRangePicker picker, SideType side)
        {
            Picker = picker;
            Side = side;
            FirstDayOfWeek = Picker.FirstDayOfWeek.Value;
        }

        public async Task ChangeMonth(DateTimeOffset month)
        {
            SetMonth(month);
            await CalculateCalendar();
        }

        internal void SetMonth(DateTimeOffset month) => Month = month;

        public async Task CalculateCalendar()
        {
            var version = Layout();
            var month = Month;

            foreach (var item in Calendar.SelectMany(row => row).ToList())
            {
                if (item.OutOfRange) continue;

                await UpdateCellClasses(item, month, version);
                if (version != _version) return;
            }
        }

        // Number of the latest calculation. User functions may be asynchronous,
        // a calculation that is no longer the latest must not touch the cells.
        private int _version;

        /// <summary>
        /// Puts the dates of the month into the cells without waiting for user functions,
        /// so that the calendar can be rendered at any moment. Stops the calculation in progress.
        /// </summary>
        internal int Layout()
        {
            var calendar = Calendar ??= [];
            for (var i = calendar.Count; i < 6; i++)
            {
                calendar.Add([]);
            }

            var startDayOffset = (int)FirstDayOfWeek - (int)DayOfWeek;
            if (startDayOffset > 0) startDayOffset -= 7;
            if (DayOfWeek == FirstDayOfWeek) startDayOffset = -7;

            int col = 0, row = 0;
            for (var i = 0; i < 42; i++, col++)
            {
                if (i > 0 && col % 7 == 0)
                {
                    col = 0;
                    row++;
                }

                if (calendar[row].Count <= col)
                    calendar[row].Add(new CalendarItem { Side = Side });

                var outOfRange =
                    (Month.Year == 1 && Month.Month == 1 && startDayOffset + i < 0) ||
                    (Month.Year == 9999 && Month.Month == 12 && startDayOffset + i >= DaysInMonth);

                calendar[row][col].OutOfRange = outOfRange;

                if (outOfRange)
                {
                    continue;
                }

                var day = new DateTimeOffset(Month.Year, Month.Month, 1, 12, 0, 0, TimeSpan.Zero).AddDays(startDayOffset + i);
                if (calendar[row][col].Day != day)
                {
                    calendar[row][col].Day = day;
                    // Not selectable until the user functions have answered for the new date
                    calendar[row][col].Disabled = true;
                    calendar[row][col].ClassNames = "disabled";
                }
            }

            return ++_version;
        }

        private async Task UpdateCellClasses(CalendarItem day, DateTimeOffset month, int version)
        {
            var classes = new List<string>();
            var disabled = false;
            var dt = day.Day;
            // Highlight today's date
            if (dt.Date == DateTime.Today)
            { classes.Add("today"); }

            // Highlight weekends
            if (dt.DayOfWeek == DayOfWeek.Saturday || dt.DayOfWeek == DayOfWeek.Sunday)
            { classes.Add("weekend"); }

            // Grey out the dates in other months displayed at beginning and end of this calendar
            if (dt.Month != month.Month)
            {
                classes.Add("off");
                classes.Add("ends");
            }
            // Don't allow selection of dates before the minimum date
            if (Picker.MinDate.HasValue && dt.Date < Picker.MinDate.Value.Date)
            {
                classes.Add("off");
                classes.Add("disabled");
                disabled = true;
            }
            // Don't allow selection of dates after the maximum date
            if (Picker.MaxDate.HasValue && dt.Date > Picker.MaxDate.Value.Date)
            {
                classes.Add("off");
                classes.Add("disabled");
                disabled = true;
            }

            // The end date is being selected: apply the span limits
            var (tooClose, tooFar) = Picker.TEndDate == null && Picker.TStartDate.HasValue
                ? CheckSpan(dt.Date, Picker.TStartDate.Value.DateTime)
                : (false, false);

            if (tooClose)
            {
                classes.Add("disabled");
                disabled = true;
            }

            if (tooFar)
            {
                classes.Add("off");
                classes.Add("disabled");
                disabled = true;
            }

            // Don't allow selection of date if a custom function decides it's invalid
            if (await IsDayDisabled(dt))
            {
                classes.Add("disabled");
                disabled = true;
            }

            // Highlight the currently selected start date
            if (dt.Date == Picker.TStartDate?.Date)
            {
                classes.Add("active");
                classes.Add("start-date");
            }

            // Highlight the currently selected end date
            if (dt.Date == Picker.TEndDate?.Date)
            {
                classes.Add("active");
                classes.Add("end-date");
            }

            // Highlight dates in-between the selected dates
            if (dt.Date >= Picker.TStartDate?.Date && dt.Date <= Picker.TEndDate?.Date)
            {
                classes.Add("in-range");
            }

            // Apply custom classes for this date
            if (Picker.CustomDateFunction != null)
            {
                classes.Add(await GetCustomDateClass(dt));
            }

            // Highlight dates in-between the selected dates when hover
            if ((dt.Date >= Picker.TStartDate?.Date && dt.Date < Picker.HoverDate?.Date) || dt.Date == Picker.HoverDate?.Date)
            {
                classes.Add("in-range");
            }

            if (!disabled)
            {
                classes.Add("available");
            }

            if (version != _version) return;

            day.Disabled = disabled;
            day.ClassNames = string.Join(" ", classes.Distinct());
        }

        /// <summary>
        /// Compares wall clock values, the UTC offset must not move the limits.
        /// The time of the end date is not known yet: noon stands for the day,
        /// the start day itself is available if any time left in it is far enough.
        /// </summary>
        private (bool tooClose, bool tooFar) CheckSpan(DateTime day, DateTime start)
        {
            if (day < start.Date) return (false, false);
            if (day == start.Date) return (Picker.MinSpan >= TimeSpan.FromDays(1) - start.TimeOfDay, false);

            var span = day.AddHours(12) - start;
            return (span < Picker.MinSpan, span > Picker.MaxSpan);
        }

        internal async Task<bool> IsDayDisabled(DateTimeOffset date)
        {
            if (Picker.DaysEnabledFunction != null)
            {
                return !Picker.DaysEnabledFunction(date);
            }
            else if (Picker.DaysEnabledFunctionAsync != null)
            {
                return !await Picker.DaysEnabledFunctionAsync(date);
            }
            return false;
        }

        private async Task<string> GetCustomDateClass(DateTimeOffset date)
        {
            if (Picker.CustomDateFunction == null) return string.Empty;

            var customFunctionResult = Picker.CustomDateFunction(date);
            return customFunctionResult switch
            {
                string className => className ?? string.Empty,
                bool addName => addName ? Picker.CustomDateClass ?? string.Empty : string.Empty,
                Task<string> task => await task,
                Task<bool> task => await task ? Picker.CustomDateClass ?? string.Empty : string.Empty,
                Task<object> task => await task switch
                {
                    string className => className ?? string.Empty,
                    bool addName => addName ? Picker.CustomDateClass ?? string.Empty : string.Empty,
                    _ => string.Empty
                },
                _ => string.Empty
            };
        }
    }

    public class CalendarItem
    {
        public SideType Side { get; set; }
        public DateTimeOffset Day { get; set; }
        public Action Hover { get; set; }
        public Action Click { get; set; }
        public string ClassNames { get; set; }
        public bool Disabled { get; set; }
        public bool OutOfRange { get; set; }
    }
}

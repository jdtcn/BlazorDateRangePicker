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
            Layout();
            var month = Month;
            var layout = _layout;
            var current = ++_newest;
            if (_oldest == 0) _oldest = current;

            bool IsActive() => layout == _layout && (current == _newest || current == _oldest);

            try
            {
                foreach (var item in Calendar.SelectMany(row => row).ToList())
                {
                    if (item.OutOfRange) continue;

                    await UpdateCellClasses(item, month, current, IsActive);
                    if (!IsActive()) return;
                }
            }
            finally
            {
                // The newest calculation makes the older ones unnecessary. If the oldest one completes first, protect the newest one.
                if (current == _newest) _oldest = 0;
                else if (current == _oldest) _oldest = _newest;
            }
        }

        // User functions can be asynchronous. Thus, a new calculation can start before the previous one completes.
        // Only the newest and the oldest calculation continue. The oldest one must complete.
        // If not, a parent that renders frequently always stops the calculation, and the new days stay disabled.
        // If the days change, all calculations in progress stop.
        private int _newest;
        private int _oldest;
        private int _layout;

        /// <summary>
        /// Puts the dates of the month into the cells and does not wait for user functions.
        /// After this call, Blazor can render the calendar at any time.
        /// </summary>
        internal void Layout()
        {
            var calendar = Calendar ??= [];
            for (var i = calendar.Count; i < 6; i++)
            {
                calendar.Add([]);
            }

            var startDayOffset = (int)FirstDayOfWeek - (int)DayOfWeek;
            if (startDayOffset > 0) startDayOffset -= 7;
            if (DayOfWeek == FirstDayOfWeek) startDayOffset = -7;

            var changed = false;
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
                    // The user cannot select the new date before the user functions return a result.
                    calendar[row][col].Disabled = true;
                    calendar[row][col].ClassNames = "disabled";
                    changed = true;
                }
            }

            if (changed)
            {
                _layout++;
                _oldest = 0;
            }
        }

        private async Task UpdateCellClasses(CalendarItem day, DateTimeOffset month, int calculation, Func<bool> isActive)
        {
            var classes = new List<string>();
            var disabled = false;
            var dt = day.Day;
            // Highlight the current date.
            if (dt.Date == DateTime.Today)
            { classes.Add("today"); }

            // Highlight the weekends.
            if (dt.DayOfWeek == DayOfWeek.Saturday || dt.DayOfWeek == DayOfWeek.Sunday)
            { classes.Add("weekend"); }

            // Show the dates of the adjacent months in grey.
            if (dt.Month != month.Month)
            {
                classes.Add("off");
                classes.Add("ends");
            }
            // Disable the dates before the minimum date.
            if (Picker.MinDate.HasValue && dt.Date < Picker.MinDate.Value.Date)
            {
                classes.Add("off");
                classes.Add("disabled");
                disabled = true;
            }
            // Disable the dates after the maximum date.
            if (Picker.MaxDate.HasValue && dt.Date > Picker.MaxDate.Value.Date)
            {
                classes.Add("off");
                classes.Add("disabled");
                disabled = true;
            }

            // The user selects the end date now. Apply the span limits.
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

            // Disable the date if a user function returns false.
            if (await IsDayDisabled(dt))
            {
                classes.Add("disabled");
                disabled = true;
            }

            // Highlight the selected start date.
            if (dt.Date == Picker.TStartDate?.Date)
            {
                classes.Add("active");
                classes.Add("start-date");
            }

            // Highlight the selected end date.
            if (dt.Date == Picker.TEndDate?.Date)
            {
                classes.Add("active");
                classes.Add("end-date");
            }

            // Highlight the dates between the selected dates.
            if (dt.Date >= Picker.TStartDate?.Date && dt.Date <= Picker.TEndDate?.Date)
            {
                classes.Add("in-range");
            }

            // Add the custom classes of this date.
            if (Picker.CustomDateFunction != null)
            {
                classes.Add(await GetCustomDateClass(dt));
            }

            // Highlight the dates between the start date and the date under the pointer.
            var hoverDate = Picker.TEndDate == null ? Picker.HoverDate?.Date : null;
            if ((dt.Date >= Picker.TStartDate?.Date && dt.Date < hoverDate) || dt.Date == hoverDate)
            {
                classes.Add("in-range");
            }

            if (!disabled)
            {
                classes.Add("available");
            }

            // Do not replace the result of a newer calculation.
            if (!isActive() || day.Calculation > calculation) return;

            day.Calculation = calculation;
            day.Disabled = disabled;
            day.ClassNames = string.Join(" ", classes.Distinct());
        }

        /// <summary>
        /// Compares local times without the UTC offset, because the offset must not move the limits.
        /// With the time picker, the user can select a day if the spans permit a time of this day. The picker then moves the end to this time.
        /// Without the time picker, noon represents the day.
        /// If the two spans are almost equal, it is possible that no day is in them. Then the user can select the last day in the maximum span.
        /// </summary>
        private (bool tooClose, bool tooFar) CheckSpan(DateTime day, DateTime start)
        {
            if (day < start.Date) return (false, false);

            if (Picker.TimePicker == true)
            {
                var toDay = day - start;
                // Midnight is not sufficient to make a day available. But if the spans are equal, it can be the only permitted time.
                var onlyMidnight = toDay == Picker.MaxSpan && Picker.MinSpan != Picker.MaxSpan;
                return (toDay + TimeSpan.FromDays(1) <= Picker.MinSpan, day > start.Date && (toDay > Picker.MaxSpan || onlyMidnight));
            }

            var span = day.AddHours(12) - start;
            var isStartDay = day == start.Date;
            var tooClose = isStartDay ? Picker.MinSpan >= TimeSpan.FromDays(1) - start.TimeOfDay : span < Picker.MinSpan;
            var isLastDay = Picker.MinSpan <= Picker.MaxSpan && span + TimeSpan.FromDays(1) > Picker.MaxSpan;

            return (tooClose && !isLastDay, !isStartDay && span > Picker.MaxSpan);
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

        /// <summary>
        /// The number of the calculation that set Disabled and ClassNames.
        /// </summary>
        internal int Calculation { get; set; }
    }
}

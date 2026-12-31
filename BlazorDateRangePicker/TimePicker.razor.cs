/**
* @author: Sergey Zaikin zaikinsr@yandex.ru
* @copyright: Copyright (c) 2019 Sergey Zaikin. All rights reserved.
* @license: Licensed under the MIT license. See http://www.opensource.org/licenses/mit-license.php
*/

using System;
using System.Linq;
using System.Collections.Generic;
using Microsoft.AspNetCore.Components;
using System.Threading.Tasks;

namespace BlazorDateRangePicker
{
    public partial class TimePicker
    {
        [CascadingParameter] public DateRangePicker Picker { get; set; }
        [Parameter] public SideType Side { get; set; }
        [Parameter] public TimeSpan Time { get; set; }
        [Parameter] public EventCallback<TimeSpan> TimeChanged { get; set; }
        [Parameter] public DateTimeOffset? Day { get; set; }
        [Parameter] public bool? TimePicker24Hour { get; set; }

        private readonly IEnumerable<int> HoursRange24 = Enumerable.Range(0, 24);
        private readonly IEnumerable<int> HoursRange12 = Enumerable.Range(1, 12);
        private IEnumerable<int> CustomHoursRange;

        protected override void OnInitialized()
        {
            MinutesRange = Enumerable.Range(0, 60);
            SecondsRange = Enumerable.Range(0, 60);
        }

        private int _version;
        private int _shownVersion;

        protected override async Task OnParametersSetAsync()
        {
            var version = ++_version;
            if (Picker.TimeEnabledFunction != null)
            {
                var day = Day;
                var timeEnabled = await Picker.TimeEnabledFunction(day);
                // Ignore the result if the day changed, or if the picker already shows a newer result.
                // Do not ignore it only because the parent rendered again. If not, a slow function never has an effect.
                if (day != Day || version < _shownVersion) return;
                _shownVersion = version;

                CustomHoursRange = timeEnabled?.Hours;
                MinutesRange = timeEnabled?.Minutes ?? Enumerable.Range(0, 60);
                SecondsRange = timeEnabled?.Seconds ?? Enumerable.Range(0, 60);
            }
            else
            {
                _shownVersion = version;
                CustomHoursRange = null;
                MinutesRange = Enumerable.Range(0, 60);
                SecondsRange = Enumerable.Range(0, 60);
            }
        }

        private IEnumerable<int> HoursRange => CustomHoursRange ?? (TimePicker24Hour != false ? HoursRange24 : HoursRange12);
        private IEnumerable<int> MinutesRange { get; set; }
        private IEnumerable<int> SecondsRange { get; set; }

        private AmPmEnum AmPm
        {
            get => Time.Hours >= 12 ? AmPmEnum.PM : AmPmEnum.AM;
            set
            {
                Set(h: value switch
                {
                    AmPmEnum.AM when Time.Hours >= 12 => Time.Hours - 12,
                    AmPmEnum.PM when Time.Hours < 12 => Time.Hours + 12,
                    _ => Time.Hours
                });
            }
        }

        private int Hour
        {
            get
            {
                if (Picker.TimePicker24Hour == true) return Time.Hours;
                return int.Parse(DateTime.Today.Add(Time).ToString("hh"));
            }
            set
            {
                Set(h: AmPm switch
                {
                    AmPmEnum.AM when TimePicker24Hour == false && value >= 12 => value - 12,
                    AmPmEnum.PM when TimePicker24Hour == false && value < 12 => value + 12,
                    _ => value
                });
            }
        }

        /// <summary>
        /// Some minutes do not match the increment, for example 23:59 at the end of the day.
        /// A select box cannot show a value that is not in its options. Thus, the current minute is always an option.
        /// This rule does not apply to the result of a user function, because the function can disable this minute.
        /// </summary>
        private bool IsMinuteShown(int minute) =>
            minute % Math.Max(1, Picker.TimePickerIncrement ?? 1) == 0
            || (minute == Minute && Picker.TimeEnabledFunction == null);

        private int Minute { get => Time.Minutes; set => Set(m: value); }
        private int Second { get => Time.Seconds; set => Set(s: value); }

        private void Set(int? h = null, int? m = null, int? s = null)
        {
            Time = TimeSpan.FromHours(h ?? Time.Hours)
                 + TimeSpan.FromMinutes(m ?? Minute)
                 // If the seconds are hidden, the result must not include them.
                 + TimeSpan.FromSeconds(Picker.TimePickerSeconds == true ? s ?? Second : 0);

            // The last minute of the end date means the end of the day. Without this, the user cannot select the end of the day again.
            if (Side == SideType.Right && Picker.SingleDatePicker != true && Picker.TimePickerSeconds != true
                && Time == new TimeSpan(23, 59, 0))
            {
                Time = DateRangePicker.EndOfDay;
            }

            Picker.Observe(TimeChanged.InvokeAsync(Time));
        }
    }

    public enum AmPmEnum
    {
        AM, PM
    }
}
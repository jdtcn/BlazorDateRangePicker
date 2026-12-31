/**
* @author: Sergey Zaikin zaikinsr@yandex.ru
* @copyright: Copyright (c) 2019 Sergey Zaikin. All rights reserved.
* @license: Licensed under the MIT license. See http://www.opensource.org/licenses/mit-license.php
*/

using System.Globalization;

namespace BlazorDateRangePicker
{
    public partial class DateRangePickerConfig : IConfigurableOptions
    {
        private CultureInfo _culture;

        /// <summary>
        /// The culture of the dates and the text. The default is the value of CultureInfo.CurrentCulture when the application creates a picker.
        /// All users share the config, but each user can have a different culture.
        /// </summary>
        public CultureInfo Culture
        {
            get => _culture ?? CultureInfo.CurrentCulture;
            set => _culture = value;
        }

        public DateRangePickerConfig()
        {
            // Set default values
            ButtonClasses = "btn btn-sm";
            ApplyButtonClasses = "btn-primary";
            CancelButtonClasses = "btn-default";
            ApplyLabel = "Apply";
            CancelLabel = "Cancel";
            CustomRangeLabel = "Custom Range";
            MonthLabel = "Month";
            YearLabel = "Year";
            HourLabel = "Hour";
            MinuteLabel = "Minute";
            SecondLabel = "Second";
            AmPmLabel = "AM/PM";
            WeekAbbreviation = string.Empty;

            ShowDropdowns = true;
            ShowCustomRangeLabel = true;
            Inline = false;
            CloseOnOutsideClick = true;
            AutoAdjustCalendars = true;
            ResetOnClear = true;
            TimePicker = false;
            TimePickerSeconds = false;
            Prerender = true;
            TimePickerIncrement = 1;

            Opens = SideType.Right;
            Drops = DropsType.Down;

            CustomDateFunction = _ => false;
        }
    }
}

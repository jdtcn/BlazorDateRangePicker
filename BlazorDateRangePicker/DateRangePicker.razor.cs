/**
* @author: Sergey Zaikin zaikinsr@yandex.ru
* @copyright: Copyright (c) 2019 Sergey Zaikin. All rights reserved.
* @license: Licensed under the MIT license. See http://www.opensource.org/licenses/mit-license.php
*/

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace BlazorDateRangePicker
{
    public partial class DateRangePicker : ComponentBase, IConfigurableOptions, IAsyncDisposable
    {
        [Inject]
        protected IJSRuntime JSRuntime { get; set; }

        [Inject]
        protected IServiceProvider ServiceProvider { get; set; }

        /// <summary>
        /// The id of the popup element. The script uses it.
        /// </summary>
        public string ContainerId { get; set; } = Guid.NewGuid().ToString();

        /// <summary>
        /// The id of the input. The script uses it.
        /// </summary>
        [Parameter]
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string ParentId => Id;

        public delegate (bool startDateParsed, bool endDateParsed) DateParsingDelegate(string value, out DateTimeOffset startDate, out DateTimeOffset endDate);

        /// <summary>
        /// The name of the config that this picker uses.
        /// </summary>
        [Parameter]
        public string Config { get; set; }

        private Dictionary<string, object> ConfigAttributes { get; set; }

        protected private Dictionary<string, object> CombinedAttributes
        {
            get
            {
                var combined = new Dictionary<string, object>();
                if (ConfigAttributes != null)
                {
                    foreach (var attr in ConfigAttributes)
                    {
                        combined[attr.Key] = attr.Value;
                    }
                }

                if (!string.IsNullOrEmpty(Name)) combined["name"] = Name;

                if (Attributes != null)
                {
                    foreach (var attr in Attributes)
                    {
                        combined[attr.Key] = attr.Value;
                    }
                }
                return combined;
            }
        }

        /// <summary>
        /// The component that renders the popup in a different part of the page.
        /// </summary>
        [Parameter]
        public PickerContainer Container { get; set; }

        /// <summary>
        /// The template that replaces the input.
        /// </summary>
        [Parameter]
        public RenderFragment<DateRangePicker> PickerTemplate { get; set; }

        /// <summary>
        /// The template that replaces the buttons.
        /// </summary>
        [Parameter]
        public RenderFragment<DateRangePicker> ButtonsTemplate { get; set; }

        /// <summary>
        /// The template for the content of a day cell.
        /// </summary>
        [Parameter]
        public RenderFragment<CalendarItem> DayTemplate { get; set; }

        /// <summary>
        /// Shows if the popup is visible. To open the popup, use Open().
        /// </summary>
        [Parameter]
        public bool Visible { get; set; }

        public DateTimeOffset? TStartDate { get; set; }

        [Parameter]
        public EventCallback<DateTimeOffset?> StartDateChanged { set; get; }

        public DateTimeOffset? TEndDate { get; set; }

        [Parameter]
        public EventCallback<DateTimeOffset?> EndDateChanged { set; get; }
        
        /// <summary>
        /// Occurs when the picker applies a new range, for example after a click on the apply button or on a predefined range.
        /// </summary>
        [Parameter]
        public EventCallback<DateRange> OnRangeSelect { get; set; }

        /// <summary>
        /// Occurs when the user clears the dates.
        /// </summary>
        [Parameter]
        public EventCallback OnReset { get; set; }

        /// <summary>Occurs when the picker opens.</summary>
        [Parameter]
        public EventCallback OnOpened { get; set; }

        /// <summary>Occurs when the picker closes.</summary>
        [Parameter]
        public EventCallback OnClosed { get; set; }

        /// <summary>Occurs when the user cancels the selection. The value is true for the cancel button and false for a click outside the picker.</summary>
        [Parameter]
        public EventCallback<bool> OnCancel { get; set; }

        /// <summary>Occurs when the month of the left or right calendar changes.</summary>
        [Parameter]
        public EventCallback OnMonthChanged { get; set; }

        /// <summary>
        /// Occurs when the month of the left or right calendar changes. The picker shows the loading state until the handler completes.
        /// The picker cancels the token when the month changes again.
        /// </summary>
        [Parameter]
        public EventCallback<CancellationToken> OnMonthChangedAsync { get; set; }

        /// <summary>Occurs when the user selects the start date.</summary>
        [Parameter]
        public EventCallback<DateTimeOffset> OnSelectionStart { get; set; }

        /// <summary>Occurs when the user selects the end date, before the picker applies the range.</summary>
        [Parameter]
        public EventCallback<DateTimeOffset> OnSelectionEnd { get; set; }

        /// <summary>
        /// Occurs when the start time changes in the time picker.
        /// </summary>
        [Parameter]
        public EventCallback<TimeSpan> OnStartTimeChanged { set; get; }

        /// <summary>
        /// Occurs when the end time changes in the time picker.
        /// </summary>
        [Parameter]
        public EventCallback<TimeSpan> OnEndTimeChanged { set; get; }

        private DateParsingDelegate ParseFunction => CustomParseFunction ?? TryParseDates;

        public CalendarType LeftCalendar { get; set; }
        public CalendarType RightCalendar { get; set; }

        public string ChosenLabel { get; private set; }
        internal bool CalendarsVisible { get; set; }
        internal bool Loading { get; set; }
        public DateTimeOffset? HoverDate { get; set; }

        private string EditText { get; set; }
        private TimeSpan StartTime { get; set; }
        private TimeSpan EndTime { get; set; }
        public bool Render { get; set; }

        private Task<IJSObjectReference> _module;

        // The informational version is different for each prerelease of a version. The assembly version is not.
        private static readonly string ImportPath = "./_content/BlazorDateRangePicker/clickAndPositionHandler.js?v=" +
            Uri.EscapeDataString(
                typeof(DateRangePicker).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                ?? typeof(DateRangePicker).Assembly.GetName().Version.ToString());

        private Task<IJSObjectReference> Module
        {
            get
            {
                // Load the script again after a network failure.
                if (_module is { IsCompleted: true, IsCompletedSuccessfully: false }) _module = null;
                return _module ??= JSRuntime.InvokeAsync<IJSObjectReference>("import", ImportPath).AsTask();
            }
        }

        protected override void OnInitialized()
        {
            var configs = ServiceProvider.GetServices<DateRangePickerConfig>().ToList();
            _config = (string.IsNullOrEmpty(Config) ? null : configs.Find(c => c.Name == Config))
                ?? configs.Find(c => string.IsNullOrEmpty(c.Name))
                ?? configs.FirstOrDefault()
                ?? new DateRangePickerConfig();

            _config.CopyProperties(this);
            ConfigAttributes = _config.Attributes;
            _receivedCulture = Culture;

            _defaultAutoApply = _config.AutoApply ?? (SingleDatePicker == true && TimePicker == false ? true : null);
            _defaultShowOnlyOneCalendar = _config.ShowOnlyOneCalendar ?? (SingleDatePicker == true ? true : null);
            ApplyDefaults();

            // SetParametersAsync does not process the dates from the config.
            // If the time of such a date is midnight, the date has no time. Then use the default time.
            TStartDate ??= StartDate = AddDefaultTime(StartDate, InitialStartTime ?? TimeSpan.Zero);
            TEndDate ??= EndDate = AddDefaultTime(EndDate, InitialEndTime ?? EndOfDay);
            if (TStartDate.HasValue) TStartDate = ToLocal(TStartDate.Value.DateTime);
            if (TEndDate.HasValue) TEndDate = ToLocal(TEndDate.Value.DateTime);
            if (SingleDatePicker == true) TEndDate = TStartDate;
            SyncTimes();

            if (Inline == true) Prerender = true;
            Render = Prerender == true;

            LeftCalendar = new CalendarType(this, SideType.Left);
            RightCalendar = new CalendarType(this, SideType.Right);

            if (Prerender == true)
            {
                // Show the correct months in the first render. See also AdjustCalendars.
                var (left, right) = MonthsOfSelection();
                LeftCalendar.SetMonth(left);
                RightCalendar.SetMonth(right);
            }
        }

        internal static readonly TimeSpan EndOfDay = TimeSpan.FromDays(1) - TimeSpan.FromTicks(1);

        private DateRangePickerConfig _config;
        private bool? _defaultAutoApply;
        private bool? _defaultShowOnlyOneCalendar;

        // The last culture from the parent or the config.
        private CultureInfo _receivedCulture;

        /// <summary>
        /// Replaces null with the default value. If a parent passes null, it sets the property to null on each render.
        /// This method does not change dates, limits, ranges and most functions, because null is a correct value for them.
        /// </summary>
        private void ApplyDefaults()
        {
            ButtonClasses ??= _config.ButtonClasses;
            ApplyButtonClasses ??= _config.ApplyButtonClasses;
            CancelButtonClasses ??= _config.CancelButtonClasses;
            ApplyLabel ??= _config.ApplyLabel;
            CancelLabel ??= _config.CancelLabel;
            CustomRangeLabel ??= _config.CustomRangeLabel;
            MonthLabel ??= _config.MonthLabel;
            YearLabel ??= _config.YearLabel;
            HourLabel ??= _config.HourLabel;
            MinuteLabel ??= _config.MinuteLabel;
            SecondLabel ??= _config.SecondLabel;
            AmPmLabel ??= _config.AmPmLabel;
            WeekAbbreviation ??= _config.WeekAbbreviation;

            AlwaysShowCalendars ??= _config.AlwaysShowCalendars;
            AutoAdjustCalendars ??= _config.AutoAdjustCalendars;
            CloseOnOutsideClick ??= _config.CloseOnOutsideClick;
            Inline ??= _config.Inline;
            LinkedCalendars ??= _config.LinkedCalendars;
            Prerender ??= _config.Prerender;
            ResetOnClear ??= _config.ResetOnClear;
            ShowCustomRangeLabel ??= _config.ShowCustomRangeLabel;
            ShowDropdowns ??= _config.ShowDropdowns;
            ShowISOWeekNumbers ??= _config.ShowISOWeekNumbers;
            ShowWeekNumbers ??= _config.ShowWeekNumbers;
            SingleDatePicker ??= _config.SingleDatePicker;
            TimePicker ??= _config.TimePicker;
            TimePickerIncrement ??= _config.TimePickerIncrement;
            TimePickerSeconds ??= _config.TimePickerSeconds;
            AutoApply ??= _defaultAutoApply;
            ShowOnlyOneCalendar ??= _defaultShowOnlyOneCalendar;

            Opens ??= _config.Opens ?? SideType.Right;
            Drops ??= _config.Drops ?? DropsType.Down;
            CustomDateFunction ??= _config.CustomDateFunction;
            Culture ??= _config.Culture;

            if (string.IsNullOrEmpty(DateFormat)) DateFormat = _config.DateFormat;
            if (string.IsNullOrEmpty(DateFormat)) DateFormat = Culture.DateTimeFormat.ShortDatePattern;
            TimePicker24Hour ??= _config.TimePicker24Hour ?? !Uses12HourClock(Culture);
            FirstDayOfWeek ??= _config.FirstDayOfWeek ?? Culture.DateTimeFormat.FirstDayOfWeek;
        }

        /// <summary>
        /// In a time pattern, "h" is the hour of a 12-hour clock. Quoted and escaped characters are plain text.
        /// Do not use AM/PM to find the type of the clock. In ko-KR, AM/PM is at the start of the pattern. In my-MM, it occurs with a 24-hour clock.
        /// </summary>
        private static bool Uses12HourClock(CultureInfo culture) =>
            Regex.Replace(culture.DateTimeFormat.LongTimePattern, @"'[^']*'|""[^""]*""|\\.", string.Empty).Contains('h');

        private static DateTimeOffset? AddDefaultTime(DateTimeOffset? date, TimeSpan time) =>
            date?.TimeOfDay == TimeSpan.Zero ? ToLocal(date.Value.Date.Add(time)) : date;

        /// <summary>
        /// Adds the local offset to the date. In some time zones, this is not possible for the first or the last supported day.
        /// Then the offset is zero.
        /// </summary>
        private static DateTimeOffset ToLocal(DateTime date)
        {
            try
            {
                return new DateTimeOffset(date);
            }
            catch (ArgumentOutOfRangeException)
            {
                return new DateTimeOffset(date, TimeSpan.Zero);
            }
        }

        /// <summary>
        /// Shows the time of the selected dates in the time pickers.
        /// </summary>
        private void SyncTimes()
        {
            StartTime = TStartDate?.TimeOfDay ?? InitialStartTime ?? TimeSpan.Zero;
            EndTime = TEndDate?.TimeOfDay ?? InitialEndTime ?? EndOfDay;
            _correction = null;
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            // Start this first. The keyboard must not wait for user functions that load a month.
            var keyboard = Inline == true && !_inlineKeyboard ? AddKeyboard() : Task.CompletedTask;
            _inlineKeyboard = Inline == true;
            if (firstRender && Prerender == true) await AdjustCalendars();
            await keyboard;

            // Do not move this call to Close(). The events must not wait for the browser. Also, the parent can hide the popup without Close().
            if (_listening && !Visible && _opening == null && Inline != true) await RemoveListeners();
        }

        // True if this picker already asked the script for the inline keyboard. If the script did not load, do not ask on each render.
        private bool _inlineKeyboard;

        /// <summary>
        /// Adds the keyboard to an inline picker. Without the script, the picker operates, but the keyboard does not.
        /// </summary>
        private async Task AddKeyboard()
        {
            try
            {
                var module = await Module;
                if (_disposed) return;
                _listening = true;
                await module.InvokeVoidAsync("addKeyboard", ContainerId);
            }
            catch (Exception ex) when (IsBrowserGone(ex) || ex is JSException)
            {
            }
        }

        public override async Task SetParametersAsync(ParameterView parameters)
        {
            var (previousStart, previousEnd) = (TStartDate, TEndDate);

            // If the user selected new dates during a slow apply, keep them. The dates from the parent are the result of this apply.
            var keepSelection = _applying != null && _applying.Version != _selectionVersion
                && (TStartDate, TEndDate) != (_applying.Start, _applying.End);

            if (parameters.TryGetValue(nameof(EndDate), out DateTimeOffset? endDate))
            {
                // If the parent passes the same date as before, it only rendered. During an apply, this is an old date.
                if (endDate != EndDate && !keepSelection && (_applying == null || endDate != _receivedEnd)) TEndDate = endDate;
                _receivedEnd = endDate;
            }

            if (parameters.TryGetValue(nameof(StartDate), out DateTimeOffset? startDate))
            {
                if (startDate != StartDate && !keepSelection && (_applying == null || startDate != _receivedStart))
                {
                    TStartDate = startDate;
                    if (SingleDatePicker == true
                        || (parameters.TryGetValue(nameof(SingleDatePicker), out bool? enabled) && enabled == true))
                    {
                        EndDate = TStartDate;
                        TEndDate = TStartDate;
                    }
                }
                _receivedStart = startDate;
            }

            // Before the initialization, _config is null. Then OnInitialized sets the dates and times.
            if (_config != null)
            {
                if (TStartDate.HasValue && TStartDate != previousStart) StartTime = TStartDate.Value.TimeOfDay;
                if (TEndDate.HasValue && TEndDate != previousEnd) EndTime = TEndDate.Value.TimeOfDay;
            }

            // If the parent passes a different culture, replace the values of the previous culture, but not the values from the config.
            // If the parent also passes a value, the base method sets it after this.
            // Do this now, because OnParametersSet of a derived picker can use the values. ApplyDefaults is too late.
            // If a derived picker sets the culture, do not change the other values, because the picker can also set them.
            if (_config != null && parameters.TryGetValue(nameof(Culture), out CultureInfo culture))
            {
                culture ??= _config.Culture;
                if (!ReferenceEquals(culture, _receivedCulture))
                {
                    if (string.IsNullOrEmpty(_config.DateFormat)) DateFormat = culture.DateTimeFormat.ShortDatePattern;
                    if (_config.TimePicker24Hour == null) TimePicker24Hour = !Uses12HourClock(culture);
                    if (_config.FirstDayOfWeek == null) FirstDayOfWeek = culture.DateTimeFormat.FirstDayOfWeek;
                }
                _receivedCulture = culture;
            }

            // The popup can open and close without the parent. If the parent passes false again, keep the current state.
            // If the parent always passes true, the popup must stay open.
            _keptVisible = null;
            if (parameters.TryGetValue(nameof(Visible), out bool visible))
            {
                if (!visible && _receivedVisible == false) _keptVisible = Visible;
                _receivedVisible = visible;
            }

            await base.SetParametersAsync(parameters);
        }

        // The last values from the parent.
        private DateTimeOffset? _receivedStart;
        private DateTimeOffset? _receivedEnd;
        private bool? _receivedVisible;
        private bool? _keptVisible;

        protected override async Task OnParametersSetAsync()
        {
            if (_keptVisible.HasValue) Visible = _keptVisible.Value;

            ApplyDefaults();
            LeftCalendar.FirstDayOfWeek = RightCalendar.FirstDayOfWeek = FirstDayOfWeek.Value;

            if (TimePicker == true && AutoApply == true) AutoApply = false;
            // The parent can set SingleDatePicker while a range is selected.
            if (SingleDatePicker == true) TEndDate = TStartDate;
            await RecalculateAsync();
        }

        /// <summary>
        /// Updates the two calendars, or only one of them if the other one did not change.
        /// </summary>
        private async Task RecalculateAsync(bool left = true, bool right = true)
        {
            // Blazor can render at the first await. Prepare the two calendars before it.
            LeftCalendar.Layout();
            RightCalendar.Layout();

            if (left) await LeftCalendar.CalculateCalendar();
            if (right) await RightCalendar.CalculateCalendar();
        }

        public string FormattedRange
        {
            get
            {
                if (!string.IsNullOrEmpty(EditText))
                {
                    return EditText;
                }

                if (SingleDatePicker == true && TStartDate != null)
                {
                    return $"{TStartDate.Value.ToString(DateFormat, Culture)}";
                }

                if (TStartDate != null && TEndDate != null)
                {
                    return $"{TStartDate.Value.ToString(DateFormat, Culture)} - " +
                           $"{TEndDate.Value.ToString(DateFormat, Culture)}";
                }
                else
                {
                    return string.Empty;
                }
            }
        }

        private string RootStyles
        {
            get
            {
                var result = new List<string>();
                if (Ranges?.Count > 0) { result.Add("show-ranges"); }
                if (AutoApply == true) { result.Add("auto-apply"); }
                if (Loading == true) { result.Add("loading"); }
                if (Ranges == null || Ranges.Count == 0 || AlwaysShowCalendars == true || CalendarsVisible)
                {
                    result.Add("show-calendar");
                }

                if (Inline != true)
                {
                    if (Drops == DropsType.Up) { result.Add("drop-up"); }
                    result.Add($"opens{Enum.GetName(typeof(SideType), Opens).ToLower()}");
                }
                else
                {
                    result.Add("inline");
                }

                return string.Join(" ", result);
            }
        }

        // The number of the latest action that changes the selection: a text, a click on a day, a new time, apply or cancel.
        // If an action waits for a slow function, it must not use or replace the dates of a newer action.
        private int _selectionVersion;

        public virtual async Task OnTextInput(ChangeEventArgs e)
        {
            var version = ++_selectionVersion;
            EditText = e.Value.ToString();

            var single = SingleDatePicker == true;
            (bool startDateParsed, bool endDateParsed) = ParseFunction(EditText, out DateTimeOffset startDate, out DateTimeOffset endDate);

            if (!startDateParsed || !(single || endDateParsed))
            {
                if (string.IsNullOrEmpty(EditText) && ResetOnClear == true)
                {
                    EditText = null;
                    await Reset();
                }
                return;
            }

            // The result of a custom parser is the same for midnight and for a date without a time.
            var hasTime = CustomParseFunction == null && FormatHasTime;
            if (!ApplyLimits(ref startDate, ref endDate, hasTime)) return;

            if (await IsTypedDayDisabled(startDate) || await IsTypedDayDisabled(endDate)) return;
            if (version != _selectionVersion) return;

            TStartDate = startDate;
            TEndDate = single ? startDate : endDate;
            CorrectEnd();
            SyncTimes();
            EditText = null;
            await ClickApply(null);
        }

        /// <summary>
        /// Sets the times of the typed dates and moves the dates into the limits. Returns false if this is not possible.
        /// A date without a time gets the same time as after a click on the day. After this step, the method examines the spans.
        /// MinDate and MaxDate are limits for days, but MinSpan and MaxSpan also include the time.
        /// The method compares local times without the offset. Thus, a change to or from summer time does not change the length of a span.
        /// </summary>
        private bool ApplyLimits(ref DateTimeOffset startDate, ref DateTimeOffset endDate, bool hasTime)
        {
            var single = SingleDatePicker == true;
            var ordered = startDate.DateTime <= endDate.DateTime;

            if (startDate.Date < MinDate?.Date) startDate = ToLocal(MinDate.Value.Date);
            if (single && startDate.Date > MaxDate?.Date) startDate = ToLocal(MaxDate.Value.Date);

            var startWithoutTime = !hasTime && startDate.TimeOfDay == TimeSpan.Zero;
            var endWithoutTime = !hasTime && endDate.TimeOfDay == TimeSpan.Zero;
            if (startWithoutTime) startDate = SafeSetStartTime(startDate);

            if (single)
            {
                endDate = startDate;
            }
            else
            {
                if (endDate.Date > MaxDate?.Date) endDate = SafeSetEndTime(MaxDate.Value);
                else if (endWithoutTime) endDate = SafeSetEndTime(endDate);

                // On the same day, the end time of the picker can be before the start time.
                if (ordered && endDate.Date == startDate.Date && endDate.DateTime < startDate.DateTime) endDate = startDate;

                ApplySpans(startDate, ref endDate, endWithoutTime, fullDays: TimePicker != true && startWithoutTime && endWithoutTime);
            }

            return startDate.DateTime <= endDate.DateTime
                && !(startDate.Date < MinDate?.Date)
                && !(endDate.Date > MaxDate?.Date);
        }

        /// <summary>
        /// If the end is outside the spans, moves it to the limit.
        /// If the text has no end time, the end moves to the day of the limit and keeps the time from the picker.
        /// But if this time is also outside the spans, the end is the limit.
        /// </summary>
        private void ApplySpans(DateTimeOffset startDate, ref DateTimeOffset endDate, bool endWithoutTime, bool fullDays)
        {
            var maxLimit = MaxSpan.HasValue ? AddSpan(startDate.DateTime, MaxSpan.Value) : DateTime.MaxValue;
            if (endDate.DateTime > maxLimit)
            {
                // For a date without a time, midnight is the end of the previous day.
                endDate = ToLocal(endWithoutTime && maxLimit.TimeOfDay == TimeSpan.Zero ? maxLimit.AddTicks(-1) : maxLimit);
                var end = SafeSetEndTime(endDate);
                if (fullDays || (endWithoutTime && end.DateTime >= startDate.DateTime && end.DateTime <= maxLimit)) endDate = end;
            }

            var minLimit = MinSpan.HasValue ? AddSpan(startDate.DateTime, MinSpan.Value) : DateTime.MinValue;
            if (endDate.DateTime < minLimit)
            {
                // If the full day of the minimum limit is too long, use the last full day in the maximum span.
                var tooLong = fullDays && SafeSetEndTime(ToLocal(minLimit)).DateTime > maxLimit;
                endDate = ToLocal(tooLong ? maxLimit.AddTicks(-1) : minLimit);
                var end = SafeSetEndTime(endDate);
                if (fullDays || (endWithoutTime && end.DateTime >= minLimit && end.DateTime <= maxLimit)) endDate = end;
            }
        }

        private static DateTime AddSpan(DateTime date, TimeSpan span) =>
            span < DateTime.MaxValue - date ? date + span : DateTime.MaxValue;

        /// <summary>
        /// Calls the user function with the same value as for a calendar cell: noon with a zero offset.
        /// </summary>
        private Task<bool> IsTypedDayDisabled(DateTimeOffset date) =>
            LeftCalendar.IsDayDisabled(new DateTimeOffset(date.Date.AddHours(12), TimeSpan.Zero));

        private bool FormatHasTime
        {
            get
            {
                var midnight = new DateTime(2000, 1, 1);
                var other = midnight.Add(new TimeSpan(0, 13, 1, 1, 1));
                return midnight.ToString(DateFormat, Culture) != other.ToString(DateFormat, Culture);
            }
        }

        private (bool startDateParsed, bool endDateParsed) TryParseDates(string value, out DateTimeOffset startDate, out DateTimeOffset endDate)
        {
            endDate = default;
            if (TryParseDate(value, out startDate)) return (true, false);

            // The date format can also contain dashes. Find the dash between the two dates.
            foreach (var separator in new[] { " - ", "-" })
            {
                for (var i = value.IndexOf(separator, StringComparison.Ordinal); i >= 0; i = value.IndexOf(separator, i + 1, StringComparison.Ordinal))
                {
                    if (TryParseDate(value[..i], out startDate) && TryParseDate(value[(i + separator.Length)..], out endDate))
                    {
                        return (true, true);
                    }
                }
            }

            return (false, false);
        }

        private bool TryParseDate(string value, out DateTimeOffset date) =>
            DateTimeOffset.TryParseExact(value.Trim(), DateFormat, Culture, DateTimeStyles.AssumeLocal, out date)
            // In some time zones, the first or the last supported day cannot have the local offset.
            || DateTimeOffset.TryParseExact(value.Trim(), DateFormat, Culture, DateTimeStyles.AssumeUniversal, out date);

        public void LostFocus(FocusEventArgs _)
        {
            EditText = null;
            // The user left the input before the popup opened, for example with a fast Tab on a slow connection. Stop the opening.
            if (CloseOnOutsideClick == true) _opening = null;
        }

        public virtual async Task Reset()
        {
            TStartDate = null;
            TEndDate = null;

            await ClickApply(null);
            await OnReset.InvokeAsync(null);
        }

        private Task ClickRange(MouseEventArgs e, string label)
        {
            ChosenLabel = label;
            if (label == CustomRangeLabel)
            {
                CalendarsVisible = true;
                return Task.CompletedTask;
            }
            else
            {
                var dates = Ranges[label];

                if (TimePicker == true)
                {
                    StartTime = dates.Start.TimeOfDay;
                    EndTime = dates.End.TimeOfDay;
                }

                TStartDate = SafeSetStartTime(dates.Start);
                TEndDate = SafeSetEndTime(dates.End);

                if (AlwaysShowCalendars != true)
                {
                    CalendarsVisible = false;
                }
                return ClickApply(e);
            }
        }

        private Task LeftMonthChanged(DateTimeOffset date)
        {
            var leftMonth = date;
            var rightMonth = LinkedCalendars == true
                ? AddMonths(date, 1)
                : (DateTimeOffset?)null;
            return MonthChanged(leftMonth, rightMonth);
        }

        private Task RightMonthChanged(DateTimeOffset date)
        {
            var rightMonth = date;
            var leftMonth = LinkedCalendars == true
                ? AddMonths(date, -1)
                : (DateTimeOffset?)null;

            return MonthChanged(leftMonth, rightMonth);
        }

        /// <summary>
        /// Adds months to the date. If the result is not a supported date, returns the same date.
        /// </summary>
        private static DateTimeOffset AddMonths(DateTimeOffset date, int months)
        {
            try
            {
                return date.AddMonths(months);
            }
            catch (ArgumentOutOfRangeException)
            {
                return date;
            }
        }

        private CancellationTokenSource RunningTaskToken;
        private async Task MonthChanged(DateTimeOffset? leftDate, DateTimeOffset? rightDate)
        {
            if (_disposed) return;

            // Do this before the first await. If not, an older change that is in progress can cancel this change.
            var previous = RunningTaskToken;
            var cts = RunningTaskToken = new CancellationTokenSource();
            var token = cts.Token;
            previous?.Cancel();
            previous?.Dispose();

            Loading = true;
            try
            {
                if (leftDate.HasValue) LeftCalendar.SetMonth(leftDate.Value);
                if (rightDate.HasValue) RightCalendar.SetMonth(rightDate.Value);
                await RecalculateAsync(leftDate.HasValue, rightDate.HasValue);
                if (token.IsCancellationRequested) return;

                await OnMonthChanged.InvokeAsync(null);
                if (token.IsCancellationRequested) return;

                if (OnMonthChangedAsync.HasDelegate)
                {
                    await OnMonthChangedAsync.InvokeAsync(token);
                    if (token.IsCancellationRequested) return;

                    // The handler loads the data for the day functions. Thus, call these functions again.
                    await RecalculateAsync();
                }
            }
            catch when (token.IsCancellationRequested)
            {
                // The picker does not use this change. Some clients report a cancellation with their own exception type.
            }
            finally
            {
                if (ReferenceEquals(RunningTaskToken, cts))
                {
                    Loading = false;
                    await InvokeAsync(StateHasChanged);
                }
            }
        }

        /// <summary>
        /// Sends the exceptions of the task to the renderer.
        /// The delegates of the days and the setters of the select boxes cannot return a task. Without this method, their exceptions are lost.
        /// </summary>
        internal async void Observe(Task task)
        {
            try
            {
                await task;
            }
            catch (Exception ex)
            {
                // A canceled task is not an error. Blazor uses the same rule for event handlers.
                if (task.IsCanceled) return;
                // Blazor cannot find the ErrorBoundary of a removed component. On Blazor Server, an exception here ends the circuit.
                if (_disposed) return;

#if NET8_0_OR_GREATER
                await DispatchExceptionAsync(ex);
#else
                // ErrorBoundary catches an exception that occurs in a render. Let the current render finish, then throw in the next one.
                await Task.Yield();
                _pendingException = ExceptionDispatchInfo.Capture(ex);
                await InvokeAsync(StateHasChanged);
#endif
            }
        }

        private ExceptionDispatchInfo _pendingException;

        private void ThrowPendingException()
        {
            var pending = _pendingException;
            _pendingException = null;
            pending?.Throw();
        }

        private async Task StartTimeChanged(TimeSpan start)
        {
            var (previousEnd, previousDay) = (EndTime, TEndDate?.Date);

            _selectionVersion++;
            StartTime = start;
            TStartDate = TStartDate.HasValue ? SafeSetStartTime(TStartDate.Value) : null;
            TEndDate = SelectedEnd;
            if (SingleDatePicker == true)
            {
                EndTime = start;
                TEndDate = TStartDate;
            }
            CorrectEnd();
            // While the user selects the end date, the available days depend on the start time.
            if (TEndDate == null || TEndDate.Value.Date != previousDay) await RecalculateAsync();

            await OnStartTimeChanged.InvokeAsync(start);
            if (EndTime != previousEnd) await OnEndTimeChanged.InvokeAsync(EndTime);
        }

        private async Task EndTimeChanged(TimeSpan end)
        {
            var previousDay = TEndDate?.Date;

            _selectionVersion++;
            EndTime = end;
            TEndDate = TEndDate.HasValue ? SafeSetEndTime(TEndDate.Value) : null;
            if (SingleDatePicker == true)
            {
                StartTime = end;
                TStartDate = TEndDate;
            }
            CorrectEnd();
            if (TEndDate?.Date != previousDay) await RecalculateAsync();

            await OnEndTimeChanged.InvokeAsync(EndTime);
        }

        /// <summary>
        /// Moves the end to the start if the two dates are the same day and the end time is before the start time.
        /// With the time picker, also moves the end into the spans, but not after MaxDate.
        /// </summary>
        private void CorrectEnd()
        {
            _correction = null;
            if (TStartDate == null || TEndDate == null) return;

            var (start, end) = (TStartDate.Value, TEndDate.Value);
            if (start.Date == end.Date && start.DateTime > end.DateTime) end = start;

            if (TimePicker == true && SingleDatePicker != true)
            {
                var corrected = end;
                ApplySpans(start, ref corrected, endWithoutTime: false, fullDays: false);
                if (!(corrected.Date > MaxDate?.Date)) end = corrected;
            }

            if (end != TEndDate) _correction = (TEndDate.Value, end);
            TEndDate = end;
            EndTime = end.TimeOfDay;
        }

        // The last correction of the end. The user changes the hour, the minute and AM/PM one after the other.
        // Thus, a temporary start time can move the end. The next start time must use the end that the user selected.
        private (DateTimeOffset Selected, DateTimeOffset Corrected)? _correction;

        /// <summary>
        /// The end before the correction. If there was no correction, or if the end changed after it, this is the current end.
        /// </summary>
        private DateTimeOffset? SelectedEnd =>
            _correction.HasValue && _correction.Value.Corrected == TEndDate ? _correction.Value.Selected : TEndDate;

        public virtual async Task ClickDate(DateTimeOffset date)
        {
            var version = ++_selectionVersion;
            HoverDate = null;
            var single = SingleDatePicker == true;
            var isStart = single || TEndDate.HasValue || TStartDate == null || date.Date < TStartDate.Value.Date;
            if (isStart)
            {
                // The user selects the start date. The correction of the previous range must not change the end time of the new range.
                EndTime = SelectedEnd?.TimeOfDay ?? EndTime;
                TStartDate = SafeSetStartTime(date);
                TEndDate = single ? TStartDate : null;
                await OnSelectionStart.InvokeAsync(TStartDate.Value);
            }
            else
            {
                // The user selects the end date.
                TEndDate = SafeSetEndTime(date);
                CorrectEnd();
                await OnSelectionEnd.InvokeAsync(TEndDate.Value);
            }

            // If the user did a new action while the handler was in progress, the dates belong to this action.
            if (version == _selectionVersion)
            {
                if (single) TEndDate = TStartDate = SafeSetStartTime(date);
                if (AutoApply == true && (single || !isStart)) await ClickApply(null);
            }

            await RecalculateAsync();
        }

        private DateTimeOffset SafeSetStartTime(DateTimeOffset date) => SafeSetTime(date, true);

        private DateTimeOffset SafeSetEndTime(DateTimeOffset date) => SafeSetTime(date, false);

        private DateTimeOffset SafeSetTime(DateTimeOffset date, bool startTime)
        {
            var time = TimePicker == true
                ? startTime ? StartTime : EndTime
                : startTime ? TimeSpan.Zero : EndOfDay;

            return ToLocal(date.Date.Add(time));
        }

        private async Task OnHoverDate(DateTimeOffset date)
        {
            if (!TEndDate.HasValue)
            {
                HoverDate = date;
                await RecalculateAsync();
            }
        }

        /// <summary>
        /// The range of the apply in progress. A newer apply replaces the object, and then the older apply stops.
        /// </summary>
        private sealed class AppliedRange
        {
            public DateTimeOffset? Start, End;

            // If this is not the current version, the user did a new action, and TStartDate and TEndDate are the new selection.
            public int Version;
        }

        private AppliedRange _applying;

        public async Task ClickApply(MouseEventArgs e)
        {
            var range = _applying = new AppliedRange { Version = ++_selectionVersion };

            // The handlers can change the dates. After a new action of the user, the apply continues with the dates that it has.
            bool IsCurrent() => range.Version == _selectionVersion;
            void ReadDates()
            {
                if (IsCurrent()) (range.Start, range.End) = (TStartDate, TEndDate);
            }

            ReadDates();
            HoverDate = null;
            _correction = null;
            UpdateLabel();
            try
            {
                await Close();
                if (range != _applying) return;

                ReadDates();
                var start = StartDate = range.Start;
                await StartDateChanged.InvokeAsync(start);
                if (range != _applying) return;

                ReadDates();
                var end = EndDate = range.End;
                await EndDateChanged.InvokeAsync(end);
                if (range != _applying) return;

                ReadDates();
                if (IsCurrent() && (StartDate != start || EndDate != end))
                {
                    // If the parent did not store the new dates, show its dates. SetParametersAsync ignored them during the apply.
                    if (StartDate != start) TStartDate = StartDate;
                    if (EndDate != end) TEndDate = EndDate;
                    if (SingleDatePicker == true) TEndDate = TStartDate;
                    SyncTimes();
                    UpdateLabel();
                    Observe(RecalculateAndRenderAsync());
                }
            }
            catch when (range == _applying && IsCurrent())
            {
                // The apply failed. Show the dates that the parent has.
                TStartDate = StartDate;
                TEndDate = SingleDatePicker == true ? StartDate : EndDate;
                SyncTimes();
                UpdateLabel();
                throw;
            }
            finally
            {
                if (range == _applying) _applying = null;
            }

            if (range.Start.HasValue && range.End.HasValue)
            {
                await OnRangeSelect.InvokeAsync(new DateRange
                {
                    Start = range.Start.Value,
                    End = range.End.Value
                });
            }
        }

        public async Task ClickCancel(MouseEventArgs e)
        {
            if (_applying == null)
            {
                TStartDate = StartDate;
                TEndDate = SingleDatePicker == true ? StartDate : EndDate;
            }
            else if (_applying.Version != _selectionVersion)
            {
                // The parent gets the dates of the apply in progress. Thus, go back to these dates.
                (TStartDate, TEndDate) = (_applying.Start, _applying.End);
            }
            _selectionVersion++;
            if (_applying != null) _applying.Version = _selectionVersion;
            // After the Escape key, the input keeps the focus. Thus, LostFocus does not remove an incomplete text.
            EditText = null;
            HoverDate = null;
            SyncTimes();

            await Close();
            await OnCancel.InvokeAsync(e != null);
        }

        // The opening in progress. It makes more than one call to the browser. Close() sets null, and then the opening stops.
        private TaskCompletionSource _opening;

        // True if the script has listeners for this popup.
        private bool _listening;
        private bool _disposed;
        private DotNetObjectReference<DateRangePicker> _reference;

        /// <summary>
        /// Opens the popup.
        /// </summary>
        public async Task Open()
        {
            // If the popup is visible, there is nothing to wait for. An OnOpened handler can call this method.
            if (_disposed || Visible) return;

            if (_opening != null)
            {
                await _opening.Task;
                return;
            }

            var opening = _opening = new TaskCompletionSource();
            try
            {
                await OpenAsync(opening);
            }
            finally
            {
                if (_opening == opening) _opening = null;
                opening.SetResult();
            }
        }

        private async Task OpenAsync(TaskCompletionSource opening)
        {
            Render = true;

            await Task.Yield();
            if (_opening != opening) return;

            SyncTimes();

            var label = LabelOfSelection();
            if (label != null)
            {
                ChosenLabel = label;
                if (AlwaysShowCalendars != true) CalendarsVisible = false;
            }
            else if (CalendarsVisible || AlwaysShowCalendars == true)
            {
                ChosenLabel = CustomRangeLabel;
                CalendarsVisible = true;
            }
            else if (Ranges?.Count > 0)
            {
                ChosenLabel = TStartDate.HasValue ? CustomRangeLabel : null;
            }

            // Render the popup now, because the script must measure it.
            await InvokeAsync(StateHasChanged);

            var module = await Module;
            if (_opening != opening) return;

            _listening = true;
            await module.InvokeVoidAsync("addClickOutsideEvent", ContainerId, Id, _reference ??= DotNetObjectReference.Create(this));
            if (_opening != opening) return;

            await module.InvokeVoidAsync("getPickerPosition", ContainerId, Id,
                Enum.GetName(typeof(DropsType), Drops).ToLowerInvariant(), Enum.GetName(typeof(SideType), Opens).ToLowerInvariant());
            if (_opening != opening) return;

            // The popup is open. The parent can hide it while the handlers are in progress, and then Open() must open it again.
            _opening = null;
            Visible = true;
            await InvokeAsync(StateHasChanged);
            await OnOpened.InvokeAsync(null);
            if (AutoAdjustCalendars == true || Prerender != true) await AdjustCalendars();
        }

        /// <summary>
        /// Returns the label of the predefined range that has the selected days, or null.
        /// </summary>
        private string LabelOfSelection()
        {
            var labels = Ranges?
                .Where(r => r.Value.Start.Date == TStartDate?.Date && r.Value.End.Date == TEndDate?.Date)
                .Select(r => r.Key)
                .ToList();

            // More than one range can have the same days. Keep the range that the user selected.
            return labels?.Contains(ChosenLabel) == true ? ChosenLabel : labels?.FirstOrDefault();
        }

        private void UpdateLabel()
        {
            if (Ranges?.Count > 0) ChosenLabel = LabelOfSelection() ?? (TStartDate.HasValue ? CustomRangeLabel : null);
        }

        public virtual async Task AdjustCalendars()
        {
            Prerender = true;

            var (left, right) = MonthsOfSelection();

            // Always do this the first time, because the handlers of the month change load the initial data.
            var needAdjust = !_adjusted || !IsSameMonth(LeftCalendar.Month, left) || !IsSameMonth(RightCalendar.Month, right);
            _adjusted = true;

            if (needAdjust) await MonthChanged(left, right);
        }

        private bool _adjusted;

        private static bool IsSameMonth(DateTimeOffset a, DateTimeOffset b) => a.Year == b.Year && a.Month == b.Month;

        private (DateTimeOffset Left, DateTimeOffset Right) MonthsOfSelection()
        {
            // If there is no selection, show the current month or the nearest month in the limits.
            DateTimeOffset defaultMonth = DateTime.Today;
            if (defaultMonth.Date > MaxDate?.Date) defaultMonth = MaxDate.Value;
            else if (defaultMonth.Date < MinDate?.Date) defaultMonth = MinDate.Value;

            var newLeftMonth = TStartDate ?? defaultMonth;
            var newRightMonth = LinkedCalendars == true
                ? AddMonths(newLeftMonth, 1)
                : (TEndDate ?? AddMonths(newLeftMonth, 1));

            if (IsSameMonth(newLeftMonth, newRightMonth)) newRightMonth = AddMonths(newRightMonth, 1);

            return (newLeftMonth, newRightMonth);
        }

        /// <summary>
        /// Opens the popup if it is closed. Closes the popup if it is open.
        /// </summary>
        public async Task Toggle()
        {
            if (Visible || _opening != null) await Close();
            else await Open();
        }

        /// <summary>
        /// Closes the popup.
        /// </summary>
        public async Task Close()
        {
            _opening = null;
            Visible = false;

            // Hide the popup and raise the event immediately. Do not wait for slow user functions.
            // If the event occurs later, the user can open the popup before it, and OnClosed occurs after OnOpened.
            var update = RecalculateAndRenderAsync();
            if (!update.IsCompleted) await InvokeAsync(StateHasChanged);

            await OnClosed.InvokeAsync(null);
            await update;
        }

        /// <summary>
        /// Updates the two calendars and renders. Renders also if a user function fails.
        /// </summary>
        private async Task RecalculateAndRenderAsync()
        {
            try
            {
                await RecalculateAsync();
            }
            finally
            {
                await InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// The script calls this method when the user clicks outside the picker.
        /// </summary>
        [JSInvokable]
        public virtual async Task InvokeClickOutside()
        {
            if (Visible && CloseOnOutsideClick == true)
            {
                await ClickCancel(null);
                StateHasChanged();
            }
        }

        private PickerContainer _usedContainer;

        private void RenderInContainer(RenderFragment popup)
        {
            if (!ReferenceEquals(_usedContainer, Container)) _usedContainer?.Clear(this);
            _usedContainer = Container;
            Container?.SetContent(this, popup);
        }

        private async Task RemoveListeners()
        {
            _listening = false;
            try
            {
                var module = await Module;
                await module.InvokeVoidAsync("removeListeners", ContainerId);
            }
            catch (Exception ex) when (IsBrowserGone(ex))
            {
            }
        }

        private static bool IsBrowserGone(Exception ex) => ex is JSDisconnectedException or OperationCanceledException;

        /// <summary>
        /// The renderer calls only this method, and not Dispose(). But a derived picker can have its own Dispose().
        /// If the derived picker also implements IAsyncDisposable, the renderer calls the method of the derived picker, not this method.
        /// </summary>
        async ValueTask IAsyncDisposable.DisposeAsync()
        {
            try
            {
                (this as IDisposable)?.Dispose();
            }
            finally
            {
                await DisposeAsync();
            }
        }

        public async ValueTask DisposeAsync()
        {
            if (_disposed) return;
            _disposed = true;

            _opening = null;

            RunningTaskToken?.Cancel();
            RunningTaskToken?.Dispose();
            RunningTaskToken = null;

            _usedContainer?.Clear(this);

            try
            {
                if (_listening) await RemoveListeners();
                if (_module != null)
                {
                    var module = await _module;
                    await module.DisposeAsync();
                }
            }
            catch (Exception ex) when (IsBrowserGone(ex) || ex is JSException or InvalidOperationException)
            {
                // No cleanup is necessary, because the page is closed or the script did not load.
            }
            finally
            {
                _reference?.Dispose();
            }
        }
    }
}

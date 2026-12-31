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
        /// Guid for container id used for JSInterop 
        /// </summary>
        public string ContainerId { get; set; } = Guid.NewGuid().ToString();

        /// <summary>
        /// Id for input field used for JSInterop 
        /// </summary>
        [Parameter]
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string ParentId => Id;

        public delegate (bool startDateParsed, bool endDateParsed) DateParsingDelegate(string value, out DateTimeOffset startDate, out DateTimeOffset endDate);

        /// <summary>
        /// Attach a named properties config object to this instance of datepicker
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
        /// Picker positioning container
        /// </summary>
        [Parameter]
        public PickerContainer Container { get; set; }

        /// <summary>
        /// Custom picker input template
        /// </summary>
        [Parameter]
        public RenderFragment<DateRangePicker> PickerTemplate { get; set; }

        /// <summary>
        /// Custom picker buttons template
        /// </summary>
        [Parameter]
        public RenderFragment<DateRangePicker> ButtonsTemplate { get; set; }

        /// <summary>
        /// Custom picker input template
        /// </summary>
        [Parameter]
        public RenderFragment<CalendarItem> DayTemplate { get; set; }

        /// <summary>
        /// Picker popup visibility. Use Open() instead.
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
        /// Triggered when the apply button is clicked, or when a predefined range is clicked
        /// </summary>
        [Parameter]
        public EventCallback<DateRange> OnRangeSelect { get; set; }

        /// <summary>
        /// Triggered when the picker reset by user
        /// </summary>
        [Parameter]
        public EventCallback OnReset { get; set; }

        /// <summary>An event that is invoked when the DatePicker is opened.</summary>
        [Parameter]
        public EventCallback OnOpened { get; set; }

        /// <summary>An event that is invoked when the DatePicker is closed.</summary>
        [Parameter]
        public EventCallback OnClosed { get; set; }

        /// <summary>An event that is invoked on backdrop click (false) or cancel button click (true).</summary>
        [Parameter]
        public EventCallback<bool> OnCancel { get; set; }

        /// <summary>An event that is invoked when left or right calendar's month changed.</summary>
        [Parameter]
        public EventCallback OnMonthChanged { get; set; }

        /// <summary>An event that is invoked when left or right calendar's month changed.</summary>
        [Parameter]
        public EventCallback<CancellationToken> OnMonthChangedAsync { get; set; }

        /// <summary>An event that is invoked when StartDate is selected</summary>
        [Parameter]
        public EventCallback<DateTimeOffset> OnSelectionStart { get; set; }

        /// <summary>An event that is invoked when EndDate is selected but before apply button is clicked</summary>
        [Parameter]
        public EventCallback<DateTimeOffset> OnSelectionEnd { get; set; }

        /// <summary>
        /// An event that is invoked when the StartDate is changed when TimePicker is enabled
        /// </summary>
        [Parameter]
        public EventCallback<TimeSpan> OnStartTimeChanged { set; get; }

        /// <summary>
        /// An event that is invoked when the EndDate is changed when TimePicker is enabled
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

        // The informational version also differs between prereleases of the same version
        private static readonly string ImportPath = "./_content/BlazorDateRangePicker/clickAndPositionHandler.js?v=" +
            Uri.EscapeDataString(
                typeof(DateRangePicker).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                ?? typeof(DateRangePicker).Assembly.GetName().Version.ToString());

        private Task<IJSObjectReference> Module
        {
            get
            {
                // Try again after a network failure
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

            _defaultAutoApply = _config.AutoApply ?? (SingleDatePicker == true && TimePicker == false ? true : null);
            _defaultShowOnlyOneCalendar = _config.ShowOnlyOneCalendar ?? (SingleDatePicker == true ? true : null);
            ApplyDefaults();

            // Dates from the config do not pass through SetParametersAsync.
            // Their time is used when it is specified, midnight means a date without time.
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
                // The first render already shows the right months, see AdjustCalendars
                var (left, right) = MonthsOfSelection();
                LeftCalendar.SetMonth(left);
                RightCalendar.SetMonth(right);
            }
        }

        private static readonly TimeSpan EndOfDay = TimeSpan.FromDays(1) - TimeSpan.FromTicks(1);

        private DateRangePickerConfig _config;
        private bool? _defaultAutoApply;
        private bool? _defaultShowOnlyOneCalendar;

        // Culture the format, clock and first day were taken from, and which of them were
        private CultureInfo _appliedCulture;
        private bool _cultureFormat;
        private bool _cultureClock;
        private bool _cultureFirstDay;

        /// <summary>
        /// A parent that passes null sets the property to null on every render, not only on the first one.
        /// Dates, limits, ranges and functions are not listed here: null is a value for them.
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

            var cultureChanged = !ReferenceEquals(Culture, _appliedCulture);
            _appliedCulture = Culture;

            if (string.IsNullOrEmpty(DateFormat) || (_cultureFormat && cultureChanged))
            {
                _cultureFormat = string.IsNullOrEmpty(_config.DateFormat);
                DateFormat = _cultureFormat ? Culture.DateTimeFormat.ShortDatePattern : _config.DateFormat;
            }

            if (TimePicker24Hour == null || (_cultureClock && cultureChanged))
            {
                _cultureClock = _config.TimePicker24Hour == null;
                TimePicker24Hour = _config.TimePicker24Hour ?? !Uses12HourClock(Culture);
            }

            if (FirstDayOfWeek == null || (_cultureFirstDay && cultureChanged))
            {
                _cultureFirstDay = _config.FirstDayOfWeek == null;
                FirstDayOfWeek = _config.FirstDayOfWeek ?? Culture.DateTimeFormat.FirstDayOfWeek;
            }
        }

        /// <summary>
        /// "h" is the hour of a 12-hour clock, quoted and escaped characters are plain text.
        /// The position or presence of AM/PM says nothing: ko-KR has it first, my-MM has it with a 24-hour clock.
        /// </summary>
        private static bool Uses12HourClock(CultureInfo culture) =>
            Regex.Replace(culture.DateTimeFormat.LongTimePattern, @"'[^']*'|""[^""]*""|\\.", string.Empty).Contains('h');

        private static DateTimeOffset? AddDefaultTime(DateTimeOffset? date, TimeSpan time) =>
            date?.TimeOfDay == TimeSpan.Zero ? ToLocal(date.Value.Date.Add(time)) : date;

        /// <summary>
        /// The first and the last supported days may not exist in the local time zone, they get the zero offset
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
        /// Shows the time of the selected dates in the time pickers
        /// </summary>
        private void SyncTimes()
        {
            StartTime = TStartDate?.TimeOfDay ?? InitialStartTime ?? TimeSpan.Zero;
            EndTime = TEndDate?.TimeOfDay ?? InitialEndTime ?? EndOfDay;
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            // The keyboard does not wait for user functions that load a month
            var keyboard = firstRender && Inline == true ? AddKeyboard() : Task.CompletedTask;
            if (firstRender && Prerender == true) await AdjustCalendars();
            await keyboard;

            // Here and not in Close(): the events must not wait for the browser, and the parent can hide the popup too
            if (_listening && !Visible && _opening == null && Inline != true) await RemoveListeners();
        }

        /// <summary>
        /// An inline picker works without the script, only the keys do not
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

            if (parameters.TryGetValue(nameof(EndDate), out DateTimeOffset? endDate) && endDate != EndDate)
            {
                TEndDate = endDate;
            }

            if (parameters.TryGetValue(nameof(StartDate), out DateTimeOffset? startDate) && startDate != StartDate)
            {
                TStartDate = startDate;
                var singleDatePicker = parameters.TryGetValue(nameof(SingleDatePicker), out bool? enabled) && enabled == true;
                if (SingleDatePicker == true || singleDatePicker)
                {
                    EndDate = TStartDate;
                    TEndDate = TStartDate;
                }
            }

            // Before the initialization the dates and times are set by OnInitialized
            if (_config != null)
            {
                if (TStartDate.HasValue && TStartDate != previousStart) StartTime = TStartDate.Value.TimeOfDay;
                if (TEndDate.HasValue && TEndDate != previousEnd) EndTime = TEndDate.Value.TimeOfDay;
            }

            // Values passed by the parent do not follow the culture
            if (parameters.TryGetValue(nameof(DateFormat), out string _)) _cultureFormat = false;
            if (parameters.TryGetValue(nameof(TimePicker24Hour), out bool? _)) _cultureClock = false;
            if (parameters.TryGetValue(nameof(FirstDayOfWeek), out DayOfWeek? _)) _cultureFirstDay = false;

            // The popup is opened and closed without the parent, the same value again is not a request to do it
            _keptVisible = null;
            if (parameters.TryGetValue(nameof(Visible), out bool visible))
            {
                if (visible == _receivedVisible) _keptVisible = Visible;
                _receivedVisible = visible;
            }

            await base.SetParametersAsync(parameters);
        }

        private bool? _receivedVisible;
        private bool? _keptVisible;

        protected override async Task OnParametersSetAsync()
        {
            if (_keptVisible.HasValue) Visible = _keptVisible.Value;

            ApplyDefaults();
            LeftCalendar.FirstDayOfWeek = RightCalendar.FirstDayOfWeek = FirstDayOfWeek.Value;

            if (TimePicker == true && AutoApply == true) AutoApply = false;
            await RecalculateAsync();
        }

        private int _recalculation;

        /// <summary>
        /// Updates both calendars. If called again while user functions are running, only the latest call completes.
        /// </summary>
        private async Task RecalculateAsync()
        {
            var current = ++_recalculation;

            // Both calendars must be ready to render before the first await
            LeftCalendar.Layout();
            RightCalendar.Layout();

            await LeftCalendar.CalculateCalendar();
            if (current != _recalculation) return;
            await RightCalendar.CalculateCalendar();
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

        // Number of the latest text, an answer about an older one must not be applied
        private int _inputVersion;

        public virtual async Task OnTextInput(ChangeEventArgs e)
        {
            var version = ++_inputVersion;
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

            if (single) endDate = startDate;
            if (!ApplyLimits(ref startDate, ref endDate)) return;

            if (await IsTypedDayDisabled(startDate) || await IsTypedDayDisabled(endDate)) return;
            if (version != _inputVersion) return;

            // A custom parser has no way to tell midnight from a date without time
            if (CustomParseFunction != null || !FormatHasTime)
            {
                if (startDate.TimeOfDay == TimeSpan.Zero) startDate = SafeSetStartTime(startDate);
                if (endDate.TimeOfDay == TimeSpan.Zero) endDate = SafeSetEndTime(endDate);
            }

            TStartDate = startDate;
            TEndDate = single ? startDate : endDate;
            KeepOrder();
            EditText = null;
            await ClickApply(null);
        }

        /// <summary>
        /// Moves the typed dates into the limits, false if it is not possible.
        /// MinDate and MaxDate limit days, spans are exact to the time. Wall clock values are compared:
        /// the length of a span must not depend on a clock change in between.
        /// </summary>
        private bool ApplyLimits(ref DateTimeOffset startDate, ref DateTimeOffset endDate)
        {
            if (startDate.Date < MinDate?.Date) startDate = ToLocal(MinDate.Value.Date);

            if (SingleDatePicker == true)
            {
                if (startDate.Date > MaxDate?.Date) startDate = ToLocal(MaxDate.Value.Date);
                endDate = startDate;
            }
            else
            {
                if (endDate.Date > MaxDate?.Date) endDate = ToLocal(MaxDate.Value.Date);

                if (MaxSpan.HasValue)
                {
                    var limit = AddSpan(startDate.DateTime, MaxSpan.Value);
                    if (endDate.DateTime >= limit && limit != DateTime.MaxValue) endDate = ToLocal(limit.AddTicks(-1).Date);
                }

                if (MinSpan.HasValue)
                {
                    var limit = AddSpan(startDate.DateTime, MinSpan.Value);
                    if (endDate.DateTime < limit) endDate = ToLocal(limit.Date);
                }
            }

            return startDate.DateTime <= endDate.DateTime
                && !(startDate.Date < MinDate?.Date)
                && !(endDate.Date > MaxDate?.Date);
        }

        private static DateTime AddSpan(DateTime date, TimeSpan span) =>
            span < DateTime.MaxValue - date ? date + span : DateTime.MaxValue;

        /// <summary>
        /// User functions get the same value as for a calendar cell, noon with the zero offset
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

            // The date format may contain dashes too, find the one that separates two dates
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
            // The first and the last supported days may not exist in the local time zone
            || DateTimeOffset.TryParseExact(value.Trim(), DateFormat, Culture, DateTimeStyles.AssumeUniversal, out date);

        public void LostFocus(FocusEventArgs _)
        {
            EditText = null;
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
        /// Stays on the same date when the supported dates end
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

            // Before the first await, otherwise an older change that is still running could cancel this one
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
                await RecalculateAsync();
                if (token.IsCancellationRequested) return;

                await OnMonthChanged.InvokeAsync(null);
                if (token.IsCancellationRequested) return;

                if (OnMonthChangedAsync.HasDelegate)
                {
                    await OnMonthChangedAsync.InvokeAsync(token);
                    if (token.IsCancellationRequested) return;

                    // The handler loads the data the day functions work with
                    await RecalculateAsync();
                }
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
        /// Clicks on days and changes of select boxes cannot return a task,
        /// this method passes their exceptions to the renderer as if they did
        /// </summary>
        internal async void Observe(Task task)
        {
            try
            {
                await task;
            }
            catch (Exception ex)
            {
                // Not an error for event handlers of components either
                if (task.IsCanceled) return;

#if NET8_0_OR_GREATER
                await DispatchExceptionAsync(ex);
#else
                // An exception thrown while rendering reaches ErrorBoundary, wait for the current render to finish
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
            var previousEnd = EndTime;

            StartTime = start;
            TStartDate = TStartDate.HasValue ? SafeSetStartTime(TStartDate.Value) : null;
            if (SingleDatePicker == true)
            {
                EndTime = start;
                TEndDate = TStartDate;
            }
            KeepOrder();

            await OnStartTimeChanged.InvokeAsync(start);
            if (EndTime != previousEnd) await OnEndTimeChanged.InvokeAsync(EndTime);
        }

        private async Task EndTimeChanged(TimeSpan end)
        {
            EndTime = end;
            TEndDate = TEndDate.HasValue ? SafeSetEndTime(TEndDate.Value) : null;
            if (SingleDatePicker == true)
            {
                StartTime = end;
                TStartDate = TEndDate;
            }
            KeepOrder();

            await OnEndTimeChanged.InvokeAsync(EndTime);
        }

        /// <summary>
        /// On the same day the end time may be before the start time, the end is moved to the start then
        /// </summary>
        private void KeepOrder()
        {
            if (TStartDate?.Date == TEndDate?.Date && TStartDate?.DateTime > TEndDate?.DateTime)
            {
                TEndDate = TStartDate;
                EndTime = StartTime;
            }
        }

        public virtual async Task ClickDate(DateTimeOffset date)
        {
            HoverDate = null;
            if (SingleDatePicker == true || TEndDate.HasValue || TStartDate == null || date.Date < TStartDate.Value.Date)
            {
                // picking start
                TEndDate = null;
                TStartDate = SafeSetStartTime(date);
                await OnSelectionStart.InvokeAsync(TStartDate.Value);
            }
            else
            {
                // picking end
                TEndDate = SafeSetEndTime(date);
                KeepOrder();
                await OnSelectionEnd.InvokeAsync(TEndDate.Value);
                if (AutoApply == true)
                {
                    await ClickApply(null);
                }
            }

            if (SingleDatePicker == true)
            {
                TStartDate = SafeSetStartTime(date);
                TEndDate = TStartDate;
                if (AutoApply == true) await ClickApply(null);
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

        public async Task ClickApply(MouseEventArgs e)
        {
            await Close();

            // The parent may render between the events and pass its old dates back
            var (start, end) = (TStartDate, TEndDate);

            StartDate = start;
            await StartDateChanged.InvokeAsync(start);

            EndDate = end;
            await EndDateChanged.InvokeAsync(end);

            if (start.HasValue && end.HasValue)
            {
                await OnRangeSelect.InvokeAsync(new DateRange
                {
                    Start = start.Value,
                    End = end.Value
                });
            }
        }

        public async Task ClickCancel(MouseEventArgs e)
        {
            TStartDate = StartDate;
            TEndDate = SingleDatePicker == true ? StartDate : EndDate;
            HoverDate = null;
            SyncTimes();

            await Close();
            await OnCancel.InvokeAsync(e != null);
        }

        // The opening in progress, it takes several calls to the browser
        private Task _opening;
        private int _openVersion;

        // The script has listeners for this popup
        private bool _listening;
        private bool _disposed;
        private DotNetObjectReference<DateRangePicker> _reference;

        /// <summary>
        /// Show picker popup
        /// </summary>
        public async Task Open()
        {
            // Visible first: OnOpened handlers may call this method, the opening is not finished for them yet
            if (_disposed || Visible) return;

            if (_opening != null)
            {
                await _opening;
                return;
            }

            var opening = _opening = OpenAsync(++_openVersion);
            try
            {
                await opening;
            }
            finally
            {
                if (ReferenceEquals(_opening, opening)) _opening = null;
            }
        }

        /// <summary>
        /// Close() changes the version, the opening stops then
        /// </summary>
        private async Task OpenAsync(int version)
        {
            Render = true;

            await Task.Yield();
            if (version != _openVersion) return;

            SyncTimes();

            // Several ranges may cover the same days, keep the one chosen by the user
            var selectedLabels = Ranges?
                .Where(r => r.Value.Start.Date == TStartDate?.Date && r.Value.End.Date == TEndDate?.Date)
                .Select(r => r.Key)
                .ToList();
            if (selectedLabels?.Count > 0)
            {
                if (!selectedLabels.Contains(ChosenLabel)) ChosenLabel = selectedLabels[0];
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

            // The script measures the popup
            await InvokeAsync(StateHasChanged);

            var module = await Module;
            if (version != _openVersion) return;

            _listening = true;
            await module.InvokeVoidAsync("addClickOutsideEvent", ContainerId, Id, _reference ??= DotNetObjectReference.Create(this));
            if (version != _openVersion) return;

            await module.InvokeVoidAsync("getPickerPosition", ContainerId, Id,
                Enum.GetName(typeof(DropsType), Drops).ToLowerInvariant(), Enum.GetName(typeof(SideType), Opens).ToLowerInvariant());
            if (version != _openVersion) return;

            Visible = true;
            await InvokeAsync(StateHasChanged);
            await OnOpened.InvokeAsync(null);
            if (AutoAdjustCalendars == true || Prerender != true) await AdjustCalendars();
        }

        public virtual async Task AdjustCalendars()
        {
            Prerender = true;

            var (left, right) = MonthsOfSelection();

            // The first time always: the handlers of the month change load the initial data
            var needAdjust = !_adjusted || !IsSameMonth(LeftCalendar.Month, left) || !IsSameMonth(RightCalendar.Month, right);
            _adjusted = true;

            if (needAdjust) await MonthChanged(left, right);
        }

        private bool _adjusted;

        private static bool IsSameMonth(DateTimeOffset a, DateTimeOffset b) => a.Year == b.Year && a.Month == b.Month;

        private (DateTimeOffset Left, DateTimeOffset Right) MonthsOfSelection()
        {
            // Nothing is selected: show today or the nearest month with available dates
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
        /// Toggle picker popup state
        /// </summary>
        public async Task Toggle()
        {
            if (Visible || _opening != null) await Close();
            else await Open();
        }

        /// <summary>
        /// Close picker popup
        /// </summary>
        public async Task Close()
        {
            _openVersion++;
            _opening = null;
            Visible = false;

            // The popup is hidden without waiting for slow functions, and also if they fail
            var recalculation = RecalculateAsync();
            try
            {
                if (!recalculation.IsCompleted) await InvokeAsync(StateHasChanged);
                await recalculation;
            }
            finally
            {
                await InvokeAsync(StateHasChanged);
            }

            await OnClosed.InvokeAsync(null);
        }

        /// <summary>
        /// JSInvokable callback to handle outside click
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

        public async ValueTask DisposeAsync()
        {
            if (_disposed) return;
            _disposed = true;

            _openVersion++;
            _opening = null;

            RunningTaskToken?.Cancel();
            RunningTaskToken?.Dispose();
            RunningTaskToken = null;

            _usedContainer?.Clear(this);

            // The renderer calls only DisposeAsync when a component has both, derived pickers may rely on Dispose
            if (this is IDisposable derived) derived.Dispose();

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
                // There is nothing left to clean up: the page is gone or the script has not been loaded
            }
            finally
            {
                _reference?.Dispose();
            }
        }
    }
}

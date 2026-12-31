using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace BlazorDateRangePicker.Tests;

/// <summary>A second action of the user or a render of the parent occurs while a handler or a user function is slow.</summary>
public class ConcurrencyTests : PickerTestBase
{
    private readonly List<string> _log = [];

    /// <summary>A page with bound dates. The handlers use the same render rules as a real page.</summary>
    private class Page : ComponentBase
    {
        public DateTimeOffset? Start { get; set; } = D(2024, 5, 10);
        public DateTimeOffset? End { get; set; } = D(2024, 5, 20);
        public Func<Task> StartChanged { get; set; } = () => Task.CompletedTask;
        public Dictionary<string, object> Parameters { get; } = [];
        public DateRangePicker Picker { get; private set; }
        public bool Ready { get; set; }

        public EventCallback On(Func<Task> handler) => EventCallback.Factory.Create(this, handler);
        public EventCallback<T> On<T>(Func<T, Task> handler) => EventCallback.Factory.Create(this, handler);
        public void Refresh() => StateHasChanged();

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            if (!Ready) return;
            builder.OpenComponent<DateRangePicker>(0);
            builder.AddAttribute(1, "StartDate", Start);
            builder.AddAttribute(2, "EndDate", End);
            builder.AddAttribute(3, "StartDateChanged", On<DateTimeOffset?>(v => { Start = v; return StartChanged(); }));
            builder.AddAttribute(4, "EndDateChanged", On<DateTimeOffset?>(v => { End = v; return Task.CompletedTask; }));
            builder.AddMultipleAttributes(5, Parameters);
            builder.AddComponentReferenceCapture(6, picker => Picker = (DateRangePicker)picker);
            builder.CloseComponent();
        }
    }

    private async Task<IRenderedComponent<Page>> RenderPage(Action<Page> configure = null)
    {
        var cut = Render<Page>();
        await cut.InvokeAsync(() =>
        {
            configure?.Invoke(cut.Instance);
            cut.Instance.Ready = true;
            cut.Instance.Refresh();
        });
        return cut;
    }

    private static Task Open(IRenderedComponent<Page> cut) => cut.InvokeAsync(() => cut.Instance.Picker.Open());
    private static Task ClickOutside(IRenderedComponent<Page> cut) => cut.InvokeAsync(() => cut.Instance.Picker.InvokeClickOutside());
    private static IElement Day(IRenderedComponent<Page> cut, int day) =>
        cut.FindAll(".left tbody td:not(.ends)").First(td => td.TextContent.Trim() == day.ToString());
    private static (int?, int?) Bound(IRenderedComponent<Page> cut) => (cut.Instance.Start?.Day, cut.Instance.End?.Day);
    private static (int?, int?) Displayed(IRenderedComponent<Page> cut) => (cut.Instance.Picker.TStartDate?.Day, cut.Instance.Picker.TEndDate?.Day);

    private static Task Select(IRenderedComponent<Page> cut, int start, int end)
    {
        Day(cut, start).Click();
        Day(cut, end).Click();
        return cut.Find(".applyBtn").ClickAsync();
    }

    /// <summary>The first call waits for the gate. The other calls complete immediately.</summary>
    private static Func<Task> FirstCallWaits(TaskCompletionSource gate)
    {
        var calls = 0;
        return () => calls++ == 0 ? gate.Task : Task.CompletedTask;
    }

    private static void SlowApply(Page page, string slowEvent, TaskCompletionSource gate)
    {
        var handler = FirstCallWaits(gate);
        if (slowEvent == "StartDateChanged") page.StartChanged = handler;
        else page.Parameters["OnClosed"] = page.On(handler);
    }

    [Theory]
    [InlineData("StartDateChanged")]
    [InlineData("OnClosed")]
    public async Task Newer_apply_wins_over_a_slow_older_apply(string slowEvent)
    {
        var gate = new TaskCompletionSource();
        var cut = await RenderPage(p =>
        {
            SlowApply(p, slowEvent, gate);
            p.Parameters["OnRangeSelect"] = p.On<DateRange>(r => { _log.Add($"{r.Start.Day}-{r.End.Day}"); return Task.CompletedTask; });
        });
        await Open(cut);
        var older = Select(cut, 1, 3);
        await Open(cut);
        await Select(cut, 25, 28);

        await cut.InvokeAsync(gate.SetResult);
        await older;

        Assert.Equal((25, 28), Bound(cut));
        Assert.Equal((25, 28), Displayed(cut));
        Assert.Equal(["25-28"], _log);
    }

    [Theory]
    [InlineData("StartDateChanged")]
    [InlineData("OnClosed")]
    public async Task Cancel_during_a_slow_apply_goes_back_to_the_applied_range(string slowEvent)
    {
        var gate = new TaskCompletionSource();
        var cut = await RenderPage(p => SlowApply(p, slowEvent, gate));
        await Open(cut);
        var applying = Select(cut, 1, 3);
        await Open(cut);
        Day(cut, 15).Click();
        await ClickOutside(cut);

        await cut.InvokeAsync(gate.SetResult);
        await applying;

        Assert.Equal((1, 3), Bound(cut));
        Assert.Equal((1, 3), Displayed(cut));
    }

    // Blazor renders the parent before the next event if a handler of the apply is asynchronous.
    [Theory]
    [InlineData("start", true)]
    [InlineData("end", true)]
    [InlineData("start", false)]
    [InlineData("end", false)]
    public async Task Apply_uses_a_date_that_the_parent_changes_in_StartDateChanged(string date, bool isAsync)
    {
        var cut = await RenderPage(p =>
        {
            p.StartChanged = async () =>
            {
                if (date == "start") p.Start = D(2024, 5, 2);
                else p.End = D(2024, 5, 9);
                if (isAsync) await Task.Yield();
            };
            p.Parameters["OnClosed"] = p.On(async () => await Task.Yield());
            p.Parameters["OnRangeSelect"] = p.On<DateRange>(r => { _log.Add($"{r.Start.Day}-{r.End.Day}"); return Task.CompletedTask; });
        });
        await Open(cut);

        await Select(cut, 1, 3);

        var expected = date == "start" ? (2, 3) : (1, 9);
        Assert.Equal(expected, Bound(cut));
        Assert.Equal(expected, Displayed(cut));
        Assert.Equal([$"{expected.Item1}-{expected.Item2}"], _log);
    }

    // The application can change the two dates after it gets the end date.
    [Fact]
    public async Task OnRangeSelect_has_the_dates_that_the_parent_changes_in_EndDateChanged()
    {
        var cut = await RenderPage(p =>
        {
            p.Parameters["EndDateChanged"] = p.On<DateTimeOffset?>(async _ =>
            {
                (p.Start, p.End) = (D(2024, 5, 1), D(2024, 5, 31));
                await Task.Yield();
            });
            p.Parameters["OnRangeSelect"] = p.On<DateRange>(r => { _log.Add($"{r.Start.Day}-{r.End.Day}"); return Task.CompletedTask; });
        });
        await Open(cut);

        await Select(cut, 12, 15);

        Assert.Equal((1, 31), Displayed(cut));
        Assert.Equal(["1-31"], _log);
    }

    // The application can set the property of the picker directly. It can also set the same end date as before.
    [Theory]
    [InlineData(18)]
    [InlineData(20)]
    public async Task Apply_uses_TEndDate_that_a_StartDateChanged_handler_sets(int day)
    {
        var cut = await RenderPage(p =>
        {
            p.StartChanged = () => { p.Picker.TEndDate = D(2024, 5, day); return Task.CompletedTask; };
            p.Parameters["OnRangeSelect"] = p.On<DateRange>(r => { _log.Add($"{r.Start.Day}-{r.End.Day}"); return Task.CompletedTask; });
        });
        await Open(cut);

        await Select(cut, 12, 15);

        Assert.Equal((12, day), Bound(cut));
        Assert.Equal((12, day), Displayed(cut));
        Assert.Equal([$"12-{day}"], _log);
    }

    // The parent does not store the new dates. It only renders, and passes its old dates again.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Parent_that_only_renders_does_not_change_the_applied_range(bool single)
    {
        var cut = await RenderPage(p =>
        {
            if (single) p.Parameters["SingleDatePicker"] = true;
            p.Parameters["StartDateChanged"] = p.On<DateTimeOffset?>(async v => { _log.Add($"start {v?.Day}"); await Task.Yield(); });
            p.Parameters["EndDateChanged"] = p.On<DateTimeOffset?>(async v => { _log.Add($"end {v?.Day}"); await Task.Yield(); });
            p.Parameters["OnRangeSelect"] = p.On<DateRange>(r => { _log.Add($"{r.Start.Day}-{r.End.Day}"); return Task.CompletedTask; });
        });

        for (var i = 0; i < 2; i++)
        {
            _log.Clear();
            await Open(cut);
            if (single) await cut.InvokeAsync(() => cut.Instance.Picker.ClickDate(D(2024, 5, 3)));
            else await Select(cut, 1, 3);

            Assert.Equal(single ? ["start 3", "end 3", "3-3"] : ["start 1", "end 3", "1-3"], _log);
        }
    }

    [Fact]
    public async Task Cancel_keeps_an_end_date_that_a_slow_handler_set()
    {
        var gate = new TaskCompletionSource();
        var cut = await RenderPage(p => p.StartChanged = () => { p.Picker.TEndDate = D(2024, 5, 18); return gate.Task; });
        await Open(cut);
        var applying = Select(cut, 12, 15);
        await Open(cut);
        await ClickOutside(cut);

        await cut.InvokeAsync(gate.SetResult);
        await applying;

        Assert.Equal((12, 18), Bound(cut));
        Assert.Equal((12, 18), Displayed(cut));
    }

    [Fact]
    public async Task Cancel_shows_the_dates_that_the_parent_changed_during_a_new_selection()
    {
        var gate = new TaskCompletionSource();
        var cut = await RenderPage(p => p.Parameters["OnRangeSelect"] = p.On<DateRange>(_ => gate.Task));
        await Open(cut);
        var applying = Select(cut, 1, 3);
        await Open(cut);
        Day(cut, 15).Click();
        await cut.InvokeAsync(() =>
        {
            cut.Instance.End = D(2024, 5, 31);
            cut.Instance.Refresh();
        });

        await ClickOutside(cut);

        Assert.Equal((1, 31), Bound(cut));
        Assert.Equal((1, 31), Displayed(cut));
        await cut.InvokeAsync(gate.SetResult);
        await applying;
        Assert.Equal((1, 31), Displayed(cut));
    }

    // The page stores the new date only after a slow operation. During this time, it renders with the old date.
    [Fact]
    public async Task Second_cancel_during_a_slow_apply_does_not_bring_back_the_old_dates()
    {
        var gate = new TaskCompletionSource();
        var cut = await RenderPage(p =>
        {
            p.Parameters["StartDateChanged"] = p.On<DateTimeOffset?>(async v => { await gate.Task; p.Start = v; });
            p.Parameters["OnRangeSelect"] = p.On<DateRange>(r => { _log.Add($"{r.Start.Day}-{r.End.Day}"); return Task.CompletedTask; });
        });
        await Open(cut);
        var applying = Select(cut, 1, 3);

        for (var i = 0; i < 2; i++)
        {
            await Open(cut);
            await ClickOutside(cut);
            Assert.Equal((1, 3), Displayed(cut));
        }

        await cut.InvokeAsync(gate.SetResult);
        await applying;
        Assert.Equal((1, 3), Bound(cut));
        Assert.Equal(["1-3"], _log);
    }

    [Fact]
    public async Task Cancel_keeps_a_date_that_a_slow_EndDateChanged_handler_set()
    {
        var gate = new TaskCompletionSource();
        var cut = await RenderPage(p =>
        {
            p.Parameters["EndDateChanged"] = p.On<DateTimeOffset?>(v =>
            {
                p.End = v;
                p.Picker.TEndDate = D(2024, 5, 8);
                return gate.Task;
            });
            p.Parameters["OnRangeSelect"] = p.On<DateRange>(r => { _log.Add($"{r.Start.Day}-{r.End.Day}"); return Task.CompletedTask; });
        });
        await Open(cut);
        var applying = Select(cut, 1, 3);
        await Open(cut);
        await ClickOutside(cut);

        await cut.InvokeAsync(gate.SetResult);
        await applying;

        Assert.Equal((1, 8), Displayed(cut));
        Assert.Equal(["1-8"], _log);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Apply_uses_a_date_that_the_parent_changes_after_a_cancel(bool newSelection)
    {
        var gate = new TaskCompletionSource();
        var cut = await RenderPage(p =>
        {
            p.StartChanged = async () =>
            {
                await gate.Task;
                p.End = D(2024, 5, 8);
            };
            // The parent renders after the handler and before the picker continues.
            p.Parameters["StartDateChanged"] = p.On<DateTimeOffset?>(async v =>
            {
                p.Start = v;
                await p.StartChanged();
                p.Refresh();
                await Task.Yield();
            });
            p.Parameters["OnRangeSelect"] = p.On<DateRange>(r => { _log.Add($"{r.Start.Day}-{r.End.Day}"); return Task.CompletedTask; });
        });
        await Open(cut);
        var applying = Select(cut, 1, 3);
        await Open(cut);
        if (newSelection) Day(cut, 15).Click();
        await ClickOutside(cut);

        await cut.InvokeAsync(gate.SetResult);
        await applying;

        Assert.Equal((1, 8), Bound(cut));
        Assert.Equal((1, 8), Displayed(cut));
        Assert.Equal(["1-8"], _log);
    }

    // The parent accepts no new dates. It always passes its old dates.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Picker_shows_the_dates_of_a_parent_that_does_not_store_the_new_dates(bool single)
    {
        var cut = await RenderPage(p =>
        {
            if (single) p.Parameters["SingleDatePicker"] = true;
            p.Parameters["StartDateChanged"] = p.On<DateTimeOffset?>(async _ => await Task.Yield());
            p.Parameters["EndDateChanged"] = p.On<DateTimeOffset?>(async _ => await Task.Yield());
        });
        await Open(cut);

        if (single) await cut.InvokeAsync(() => cut.Instance.Picker.ClickDate(D(2024, 5, 3)));
        else await Select(cut, 1, 3);

        Assert.Equal((10, single ? 10 : 20), Displayed(cut));
        Assert.Contains("start-date", Day(cut, 10).ClassList);
        Assert.DoesNotContain("active", Day(cut, 3).ClassList);
    }

    // An inline picker does not open again. Thus, the apply must restore the time.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Inline_picker_uses_the_time_of_the_parent_after_an_apply_without_effect(bool fails)
    {
        var cut = await RenderPage(p =>
        {
            p.Parameters["Inline"] = p.Parameters["TimePicker"] = p.Parameters["TimePicker24Hour"] = true;
            p.Parameters["StartDateChanged"] = p.On<DateTimeOffset?>(async _ =>
            {
                await Task.Yield();
                if (fails) throw new InvalidOperationException("save");
            });
        });
        cut.Find(".left .hourselect").Change("7");

        var apply = cut.InvokeAsync(() => cut.Instance.Picker.ClickApply(null));
        if (fails) await Assert.ThrowsAsync<InvalidOperationException>(() => apply);
        else await apply;
        await cut.InvokeAsync(() => cut.Instance.Picker.ClickDate(D(2024, 5, 5)));

        Assert.Equal(D(2024, 5, 5), cut.Instance.Picker.TStartDate);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Picker_shows_the_dates_of_the_parent_after_a_handler_fails(bool single)
    {
        var cut = await RenderPage(p =>
        {
            if (single) p.Parameters["SingleDatePicker"] = true;
            // With AutoApply, the first click applies a single date.
            p.Parameters["AutoApply"] = false;
            p.Parameters["StartDateChanged"] = p.On<DateTimeOffset?>(async _ =>
            {
                await Task.Yield();
                throw new InvalidOperationException("save");
            });
        });
        await cut.InvokeAsync(() => cut.Instance.Picker.ClickDate(D(2024, 5, 1)));
        await cut.InvokeAsync(() => cut.Instance.Picker.ClickDate(D(2024, 5, 3)));

        // The application catches the exception and continues.
        await Assert.ThrowsAsync<InvalidOperationException>(() => cut.InvokeAsync(() => cut.Instance.Picker.ClickApply(null)));

        Assert.Equal((10, single ? 10 : 20), Displayed(cut));
    }

    [Fact]
    public async Task Canceled_day_function_after_an_apply_is_not_an_error()
    {
        var cancel = false;
        var cut = await RenderPage(p =>
        {
            // The parent does not store the dates. Thus, the picker calculates the days again after the apply.
            p.Parameters["StartDateChanged"] = p.On<DateTimeOffset?>(async _ => await Task.Yield());
            p.Parameters["EndDateChanged"] = p.On<DateTimeOffset?>(async _ => { await Task.Yield(); cancel = true; });
            p.Parameters["DaysEnabledFunctionAsync"] = (Func<DateTimeOffset, Task<bool>>)(_ =>
                cancel ? Task.FromCanceled<bool>(new CancellationToken(true)) : Task.FromResult(true));
        });
        await Open(cut);

        await Select(cut, 1, 3);

        Assert.True(cancel);
        Assert.False(Renderer.UnhandledException.IsCompleted);
    }

    [Fact]
    public async Task Handler_of_a_canceled_click_does_not_change_the_apply_in_progress()
    {
        var (applyGate, clickGate) = (new TaskCompletionSource(), new TaskCompletionSource());
        var click = Task.CompletedTask;
        var cut = await RenderPage(p =>
        {
            p.StartChanged = () => applyGate.Task;
            p.Parameters["SingleDatePicker"] = true;
            p.Parameters["AutoApply"] = false;
            p.Parameters["OnSelectionStart"] = p.On<DateTimeOffset>(_ => click);
        });
        await Open(cut);
        Day(cut, 3).Click();
        var applying = cut.Find(".applyBtn").ClickAsync();
        await Open(cut);
        click = clickGate.Task;
        Day(cut, 15).Click();
        await ClickOutside(cut);

        await cut.InvokeAsync(clickGate.SetResult);
        await cut.InvokeAsync(applyGate.SetResult);
        await applying;

        Assert.Equal((3, 3), Bound(cut));
        Assert.Equal((3, 3), Displayed(cut));
    }

    // The custom click function of the demo sets the two dates to null before it calls the function of the picker.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Custom_click_does_not_change_the_apply_in_progress(bool cancel)
    {
        var gate = new TaskCompletionSource();
        var cut = await RenderPage(p => p.StartChanged = () => gate.Task);
        await Open(cut);
        var applying = Select(cut, 12, 15);
        await Open(cut);
        await cut.InvokeAsync(() =>
        {
            var picker = cut.Instance.Picker;
            picker.TStartDate = picker.TEndDate = null;
            return picker.ClickDate(D(2024, 5, 20));
        });
        if (cancel) await ClickOutside(cut);

        await cut.InvokeAsync(gate.SetResult);
        await applying;

        Assert.Equal((12, 15), Bound(cut));
        Assert.Equal(cancel ? (12, 15) : (20, null), Displayed(cut));
    }

    [Fact]
    public async Task AutoApply_does_not_apply_a_new_selection_that_is_not_complete()
    {
        var gate = new TaskCompletionSource();
        var cut = await RenderPage(p =>
        {
            p.Parameters["AutoApply"] = true;
            p.Parameters["OnSelectionEnd"] = p.On<DateTimeOffset>(_ => gate.Task);
        });
        await Open(cut);
        Day(cut, 12).Click();
        Day(cut, 15).Click();
        Day(cut, 25).Click();

        await cut.InvokeAsync(gate.SetResult);

        Assert.Equal((10, 20), Bound(cut));
        Assert.Equal((25, null), Displayed(cut));
        Assert.True(cut.Instance.Picker.Visible);
    }

    [Theory]
    [InlineData("left")]
    [InlineData("right")]
    public async Task Time_of_a_single_date_can_change_during_a_slow_handler(string side)
    {
        var gate = new TaskCompletionSource();
        var cut = await RenderPage(p =>
        {
            p.Parameters["SingleDatePicker"] = true;
            p.Parameters["ShowOnlyOneCalendar"] = false;
            p.Parameters["TimePicker"] = true;
            p.Parameters["TimePicker24Hour"] = true;
            p.Parameters["OnSelectionStart"] = p.On<DateTimeOffset>(_ => gate.Task);
        });
        await Open(cut);
        Day(cut, 3).Click();
        cut.Find($".{side} .hourselect").Change("9");

        await cut.InvokeAsync(gate.SetResult);

        Assert.Equal((D(2024, 5, 3, 9), D(2024, 5, 3, 9)), (cut.Instance.Picker.TStartDate, cut.Instance.Picker.TEndDate));
    }

    [Fact]
    public async Task Slow_day_function_completes_when_the_parent_renders_frequently()
    {
        var calls = new Queue<TaskCompletionSource<bool>>();
        var cut = await RenderPage(p => p.Parameters["DaysEnabledFunctionAsync"] = (Func<DateTimeOffset, Task<bool>>)(_ =>
        {
            var call = new TaskCompletionSource<bool>();
            calls.Enqueue(call);
            return call.Task;
        }));
        var most = 0;

        // One calculation needs 84 results. The parent renders after each 20 results.
        for (var i = 1; i <= 600; i++)
        {
            most = Math.Max(most, calls.Count);
            await cut.InvokeAsync(() => { if (calls.TryDequeue(out var call)) call.SetResult(true); });
            if (i % 20 == 0) await cut.InvokeAsync(cut.Instance.Refresh);
        }

        Assert.Equal(84, cut.FindAll("td.available").Count);
        // The older calculations stop. Thus, the number of simultaneous calls does not grow.
        Assert.InRange(most, 1, 6);
    }

    [Fact]
    public async Task Older_result_of_the_day_function_does_not_replace_a_newer_result()
    {
        var older = new TaskCompletionSource<bool>();
        var newer = false;
        var cut = await RenderPage();
        await cut.InvokeAsync(() =>
        {
            cut.Instance.Parameters["DaysEnabledFunctionAsync"] = (Func<DateTimeOffset, Task<bool>>)(_ => newer ? Task.FromResult(false) : older.Task);
            cut.Instance.Refresh();
        });
        newer = true;
        await cut.InvokeAsync(cut.Instance.Refresh);

        await cut.InvokeAsync(() => older.SetResult(true));

        Assert.Empty(cut.FindAll("td.available"));
    }

    [Fact]
    public async Task Slow_time_function_has_an_effect_when_the_parent_renders_frequently()
    {
        var calls = new Queue<TaskCompletionSource<TimeSettings>>();
        var cut = await RenderPage(p =>
        {
            p.Parameters["TimePicker"] = true;
            p.Parameters["TimeEnabledFunction"] = (Func<DateTimeOffset?, Task<TimeSettings>>)(_ =>
            {
                var call = new TaskCompletionSource<TimeSettings>();
                calls.Enqueue(call);
                return call.Task;
            });
        });

        // The parent always renders before the function returns the result.
        for (var i = 0; i < 6; i++)
        {
            await cut.InvokeAsync(cut.Instance.Refresh);
            await cut.InvokeAsync(() => calls.Dequeue().SetResult(new TimeSettings { Hours = [9, 10] }));
        }

        Assert.Equal(2, cut.FindAll(".left .hourselect option").Count);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OnClosed_occurs_before_the_next_OnOpened(bool bindVisible)
    {
        var answer = Task.FromResult(true);
        var cut = await RenderPage(p =>
        {
            Func<Task> Handler(string name, bool visible) => () =>
            {
                _log.Add(name);
                if (bindVisible) p.Parameters["Visible"] = visible;
                return Task.CompletedTask;
            };
            if (bindVisible) p.Parameters["Visible"] = false;
            p.Parameters["OnOpened"] = p.On(Handler("opened", true));
            p.Parameters["OnClosed"] = p.On(Handler("closed", false));
            p.Parameters["DaysEnabledFunctionAsync"] = (Func<DateTimeOffset, Task<bool>>)(_ => answer);
        });
        await Open(cut);
        var slow = new TaskCompletionSource<bool>();
        answer = slow.Task;
        var closing = cut.InvokeAsync(() => cut.Instance.Picker.Close());
        await Open(cut);

        await cut.InvokeAsync(() => slow.SetResult(true));
        await closing;

        Assert.Equal(["opened", "closed", "opened"], _log);
        Assert.True(cut.Instance.Picker.Visible);
    }

    [Fact]
    public async Task Popup_opens_again_when_the_parent_hides_it_during_a_slow_month_change()
    {
        var gate = Task.CompletedTask;
        var cut = await RenderPage(p =>
        {
            p.Parameters["Visible"] = false;
            p.Parameters["OnOpened"] = p.On(() => { p.Parameters["Visible"] = true; return Task.CompletedTask; });
            p.Parameters["OnMonthChangedAsync"] = p.On<CancellationToken>(_ => gate);
        });
        cut.Find(".left .monthselect").Change("3");
        var slow = new TaskCompletionSource();
        gate = slow.Task;
        var opening = Open(cut);
        cut.WaitForState(() => cut.Instance.Picker.Loading());
        await cut.InvokeAsync(() => { cut.Instance.Parameters["Visible"] = false; cut.Instance.Refresh(); });
        Assert.False(cut.Instance.Picker.Visible);

        var second = cut.Find("input").FocusInAsync(new());

        cut.WaitForAssertion(() => Assert.True(cut.Instance.Picker.Visible));
        slow.SetResult();
        await Task.WhenAll(opening, second);
    }

    // The page stores a date only after the service saved it. The service can also correct the date.
    [Theory]
    [InlineData("StartDate", 0)]
    [InlineData("EndDate", 0)]
    [InlineData("StartDate", 1)]
    [InlineData("EndDate", 1)]
    public async Task Selection_during_a_slow_save_is_not_mixed_with_the_saved_range(string slowDate, int correction)
    {
        var gate = new TaskCompletionSource();
        var cut = await RenderPage(p =>
        {
            async Task<DateTimeOffset?> Save(string date, DateTimeOffset? value)
            {
                if (date != slowDate || gate.Task.IsCompleted) return value;
                await gate.Task;
                return value?.AddDays(correction);
            }
            p.Parameters["StartDateChanged"] = p.On<DateTimeOffset?>(async v => p.Start = await Save("StartDate", v));
            p.Parameters["EndDateChanged"] = p.On<DateTimeOffset?>(async v => p.End = await Save("EndDate", v));
        });
        await Open(cut);
        var applying = Select(cut, 1, 3);
        await Open(cut);
        Day(cut, 15).Click();
        Day(cut, 18).Click();

        await cut.InvokeAsync(gate.SetResult);
        await applying;
        Assert.Equal((15, 18), Displayed(cut));

        await cut.Find(".applyBtn").ClickAsync();
        Assert.Equal((15, 18), Bound(cut));
    }

    // Some clients, for example database clients, do not throw OperationCanceledException when the token is canceled.
    [Theory]
    [InlineData("button")]
    [InlineData("select")]
    [InlineData("removed")]
    public async Task Exception_of_a_canceled_month_handler_is_ignored(string cancelWith)
    {
        var query = new TaskCompletionSource();
        var load = Task.CompletedTask;
        CancellationToken token = default;
        var cut = await RenderPage(p => p.Parameters["OnMonthChangedAsync"] = p.On<CancellationToken>(t => { token = t; return load; }));
        load = query.Task;
        var loading = cut.Find(".left th.prev").ClickAsync();
        var canceled = token;
        load = Task.CompletedTask;

        if (cancelWith == "button") cut.Find(".left th.prev").Click();
        else if (cancelWith == "select") cut.Find(".left .monthselect").Change("1");
        else await cut.InvokeAsync(() => { cut.Instance.Ready = false; cut.Instance.Refresh(); });
        Assert.True(canceled.IsCancellationRequested);
        await cut.InvokeAsync(() => query.SetException(new InvalidOperationException("The user canceled the query.")));

        await loading;
        Assert.False(Renderer.UnhandledException.IsCompleted);
    }
}

file static class PickerExtensions
{
    // The picker has no public property for the loading state.
    public static bool Loading(this DateRangePicker picker) => (bool)typeof(DateRangePicker)
        .GetProperty("Loading", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(picker);
}

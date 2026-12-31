using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace BlazorDateRangePicker.Tests;

/// <summary>Opens, closes and removes the picker while the browser or a user function is slow or fails.</summary>
public class LifecycleTests : PickerTestBase
{
    private readonly FakeJs _js = new();
    private readonly List<string> _log = [];

    public LifecycleTests() => Services.AddSingleton<IJSRuntime>(_js);

    private IRenderedComponent<DateRangePicker> RenderLogged(
        Action<ComponentParameterCollectionBuilder<DateRangePicker>> configure = null) => RenderMay(p =>
    {
        p.Add(x => x.OnOpened, () => _log.Add("opened"));
        p.Add(x => x.OnClosed, () => _log.Add("closed"));
        configure?.Invoke(p);
    });

    private static Task Close(IRenderedComponent<DateRangePicker> cut) => cut.InvokeAsync(() => cut.Instance.Close());

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Popup_opened_from_code_is_rendered(bool prerender)
    {
        var cut = RenderMay(p => p.Add(x => x.Prerender, prerender));

        await cut.InvokeAsync(() => cut.Instance.Toggle());
        Assert.True(IsOpen(cut));

        await cut.InvokeAsync(() => cut.Instance.Toggle());
        Assert.False(IsOpen(cut));
    }

    [Fact]
    public async Task Popup_is_rendered_before_it_is_measured()
    {
        var cut = RenderMay(p => p.Add(x => x.Prerender, false));
        var rendered = 0;
        _js.Module.Called = name => { if (name == "getPickerPosition") rendered = cut.FindAll(".daterangepicker").Count; };

        await Open(cut);

        Assert.Equal(1, rendered);
    }

    [Fact]
    public async Task Methods_can_be_called_from_another_thread()
    {
        var cut = RenderMay();

        await Task.Run(() => cut.Instance.Open(), Xunit.TestContext.Current.CancellationToken);
        Assert.True(IsOpen(cut));
        await Task.Run(() => cut.Instance.Close(), Xunit.TestContext.Current.CancellationToken);
        Assert.False(IsOpen(cut));
    }

    [Fact]
    public async Task Close_cancels_the_opening()
    {
        _js.Gate = new();
        var cut = RenderLogged();
        var first = Open(cut);
        var second = Open(cut);
        cut.WaitForState(() => _js.Imports == 1);

        await Close(cut);
        _js.Gate.SetResult();
        await Task.WhenAll(first, second);

        Assert.False(IsOpen(cut));
        Assert.Equal(["closed"], _log);

        await Open(cut);
        Assert.True(IsOpen(cut));
        Assert.Equal(["closed", "opened"], _log);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Lost_focus_cancels_the_opening_only_if_CloseOnOutsideClick_is_on(bool closeOnOutsideClick)
    {
        _js.Gate = new();
        var cut = RenderMay(p => p.Add(x => x.CloseOnOutsideClick, closeOnOutsideClick));
        var opening = Open(cut);
        cut.WaitForState(() => _js.Imports == 1);

        cut.Find("input").FocusOut();
        _js.Gate.SetResult();
        await opening;

        Assert.Equal(!closeOnOutsideClick, IsOpen(cut));
    }

    [Fact]
    public async Task Popup_can_be_opened_again_while_the_first_opening_is_cancelled()
    {
        _js.Gate = new();
        var cut = RenderLogged();
        var first = Open(cut);
        cut.WaitForState(() => _js.Imports == 1);
        await Close(cut);

        var second = Open(cut);
        _js.Gate.SetResult();
        await Task.WhenAll(first, second);

        Assert.True(IsOpen(cut));
        Assert.Equal(["closed", "opened"], _log);
        Assert.Equal(1, _js.Module.Count("addClickOutsideEvent"));
    }

    [Fact]
    public async Task Two_toggles_leave_the_popup_closed()
    {
        var cut = RenderMay();

        await cut.InvokeAsync(() => Task.WhenAll(cut.Instance.Toggle(), cut.Instance.Toggle()));

        Assert.False(IsOpen(cut));
    }

    [Fact]
    public async Task Open_can_be_called_from_OnOpened()
    {
        IRenderedComponent<DateRangePicker> cut = null;
        cut = RenderMay(p => p.Add(x => x.OnOpened, () => cut.Instance.Open()));

        await Open(cut).WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);

        Assert.True(IsOpen(cut));
    }

    [Fact]
    public async Task Second_opening_waits_for_the_first_one()
    {
        _js.Gate = new();
        var cut = RenderMay();
        var first = Open(cut);
        cut.WaitForState(() => _js.Imports == 1);

        var second = Open(cut);
        var waits = !second.IsCompleted;

        _js.Gate.SetResult();
        await second;

        Assert.True(waits);
        Assert.True(IsOpen(cut));
        await first;
    }

    [Fact]
    public async Task Click_opens_the_popup_when_the_input_is_already_focused()
    {
        var cut = RenderLogged();

        await cut.Find("input").ClickAsync();
        Assert.True(IsOpen(cut));
        await cut.Find("input").ClickAsync();

        Assert.Equal(["opened"], _log);
    }

    [Fact]
    public async Task Click_handler_of_the_user_is_kept()
    {
        var cut = RenderMay(p => p.AddUnmatched("onclick",
            Microsoft.AspNetCore.Components.EventCallback.Factory.Create(this, () => _log.Add("user"))));

        await cut.Find("input").ClickAsync();

        Assert.Equal(["user"], _log);
        Assert.False(IsOpen(cut));
    }

    [Fact]
    public async Task Script_is_loaded_again_after_a_failure()
    {
        _js.FailImport = true;
        var cut = RenderMay();
        await Assert.ThrowsAsync<JSException>(() => Open(cut));

        _js.FailImport = false;
        await Open(cut);

        Assert.True(IsOpen(cut));
    }

    [Fact]
    public async Task Script_url_contains_the_full_version()
    {
        await Open(RenderMay());

        var version = typeof(DateRangePicker).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>().InformationalVersion;
        Assert.EndsWith("?v=" + Uri.EscapeDataString(version), _js.ImportUrl);
    }

    [Fact]
    public async Task Listeners_are_removed_when_the_popup_is_hidden()
    {
        var cut = RenderMay();

        await Open(cut);
        Assert.Equal(0, _js.Module.Count("removeListeners"));
        await Close(cut);
        Assert.Equal(1, _js.Module.Count("removeListeners"));
        cut.Render();
        Assert.Equal(1, _js.Module.Count("removeListeners"));
    }

    [Fact]
    public async Task Apply_does_not_wait_for_the_browser()
    {
        var changed = false;
        var cut = RenderMay(p => p.Add(x => x.StartDateChanged, _ => changed = true));
        await Open(cut);
        _js.Module.Gate = new();

        Apply(cut);

        Assert.True(changed);
        Assert.False(IsOpen(cut));
        _js.Module.Gate.SetResult();
    }

    [Fact]
    public async Task Popup_is_hidden_when_a_day_function_fails()
    {
        var fail = false;
        var cut = RenderMay(p => p.Add(x => x.DaysEnabledFunction, _ => fail ? throw new InvalidOperationException() : true));
        await Open(cut);
        fail = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => Close(cut));

        Assert.False(IsOpen(cut));
    }

    [Fact]
    public async Task Popup_is_hidden_without_waiting_for_a_slow_day_function()
    {
        var answer = Task.FromResult(true);
        var cut = RenderMay(p => p.Add(x => x.DaysEnabledFunctionAsync, _ => answer));
        await Open(cut);
        var slow = new TaskCompletionSource<bool>();
        answer = slow.Task;

        var closing = Close(cut);
        Assert.False(IsOpen(cut));

        slow.SetResult(true);
        await closing;
    }

    [Fact]
    public async Task Unchanged_Visible_parameter_does_not_close_the_popup()
    {
        var cut = RenderMay(p => p.Add(x => x.Visible, false));
        await Open(cut);

        cut.Render(p => p.Add(x => x.Visible, false));
        Assert.True(IsOpen(cut));

        cut.Render(p => p.Add(x => x.Visible, true));
        cut.Render(p => p.Add(x => x.Visible, false));
        Assert.False(IsOpen(cut));
    }

    // A parent can always pass true to keep the popup open.
    [Fact]
    public void Visible_parameter_opens_the_popup_again_after_apply()
    {
        var cut = RenderMay(p => p.Add(x => x.Visible, true));

        Apply(cut);
        cut.Render(p => p.Add(x => x.Visible, true));

        Assert.True(IsOpen(cut));
    }

    [Fact]
    public async Task Removed_picker_releases_the_script()
    {
        await Open(RenderMay());

        await DisposeComponentsAsync();

        Assert.Equal(1, _js.Module.Count("removeListeners"));
        Assert.Equal(1, _js.Module.Disposed);
    }

    [Fact]
    public async Task Picker_removed_while_opening_does_not_open()
    {
        _js.Gate = new();
        var cut = RenderLogged();
        var opening = Open(cut);
        cut.WaitForState(() => _js.Imports == 1);

        var disposal = DisposeComponentsAsync();
        _js.Gate.SetResult();
        await opening;
        await disposal;

        Assert.Empty(_log);
        Assert.Equal(0, _js.Module.Count("addClickOutsideEvent"));
        Assert.Equal(1, _js.Module.Disposed);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Removal_does_not_fail_when_the_browser_is_gone(bool imported)
    {
        _js.FailImport = !imported;
        var cut = RenderMay();
        if (imported) await Open(cut);
        else await Assert.ThrowsAsync<JSException>(() => Open(cut));
        _js.Module.Error = new JSDisconnectedException("gone");

        await DisposeComponentsAsync();
    }

    [Fact]
    public async Task Removal_cancels_the_month_loading()
    {
        CancellationToken token = default;
        RenderMay(p => p.Add(x => x.OnMonthChangedAsync, (CancellationToken t) =>
        {
            token = t;
            return Task.Delay(Timeout.Infinite, t);
        }));
        Assert.False(token.IsCancellationRequested);

        await DisposeComponentsAsync();

        Assert.True(token.IsCancellationRequested);
    }

    [Fact]
    public async Task Removed_picker_does_not_load_a_month()
    {
        var loads = 0;
        var picker = RenderMay(p => p.Add(x => x.OnMonthChanged, () => loads++)).Instance;
        await DisposeComponentsAsync();
        loads = 0;

        // For example, a slow operation of the application completes after the user leaves the page.
        picker.TStartDate = D(2024, 9, 1);
        await picker.AdjustCalendars();

        Assert.Equal(0, loads);
    }

    private class DisposablePicker : DateRangePicker, IDisposable
    {
        public int Disposed { get; private set; }
        public void Dispose() => Disposed++;
    }

    [Fact]
    public async Task Dispose_of_a_derived_picker_is_still_called()
    {
        var picker = Render<DisposablePicker>().Instance;

        await DisposeComponentsAsync();

        Assert.Equal(1, picker.Disposed);
    }

    private class FullyDisposablePicker : DateRangePicker, IAsyncDisposable, IDisposable
    {
        public int Disposed { get; private set; }
        public void Dispose() => Disposed++;

        public new async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();
            Dispose();
        }
    }

    [Fact]
    public async Task DisposeAsync_of_a_derived_picker_controls_its_Dispose()
    {
        var cut = Render<FullyDisposablePicker>();
        var picker = cut.Instance;
        await cut.InvokeAsync(() => picker.Open());

        await DisposeComponentsAsync();

        Assert.Equal(1, picker.Disposed);
        Assert.Equal(1, _js.Module.Count("removeListeners"));
    }

    private class FailingPicker : DateRangePicker, IDisposable
    {
        public void Dispose() => throw new InvalidOperationException("derived");
    }

    [Fact]
    public async Task Listeners_are_removed_when_Dispose_of_a_derived_picker_fails()
    {
        var cut = Render<FailingPicker>();
        await cut.InvokeAsync(() => cut.Instance.Open());

        await DisposeComponentsAsync();

        Assert.Equal(1, _js.Module.Count("removeListeners"));
    }

    [Fact]
    public void Removed_picker_does_not_clear_the_content_of_another_picker()
    {
        var container = Render<PickerContainer>();
        var first = RenderMay(p => p.Add(x => x.Container, container.Instance));
        RenderMay(p => p.Add(x => x.Container, container.Instance).Add(x => x.ApplyLabel, "Second"));

        first.Render(p => p.Add(x => x.Container, null));

        Assert.Equal("Second", container.Find(".applyBtn").TextContent);
    }

    [Fact]
    public async Task Container_is_cleared_when_the_picker_is_removed()
    {
        var container = Render<PickerContainer>();
        var host = Render<Microsoft.AspNetCore.Components.Web.ErrorBoundary>(b => b
            .AddChildContent<DateRangePicker>(p => p.Add(x => x.Container, container.Instance)));
        Assert.Single(container.FindAll(".daterangepicker"));

        host.Render(b => b.Add(x => x.ChildContent, "<i></i>"));

        Assert.Empty(container.FindAll(".daterangepicker"));
        await DisposeComponentsAsync();
    }

    [Fact]
    public void Popup_moves_to_another_container()
    {
        var first = Render<PickerContainer>();
        var second = Render<PickerContainer>();
        var cut = RenderMay(p => p.Add(x => x.Container, first.Instance));

        cut.Render(p => p.Add(x => x.Container, second.Instance));
        Assert.Empty(first.FindAll(".daterangepicker"));
        Assert.Single(second.FindAll(".daterangepicker"));

        cut.Render(p => p.Add(x => x.Container, null));
        Assert.Empty(second.FindAll(".daterangepicker"));
        Assert.Single(cut.FindAll(".daterangepicker"));
    }

    private class FakeJs : IJSRuntime
    {
        public int Imports { get; private set; }
        public string ImportUrl { get; private set; }
        public bool FailImport { get; set; }
        public TaskCompletionSource Gate { get; set; }
        public FakeModule Module { get; } = new();

        public ValueTask<T> InvokeAsync<T>(string identifier, object[] args) => InvokeAsync<T>(identifier, default, args);

        public async ValueTask<T> InvokeAsync<T>(string identifier, CancellationToken cancellationToken, object[] args)
        {
            if (identifier != "import") return default;
            Imports++;
            ImportUrl = (string)args[0];
            if (Gate != null) await Gate.Task;
            if (FailImport) throw new JSException("Failed to fetch");
            return (T)(object)Module;
        }
    }

    private class FakeModule : IJSObjectReference
    {
        private readonly List<string> _calls = [];

        public int Disposed { get; private set; }
        public Exception Error { get; set; }
        public TaskCompletionSource Gate { get; set; }
        public Action<string> Called { get; set; }

        public int Count(string name) => _calls.Count(c => c == name);

        public ValueTask DisposeAsync()
        {
            Disposed++;
            return Error == null ? default : ValueTask.FromException(Error);
        }

        public ValueTask<T> InvokeAsync<T>(string identifier, object[] args) => InvokeAsync<T>(identifier, default, args);

        public async ValueTask<T> InvokeAsync<T>(string identifier, CancellationToken cancellationToken, object[] args)
        {
            _calls.Add(identifier);
            Called?.Invoke(identifier);
            if (Gate != null) await Gate.Task;
            if (Error != null) throw Error;
            return default;
        }
    }
}

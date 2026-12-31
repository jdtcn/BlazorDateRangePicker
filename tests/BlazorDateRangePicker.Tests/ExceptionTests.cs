using Microsoft.AspNetCore.Components.Web;

namespace BlazorDateRangePicker.Tests;

/// <summary>Makes sure that ErrorBoundary catches the exceptions of user handlers.</summary>
public class ExceptionTests : PickerTestBase
{
    private IRenderedComponent<ErrorBoundary> RenderInBoundary(Func<Task> handler) => Render<ErrorBoundary>(b => b
        .Add(x => x.ErrorContent, ex => $"<p id=\"error\">{ex.Message}</p>")
        .AddChildContent<DateRangePicker>(p => p
            .Add(x => x.TimePicker, true)
            .Add(x => x.Prerender, false)
            .Add(x => x.Inline, true)
            .Add(x => x.OnSelectionStart, _ => handler())
            .Add(x => x.OnStartTimeChanged, _ => handler())
            .Add(x => x.OnMonthChanged, handler)));

    public static TheoryData<string, bool> Actions => new MatrixTheoryData<string, bool>(["day", "month", "year", "time"], [false, true]);

    private static void Act(IRenderedComponent<ErrorBoundary> cut, string action)
    {
        switch (action)
        {
            case "day": cut.FindAll(".left td.available")[10].Click(); break;
            case "month": cut.Find(".left .monthselect").Change("3"); break;
            case "year": cut.Find(".left .yearselect").Change("2020"); break;
            case "time": cut.Find(".left .hourselect").Change("3"); break;
        }
    }

    [Theory]
    [MemberData(nameof(Actions))]
    public void Exception_reaches_ErrorBoundary(string action, bool isAsync)
    {
        var fail = false;
        var cut = RenderInBoundary(async () =>
        {
            if (!fail) return;
            if (isAsync) await Task.Yield();
            throw new InvalidOperationException("handler");
        });
        fail = true;

        Act(cut, action);

        cut.WaitForAssertion(() => Assert.Equal("handler", cut.Find("#error").TextContent));
    }

    [Theory]
    [InlineData("day")]
    [InlineData("month")]
    public void Cancellation_is_not_an_error(string action)
    {
        var cancel = false;
        var cut = RenderInBoundary(() => cancel ? Task.FromCanceled(new CancellationToken(true)) : Task.CompletedTask);
        cancel = true;

        Act(cut, action);

        Assert.Empty(cut.FindAll("#error"));
        Assert.Single(cut.FindAll(".daterangepicker"));
    }
}

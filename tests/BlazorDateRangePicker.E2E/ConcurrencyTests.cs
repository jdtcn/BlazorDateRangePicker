namespace BlazorDateRangePicker.E2E;

/// <summary>Slow handlers on a real circuit.</summary>
public class ConcurrencyTests(E2EFixture fixture) : E2ETest(fixture)
{
    [Fact]
    public async Task Page_operates_after_a_handler_of_a_removed_picker_fails()
    {
        await GoTo("removable-failure");
        await Day(3).ClickAsync();
        await Page.Locator("#remove").ClickAsync();
        await Expect(Popup).ToHaveCountAsync(0);

        await Page.Locator("#fail").ClickAsync();
        await Page.Locator("#ping").ClickAsync();

        await Expect(Events).ToHaveTextAsync("failed,ping");
        await Expect(Page.Locator("#error")).ToHaveCountAsync(0);
        AssertNoBrowserErrors();
    }
}

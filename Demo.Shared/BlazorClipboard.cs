using Microsoft.JSInterop;
using System.Threading;
using System.Threading.Tasks;

#nullable enable

namespace Demo.Shared
{
    /// <summary>
    /// Reads text from the system clipboard and writes text to it.
    /// </summary>
    public interface IClipboard
    {
        /// <summary>
        /// Reads the text from the clipboard.
        /// </summary>
        public Task<string?> GetTextAsync(CancellationToken cancellation = default);

        /// <summary>
        /// Reads the text from the clipboard.
        /// </summary>
        public string? GetText();

        /// <summary>
        /// Replaces the content of the clipboard with the text.
        /// </summary>
        public Task SetTextAsync(string text, CancellationToken cancellation = default);

        /// <summary>
        /// Replaces the content of the clipboard with the text.
        /// </summary>
        public void SetText(string text);
    }

    /// <summary>
    /// Uses the clipboard API of the browser.
    /// </summary>
    public class BlazorClipboard(IJSRuntime jsRuntime) : IClipboard
    {
        protected readonly IJSRuntime jsRuntime = jsRuntime;

        /// <inheritdoc />
        public virtual async Task<string?> GetTextAsync(CancellationToken cancellation = default)
        {
            return await jsRuntime.InvokeAsync<string>("navigator.clipboard.readText", cancellation, []);
        }

        /// <inheritdoc />
        public virtual string? GetText()
        {
            return GetTextAsync().GetAwaiter().GetResult();
        }

        /// <inheritdoc />
        public virtual async Task SetTextAsync(string text, CancellationToken cancellation = default)
        {
            await jsRuntime.InvokeAsync<string>("navigator.clipboard.writeText", cancellation, [text]);
        }

        /// <inheritdoc />
        public virtual void SetText(string text)
        {
            SetTextAsync(text).GetAwaiter().GetResult();
        }
    }
}

#nullable disable
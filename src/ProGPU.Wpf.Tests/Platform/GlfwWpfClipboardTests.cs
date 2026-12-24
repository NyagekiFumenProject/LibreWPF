using System.Windows.Media.ProGPU.Platform;
using Xunit;

namespace ProGPU.Wpf.Tests.Platform;

public sealed class GlfwWpfClipboardTests
{
    [Fact]
    public async Task UsesGlfwOnTheWindowThread()
    {
        string? glfwText = "initial";
        var fallback = new RecordingClipboard();
        var clipboard = new GlfwWpfClipboard(() => true, () => glfwText, text => glfwText = text, fallback);

        Assert.Equal("initial", await clipboard.GetTextAsync());
        await clipboard.SetTextAsync("updated");
        Assert.Equal("updated", glfwText);
        await clipboard.SetTextAsync(null);
        Assert.Equal(string.Empty, glfwText);
        Assert.Equal(0, fallback.Calls);
    }

    [Fact]
    public async Task FallsBackWhenGlfwIsNotUsableOnTheCurrentThread()
    {
        var fallback = new RecordingClipboard();
        var clipboard = new GlfwWpfClipboard(
            () => false,
            () => throw new InvalidOperationException("GLFW must not be used."),
            _ => throw new InvalidOperationException("GLFW must not be used."),
            fallback);

        await clipboard.SetTextAsync("text");
        Assert.Equal("text", await clipboard.GetTextAsync());
        Assert.Equal(2, fallback.Calls);
    }

    private sealed class RecordingClipboard : IWpfClipboard
    {
        private string? _text;

        public int Calls { get; private set; }

        public ValueTask<string?> GetTextAsync(CancellationToken cancellationToken = default)
        {
            Calls++;
            return ValueTask.FromResult(_text);
        }

        public ValueTask SetTextAsync(string? text, CancellationToken cancellationToken = default)
        {
            Calls++;
            _text = text;
            return ValueTask.CompletedTask;
        }
    }
}

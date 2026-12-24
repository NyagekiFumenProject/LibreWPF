using System;
using System.Threading;
using System.Threading.Tasks;
using Silk.NET.GLFW;

namespace System.Windows.Media.ProGPU.Platform;

/// <summary>
/// Text clipboard backed by the GLFW instance that already owns the application's windows.
/// GLFW clipboard calls are only legal on the thread that runs the native windows, so calls from
/// any other thread (or before the first window exists) are served by the command-line fallback.
/// </summary>
public sealed class GlfwWpfClipboard : IWpfClipboard
{
    private static int s_windowThreadId;

    private readonly Func<bool> _canUseGlfw;
    private readonly Func<string?> _getText;
    private readonly Action<string> _setText;
    private readonly IWpfClipboard _fallback;

    public GlfwWpfClipboard()
        : this(CanUseGlfw, GetGlfwText, SetGlfwText, new ProcessWpfClipboard())
    {
    }

    internal GlfwWpfClipboard(
        Func<bool> canUseGlfw,
        Func<string?> getText,
        Action<string> setText,
        IWpfClipboard fallback)
    {
        _canUseGlfw = canUseGlfw ?? throw new ArgumentNullException(nameof(canUseGlfw));
        _getText = getText ?? throw new ArgumentNullException(nameof(getText));
        _setText = setText ?? throw new ArgumentNullException(nameof(setText));
        _fallback = fallback ?? throw new ArgumentNullException(nameof(fallback));
    }

    public ValueTask<string?> GetTextAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return _canUseGlfw()
            ? ValueTask.FromResult(_getText())
            : _fallback.GetTextAsync(cancellationToken);
    }

    public ValueTask SetTextAsync(string? text, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_canUseGlfw())
        {
            return _fallback.SetTextAsync(text, cancellationToken);
        }

        _setText(text ?? string.Empty);
        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// Records the thread that created the first native window. GLFW is bound to that thread.
    /// </summary>
    internal static void RegisterWindowThread()
    {
        Interlocked.CompareExchange(ref s_windowThreadId, Environment.CurrentManagedThreadId, 0);
    }

    private static bool CanUseGlfw()
    {
        return Volatile.Read(ref s_windowThreadId) == Environment.CurrentManagedThreadId
            && GlfwProvider.GLFW.IsValueCreated;
    }

    private static unsafe string? GetGlfwText()
    {
        Glfw glfw = GlfwProvider.GLFW.Value;

        // An empty or non-text clipboard is reported as a GLFW error. Outside Windows Silk.NET
        // appends every reported error to a static list, and WPF polls the clipboard for each
        // Paste CanExecute query, so keep this expected error away from the default callback.
        GlfwCallbacks.ErrorCallback? previousCallback = glfw.SetErrorCallback(null!);
        try
        {
            return glfw.GetClipboardString(null);
        }
        finally
        {
            glfw.SetErrorCallback(previousCallback!);
        }
    }

    private static unsafe void SetGlfwText(string text)
    {
        GlfwProvider.GLFW.Value.SetClipboardString(null, text);
    }
}

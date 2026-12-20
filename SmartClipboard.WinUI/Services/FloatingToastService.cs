using WinUIEx;

namespace SmartClipboard.WinUI.Services;

/// <summary>A clickable action on a floating toast (e.g. Edit, Undo, Open Settings).</summary>
public sealed record ToastAction(string Label, Action Invoke);

/// <summary>
/// Shows non-focus-stealing <see cref="FloatingToastWindow"/> notifications. Only one
/// toast is visible at a time; a newer toast replaces the current one.
/// </summary>
public sealed class FloatingToastService
{
    private FloatingToastWindow? _current;

    public void Show(string title, string message, params ToastAction[] actions) =>
        Show(title, message, (IReadOnlyList<ToastAction>)actions);

    public void Show(string title, string message, IReadOnlyList<ToastAction>? actions = null)
    {
        CloseCurrent();

        var window = new FloatingToastWindow(title, message, actions ?? Array.Empty<ToastAction>());
        window.Closed += (_, _) =>
        {
            if (ReferenceEquals(_current, window))
            {
                _current = null;
            }
        };
        _current = window;
        window.Show(); // Show (not Activate): never steals foreground focus.
    }

    public void CloseCurrent()
    {
        try
        {
            _current?.Close();
        }
        catch
        {
            // Window may already be closing; dismissal is best effort.
        }

        _current = null;
    }
}

using Microsoft.Windows.AppLifecycle;

namespace SmartClipboard.WinUI.Services;

/// <summary>
/// Enforces a single running instance per user session. Uses a named mutex as the
/// authoritative lock (reliable for unpackaged apps) plus <see cref="AppInstance"/>
/// redirection so a second launch activates the running instance instead of
/// duplicating the tray icon.
/// </summary>
public sealed class SingleInstanceGuard : IDisposable
{
    public const string InstanceKey = "SmartClipboard.MainInstance";

    private readonly Mutex _mutex;

    public bool IsFirstInstance { get; }

    public SingleInstanceGuard()
    {
        _mutex = new Mutex(initiallyOwned: true, name: $@"Local\{InstanceKey}", createdNew: out var createdNew);
        IsFirstInstance = createdNew;
    }

    /// <summary>
    /// Called by a second instance before exiting: asks the running instance to surface
    /// its primary surface. Best effort — never throws.
    /// </summary>
    public void RedirectLaunchToRunningInstance()
    {
        try
        {
            var keyInstance = AppInstance.FindOrRegisterForKey(InstanceKey);
            if (!keyInstance.IsCurrent)
            {
                var activatedArgs = AppInstance.GetCurrent().GetActivatedEventArgs();
                keyInstance.RedirectActivationToAsync(activatedArgs).AsTask().GetAwaiter().GetResult();
            }
        }
        catch
        {
            // Redirection is best effort; the second instance still exits cleanly.
        }
    }

    /// <summary>Subscribes to activation signals forwarded from second launches.</summary>
    public void OnActivationFromSecondInstance(Action handler)
    {
        AppInstance.GetCurrent().Activated += (_, _) => handler();
    }

    public void Dispose() => _mutex.Dispose();
}

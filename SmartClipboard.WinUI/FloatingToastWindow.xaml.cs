using System.Runtime.InteropServices;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Graphics;
using Microsoft.UI.Xaml.Media;
using SmartClipboard.WinUI.Services;
using WinUIEx;

namespace SmartClipboard.WinUI;

/// <summary>
/// Borderless Acrylic toast anchored to the bottom-right of the active monitor.
/// Applies <c>WS_EX_NOACTIVATE | WS_EX_TOPMOST | WS_EX_TOOLWINDOW</c> so it renders
/// above the work area without ever stealing keyboard focus (works under elevation
/// and Focus Assist, unlike AppNotificationManager toasts). Auto-dismisses after
/// ~4 s, pausing while the pointer hovers over it.
/// </summary>
public sealed partial class FloatingToastWindow : WindowEx
{
    private const int AutoDismissMs = 4000;
    private const double LogicalWidth = 360;
    private const double LogicalMargin = 16;

    private readonly DispatcherTimer _dismissTimer;

    public FloatingToastWindow(string title, string message, IReadOnlyList<ToastAction> actions)
    {
        InitializeComponent();

        Title = "SmartClipboard";
        TitleText.Text = title;
        MessageText.Text = message;
        MessageText.Visibility = string.IsNullOrEmpty(message) ? Visibility.Collapsed : Visibility.Visible;

        SystemBackdrop = new DesktopAcrylicBackdrop();
        IsTitleBarVisible = false;
        IsMinimizable = false;
        IsMaximizable = false;
        IsResizable = false;
        IsShownInSwitchers = false;

        foreach (var action in actions)
        {
            var button = new Button
            {
                Content = action.Label,
                MinHeight = 32,
            };
            button.Click += (_, _) =>
            {
                action.Invoke();
                Close();
            };
            ActionPanel.Children.Add(button);
        }

        if (actions.Count > 0)
        {
            ActionPanel.Visibility = Visibility.Visible;
        }

        _dismissTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(AutoDismissMs) };
        _dismissTimer.Tick += (_, _) => Close();

        Activated += OnActivated;
    }

    private void OnActivated(object sender, WindowActivatedEventArgs args)
    {
        // Position once the HWND exists; WS_EX_NOACTIVATE keeps the user's app focused.
        Activated -= OnActivated;
        ApplyExtendedStyles();
        PositionOnActiveMonitor();
        _dismissTimer.Start();
    }

    private void ApplyExtendedStyles()
    {
        var hwnd = this.GetWindowHandle();
        var exStyle = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE).ToInt64();
        exStyle |= NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOPMOST | NativeMethods.WS_EX_TOOLWINDOW;
        NativeMethods.SetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE, new IntPtr(exStyle));
    }

    private void PositionOnActiveMonitor()
    {
        // Anchor to the monitor holding the user's foreground app (never our own window,
        // since WS_EX_NOACTIVATE means we are never foreground).
        var foreground = NativeMethods.GetForegroundWindow();
        var monitor = NativeMethods.MonitorFromWindow(foreground, NativeMethods.MONITOR_DEFAULTTONEAREST);
        var info = new NativeMethods.MONITORINFO { cbSize = Marshal.SizeOf<NativeMethods.MONITORINFO>() };
        if (!NativeMethods.GetMonitorInfo(monitor, ref info))
        {
            return;
        }

        var dpi = NativeMethods.GetDpiForWindow(this.GetWindowHandle());
        var scale = dpi == 0 ? 1.0 : dpi / 96.0;
        var width = (int)(LogicalWidth * scale);
        var margin = (int)(LogicalMargin * scale);

        var size = AppWindow.Size; // height follows measured content
        AppWindow.Resize(new SizeInt32(width, size.Height));
        var x = info.rcWork.Right - width - margin;
        var y = info.rcWork.Bottom - size.Height - margin;
        AppWindow.Move(new PointInt32(x, y));
    }

    private void OnRootPointerEntered(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e) =>
        _dismissTimer.Stop();

    private void OnRootPointerExited(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e) =>
        _dismissTimer.Start();
}

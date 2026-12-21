using System.Runtime.InteropServices;
using Interop.UIAutomationClient;
using SmartClipboard.Core;
using Windows.Graphics;

namespace SmartClipboard.WinUI.Services;

/// <summary>Where to place the Picker and which app receives the later paste.</summary>
public sealed record PickerPlacement(nint TargetHwnd, PointInt32 Position);

/// <summary>
/// Resolves the Template Picker spawn point (see picker-flyout-shell design):
/// UIA <c>TextPattern</c> caret (guarded by a tight 25 ms budget so hung apps
/// never break the &lt; 150 ms invoke KPI) → Win32 <c>GetGUIThreadInfo</c> caret
/// → <c>GetCursorPos</c>, honoring the <see cref="PickerAnchorMode"/> settings
/// override, then clamps the final rect inside the target monitor's work area.
/// All coordinates are physical screen pixels.
/// </summary>
public sealed class CaretPositioningService
{
    // UIA_TextPatternId (UIAutomationClient.h).
    private const int TextPatternId = 10004;
    private const int UiaBudgetMs = 25;
    private const int CaretDropOffset = 4;
    private const int CursorDropOffset = 18;

    /// <summary>
    /// Computes the top-left placement for a picker of <paramref name="size"/>.
    /// When <paramref name="pinnedPosition"/> is set (flyout pinned and previously
    /// dragged), it is reused as-is and only clamped.
    /// </summary>
    public PickerPlacement Place(PickerAnchorMode mode, SizeInt32 size, PointInt32? pinnedPosition = null)
    {
        var target = NativeMethods.GetForegroundWindow();
        var monitor = NativeMethods.MonitorFromWindow(target, NativeMethods.MONITOR_DEFAULTTONEAREST);

        if (pinnedPosition is { } pinned)
        {
            return new PickerPlacement(target, Clamp(pinned, size, monitor));
        }

        var anchor = mode switch
        {
            PickerAnchorMode.AlwaysCursor => CursorPoint(),
            PickerAnchorMode.ActiveMonitorCenter => CenterPoint(monitor, size),
            _ => CaretPoint(target) ?? CursorPoint(),
        };

        return new PickerPlacement(target, Clamp(anchor, size, monitor));
    }

    private static PointInt32 CursorPoint() =>
        NativeMethods.GetCursorPos(out var point)
            ? new PointInt32(point.X, point.Y + CursorDropOffset)
            : new PointInt32(0, 0);

    private static PointInt32 CenterPoint(IntPtr monitor, SizeInt32 size)
    {
        var info = WorkArea(monitor);
        return new PointInt32(
            (info.rcWork.Left + info.rcWork.Right) / 2 - size.Width / 2,
            (info.rcWork.Top + info.rcWork.Bottom) / 2 - size.Height / 2);
    }

    private static PointInt32? CaretPoint(IntPtr target) =>
        UiaCaretPoint() ?? Win32CaretPoint(target);

    /// <summary>
    /// UIA caret lookup on a worker thread with a hard 25 ms wait: Chromium/Electron
    /// expose carets here that Win32 does not, but a hung UIA provider must never
    /// stall the invoke — on timeout or any failure the caller falls back to the cursor.
    /// </summary>
    private static PointInt32? UiaCaretPoint()
    {
        try
        {
            var lookup = Task.Run<PointInt32?>(() =>
            {
                var automation = new CUIAutomation();
                var element = automation.GetFocusedElement();
                if (element?.GetCurrentPattern(TextPatternId) is not IUIAutomationTextPattern textPattern)
                {
                    return null;
                }

                var selection = textPattern.GetSelection();
                if (selection is null || selection.Length < 1)
                {
                    return null;
                }

                var range = selection.GetElement(0);
                var rects = range?.GetBoundingRectangles();
                if (rects is not { Length: >= 4 })
                {
                    return null;
                }

                // [left, top, width, height] in physical screen pixels.
                return new PointInt32((int)rects[0], (int)(rects[1] + rects[3]) + CaretDropOffset);
            });

            return lookup.Wait(UiaBudgetMs) ? lookup.Result : null;
        }
        catch
        {
            // UIA failures are silent by design (design.md risk note).
            return null;
        }
    }

    private static PointInt32? Win32CaretPoint(IntPtr target)
    {
        var threadId = NativeMethods.GetWindowThreadProcessId(target, IntPtr.Zero);
        if (threadId == 0)
        {
            return null;
        }

        var gui = new NativeMethods.GUITHREADINFO { cbSize = Marshal.SizeOf<NativeMethods.GUITHREADINFO>() };
        if (!NativeMethods.GetGUIThreadInfo(threadId, ref gui) || gui.hwndCaret == IntPtr.Zero)
        {
            return null;
        }

        var point = new NativeMethods.POINT { X = gui.rcCaret.Left, Y = gui.rcCaret.Top };
        if (!NativeMethods.ClientToScreen(gui.hwndCaret, ref point))
        {
            return null;
        }

        return new PointInt32(point.X, point.Y + (gui.rcCaret.Bottom - gui.rcCaret.Top) + CaretDropOffset);
    }

    private static PointInt32 Clamp(PointInt32 anchor, SizeInt32 size, IntPtr monitor)
    {
        var work = WorkArea(monitor);
        var x = Math.Min(anchor.X, Math.Max(work.rcWork.Left, work.rcWork.Right - size.Width));
        var y = Math.Min(anchor.Y, Math.Max(work.rcWork.Top, work.rcWork.Bottom - size.Height));
        return new PointInt32(Math.Max(x, work.rcWork.Left), Math.Max(y, work.rcWork.Top));
    }

    private static NativeMethods.MONITORINFO WorkArea(IntPtr monitor)
    {
        var info = new NativeMethods.MONITORINFO { cbSize = Marshal.SizeOf<NativeMethods.MONITORINFO>() };
        if (!NativeMethods.GetMonitorInfo(monitor, ref info))
        {
            // No monitor info: fall back to the primary monitor's full bounds.
            info.rcWork = new NativeMethods.RECT { Left = 0, Top = 0, Right = 1920, Bottom = 1080 };
        }

        return info;
    }
}

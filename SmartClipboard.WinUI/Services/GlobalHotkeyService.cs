using System.Runtime.InteropServices;
using SmartClipboard.Core;

namespace SmartClipboard.WinUI.Services;

/// <summary>
/// System-wide hotkey manager built on a hidden Win32 message-only window
/// (<c>HWND_MESSAGE</c>) receiving <c>WM_HOTKEY</c>. Replaces the legacy WinForms
/// <c>HotKeyManager</c>: registration failures surface as structured
/// <see cref="HotkeyRegistrationResult"/> values instead of throwing, and bindings
/// can be rebound live without a restart.
/// </summary>
/// <remarks>Must be created and used from the UI thread so the message window is pumped.</remarks>
public sealed class GlobalHotkeyService : IDisposable
{
    public const int HotkeyIdInvokePicker = (int)HotkeyAction.InvokePicker;
    public const int HotkeyIdQuickCapture = (int)HotkeyAction.QuickCapture;

    private const string WindowClassName = "SmartClipboard.HotkeyMessageWindow";

    // Keep the delegate alive for the lifetime of the window class (GC safety for WNDPROC).
    private static NativeMethods.WndProcDelegate? _wndProc;
    private static ushort _classAtom;

    private readonly nint _hwnd;
    private readonly Dictionary<int, HotkeyBinding> _registered = new();
    private bool _disposed;

    /// <summary>Raised on the UI thread when a registered hotkey fires.</summary>
    public event Action<HotkeyAction>? HotkeyPressed;

    public GlobalHotkeyService()
    {
        _wndProc = WndProc;
        if (_classAtom == 0)
        {
            var wc = new NativeMethods.WNDCLASSEX
            {
                cbSize = (uint)Marshal.SizeOf<NativeMethods.WNDCLASSEX>(),
                lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_wndProc),
                hInstance = NativeMethods.GetModuleHandle(null),
                lpszClassName = WindowClassName,
            };
            _classAtom = NativeMethods.RegisterClassEx(ref wc);
            if (_classAtom == 0)
            {
                throw new InvalidOperationException(
                    $"RegisterClassEx failed: {Marshal.GetLastWin32Error()}");
            }
        }

        _hwnd = NativeMethods.CreateWindowEx(
            0, WindowClassName, null, 0, 0, 0, 0, 0,
            NativeMethods.HWND_MESSAGE, IntPtr.Zero, NativeMethods.GetModuleHandle(null), IntPtr.Zero);
        if (_hwnd == IntPtr.Zero)
        {
            throw new InvalidOperationException(
                $"CreateWindowEx(HWND_MESSAGE) failed: {Marshal.GetLastWin32Error()}");
        }
    }

    /// <summary>Registers (or re-registers) the binding for <paramref name="action"/>.</summary>
    public HotkeyRegistrationResult Register(HotkeyAction action, HotkeyBinding binding)
    {
        if (_disposed)
        {
            return new HotkeyRegistrationResult(HotkeyRegistrationStatus.Invalid, "Hotkey service is disposed.");
        }

        if (!HotkeyValidator.TryValidate(binding, out var validationError))
        {
            return new HotkeyRegistrationResult(HotkeyRegistrationStatus.Invalid, validationError);
        }

        var id = (int)action;
        UnregisterCore(id);

        var modifiers = NativeMethods.MOD_NOREPEAT;
        if (binding.Modifiers.HasFlag(HotkeyModifiers.Alt)) modifiers |= NativeMethods.MOD_ALT;
        if (binding.Modifiers.HasFlag(HotkeyModifiers.Control)) modifiers |= NativeMethods.MOD_CONTROL;
        if (binding.Modifiers.HasFlag(HotkeyModifiers.Shift)) modifiers |= NativeMethods.MOD_SHIFT;
        if (binding.Modifiers.HasFlag(HotkeyModifiers.Win)) modifiers |= NativeMethods.MOD_WIN;

        if (!TryGetVirtualKey(binding.Key, out var vk))
        {
            return new HotkeyRegistrationResult(HotkeyRegistrationStatus.Invalid, $"\"{binding.Key}\" cannot be mapped to a virtual key.");
        }

        if (NativeMethods.RegisterHotKey(_hwnd, id, modifiers, vk))
        {
            _registered[id] = binding;
            return HotkeyRegistrationResult.Success;
        }

        var win32Error = Marshal.GetLastWin32Error();
        return win32Error == NativeMethods.ERROR_HOTKEY_ALREADY_REGISTERED
            ? new HotkeyRegistrationResult(HotkeyRegistrationStatus.Conflict, $"\"{binding}\" is already registered by another application.")
            : new HotkeyRegistrationResult(HotkeyRegistrationStatus.Invalid, $"RegisterHotKey failed (Win32 error {win32Error}).");
    }

    /// <summary>Unregisters the current binding for <paramref name="action"/> (no-op if none).</summary>
    public void Unregister(HotkeyAction action) => UnregisterCore((int)action);

    /// <summary>
    /// Live rebind: unregisters the old hotkey, registers the new one, and restores the
    /// old registration if the new one fails, so a bad rebind never leaves the action dead.
    /// </summary>
    public HotkeyRegistrationResult Rebind(HotkeyAction action, HotkeyBinding newBinding, HotkeyBinding? fallback = null)
    {
        var result = Register(action, newBinding);
        if (!result.IsSuccess && fallback is not null && !_registered.ContainsKey((int)action))
        {
            Register(action, fallback);
        }

        return result;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        foreach (var id in _registered.Keys)
        {
            NativeMethods.UnregisterHotKey(_hwnd, id);
        }

        _registered.Clear();
        NativeMethods.DestroyWindow(_hwnd);
        _disposed = true;
    }

    private void UnregisterCore(int id)
    {
        if (_registered.Remove(id))
        {
            NativeMethods.UnregisterHotKey(_hwnd, id);
        }
    }

    private IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        if (msg == NativeMethods.WM_HOTKEY)
        {
            HotkeyPressed?.Invoke((HotkeyAction)wParam.ToInt32());
            return IntPtr.Zero;
        }

        return NativeMethods.DefWindowProc(hWnd, msg, wParam, lParam);
    }

    /// <summary>Maps a normalized key name (A-Z, 0-9, F1-F24) to its Win32 virtual-key code.</summary>
    internal static bool TryGetVirtualKey(string key, out uint vk)
    {
        vk = 0;
        if (key.Length == 1 && (key[0] is >= 'A' and <= 'Z' or >= '0' and <= '9'))
        {
            vk = key[0];
            return true;
        }

        if (key.Length is >= 2 and <= 3 && key[0] == 'F' &&
            int.TryParse(key.AsSpan(1), out var f) && f is >= 1 and <= 24)
        {
            vk = 0x70 + (uint)(f - 1); // VK_F1
            return true;
        }

        return false;
    }
}

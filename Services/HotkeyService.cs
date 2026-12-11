using System.Windows.Input;
using System.Windows.Interop;

namespace MMD.Services;

public sealed class HotkeyService : IDisposable
{
    private const int HotkeyId = 0x4D4D; // 'MM'
    private IntPtr _hwnd;
    private HwndSource? _source;
    private bool _isRegistered;

    public event Action? HotkeyPressed;
    public bool IsRegistered => _isRegistered;

    public void Attach(IntPtr hwnd)
    {
        Detach();
        _hwnd = hwnd;
        _source = HwndSource.FromHwnd(hwnd);
        _source?.AddHook(WndProc);
    }

    public bool Register(uint modifiers, uint virtualKey)
    {
        if (_hwnd == IntPtr.Zero) return false;

        Unregister();

        // Add MOD_NOREPEAT so holding the hotkey doesn't rapidly toggle
        bool ok = NativeMethods.RegisterHotKey(
            _hwnd,
            HotkeyId,
            modifiers | NativeMethods.MOD_NOREPEAT,
            virtualKey);

        _isRegistered = ok;
        return ok;
    }

    public void Unregister()
    {
        if (_hwnd != IntPtr.Zero && _isRegistered)
        {
            NativeMethods.UnregisterHotKey(_hwnd, HotkeyId);
            _isRegistered = false;
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY && wParam.ToInt32() == HotkeyId)
        {
            HotkeyPressed?.Invoke();
            handled = true;
        }
        return IntPtr.Zero;
    }

    public static string FormatHotkey(uint modifiers, uint virtualKey)
    {
        var parts = new List<string>();
        if ((modifiers & NativeMethods.MOD_CONTROL) != 0) parts.Add("Ctrl");
        if ((modifiers & NativeMethods.MOD_ALT) != 0) parts.Add("Alt");
        if ((modifiers & NativeMethods.MOD_SHIFT) != 0) parts.Add("Shift");
        if ((modifiers & NativeMethods.MOD_WIN) != 0) parts.Add("Win");

        Key wpfKey = KeyInterop.KeyFromVirtualKey((int)virtualKey);
        string keyName = wpfKey switch
        {
            Key.Down => "Down Arrow",
            Key.Up => "Up Arrow",
            Key.Left => "Left Arrow",
            Key.Right => "Right Arrow",
            _ => wpfKey.ToString()
        };

        parts.Add(keyName);
        return string.Join(" + ", parts);
    }

    public void Dispose()
    {
        Detach();
    }

    private void Detach()
    {
        Unregister();
        if (_source != null)
        {
            _source.RemoveHook(WndProc);
            _source = null;
        }
        _hwnd = IntPtr.Zero;
    }
}

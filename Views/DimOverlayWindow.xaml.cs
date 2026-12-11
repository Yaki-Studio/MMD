using System.Drawing;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using MMD.Services;

namespace MMD.Views;

public partial class DimOverlayWindow : Window
{
    private Rectangle _bounds;
    private bool _isClosing;

    public DimOverlayWindow(Rectangle bounds, int dimLevel, int warmTintLevel)
    {
        InitializeComponent();
        _bounds = bounds;
        UpdateLevels(dimLevel, warmTintLevel);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        IntPtr hwnd = new WindowInteropHelper(this).Handle;

        // Combine WS_EX_LAYERED + WS_EX_TRANSPARENT for true OS-level click-through,
        // plus WS_EX_TOOLWINDOW (hide from Alt+Tab) and WS_EX_NOACTIVATE (never steal focus).
        long exStyle = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE).ToInt64();
        exStyle |= NativeMethods.WS_EX_LAYERED
                 | NativeMethods.WS_EX_TRANSPARENT
                 | NativeMethods.WS_EX_TOOLWINDOW
                 | NativeMethods.WS_EX_NOACTIVATE;

        NativeMethods.SetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE, new IntPtr(exStyle));
        ApplyPhysicalBounds(hwnd);
    }

    public void UpdateBounds(Rectangle bounds)
    {
        _bounds = bounds;
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero)
        {
            ApplyPhysicalBounds(hwnd);
        }
    }

    private void ApplyPhysicalBounds(IntPtr hwnd)
    {
        NativeMethods.SetWindowPos(
            hwnd,
            NativeMethods.HWND_TOPMOST,
            _bounds.X,
            _bounds.Y,
            _bounds.Width,
            _bounds.Height,
            NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_NOOWNERZORDER | NativeMethods.SWP_SHOWWINDOW);
    }

    public void UpdateLevels(int dimLevel, int warmTintLevel)
    {
        double dimOpacity = Math.Clamp(dimLevel, 0, 95) / 100.0;
        double warmOpacity = Math.Clamp(warmTintLevel, 0, 100) / 100.0 * 0.42;

        BlackLayer.Opacity = dimOpacity;
        WarmLayer.Opacity = warmOpacity;
    }

    public void FadeIn(int durationMs)
    {
        _isClosing = false;
        if (!IsVisible)
        {
            Show();
        }

        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero)
        {
            ApplyPhysicalBounds(hwnd);
        }

        var anim = new DoubleAnimation
        {
            To = 1.0,
            Duration = TimeSpan.FromMilliseconds(Math.Max(0, durationMs)),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        DimRoot.BeginAnimation(OpacityProperty, anim);
    }

    public void FadeOutAndClose(int durationMs)
    {
        if (_isClosing) return;
        _isClosing = true;

        if (durationMs <= 0)
        {
            Close();
            return;
        }

        var anim = new DoubleAnimation
        {
            To = 0.0,
            Duration = TimeSpan.FromMilliseconds(durationMs),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
        };
        anim.Completed += (_, _) =>
        {
            if (_isClosing)
            {
                Close();
            }
        };
        DimRoot.BeginAnimation(OpacityProperty, anim);
    }
}

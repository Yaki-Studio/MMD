using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using MMD.Models;

namespace MMD.Services;

public sealed class TrayService : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _menu;
    private Icon? _activeIcon;
    private Icon? _idleIcon;

    public event Action? ShowRequested;
    public event Action? ToggleDimmingRequested;
    public event Action<int>? PresetDimRequested;
    public event Action<MonitorItem>? MonitorToggled;
    public event Action? ExitRequested;

    public TrayService()
    {
        _idleIcon = CreateTrayIcon(isDimming: false);
        _activeIcon = CreateTrayIcon(isDimming: true);

        _menu = new ContextMenuStrip();
        _notifyIcon = new NotifyIcon
        {
            Icon = _idleIcon,
            Text = "MMD — Multi Monitor Dimming (Standby)",
            Visible = true,
            ContextMenuStrip = _menu
        };

        _notifyIcon.DoubleClick += (_, _) => ShowRequested?.Invoke();
        _notifyIcon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                ShowRequested?.Invoke();
            }
        };
    }

    public void UpdateState(bool isDimming, string hotkeyText, IReadOnlyList<MonitorItem> monitors)
    {
        _notifyIcon.Icon = isDimming ? _activeIcon : _idleIcon;
        string stateText = isDimming ? "Active" : "Standby";
        string tooltip = $"MMD ({stateText}) — {hotkeyText}";
        _notifyIcon.Text = tooltip.Length > 63 ? tooltip[..63] : tooltip;

        _menu.Items.Clear();

        var toggleItem = new ToolStripMenuItem(isDimming ? "Restore Screens" : "Dim Selected Monitors")
        {
            ShortcutKeyDisplayString = hotkeyText,
            Font = new Font(_menu.Font, FontStyle.Bold)
        };
        toggleItem.Click += (_, _) => ToggleDimmingRequested?.Invoke();
        _menu.Items.Add(toggleItem);

        var presetsMenu = new ToolStripMenuItem("Quick Dim Level");
        foreach (int level in new[] { 25, 50, 75, 90 })
        {
            int captured = level;
            var item = new ToolStripMenuItem($"{captured}%");
            item.Click += (_, _) => PresetDimRequested?.Invoke(captured);
            presetsMenu.DropDownItems.Add(item);
        }
        _menu.Items.Add(presetsMenu);

        if (monitors.Count > 0)
        {
            _menu.Items.Add(new ToolStripSeparator());
            foreach (var monitor in monitors)
            {
                var captured = monitor;
                var mItem = new ToolStripMenuItem($"{monitor.DisplayTitle} ({monitor.DimLevel}%)")
                {
                    Checked = monitor.IsSelected,
                    CheckOnClick = false
                };
                mItem.Click += (_, _) => MonitorToggled?.Invoke(captured);
                _menu.Items.Add(mItem);
            }
        }

        _menu.Items.Add(new ToolStripSeparator());

        var openItem = new ToolStripMenuItem("Open MMD");
        openItem.Click += (_, _) => ShowRequested?.Invoke();
        _menu.Items.Add(openItem);

        var exitItem = new ToolStripMenuItem("Exit");
        exitItem.Click += (_, _) => ExitRequested?.Invoke();
        _menu.Items.Add(exitItem);
    }

    private static Icon CreateTrayIcon(bool isDimming)
    {
        using var bmp = new Bitmap(32, 32);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        g.Clear(Color.Transparent);

        using var bgPath = new GraphicsPath();
        int r = 6;
        bgPath.AddArc(1, 1, r * 2, r * 2, 180, 90);
        bgPath.AddArc(30 - r * 2, 1, r * 2, r * 2, 270, 90);
        bgPath.AddArc(30 - r * 2, 30 - r * 2, r * 2, r * 2, 0, 90);
        bgPath.AddArc(1, 30 - r * 2, r * 2, r * 2, 90, 90);
        bgPath.CloseFigure();

        using var bgBrush = new SolidBrush(Color.FromArgb(244, 245, 247));
        using var borderPen = new Pen(isDimming ? Color.FromArgb(220, 38, 38) : Color.FromArgb(180, 185, 195), isDimming ? 2f : 1.5f);
        g.FillPath(bgBrush, bgPath);
        g.DrawPath(borderPen, bgPath);

        using var font = new Font("Segoe UI", 7.5f, FontStyle.Bold, GraphicsUnit.Point);
        using var blackBrush = new SolidBrush(Color.FromArgb(15, 15, 18));
        using var redBrush = new SolidBrush(Color.FromArgb(220, 38, 38));

        var mmSize = g.MeasureString("MM", font, PointF.Empty, StringFormat.GenericTypographic);
        var dSize = g.MeasureString("D", font, PointF.Empty, StringFormat.GenericTypographic);
        float totalW = mmSize.Width + dSize.Width;
        float startX = (32f - totalW) / 2f;
        float startY = (32f - Math.Max(mmSize.Height, dSize.Height)) / 2f;

        g.DrawString("MM", font, blackBrush, startX, startY, StringFormat.GenericTypographic);
        g.DrawString("D", font, redBrush, startX + mmSize.Width, startY, StringFormat.GenericTypographic);

        if (isDimming)
        {
            using var dotBrush = new SolidBrush(Color.FromArgb(16, 185, 129));
            g.FillEllipse(dotBrush, 23, 3, 6, 6);
        }

        IntPtr hIcon = bmp.GetHicon();
        return Icon.FromHandle(hIcon);
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _menu.Dispose();
        _idleIcon?.Dispose();
        _activeIcon?.Dispose();
    }
}

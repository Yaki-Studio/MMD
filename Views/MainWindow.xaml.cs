using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
using MMD.Models;
using MMD.Services;
using Color = System.Windows.Media.Color;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace MMD.Views;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<MonitorItem> _monitors = new();
    private readonly OverlayManager _overlayManager = new();
    private readonly HotkeyService _hotkeyService = new();
    private readonly TrayService _trayService = new();

    private AppSettings _settings = new();
    private bool _isLoading;
    private bool _isExiting;
    private bool _isRecordingHotkey;
    private bool _isSyncingSliders;

    public MainWindow()
    {
        InitializeComponent();
        MonitorsItemsControl.ItemsSource = _monitors;

        _hotkeyService.HotkeyPressed += OnGlobalHotkeyPressed;

        _trayService.ShowRequested += RestoreFromTray;
        _trayService.ToggleDimmingRequested += ToggleDimming;
        _trayService.PresetDimRequested += ApplyPresetDim;
        _trayService.MonitorToggled += OnTrayMonitorToggled;
        _trayService.ExitRequested += ExitApplication;

        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        _hotkeyService.Attach(hwnd);

        LoadAppState();
    }

    private void LoadAppState()
    {
        _isLoading = true;
        try
        {
            _settings = SettingsService.Load();

            LinkSlidersCheckBox.IsChecked = _settings.LinkMonitorDimLevels;
            MinimizeToTrayCheckBox.IsChecked = _settings.MinimizeToTrayOnClose;
            WarmTintSlider.Value = Math.Clamp(_settings.WarmTintLevel, 0, 100);
            WarmTintValueText.Text = $"{(int)WarmTintSlider.Value}%";

            int fadeMs = Math.Clamp(_settings.FadeDurationMs, 0, 1000);
            FadeSpeedSlider.Value = fadeMs;
            FadeSpeedValueText.Text = fadeMs == 0 ? "Instant" : $"{fadeMs}ms";

            ApplyTheme(_settings.ThemeMode);
            RefreshMonitors();
            RegisterConfiguredHotkey();
            UpdateUiState();
        }
        finally
        {
            _isLoading = false;
        }
    }

    private void RefreshMonitors()
    {
        var detected = MonitorService.GetMonitors();
        _monitors.Clear();

        foreach (var m in detected)
        {
            if (_settings.MonitorProfiles.TryGetValue(m.DeviceName, out var profile))
            {
                m.IsSelected = profile.IsSelected;
                m.DimLevel = profile.DimLevel;
            }
            else
            {
                // Default: select non-primary monitors if multiple exist, otherwise leave unselected for safety
                m.IsSelected = detected.Count > 1 && !m.IsPrimary;
                m.DimLevel = _settings.MasterDimLevel;
            }

            _monitors.Add(m);
        }

        if (_overlayManager.IsDimming)
        {
            _overlayManager.UpdateActiveOverlays(_monitors, (int)WarmTintSlider.Value, _settings.FadeDurationMs);
        }

        UpdateTray();
    }

    private void RegisterConfiguredHotkey()
    {
        bool ok = _hotkeyService.Register(_settings.HotkeyModifiers, _settings.HotkeyVirtualKey);
        string label = HotkeyService.FormatHotkey(_settings.HotkeyModifiers, _settings.HotkeyVirtualKey);
        HotkeyButton.Content = ok ? $"Hotkey: {label}" : $"Hotkey Unavailable ({label})";
        UpdateTray();
    }

    private void OnGlobalHotkeyPressed()
    {
        Dispatcher.Invoke(ToggleDimming);
    }

    private void ToggleDimming()
    {
        if (_overlayManager.IsDimming)
        {
            _overlayManager.StopDimming(_settings.FadeDurationMs);
        }
        else
        {
            if (!_monitors.Any(m => m.IsSelected))
            {
                FooterHintText.Text = "Select at least one display to dim.";
                return;
            }
            _overlayManager.StartDimming(_monitors, (int)WarmTintSlider.Value, _settings.FadeDurationMs);
        }

        UpdateUiState();
        UpdateTray();
    }

    private void ApplyPresetDim(int level)
    {
        _isSyncingSliders = true;
        try
        {
            foreach (var m in _monitors)
            {
                if (_settings.LinkMonitorDimLevels || m.IsSelected)
                {
                    m.DimLevel = level;
                }
            }
            _settings.MasterDimLevel = level;
        }
        finally
        {
            _isSyncingSliders = false;
        }

        if (_overlayManager.IsDimming)
        {
            _overlayManager.UpdateActiveOverlays(_monitors, (int)WarmTintSlider.Value, 0);
        }

        SaveAppState();
        UpdateTray();
    }

    private void OnTrayMonitorToggled(MonitorItem monitor)
    {
        Dispatcher.Invoke(() =>
        {
            monitor.IsSelected = !monitor.IsSelected;
            OnMonitorsModified();
        });
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e)
    {
        Dispatcher.BeginInvoke(() =>
        {
            RefreshMonitors();
        });
    }

    private void OnMonitorsModified()
    {
        if (_isLoading) return;

        if (_overlayManager.IsDimming)
        {
            _overlayManager.UpdateActiveOverlays(_monitors, (int)WarmTintSlider.Value, _settings.FadeDurationMs);
        }

        SaveAppState();
        UpdateUiState();
        UpdateTray();
    }

    private void SaveAppState()
    {
        if (_isLoading) return;

        _settings.LinkMonitorDimLevels = LinkSlidersCheckBox.IsChecked == true;
        _settings.MinimizeToTrayOnClose = MinimizeToTrayCheckBox.IsChecked == true;
        _settings.WarmTintLevel = (int)WarmTintSlider.Value;
        _settings.FadeDurationMs = (int)FadeSpeedSlider.Value;

        foreach (var m in _monitors)
        {
            _settings.MonitorProfiles[m.DeviceName] = new MonitorProfile
            {
                IsSelected = m.IsSelected,
                DimLevel = m.DimLevel
            };
        }

        SettingsService.Save(_settings);
    }

    private void UpdateUiState()
    {
        bool active = _overlayManager.IsDimming;
        ToggleDimButton.Content = active ? "Restore Screens" : "Dim Selected Monitors";
        StatusBadgeText.Text = active ? "ACTIVE" : "STANDBY";
        StatusBadge.Background = new SolidColorBrush(active
            ? Color.FromRgb(16, 185, 129)
            : Color.FromRgb(30, 41, 59));
        StatusBadgeText.Foreground = new SolidColorBrush(active
            ? Colors.White
            : Color.FromRgb(156, 163, 175));
    }

    private void UpdateTray()
    {
        string hotkeyText = HotkeyService.FormatHotkey(_settings.HotkeyModifiers, _settings.HotkeyVirtualKey);
        _trayService.UpdateState(_overlayManager.IsDimming, hotkeyText, _monitors);
    }

    private void ApplyTheme(string themeMode)
    {
        bool dos = string.Equals(themeMode, "RetroDos", StringComparison.OrdinalIgnoreCase);
        _settings.ThemeMode = dos ? "RetroDos" : "FluentDark";
        ThemeToggleButton.Content = dos ? "Theme: Retro DOS" : "Theme: Fluent";

        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        // COLORREF is 0x00BBGGRR
        NativeMethods.ApplyDarkTitleBar(hwnd, dos ? 0x00000000 : 0x00181311);

        var res = System.Windows.Application.Current.Resources;
        if (dos)
        {
            res["AppBgBrush"] = new SolidColorBrush(Color.FromRgb(0, 0, 0));
            res["CardBgBrush"] = new SolidColorBrush(Color.FromRgb(6, 18, 6));
            res["CardBorderBrush"] = new SolidColorBrush(Color.FromRgb(0, 140, 0));
            res["TextPrimaryBrush"] = new SolidColorBrush(Color.FromRgb(0, 255, 65));
            res["TextSecondaryBrush"] = new SolidColorBrush(Color.FromRgb(0, 185, 45));
            res["AccentBrush"] = new SolidColorBrush(Color.FromRgb(0, 140, 0));
            res["AccentHoverBrush"] = new SolidColorBrush(Color.FromRgb(0, 180, 0));
            res["ButtonBgBrush"] = new SolidColorBrush(Color.FromRgb(0, 32, 0));
            res["ButtonHoverBrush"] = new SolidColorBrush(Color.FromRgb(0, 56, 0));
            FontFamily = new System.Windows.Media.FontFamily("Consolas, Courier New, monospace");
        }
        else
        {
            res["AppBgBrush"] = new SolidColorBrush(Color.FromRgb(17, 19, 24));
            res["CardBgBrush"] = new SolidColorBrush(Color.FromRgb(26, 29, 36));
            res["CardBorderBrush"] = new SolidColorBrush(Color.FromRgb(42, 47, 58));
            res["TextPrimaryBrush"] = new SolidColorBrush(Color.FromRgb(243, 244, 246));
            res["TextSecondaryBrush"] = new SolidColorBrush(Color.FromRgb(156, 163, 175));
            res["AccentBrush"] = new SolidColorBrush(Color.FromRgb(99, 102, 241));
            res["AccentHoverBrush"] = new SolidColorBrush(Color.FromRgb(79, 70, 229));
            res["ButtonBgBrush"] = new SolidColorBrush(Color.FromRgb(35, 39, 50));
            res["ButtonHoverBrush"] = new SolidColorBrush(Color.FromRgb(45, 51, 66));
            FontFamily = new System.Windows.Media.FontFamily("Segoe UI Variable, Segoe UI, sans-serif");
        }
    }

    private void ToggleDimButton_Click(object sender, RoutedEventArgs e) => ToggleDimming();

    private void PresetButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button btn && int.TryParse(btn.Tag?.ToString(), out int level))
        {
            ApplyPresetDim(level);
        }
    }

    private void MonitorSelection_Changed(object sender, RoutedEventArgs e) => OnMonitorsModified();

    private void MonitorDimSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isLoading || _isSyncingSliders) return;

        if (sender is Slider slider && slider.DataContext is MonitorItem changedMonitor)
        {
            if (LinkSlidersCheckBox.IsChecked == true)
            {
                _isSyncingSliders = true;
                try
                {
                    foreach (var m in _monitors)
                    {
                        if (!ReferenceEquals(m, changedMonitor))
                        {
                            m.DimLevel = changedMonitor.DimLevel;
                        }
                    }
                }
                finally
                {
                    _isSyncingSliders = false;
                }
            }

            if (_overlayManager.IsDimming)
            {
                _overlayManager.UpdateActiveOverlays(_monitors, (int)WarmTintSlider.Value, 0);
            }

            SaveAppState();
            UpdateTray();
        }
    }

    private void WarmTintSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isLoading) return;
        WarmTintValueText.Text = $"{(int)WarmTintSlider.Value}%";

        if (_overlayManager.IsDimming)
        {
            _overlayManager.UpdateActiveOverlays(_monitors, (int)WarmTintSlider.Value, 0);
        }

        SaveAppState();
    }

    private void FadeSpeedSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isLoading) return;
        int ms = (int)FadeSpeedSlider.Value;
        FadeSpeedValueText.Text = ms == 0 ? "Instant" : $"{ms}ms";
        _settings.FadeDurationMs = ms;
        SaveAppState();
    }

    private void LinkSlidersCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        if (_isLoading) return;
        SaveAppState();
    }

    private void MinimizeToTrayCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        if (_isLoading) return;
        SaveAppState();
    }

    private void RefreshMonitorsButton_Click(object sender, RoutedEventArgs e) => RefreshMonitors();

    private void ThemeToggleButton_Click(object sender, RoutedEventArgs e)
    {
        string next = _settings.ThemeMode == "RetroDos" ? "FluentDark" : "RetroDos";
        ApplyTheme(next);
        SaveAppState();
    }

    private void HotkeyButton_Click(object sender, RoutedEventArgs e)
    {
        _isRecordingHotkey = true;
        HotkeyButton.Content = "Press new hotkey... (Esc to cancel)";
        Focus();
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (!_isRecordingHotkey)
        {
            base.OnPreviewKeyDown(e);
            return;
        }

        e.Handled = true;
        Key key = e.Key == Key.System ? e.SystemKey : e.Key;

        if (key == Key.Escape)
        {
            _isRecordingHotkey = false;
            RegisterConfiguredHotkey();
            return;
        }

        // Ignore bare modifier keys while user is still pressing the combo
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin)
        {
            return;
        }

        uint mods = 0;
        if ((Keyboard.Modifiers & ModifierKeys.Control) != 0) mods |= NativeMethods.MOD_CONTROL;
        if ((Keyboard.Modifiers & ModifierKeys.Alt) != 0) mods |= NativeMethods.MOD_ALT;
        if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0) mods |= NativeMethods.MOD_SHIFT;
        if ((Keyboard.Modifiers & ModifierKeys.Windows) != 0) mods |= NativeMethods.MOD_WIN;

        if (mods == 0)
        {
            FooterHintText.Text = "Include at least one modifier (Ctrl, Alt, or Shift) for a global hotkey.";
            return;
        }

        uint vk = (uint)KeyInterop.VirtualKeyFromKey(key);
        _isRecordingHotkey = false;
        _settings.HotkeyModifiers = mods;
        _settings.HotkeyVirtualKey = vk;

        RegisterConfiguredHotkey();
        SaveAppState();
        FooterHintText.Text = "Global hotkey updated.";
    }

    private void HideToTrayButton_Click(object sender, RoutedEventArgs e) => Hide();

    private void RestoreFromTray()
    {
        Dispatcher.Invoke(() =>
        {
            Show();
            if (WindowState == WindowState.Minimized)
            {
                WindowState = WindowState.Normal;
            }
            Activate();
        });
    }

    private void ExitButton_Click(object sender, RoutedEventArgs e) => ExitApplication();

    private void ExitApplication()
    {
        Dispatcher.Invoke(() =>
        {
            _isExiting = true;
            CleanupResources();
            System.Windows.Application.Current.Shutdown();
        });
    }

    private void CleanupResources()
    {
        SaveAppState();
        _overlayManager.ForceCloseAll();
        _hotkeyService.Dispose();
        _trayService.Dispose();
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_isExiting && _settings.MinimizeToTrayOnClose)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        if (!_isExiting)
        {
            _isExiting = true;
            CleanupResources();
            System.Windows.Application.Current.Shutdown();
        }
        base.OnClosing(e);
    }
}

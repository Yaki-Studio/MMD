using System.ComponentModel;
using System.Drawing;
using System.Runtime.CompilerServices;

namespace MMD.Models;

public class MonitorItem : INotifyPropertyChanged
{
    private bool _isSelected;
    private int _dimLevel = 50;

    public int Index { get; init; }
    public string DeviceName { get; init; } = string.Empty;
    public string FriendlyName { get; init; } = string.Empty;
    public bool IsPrimary { get; init; }
    public Rectangle Bounds { get; init; }

    public string DisplayTitle =>
        string.IsNullOrWhiteSpace(FriendlyName)
            ? $"Monitor {Index + 1}" + (IsPrimary ? " (Primary)" : "")
            : $"Monitor {Index + 1} — {FriendlyName}" + (IsPrimary ? " (Primary)" : "");

    public string ResolutionText => $"{Bounds.Width} × {Bounds.Height}";

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected != value)
            {
                _isSelected = value;
                OnPropertyChanged();
            }
        }
    }

    public int DimLevel
    {
        get => _dimLevel;
        set
        {
            int clamped = Math.Clamp(value, 0, 95);
            if (_dimLevel != clamped)
            {
                _dimLevel = clamped;
                OnPropertyChanged();
            }
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

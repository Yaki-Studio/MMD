using MMD.Models;
using MMD.Views;

namespace MMD.Services;

public sealed class OverlayManager : IDisposable
{
    private readonly Dictionary<string, DimOverlayWindow> _overlays = new();

    public bool IsDimming { get; private set; }

    public void StartDimming(IEnumerable<MonitorItem> monitors, int warmTintLevel, int fadeDurationMs)
    {
        var selected = monitors.Where(m => m.IsSelected).ToList();
        if (selected.Count == 0)
        {
            StopDimming(fadeDurationMs);
            return;
        }

        IsDimming = true;

        var activeKeys = new HashSet<string>(selected.Select(m => m.DeviceName));
        foreach (var key in _overlays.Keys.Where(k => !activeKeys.Contains(k)).ToList())
        {
            _overlays[key].FadeOutAndClose(fadeDurationMs);
            _overlays.Remove(key);
        }

        foreach (var monitor in selected)
        {
            if (_overlays.TryGetValue(monitor.DeviceName, out var existing))
            {
                existing.UpdateBounds(monitor.Bounds);
                existing.UpdateLevels(monitor.DimLevel, warmTintLevel);
                existing.FadeIn(fadeDurationMs);
            }
            else
            {
                var overlay = new DimOverlayWindow(monitor.Bounds, monitor.DimLevel, warmTintLevel);
                _overlays[monitor.DeviceName] = overlay;
                overlay.FadeIn(fadeDurationMs);
            }
        }
    }

    public void UpdateActiveOverlays(IEnumerable<MonitorItem> monitors, int warmTintLevel, int fadeDurationMs)
    {
        if (!IsDimming) return;
        StartDimming(monitors, warmTintLevel, fadeDurationMs);
    }

    public void StopDimming(int fadeDurationMs)
    {
        IsDimming = false;
        foreach (var overlay in _overlays.Values.ToList())
        {
            overlay.FadeOutAndClose(fadeDurationMs);
        }
        _overlays.Clear();
    }

    public void ForceCloseAll()
    {
        IsDimming = false;
        foreach (var overlay in _overlays.Values.ToList())
        {
            try { overlay.Close(); } catch { }
        }
        _overlays.Clear();
    }

    public void Dispose()
    {
        ForceCloseAll();
    }
}

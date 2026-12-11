using System.Runtime.InteropServices;
using System.Windows.Forms;
using MMD.Models;

namespace MMD.Services;

public static class MonitorService
{
    public static List<MonitorItem> GetMonitors()
    {
        var screens = Screen.AllScreens;
        var items = new List<MonitorItem>(screens.Length);

        for (int i = 0; i < screens.Length; i++)
        {
            var screen = screens[i];
            string friendly = GetFriendlyMonitorName(screen.DeviceName);

            items.Add(new MonitorItem
            {
                Index = i,
                DeviceName = screen.DeviceName,
                FriendlyName = friendly,
                IsPrimary = screen.Primary,
                Bounds = screen.Bounds,
                IsSelected = false,
                DimLevel = 50
            });
        }

        return items;
    }

    private static string GetFriendlyMonitorName(string deviceName)
    {
        try
        {
            var monitorDevice = new NativeMethods.DISPLAY_DEVICE
            {
                cb = Marshal.SizeOf<NativeMethods.DISPLAY_DEVICE>()
            };

            if (NativeMethods.EnumDisplayDevices(deviceName, 0, ref monitorDevice, 0))
            {
                string name = monitorDevice.DeviceString?.Trim() ?? string.Empty;
                if (!string.IsNullOrEmpty(name) && !name.Equals("Generic PnP Monitor", StringComparison.OrdinalIgnoreCase))
                {
                    return name;
                }
            }

            // Fallback to adapter name if monitor name is generic
            var adapterDevice = new NativeMethods.DISPLAY_DEVICE
            {
                cb = Marshal.SizeOf<NativeMethods.DISPLAY_DEVICE>()
            };

            for (uint i = 0; NativeMethods.EnumDisplayDevices(null, i, ref adapterDevice, 0); i++)
            {
                if (string.Equals(adapterDevice.DeviceName, deviceName, StringComparison.OrdinalIgnoreCase))
                {
                    return adapterDevice.DeviceString?.Trim() ?? string.Empty;
                }
            }
        }
        catch
        {
            // Ignore and fall back to generic label
        }

        return string.Empty;
    }
}

<div align="center">

# MMD — Multi Monitor Dimming

**A lightweight Windows 10/11 utility to dim individual monitors with true click-through overlays.**

![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011-0078D6?style=for-the-badge&logo=windows&logoColor=white)
![Framework](https://img.shields.io/badge/.NET-9.0%20WPF-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![Architecture](https://img.shields.io/badge/Arch-x64-334155?style=for-the-badge)
![Registry](https://img.shields.io/badge/Startup%20%2F%20Registry-None-10B981?style=for-the-badge)

</div>

---

## Features

| Feature | Description |
| :--- | :--- |
| **Per-Monitor Dimming** | Select any combination of displays (including primary) and set independent dim levels (`0%`–`95%`), or link all sliders together. |
| **True Click-Through** | Overlays use `WS_EX_LAYERED \| WS_EX_TRANSPARENT \| WS_EX_NOACTIVATE` so mouse clicks, drags, scrolling, and focus pass straight through. |
| **Warm Night Tint** | Optional amber blue-light filter (`0%`–`100%`) that layers smoothly with black dimming. |
| **Adjustable Fade Speed** | Smooth fade-in and fade-out transitions from `Instant` (`0ms`) up to `1000ms`. |
| **Custom Global Hotkey** | Toggle dimming from anywhere (default `Ctrl + Down Arrow`). Click the hotkey button in the app to record your own shortcut. |
| **Quick Presets** | One-click dim levels (`25%`, `50%`, `75%`, `90%`). |
| **Per-Monitor DPI Aware** | `PerMonitorV2` DPI awareness accurately covers mixed-DPI multi-monitor setups. |
| **System Tray Controls** | Minimize to the tray on demand (or optionally on close) with quick presets and per-monitor toggles. |
| **Themes** | Switch between **Fluent Dark** and **Retro DOS** themes. |

---

## Quick Start

1. Download or run **`MMD.exe`** *(requires the [.NET 9 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/9.0) on Windows 10/11)*.
2. Check the displays you want to dim and adjust each monitor's **Dim Level** slider.
3. Click **Dim Selected Monitors** or press **`Ctrl + Down Arrow`** to toggle dimming from anywhere.
4. *(Optional)* Check **Minimize to tray on close** if you want the `X` button to hide MMD to the system tray instead of exiting.

---

## Controls & Shortcuts

| Action | Default Control |
| :--- | :--- |
| **Toggle Dimming** | `Ctrl + Down Arrow` *(customizable)* |
| **Quick Presets** | `25%` / `50%` / `75%` / `90%` buttons or Tray Menu |
| **Minimize to Tray** | **Hide to Tray** button *(or `X` when option is enabled)* |
| **Restore from Tray** | Left-click or double-click the tray icon |

---

## Privacy & Safety

- Settings are stored locally in `%LocalAppData%\MMD\MMD_settings.json`.
- Runs strictly on-demand (`asInvoker`) with **no** Windows Registry edits, **no** startup entries, and **no** network requests.

---

## Building from Source

**Requirements:** [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) on Windows 10/11.

```powershell
# Run from source
dotnet run -c Release

# Publish single-file executable
dotnet publish MMD.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o ./publish
```

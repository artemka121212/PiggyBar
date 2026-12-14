<div align="center">

# PiggyBar

**Lightweight Windows 11 Taskbar System Monitor, Pixel Pet Companion & Taskbar Controller**

[![Windows 11](https://img.shields.io/badge/Windows-11-0078D4?logo=windows11&logoColor=white)](#requirements)
[![License: MIT](https://img.shields.io/badge/License-MIT-2ea44f.svg)](LICENSE)
[![Zero SDK](https://img.shields.io/badge/Build-Zero%20SDK%20(.NET%204.x)-blueviolet)](#build-from-source)
[![12 Languages](https://img.shields.io/badge/Languages-12-ff79c6)](#languages)

**English** | [Русский](docs/i18n/README.ru.md) | [中文](docs/i18n/README.zh.md) | [Беларуская](docs/i18n/README.be.md) | [Українська](docs/i18n/README.uk.md) | [Polski](docs/i18n/README.pl.md) | [Español](docs/i18n/README.es.md) | [Deutsch](docs/i18n/README.de.md) | [Français](docs/i18n/README.fr.md) | [Português](docs/i18n/README.pt.md) | [日本語](docs/i18n/README.ja.md) | [한국어](docs/i18n/README.ko.md)

<br>

<img src="assets/hero-overview.png" alt="PiggyBar Overview" width="880" />

</div>

---

## Highlights

- **Native Taskbar Integration (Zero Overlap):** Renders directly inside the Windows 11 taskbar (`Shell_TrayWnd`) with optional **Unified Right Tray** mode (custom clock, keyboard layout pill, network indicator, hidden tray chevron, and volume scroll).
- **Live Hardware Telemetry & Temperatures:** Real-time **CPU / RAM / GPU** load, **CPU & GPU temperatures (`°C`)**, package power (`W`), boost clocks (`GHz` / `MHz`), GPU fan (`%` / `RPM`), **VRAM**, and free disk space — read without administrator privileges via MSI Afterburner Shared Memory (`MAHMSharedMemory`) and direct NVIDIA `nvml.dll`.
- **11 Display Styles (Including Analog Speedometers):** `Wave`, `LED`, `Bars`, `Digits`, `Pixel`, `Gauge`, `Matrix`, `Rings`, `Dual`, `Pulse`, and **`Speedo`** (rotating needle gauges).
- **8 Color Palettes:** `Classic`, `Cyber`, `Matrix`, `Nord`, `Sunset`, `Sakura`, `Winter`, `Mono`.
- **12 Animated Pixel Companions + New Year Mode:** `Pinky`, `Boar`, `Cyber`, `Goldie`, `Family`, `Ginger`, `Tuxedo`, `Corgi`, `Husky`, `Fox`, `Bunny`, and `Duck` — reacts to system load (`Chill`, `Trot`, `Sprint`, `Turbo`, `Happy`), optional festive Christmas tree, falling snow, snowbank, and Santa hat.
- **Built-In Windows 11 Taskbar Controller:** Move the **Start button** (`Left` / `Center`), change **Search bar style** (`Hidden` / `Icon` / `Box` / `Icon + Text`), toggle **Task View**, **Widgets**, **Auto-Hide**, **End Task in right-click menu**, and **Combine taskbar buttons** — with automatic `.reg` backup before any edit, 1-click **Restore Reg**, **Win11 Default**, and safe **Restart Shell**.
- **Drag-and-Drop Module Constructor:** Reorder all **13 taskbar modules** (`Xmas`, `Pet`, `CPU`, `RAM`, `GPU`, `TEMP`, `NET`, `PING`, `VPN`, `Devices`, `BAT`, `VOL`, `Tray`) with your mouse, short-click any chip to toggle it on/off, and tune **Gap** (`4..28px`) and horizontal **Shift** (`0..800px`).
- **Wireless Peripheral Batteries & VPN Country:** Displays Bluetooth/wireless mouse & keyboard battery percentages (with optional integration for [WirelessBatteryPro](https://github.com/artemka121212/WirelessBatteryPro)) and detects active VPN exit country codes.
- **12 Languages with Local Petting Memes:** Every language includes culturally tailored, playful petting reactions that rotate each time you pet your companion.
- **100% Portable, No Admin Required, Zero External Telemetry:** All settings live locally in `HKCU\Software\PiggyBar`. Builds directly from source using Windows' built-in `.NET Framework 4.x` compiler (`csc.exe`) — **no Visual Studio or .NET SDK required**.

---

## Gallery

### 12 Pixel Companions (Normal, Festive New Year & Taskbar 3x Scale)
<img src="assets/pets-gallery.png" alt="12 Pixel Pets Gallery" width="880" />

### 8 Color Palettes & 11 Chart / Speedometer Styles
<img src="assets/styles-and-themes.png" alt="Themes and Styles" width="880" />

### 12 Languages with Local Petting Reactions
<img src="assets/multilingual-memes.png" alt="Multilingual Petting Memes" width="880" />

---

## Requirements

- **OS:** Windows 11 (x64)
- **Runtime:** Built-in Windows `.NET Framework 4.x` (pre-installed on every Windows 11 PC)
- **Optional for CPU/GPU Temperatures:**
  - NVIDIA GPU driver (`nvml.dll`, included automatically) for GPU temp / power / clocks / fan / VRAM.
  - [MSI Afterburner](https://www.msi.com/Landing/afterburner/graphics-cards) running in the background for live CPU temperature, CPU watts, and CPU boost clock without elevation.

---

## Quick Start & Installation

### Option 1: Prebuilt Release (Fastest)
1. Download the latest `PiggyBar-vX.Y.Z-win64.zip` from **[GitHub Releases](../../releases)**.
2. Extract it to any permanent folder (e.g., `C:\Tools\PiggyBar`).
3. Double-click **`Run-PiggyBar.cmd`** to try it portably, or **`Install-PiggyBar.cmd`** to register user-level autostart (`HKCU\...\Run`, with automatic `.reg` backup).

### Option 2: Build from Source (Zero SDK Needed)
```powershell
git clone https://github.com/artemka121212/PiggyBar.git
cd PiggyBar
.\Build-PiggyBar.ps1
.\Install-PiggyBar.ps1
```
> `Build-PiggyBar.ps1` uses `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe` built into Windows — compiles a single ~209 KB `PiggyBar.exe` in ~2 seconds.

---

## Controls & Usage

| Action | Result |
| :--- | :--- |
| **Left-click** metrics / tray icon | Open / close **PiggyBar Studio** (2 tabs: *Style & Pets* and *Win11 Taskbar & Buttons*) |
| **Left-click** pixel pet | Pet your companion (triggers heart animation + rotating local meme quip!) |
| **Middle-click** widget | Cycle through all 11 chart / speedometer styles |
| **Right-click** widget / tray icon | Full quick menu (open tabs, language, style, theme, pet crew, Quick Settings, Task Manager) |
| **Mouse wheel** on Volume | Adjust system volume smoothly (`±4%`) |
| **Click** Volume / Network / Language / Clock | Mute / Win+A Quick Settings / Switch keyboard layout / Calendar & Notifications |
| **Drag module chip** in *Win11 Taskbar & Buttons* | Reorder modules live on the taskbar (short-click toggles ON/OFF) |

### CLI Arguments
- `PiggyBar.exe --studio` — open *Style & Pets* tab
- `PiggyBar.exe --taskbar` — open *Win11 Taskbar & Buttons* tab
- `PiggyBar.exe --quit` — gracefully stop running instance

---

## Privacy, Backups & Uninstall

- **Zero Telemetry / Analytics:** PiggyBar never phones home or collects usage metrics. The only optional network calls are a local ping check (if `PING` module is enabled) and a public GeoIP country code lookup (`US`, `DE`, etc.) only while an active VPN interface is detected.
- **100% Reversible Taskbar Changes:** Before making your first Windows 11 taskbar change, PiggyBar automatically exports `HKCU\...\Explorer\Advanced`, `HKCU\...\Search`, and your original Auto-Hide state to `.\backups\TaskbarBackup_<timestamp>\`. Click **Restore Reg** anytime to revert everything.
- **Note on Windows 11 24H2+ Widgets:** On Windows 11 24H2/25H2, Windows protects `TaskbarDa` at the kernel level; clicking **Widgets** automatically opens `ms-settings:taskbar` so you can toggle it safely via Windows Settings.
- **Clean Uninstall:** Run **`Uninstall-PiggyBar.cmd`** (or `.\Uninstall-PiggyBar.ps1 -RemoveSettings`) to stop PiggyBar, back up & remove autostart, and optionally clear `HKCU\Software\PiggyBar`.

---

## License

Released under the [MIT License](LICENSE).

<div align="center">

# PiggyBar

**Lightweight Taskbar & Menu Bar System Monitor, Pixel Pet Companion & Quick Controls for Windows 11 & macOS**

[![Windows 11](https://img.shields.io/badge/Windows-11-0078D4?logo=windows11&logoColor=white)](#windows-11)
[![macOS 12+](https://img.shields.io/badge/macOS-12%2B-000000?logo=apple&logoColor=white)](#macos)
[![License: MIT](https://img.shields.io/badge/License-MIT-2ea44f.svg)](LICENSE)
[![12 Languages](https://img.shields.io/badge/Languages-12-ff79c6)](#screenshots)

**English** | [Русский](docs/i18n/README.ru.md) | [中文](docs/i18n/README.zh.md) | [Беларуская](docs/i18n/README.be.md) | [Українська](docs/i18n/README.uk.md) | [Polski](docs/i18n/README.pl.md) | [Español](docs/i18n/README.es.md) | [Deutsch](docs/i18n/README.de.md) | [Français](docs/i18n/README.fr.md) | [Português](docs/i18n/README.pt.md) | [日本語](docs/i18n/README.ja.md) | [한국어](docs/i18n/README.ko.md)

<br>

<img src="assets/hero-overview.png" alt="PiggyBar Studio and Taskbar Overview" width="880" />

</div>

---

## Features

- **Windows 11 & macOS:** Docks cleanly inside the Windows 11 taskbar, floats in **Above Taskbar (2nd Row)**, **Top of Screen**, or slim vertical **Right Side** sidebar modes (with direct drag-to-move, edge-drag stretch, and 80%–140% scale), or runs natively in the **macOS Menu Bar**.
- **Quick Controls:** Right-click Volume, Battery, Devices, or Network for instant Audio/Mic mute, Display Brightness, Volume, and Mouse Speed sliders.
- **Live Hardware Telemetry:** Native PC hardware & OS sensors first — real-time CPU, RAM, GPU, temperatures (`°C`), power, clocks, VRAM, fan, disk free space, network, ping, VPN country, and Bluetooth peripheral batteries (native Apple Silicon & Intel Mac temps, NVIDIA NVML, AMD ADL2, live Windows ACPI; optional enrichment from MSI Afterburner, HWiNFO64, Core Temp, AIDA64, or LibreHardwareMonitor).
- **Auto-Update Prompt:** Gently checks GitHub Releases for new versions with a clean prompt to update, open the release page, or skip — plus manual check and toggle in the right-click menu.
- **11 Display Styles & 8 Palettes:** `Wave`, `LED`, `Bars`, `Digits`, `Pixel`, `Gauge`, `Matrix`, `Rings`, `Dual`, `Pulse`, and analog **`Speedo`** across 8 themes (`Classic`, `Cyber`, `Matrix`, `Nord`, `Sunset`, `Sakura`, `Winter`, `Mono`).
- **12 Pixel Companions + Festive Mode:** Pigs, cats, dogs, fox, bunny, and duck that react to CPU/GPU load and rotate localized meme reactions across **12 languages**.
- **Drag-and-Drop Constructor + Taskbar / Dock Controls:** Reorder or toggle modules, tune gap/shift, and customize the Windows 11 Taskbar or macOS Dock with automatic backups and 1-click restore.
- **Lightweight, Portable & Private:** Zero external dependencies, zero analytics, fully reversible.

---

## Screenshots

### Quick Controls & Float Above Taskbar
<img src="assets/quick-controls.png" alt="Quick Controls and Float Above Taskbar" width="880" />

### 12 Pixel Companions (Normal, Festive & Taskbar Scale)
<img src="assets/pets-gallery.png" alt="12 Pixel Pets Gallery" width="880" />

### 8 Color Palettes & 11 Chart / Speedometer Styles
<img src="assets/styles-and-themes.png" alt="Themes and Styles" width="880" />

### 12 Languages with Local Petting Reactions
<img src="assets/multilingual-memes.png" alt="Multilingual Petting Memes" width="880" />

---

## Installation

### Windows 11

**Download release:**
1. Grab `PiggyBar-win64-v1.3.0.zip` from **[Releases](https://github.com/artemka121212/PiggyBar/releases)** and extract it.
2. Run **`Run-PiggyBar.cmd`** (portable) or **`Install-PiggyBar.cmd`** (with autostart & automatic registry backup).

**Build from source (no SDK needed):**
```powershell
git clone https://github.com/artemka121212/PiggyBar.git
cd PiggyBar
.\Build-PiggyBar.ps1
.\Install-PiggyBar.ps1
```

### macOS

Native Swift / AppKit app for macOS 12+ (Apple Silicon & Intel). Requires Xcode Command Line Tools (`xcode-select --install`). See [macos/README.md](macos/README.md).

```bash
cd macos
chmod +x build_macos.sh install_macos.sh uninstall_macos.sh
./install_macos.sh
```

---

## Controls

| Action | Result |
| :--- | :--- |
| **Left-click** metrics | Open / close **PiggyBar Studio** |
| **Left-click** pet | Pet your companion (heart animation + local quip) |
| **Right-click** Volume / Battery / Devices / Network | Open **Quick Controls** (Audio, Mic, Brightness, Mouse speed) |
| **Right-click** metrics / pet | Quick menu (Styles, Themes, Pets, Screen Position / Stretch / Size, Quit) |
| **Drag body / edges** (Top, Right, Above) | Move along screen edge, stretch length from ends, or resize thickness (80%–140%) from inner edge |
| **Middle-click** bar | Cycle through all 11 chart styles |
| **Scroll** on Volume | Adjust volume (`±4%`) |
| **Drag** module chip in Studio | Reorder modules live (click to toggle ON/OFF) |

---

## Uninstall

- **Windows:** Run **`Uninstall-PiggyBar.cmd`** (or `.\Uninstall-PiggyBar.ps1 -RemoveSettings`).
- **macOS:** Run `./macos/uninstall_macos.sh` (add `--remove-settings` to clear preferences).

## License

[MIT License](LICENSE)

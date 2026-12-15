# PiggyBar for macOS

Native Swift / AppKit menu bar system monitor, pixel companion, Quick Controls popover, and macOS Dock controller (macOS 12+, Apple Silicon & Intel).

## Highlights

- **Native Menu Bar Widget:** Live CPU, RAM, GPU, native CPU & GPU temperatures (Apple Silicon & Intel, zero root), Network, Ping, VPN country, Battery, Volume, and Bluetooth peripheral batteries.
- **Auto-Update Prompt:** Checks GitHub Releases with a native prompt to update or skip, plus manual check and toggle in the menu.
- **11 Styles, 8 Palettes & 12 Pixel Pets:** Includes analog **Speedo** gauges and festive New Year mode.
- **Quick Controls Popover:** Right-click Volume, Battery, or Devices for audio/mic mute and Volume, Display Brightness, and Mouse Speed sliders.
- **macOS Dock Manager:** Change Dock position (`Left` / `Bottom` / `Right`), Auto-Hide, Zero Delay, Magnification, and Dim Hidden Apps — with automatic `com.apple.dock.plist` backup and 1-click restore.
- **Zero External Dependencies:** Compiles natively with Apple Command Line Tools (`swiftc`).

## Build & Install

Requires Xcode Command Line Tools (`xcode-select --install`).

```bash
cd macos
chmod +x build_macos.sh install_macos.sh uninstall_macos.sh
./install_macos.sh
```

To build without installing autostart:

```bash
./build_macos.sh
open build/PiggyBar.app
```

## Uninstall

```bash
./uninstall_macos.sh
# Optional: also clear saved preferences
./uninstall_macos.sh --remove-settings
```

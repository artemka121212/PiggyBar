<div align="center">

# PiggyBar

**Leichtgewichtiger Taskleisten- & Menüleisten-Systemmonitor, Pixel-Haustier & Schnellsteuerung für Windows 11 & macOS**

[English](../../README.md) | [Русский](README.ru.md) | [中文](README.zh.md) | [Беларуская](README.be.md) | [Українська](README.uk.md) | [Polski](README.pl.md) | [Español](README.es.md) | **Deutsch** | [Français](README.fr.md) | [Português](README.pt.md) | [日本語](README.ja.md) | [한국어](README.ko.md)

<br>

<img src="../../assets/hero-overview.png" alt="PiggyBar Übersicht" width="880" />

</div>

---

## Funktionen

- **Windows 11 & macOS:** Direkt in der Windows-11-Taskleiste, schwebend im **Über Taskleiste (2. Zeile)**-Modus oder nativ in der **macOS-Menüleiste**.
- **Schnellsteuerung:** Rechtsklick auf Lautstärke, Akku, Geräte oder Netzwerk für Audio-/Mikrofon-Stummschaltung sowie Regler für Lautstärke, Helligkeit und Mausgeschwindigkeit.
- **Live-Hardware-Telemetrie:** CPU, RAM, GPU, Temperaturen (`°C`), Leistung, Taktraten, VRAM, Lüfter, Speicherplatz, Netzwerk, Ping, VPN-Land und Bluetooth-Akkus — ohne Admin-Rechte (NVIDIA, AMD, OS-Sensoren und optional MSI Afterburner).
- **11 Stile & 8 Farbpaletten:** Inklusive analoger Tachometer (**Speedo**).
- **12 Pixel-Begleiter + Festtagsmodus:** Mit lokalen Meme-Reaktionen in **12 Sprachen**.
- **Drag-and-Drop-Konstruktor + Taskleisten-/Dock-Steuerung:** Module neu anordnen und Windows-11-Taskleiste oder macOS Dock mit automatischem Backup und 1-Klick-Wiederherstellung anpassen.
- **Leicht, portabel & privat:** Keine externen Abhängigkeiten, keine Telemetrie, vollständig rückgängig machbar.

---

## Screenshots

### Schnellsteuerung & 2.-Zeile-Modus
<img src="../../assets/quick-controls.png" alt="Schnellsteuerung" width="880" />

### 12 Pixel-Begleiter
<img src="../../assets/pets-gallery.png" alt="Begleiter" width="880" />

### 8 Farbpaletten & 11 Diagramm-Stile
<img src="../../assets/styles-and-themes.png" alt="Themes und Stile" width="880" />

### 12 Sprachen mit lokalen Reaktionen
<img src="../../assets/multilingual-memes.png" alt="Sprachen" width="880" />

---

## Installation

### Windows 11

**Fertiges Release:**
1. `PiggyBar-win64-v1.1.0.zip` unter **[Releases](https://github.com/artemka121212/PiggyBar/releases)** herunterladen und entpacken.
2. **`Run-PiggyBar.cmd`** (portabel) oder **`Install-PiggyBar.cmd`** (mit Autostart & Backup) starten.

**Aus dem Quellcode bauen (kein SDK nötig):**
```powershell
git clone https://github.com/artemka121212/PiggyBar.git
cd PiggyBar
.\Build-PiggyBar.ps1
.\Install-PiggyBar.ps1
```

### macOS

Native Swift-/AppKit-App für macOS 12+ (Apple Silicon & Intel). Erfordert Xcode Command Line Tools (`xcode-select --install`). Siehe [macos/README.md](../../macos/README.md).

```bash
cd macos
chmod +x build_macos.sh install_macos.sh uninstall_macos.sh
./install_macos.sh
```

---

## Steuerung

| Aktion | Ergebnis |
| :--- | :--- |
| **Linksklick** auf Metriken | **PiggyBar Studio** öffnen / schließen |
| **Linksklick** auf Haustier | Streicheln (Herz-Animation + lokaler Spruch) |
| **Rechtsklick** auf Lautstärke / Akku / Geräte / Netzwerk | **Schnellsteuerung** öffnen (Audio, Mikro, Helligkeit, Maus) |
| **Rechtsklick** auf Metriken / Haustier | Schnellmenü (Stile, Themes, Begleiter, Über Taskleiste, Beenden) |
| **Mittelklick** auf Leiste | Zwischen allen 11 Stilen wechseln |
| **Mausrad** auf Lautstärke | Lautstärke anpassen (`±4%`) |
| **Ziehen** eines Moduls im Studio | Reihenfolge ändern (Klick = Ein/Aus) |

---

## Deinstallation

- **Windows:** **`Uninstall-PiggyBar.cmd`** ausführen (oder `.\Uninstall-PiggyBar.ps1 -RemoveSettings`).
- **macOS:** `./macos/uninstall_macos.sh` ausführen (`--remove-settings` löscht Einstellungen).

## Lizenz

[MIT License](../../LICENSE)

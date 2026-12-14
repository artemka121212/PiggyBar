<div align="center">

# PiggyBar

**Leichtgewichtiger Windows 11 Taskleisten-Systemmonitor, Pixel-Haustier & Taskleisten-Controller**

[English](../../README.md) | [Русский](README.ru.md) | [中文](README.zh.md) | [Беларуская](README.be.md) | [Українська](README.uk.md) | [Polski](README.pl.md) | [Español](README.es.md) | **Deutsch** | [Français](README.fr.md) | [Português](README.pt.md) | [日本語](README.ja.md) | [한국어](README.ko.md)

<br>

<img src="../../assets/hero-overview.png" alt="PiggyBar Übersicht" width="880" />

</div>

---

## Funktionen

- **Native Windows 11 Taskleisten-Integration:** Läuft direkt in `Shell_TrayWnd` inklusive optionalem **Einheitlichem rechten Tray** (Uhr, Tastaturlayout, Netzwerkstatus, ausgeblendete Symbole und Lautstärke per Mausrad).
- **Live-Temperaturen & Hardware-Sensoren:** **CPU / RAM / GPU**-Auslastung, Temperaturen (`°C`), Leistung (`W`), Taktraten (`GHz`/`MHz`), Lüfter (`%`/`RPM`), **VRAM** und freier Speicherplatz — ganz ohne Admin-Rechte über `MAHMSharedMemory` (MSI Afterburner) und direktes `nvml.dll`.
- **11 Diagramm-Stile (inkl. analoger Tachometer):** `Welle`, `LED`, `Balken`, `Zahlen`, `Pixel`, `Bogen`, `Matrix`, `Ring`, `Dual`, `Puls` und **`Tacho (Speedo)`**.
- **8 Farbschemata & 12 animierte Pixel-Begleiter + Neujahrsmodus** (Weihnachtsbaum, fallender Schnee, Weihnachtsmütze).
- **Vollständige Windows 11 Taskleisten-Steuerung:** **Start-Button** (`Links` / `Zentriert`), **Suchleiste** (4 Modi), **Aktive Anwendungen**, **Widgets**, **Automatisch ausblenden**, **Task beenden im Kontextmenü**, Gruppierung, **Drag & Drop für 13 Module**, **Abstand** und **Versatz** — mit automatischem `.reg`-Backup und 1-Klick-Wiederherstellung.
- **12 Sprachen mit authentischen lokalen Sprüchen beim Streicheln.**

<img src="../../assets/pets-gallery.png" alt="12 Pixel-Begleiter" width="880" />
<img src="../../assets/styles-and-themes.png" alt="Farbschemata und Stile" width="880" />
<img src="../../assets/multilingual-memes.png" alt="Lokale Sprüche" width="880" />

---

## Schnellstart & Installation

1. Lade das fertige ZIP aus **[Releases](../../../../releases)** herunter oder baue es ohne SDK direkt aus dem Quellcode:
```powershell
git clone https://github.com/artemka121212/PiggyBar.git
cd PiggyBar
.\Build-PiggyBar.ps1
.\Install-PiggyBar.ps1
```
2. Portabler Start: **`Run-PiggyBar.cmd`**. Saubere Deinstallation inkl. Backup: **`Uninstall-PiggyBar.cmd`**.
3. **Steuerung:** Linksklick — Menü / Tier kraulen, Mittelklick — Stil wechseln, Rechtsklick — Schnellmenü, Mausrad auf Lautstärke — Pegel ändern. CLI: `--studio`, `--taskbar`, `--quit`.

<div align="center">

# PiggyBar

**Lekki monitor systemu dla paska zadań i paska menu, pikselowy zwierzak i szybkie sterowanie dla Windows 11 i macOS**

[English](../../README.md) | [Русский](README.ru.md) | [中文](README.zh.md) | [Беларуская](README.be.md) | [Українська](README.uk.md) | **Polski** | [Español](README.es.md) | [Deutsch](README.de.md) | [Français](README.fr.md) | [Português](README.pt.md) | [日本語](README.ja.md) | [한국어](README.ko.md)

<br>

<img src="../../assets/hero-overview.png" alt="Podgląd PiggyBar" width="880" />

</div>

---

## Funkcje

- **Windows 11 i macOS:** Osadza się w pasku zadań Windows 11, unosi w trybie **Nad paskiem (2. rząd)** lub działa natywnie w **pasku menu macOS**.
- **Szybkie sterowanie:** PPM na głośności, baterii, urządzeniach lub sieci — szybkie wyciszanie dźwięku/mikrofonu oraz suwaki głośności, jasności ekranu i czułości myszy.
- **Telemetria sprzętu na żywo:** CPU, RAM, GPU, temperatury (`°C`), moc, taktowanie, VRAM, wentylator, dyski, sieć, ping, kraj VPN i baterie urządzeń Bluetooth — bez uprawnień administratora (NVIDIA, AMD, czujniki systemu oraz opcjonalnie MSI Afterburner).
- **11 stylów i 8 palet kolorów:** W tym analogowe prędkościomierze (**Speedo**).
- **12 pikselowych zwierzaków + tryb świąteczny:** Z lokalnymi reakcjami w **12 językach**.
- **Konstruktor Drag-and-Drop + zarządzanie paskiem / Dockiem:** Układaj moduły myszką i dostosuj pasek zadań Windows 11 lub macOS Dock z automatyczną kopią zapasową i przywracaniem jednym kliknięciem.
- **Lekki, przenośny i prywatny:** Zero zależności, zero telemetrii, w pełni odwracalny.

---

## Zrzuty ekranu

### Szybkie sterowanie i tryb „Nad paskiem”
<img src="../../assets/quick-controls.png" alt="Szybkie sterowanie" width="880" />

### 12 pikselowych towarzyszy
<img src="../../assets/pets-gallery.png" alt="Zwierzaki" width="880" />

### 8 palet i 11 stylów wykresów
<img src="../../assets/styles-and-themes.png" alt="Motywy i style" width="880" />

### 12 języków z lokalnymi memami
<img src="../../assets/multilingual-memes.png" alt="Języki i memy" width="880" />

---

## Instalacja

### Windows 11

**Gotowe wydanie:**
1. Pobierz `PiggyBar-win64-v1.1.0.zip` z **[Releases](https://github.com/artemka121212/PiggyBar/releases)** i rozpakuj.
2. Uruchom **`Run-PiggyBar.cmd`** (przenośnie) lub **`Install-PiggyBar.cmd`** (z autostartem i kopią zapasową).

**Budowanie ze źródeł (bez SDK):**
```powershell
git clone https://github.com/artemka121212/PiggyBar.git
cd PiggyBar
.\Build-PiggyBar.ps1
.\Install-PiggyBar.ps1
```

### macOS

Natywna aplikacja Swift / AppKit dla macOS 12+ (Apple Silicon i Intel). Wymaga Xcode Command Line Tools (`xcode-select --install`). Zobacz [macos/README.md](../../macos/README.md).

```bash
cd macos
chmod +x build_macos.sh install_macos.sh uninstall_macos.sh
./install_macos.sh
```

---

## Sterowanie

| Akcja | Efekt |
| :--- | :--- |
| **LPM** na wykresach | Otwórz / zamknij **PiggyBar Studio** |
| **LPM** na zwierzaku | Pogłaszcz zwierzaka (serduszka + lokalny tekst) |
| **PPM** na głośności / baterii / urządzeniach / sieci | Otwórz **Szybkie sterowanie** (dźwięk, mikrofon, jasność, mysz) |
| **PPM** na wykresach / zwierzaku | Menu (style, motywy, zwierzaki, „Nad paskiem”, wyjście) |
| **ŚPM** na pasku | Przełącz styl wykresów |
| **Rolka myszy** na głośności | Płynna regulacja głośności (`±4%`) |
| **Przeciągnij** moduł w Studio | Zmień kolejność modułów (klik = wł./wył.) |

---

## Odinstalowanie

- **Windows:** Uruchom **`Uninstall-PiggyBar.cmd`** (lub `.\Uninstall-PiggyBar.ps1 -RemoveSettings`).
- **macOS:** Uruchom `./macos/uninstall_macos.sh` (`--remove-settings` czyści ustawienia).

## Licencja

[MIT License](../../LICENSE)

<div align="center">

# PiggyBar

**Lekki monitor systemu na pasek zadań Windows 11, pikselowy pupil i kontroler paska zadań**

[English](../../README.md) | [Русский](README.ru.md) | [中文](README.zh.md) | [Беларуская](README.be.md) | [Українська](README.uk.md) | **Polski** | [Español](README.es.md) | [Deutsch](README.de.md) | [Français](README.fr.md) | [Português](README.pt.md) | [日本語](README.ja.md) | [한국어](README.ko.md)

<br>

<img src="../../assets/hero-overview.png" alt="Podgląd PiggyBar" width="880" />

</div>

---

## Najważniejsze funkcje

- **Natywna integracja z paskiem Windows 11:** Działa bezpośrednio w `Shell_TrayWnd` z opcjonalnym **Zintegrowanym zasobnikiem** (zegar, język klawiatury, sieć, ukryte ikony i regulacja głośności kółkiem myszy).
- **Temperatury i czujniki na żywo:** Obciążenie **CPU / RAM / GPU**, temperatury (`°C`), pobór mocy (`W`), taktowanie (`GHz`/`MHz`), wentylator (`%`/`RPM`), **VRAM** i wolne miejsce na dyskach — bez uprawnień administratora przez `MAHMSharedMemory` (MSI Afterburner) i bezpośrednie `nvml.dll`.
- **11 stylów wykresów (w tym analogowe prędkościomierze):** `Fala`, `LED`, `Paski`, `Liczby`, `Piksel`, `Łuk`, `Widmo`, `Pierścień`, `Duet`, `Puls` oraz **`Licznik (Speedo)`**.
- **8 motywów kolorystycznych i 12 pikselowych zwierzaków + tryb świąteczny** (choinka, padający śnieg, czapka Mikołaja).
- **Pełna kontrola paska zadań Windows 11:** Pozycja przycisku **Start** (`Lewo` / `Środek`), styl **Wyszukiwania**, przełączniki **Widok zadań**, **Widżety**, **Auto-ukrywanie**, **Zakończ zadanie w PPM**, grupowanie okien, układanie **13 modułów metodą Drag & Drop**, **Odstęp** i **Przesunięcie** — z automatyczną kopią `.reg` i przywracaniem 1 kliknięciem.
- **12 języków z lokalnymi tekstami i żartami podczas głaskania!**

<img src="../../assets/pets-gallery.png" alt="12 zwierzaków" width="880" />
<img src="../../assets/styles-and-themes.png" alt="Style i motywy" width="880" />
<img src="../../assets/multilingual-memes.png" alt="Lokalne memy" width="880" />

---

## Instalacja i uruchomienie

1. Pobierz gotowy pakiet ZIP z **[Releases](../../../../releases)** albo skompiluj ze źródeł bez instalacji SDK:
```powershell
git clone https://github.com/artemka121212/PiggyBar.git
cd PiggyBar
.\Build-PiggyBar.ps1
.\Install-PiggyBar.ps1
```
2. Tryb przenośny: **`Run-PiggyBar.cmd`**. Pełna deinstalacja z kopią rejestru: **`Uninstall-PiggyBar.cmd`**.
3. **Obsługa:** LPM — menu / głaskanie zwierzaka, ŚPM — przełącz styl, PPM — menu podręczne, rolka myszy na głośności — zmiana dźwięku. Flagi CLI: `--studio`, `--taskbar`, `--quit`.

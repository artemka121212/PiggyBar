<div align="center">

# PiggyBar

**Лёгкі сістэмны манітор для панэлі задач і радка меню, піксельны гадаванец і хуткае кіраванне для Windows 11 і macOS**

[English](../../README.md) | [Русский](README.ru.md) | [中文](README.zh.md) | **Беларуская** | [Українська](README.uk.md) | [Polski](README.pl.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [Français](README.fr.md) | [Português](README.pt.md) | [日本語](README.ja.md) | [한국어](README.ko.md)

<br>

<img src="../../assets/hero-overview.png" alt="Агляд PiggyBar" width="880" />

</div>

---

## Магчымасці

- **Windows 11 і macOS:** Убудоўваецца ў панэль задач Windows 11, працуе ў рэжыме **Над панэллю (2-і рад)** або натыўна ў **радку меню macOS**.
- **Хуткае кіраванне:** ПКМ па гуку, батарэі, прыладах або сетцы — хуткае выключэнне гуку/мікрафона і паўзункі гучнасці, яркасці экрана і хуткасці мышы.
- **Маніторынг жалеза ў рэальным часе:** CPU, RAM, GPU, тэмпературы (`°C`), магутнасць, частоты, VRAM, вентылятар, дыскі, сетка, пінг, краіна VPN і зарад Bluetooth-перыферыі — без правоў адміністратара (NVIDIA, AMD, сістэмныя датчыкі і апцыянальна MSI Afterburner).
- **11 стыляў і 8 палітраў:** Уключаючы аналагавыя спідометры (**Speedo**).
- **12 піксельных гадаванцаў + Навагодні рэжым:** З лакальнымі мэм-рэакцыямі на **12 мовах**.
- **Канструктар Drag-and-Drop + кіраванне панэллю / Dock:** Перацягвайце модулі і кіруйце панэллю задач Windows 11 або macOS Dock з аўтаматычным бэкапам і аднаўленнем у 1 клік.
- **Без залежнасцяў і тэлеметрыі:** Партатыўны, лёгкі і цалкам зварачальны.

---

## Скрыншоты

### Хуткае кіраванне і рэжым «Над панэллю»
<img src="../../assets/quick-controls.png" alt="Хуткае кіраванне" width="880" />

### 12 піксельных гадаванцаў
<img src="../../assets/pets-gallery.png" alt="Гадаванцы" width="880" />

### 8 палітраў і 11 стыляў
<img src="../../assets/styles-and-themes.png" alt="Тэмы і стылі" width="880" />

### 12 моў з лакальнымі рэакцыямі
<img src="../../assets/multilingual-memes.png" alt="Мовы і мемы" width="880" />

---

## Усталяванне

### Windows 11

**Гатовы рэліз:**
1. Спампуйце `PiggyBar-win64-v1.1.0.zip` з **[Releases](https://github.com/artemka121212/PiggyBar/releases)** і распакуйце.
2. Запусціце **`Run-PiggyBar.cmd`** (партатыўна) або **`Install-PiggyBar.cmd`** (з аўтазапускам і бэкапам).

**Зборка з зыходнікаў (SDK не патрэбен):**
```powershell
git clone https://github.com/artemka121212/PiggyBar.git
cd PiggyBar
.\Build-PiggyBar.ps1
.\Install-PiggyBar.ps1
```

### macOS

Натыўная праграма Swift / AppKit для macOS 12+ (Apple Silicon і Intel). Патрэбны Xcode Command Line Tools (`xcode-select --install`). Падрабязней: [macos/README.md](../../macos/README.md).

```bash
cd macos
chmod +x build_macos.sh install_macos.sh uninstall_macos.sh
./install_macos.sh
```

---

## Кіраванне

| Дзеянне | Вынік |
| :--- | :--- |
| **ЛКМ** па графіках | Адкрыць / закрыць **PiggyBar Studio** |
| **ЛКМ** па гадаванцу | Пагладзіць гадаванца (сэрцайкі + лакальны жарт) |
| **ПКМ** па гуку / батарэі / прыладах / сетцы | Адкрыць **Хуткае кіраванне** (гук, мікрафон, яркасць, мыш) |
| **ПКМ** па графіках / гадаванцу | Меню (стылі, тэмы, гадаванцы, «Над панэллю», выхад) |
| **СКМ** па паласе | Пераключыць стыль графікаў |
| **Кола мышы** на гучнасці | Плаўна змяняць гучнасць (`±4%`) |
| **Перацягнуць** модуль у Studio | Змяніць парадак модуляў (клік — укл/выкл) |

---

## Выдаленне

- **Windows:** Запусціце **`Uninstall-PiggyBar.cmd`** (або `.\Uninstall-PiggyBar.ps1 -RemoveSettings`).
- **macOS:** Запусціце `./macos/uninstall_macos.sh` (`--remove-settings` для скіду налад).

## Ліцэнзія

[MIT License](../../LICENSE)

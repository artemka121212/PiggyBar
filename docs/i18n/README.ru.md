<div align="center">

# PiggyBar

**Лёгкий системный монитор для панели задач и строки меню, пиксельный питомец и быстрое управление для Windows 11 и macOS**

[English](../../README.md) | **Русский** | [中文](README.zh.md) | [Беларуская](README.be.md) | [Українська](README.uk.md) | [Polski](README.pl.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [Français](README.fr.md) | [Português](README.pt.md) | [日本語](README.ja.md) | [한국어](README.ko.md)

<br>

<img src="../../assets/hero-overview.png" alt="Обзор PiggyBar" width="880" />

</div>

---

## Возможности

- **Windows 11 и macOS:** Встраивается в панель задач Windows 11, парит в режиме **Над панелью (2-й ряд)** или работает нативно в **строке меню macOS**.
- **Быстрое управление:** ПКМ по звуку, батарее, устройствам или сети — мгновенное выключение звука/микрофона и слайдеры громкости, яркости экрана и скорости мыши.
- **Живой мониторинг железа:** Приоритет встроенным датчикам ПК — CPU, RAM, GPU, температуры (`°C`), ватты, частоты, VRAM, вентилятор, диски, сеть, пинг, страна VPN и заряд Bluetooth-периферии (нативные температуры Apple Silicon и Intel Mac, NVIDIA NVML, AMD ADL2, живой Windows ACPI; опционально — MSI Afterburner, HWiNFO64, Core Temp, AIDA64 или LibreHardwareMonitor).
- **Проверка обновлений:** Автоматически проверяет GitHub Releases с удобным окном обновления (обновить в 1 клик с бэкапом, открыть страницу релиза или пропустить версию) и ручной проверкой в меню.
- **11 стилей и 8 цветовых палитр:** Включая аналоговые спидометры (**Speedo**).
- **12 пиксельных питомцев + Новогодний режим:** Свинки, котики, собачки, лиса, зайка и утёнок с локальными мем-реакциями на **12 языках**.
- **Конструктор Drag-and-Drop + управление панелью / Dock:** Перетаскивайте модули, настраивайте отступы и управляйте панелью задач Windows 11 или macOS Dock с автоматическим бэкапом и откатом в 1 клик.
- **Без зависимостей и телеметрии:** Портативный, лёгкий и полностью обратимый.

---

## Скриншоты

### Быстрое управление и режим «Над панелью»
<img src="../../assets/quick-controls.png" alt="Быстрое управление и 2-й ряд" width="880" />

### 12 пиксельных питомцев
<img src="../../assets/pets-gallery.png" alt="Питомцы" width="880" />

### 8 палитр и 11 стилей графиков
<img src="../../assets/styles-and-themes.png" alt="Темы и стили" width="880" />

### 12 языков с локальными мемами
<img src="../../assets/multilingual-memes.png" alt="Языки и мемы" width="880" />

---

## Установка

### Windows 11

**Готовый релиз:**
1. Скачайте `PiggyBar-win64-v1.2.0.zip` из **[Releases](https://github.com/artemka121212/PiggyBar/releases)** и распакуйте.
2. Запустите **`Run-PiggyBar.cmd`** (портативно) или **`Install-PiggyBar.cmd`** (с автозапуском и бэкапом).

**Сборка из исходников (SDK не нужен):**
```powershell
git clone https://github.com/artemka121212/PiggyBar.git
cd PiggyBar
.\Build-PiggyBar.ps1
.\Install-PiggyBar.ps1
```

### macOS

Нативное приложение Swift / AppKit для macOS 12+ (Apple Silicon и Intel). Нужны Xcode Command Line Tools (`xcode-select --install`). Подробнее: [macos/README.md](../../macos/README.md).

```bash
cd macos
chmod +x build_macos.sh install_macos.sh uninstall_macos.sh
./install_macos.sh
```

---

## Управление

| Действие | Результат |
| :--- | :--- |
| **ЛКМ** по графикам | Открыть / закрыть **PiggyBar Studio** |
| **ЛКМ** по питомцу | Погладить питомца (сердечки + локальный мем) |
| **ПКМ** по звуку / батарее / устройствам / сети | Открыть **Быстрое управление** (звук, микрофон, яркость, мышь) |
| **ПКМ** по графикам / питомцу | Меню (стили, темы, питомцы, «Над панелью», выход) |
| **СКМ** по полосе | Переключить стиль графиков (11 вариантов) |
| **Колесо мыши** на громкости | Плавно менять громкость (`±4%`) |
| **Перетащить** модуль в Studio | Изменить порядок модулей (клик — вкл/выкл) |

---

## Удаление

- **Windows:** Запустите **`Uninstall-PiggyBar.cmd`** (или `.\Uninstall-PiggyBar.ps1 -RemoveSettings`).
- **macOS:** Запустите `./macos/uninstall_macos.sh` (добавьте `--remove-settings` для сброса настроек).

## Лицензия

[MIT License](../../LICENSE)

<div align="center">

# PiggyBar

**Легкий системний монітор для панелі завдань і рядка меню, піксельний улюбленець та швидке керування для Windows 11 і macOS**

[English](../../README.md) | [Русский](README.ru.md) | [中文](README.zh.md) | [Беларуская](README.be.md) | **Українська** | [Polski](README.pl.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [Français](README.fr.md) | [Português](README.pt.md) | [日本語](README.ja.md) | [한국어](README.ko.md)

<br>

<img src="../../assets/hero-overview.png" alt="Огляд PiggyBar" width="880" />

</div>

---

## Можливості

- **Windows 11 і macOS:** Вбудовується в панель завдань Windows 11, працює в режимі **Над панеллю (2-й ряд)** або нативно в **рядку меню macOS**.
- **Швидке керування:** ПКМ по звуку, батареї, пристроях або мережі — миттєве вимкнення звуку/мікрофона та повзунки гучності, яскравості екрана й швидкості миші.
- **Живий моніторинг заліза:** CPU, RAM, GPU, температури (`°C`), потужність, частоти, VRAM, вентилятор, диски, мережа, пінг, країна VPN та заряд Bluetooth-периферії — без прав адміністратора (NVIDIA, AMD, системні датчики та опціонально MSI Afterburner).
- **11 стилів і 8 палітр:** Включно з аналоговими спідометрами (**Speedo**).
- **12 піксельних улюбленців + Святковий режим:** З локальними мем-реакціями **12 мовами**.
- **Конструктор Drag-and-Drop + керування панеллю / Dock:** Перетягуйте модулі та керуйте панеллю завдань Windows 11 або macOS Dock з автоматичним бекапом і відновленням в 1 клік.
- **Без залежностей і телеметрії:** Портативний, легкий і повністю зворотний.

---

## Скріншоти

### Швидке керування та режим «Над панеллю»
<img src="../../assets/quick-controls.png" alt="Швидке керування" width="880" />

### 12 піксельних улюбленців
<img src="../../assets/pets-gallery.png" alt="Улюбленці" width="880" />

### 8 палітр і 11 стилів графіків
<img src="../../assets/styles-and-themes.png" alt="Теми та стилі" width="880" />

### 12 мов із локальними мемами
<img src="../../assets/multilingual-memes.png" alt="Мови та меми" width="880" />

---

## Встановлення

### Windows 11

**Готовий реліз:**
1. Завантажте `PiggyBar-win64-v1.2.0.zip` з **[Releases](https://github.com/artemka121212/PiggyBar/releases)** і розпакуйте.
2. Запустіть **`Run-PiggyBar.cmd`** (портативно) або **`Install-PiggyBar.cmd`** (з автозапуском і бекапом).

**Збірка з вихідного коду (SDK не потрібен):**
```powershell
git clone https://github.com/artemka121212/PiggyBar.git
cd PiggyBar
.\Build-PiggyBar.ps1
.\Install-PiggyBar.ps1
```

### macOS

Нативний застосунок Swift / AppKit для macOS 12+ (Apple Silicon та Intel). Потрібні Xcode Command Line Tools (`xcode-select --install`). Детальніше: [macos/README.md](../../macos/README.md).

```bash
cd macos
chmod +x build_macos.sh install_macos.sh uninstall_macos.sh
./install_macos.sh
```

---

## Керування

| Дія | Результат |
| :--- | :--- |
| **ЛКМ** по графіках | Відкрити / закрити **PiggyBar Studio** |
| **ЛКМ** по улюбленцю | Погладити улюбленця (сердечка + локальний мем) |
| **ПКМ** по звуку / батареї / пристроях / мережі | Відкрити **Швидке керування** (звук, мікрофон, яскравість, миша) |
| **ПКМ** по графіках / улюбленцю | Меню (стилі, теми, улюбленці, «Над панеллю», вихід) |
| **СКМ** по панелі | Перемкнути стиль графіків |
| **Колесо миші** на гучності | Плавно змінювати гучність (`±4%`) |
| **Перетягнути** модуль у Studio | Змінити порядок модулів (клік — увімк/вимк) |

---

## Видалення

- **Windows:** Запустіть **`Uninstall-PiggyBar.cmd`** (або `.\Uninstall-PiggyBar.ps1 -RemoveSettings`).
- **macOS:** Запустіть `./macos/uninstall_macos.sh` (`--remove-settings` для очищення налаштувань).

## Ліцензія

[MIT License](../../LICENSE)

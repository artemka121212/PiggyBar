<div align="center">

# PiggyBar

**Moniteur système léger pour la barre des tâches et la barre de menus, compagnon pixel art et contrôles rapides pour Windows 11 & macOS**

[English](../../README.md) | [Русский](README.ru.md) | [中文](README.zh.md) | [Беларуская](README.be.md) | [Українська](README.uk.md) | [Polski](README.pl.md) | [Español](README.es.md) | [Deutsch](README.de.md) | **Français** | [Português](README.pt.md) | [日本語](README.ja.md) | [한국어](README.ko.md)

<br>

<img src="../../assets/hero-overview.png" alt="Aperçu de PiggyBar" width="880" />

</div>

---

## Fonctionnalités

- **Windows 11 & macOS :** S'intègre dans la barre des tâches Windows 11, flotte en mode **Au-dessus de la barre (2e ligne)** ou fonctionne nativement dans la **barre de menus macOS**.
- **Contrôles rapides :** Clic droit sur Volume, Batterie, Périphériques ou Réseau pour couper l'audio/micro et régler le volume, la luminosité et la vitesse de la souris.
- **Télémétrie matérielle en direct :** CPU, RAM, GPU, températures (`°C`), puissance, fréquences, VRAM, ventilateur, disques, réseau, ping, pays VPN et batteries Bluetooth — sans droits administrateur (NVIDIA, AMD, capteurs OS et MSI Afterburner en option).
- **11 styles & 8 palettes :** Dont des compteurs analogiques (**Speedo**).
- **12 compagnons pixel art + mode festif :** Avec des réactions et mèmes locaux en **12 langues**.
- **Constructeur glisser-déposer + gestion Barre / Dock :** Réorganisez les modules et personnalisez la barre Windows 11 ou le Dock macOS avec sauvegarde automatique et restauration en 1 clic.
- **Léger, portable et privé :** Aucune dépendance externe, aucune télémétrie, 100 % réversible.

---

## Captures d'écran

### Contrôles rapides et mode flottant
<img src="../../assets/quick-controls.png" alt="Contrôles rapides" width="880" />

### 12 compagnons pixel art
<img src="../../assets/pets-gallery.png" alt="Compagnons" width="880" />

### 8 palettes & 11 styles de graphiques
<img src="../../assets/styles-and-themes.png" alt="Thèmes et styles" width="880" />

### 12 langues avec réactions locales
<img src="../../assets/multilingual-memes.png" alt="Langues" width="880" />

---

## Installation

### Windows 11

**Version précompilée :**
1. Téléchargez `PiggyBar-win64-v1.1.0.zip` depuis **[Releases](https://github.com/artemka121212/PiggyBar/releases)** et extrayez-le.
2. Lancez **`Run-PiggyBar.cmd`** (portable) ou **`Install-PiggyBar.cmd`** (démarrage auto + sauvegarde).

**Compiler depuis les sources (sans SDK) :**
```powershell
git clone https://github.com/artemka121212/PiggyBar.git
cd PiggyBar
.\Build-PiggyBar.ps1
.\Install-PiggyBar.ps1
```

### macOS

App native Swift / AppKit pour macOS 12+ (Apple Silicon & Intel). Nécessite Xcode Command Line Tools (`xcode-select --install`). Voir [macos/README.md](../../macos/README.md).

```bash
cd macos
chmod +x build_macos.sh install_macos.sh uninstall_macos.sh
./install_macos.sh
```

---

## Commandes

| Action | Effet |
| :--- | :--- |
| **Clic gauche** sur les métriques | Ouvrir / fermer **PiggyBar Studio** |
| **Clic gauche** sur le compagnon | Caresser (cœurs + réplique locale) |
| **Clic droit** sur Volume / Batterie / Périphériques / Réseau | Ouvrir les **Contrôles rapides** (audio, micro, luminosité, souris) |
| **Clic droit** sur métriques / compagnon | Menu rapide (styles, thèmes, compagnons, flottant, quitter) |
| **Clic milieu** sur la barre | Changer parmi les 11 styles de graphiques |
| **Molette** sur Volume | Régler le volume (`±4%`) |
| **Glisser** un module dans Studio | Réordonner (clic = activer/désactiver) |

---

## Désinstallation

- **Windows :** Lancez **`Uninstall-PiggyBar.cmd`** (ou `.\Uninstall-PiggyBar.ps1 -RemoveSettings`).
- **macOS :** Lancez `./macos/uninstall_macos.sh` (`--remove-settings` pour effacer les réglages).

## Licence

[MIT License](../../LICENSE)

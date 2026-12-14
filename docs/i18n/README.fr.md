<div align="center">

# PiggyBar

**Moniteur système léger pour la barre des tâches Windows 11, compagnon pixel et contrôleur complet**

[English](../../README.md) | [Русский](README.ru.md) | [中文](README.zh.md) | [Беларуская](README.be.md) | [Українська](README.uk.md) | [Polski](README.pl.md) | [Español](README.es.md) | [Deutsch](README.de.md) | **Français** | [Português](README.pt.md) | [日本語](README.ja.md) | [한국어](README.ko.md)

<br>

<img src="../../assets/hero-overview.png" alt="Aperçu de PiggyBar" width="880" />

</div>

---

## Fonctionnalités

- **Intégration native dans la barre des tâches Windows 11 :** S'affiche directement dans `Shell_TrayWnd` avec un mode **Zone droite unifiée** (horloge, langue du clavier, réseau, icônes cachées et volume à la molette).
- **Températures et capteurs en direct :** Charge **CPU / RAM / GPU**, températures (`°C`), puissance (`W`), fréquences (`GHz`/`MHz`), ventilateur (`%`/`RPM`), **VRAM** et espace libre disque — sans droits administrateur via `MAHMSharedMemory` (MSI Afterburner) et `nvml.dll`.
- **11 styles visuels (dont des compteurs analogiques) :** `Onde`, `LED`, `Barres`, `Chiffres`, `Pixel`, `Arc`, `Matrice`, `Anneau`, `Duo`, `Pouls` et **`Compteur (Speedo)`**.
- **8 palettes de couleurs et 12 compagnons pixel animés + mode Nouvel An** (sapin, neige qui tombe, bonnet de Noël).
- **Contrôle complet de la barre Windows 11 :** Bouton **Démarrer** (`Gauche` / `Centré`), style de **Recherche** (4 modes), **Vue des tâches**, **Widgets**, **Masquage automatique**, **Fin de tâche au clic droit**, regroupement des fenêtres, **glisser-déposer de 13 modules**, **Espacement** et **Décalage** — avec sauvegarde `.reg` automatique et restauration en 1 clic.
- **12 langues avec expressions locales amusantes quand vous caressez votre compagnon !**

<img src="../../assets/pets-gallery.png" alt="12 compagnons pixel" width="880" />
<img src="../../assets/styles-and-themes.png" alt="Palettes et styles" width="880" />
<img src="../../assets/multilingual-memes.png" alt="Expressions locales" width="880" />

---

## Démarrage rapide et installation

1. Téléchargez l'archive ZIP précompilée dans **[Releases](../../../../releases)** ou compilez directement sans SDK :
```powershell
git clone https://github.com/artemka121212/PiggyBar.git
cd PiggyBar
.\Build-PiggyBar.ps1
.\Install-PiggyBar.ps1
```
2. Mode portable : **`Run-PiggyBar.cmd`**. Désinstallation propre avec sauvegarde : **`Uninstall-PiggyBar.cmd`**.
3. **Contrôles :** Clic gauche — menu / caresser, clic milieu — changer de style, clic droit — menu rapide, molette sur Volume — régler le son. CLI : `--studio`, `--taskbar`, `--quit`.

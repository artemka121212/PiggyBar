<div align="center">

# PiggyBar

**Monitor ligero de sistema para la barra de tareas y barra de menú, mascota pixel art y controles rápidos para Windows 11 y macOS**

[English](../../README.md) | [Русский](README.ru.md) | [中文](README.zh.md) | [Беларуская](README.be.md) | [Українська](README.uk.md) | [Polski](README.pl.md) | **Español** | [Deutsch](README.de.md) | [Français](README.fr.md) | [Português](README.pt.md) | [日本語](README.ja.md) | [한국어](README.ko.md)

<br>

<img src="../../assets/hero-overview.png" alt="Vista general de PiggyBar" width="880" />

</div>

---

## Características

- **Windows 11 y macOS:** Se integra en la barra de tareas de Windows 11, flota en modo **Sobre la barra (2.ª fila)** o corre de forma nativa en la **barra de menú de macOS**.
- **Controles rápidos:** Clic derecho en Volumen, Batería, Dispositivos o Red para silenciar audio/micrófono y ajustar volumen, brillo y velocidad del ratón.
- **Telemetría de hardware en vivo:** CPU, RAM, GPU, temperaturas (`°C`), potencia, frecuencias, VRAM, ventilador, discos, red, ping, país VPN y batería Bluetooth — sin permisos de administrador (NVIDIA, AMD, sensores del sistema y MSI Afterburner opcional).
- **11 estilos y 8 paletas:** Incluyendo velocímetros analógicos (**Speedo**).
- **12 mascotas pixel art + modo navideño:** Con frases y memes locales en **12 idiomas**.
- **Constructor Drag-and-Drop + control de Barra / Dock:** Reordena módulos y personaliza la barra de tareas de Windows 11 o el Dock de macOS con copia de seguridad automática y restauración en 1 clic.
- **Ligero, portátil y privado:** Sin dependencias externas, sin telemetría, totalmente reversible.

---

## Capturas

### Controles rápidos y modo flotante
<img src="../../assets/quick-controls.png" alt="Controles rápidos" width="880" />

### 12 compañeros pixel art
<img src="../../assets/pets-gallery.png" alt="Mascotas" width="880" />

### 8 paletas y 11 estilos de gráficos
<img src="../../assets/styles-and-themes.png" alt="Temas y estilos" width="880" />

### 12 idiomas con reacciones locales
<img src="../../assets/multilingual-memes.png" alt="Idiomas y memes" width="880" />

---

## Instalación

### Windows 11

**Versión compilada:**
1. Descarga `PiggyBar-win64-v1.1.0.zip` desde **[Releases](https://github.com/artemka121212/PiggyBar/releases)** y extráelo.
2. Ejecuta **`Run-PiggyBar.cmd`** (portátil) o **`Install-PiggyBar.cmd`** (con inicio automático y respaldo).

**Compilar desde el código fuente (sin SDK):**
```powershell
git clone https://github.com/artemka121212/PiggyBar.git
cd PiggyBar
.\Build-PiggyBar.ps1
.\Install-PiggyBar.ps1
```

### macOS

App nativa en Swift / AppKit para macOS 12+ (Apple Silicon e Intel). Requiere Xcode Command Line Tools (`xcode-select --install`). Ver [macos/README.md](../../macos/README.md).

```bash
cd macos
chmod +x build_macos.sh install_macos.sh uninstall_macos.sh
./install_macos.sh
```

---

## Controles

| Acción | Resultado |
| :--- | :--- |
| **Clic izquierdo** en métricas | Abrir / cerrar **PiggyBar Studio** |
| **Clic izquierdo** en la mascota | Acariciar mascota (corazones + frase local) |
| **Clic derecho** en Volumen / Batería / Dispositivos / Red | Abrir **Controles rápidos** (audio, mic, brillo, ratón) |
| **Clic derecho** en métricas / mascota | Menú rápido (estilos, temas, mascotas, flotante, salir) |
| **Clic central** en la barra | Cambiar entre los 11 estilos de gráficos |
| **Rueda** sobre Volumen | Ajustar volumen (`±4%`) |
| **Arrastrar** módulo en Studio | Reordenar módulos (clic para activar/desactivar) |

---

## Desinstalación

- **Windows:** Ejecuta **`Uninstall-PiggyBar.cmd`** (o `.\Uninstall-PiggyBar.ps1 -RemoveSettings`).
- **macOS:** Ejecuta `./macos/uninstall_macos.sh` (`--remove-settings` para borrar ajustes).

## Licencia

[MIT License](../../LICENSE)

<div align="center">

# PiggyBar

**Monitor ligero de sistema para la barra de tareas de Windows 11, mascota píxel y controlador completo de barra**

[English](../../README.md) | [Русский](README.ru.md) | [中文](README.zh.md) | [Беларуская](README.be.md) | [Українська](README.uk.md) | [Polski](README.pl.md) | **Español** | [Deutsch](README.de.md) | [Français](README.fr.md) | [Português](README.pt.md) | [日本語](README.ja.md) | [한국어](README.ko.md)

<br>

<img src="../../assets/hero-overview.png" alt="Vista general de PiggyBar" width="880" />

</div>

---

## Características principales

- **Integración nativa en la barra de Windows 11:** Se incrusta directamente en `Shell_TrayWnd` con modo opcional de **Bandeja unificada** (reloj, idioma de teclado, red, iconos ocultos y control de volumen con la rueda del ratón).
- **Temperaturas y sensores en vivo:** Carga de **CPU / RAM / GPU**, temperaturas (`°C`), potencia (`W`), frecuencias (`GHz`/`MHz`), ventilador (`%`/`RPM`), **VRAM** y espacio libre en disco — sin permisos de administrador mediante `MAHMSharedMemory` (MSI Afterburner) y `nvml.dll`.
- **11 estilos visuales (incluyendo velocímetros analógicos):** `Onda`, `LED`, `Barras`, `Cifras`, `Píxel`, `Arco`, `Matriz`, `Anillo`, `Dual`, `Pulso` y **`Velocímetro (Speedo)`**.
- **8 paletas de color y 12 mascotas animadas en pixel-art + modo Año Nuevo** (árbol de Navidad, nieve y gorro navideño).
- **Control total de la barra de tareas de Windows 11:** Alineación del botón **Inicio** (`Izquierda` / `Centro`), estilo de **Búsqueda**, interruptores de **Vista de tareas**, **Widgets**, **Ocultar automáticamente**, **Finalizar tarea en clic derecho**, agrupación de ventanas, **arrastrar y soltar 13 módulos**, **Espaciado** y **Desplazamiento** — con copia de seguridad `.reg` automática y restauración en 1 clic.
- **12 idiomas con reacciones locales y humor propio al acariciar a tu mascota.**

<img src="../../assets/pets-gallery.png" alt="12 mascotas píxel" width="880" />
<img src="../../assets/styles-and-themes.png" alt="Temas y estilos" width="880" />
<img src="../../assets/multilingual-memes.png" alt="Frases locales" width="880" />

---

## Inicio rápido e instalación

1. Descarga el ZIP compilado desde **[Releases](../../../../releases)** o compila desde el código fuente sin instalar Visual Studio ni .NET SDK:
```powershell
git clone https://github.com/artemka121212/PiggyBar.git
cd PiggyBar
.\Build-PiggyBar.ps1
.\Install-PiggyBar.ps1
```
2. Ejecución portátil: **`Run-PiggyBar.cmd`**. Desinstalación limpia con copia de seguridad: **`Uninstall-PiggyBar.cmd`**.
3. **Controles:** Clic izquierdo — menú / acariciar mascota, clic central — cambiar estilo, clic derecho — menú rápido, rueda en Volumen — subir/bajar sonido. CLI: `--studio`, `--taskbar`, `--quit`.

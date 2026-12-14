<div align="center">

# PiggyBar

**Monitor leve de sistema na barra de tarefas do Windows 11, mascote pixel e controlador completo**

[English](../../README.md) | [Русский](README.ru.md) | [中文](README.zh.md) | [Беларуская](README.be.md) | [Українська](README.uk.md) | [Polski](README.pl.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [Français](README.fr.md) | **Português** | [日本語](README.ja.md) | [한국어](README.ko.md)

<br>

<img src="../../assets/hero-overview.png" alt="Visão geral do PiggyBar" width="880" />

</div>

---

## Recursos

- **Integração nativa à barra do Windows 11:** Roda diretamente dentro de `Shell_TrayWnd` com modo opcional de **Bandeja unificada** (relógio, idioma do teclado, rede, ícones ocultos e volume no scroll).
- **Temperaturas e sensores ao vivo:** Uso de **CPU / RAM / GPU**, temperaturas (`°C`), consumo (`W`), clocks (`GHz`/`MHz`), ventoinha (`%`/`RPM`), **VRAM** e espaço livre em disco — sem permissão de administrador via `MAHMSharedMemory` (MSI Afterburner) e `nvml.dll`.
- **11 estilos de gráficos (incluindo velocímetros analógicos):** `Onda`, `LED`, `Barras`, `Números`, `Pixel`, `Arco`, `Matriz`, `Anel`, `Dual`, `Pulso` e **`Velocímetro (Speedo)`**.
- **8 paletas de cores e 12 mascotes em pixel-art + modo Ano Novo** (árvore de Natal, neve e gorro natalino).
- **Controle completo da barra do Windows 11:** Posição do botão **Iniciar** (`Esquerda` / `Centro`), estilo da **Pesquisa**, botões **Visão de Tarefas**, **Widgets**, **Ocultar automaticamente**, **Finalizar tarefa no menu**, agrupamento de janelas, **arrastar e soltar 13 módulos**, **Espaçamento** e **Deslocamento** — com backup `.reg` automático e restauração em 1 clique.
- **12 idiomas com falas locais e memes divertidos ao fazer carinho!**

<img src="../../assets/pets-gallery.png" alt="12 mascotes pixel" width="880" />
<img src="../../assets/styles-and-themes.png" alt="Temas e estilos" width="880" />
<img src="../../assets/multilingual-memes.png" alt="Falas locais" width="880" />

---

## Instalação e uso

1. Baixe o ZIP pronto em **[Releases](../../../../releases)** ou compile a partir do código-fonte sem precisar de Visual Studio ou SDK:
```powershell
git clone https://github.com/artemka121212/PiggyBar.git
cd PiggyBar
.\Build-PiggyBar.ps1
.\Install-PiggyBar.ps1
```
2. Uso portátil: **`Run-PiggyBar.cmd`**. Desinstalação segura com backup: **`Uninstall-PiggyBar.cmd`**.
3. **Controles:** Clique esquerdo — menu / fazer carinho, botão do meio — alternar estilo, clique direito — menu rápido, scroll no Volume — ajustar som. CLI: `--studio`, `--taskbar`, `--quit`.

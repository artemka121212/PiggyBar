<div align="center">

# PiggyBar

**Monitor leve de sistema para barra de tarefas e barra de menu, mascote pixel art e controles rápidos para Windows 11 e macOS**

[English](../../README.md) | [Русский](README.ru.md) | [中文](README.zh.md) | [Беларуская](README.be.md) | [Українська](README.uk.md) | [Polski](README.pl.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [Français](README.fr.md) | **Português** | [日本語](README.ja.md) | [한국어](README.ko.md)

<br>

<img src="../../assets/hero-overview.png" alt="Visão geral do PiggyBar" width="880" />

</div>

---

## Recursos

- **Windows 11 e macOS:** Integra-se à barra de tarefas do Windows 11, flutua no modo **Acima da Barra (2.ª linha)** ou roda nativamente na **barra de menu do macOS**.
- **Controles rápidos:** Clique direito em Volume, Bateria, Dispositivos ou Rede para silenciar áudio/microfone e ajustar volume, brilho e velocidade do mouse.
- **Telemetria de hardware ao vivo:** CPU, RAM, GPU, temperaturas (`°C`), potência, clocks, VRAM, ventoinha, discos, rede, ping, país VPN e baterias Bluetooth — sem administrador (NVIDIA, AMD, sensores do sistema e MSI Afterburner opcional).
- **11 estilos e 8 paletas:** Incluindo velocímetros analógicos (**Speedo**).
- **12 mascotes pixel art + modo natalino:** Com reações e memes locais em **12 idiomas**.
- **Construtor Drag-and-Drop + controle de Barra / Dock:** Reordene módulos e personalize a barra do Windows 11 ou o Dock do macOS com backup automático e restauração em 1 clique.
- **Leve, portátil e privado:** Sem dependências externas, sem telemetria, 100% reversível.

---

## Capturas de tela

### Controles rápidos e modo flutuante
<img src="../../assets/quick-controls.png" alt="Controles rápidos" width="880" />

### 12 companheiros pixel art
<img src="../../assets/pets-gallery.png" alt="Mascotes" width="880" />

### 8 paletas e 11 estilos de gráficos
<img src="../../assets/styles-and-themes.png" alt="Temas e estilos" width="880" />

### 12 idiomas com reações locais
<img src="../../assets/multilingual-memes.png" alt="Idiomas" width="880" />

---

## Instalação

### Windows 11

**Versão pronta:**
1. Baixe `PiggyBar-win64-v1.1.0.zip` em **[Releases](https://github.com/artemka121212/PiggyBar/releases)** e extraia.
2. Execute **`Run-PiggyBar.cmd`** (portátil) ou **`Install-PiggyBar.cmd`** (com autostart e backup).

**Compilar do código-fonte (sem SDK):**
```powershell
git clone https://github.com/artemka121212/PiggyBar.git
cd PiggyBar
.\Build-PiggyBar.ps1
.\Install-PiggyBar.ps1
```

### macOS

App nativo em Swift / AppKit para macOS 12+ (Apple Silicon e Intel). Requer Xcode Command Line Tools (`xcode-select --install`). Veja [macos/README.md](../../macos/README.md).

```bash
cd macos
chmod +x build_macos.sh install_macos.sh uninstall_macos.sh
./install_macos.sh
```

---

## Controles

| Ação | Resultado |
| :--- | :--- |
| **Clique esquerdo** nas métricas | Abrir / fechar o **PiggyBar Studio** |
| **Clique esquerdo** no mascote | Fazer carinho (corações + frase local) |
| **Clique direito** em Volume / Bateria / Dispositivos / Rede | Abrir **Controles rápidos** (áudio, mic, brilho, mouse) |
| **Clique direito** em métricas / mascote | Menu rápido (estilos, temas, mascotes, flutuante, sair) |
| **Clique do meio** na barra | Alternar entre os 11 estilos de gráfico |
| **Roda do mouse** no Volume | Ajustar volume (`±4%`) |
| **Arrastar** módulo no Studio | Reordenar módulos (clique = ligar/desligar) |

---

## Desinstalação

- **Windows:** Execute **`Uninstall-PiggyBar.cmd`** (ou `.\Uninstall-PiggyBar.ps1 -RemoveSettings`).
- **macOS:** Execute `./macos/uninstall_macos.sh` (`--remove-settings` limpa as preferências).

## Licença

[MIT License](../../LICENSE)

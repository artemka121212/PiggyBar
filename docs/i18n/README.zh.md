<div align="center">

# PiggyBar

**轻量级任务栏/菜单栏系统监控、像素宠物与快捷控制工具（支持 Windows 11 和 macOS）**

[English](../../README.md) | [Русский](README.ru.md) | **中文** | [Беларуская](README.be.md) | [Українська](README.uk.md) | [Polski](README.pl.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [Français](README.fr.md) | [Português](README.pt.md) | [日本語](README.ja.md) | [한국어](README.ko.md)

<br>

<img src="../../assets/hero-overview.png" alt="PiggyBar 概览" width="880" />

</div>

---

## 主要特性

- **Windows 11 与 macOS：** 无缝嵌入 Windows 11 任务栏、支持 **任务栏上方悬浮（第二排）** 模式，或原生运行于 **macOS 菜单栏**。
- **快捷控制面板：** 右键点击音量、电池、外设或网络即可快速静音/闭麦，并拖动调节音量、屏幕亮度和鼠标速度。
- **实时硬件监控：** 显示 CPU、内存、GPU 负载与温度（`°C`）、功耗、频率、显存、风扇、磁盘空间、网速、延迟、VPN 国家与蓝牙外设电量——无需管理员权限（支持 NVIDIA、AMD、系统传感器及可选 MSI Afterburner）。
- **11 种样式与 8 套配色：** 包含模拟速度表（**Speedo**）。
- **12 只像素宠物 + 节日模式：** 随系统负载变化，支持 **12 种语言** 的本土趣味互动台词。
- **拖拽构建器 + 任务栏 / Dock 管理：** 自由排序或开关模块，调节间距与偏移，并管理 Windows 11 任务栏或 macOS Dock（自动备份，一键还原）。
- **零依赖、便携且注重隐私：** 无需安装 SDK，零遥测，完全可逆。

---

## 截图预览

### 快捷控制与悬浮模式
<img src="../../assets/quick-controls.png" alt="快捷控制与悬浮模式" width="880" />

### 12 只像素宠物
<img src="../../assets/pets-gallery.png" alt="像素宠物" width="880" />

### 8 套配色与 11 种图表样式
<img src="../../assets/styles-and-themes.png" alt="配色与样式" width="880" />

### 12 种语言趣味互动
<img src="../../assets/multilingual-memes.png" alt="多语言互动" width="880" />

---

## 安装指南

### Windows 11

**下载预编译版本：**
1. 从 **[Releases](https://github.com/artemka121212/PiggyBar/releases)** 下载 `PiggyBar-win64-v1.2.0.zip` 并解压。
2. 运行 **`Run-PiggyBar.cmd`**（便携体验）或 **`Install-PiggyBar.cmd`**（注册自启并自动备份）。

**从源码构建（无需 SDK）：**
```powershell
git clone https://github.com/artemka121212/PiggyBar.git
cd PiggyBar
.\Build-PiggyBar.ps1
.\Install-PiggyBar.ps1
```

### macOS

原生 Swift / AppKit 应用，支持 macOS 12+（Apple Silicon 与 Intel），需安装 Xcode Command Line Tools（`xcode-select --install`）。详见 [macos/README.md](../../macos/README.md)。

```bash
cd macos
chmod +x build_macos.sh install_macos.sh uninstall_macos.sh
./install_macos.sh
```

---

## 快捷操作

| 操作 | 效果 |
| :--- | :--- |
| **左键点击** 监控区域 | 打开 / 关闭 **PiggyBar Studio** |
| **左键点击** 宠物 | 抚摸宠物（爱心动画 + 本土趣味台词） |
| **右键点击** 音量 / 电池 / 外设 / 网络 | 打开 **快捷控制**（音量、麦克风、亮度、鼠标速度） |
| **右键点击** 监控区域 / 宠物 | 快捷菜单（样式、主题、宠物、悬浮模式、退出） |
| **中键点击** 工具栏 | 切换全部 11 种图表样式 |
| **滚轮滚动** 音量区域 | 平滑调节音量（`±4%`） |
| **拖拽** Studio 模块按钮 | 实时排序（单击开关显示） |

---

## 卸载

- **Windows：** 运行 **`Uninstall-PiggyBar.cmd`**（或 `.\Uninstall-PiggyBar.ps1 -RemoveSettings`）。
- **macOS：** 运行 `./macos/uninstall_macos.sh`（加 `--remove-settings` 清除设置）。

## 许可证

[MIT License](../../LICENSE)

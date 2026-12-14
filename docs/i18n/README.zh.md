<div align="center">

# PiggyBar

**轻量级 Windows 11 任务栏系统监控、像素宠物伙伴与任务栏控制中心**

[English](../../README.md) | [Русский](README.ru.md) | **中文** | [Беларуская](README.be.md) | [Українська](README.uk.md) | [Polski](README.pl.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [Français](README.fr.md) | [Português](README.pt.md) | [日本語](README.ja.md) | [한국어](README.ko.md)

<br>

<img src="../../assets/hero-overview.png" alt="PiggyBar 概览" width="880" />

</div>

---

## 核心特性

- **原生任务栏融合：** 直接嵌入 Windows 11 任务栏 (`Shell_TrayWnd`)，支持**统一右侧托盘**模式（时钟、输入法、网络状态、隐藏图标与滚轮调音）。
- **实时硬件温度与传感器：** 显示 **CPU / RAM / GPU** 占用、**CPU 与 GPU 温度 (`°C`)**、功耗 (`W`)、频率 (`GHz`/`MHz`)、风扇转速 (`%`/`RPM`)、**显存 VRAM** 与磁盘剩余空间——无需管理员权限，通过 MSI Afterburner 共享内存 (`MAHMSharedMemory`) 与 NVIDIA `nvml.dll` 直接读取。
- **11 种图表样式（含指针速度表）：** `波形`、`LED`、`进度条`、`数字`、`像素`、`弧表`、`矩阵`、`圆环`、`双显`、`脉冲` 与 **`速度表 (Speedo)`**。
- **8 套配色主题：** `经典`、`赛博`、`黑客`、`北欧`、`日落`、`樱花`、`冬雪`、`极简`。
- **12 只像素宠物 + 新年模式：** 小猪、猫咪、柯基、哈士奇、狐狸、白兔、小鸭等 12 只动态像素伙伴，支持圣诞树、飘雪、雪地和圣诞帽。
- **完整的 Windows 11 任务栏控制：** 一键切换**开始菜单位置**（居左/居中）、**搜索栏样式**（隐藏/图标/搜索框/图标+文字）、**任务视图**、**小组件**、**自动隐藏**、**右键结束任务**与窗口合并，修改前自动 `.reg` 备份并支持一键恢复。
- **拖拽排序 13 个模块：** 在面板内直接鼠标拖拽调整模块顺序，短按开关显示，自由调整间距 (`Gap`) 与横向偏移 (`Shift`)。
- **12 种语言与本地化摸头彩蛋：** 每次点击“摸摸”都会触发符合当地文化与热梗的趣味台词。

<img src="../../assets/pets-gallery.png" alt="12 只像素宠物" width="880" />
<img src="../../assets/styles-and-themes.png" alt="主题与样式" width="880" />
<img src="../../assets/multilingual-memes.png" alt="多语言彩蛋" width="880" />

---

## 快速开始

### 方式一：直接下载预编译版本
1. 前往 **[GitHub Releases](../../../../releases)** 下载最新 `PiggyBar-vX.Y.Z-win64.zip`。
2. 解压到任意固定目录（例如 `C:\Tools\PiggyBar`）。
3. 双击 **`Run-PiggyBar.cmd`** 便携运行，或双击 **`Install-PiggyBar.cmd`** 注册开机自启（含自动注册表备份）。

### 方式二：零 SDK 从源码编译
```powershell
git clone https://github.com/artemka121212/PiggyBar.git
cd PiggyBar
.\Build-PiggyBar.ps1
.\Install-PiggyBar.ps1
```
> 使用 Windows 自带的 `.NET Framework 4.x` (`csc.exe`) 编译，无需安装 Visual Studio 或 .NET SDK。

## 交互说明与卸载
- **左键点击组件：** 打开/关闭控制面板；**左键点击宠物：** 摸摸互动；**中键：** 切换图表样式；**右键：** 快捷菜单；**音量处滚轮：** 调节音量。
- **命令行参数：** `--studio`、`--taskbar`、`--quit`。
- **隐私与卸载：** 零数据上报，所有配置保存在 `HKCU\Software\PiggyBar`；运行 **`Uninstall-PiggyBar.cmd`** 即可安全卸载并备份还原。

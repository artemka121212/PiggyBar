<div align="center">

# PiggyBar

**軽量 Windows 11 タスクバーシステムモニター・ドット絵ペット・タスクバー管理ツール**

[English](../../README.md) | [Русский](README.ru.md) | [中文](README.zh.md) | [Беларуская](README.be.md) | [Українська](README.uk.md) | [Polski](README.pl.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [Français](README.fr.md) | [Português](README.pt.md) | **日本語** | [한국어](README.ko.md)

<br>

<img src="../../assets/hero-overview.png" alt="PiggyBar 概要" width="880" />

</div>

---

## 主な機能

- **Windows 11 タスクバーネイティブ統合:** `Shell_TrayWnd` 内に直接描画。**統合ライトトレイ**（時計、入力言語、ネットワーク状態、隠れたアイコン、ホイール音量調整）に対応。
- **リアルタイム温度＆ハードウェアセンサー:** **CPU / RAM / GPU** 使用率、温度 (`°C`)、消費電力 (`W`)、クロック (`GHz`/`MHz`)、ファン回転数 (`%`/`RPM`)、**VRAM**、ディスク空き容量を管理者権限なしで取得（MSI Afterburner 共有メモリ `MAHMSharedMemory` ＋ NVIDIA `nvml.dll`）。
- **11 種類の表示スタイル（アナログ速度計対応）:** `波形`、`LED`、`バー`、`数字`、`ドット`、`アーク`、`行列`、`リング`、`デュアル`、`パルス`、**`速度計 (Speedo)`**。
- **8 カラーテーマ＆12 種類のドット絵ペット＋冬（新年）モード:** ツリー、降る雪、サンタ帽付き。
- **Windows 11 タスクバー完全コントロール:** **スタートボタン配置**（左揃え / 中央揃え）、**検索バー表示**（4 種類）、**タスクビュー**、**ウィジェット**、**自動で隠す**、**右クリックでタスクを終了**、ボタン結合、**13 モジュールのドラッグ＆ドロップ並び替え**、**間隔**＆**シフト調整**——変更前に自動で `.reg` バックアップを作成し、ワンクリックで復元可能。
- **12 言語＆ご当地ネタの「なでる」リアクション！**

<img src="../../assets/pets-gallery.png" alt="12種類のペット" width="880" />
<img src="../../assets/styles-and-themes.png" alt="テーマとスタイル" width="880" />
<img src="../../assets/multilingual-memes.png" alt="多言語リアクション" width="880" />

---

## インストールと使い方

1. **[Releases](../../../../releases)** からビルド済み ZIP をダウンロードするか、SDK なしでソースからビルドします：
```powershell
git clone https://github.com/artemka121212/PiggyBar.git
cd PiggyBar
.\Build-PiggyBar.ps1
.\Install-PiggyBar.ps1
```
2. ポータブル起動: **`Run-PiggyBar.cmd`** ／ バックアップ付きアンインストール: **`Uninstall-PiggyBar.cmd`**。
3. **操作:** 左クリック（メニュー開閉・ペットをなでる）、中クリック（スタイル切替）、右クリック（コンテキストメニュー）、音量上でホイール（音量調整）。CLI: `--studio`, `--taskbar`, `--quit`。

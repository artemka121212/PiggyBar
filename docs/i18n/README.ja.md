<div align="center">

# PiggyBar

**Windows 11 & macOS 向けの軽量タスクバー／メニューバー監視ツール・ドット絵ペット・クイックコントロール**

[English](../../README.md) | [Русский](README.ru.md) | [中文](README.zh.md) | [Беларуская](README.be.md) | [Українська](README.uk.md) | [Polski](README.pl.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [Français](README.fr.md) | [Português](README.pt.md) | **日本語** | [한국어](README.ko.md)

<br>

<img src="../../assets/hero-overview.png" alt="PiggyBar 概要" width="880" />

</div>

---

## 主な機能

- **Windows 11 & macOS 対応：** Windows 11 タスクバーへの統合、**タスクバー上部にフロート（2段目）** モード、および **macOS メニューバー** ネイティブ動作に対応。
- **クイックコントロール：** 音量・バッテリー・デバイス・ネットワークを右クリックして、音量／マイクのミュートや音量・画面輝度・マウス速度をすぐ調整。
- **リアルタイムハードウェア監視：** CPU・RAM・GPU 負荷、温度（`°C`）、消費電力、クロック、VRAM、ファン、空き容量、通信速度、Ping、VPN 国コード、Bluetooth 機器バッテリーを管理者権限なしで取得（NVIDIA、AMD、OS センサー、任意で MSI Afterburner）。
- **11 スタイル & 8 カラーパレット：** アナログスピードメーター（**Speedo**）対応。
- **12 種類のドット絵ペット + ウィンターモード：** **12 言語** のご当地セリフでリアクション。
- **ドラッグ＆ドロップ構成 + タスクバー／Dock 管理：** モジュールの並べ替えや ON/OFF、Windows 11 タスクバー／macOS Dock の設定を自動バックアップ＆ワンクリック復元付きで管理。
- **軽量・ポータブル・プライバシー重視：** 外部依存なし、テレメトリなし、完全復元可能。

---

## スクリーンショット

### クイックコントロール & フロートモード
<img src="../../assets/quick-controls.png" alt="クイックコントロール" width="880" />

### 12 種類のドット絵ペット
<img src="../../assets/pets-gallery.png" alt="ペット一覧" width="880" />

### 8 カラーパレット & 11 スタイル
<img src="../../assets/styles-and-themes.png" alt="テーマとスタイル" width="880" />

### 12 言語のリアクション
<img src="../../assets/multilingual-memes.png" alt="多言語リアクション" width="880" />

---

## インストール

### Windows 11

**リリース版：**
1. **[Releases](https://github.com/artemka121212/PiggyBar/releases)** から `PiggyBar-win64-v1.2.0.zip` をダウンロードして展開。
2. **`Run-PiggyBar.cmd`**（ポータブル起動）または **`Install-PiggyBar.cmd`**（自動起動登録＋バックアップ）を実行。

**ソースからビルド（SDK 不要）：**
```powershell
git clone https://github.com/artemka121212/PiggyBar.git
cd PiggyBar
.\Build-PiggyBar.ps1
.\Install-PiggyBar.ps1
```

### macOS

macOS 12+ 向けネイティブ Swift / AppKit アプリ（Apple Silicon & Intel 対応）。Xcode Command Line Tools（`xcode-select --install`）が必要です。詳細は [macos/README.md](../../macos/README.md) を参照。

```bash
cd macos
chmod +x build_macos.sh install_macos.sh uninstall_macos.sh
./install_macos.sh
```

---

## 操作方法

| 操作 | 動作 |
| :--- | :--- |
| メトリクスを **左クリック** | **PiggyBar Studio** を開く／閉じる |
| ペットを **左クリック** | なでる（ハート演出＋セリフ） |
| 音量／バッテリー／デバイス／ネットワークを **右クリック** | **クイックコントロール** を開く（音量・マイク・輝度・マウス） |
| メトリクス／ペットを **右クリック** | メニュー（スタイル・テーマ・ペット・フロート・終了） |
| バーを **中クリック** | 11 種類のグラフスタイルを切り替え |
| 音量上で **スクロール** | 音量を調整（`±4%`） |
| Studio でモジュールを **ドラッグ** | 順序変更（クリックで ON/OFF） |

---

## アンインストール

- **Windows：** **`Uninstall-PiggyBar.cmd`** を実行（設定も削除する場合は `.\Uninstall-PiggyBar.ps1 -RemoveSettings`）。
- **macOS：** `./macos/uninstall_macos.sh` を実行（設定も削除する場合は `--remove-settings`）。

## ライセンス

[MIT License](../../LICENSE)

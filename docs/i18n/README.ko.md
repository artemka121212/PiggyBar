<div align="center">

# PiggyBar

**Windows 11 및 macOS용 경량 작업 표시줄·메뉴 막대 시스템 모니터, 픽셀 펫 & 빠른 제어 도구**

[English](../../README.md) | [Русский](README.ru.md) | [中文](README.zh.md) | [Беларуская](README.be.md) | [Українська](README.uk.md) | [Polski](README.pl.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [Français](README.fr.md) | [Português](README.pt.md) | [日本語](README.ja.md) | **한국어**

<br>

<img src="../../assets/hero-overview.png" alt="PiggyBar 개요" width="880" />

</div>

---

## 주요 기능

- **Windows 11 & macOS 지원:** Windows 11 작업 표시줄에 깔끔하게 통합되거나 **작업 표시줄 위(2단 플로팅)** 모드로 동작하며, **macOS 메뉴 막대**에서도 네이티브로 실행됩니다.
- **빠른 제어 패널:** 볼륨·배터리·기기·네트워크를 우클릭해 오디오/마이크 음소거 및 볼륨, 화면 밝기, 마우스 속도를 바로 조절하세요.
- **실시간 하드웨어 모니터링:** 관리자 권한 없이 CPU, RAM, GPU 사용량, 온도(`°C`), 전력, 클럭, VRAM, 팬, 디스크 여유 공간, 네트워크, 핑, VPN 국가 및 블루투스 배터리 확인 (NVIDIA, AMD, OS 센서 및 선택적 MSI Afterburner).
- **11가지 스타일 & 8가지 테마:** 아날로그 속도계(**Speedo**) 포함.
- **12종 픽셀 펫 + 연말 모드:** **12개 언어**의 현지 밈 대사로 반응합니다.
- **드래그 앤 드롭 구성 + 작업 표시줄 / Dock 관리:** 모듈 순서를 바꾸고 Windows 11 작업 표시줄 또는 macOS Dock을 자동 백업 및 원클릭 복구와 함께 관리하세요.
- **가볍고 포터블하며 안전함:** 외부 의존성 없음, 원격 수집 없음, 완벽한 복구 지원.

---

## 스크린샷

### 빠른 제어 및 상단 플로팅 모드
<img src="../../assets/quick-controls.png" alt="빠른 제어" width="880" />

### 12종 픽셀 펫
<img src="../../assets/pets-gallery.png" alt="픽셀 펫" width="880" />

### 8가지 테마 & 11가지 차트 스타일
<img src="../../assets/styles-and-themes.png" alt="테마 및 스타일" width="880" />

### 12개 언어 반응
<img src="../../assets/multilingual-memes.png" alt="다국어 반응" width="880" />

---

## 설치

### Windows 11

**릴리스 다운로드:**
1. **[Releases](https://github.com/artemka121212/PiggyBar/releases)** 에서 `PiggyBar-win64-v1.2.0.zip`을 받아 압축을 풉니다.
2. **`Run-PiggyBar.cmd`** (포터블 실행) 또는 **`Install-PiggyBar.cmd`** (자동 시작 등록 + 백업)를 실행하세요.

**소스에서 빌드 (SDK 불필요):**
```powershell
git clone https://github.com/artemka121212/PiggyBar.git
cd PiggyBar
.\Build-PiggyBar.ps1
.\Install-PiggyBar.ps1
```

### macOS

macOS 12+ 네이티브 Swift / AppKit 앱(Apple Silicon & Intel). Xcode Command Line Tools(`xcode-select --install`)가 필요합니다. 자세한 내용은 [macos/README.md](../../macos/README.md)를 참고하세요.

```bash
cd macos
chmod +x build_macos.sh install_macos.sh uninstall_macos.sh
./install_macos.sh
```

---

## 조작법

| 동작 | 결과 |
| :--- | :--- |
| 지표 **좌클릭** | **PiggyBar Studio** 열기 / 닫기 |
| 펫 **좌클릭** | 쓰다듬기 (하트 애니메이션 + 현지 대사) |
| 볼륨 / 배터리 / 기기 / 네트워크 **우클릭** | **빠른 제어** 열기 (볼륨, 마이크, 밝기, 마우스) |
| 지표 / 펫 **우클릭** | 빠른 메뉴 (스타일, 테마, 펫, 상단 플로팅, 종료) |
| 바 **휠 클릭(중클릭)** | 11가지 차트 스타일 순환 |
| 볼륨 위에서 **스크롤** | 볼륨 조절 (`±4%`) |
| Studio에서 모듈 **드래그** | 순서 변경 (클릭 = 켜기/끄기) |

---

## 제거

- **Windows:** **`Uninstall-PiggyBar.cmd`** 실행 (설정까지 삭제하려면 `.\Uninstall-PiggyBar.ps1 -RemoveSettings`).
- **macOS:** `./macos/uninstall_macos.sh` 실행 (설정 삭제 시 `--remove-settings` 추가).

## 라이선스

[MIT License](../../LICENSE)

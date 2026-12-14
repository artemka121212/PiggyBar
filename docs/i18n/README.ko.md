<div align="center">

# PiggyBar

**가벼운 Windows 11 작업표시줄 시스템 모니터, 픽셀 펫 & 작업표시줄 컨트롤러**

[English](../../README.md) | [Русский](README.ru.md) | [中文](README.zh.md) | [Беларуская](README.be.md) | [Українська](README.uk.md) | [Polski](README.pl.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [Français](README.fr.md) | [Português](README.pt.md) | [日本語](README.ja.md) | **한국어**

<br>

<img src="../../assets/hero-overview.png" alt="PiggyBar 미리보기" width="880" />

</div>

---

## 주요 기능

- **Windows 11 작업표시줄 네이티브 통합:** `Shell_TrayWnd` 내부에 직접 렌더링되며 **통합 우측 트레이**(시계, 입력 언어, 네트워크, 숨겨진 아이콘, 휠 볼륨 조절)를 지원합니다.
- **실시간 온도 및 하드웨어 센서:** **CPU / RAM / GPU** 사용률, 온도(`°C`), 소비전력(`W`), 클럭(`GHz`/`MHz`), 팬 속도(`%`/`RPM`), **VRAM**, 디스크 여유 공간을 관리자 권한 없이 읽습니다 (`MAHMSharedMemory` + NVIDIA `nvml.dll`).
- **11가지 그래프 스타일(아날로그 속도계 포함):** `웨이브`, `LED`, `바`, `숫자`, `픽셀`, `아크`, `매트릭스`, `링`, `듀얼`, `펄스`, **`속도계 (Speedo)`**.
- **8가지 컬러 테마 & 12종의 픽셀 펫 + 새해(겨울) 모드** (트리, 내리는 눈, 산타 모자).
- **Windows 11 작업표시줄 완전 제어:** **시작 버튼 정렬**(왼쪽/가운데), **검색 표시줄**(4가지), **작업 보기**, **위젯**, **자동 숨기기**, **우클릭 작업 끝내기**, 단추 합치기, **13개 모듈 드래그 앤 드롭 순서 변경**, **간격** 및 **이동(Shift)** — 변경 전 자동 `.reg` 백업과 원클릭 복원을 지원합니다.
- **12개 언어와 현지 밈이 담긴 쓰다듬기 대사!**

<img src="../../assets/pets-gallery.png" alt="12종의 픽셀 펫" width="880" />
<img src="../../assets/styles-and-themes.png" alt="테마와 스타일" width="880" />
<img src="../../assets/multilingual-memes.png" alt="다국어 반응" width="880" />

---

## 설치 및 사용법

1. **[Releases](../../../../releases)**에서 미리 빌드된 ZIP을 다운로드하거나 SDK 없이 소스에서 바로 빌드하세요:
```powershell
git clone https://github.com/artemka121212/PiggyBar.git
cd PiggyBar
.\Build-PiggyBar.ps1
.\Install-PiggyBar.ps1
```
2. 포터블 실행: **`Run-PiggyBar.cmd`** / 안전한 제거 및 백업: **`Uninstall-PiggyBar.cmd`**.
3. **조작:** 좌클릭(메뉴 열기 / 펫 쓰다듬기), 휠 클릭(스타일 변경), 우클릭(빠른 메뉴), 볼륨 위 스크롤(음량 조절). CLI: `--studio`, `--taskbar`, `--quit`.

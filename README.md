# EdgeRedirector

A zero-dependency, non-resident Windows 11 GUI setup wizard (`EdgeRedirectorSetup.exe`) that redirects `microsoft-edge:` system links (Desktop Spotlight, Start Menu search, Widgets, etc.) to your **system default browser** (Chrome, Firefox, Brave, Naver Whale, etc.).

## Features

- **Single zero-dependency EXE**: Built with inbox Windows `.NET Framework 4.x` (`csc.exe`) — no runtime downloads required.
- **Bilingual GUI (English default, Korean selectable)**: Switch live between **English** and **한국어** directly from the sidebar dropdown (persisted in `config.ini`).
- **Non-resident & write-once**: Zero background services, tray icons, or startup entries.
- **No admin required (default mode)**: Registers a safe per-user (`HKCU`) handler without touching Edge files, bookmarks, `MSEdgeHTM`, or `UserChoice`.
- **Windows 11 `UCPD` / `UserChoiceLatest` ready**: Dynamically resolves your real default HTTPS browser via Win32 `AssocQueryStringW` and includes a guided 3-click `ms-settings:defaultapps` flow with a `Copy` button and live detection timer.
- **Security hardened**: Strict `http` / `https` allowlist; blocks `file:`, `javascript:`, `edge://`, `ms-settings:`, argument injection, and redirect loops (short-TTL timestamp guard).
- **Clean uninstall & conflict protection**: Uninstall cleanly from `Start -> Settings -> Apps -> Installed apps -> EdgeRedirector -> Uninstall`. Detects and refuses to overwrite third-party IFEO tools such as `MSEdgeRedirect`.

## Download & Quick Start

1. Download `EdgeRedirectorSetup.exe` from [Releases (v0.1)](https://github.com/BreakZD/EdgeRedirector/releases/tag/v0.1).
2. Run it and follow **Next -> Install -> Finish** (choose **English** or **한국어** anytime in the sidebar).
3. If Windows asks you to confirm once in Step 4, click **Open Windows Default Apps**, search `EdgeRedirector`, click `MICROSOFT-EDGE`, and set **EdgeRedirector** as default.

## CLI Options (Power Users / Automation)

```powershell
EdgeRedirectorSetup.exe /lang ko                       # Launch GUI in Korean (en default)
EdgeRedirectorSetup.exe /S                             # Silent install (preserves config.ini)
EdgeRedirectorSetup.exe /status                        # Read-only status output (key=value)
EdgeRedirectorSetup.exe /browser "C:\...\chrome.exe"   # Set custom browser override
EdgeRedirectorSetup.exe /browser auto                  # Revert to live system default
EdgeRedirectorSetup.exe /uninstall /S                  # Silent uninstall
EdgeRedirectorSetup.exe /ifeo-apply                    # (Optional, Admin) Forced IFEO hook
EdgeRedirectorSetup.exe /ifeo-remove                   # (Optional, Admin) Remove owned IFEO hook
```

Exit codes: `0` success · `1` runtime error · `2` usage error · `3` misconfigured target · `4` not installed · `5` elevation required · `6` third-party IFEO conflict.

## Build & Test

Requires only inbox Windows 10/11 `csc.exe` (no Visual Studio or .NET SDK needed).

```powershell
.\build.ps1                # Builds dist\EdgeRedirectorSetup.exe
.\test.ps1                 # Runs unit + CLI tests
.\test.ps1 -LiveInstall    # Includes live install/verify/uninstall round-trip
```

---

## 한국어 안내

Windows 11에서 `microsoft-edge:`로 고정된 시스템 링크(바탕 화면 Windows 추천 Spotlight, 시작 메뉴 검색, 위젯 등)를 **시스템 기본 브라우저(Chrome, Firefox, Brave, Naver Whale 등)**로 부드럽게 넘겨주는 비상주 단일 EXE 설치 프로그램입니다.

- **언어 선택**: 기본값은 **English**이며, 설치 마법사 왼쪽 상단의 **`Language / 언어`** 드롭다운에서 언제든지 **한국어**로 즉시 전환할 수 있습니다(설정은 `config.ini`에 저장되며 `/lang ko` 실행 옵션도 지원합니다).
- **비상주·무권한(기본)**: 백그라운드 상주 없이 내 계정(`HKCU`) 설정만 안전하게 변경하며, 기존 Edge 파일·즐겨찾기는 건드리지 않습니다.
- **깔끔한 제거**: `시작 → 설정 → 앱 → 설치된 앱 → EdgeRedirector → 제거`에서 본 프로그램이 만든 설정만 안전하게 삭제합니다.

## Docs & License

- Architecture & threat model: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)
- Changelog: [CHANGELOG.md](CHANGELOG.md)
- License: [MIT](LICENSE)

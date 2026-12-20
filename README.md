<p align="center">
  <img src="assets/icon-256.png" width="88" height="88" alt="EdgeRedirector icon" />
</p>

<h1 align="center">EdgeRedirector</h1>

**1-click Windows 11 Edge link redirector — automatically detects your PC scenario and routes `microsoft-edge:` links straight to your preferred browser.**

In Windows 11, links from **Desktop Spotlight**, **Start Menu search**, **Widgets**, and similar system UIs use the `microsoft-edge:` protocol instead of your default browser. If you use Chrome, Firefox, Brave, Vivaldi, or Naver Whale — or if you uninstalled Edge — those links either force Edge open, loop inside another tool, or fail with error `1155`.

**EdgeRedirector** handles every scenario automatically in one click:
- **1-Click Smart Setup**: Detects Edge installation state, non-EEA Windows 11 lockout, missing non-Edge browsers, Edge-as-default loops, and conflicting tools (like `MSEdgeRedirect`).
- **Single zero-dependency EXE** (~495 KB, including multi-resolution Fluent icon) built with built-in Windows `.NET Framework 4.x`.
- **No background process** — zero services, tray icons, or startup entries.
- **Explicit safe conflict switching** — detects `MSEdgeRedirect` (`MSER1..4`) and offers a 1-click, user-confirmed switch instead of failing silently.
- **Universal browser auto-detection**: 4-layer discovery (`StartMenuInternet`, `RegisteredApplications`, `App Paths`, and 40+ filesystem/MSIX paths) finds **Naver Whale**, Chrome, Firefox, Brave, Vivaldi, Opera/GX/Air, Arc, DuckDuckGo, Zen, Floorp, LibreWolf, Waterfox, Mullvad, Tor, Thorium, Chromium, Yandex, Comet, Dia, and any future Windows-registered browser.
- **Bilingual GUI** — **English** default, switch live to **한국어** anytime in the sidebar.
- **Clean & reversible** — never touches Edge files, bookmarks, `MSEdgeHTM`, or `UserChoice`; uninstalls cleanly from Windows Installed Apps.

---

## Table of Contents

- [Screenshots](#screenshots)
- [Quick Start (1-Click Setup)](#quick-start-1-click-setup)
- [Automatic Scenario Handling](#automatic-scenario-handling)
- [How to Change Settings or Uninstall](#how-to-change-settings-or-uninstall)
- [FAQ & Troubleshooting](#faq--troubleshooting)
- [CLI Reference (Power Users)](#cli-reference-power-users)
- [Build from Source & Test](#build-from-source--test)
- [한국어 사용 설명서 (Korean Guide)](#한국어-사용-설명서-korean-guide)

---

## Screenshots

| Smart Setup (English) | Smart Setup (한국어) |
|---|---|
| ![Smart Setup in English](docs/screenshots/01_welcome_en.png) | ![Smart Setup in Korean](docs/screenshots/02_welcome_ko.png) |

| Conflict Auto-Switch (MSEdgeRedirect Detected) | Test & Finish (Active) |
|---|---|
| ![Conflict auto-switch screen](docs/screenshots/03_conflict_auto_en.png) | ![Finish and test screen](docs/screenshots/04_finish_en.png) |

---

## Quick Start (1-Click Setup)

### 1. Download & Run
Download **`EdgeRedirectorSetup.exe`** from the latest release and double-click it:
- **[Download EdgeRedirector v0.1](https://github.com/BreakZD/EdgeRedirector/releases/tag/v0.1)**

> **Windows SmartScreen notice:** Because this is a free, unsigned open-source tool, Windows may display *"Windows protected your PC"*. Click **More info → Run anyway** to launch it. (You can also inspect the source and compile it yourself in seconds using [`build.ps1`](build.ps1).)

To switch languages anytime, use the **`Language`** dropdown in the top-left sidebar (**English** or **한국어**).

### 2. Click **[1-Click Auto Setup]**
1. **Smart Setup** inspects your computer automatically using 4-layer discovery, selects your best non-Edge browser (**Chrome > Firefox > Brave > Naver Whale > Vivaldi > Opera > Arc > Zen > Floorp > LibreWolf > Waterfox > DuckDuckGo > ...**), and prepares the right setup plan.
2. Click **`1-Click Auto Setup`**:
   - If Edge is installed, EdgeRedirector saves files and connects the non-resident Windows Edge hook (`IFEO`) with one admin confirmation.
   - If another tool like `MSEdgeRedirect` is active, a clear pre-checked consent box lets you switch cleanly in the same click.
   - If Edge is not installed (and allowed by Windows), setup completes immediately with zero admin prompts.
3. **Test & Finish**: Setup jumps straight to the green completion screen. Click **`Test Redirect Now`** to verify `microsoft-edge:https://example.com/` opens in your preferred browser!

---

## Automatic Scenario Handling

| Detected Scenario | What EdgeRedirector Does Automatically |
|---|---|
| **`ReadyOneClickIfeo`** (Edge installed, clean PC) | Extracts helper to `%LOCALAPPDATA%` & `C:\Program Files\EdgeRedirector\` and applies the non-resident Edge hook (`IFEO`) in one click. |
| **`ConflictReplaceOneClick`** (e.g., `MSEdgeRedirect` active) | Warns clearly and shows an explicit consent checkbox (`Replace existing ... hook with EdgeRedirector`). Replaces conflicting `msedge.exe` debugger entries only when checked. |
| **`DirectProtocolReady`** (No Edge, protocol open) | Registers the per-user `HKCU` handler with zero admin prompts. |
| **`EdgeRemovedLockout`** (Non-EEA Windows 11 with Edge deleted) | Explains why Windows blocks `MICROSOFT-EDGE` (`error 1155`) and offers 1-click **`Auto-install Edge & Set Up`** (via `winget`, chaining straight into IFEO setup), plus manual Edge download & Spotlight wallpaper settings. |
| **`NoOtherBrowserInstalled`** | Disables setup until another browser is installed or picked, with direct Chrome download and `.exe` browse buttons. |
| **`AlreadyActive`** | Opens the Active Dashboard with **`Test Redirect Now`**, **`Change Browser / Re-apply`**, and **`Uninstall Completely`**. |

> **Tip when Windows default browser is Edge:** EdgeRedirector saves your top installed non-Edge browser (e.g. Chrome) as fallback so links still open cleanly without looping, and shows an optional **`Open Default Apps`** shortcut.

---

## How to Change Settings or Uninstall

### Method A — Windows Installed Apps
1. Open **Start → Settings → Apps → Installed apps**
2. Search for **`EdgeRedirector`**
3. Click **`...` → Uninstall** and confirm **`Uninstall Completely`**

### Method B — Re-run `EdgeRedirectorSetup.exe`
Opens the Active Dashboard with:
- **`Test Redirect Now`**: Opens a harmless `example.com` link via `microsoft-edge:`.
- **`Change Browser / Re-apply`**: Returns to Smart Setup to switch browsers or adjust options.
- **`Uninstall Completely`**: Removes files, per-user registry keys, and the EdgeRedirector-owned IFEO hook.

---

## FAQ & Troubleshooting

- **Does EdgeRedirector run in the background or use RAM?**
  No. Windows invokes `EdgeRedirector.exe` only when a `microsoft-edge:` link is clicked, launches your browser, and exits immediately.
- **What happens if I switch my default browser later (e.g., Chrome → Firefox)?**
  In default **Auto** mode, EdgeRedirector queries your live Windows default HTTPS browser via `AssocQueryStringW` on every click — no reinstall needed.
- **Why does `MSEdgeRedirect` sometimes silently block links?**
  If Edge is installed and remains the default `http`/`https` browser, `MSEdgeRedirect` catches `microsoft-edge:`, calls `msedge.exe --single-argument <url>`, catches itself again, and blocks it as an unsafe flag. Setting Chrome as default (or switching to EdgeRedirector) eliminates the loop.
- **Is it safe? What about `UserChoice` or `UCPD.sys`?**
  EdgeRedirector never writes `UserChoice`/`UserChoiceLatest` and never touches `MSEdgeHTM`. Every URL passes a strict `http`/`https` allowlist rejecting `file:`, `javascript:`, `data:`, `edge://`, `ms-settings:`, argument injection, and loops.
- **How about normal Edge usage when IFEO is active?**
  Non-URL Edge launches and internal Chromium flags (`--type=`, `--headless`, `--from-installer`, `--app-id=`, etc.) pass straight through to genuine `msedge.exe`.

---

## CLI Reference (Power Users)

```powershell
EdgeRedirectorSetup.exe /lang ko                       # Launch GUI in Korean (en default)
EdgeRedirectorSetup.exe /S                             # Silent install (preserves config.ini)
EdgeRedirectorSetup.exe /status                        # Read-only status output (key=value)
EdgeRedirectorSetup.exe /browser "C:\...\chrome.exe"   # Set fixed browser override
EdgeRedirectorSetup.exe /browser auto                  # Revert to live system default
EdgeRedirectorSetup.exe /uninstall /S                  # Silent uninstall
EdgeRedirectorSetup.exe /ifeo-apply                    # (Admin) Apply Edge IFEO hook
EdgeRedirectorSetup.exe /ifeo-apply /replace           # (Admin) Replace conflicting IFEO hook & apply
EdgeRedirectorSetup.exe /ifeo-remove                   # (Admin) Remove EdgeRedirector-owned IFEO hook
```

| Exit Code | Meaning |
|---|---|
| `0` | Success |
| `1` | Runtime error (invalid URL, launch/IO failure) |
| `2` | Usage error (unknown/conflicting flag, `/replace` without `/ifeo-apply`, invalid `/lang`, non-`.exe` `/browser`) |
| `3` | Misconfigured target (self/Edge loop or missing target browser) |
| `4` | Not installed (`/status`) |
| `5` | Elevation required (returned instead of UAC prompt in silent mode) |
| `6` | Third-party IFEO conflict detected (when `/replace` is not specified) |

---

## Build from Source & Test

Only built-in Windows 10/11 `.NET Framework 4.x csc.exe` is required (no Visual Studio or .NET SDK needed).

```powershell
.\build.ps1                # Compiles build\EdgeRedirector.exe & dist\EdgeRedirectorSetup.exe
.\test.ps1                 # Runs unit tests + CLI smoke tests
.\test.ps1 -LiveInstall    # Includes live install / verify / self-uninstall round-trip
```

---

## 한국어 사용 설명서 (Korean Guide)

Windows 11에서 **바탕 화면 Windows 추천**, **시작 메뉴 검색**, **위젯** 등의 시스템 링크(`microsoft-edge:`)를 **평소 쓰는 브라우저(Chrome, Firefox, Brave, Vivaldi, Naver Whale 등)**로 넘겨주는 **원클릭 스마트 설정 EXE**입니다.

### 1. 다운로드 및 실행
1. **[EdgeRedirector v0.1 릴리스 페이지](https://github.com/BreakZD/EdgeRedirector/releases/tag/v0.1)**에서 **`EdgeRedirectorSetup.exe`**를 다운로드합니다.
2. 실행 시 Windows SmartScreen 경고(*"Windows의 PC 보호"*)가 뜨면 **`추가 정보 → 실행`**을 눌러 진행하세요. (무료·비서명 오픈소스 도구이며 [`build.ps1`](build.ps1)로 직접 빌드 가능합니다.)
3. 기본 언어는 **English**이며, 왼쪽 위 **`Language`** 드롭다운에서 **`한국어`**로 즉시 바꿀 수 있습니다.

### 2. 원클릭 자동 설정
1. 프로그램을 켜면 4단계 자동 탐색으로 PC에 설치된 **네이버 웨일(Whale)**, 크롬, 파이어폭스, 브레이브, 비발디, 오페라/GX/Air, Arc, DuckDuckGo, Zen, Floorp, LibreWolf, Waterfox, Thorium, Chromium, Yandex, Comet, Dia 등 Windows에 등록된 브라우저를 자동으로 찾아 시나리오별 안내를 한 화면에 보여줍니다:
   - **Edge 설치됨(일반 PC)**: **`원클릭 자동 설정`** 한 번(관리자 확인 1회)으로 비상주 엣지 연결 훅(`IFEO`)까지 자동 완료.
   - **충돌 프로그램(`MSEdgeRedirect` 등) 감지**: 안내와 함께 **`기존 ... 연결을 EdgeRedirector로 자동 교체 (추천)`** 체크박스를 제공하여 한 번에 교체 가능.
   - **Edge 삭제됨(비유럽 Windows 11 차단 상태)**: **`Edge 자동 설치 후 설정`** 버튼(`winget`)으로 Edge 설치부터 연결까지 연속 자동 처리.
   - **다른 브라우저 없음**: Chrome 다운로드 및 `.exe` 직접 선택 안내 제공.
2. 설정이 끝나면 자동으로 완료 화면으로 넘어가며, **`지금 테스트하기`**로 `example.com`이 원하는 브라우저에서 열리는지 바로 확인할 수 있습니다.

### 3. 설정 변경 및 완전 제거
- `EdgeRedirectorSetup.exe`를 다시 실행하거나 **`시작 → 설정 → 앱 → 설치된 앱 → EdgeRedirector → 제거`**에서 파일·레지스트리·엣지 연결 훅을 깨끗하게 제거할 수 있습니다.
- 백그라운드 상주 프로세스가 전혀 없으며, `UserChoice`/`MSEdgeHTM`을 건드리지 않고 `http`/`https` 링크만 안전하게 허용합니다.

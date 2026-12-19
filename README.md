<p align="center">
  <img src="assets/icon-256.png" width="88" height="88" alt="EdgeRedirector icon" />
</p>

<h1 align="center">EdgeRedirector</h1>

**Redirect Windows 11 Microsoft Edge system links straight to your default browser — with one tiny, non-resident setup EXE.**

In Windows 11, links from **Desktop Spotlight**, **Start Menu search**, **Widgets**, and similar system UIs use the `microsoft-edge:` protocol instead of your default browser. If you use Chrome, Firefox, Brave, Vivaldi, or Naver Whale — or if you uninstalled Edge — those links either force Edge open or show an error dialog.

**EdgeRedirector** fixes this cleanly in under 30 seconds:
- **Single zero-dependency EXE** (~450 KB, including multi-resolution Fluent icon) built with built-in Windows `.NET Framework 4.x`.
- **No background process** — zero services, tray icons, or startup entries.
- **No admin rights required** for normal setup (writes only per-user `HKCU` entries).
- **Bilingual GUI** — **English** default, switch live to **한국어** anytime in the sidebar.
- **Safe & reversible** — never touches Edge files, bookmarks, `MSEdgeHTM`, or `UserChoice`; uninstalls cleanly from Windows Installed Apps.

---

## Table of Contents

- [Screenshots](#screenshots)
- [Quick Start (Step-by-Step Guide)](#quick-start-step-by-step-guide)
- [How to Change Settings or Uninstall](#how-to-change-settings-or-uninstall)
- [FAQ & Troubleshooting](#faq--troubleshooting)
- [CLI Reference (Power Users)](#cli-reference-power-users)
- [Build from Source & Test](#build-from-source--test)
- [한국어 사용 설명서 (Korean Guide)](#한국어-사용-설명서-korean-guide)

---

## Screenshots

| Welcome & Status (English) | Welcome & Status (한국어) |
|---|---|
| ![Welcome screen in English](docs/screenshots/01_welcome_en.png) | ![Welcome screen in Korean](docs/screenshots/02_welcome_ko.png) |

| Windows Default apps Guide (Step 4) | Redirect Test & Uninstall Info (Step 5) |
|---|---|
| ![Default apps 3-step guide](docs/screenshots/03_default_apps_guide_en.png) | ![Finish and test screen](docs/screenshots/04_finish_en.png) |

---

## Quick Start (Step-by-Step Guide)

### 1. Download
Download **`EdgeRedirectorSetup.exe`** from the latest release:
- **[Download EdgeRedirector v0.1](https://github.com/BreakZD/EdgeRedirector/releases/tag/v0.1)**

### 2. Run the Installer (SmartScreen Note)
Double-click `EdgeRedirectorSetup.exe`.

> **Windows SmartScreen notice:** Because this is a free, unsigned open-source tool, Windows may display *"Windows protected your PC"*. Click **More info → Run anyway** to launch it. (If you prefer, you can inspect the source and compile it yourself in seconds using [`build.ps1`](build.ps1).)

To switch languages, use the **`Language`** dropdown in the top-left sidebar (**English** or **한국어**) at any time.

### 3. Follow the 5 Simple Steps

1. **Welcome & Status**: Review your detected default browser, Microsoft Edge status, current `microsoft-edge:` link status, and whether any similar redirect tool (like `MSEdgeRedirect`) is already active. Click **Next**.
2. **Choose Browser**:
   - **Use my system default browser (Recommended)**: Automatically follows whichever browser you set as default in Windows (Chrome, Firefox, Brave, Whale, etc.), even if you change it later.
   - **Choose a specific browser**: Pick a fixed browser from the dropdown (or click **Browse...** to select any browser `.exe`).
   - *(Optional)* Expand **More options** to toggle redirecting `microsoft-edge-holographic:` (VR / mixed-reality) links.
3. **Review Summary**: Confirm the only two changes made to your PC (saving a small helper in `%LOCALAPPDATA%\EdgeRedirector\` and registering the per-user link handler). Click **Install**.
4. **Install & Connect**:
   - **If Edge is not installed:** Windows usually connects `EdgeRedirector` automatically — you will immediately see a green **"All set!"** card.
   - **If Windows asks for confirmation once:** Click **Open Windows Default Apps** and complete 3 quick clicks:
     1. In the top search box, type **`"EdgeRedirector"`** (use the **`Copy`** button right next to step 1!) and click the result.
     2. Find and click **`"MICROSOFT-EDGE"`**.
     3. Select **`"EdgeRedirector"`** (instead of Edge) and click **Set default**.
   - Return to the setup window — status updates automatically when connected.
   - *(Advanced, Edge-installed PCs only)* If the 3 steps above still open Edge, expand **Only if the 3 steps above still open Edge** to apply the optional admin-gated IFEO redirect helper.
5. **Test & Finish**: Click **Test redirect now**. It safely opens `https://example.com/` through `microsoft-edge:` — if your preferred browser opens instead of Edge, setup succeeded! Click **Finish**.

---

## How to Change Settings or Uninstall

### Method A — Windows Installed Apps (Standard Uninstall)
1. Open **Start → Settings → Apps → Installed apps**
2. Search for **`EdgeRedirector`**
3. Click **`...` → Uninstall**
4. Confirm **Completely uninstall & revert**

### Method B — Re-run `EdgeRedirectorSetup.exe`
Running `EdgeRedirectorSetup.exe` again opens Maintenance mode with two options:
- **Change settings / Repair**: Switch browsers or reconnect if a Windows update resets links.
- **Completely uninstall & revert**: Deletes all files and registry entries created by EdgeRedirector (leaves Edge, your browser, bookmarks, and unrelated tools untouched).

---

## FAQ & Troubleshooting

- **What happens if I switch my default browser later (e.g., Chrome → Firefox)?**
  In the default **Auto** mode, EdgeRedirector looks up your live Windows default HTTPS browser via `AssocQueryStringW` every time a link is clicked — no reinstall needed.
- **Does EdgeRedirector run in the background or use RAM?**
  No. Windows invokes `EdgeRedirector.exe` only for the fraction of a second when a `microsoft-edge:` link is clicked, launches your browser, and exits immediately.
- **Is it safe? What about `UserChoice` or `MSEdgeHTM`?**
  EdgeRedirector never writes `UserChoice`/`UserChoiceLatest` (protected by Windows 11 `UCPD.sys`) and never touches `MSEdgeHTM`. It validates every incoming URL against a strict `http` / `https` allowlist, rejecting `file:`, `javascript:`, `data:`, `edge://`, `ms-settings:`, argument injection, and redirect loops.
- **I already used `MSEdgeRedirect` before. Will they conflict?**
  EdgeRedirector automatically detects existing IFEO hooks such as `MSEdgeRedirect` (`MSER1..4`), warns you in Step 1, and **never overwrites or deletes** entries created by another tool.
- **Desktop Spotlight links still show error `1155` or Windows hides `MICROSOFT-EDGE`?**
  On **non-EEA Windows 11 (Build 26100–26300, including US & Korea)**, Microsoft hides `MICROSOFT-EDGE` from `Settings → Apps → Default apps` and refuses user-level `microsoft-edge:` redirects when Edge is completely deleted (even if `HKCU\Software\Classes\MSEdgeHTM` exists).
  - **Recommended fix:** Reinstall Microsoft Edge (you never have to open or use it), then re-run EdgeRedirector and click **Apply forced redirect** (non-resident IFEO hook) in Step 4.
  - **Wallpaper-only fix:** If you only want to stop Desktop Spotlight error popups, click **Open Background settings** and switch your wallpaper from *Windows spotlight* to *Picture* or *Slideshow*.

---

## CLI Reference (Power Users)

```powershell
EdgeRedirectorSetup.exe /lang ko                       # Launch GUI in Korean (en default)
EdgeRedirectorSetup.exe /S                             # Silent install (preserves config.ini)
EdgeRedirectorSetup.exe /status                        # Read-only status output (key=value)
EdgeRedirectorSetup.exe /browser "C:\...\chrome.exe"   # Set fixed browser override
EdgeRedirectorSetup.exe /browser auto                  # Revert to live system default
EdgeRedirectorSetup.exe /uninstall /S                  # Silent uninstall
EdgeRedirectorSetup.exe /ifeo-apply                    # (Optional, Admin) Apply owned IFEO hook
EdgeRedirectorSetup.exe /ifeo-remove                   # (Optional, Admin) Remove owned IFEO hook
```

| Exit Code | Meaning |
|---|---|
| `0` | Success |
| `1` | Runtime error (invalid URL, launch/IO failure) |
| `2` | Usage error (unknown/conflicting flag, invalid `/lang`, non-`.exe` `/browser`) |
| `3` | Misconfigured target (self/Edge loop or missing target browser) |
| `4` | Not installed (`/status`) |
| `5` | Elevation required (returned instead of UAC prompt in silent mode) |
| `6` | Third-party IFEO conflict detected |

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

Windows 11에서 **바탕 화면 Windows 추천**, **시작 메뉴 검색**, **위젯** 등의 시스템 링크(`microsoft-edge:`)를 **평소 쓰는 기본 브라우저(Chrome, Firefox, Brave, Vivaldi, Naver Whale 등)**로 자동으로 넘겨주는 단일 EXE 설치 프로그램입니다.

### 1. 다운로드 및 실행
1. **[EdgeRedirector v0.1 릴리스 페이지](https://github.com/BreakZD/EdgeRedirector/releases/tag/v0.1)**에서 **`EdgeRedirectorSetup.exe`**를 다운로드합니다.
2. 실행 시 Windows SmartScreen 경고(*"Windows의 PC 보호"*)가 뜰 수 있습니다. 코드 서명이 없는 무료 오픈소스 프로그램이라 뜨는 안내이므로 **`추가 정보 → 실행`**을 눌러 진행하세요. (원하시면 [`build.ps1`](build.ps1)로 소스를 직접 확인·빌드하실 수 있습니다.)
3. 기본 언어는 **English**입니다. 왼쪽 위 **`Language`** 드롭다운에서 **`한국어`**를 선택하면 재시작 없이 화면 전체가 즉시 한글로 바뀝니다.

### 2. 5단계 설치 따라 하기
1. **시작 및 상태 확인**: 현재 기본 브라우저, 엣지 설치 여부, 비슷한 프로그램(`MSEdgeRedirect` 등) 감지 결과를 확인하고 **`다음`**을 누릅니다.
2. **브라우저 선택**: **`평소 쓰는 기본 브라우저로 열기 (추천)`**을 선택하면 나중에 윈도우 기본 브라우저를 바꿔도 자동으로 따라갑니다. 특정 브라우저로 고정하고 싶다면 **`다른 브라우저를 직접 고르기`**에서 선택하세요.
3. **설치 전 확인**: 내 계정 폴더(`%LOCALAPPDATA%\EdgeRedirector\`) 저장과 링크 연결 2가지만 변경되는지 확인하고 **`설치 시작`**을 누릅니다.
4. **설치 및 연결**:
   - **엣지가 삭제된 PC**: 대부분 즉시 초록색 **`설정이 끝났어요!`** 화면이 뜹니다.
   - **윈도우가 직접 확인을 요청할 때**: **`윈도우 기본 앱 설정 열기`**를 누른 뒤 딱 3번만 클릭하세요.
     1. 위쪽 검색 칸에 **`EdgeRedirector`** 입력 *(옆의 **`복사`** 버튼 클릭 가능)* 후 선택
     2. 목록에서 **`MICROSOFT-EDGE`** 클릭
     3. Edge 대신 **`EdgeRedirector`** 선택 후 **`기본값 설정`** 클릭
   - 창으로 돌아오면 자동으로 연결 완료로 바뀝니다.
   - *(엣지가 설치된 PC 고급 옵션)* 위 3단계 후에도 계속 엣지로 열릴 때만 접혀 있는 **`위 3단계 후에도 계속 엣지로 열릴 때만 보기`**에서 **`강제 연결 적용`**(관리자 권한)을 사용하세요.
5. **확인 및 마무리**: **`지금 잘 열리는지 눌러서 확인하기`** 버튼을 눌러 엣지 대신 평소 쓰는 브라우저에 `example.com` 테스트 페이지가 열리면 성공입니다. **`끝내기`**를 누르세요.

### 3. 설정 변경 및 완전 삭제
- **설치된 앱에서 제거**: **`시작 → 설정 → 앱 → 설치된 앱 → EdgeRedirector → 제거`**
- **설치 파일 다시 실행**: **`설정 바꾸기 / 다시 연결하기`** 또는 **`완전히 지우고 원래대로 돌리기`** 선택 가능

### 4. 자주 묻는 질문
- **컴퓨터가 느려지거나 백그라운드에 상주하나요?** → 아니요. 링크를 클릭할 때만 잠깐 실행되고 즉시 종료됩니다.
- **기존 브라우저·즐겨찾기·윈도우 파일은 안전한가요?** → 네. 관리자 권한 없이 내 계정 전용 설정만 바꾸며, `http` / `https` 웹 주소만 허용하고 위험한 주소 형식(`file:`, `javascript:`, `edge://` 등)과 무한 루프를 차단합니다.
- **엣지를 삭제했는데 `연결된 앱이 없습니다(오류 1155)`가 계속 뜨고 기본 앱에 `MICROSOFT-EDGE`가 안 보이면?** → 한국·미국 등 비유럽 Windows 11(Build 26100~26300)에서는 Microsoft가 기본 앱 목록에서 `MICROSOFT-EDGE`를 숨기고, 엣지가 완전히 삭제된 상태의 `microsoft-edge:` 호출을 OS 레벨에서 차단합니다. **Edge를 다시 설치(안 쓰셔도 됨)한 뒤 4단계 `[강제 연결 적용]`을 누르시거나**, 바탕 화면 추천 오류만 없애려면 **배경 설정에서 `Windows 추천`을 사진으로 변경**하시면 됩니다.
- **다른 도구(`MSEdgeRedirect`)가 이미 설치돼 있다면?** → 1단계에서 자동으로 알려주며, 기존 도구의 설정을 절대 덮어쓰거나 삭제하지 않습니다.

---

## Docs & License

- Architecture & threat model: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)
- Changelog: [CHANGELOG.md](CHANGELOG.md)
- License: [MIT](LICENSE)

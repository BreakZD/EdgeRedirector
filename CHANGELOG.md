# Changelog

## v0.1 (2026-12-19)

Initial public release of **EdgeRedirector** (updated with **1-Click Smart Setup**).

### Highlights
- **1-Click Smart Setup wizard**: automatically detects all Windows 11 scenarios (`AlreadyActive`, `NoOtherBrowserInstalled`, `EdgeRemovedLockout`, `ConflictReplaceOneClick`, `ReadyOneClickIfeo`, `DirectProtocolReady`) on a single streamlined page and completes installation + Edge hook setup in one click.
- **Explicit conflict auto-switch**: detects third-party IFEO tools such as `MSEdgeRedirect` (`MSER1..4`) and lets users explicitly opt into replacing conflicting `msedge.exe` debugger entries via the GUI checkbox or `/ifeo-apply /replace` CLI flag (never overwrites silently without consent).
- **Automated Edge-removed recovery**: on non-EEA Windows 11 where `MICROSOFT-EDGE` is hidden and returns error `1155`, provides a 1-click **`Auto-install Edge & Set Up`** action using `winget` that chains directly into IFEO setup once Edge is present.
- **4-layer universal browser auto-detection**: discovers **Naver Whale** (64-bit, 32-bit, LocalAppData, Beta), Chrome/Beta/Dev/Canary, Firefox/Dev/Nightly, Brave/Beta/Nightly, Vivaldi, Opera/GX/Air, Arc, DuckDuckGo, Dia, Zen, Floorp, LibreWolf, Waterfox, Mullvad, Tor, Thorium, Chromium, Yandex, Comet, Pale Moon, SeaMonkey, Slimjet, Cent, Maxthon, Sidekick, Wavebox, Falkon, Midori, SRWare Iron, plus any browser registered in `StartMenuInternet`, `RegisteredApplications` (`http`+`https`), or `App Paths` — with MUI `@` resource name resolution and strict system-binary filtering.
- **Read-only `/status` diagnostics**: now outputs `detected_browsers=` and `detected_browser_names=`.
- **Deterministic browser ranking & Edge-default fallback**: ranks installed browsers cleanly (`Chrome > Firefox > Brave > Whale > Vivaldi > Opera > Arc > Zen > Floorp > LibreWolf > Waterfox > DuckDuckGo > Thorium > Yandex > Mullvad > Tor > Comet > Dia > Chromium > others`) and saves `FallbackBrowserPath` in auto mode so links still open cleanly even if Windows default browser is Edge.
- **Single zero-dependency EXE** built with inbox .NET Framework 4.x `csc.exe`, featuring a custom Windows 11 Fluent multi-resolution app icon (`16`–`256px`).
- **Non-resident, write-once architecture**: zero background processes, services, or tray daemons; `--from-installer` and Chromium internal flags pass straight through to genuine `msedge.exe`.
- **Strict URL extraction & security validation**:
  - `http`/`https` allowlist rejecting `file:`, `javascript:`, `data:`, `edge://`, `ms-settings:`, CR/LF/NUL, quotes, double-scheme bypasses, and leading-dash flags.
  - Short-TTL (5-second) `EDGEREDIRECTOR_HOP_TS` loop guard and trusted `msedge.exe` passthrough validation.
  - Elevated IFEO binary extracted directly from embedded setup resource into `C:\Program Files\EdgeRedirector\` (never copied from user-writable `%LOCALAPPDATA%`).
- **Pure-language bilingual UI** (**English** default, live **한국어** switcher) with custom DPI-safe modal dialogs (zero OS-locale button/error leakage) and automated Hangul-in-EN checks.
- **Full CLI automation support** (`/S`, `/uninstall`, `/status`, `/browser <path|auto>`, `/lang <en|ko>`, `/ifeo-apply [/replace]`, `/ifeo-remove`) with documented exit codes (`0`–`6`).

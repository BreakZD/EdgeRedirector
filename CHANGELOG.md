# Changelog

## v0.1 (2026-12-19)

Initial public release of **EdgeRedirector**.

### Highlights
- Single zero-dependency Windows GUI setup wizard (`EdgeRedirectorSetup.exe`) built with inbox .NET Framework 4.x `csc.exe`, featuring a custom Windows 11 Fluent multi-resolution app icon (`16`–`256px`).
- Non-resident, write-once architecture: zero background processes, services, or tray daemons.
- Zero-admin per-user (`HKCU`) protocol handler for `microsoft-edge:` (and optional `microsoft-edge-holographic:`).
- Dynamic runtime resolution of the true system default HTTPS browser via Win32 `AssocQueryStringW` (compatible with Windows 11 Build 26300+ `UCPD` / `UserChoiceLatest`).
- Strict URL extraction & security validation:
  - Supports direct `microsoft-edge:https://...`, `microsoft-edge://https://...`, Spotlight/Widgets `?url=...` (including unencoded inner `?` and up to 2-pass percent-decoding), bare hosts, and IFEO multi-arg forms.
  - Strict `http` / `https` allowlist; rejects `file:`, `javascript:`, `data:`, `edge://`, `ms-settings:`, CR/LF/NUL, quotes, and leading-dash flags.
  - Multi-layer loop prevention (`EDGEREDIRECTOR_HOP` env var, self/Edge/WebView2 target blocking).
- Bilingual 5-step GUI setup wizard (**English** default, live **한국어** language switcher persisted in `config.ini`, plus `/lang <en|ko>` CLI option) with PerMonitorV2 DPI-safe layout, full-width footer button bar, literal `&` rendering (`UseMnemonic = false`), live `ms-settings:defaultapps` connection detection, copy button for quick search, and built-in redirect test.
- Maintenance / Uninstall mode integrated with Windows Installed Apps (`시작 → 설정 → 앱 → 설치된 앱`) with ownership-verified cleanup and CWD-safe self-deletion.
- Non-EEA Windows 11 Build 26100–26300 lockout detection: clearly explains when `MICROSOFT-EDGE` is hidden from Default apps and `microsoft-edge:` returns error `1155` because Edge was removed, replacing endless Default Apps loops with direct Edge download / Background settings buttons, and auto-expands the optional IFEO redirect helper when Edge is installed.
- Pure-language **English** / **한국어** dialogs (custom DPI-safe modal dialog, zero OS-locale button/error leakage, automated Hangul-in-EN check).
- Full CLI automation support (`/S`, `/uninstall`, `/status`, `/browser <path|auto>`, `/ifeo-apply`, `/ifeo-remove`) with documented exit codes (`0`–`6`) and piped stdout handling under `/target:winexe`.

# EdgeRedirector v0.1 아키텍처 결정 기록 (ADR)

## 1. 목적 및 제약
- Windows 11 (Build 26300+ 포함, `UCPD.sys` 및 `UserChoiceLatest` 활성 환경)에서 `microsoft-edge:` 계열 시스템 링크를 **시스템 기본 브라우저**로 안전하게 전달한다.
- **비상주(Non-Resident)**: 백그라운드 서비스, 트레이 앱, 시작프로그램 등록 없이 1회 설정으로 동작한다.
- **단일 EXE 무의존 배포**: Windows 기본 내장 `.NET Framework 4.x csc.exe` (C# 5 호환)로 빌드하여 추가 런타임 설치 없이 동작한다.
- **초보자 친화 GUI + 파워유저 CLI**: 마법사형 한국어 UI와 스크립팅 가능한 CLI 플래그를 모두 제공한다.

## 2. 접근법 비교 및 선택

| 구분 | A: 순수 HKCU 프로토콜 핸들러 | B: 하이브리드 Write-Once (채택) | C: 상주 서비스 / 트레이 데몬 |
|---|---|---|---|
| 장점 | 관리자 권한 불필요, 상주 0, 삭제 깔끔, `UCPD` 보호 키 미접촉 | A의 모든 장점 + 런타임 `AssocQueryString` 실시간 검증 + `ms-settings:defaultapps` 안내 + Edge 설치 시 선택적 IFEO(충돌 감지 포함) | Edge 재설치 즉시 감지, 트레이 토글 가능 |
| 단점 | Edge 재설치·`UserChoiceLatest` 존재 시 조용히 무력화, 직접 `msedge.exe` 호출 대응 불가 | 설치 마법사 분기 약간 증가(IFEO는 기본 비활성/선택형) | 메모리 상주, AV 오탐 위험 상승, `UCPD` 우회 불가, 불필요한 복잡성 |
| 실패 위험 | 중간 (조용한 무동작) | 낮음 (실시간 확인·안내·충돌 차단) | 높음 (상주 상태 꼬임·오탐) |
| 구현 비용 | 낮음 (1x) | 낮음~중간 (1.4x) | 높음 (2.5~3x) |

**채택 이유(B안):** Edge가 삭제된 환경에서는 관리자 권한 없이 `HKCU` 등록만으로 즉시 작동하고, `UCPD`/`UserChoiceLatest`가 우선하는 환경에서는 `AssocQueryStringW` 실측 결과에 따라 사용자가 `ms-settings:defaultapps`에서 3클릭으로 연결하도록 안전하게 유도한다. Edge가 설치된 환경에서만 선택적으로 `HKLM` IFEO 모드를 제공한다(타 도구 `MSEdgeRedirect` 등 감지 시 즉시 중단).

## 3. 실행 흐름

```text
[프로토콜 경로 - 기본, 비관리자]
Windows Shell / Spotlight / Search
  -> HKCU\Software\Classes\microsoft-edge\shell\open\command
  -> %LOCALAPPDATA%\EdgeRedirector\EdgeRedirector.exe --protocol "%1"
  -> UrlExtractor (http/https allowlist)
  -> BrowserResolver (AssocQueryStringW("https") or config.ini)
  -> CreateProcessW(lpApplicationName=browser.exe, lpCommandLine="browser.exe" "https://...")

[IFEO 경로 - 선택형, Edge 설치 환경, 관리자]
Windows -> msedge.exe <args>
  -> HKLM\...\IFEO\msedge.exe\EdgeRedirector (Registry64, UseFilter=1)
  -> C:\Program Files\EdgeRedirector\EdgeRedirector.exe --ifeo <raw args>
  -> Chromium 내부 플래그/URL 없음 -> 동일 스레드 DEBUG_ONLY_THIS_PROCESS + DebugSetProcessKillOnExit(FALSE) + DebugActiveProcessStop으로 원본 msedge.exe 통과
  -> 리다이렉트 가능 URL 존재 -> BrowserResolver -> 기본 브라우저 실행
```

## 4. 레지스트리 스키마 및 소유권 규칙

### 절대 건드리지 않는 키
- `HKCR\MSEdgeHTM`, `HKCU\Software\Classes\MSEdgeHTM` (과거 stale `http\UserChoice`가 `MSEdgeHTM`인 PC에서 일반 웹 링크까지 가로채는 사고 방지)
- `HKCU\Software\Microsoft\Windows\Shell\Associations\UrlAssociations\{http,https,microsoft-edge}\UserChoice` 및 `UserChoiceLatest` (`UCPD.sys` 보호 영역 — 읽기 전용)
- 타 도구가 등록한 `HKLM\...\IFEO\msedge.exe` 루트 `Debugger` 및 하위 필터 키(`MSER1..4` 등)

### 기본 등록 키 (HKCU, 무권한)
- `HKCU\Software\Classes\microsoft-edge` (`EdgeRedirectorOwner="0.1"`, `URL Protocol=""`, `DefaultIcon`, `shell\open\command`)
- (선택) `HKCU\Software\Classes\microsoft-edge-holographic` (동일 구조)
- `HKCU\Software\Classes\EdgeRedirector.URL` (`EdgeRedirectorOwner="0.1"`, `FriendlyTypeName="EdgeRedirector"`, `shell\open\command`)
- `HKCU\Software\EdgeRedirector\Capabilities` (`ApplicationName="EdgeRedirector"`, `ApplicationDescription`, `ApplicationIcon`, `URLAssociations\microsoft-edge="EdgeRedirector.URL"`, 필요 시 `microsoft-edge-holographic`)
- `HKCU\Software\RegisteredApplications` -> 값 `EdgeRedirector = "Software\EdgeRedirector\Capabilities"`
- `HKCU\Software\EdgeRedirector\State` (`Version`, `ExePath`, `InstalledUtc`, `HolographicEnabled`, `IfeoInstalled`)
- `HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\EdgeRedirector` (`DisplayName`, `DisplayVersion="0.1"`, `UninstallString`, `QuietUninstallString`, `InstallLocation`)

### 선택형 IFEO 키 (HKLM 64-bit 뷰, 관리자)
- `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\msedge.exe` -> `UseFilter=1`
- `HKLM\...\msedge.exe\EdgeRedirector` -> `EdgeRedirectorOwner="0.1"`, `FilterFullPath="<canonical msedge.exe>"`, `Debugger="\"C:\Program Files\EdgeRedirector\EdgeRedirector.exe\" --ifeo"`
- 권한 상승 악용 방지: `HKLM` IFEO에 사용자 쓰기 가능 경로(`%LOCALAPPDATA%`)를 절대 등록하지 않고 `C:\Program Files\EdgeRedirector\`에 복사된 바이너리만 등록한다.
- 사전 충돌 검사: 루트 `Debugger` 또는 동일 `FilterFullPath`/타 도구 하위 키(`MSER1..4` 등)가 존재하면 덮어쓰지 않고 종료 코드 `6`으로 중단한다.

## 5. 보안 및 안정성 불변식
1. **스킴 화이트리스트**: `http`, `https`만 허용. `file:`, `javascript:`, `data:`, `vbscript:`, `edge:`, `ms-settings:`, `ms-msdt:`, UNC 경로 전면 차단.
2. **퍼센트 디코딩 상한**: `Uri.UnescapeDataString`을 최대 2회까지만 수행해 이중 인코딩된 Spotlight/Widgets URL은 처리하면서 `+` 및 의도적 `%25` 훼손과 디코드 폭탄을 방지.
3. **인자 주입 방지**: CR/LF/NUL 및 제어문자, `"` 포함, 선행 `-` 거부, 길이 제한(`<= 32000`). `CreateProcessW`에서 `lpApplicationName`을 명시하고 `cmd.exe`를 경유하지 않는다.
4. **무한 루프 차단**:
   - 자기 자신(`EdgeRedirector.exe` / `EdgeRedirectorSetup.exe`), `msedge.exe`, `msedge_proxy.exe`, `msedgewebview2.exe`를 실행 대상에서 차단.
   - 환경 변수 `EDGEREDIRECTOR_HOP`을 확인(`>= 1`이면 중단)하고 자식 프로세스 실행 시 증가.
   - `UseShellExecute = true`로 `https://`를 재호출하지 않음.
5. **완전 제거 순서**:
   1. EdgeRedirector 소유 `HKLM` IFEO 확인 (미승격 시 바이너리 삭제 전에 exit `5`로 중단)
   2. 소유권 마커(`EdgeRedirectorOwner`) 및 경로 일치 키만 제거 (`RegisteredApplications`는 값만 삭제)
   3. `SHChangeNotify(SHCNE_ASSOCCHANGED)` 호출
   4. `config.ini` 및 설치 폴더 삭제(자기 실행 중일 경우 작업 디렉터리를 `%TEMP%`로 지정한 분리 `cmd.exe`로 안전 지연 삭제)

## 6. CLI 계약 및 종료 코드
| 플래그 | 동작 |
|---|---|
| `(없음)` | GUI 마법사 실행 (이미 설치된 경우 유지보수/삭제 모드) |
| `/S` | 무음 설치 (`config.ini` 유지, UAC/UI 없음) |
| `/uninstall` (`/S` 병용 가능) | 제거 (GUI 또는 무음) |
| `/status` | 읽기 전용 상태 출력 (`key=value`, 파일/키 생성 없음) |
| `/browser <경로\|auto>` | `config.ini` 브라우저 지정/해제 |
| `/ifeo-apply` | 관리자 권한으로 선택형 IFEO 등록 |
| `/ifeo-remove` | 관리자 권한으로 EdgeRedirector 소유 IFEO만 제거 |

- `0`: 성공
- `1`: 런타임 오류 (잘못된 URL, 실행/IO 실패)
- `2`: 사용법 오류 (알 수 없는 플래그, 인자 누락)
- `3`: 구성 경고/비정상 상태 (자기 루프, 기본 브라우저가 Edge, 지정 브라우저 누락 등)
- `4`: 미설치 (`/status`)
- `5`: 관리자 권한 필요 (무음 모드에서 UAC 팝업 대신 반환)
- `6`: 타 도구 IFEO 충돌 감지

## 7. 재현 가능한 빌드 메모
- Windows 기본 `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe` (C# 5 문법) 사용.
- 내장 `csc.exe`는 Roslyn `/deterministic` 스위치를 지원하지 않으므로 PE 타임스탬프/MVID는 빌드 시각에 따라 달라질 수 있다. 대신 고정 `AssemblyVersion("0.1.0.0")`, 명시적 `/reference:`, `/platform:anycpu`, `/optimize+`, `/win32manifest:`로 기능적 재현성을 보장한다.
- 모든 `.cs` 파일은 UTF-8(BOM 포함)으로 저장하여 한국어 리터럴 깨짐을 방지한다.
- 미서명 단일 EXE에서 IFEO 디버거 및 `DebugActiveProcessStop` import는 Defender/SmartScreen 휴리스틱 민감도가 높으므로 IFEO 기능은 기본 비활성(명시적 opt-in)으로 격리했다.

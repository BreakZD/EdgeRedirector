# EdgeRedirector v0.1 아키텍처 결정 기록 (ADR)

## 1. 목적 및 제약
- Windows 11 (Build 26300+ 포함, `UCPD.sys` 및 `UserChoiceLatest` 활성 환경)에서 `microsoft-edge:` 계열 시스템 링크를 **원하는 브라우저**로 안전하게 전달한다.
- **원클릭 스마트 설정(Smart Setup)**: 실행 즉시 PC 상태를 자동 진단하여 6가지 시나리오(`AlreadyActive`, `NoOtherBrowserInstalled`, `EdgeRemovedLockout`, `ConflictReplaceOneClick`, `ReadyOneClickIfeo`, `DirectProtocolReady`)에 맞는 최적 경로를 1화면에서 원클릭으로 실행한다.
- **비상주(Non-Resident)**: 백그라운드 서비스, 트레이 앱, 시작프로그램 등록 없이 1회 설정으로 동작한다.
- **단일 EXE 무의존 배포**: Windows 기본 내장 `.NET Framework 4.x csc.exe` (C# 5 호환)로 빌드한다.
- **영어 기본 + 한국어 실시간 전환**: 커스텀 DPI-안전 모달 다이얼로그를 사용해 OS 로케일 누수 및 영문 모드 내 한글 혼입을 원천 차단한다.

## 2. 실행 흐름

```text
[IFEO 경로 - Edge 설치 환경, 비유럽 Windows 11 권장, 관리자 1회 승인]
Windows -> msedge.exe <args>
  -> HKLM\...\IFEO\msedge.exe\EdgeRedirector (Registry64, UseFilter=1)
  -> C:\Program Files\EdgeRedirector\EdgeRedirector.exe --ifeo <raw args>
  -> Chromium 내부 플래그(--type=, --headless, --from-installer, --app-id= 등) / URL 없음
     -> 신뢰된 msedge.exe 검증 후 DEBUG_ONLY_THIS_PROCESS + DebugSetProcessKillOnExit(FALSE) + DebugActiveProcessStop 패스스루
  -> 리다이렉트 가능 http/https URL -> BrowserResolver -> 기본/지정/폴백 브라우저 실행

[프로토콜 경로 - Edge 미설치 또는 프로토콜 전용 모드, 비관리자]
Windows Shell / Spotlight / Search
  -> HKCU\Software\Classes\microsoft-edge\shell\open\command
  -> %LOCALAPPDATA%\EdgeRedirector\EdgeRedirector.exe --protocol "%1"
  -> UrlExtractor (http/https allowlist) -> BrowserResolver -> CreateProcessW
```

## 3. 시나리오 분류 (`RegistryManager.ClassifyScenario`)
| 시나리오 | 조건 | 기본 동작 |
|---|---|---|
| `AlreadyActive` | 설치됨 && 리다이렉트 활성 | 활성 대시보드 (테스트 / 브라우저 변경 / 완전 제거) |
| `NoOtherBrowserInstalled` | 비-Edge 브라우저 0개 | Chrome 다운로드 / `.exe` 찾기 / 다시 확인 안내 |
| `EdgeRemovedLockout` | Edge 미설치 && `MSEdgeHTM` 잠금 | `winget` 자동 Edge 설치 후 IFEO 연속 적용 또는 배경 설정 |
| `ConflictReplaceOneClick` | Edge 설치됨 && 타 도구 IFEO 감지 | 명시적 동의 체크박스 후 `/ifeo-apply /replace` 자동 교체 |
| `ReadyOneClickIfeo` | Edge 설치됨 && 충돌 없음 | 1클릭 HKCU 등록 + 내장 리소스 기반 `Program Files` IFEO 적용 |
| `DirectProtocolReady` | Edge 미설치 && 잠금 없음 | 관리자 권한 없이 즉시 HKCU 등록 |

## 4. 레지스트리 스키마 및 보안 불변식
1. **보호 키 미접촉**: `UserChoice` / `UserChoiceLatest` (`UCPD.sys` 보호 영역) 및 `MSEdgeHTM`은 절대 쓰지 않는다.
2. **명시적 충돌 교체**: 타 도구 IFEO 하위 키(`MSER1..4` 등) 및 루트 `Debugger`는 기본으로 보존(exit `6`)하며, GUI 동의 체크박스 또는 `/ifeo-apply /replace` 명시 지정 시에만 교체한다.
3. **권한 상승 악용 방지**: `HKLM` IFEO에 등록되는 바이너리는 사용자 쓰기 가능 경로(`%LOCALAPPDATA%`)에서 복사하지 않고 승격된 설치 EXE 내부 리소스에서 `C:\Program Files\EdgeRedirector\`로 직접 원자적 추출한다.
4. **엄격한 URL 화이트리스트 & 루프 방지**: `http`/`https`만 허용, 이중 스킴/인자 주입 차단, 최대 2회 퍼센트 디코딩, 5초 TTL `EDGEREDIRECTOR_HOP_TS` 루프 가드, 신뢰된 `msedge.exe`만 패스스루.
5. **완전 제거 순서**: 소유한 `HKLM` IFEO(`EdgeRedirector` 하위 키)를 타 도구 공존 여부와 무관하게 먼저 제거(미승격 시 exit `5`) → 소유권 마커(`EdgeRedirectorOwner`) 일치 HKCU 키 제거 → `SHChangeNotify` → `cmd.exe /d /c` + `%ER_DEL_DIR%` 환경 변수 기반 안전 지연 폴더 삭제.

## 5. CLI 계약 및 종료 코드
| 플래그 | 동작 |
|---|---|
| `(없음)` | GUI 스마트 설정 마법사 (활성 상태면 대시보드) |
| `/lang <en\|ko>` | GUI/CLI 언어 지정 |
| `/S` | 무음 설치 (`config.ini` 유지) |
| `/uninstall [/S]` | 제거 (GUI 또는 무음) |
| `/status` | 읽기 전용 상태 출력 (`scenario=`, `active_method=`, `protocol_redirect_active=` 포함) |
| `/browser <경로\|auto>` | `config.ini` 브라우저 지정/해제 |
| `/ifeo-apply [/replace]` | 관리자 권한 IFEO 등록 (`/replace`는 충돌 교체 동의 시에만 허용) |
| `/ifeo-remove` | 관리자 권한 EdgeRedirector 소유 IFEO 제거 |

- `0`: 성공 / `1`: 런타임 오류 / `2`: 사용법 오류 / `3`: 구성 경고 / `4`: 미설치 / `5`: 권한 필요 / `6`: 타 도구 IFEO 충돌

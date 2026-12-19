# EdgeRedirector

Windows 11에서 `microsoft-edge:`로 고정된 시스템 링크(바탕 화면 Windows 추천 Spotlight, 시작 메뉴 검색, 위젯 등)를 **시스템 기본 브라우저(Chrome, Firefox, Brave, Naver Whale 등)**로 부드럽게 넘겨주는 비상주 단일 EXE 설치 프로그램입니다.

> **English summary:** A zero-dependency, non-resident Windows 11 setup wizard (`EdgeRedirectorSetup.exe`) that registers a safe per-user (`HKCU`) handler for `microsoft-edge:` links and redirects them to your live system default HTTPS browser (resolved dynamically via `AssocQueryStringW`). Includes a beginner-friendly 5-step Korean GUI wizard, guided `ms-settings:defaultapps` fallback for `UCPD`/`UserChoiceLatest` systems, optional conflict-gated Admin IFEO helper, clean uninstall, and CLI automation flags.

## 주요 특징

- **단일 파일 무의존 설치**: 추가 런타임 설치 없이 Windows 내장 `.NET Framework 4.x`만으로 실행됩니다.
- **백그라운드 상주 없음**: 서비스, 트레이 아이콘, 시작프로그램 없이 링크를 클릭할 때만 잠깐 실행됩니다.
- **관리자 권한 불필요(기본 모드)**: 내 계정(`HKCU`) 설정만 안전하게 변경하며 기존 Edge 파일이나 즐겨찾기는 건드리지 않습니다.
- **초보자 친화 5단계 설치 마법사**: 쉬운 한국어 안내, Windows 기본 앱 설정 자동 감지, 검색어 `복사` 버튼, 안전한 테스트 버튼을 제공합니다.
- **보안 검증**: `http` / `https` 스킴만 허용하며 `file:`, `javascript:`, `edge://`, `ms-settings:`, 인자 주입 및 리다이렉트 루프를 차단합니다.
- **깔끔한 제거 / 원복**: `시작 → 설정 → 앱 → 설치된 앱 → EdgeRedirector → 제거`에서 본 프로그램이 만든 설정만 안전하게 삭제합니다.
- **타 도구 충돌 보호**: 이미 `MSEdgeRedirect` 등 다른 도구가 IFEO에 등록된 경우 덮어쓰거나 지우지 않습니다.

## 다운로드 및 사용법

1. [Releases (v0.1)](https://github.com/BreakZD/EdgeRedirector/releases/tag/v0.1)에서 `EdgeRedirectorSetup.exe`를 다운로드합니다.
2. 실행 후 안내에 따라 **다음 → 설치 시작 → 끝내기**를 누릅니다.
3. 만약 Windows가 자동 변경을 보호하고 있다면 4단계 안내에 따라 **윈도우 기본 앱 설정 열기**에서 `EdgeRedirector` → `MICROSOFT-EDGE`를 한 번만 선택해 주세요.

## CLI 옵션 (파워유저 / 자동화)

```powershell
EdgeRedirectorSetup.exe /S                        # 무음 설치 (기존 config.ini 유지)
EdgeRedirectorSetup.exe /status                   # 읽기 전용 상태 확인 (key=value)
EdgeRedirectorSetup.exe /browser "C:\...\chrome.exe"  # 특정 브라우저 지정
EdgeRedirectorSetup.exe /browser auto             # 시스템 기본 브라우저 자동 추적 복귀
EdgeRedirectorSetup.exe /uninstall /S             # 무음 제거
EdgeRedirectorSetup.exe /ifeo-apply               # (선택, 관리자) Edge 설치 환경용 IFEO 등록
EdgeRedirectorSetup.exe /ifeo-remove              # (선택, 관리자) EdgeRedirector 소유 IFEO 제거
```

종료 코드: `0` 성공 · `1` 런타임 오류 · `2` 사용법 오류 · `3` 구성 경고 · `4` 미설치 · `5` 관리자 권한 필요 · `6` 타 도구 IFEO 충돌.

## 직접 빌드 및 테스트

Windows 10/11 기본 내장 `csc.exe`만으로 빌드됩니다 (Visual Studio / .NET SDK 불필요).

```powershell
.\build.ps1   # dist\EdgeRedirectorSetup.exe 생성
.\test.ps1    # 단위 테스트 + CLI 테스트 실행
.\test.ps1 -LiveInstall  # 현재 PC에 실제 설치/검증/제거 라운드트립 테스트 포함
```

## 설계 문서 & 라이선스

- 상세 설계 및 보안 모델: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)
- 변경 이력: [CHANGELOG.md](CHANGELOG.md)
- 라이선스: [MIT](LICENSE)

using System;
using System.Collections.Generic;

namespace EdgeRedirector.Shared
{
    public static class Strings
    {
        private static volatile string _currentLanguage = "en";

        public static string CurrentLanguage
        {
            get { return _currentLanguage; }
            set
            {
                _currentLanguage = string.Equals(value, "ko", StringComparison.OrdinalIgnoreCase) ? "ko" : "en";
            }
        }

        private static readonly Dictionary<string, string> En = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            // Window & Sidebar
            { "win.title", "EdgeRedirector Smart Setup (v{0})" },
            { "sidebar.sub", "1-click Edge link redirector\nNo background service · v{0}" },
            { "sidebar.lang", "Language" },
            { "sidebar.step1", "1. Smart Setup" },
            { "sidebar.step2", "2. Auto Setup" },
            { "sidebar.step3", "3. Test & Finish" },
            { "sidebar.note", "• Detects your PC automatically\n• No background process\n• Easy to uninstall anytime" },

            // Common Buttons
            { "btn.back", "Back" },
            { "btn.next", "Next" },
            { "btn.oneclick", "1-Click Auto Setup" },
            { "btn.finish", "Finish" },
            { "btn.cancel", "Cancel" },
            { "btn.close", "Close" },
            { "btn.uninstall", "Uninstall" },
            { "btn.browse", "Browse..." },
            { "btn.copy", "Copy" },
            { "btn.copied", "Copied" },
            { "btn.ok", "OK" },
            { "btn.yes", "Yes" },
            { "btn.no", "No" },
            { "btn.recheck", "Re-check" },
            { "btn.open_default_apps", "Open Default Apps" },

            // Active methods
            { "method.ifeo", "Windows Edge hook (IFEO)" },
            { "method.protocol", "Windows protocol handler" },
            { "method.none", "Not active yet" },

            // Not installed message when launched with /uninstall
            { "uninstall.not_installed", "EdgeRedirector is not currently installed on this computer." },
            { "uninstall.info_title", "EdgeRedirector" },

            // Step 1: Smart Setup (All scenarios on 1 page)
            { "s1.heading", "1-Click Edge Link Redirect Setup" },
            { "s1.sub", "Automatically detects your Windows 11 setup and picks the best method for you." },

            // Scenario banners
            { "scn.ready_ifeo.title", "Ready for 1-click setup" },
            { "scn.ready_ifeo.body", "Microsoft Edge is installed. Click [1-Click Auto Setup] to save files and connect Edge links with one admin confirmation." },
            { "scn.conflict.title", "Conflict detected: {0}" },
            { "scn.conflict.body", "It can block or conflict with EdgeRedirector. You can replace it automatically in one click below." },
            { "scn.direct.title", "Ready for instant no-admin setup" },
            { "scn.direct.body", "Click [1-Click Auto Setup] to connect Edge links right away without an administrator prompt." },
            { "scn.lockout.title", "Edge removed — Windows 11 blocks links" },
            { "scn.lockout.body", "Outside Europe, Windows 11 hides MICROSOFT-EDGE in Default apps until Edge is present. Auto-install Edge below to unlock 1-click redirection." },
            { "scn.nobrowser.title", "No other browser detected yet" },
            { "scn.nobrowser.body", "Install Chrome, Firefox, or Brave (or browse to a browser .exe) so Edge links have somewhere to open." },
            { "scn.active.title", "EdgeRedirector is already active" },
            { "scn.active.body", "Links are routed to {0} via {1}. You can change browser or re-apply below." },
            { "scn.installed_inactive.prefix", "[Inactive] " },

            // Browser Card
            { "s1.browser_title", "Open Edge links in" },
            { "s1.auto_item", "Auto — {0}" },
            { "s1.auto_item_fallback", "Auto — follow default browser ({0})" },
            { "s1.auto_item_plain", "Auto — follow system default browser" },
            { "s1.edge_default_tip", "Windows default browser is Microsoft Edge. EdgeRedirector will open {0} automatically." },
            { "s1.normal_tip", "Follows your Windows default browser automatically when you change it later." },

            // Dynamic Auto-Action Card
            { "s1.act_ready.title", "What happens when you click [1-Click Auto Setup]" },
            { "s1.act_ready.body", "1. Saves the lightweight redirector to your account and Program Files.\n2. Connects Microsoft Edge links so Spotlight, Start search, and Widgets open in {0}.\n3. Runs zero background processes — easy to uninstall anytime." },
            { "s1.act_conflict.title", "Automatic conflict switch" },
            { "s1.act_conflict.body", "{0} is currently hooked into Microsoft Edge. Keeping two tools active can cause loops or blocked links. Check below to switch cleanly to EdgeRedirector." },
            { "s1.act_conflict.chk", "Replace existing {0} hook with EdgeRedirector (Recommended)" },
            { "s1.act_conflict.unchecked_note", "If unchecked, setup will only register your account handler and show manual Default apps steps." },
            { "s1.act_direct.title", "Simple account-only setup" },
            { "s1.act_direct.body", "1. Saves the lightweight redirector to your account folder.\n2. Connects microsoft-edge: links straight to {0}.\n3. No administrator prompt needed." },
            { "s1.act_lockout.title", "Fix in one click" },
            { "s1.act_lockout.body", "Reinstalling Microsoft Edge does NOT mean you have to use it. Once present, EdgeRedirector automatically hooks it so links open in {0}. Or disable Desktop Spotlight wallpaper." },
            { "s1.act_lockout.btn_winget", "Auto-install Edge & Set Up" },
            { "s1.act_lockout.btn_download", "Download Edge" },
            { "s1.act_lockout.btn_bg", "Spotlight Settings" },
            { "s1.act_nobrowser.title", "Pick or install a browser first" },
            { "s1.act_nobrowser.body", "EdgeRedirector cannot redirect links back into Microsoft Edge. Install Google Chrome or select another browser executable to continue." },
            { "s1.act_nobrowser.btn_chrome", "Download Google Chrome" },

            // Collapsible options
            { "s1.opts_show", "▶ Options" },
            { "s1.opts_hide", "▼ Options" },
            { "s1.opt_holo", "Also redirect microsoft-edge-holographic: (VR / mixed-reality) links" },
            { "s1.opt_protocol_only", "Protocol-only mode (no admin prompt — for Europe/EEA Default apps)" },

            // Browser dialogs
            { "w2.browse_title", "Select a browser executable (.exe)" },
            { "w2.browse_filter", "Executable files (*.exe)|*.exe" },
            { "w2.blocked_msg", "You cannot select Edge or EdgeRedirector itself.\nPlease choose another browser such as Chrome, Firefox, or Brave." },
            { "w2.blocked_title", "Please choose another browser" },
            { "w2.need_browser_msg", "No valid browser is selected.\nPick one from the list or click [Browse...]." },
            { "w2.need_browser_title", "Browser required" },
            { "s1.edge_open_fail", "Could not open the download page automatically. Please visit https://www.microsoft.com/edge in your browser." },
            { "s1.chrome_open_fail", "Could not open the download page automatically. Please visit https://www.google.com/chrome in your browser." },

            // Step 2: Auto Apply
            { "a2.heading_running", "Setting up automatically..." },
            { "a2.heading_action", "One quick step needed" },
            { "a2.log_start", "Starting 1-click automatic setup..." },
            { "a2.log_ifeo_prompt", "Requesting one-time administrator confirmation to connect Edge links..." },
            { "a2.log_ifeo_replace_prompt", "Requesting administrator confirmation to replace existing hook and connect Edge links..." },
            { "a2.log_ifeo_ok", "Connected via Windows Edge hook (IFEO)!" },
            { "a2.log_ifeo_canceled", "Administrator confirmation was canceled." },
            { "a2.log_ifeo_conflict", "Existing tool was not replaced (code 6)." },
            { "a2.log_ifeo_fail", "Could not apply Edge hook (code {0})." },
            { "a2.log_winget_start", "Installing Microsoft Edge automatically via winget..." },
            { "a2.log_winget_ok", "Microsoft Edge installed. Continuing setup automatically..." },
            { "a2.log_winget_fail", "Automatic Edge installation did not finish (code {0})." },
            { "a2.log_winget_missing", "winget is not available on this computer." },

            // UAC retry card
            { "a2.uac_title", "Administrator approval was canceled" },
            { "a2.uac_body", "Your files are saved, but Windows requires one admin click to activate the Edge hook on non-European Windows 11. Click Retry to finish now, or use the manual Default apps guide." },
            { "a2.uac_retry_btn", "Retry Admin Approval" },
            { "a2.uac_manual_btn", "Use Manual Default Apps Guide" },

            // Winget fail card
            { "a2.winget_fail_title", "Could not auto-install Microsoft Edge" },
            { "a2.winget_fail_body", "Download and install Microsoft Edge manually, then click [Re-check] to continue 1-click setup." },

            // Manual fallback card
            { "a2.manual_title", "Finish in Windows Default apps (optional manual method)" },
            { "a2.manual_sub", "Click the button below and select EdgeRedirector for MICROSOFT-EDGE." },
            { "a2.open_settings", "Open Windows Default apps" },
            { "a2.waiting", "Waiting for confirmation..." },
            { "a2.opened_settings", "Settings opened. Follow the 3 steps below." },
            { "a2.step1", "1. Search for \"EdgeRedirector\" in Default apps and click it." },
            { "a2.step2", "2. Find and click \"MICROSOFT-EDGE\" (may be hidden outside Europe)." },
            { "a2.step3", "3. Select \"EdgeRedirector\" and click [Set default]." },
            { "a2.hint", "Status updates automatically when you return here." },
            { "a2.manual_ifeo_btn", "Apply 1-Click Admin Hook Instead" },
            { "a2.auto_detected", "Verified: Windows Default apps is now set to EdgeRedirector!" },
            { "a2.settings_fail", "Could not open Settings automatically.\nPlease open [Start → Settings → Apps → Default apps] and search for EdgeRedirector." },
            { "a2.settings_fail_title", "Default apps guide" },
            { "w4.install_err_log", "A problem occurred: {0}" },
            { "w4.install_err_msg", "A problem occurred while installing.\nPlease try again.\n\nDetails: {0}" },
            { "w4.install_err_title", "EdgeRedirector Setup" },

            // Step 3: Finish & Test
            { "f3.heading_ok", "All set! You're ready to go" },
            { "f3.heading_pending", "Installed — one step remaining" },
            { "f3.status_ok_title", "Active: {0}" },
            { "f3.status_ok_body", "Edge-forced links now open in {0} automatically. Zero background processes running." },
            { "f3.status_pending_title", "Waiting for Windows connection" },
            { "f3.status_pending_body", "Click [Back] to complete the 1-click admin hook or Windows Default apps selection." },
            { "f3.test_title", "Quick test" },
            { "f3.test_btn", "Test Redirect Now" },
            { "f3.test_expect", "Opens a harmless test page (example.com) using a microsoft-edge: link.\nIf {0} opens instead of Edge, everything is working!" },
            { "f3.edge_tip_text", "Tip: Normal web links still use Microsoft Edge as default browser." },
            { "f3.remove_title", "Easy to uninstall anytime" },
            { "f3.remove_path", "Start → Settings → Apps → Installed apps → EdgeRedirector → Uninstall" },
            { "w5.test_fail", "Could not open the test link. Please go back and check your settings.\n\nDetails: {0}" },
            { "w5.test_fail_title", "Action needed" },
            { "w5.test_not_connected", "Edge links are not connected to EdgeRedirector yet.\n\nReturn to Step 1 to finish 1-click setup?" },
            { "w5.test_edge_removed_lockout", "Windows 11 currently blocks MICROSOFT-EDGE links (error 1155) because Microsoft Edge is uninstalled.\n\nReturn to Step 1 to auto-install Edge and apply the 1-click hook." },

            // Errors & tools
            { "tool.other_redirector", "Another redirect tool" },
            { "err.inspect_failed", "Check failed ({0})" },
            { "err.no_association", "Windows still has MICROSOFT-EDGE linked to a missing Edge entry (error 1155)." },
            { "err.no_association_edge_installed", "Windows still has MICROSOFT-EDGE linked to Edge (error 1155)." },
            { "err.canceled", "The operation was canceled." },
            { "err.win32_code", "Windows error code {0}." },

            // Maintenance (Active Dashboard) & Uninstall
            { "maint.heading_active", "EdgeRedirector is Active" },
            { "maint.heading_uninstall", "Confirm EdgeRedirector removal" },
            { "maint.status_line", "Target browser: {0}\nActive method: {1}" },
            { "maint.test_btn", "Test Redirect Now" },
            { "maint.repair_btn", "Change Browser / Re-apply" },
            { "maint.repair_desc", "Open Smart Setup to pick a different browser, adjust options, or re-run auto setup." },
            { "maint.remove_btn", "Uninstall Completely" },
            { "maint.remove_desc", "Removes program files, registry entries, and Edge hook cleanly." },
            { "maint.confirm_msg", "Remove EdgeRedirector and the link settings it created?\n(Your browser, bookmarks, and Windows system files will not be touched.)" },
            { "maint.confirm_title", "Confirm uninstall" },
            { "uninst.heading_running", "Removing EdgeRedirector..." },
            { "uninst.heading_done", "Uninstall complete" },
            { "uninst.heading_fail", "Could not finish uninstall" },
            { "uninst.fail_log", "Administrator permission is required or another error occurred. (Code {0})" },

            // SetupEngine log messages
            { "eng.saving_files", "Saving program files..." },
            { "eng.keep_config", "Keeping your existing browser configuration (config.ini)." },
            { "eng.saved_config", "Saved your browser preference." },
            { "eng.registering", "Registering per-user link handler..." },
            { "eng.done_auto", "Verified: Edge links now route through EdgeRedirector." },
            { "eng.done_manual", "Registered per-user handler." },
            { "eng.ifeo_remove_fail", "Could not remove IFEO entry: {0}" },
            { "eng.ifeo_removed", "Removed EdgeRedirector Edge hook (IFEO) entry." },
            { "eng.unregistering", "Removing per-user link handler settings..." },
            { "eng.removed_none", "Uninstall complete." },
            { "eng.removed_delayed", "Files and settings removed. (The folder will be cleaned up in a moment.)" },
            { "eng.removed_all", "All files and settings have been cleanly removed." },
            { "eng.res_missing", "Embedded EdgeRedirector.exe resource was not found." },
            { "browser.default_fallback", "Default browser (none detected)" }
        };

        private static readonly Dictionary<string, string> Ko = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            // Window & Sidebar
            { "win.title", "EdgeRedirector 스마트 설정 (v{0})" },
            { "sidebar.sub", "원클릭 엣지 링크 리다이렉터\n백그라운드 상주 없음 · v{0}" },
            { "sidebar.lang", "언어 (Language)" },
            { "sidebar.step1", "1. 스마트 설정" },
            { "sidebar.step2", "2. 자동 적용" },
            { "sidebar.step3", "3. 테스트 및 완료" },
            { "sidebar.note", "• 내 PC 환경을 자동으로 분석해요\n• 백그라운드 상주 없음\n• 언제든 깨끗하게 삭제 가능" },

            // Common Buttons
            { "btn.back", "이전" },
            { "btn.next", "다음" },
            { "btn.oneclick", "원클릭 자동 설정" },
            { "btn.finish", "끝내기" },
            { "btn.cancel", "취소" },
            { "btn.close", "닫기" },
            { "btn.uninstall", "제거" },
            { "btn.browse", "찾아보기..." },
            { "btn.copy", "복사" },
            { "btn.copied", "복사됨" },
            { "btn.ok", "확인" },
            { "btn.yes", "예" },
            { "btn.no", "아니오" },
            { "btn.recheck", "다시 확인" },
            { "btn.open_default_apps", "기본 앱 열기" },

            // Active methods
            { "method.ifeo", "Windows 엣지 연결 훅 (IFEO)" },
            { "method.protocol", "Windows 프로토콜 핸들러" },
            { "method.none", "아직 활성화되지 않음" },

            // Not installed message when launched with /uninstall
            { "uninstall.not_installed", "현재 이 컴퓨터에 EdgeRedirector가 설치되어 있지 않아요." },
            { "uninstall.info_title", "EdgeRedirector 안내" },

            // Step 1: Smart Setup (All scenarios on 1 page)
            { "s1.heading", "원클릭 엣지 링크 리다이렉트 설정" },
            { "s1.sub", "Windows 11 환경을 자동으로 확인해 가장 확실한 방법으로 한 번에 설정해요." },

            // Scenario banners
            { "scn.ready_ifeo.title", "원클릭 자동 설정 준비 완료" },
            { "scn.ready_ifeo.body", "Edge가 설치되어 있어요. [원클릭 자동 설정]을 누르면 관리자 확인 한 번으로 모든 연결을 자동으로 끝내요." },
            { "scn.conflict.title", "충돌 프로그램 감지: {0}" },
            { "scn.conflict.body", "서로 충돌해 링크가 막힐 수 있어요. 아래 옵션으로 한 번에 EdgeRedirector로 교체할 수 있어요." },
            { "scn.direct.title", "관리자 권한 없이 바로 설정 가능" },
            { "scn.direct.body", "[원클릭 자동 설정]을 누르면 관리자 확인 창 없이 바로 엣지 링크를 연결해요." },
            { "scn.lockout.title", "엣지 삭제됨 — 링크가 차단되어 있어요" },
            { "scn.lockout.body", "비유럽 Windows 11에서는 엣지가 없으면 기본 앱 목록이 숨겨져요. 아래 버튼으로 Edge를 자동 설치하면 바로 연결돼요." },
            { "scn.nobrowser.title", "다른 브라우저가 아직 감지되지 않았어요" },
            { "scn.nobrowser.body", "엣지 링크를 대신 열어줄 Chrome·Firefox·Brave를 설치하거나 실행 파일(.exe)을 직접 골라주세요." },
            { "scn.active.title", "EdgeRedirector가 이미 정상 작동 중이에요" },
            { "scn.active.body", "{1} 방식으로 {0}에 연결되어 있어요. 아래에서 브라우저를 바꾸거나 다시 적용할 수 있어요." },
            { "scn.installed_inactive.prefix", "[비활성] " },

            // Browser Card
            { "s1.browser_title", "엣지 링크를 열 브라우저" },
            { "s1.auto_item", "자동 — {0}" },
            { "s1.auto_item_fallback", "자동 — 기본 브라우저 따라가기 ({0})" },
            { "s1.auto_item_plain", "자동 — 시스템 기본 브라우저 따라가기" },
            { "s1.edge_default_tip", "현재 Windows 기본 브라우저가 엣지예요. EdgeRedirector가 자동으로 {0}에서 열어드려요." },
            { "s1.normal_tip", "나중에 Windows 기본 브라우저를 바꾸면 자동으로 따라가요." },

            // Dynamic Auto-Action Card
            { "s1.act_ready.title", "[원클릭 자동 설정]을 누르면 진행되는 일" },
            { "s1.act_ready.body", "1. 가벼운 리다이렉터 파일을 내 계정과 Program Files에 저장해요.\n2. 바탕 화면 추천·시작 검색·위젯 링크가 {0}에서 열리도록 연결해요.\n3. 백그라운드 상주 없이 동작하며, 언제든 깨끗하게 지울 수 있어요." },
            { "s1.act_conflict.title", "충돌 프로그램 자동 교체" },
            { "s1.act_conflict.body", "현재 {0} 프로그램이 Edge에 연결되어 있어요. 두 프로그램이 같이 있으면 링크가 막히거나 맴돌 수 있어요. 아래에 체크하면 깨끗하게 EdgeRedirector로 바꿔요." },
            { "s1.act_conflict.chk", "기존 {0} 연결을 EdgeRedirector로 자동 교체 (추천)" },
            { "s1.act_conflict.unchecked_note", "체크를 해제하면 내 계정용 핸들러만 등록하고 수동 기본 앱 안내로 넘어갑니다." },
            { "s1.act_direct.title", "간단 계정 전용 설정" },
            { "s1.act_direct.body", "1. 가벼운 리다이렉터 파일을 내 계정 폴더에 저장해요.\n2. microsoft-edge: 링크를 {0}로 바로 연결해요.\n3. 관리자 권한 확인 창이 뜨지 않아요." },
            { "s1.act_lockout.title", "한 번에 해결하기" },
            { "s1.act_lockout.body", "Edge를 다시 설치해도 직접 쓸 필요는 없어요. 설치만 되면 EdgeRedirector가 자동으로 연결해 링크를 {0}에서 열어드려요. 또는 배경 화면 'Windows 추천'을 끄셔도 돼요." },
            { "s1.act_lockout.btn_winget", "Edge 자동 설치 후 설정" },
            { "s1.act_lockout.btn_download", "Edge 다운로드" },
            { "s1.act_lockout.btn_bg", "배경 설정 열기" },
            { "s1.act_nobrowser.title", "먼저 브라우저를 설치하거나 골라주세요" },
            { "s1.act_nobrowser.body", "Edge로 다시 연결하면 무한 반복이 생기므로 다른 브라우저가 꼭 필요해요. Google Chrome을 설치하거나 .exe 파일을 직접 선택해 주세요." },
            { "s1.act_nobrowser.btn_chrome", "Google Chrome 다운로드" },

            // Collapsible options
            { "s1.opts_show", "▶ 고급 옵션" },
            { "s1.opts_hide", "▼ 고급 옵션" },
            { "s1.opt_holo", "microsoft-edge-holographic: (VR·혼합 현실) 링크도 함께 넘겨주기" },
            { "s1.opt_protocol_only", "프로토콜 전용 모드 (관리자 확인 없음 — 유럽/수동 기본 앱용)" },

            // Browser dialogs
            { "w2.browse_title", "사용할 브라우저 실행 파일(.exe)을 골라주세요" },
            { "w2.browse_filter", "실행 파일 (*.exe)|*.exe" },
            { "w2.blocked_msg", "엣지나 EdgeRedirector 자신은 선택할 수 없어요.\n크롬, 파이어폭스, 웨일 같은 다른 브라우저를 골라주세요." },
            { "w2.blocked_title", "다시 선택해 주세요" },
            { "w2.need_browser_msg", "사용할 브라우저가 선택되지 않았어요.\n목록에서 고르거나 [찾아보기...] 버튼으로 선택해 주세요." },
            { "w2.need_browser_title", "브라우저 선택 필요" },
            { "s1.edge_open_fail", "다운로드 페이지를 자동으로 열지 못했어요. 브라우저에서 https://www.microsoft.com/edge 를 열어주세요." },
            { "s1.chrome_open_fail", "다운로드 페이지를 자동으로 열지 못했어요. 브라우저에서 https://www.google.com/chrome 를 열어주세요." },

            // Step 2: Auto Apply
            { "a2.heading_running", "자동으로 설정하는 중..." },
            { "a2.heading_action", "한 단계만 더 확인해 주세요" },
            { "a2.log_start", "원클릭 자동 설정을 시작합니다..." },
            { "a2.log_ifeo_prompt", "엣지 링크 연결을 위해 관리자 권한 확인을 요청하는 중..." },
            { "a2.log_ifeo_replace_prompt", "기존 연결을 교체하고 EdgeRedirector를 적용하기 위해 관리자 권한 확인을 요청하는 중..." },
            { "a2.log_ifeo_ok", "Windows 엣지 연결 훅(IFEO) 적용 완료!" },
            { "a2.log_ifeo_canceled", "관리자 권한 확인이 취소되었어요." },
            { "a2.log_ifeo_conflict", "기존 프로그램을 교체하지 않았어요. (코드 6)" },
            { "a2.log_ifeo_fail", "엣지 연결 훅 적용에 실패했어요. (코드 {0})" },
            { "a2.log_winget_start", "winget으로 Microsoft Edge를 자동 설치하는 중..." },
            { "a2.log_winget_ok", "Microsoft Edge 설치 완료! 이어서 자동으로 설정할게요..." },
            { "a2.log_winget_fail", "Microsoft Edge 자동 설치가 완료되지 않았어요. (코드 {0})" },
            { "a2.log_winget_missing", "이 컴퓨터에서는 winget을 찾을 수 없어요." },

            // UAC retry card
            { "a2.uac_title", "관리자 권한 확인이 취소되었어요" },
            { "a2.uac_body", "프로그램 파일은 저장됐지만, 비유럽 Windows 11에서 엣지 연결 훅을 적용하려면 관리자 확인을 한 번 눌러주셔야 해요. 다시 시도하거나 수동 기본 앱 안내를 볼 수 있어요." },
            { "a2.uac_retry_btn", "관리자 확인 다시 시도" },
            { "a2.uac_manual_btn", "수동 기본 앱 안내 보기" },

            // Winget fail card
            { "a2.winget_fail_title", "Microsoft Edge 자동 설치를 마치지 못했어요" },
            { "a2.winget_fail_body", "Microsoft Edge를 직접 다운로드해 설치한 뒤 [다시 확인]을 누르면 원클릭 설정을 이어서 진행해요." },

            // Manual fallback card
            { "a2.manual_title", "윈도우 기본 앱에서 직접 연결하기 (수동 방식)" },
            { "a2.manual_sub", "아래 버튼으로 설정을 열고 MICROSOFT-EDGE를 EdgeRedirector로 바꿔주세요." },
            { "a2.open_settings", "윈도우 기본 앱 설정 열기" },
            { "a2.waiting", "연결 확인 대기 중..." },
            { "a2.opened_settings", "설정 창을 열었어요. 아래 3단계를 따라 해주세요." },
            { "a2.step1", "1. 검색 칸에 'EdgeRedirector'를 입력하고 누르세요. ([복사] 활용)" },
            { "a2.step2", "2. 목록에서 'MICROSOFT-EDGE'를 찾아 누르세요. (비유럽 지역은 숨겨질 수 있어요)" },
            { "a2.step3", "3. 'EdgeRedirector'를 고른 뒤 [기본값 설정]을 누르세요." },
            { "a2.hint", "이 창으로 다시 돌아오면 자동으로 연결 상태가 확인돼요." },
            { "a2.manual_ifeo_btn", "대신 원클릭 관리자 훅 적용하기" },
            { "a2.auto_detected", "확인 완료: 윈도우 기본 앱 연결이 EdgeRedirector로 바뀌었어요!" },
            { "a2.settings_fail", "설정 창을 자동으로 열지 못했어요.\n[시작 → 설정 → 앱 → 기본 앱]을 직접 열어 EdgeRedirector를 검색해 주세요." },
            { "a2.settings_fail_title", "기본 앱 설정 안내" },
            { "w4.install_err_log", "문제가 발생했습니다: {0}" },
            { "w4.install_err_msg", "설치를 진행하는 중 문제가 발생했어요.\n다시 시도해 주세요.\n\n세부 내용: {0}" },
            { "w4.install_err_title", "EdgeRedirector 설치 안내" },

            // Step 3: Finish & Test
            { "f3.heading_ok", "모두 끝났어요! 바로 사용하시면 돼요" },
            { "f3.heading_pending", "설치 완료 — 연결 확인이 필요해요" },
            { "f3.status_ok_title", "활성화됨: {0}" },
            { "f3.status_ok_body", "이제 엣지로 열리던 링크가 자동으로 {0}에서 열려요. 백그라운드 상주 프로그램도 없어요." },
            { "f3.status_pending_title", "Windows 연결 대기 중" },
            { "f3.status_pending_body", "[이전] 버튼을 눌러 원클릭 관리자 훅 또는 기본 앱 설정을 완료해 주세요." },
            { "f3.test_title", "간단 테스트" },
            { "f3.test_btn", "지금 테스트하기" },
            { "f3.test_expect", "microsoft-edge:로 안전한 테스트 페이지(example.com)를 열어봐요.\n엣지가 아니라 {0}에서 열리면 성공이에요!" },
            { "f3.edge_tip_text", "참고: 일반 웹 링크의 Windows 기본 브라우저는 아직 엣지로 되어 있어요." },
            { "f3.remove_title", "언제든 깨끗하게 제거하기" },
            { "f3.remove_path", "시작 → 설정 → 앱 → 설치된 앱 → EdgeRedirector → 제거" },
            { "w5.test_fail", "테스트 링크를 열지 못했어요. 이전 단계로 돌아가 설정을 한 번 더 확인해 주세요.\n\n세부 내용: {0}" },
            { "w5.test_fail_title", "연결 확인 필요" },
            { "w5.test_not_connected", "아직 엣지 링크가 EdgeRedirector에 연결되지 않았어요.\n\n1단계로 돌아가 원클릭 자동 설정을 완료할까요?" },
            { "w5.test_edge_removed_lockout", "Microsoft Edge가 삭제되어 있어 Windows 11이 MICROSOFT-EDGE 링크 실행을 막고 있어요 (오류 1155).\n\n1단계로 돌아가 Edge 자동 설치 및 원클릭 설정을 진행해 주세요." },

            // Errors & tools
            { "tool.other_redirector", "비슷한 다른 프로그램" },
            { "err.inspect_failed", "검사 실패 ({0})" },
            { "err.no_association", "윈도우의 MICROSOFT-EDGE 연결이 끊어져 있어요 (코드 1155)." },
            { "err.no_association_edge_installed", "윈도우에서 MICROSOFT-EDGE가 아직 엣지로 연결되어 있어요 (코드 1155)." },
            { "err.canceled", "작업이 취소되었어요." },
            { "err.win32_code", "윈도우 오류 코드 {0}." },

            // Maintenance (Active Dashboard) & Uninstall
            { "maint.heading_active", "EdgeRedirector가 정상 작동 중이에요" },
            { "maint.heading_uninstall", "EdgeRedirector 삭제 확인" },
            { "maint.status_line", "대상 브라우저: {0}\n적용 방식: {1}" },
            { "maint.test_btn", "지금 테스트하기" },
            { "maint.repair_btn", "브라우저 변경 / 다시 적용" },
            { "maint.repair_desc", "다른 브라우저로 바꾸거나 옵션을 조정하고 다시 자동 설정할 때 사용하세요." },
            { "maint.remove_btn", "완전히 제거하기" },
            { "maint.remove_desc", "프로그램 파일, 레지스트리 설정, 엣지 연결 훅을 깨끗하게 지워요." },
            { "maint.confirm_msg", "EdgeRedirector와 이 프로그램이 만든 연결 설정을 모두 지울까요?\n(기존 브라우저나 즐겨찾기, 윈도우 파일은 건드리지 않아요.)" },
            { "maint.confirm_title", "EdgeRedirector 삭제 확인" },
            { "uninst.heading_running", "EdgeRedirector를 제거하는 중..." },
            { "uninst.heading_done", "제거가 완료되었어요" },
            { "uninst.heading_fail", "제거를 마치지 못했어요" },
            { "uninst.fail_log", "관리자 권한이 필요하거나 다른 문제가 있습니다. (코드 {0})" },

            // SetupEngine log messages
            { "eng.saving_files", "프로그램 파일을 저장하는 중..." },
            { "eng.keep_config", "기존에 고른 브라우저 설정을 그대로 유지합니다." },
            { "eng.saved_config", "브라우저 선택 설정을 저장했습니다." },
            { "eng.registering", "내 계정 전용 링크 연결 설정을 등록하는 중..." },
            { "eng.done_auto", "자동 연결 확인 완료: 이제 엣지 링크가 EdgeRedirector로 전달됩니다." },
            { "eng.done_manual", "내 계정 전용 핸들러 등록이 완료되었습니다." },
            { "eng.ifeo_remove_fail", "IFEO 제거 실패: {0}" },
            { "eng.ifeo_removed", "EdgeRedirector 엣지 연결 훅(IFEO) 설정을 제거했습니다." },
            { "eng.unregistering", "내 계정 전용 링크 연결 설정을 정리하는 중..." },
            { "eng.removed_none", "제거가 완료되었습니다." },
            { "eng.removed_delayed", "프로그램 파일과 설정을 삭제했습니다. (잠시 후 빈 폴더 자동 정리)" },
            { "eng.removed_all", "모든 파일과 설정이 깨끗하게 삭제되었습니다." },
            { "eng.res_missing", "내장된 EdgeRedirector.exe 리소스를 찾을 수 없습니다." },
            { "browser.default_fallback", "기본 브라우저 (자동 감지 실패)" }
        };

        public static string T(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return string.Empty;
            }

            Dictionary<string, string> table = (_currentLanguage == "ko") ? Ko : En;
            string value;
            if (table.TryGetValue(key, out value))
            {
                return value;
            }

            if (En.TryGetValue(key, out value))
            {
                return value;
            }

            return key;
        }

        public static string F(string key, params object[] args)
        {
            return string.Format(T(key), args);
        }

        public static bool ContainsHangul(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if ((c >= '\uAC00' && c <= '\uD7A3') ||
                    (c >= '\u3130' && c <= '\u318F') ||
                    (c >= '\u1100' && c <= '\u11FF') ||
                    (c >= '\uA960' && c <= '\uA97F') ||
                    (c >= '\uD7B0' && c <= '\uD7FF') ||
                    (c >= '\uFFA0' && c <= '\uFFDC'))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool ValidateNoHangulInEnglish(out string error)
        {
            foreach (KeyValuePair<string, string> kv in En)
            {
                if (ContainsHangul(kv.Value))
                {
                    error = "Hangul leaked into English key '" + kv.Key + "': " + kv.Value;
                    return false;
                }
            }
            error = null;
            return true;
        }

        public static bool ValidateParity(out string error)
        {
            foreach (KeyValuePair<string, string> kv in En)
            {
                if (string.IsNullOrWhiteSpace(kv.Value))
                {
                    error = "Empty English value for key: " + kv.Key;
                    return false;
                }
                string koVal;
                if (!Ko.TryGetValue(kv.Key, out koVal) || string.IsNullOrWhiteSpace(koVal))
                {
                    error = "Missing or empty Korean value for key: " + kv.Key;
                    return false;
                }
            }

            foreach (KeyValuePair<string, string> kv in Ko)
            {
                if (!En.ContainsKey(kv.Key))
                {
                    error = "Extra Korean key missing in English: " + kv.Key;
                    return false;
                }
            }

            error = null;
            return true;
        }
    }
}

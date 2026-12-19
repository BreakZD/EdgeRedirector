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
            { "win.title", "EdgeRedirector Setup Wizard (v{0})" },
            { "sidebar.sub", "Edge links → your browser\nEasy setup helper v{0}" },
            { "sidebar.lang", "Language" },
            { "sidebar.step1", "1. Welcome & Status" },
            { "sidebar.step2", "2. Choose Browser" },
            { "sidebar.step3", "3. Review Summary" },
            { "sidebar.step4", "4. Install & Connect" },
            { "sidebar.step5", "5. Test & Finish" },
            { "sidebar.note", "• No background process\n• Easy to uninstall anytime" },

            // Common Buttons
            { "btn.back", "Back" },
            { "btn.next", "Next" },
            { "btn.install", "Install" },
            { "btn.finish", "Finish" },
            { "btn.cancel", "Cancel" },
            { "btn.close", "Close" },
            { "btn.browse", "Browse..." },
            { "btn.copy", "Copy" },
            { "btn.copied", "Copied" },
            { "btn.ok", "OK" },
            { "btn.yes", "Yes" },
            { "btn.no", "No" },

            // Not installed message when launched with /uninstall
            { "uninstall.not_installed", "EdgeRedirector is not currently installed on this computer." },
            { "uninstall.info_title", "EdgeRedirector" },

            // Step 1: Welcome
            { "w1.heading", "Welcome to EdgeRedirector Setup" },
            { "w1.body", "You don't need to remove Microsoft Edge. This helper redirects links that Windows forces into Edge (Desktop Spotlight, Start menu search, Widgets, etc.) straight to your preferred browser.\nIn Windows Default apps, it appears as 'EdgeRedirector'." },
            { "w1.card_title", "Current Computer Status" },
            { "w1.row.browser", "Default browser" },
            { "w1.row.edge", "Microsoft Edge" },
            { "w1.row.link", "Edge-only links" },
            { "w1.row.conflict", "Similar tools" },
            { "w1.edge.installed", "Installed (no need to remove it)" },
            { "w1.edge.missing", "Not installed (ready to connect right away)" },
            { "w1.link.connected", "Already connected to EdgeRedirector" },
            { "w1.link.pending_confirm", "Needs one-time confirmation in Windows Default apps" },
            { "w1.link.edge_removed_lockout", "Blocked by Windows 11 because Edge was removed" },
            { "w1.link.edge", "Currently opens in Edge → Setup will fix this" },
            { "w1.link.none", "No app assigned → Setup will fix this" },
            { "w1.conflict.yes", "{0} is already active. We recommend keeping only one enabled." },
            { "w1.conflict.no", "None detected (safe to proceed)" },
            { "w1.footer", "Click [Next] below to continue. No background service runs after this one-time setup." },

            // Step 2: Browser Select
            { "w2.heading", "Which browser should open links?" },
            { "w2.body", "Choose which browser receives links that Windows tries to open in Edge." },
            { "w2.auto_title", "Use my system default browser (Recommended)" },
            { "w2.auto_desc_plain", "If you change your Windows default browser later, EdgeRedirector follows automatically." },
            { "w2.auto_desc_with_name", "Current default browser: {0}\nFollows automatically if you change your default browser later." },
            { "w2.custom_title", "Choose a specific browser" },
            { "w2.hint_edge_default", "Note: Your Windows default browser is currently Edge. Please pick Chrome, Firefox, or another browser below." },
            { "w2.hint_no_browsers", "Note: No other browser was detected automatically. Click [Browse...] to select a browser .exe file." },
            { "w2.holo_toggle_show", "▶ More options (usually no need to change)" },
            { "w2.holo_toggle_hide", "▼ More options (usually no need to change)" },
            { "w2.holo_chk", "Also redirect VR / mixed-reality headset links" },
            { "w2.browse_title", "Select a browser executable (.exe)" },
            { "w2.browse_filter", "Executable files (*.exe)|*.exe" },
            { "w2.blocked_msg", "You cannot select Edge or EdgeRedirector itself.\nPlease choose another browser such as Chrome, Firefox, or Brave." },
            { "w2.blocked_title", "Please choose another browser" },
            { "w2.need_browser_msg", "No browser is selected.\nPick one from the list or click [Browse...]." },
            { "w2.need_browser_title", "Browser required" },

            // Step 3: Summary
            { "w3.heading", "Review before installing" },
            { "w3.change_title", "What will change on your PC" },
            { "w3.change_1", "1. Saves a small helper file inside your user account folder." },
            { "w3.change_2", "2. Connects Edge-forced links to open through this helper." },
            { "w3.target_browser", "Target browser: {0}" },
            { "w3.holo_on", "• VR / mixed-reality links will also be redirected." },
            { "w3.holo_off", "• Only standard Edge links will be redirected." },
            { "w3.safe_title", "Safe and easy to undo" },
            { "w3.safe_body", "• No administrator rights needed — only updates your own account.\n• Does not touch Edge files, bookmarks, or Windows system files.\n• You can cleanly remove it anytime from Windows Installed apps." },
            { "w3.footer", "Click [Install] below when you are ready." },

            // Step 4: Install & Verify
            { "w4.heading", "Installing and checking connection" },
            { "w4.ok_title", "All set!" },
            { "w4.ok_body", "Links that used to open in Edge will now automatically open in {0}.\nClick [Next] below to run a quick test." },
            { "w4.manual_title", "Windows is asking you to confirm this choice once" },
            { "w4.manual_sub", "This is not an error. Click the button below and finish in 3 quick clicks." },
            { "w4.open_settings", "Open Windows Default apps" },
            { "w4.waiting", "Waiting for confirmation..." },
            { "w4.opened_settings", "Settings opened. Follow the 3 steps below." },
            { "w4.step1", "1. In the top search box, type \"EdgeRedirector\" and click the result." },
            { "w4.step2", "2. In the list, find and click \"MICROSOFT-EDGE\"." },
            { "w4.step3", "3. Select \"EdgeRedirector\" (instead of Edge) and click [Set default]." },
            { "w4.hint", "When you return to this window, connection status updates automatically." },
            { "w4.auto_detected", "Verified: Windows Default apps is now set to EdgeRedirector!" },
            { "w4.settings_fail", "Could not open Settings automatically.\nPlease open [Start → Settings → Apps → Default apps] and search for EdgeRedirector." },
            { "w4.settings_fail_title", "Default apps guide" },
            { "w4.ifeo_toggle_show", "▶ Only if the 3 steps above still open Edge" },
            { "w4.ifeo_toggle_hide", "▼ Only if the 3 steps above still open Edge" },
            { "w4.ifeo_desc", "Usually not needed. Try the 3 steps above first. (Requires Admin)" },
            { "w4.ifeo_btn", "Apply forced redirect" },
            { "w4.lockout_title", "Windows 11 blocks microsoft-edge links when Edge is removed" },
            { "w4.lockout_body", "Outside Europe, Windows 11 hides MICROSOFT-EDGE in Default apps and blocks user-level redirects until Microsoft Edge is present.\n\nTo make Spotlight / Search links open in {0}:\n1. Reinstall Microsoft Edge (you don't need to use it).\n2. Re-run EdgeRedirector and click [Apply forced redirect] in Step 4.\n\nOr, if you only want to stop Desktop Spotlight errors, switch your wallpaper away from Windows Spotlight." },
            { "w4.btn_download_edge", "Download Microsoft Edge" },
            { "w4.btn_bg_settings", "Open Background settings" },
            { "w4.edge_open_fail", "Could not open the download page automatically. Please visit https://www.microsoft.com/edge in your browser." },
            { "w4.ifeo_conflict_msg", "Another redirect tool ({0}) is already active.\nEdgeRedirector did not overwrite it to avoid conflicts." },
            { "w4.ifeo_conflict_title", "Another tool detected" },
            { "w4.ifeo_canceled", "Administrator prompt was canceled." },
            { "w4.ifeo_ok_log", "Forced redirect (IFEO) applied." },
            { "w4.ifeo_ok_msg", "Forced redirect has been applied." },
            { "w4.ifeo_fail_msg", "Could not apply forced redirect. (Code {0})" },
            { "w4.ifeo_conflict_code6", "Another redirect tool was detected, so nothing was changed." },
            { "w4.install_err_log", "A problem occurred: {0}" },
            { "w4.install_err_msg", "A problem occurred while installing.\nPlease try again.\n\nDetails: {0}" },
            { "w4.install_err_title", "EdgeRedirector Setup" },

            // Step 5: Finish
            { "w5.heading", "Almost done! Try a quick test" },
            { "w5.status_ok", "EdgeRedirector is installed and connected. Links will open in {0}." },
            { "w5.status_pending", "Installed, but Windows Default apps still needs confirmation. If Edge opens, go back to Step 4 and follow the 3 steps." },
            { "w5.test_title", "Test redirect" },
            { "w5.test_btn", "Test redirect now" },
            { "w5.test_expect", "• If {0} opens instead of Edge, you're all set!\n• Opens a harmless test page (example.com).\n• If Edge opens instead, click [Back] to double-check Step 4." },
            { "w5.remove_title", "How to uninstall later" },
            { "w5.remove_path", "Start → Settings → Apps → Installed apps → EdgeRedirector → Uninstall" },
            { "w5.footer", "Click [Finish] below to close this wizard." },
            { "w5.test_fail", "Could not open the test link. Please go back and check your settings.\n\nDetails: {0}" },
            { "w5.test_fail_title", "Action needed" },
            { "w5.test_not_connected", "MICROSOFT-EDGE links are not connected to EdgeRedirector yet.\n\nOpen Windows Default apps now and return to Step 4 for the 3-step guide?" },
            { "w5.test_edge_removed_lockout", "Windows 11 currently blocks MICROSOFT-EDGE links (error 1155) because Microsoft Edge is uninstalled.\n\nReinstall Edge and apply Step 4 forced redirect so links open in your default browser, or disable Windows Spotlight in Background settings." },
            { "tool.other_redirector", "Another redirect tool" },
            { "err.inspect_failed", "Check failed ({0})" },
            { "err.no_association", "Windows still has MICROSOFT-EDGE linked to the old/removed Edge entry (error 1155).\nPlease go back to Step 4, open Windows Default apps, and select EdgeRedirector for MICROSOFT-EDGE." },
            { "err.no_association_edge_installed", "Windows still has MICROSOFT-EDGE linked to Edge (error 1155).\nPlease go back to Step 4, open Windows Default apps, and select EdgeRedirector for MICROSOFT-EDGE." },
            { "err.canceled", "The operation was canceled." },
            { "err.win32_code", "Windows error code {0}." },

            // Maintenance & Uninstall
            { "maint.heading_installed", "EdgeRedirector is already installed" },
            { "maint.heading_uninstall", "Confirm EdgeRedirector removal" },
            { "maint.sub", "Choose what you would like to do." },
            { "maint.repair_btn", "Change settings / Repair" },
            { "maint.repair_desc", "Use this to change browsers or reconnect if Edge starts opening again." },
            { "maint.remove_btn", "Completely uninstall & revert" },
            { "maint.remove_desc", "Deletes the app and restores your previous link behavior." },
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
            { "eng.done_manual", "Registered: Select EdgeRedirector in Windows Settings to finish." },
            { "eng.ifeo_remove_fail", "Could not remove IFEO entry: {0}" },
            { "eng.ifeo_removed", "Removed optional forced redirect (IFEO) entry." },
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
            { "win.title", "EdgeRedirector 설정 마법사 (v{0})" },
            { "sidebar.sub", "엣지 링크 → 기본 브라우저\n간편 설정 도우미 v{0}" },
            { "sidebar.lang", "언어 (Language)" },
            { "sidebar.step1", "1. 시작 및 상태 확인" },
            { "sidebar.step2", "2. 브라우저 선택" },
            { "sidebar.step3", "3. 설치 전 확인" },
            { "sidebar.step4", "4. 설치 및 연결" },
            { "sidebar.step5", "5. 확인 및 마무리" },
            { "sidebar.note", "• 백그라운드 상주 없음\n• 언제든 깨끗하게 삭제 가능" },

            // Common Buttons
            { "btn.back", "이전" },
            { "btn.next", "다음" },
            { "btn.install", "설치 시작" },
            { "btn.finish", "끝내기" },
            { "btn.cancel", "취소" },
            { "btn.close", "닫기" },
            { "btn.browse", "찾아보기..." },
            { "btn.copy", "복사" },
            { "btn.copied", "복사됨" },
            { "btn.ok", "확인" },
            { "btn.yes", "예" },
            { "btn.no", "아니오" },

            // Not installed message when launched with /uninstall
            { "uninstall.not_installed", "현재 이 컴퓨터에 EdgeRedirector가 설치되어 있지 않아요." },
            { "uninstall.info_title", "EdgeRedirector 안내" },

            // Step 1: Welcome
            { "w1.heading", "EdgeRedirector 설치를 시작해요" },
            { "w1.body", "엣지 브라우저를 지우지 않아도 괜찮아요. 바탕 화면 Windows 추천, 시작 메뉴 검색, 위젯처럼 엣지로 열리는 링크만 평소 쓰는 브라우저로 바로 연결해 드려요.\n윈도우 기본 앱 목록에서는 'EdgeRedirector'로 표시돼요." },
            { "w1.card_title", "지금 컴퓨터 상태 미리 보기" },
            { "w1.row.browser", "기본 브라우저" },
            { "w1.row.edge", "엣지 브라우저" },
            { "w1.row.link", "엣지 전용 링크" },
            { "w1.row.conflict", "비슷한 프로그램" },
            { "w1.edge.installed", "설치됨 (지우지 않아도 괜찮아요)" },
            { "w1.edge.missing", "설치되어 있지 않음 (바로 연결할 수 있어요)" },
            { "w1.link.connected", "이미 EdgeRedirector로 연결되어 있어요" },
            { "w1.link.pending_confirm", "설치 후 윈도우 기본 앱에서 한 번만 선택하면 연결돼요" },
            { "w1.link.edge_removed_lockout", "엣지가 삭제되어 윈도우 11에서 링크가 막혀 있어요" },
            { "w1.link.edge", "현재 엣지로 열림 → 바꾸면 해결돼요" },
            { "w1.link.none", "연결된 프로그램 없음 → 이 설정으로 해결돼요" },
            { "w1.conflict.yes", "{0} 설정이 이미 적용되어 있어요. 둘 중 하나만 쓰는 걸 추천해요." },
            { "w1.conflict.no", "없음 (안심하고 진행하셔도 돼요)" },
            { "w1.footer", "계속 진행하려면 아래 [다음] 버튼을 눌러주세요.\n백그라운드 상주 없이 한 번만 설정하면 끝나요." },

            // Step 2: Browser Select
            { "w2.heading", "어떤 브라우저로 열까요?" },
            { "w2.body", "엣지로 고정된 링크를 눌렀을 때 어느 브라우저로 넘겨줄지 선택해 주세요." },
            { "w2.auto_title", "평소 쓰는 기본 브라우저로 열기 (추천)" },
            { "w2.auto_desc_plain", "나중에 윈도우에서 기본 브라우저를 바꾸면 이 프로그램도 자동으로 따라갑니다." },
            { "w2.auto_desc_with_name", "현재 기본 브라우저: {0}\n나중에 기본 브라우저를 바꾸면 자동으로 따라갑니다." },
            { "w2.custom_title", "다른 브라우저를 직접 고르기" },
            { "w2.hint_edge_default", "안내: 지금 윈도우 기본 브라우저가 엣지로 되어 있어요. 크롬 등 다른 브라우저를 직접 고르시면 바로 동작합니다." },
            { "w2.hint_no_browsers", "안내: 다른 브라우저를 자동으로 찾지 못했어요. [찾아보기...] 버튼으로 브라우저 파일을 골라주세요." },
            { "w2.holo_toggle_show", "▶ 기타 선택 항목 보기 (보통은 바꿀 필요 없어요)" },
            { "w2.holo_toggle_hide", "▼ 기타 선택 항목 접기 (보통은 바꿀 필요 없어요)" },
            { "w2.holo_chk", "VR·혼합 현실 기기용 링크도 함께 넘겨주기" },
            { "w2.browse_title", "사용할 브라우저 실행 파일(.exe)을 골라주세요" },
            { "w2.browse_filter", "실행 파일 (*.exe)|*.exe" },
            { "w2.blocked_msg", "엣지나 EdgeRedirector 자신은 선택할 수 없어요.\n크롬, 파이어폭스, 웨일 같은 다른 브라우저를 골라주세요." },
            { "w2.blocked_title", "다시 선택해 주세요" },
            { "w2.need_browser_msg", "사용할 브라우저가 선택되지 않았어요.\n목록에서 고르거나 [찾아보기...] 버튼으로 선택해 주세요." },
            { "w2.need_browser_title", "브라우저 선택 필요" },

            // Step 3: Summary
            { "w3.heading", "설치 전 내용을 확인해 주세요" },
            { "w3.change_title", "내 컴퓨터에서 바뀌는 내용" },
            { "w3.change_1", "1. 이 프로그램 파일이 내 계정 폴더에 작게 저장돼요." },
            { "w3.change_2", "2. 엣지로 고정된 링크를 이 프로그램이 먼저 받도록 연결해요." },
            { "w3.target_browser", "열릴 브라우저: {0}" },
            { "w3.holo_on", "• VR·혼합 현실 기기용 링크도 함께 연결해요." },
            { "w3.holo_off", "• 기본 엣지 링크만 연결해요." },
            { "w3.safe_title", "안심하고 진행하셔도 돼요" },
            { "w3.safe_body", "• 관리자 권한 없이 내 계정에서만 안전하게 바뀌어요.\n• 기존 엣지 브라우저나 즐겨찾기, 윈도우 파일은 건드리지 않아요.\n• 마음에 안 들면 언제든지 '설치된 앱'에서 깨끗하게 지울 수 있어요." },
            { "w3.footer", "준비가 되셨다면 아래 [설치 시작] 버튼을 눌러주세요." },

            // Step 4: Install & Verify
            { "w4.heading", "설치 및 연결 확인" },
            { "w4.ok_title", "설정이 끝났어요!" },
            { "w4.ok_body", "이제 엣지로 열리던 링크가 자동으로 {0}에서 열려요.\n아래 [다음] 버튼을 눌러 잘 열리는지 한 번만 확인해 보세요." },
            { "w4.manual_title", "윈도우가 직접 한 번만 선택하도록 요청하고 있어요" },
            { "w4.manual_sub", "오류가 아니에요. 아래 버튼으로 열린 창에서 3번만 눌러주시면 끝나요." },
            { "w4.open_settings", "윈도우 기본 앱 설정 열기" },
            { "w4.waiting", "연결 확인 대기 중..." },
            { "w4.opened_settings", "설정 창을 열었어요. 아래 3단계를 따라 해주세요." },
            { "w4.step1", "1. 검색 칸에 'EdgeRedirector'를 입력하고 누르세요. ([복사] 활용)" },
            { "w4.step2", "2. 목록에서 'MICROSOFT-EDGE'를 찾아 누르세요." },
            { "w4.step3", "3. 기존 항목 대신 'EdgeRedirector'를 고른 뒤 [기본값 설정]을 누르세요." },
            { "w4.hint", "설정을 끝내고 이 창으로 다시 돌아오면 자동으로 확인돼요." },
            { "w4.auto_detected", "확인 완료: 윈도우 기본 앱 연결이 EdgeRedirector로 바뀌었어요!" },
            { "w4.settings_fail", "설정 창을 자동으로 열지 못했어요.\n[시작 → 설정 → 앱 → 기본 앱]을 직접 열어 EdgeRedirector를 검색해 주세요." },
            { "w4.settings_fail_title", "기본 앱 설정 안내" },
            { "w4.ifeo_toggle_show", "▶ 위 3단계 후에도 계속 엣지로 열릴 때만 보기" },
            { "w4.ifeo_toggle_hide", "▼ 위 3단계 후에도 계속 엣지로 열릴 때만 접기" },
            { "w4.ifeo_desc", "보통은 필요 없어요. 위 3단계를 먼저 해보세요.\n(관리자 권한 필요)" },
            { "w4.ifeo_btn", "강제 연결 적용" },
            { "w4.lockout_title", "엣지가 삭제된 윈도우 11에서는 기본 앱으로 바꿀 수 없어요" },
            { "w4.lockout_body", "한국·미국 등 비유럽 Windows 11에서는 기본 앱 목록에서 MICROSOFT-EDGE가 숨겨져 있어, 엣지가 삭제된 상태에서는 어떤 리다이렉터도 바로 연결할 수 없어요.\n\nSpotlight·검색 링크를 {0}에서 열려면:\n1. Microsoft Edge를 다시 설치한 뒤(사용하지 않아도 돼요),\n2. 이 프로그램을 다시 실행해 4단계에서 [강제 연결 적용]을 눌러주세요.\n\n바탕 화면 추천 오류만 없애려면 배경 설정에서 'Windows 추천'을 사진으로 바꾸시면 돼요." },
            { "w4.btn_download_edge", "Microsoft Edge 다운로드" },
            { "w4.btn_bg_settings", "배경 설정 열기" },
            { "w4.edge_open_fail", "다운로드 페이지를 자동으로 열지 못했어요. 브라우저에서 https://www.microsoft.com/edge 를 열어주세요." },
            { "w4.ifeo_conflict_msg", "이미 비슷한 기능을 하는 프로그램({0})이 적용되어 있어요.\n서로 꼬이는 것을 막기 위해 자동으로 덮어쓰지 않았어요." },
            { "w4.ifeo_conflict_title", "다른 프로그램 감지됨" },
            { "w4.ifeo_canceled", "관리자 권한 확인이 취소되었어요." },
            { "w4.ifeo_ok_log", "강제 연결(IFEO) 설정이 적용되었습니다." },
            { "w4.ifeo_ok_msg", "강제 연결 설정이 적용되었어요." },
            { "w4.ifeo_fail_msg", "강제 연결 설정을 적용하지 못했어요. (코드 {0})" },
            { "w4.ifeo_conflict_code6", "비슷한 기능을 하는 프로그램이 감지되어 적용하지 않았어요." },
            { "w4.install_err_log", "문제가 발생했습니다: {0}" },
            { "w4.install_err_msg", "설치를 진행하는 중 문제가 발생했어요.\n다시 시도해 주세요.\n\n세부 내용: {0}" },
            { "w4.install_err_title", "EdgeRedirector 설치 안내" },

            // Step 5: Finish
            { "w5.heading", "거의 다 끝났어요! 한 번 확인해 보세요" },
            { "w5.status_ok", "EdgeRedirector 설치와 연결이 끝났어요. 이제 {0}에서 열려요." },
            { "w5.status_pending", "설치는 끝났지만 윈도우 기본 앱에서 아직 선택되지 않았어요. 4단계로 돌아가 3단계를 따라 해주세요." },
            { "w5.test_title", "작동 확인하기" },
            { "w5.test_btn", "지금 잘 열리는지 눌러서 확인하기" },
            { "w5.test_expect", "• 엣지가 아니라 {0}에서 테스트 페이지(example.com)가 열리면 성공이에요!\n• 안전한 표준 테스트 페이지로, 위험하지 않아요.\n• 만약 엣지가 열렸다면 아래 [이전] 버튼으로 돌아가 다시 확인해 주세요." },
            { "w5.remove_title", "나중에 지우고 싶을 때" },
            { "w5.remove_path", "시작 → 설정 → 앱 → 설치된 앱 → EdgeRedirector → 제거" },
            { "w5.footer", "모든 확인이 끝났으면 아래 [끝내기] 버튼을 눌러 창을 닫아주세요." },
            { "w5.test_fail", "테스트 링크를 열지 못했어요. 이전 단계로 돌아가 설정을 한 번 더 확인해 주세요.\n\n세부 내용: {0}" },
            { "w5.test_fail_title", "연결 확인 필요" },
            { "w5.test_not_connected", "아직 윈도우 기본 앱 설정에서 MICROSOFT-EDGE가 EdgeRedirector로 연결되지 않았어요.\n\n지금 설정 창을 열고 4단계 안내로 돌아갈까요?" },
            { "w5.test_edge_removed_lockout", "Microsoft Edge가 삭제되어 있어 Windows 11이 MICROSOFT-EDGE 링크 실행을 막고 있어요 (오류 1155).\n\nEdge를 다시 설치한 뒤 4단계 [강제 연결 적용]을 누르거나, 배경 설정에서 Windows 추천을 끄시면 해결돼요." },
            { "tool.other_redirector", "비슷한 다른 프로그램" },
            { "err.inspect_failed", "검사 실패 ({0})" },
            { "err.no_association", "윈도우의 MICROSOFT-EDGE 연결이 끊어져 있어요 (코드 1155).\n4단계로 돌아가 [윈도우 기본 앱 설정 열기]에서 EdgeRedirector를 선택해 주세요." },
            { "err.no_association_edge_installed", "윈도우에서 MICROSOFT-EDGE가 아직 엣지로 연결되어 있어요 (코드 1155).\n4단계로 돌아가 [윈도우 기본 앱 설정 열기]에서 EdgeRedirector를 선택해 주세요." },
            { "err.canceled", "작업이 취소되었어요." },
            { "err.win32_code", "윈도우 오류 코드 {0}." },

            // Maintenance & Uninstall
            { "maint.heading_installed", "EdgeRedirector가 이미 설치되어 있어요" },
            { "maint.heading_uninstall", "EdgeRedirector 삭제 확인" },
            { "maint.sub", "원하는 작업을 선택해 주세요." },
            { "maint.repair_btn", "설정 바꾸기 / 다시 연결하기" },
            { "maint.repair_desc", "브라우저를 바꾸거나 다시 엣지로 열릴 때 사용하세요." },
            { "maint.remove_btn", "완전히 지우고 원래대로 돌리기" },
            { "maint.remove_desc", "프로그램 파일과 연결 설정을 삭제하고 설치 전 상태로 되돌려요." },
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
            { "eng.done_manual", "등록 완료: 윈도우 설정에서 한 번만 EdgeRedirector를 선택하면 연결됩니다." },
            { "eng.ifeo_remove_fail", "IFEO 제거 실패: {0}" },
            { "eng.ifeo_removed", "고급 연결(IFEO) 설정을 제거했습니다." },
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

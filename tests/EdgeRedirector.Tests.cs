using System;
using System.Collections.Generic;
using System.IO;
using EdgeRedirector.Shared;

namespace EdgeRedirector.Tests
{
    internal static class Program
    {
        private static int _passed = 0;
        private static int _failed = 0;

        private static int Main(string[] args)
        {
            Console.WriteLine("=== EdgeRedirector Unit Tests ===");

            TestUrlExtractorValid();
            TestUrlExtractorRejected();
            TestIfeoPassthrough();
            TestBrowserResolver();
            TestConfigStoreRoundTrip();
            TestRegistryDiagnosticsReadOnly();
            TestEdgeRedirectorArgParsing();
            TestLocalizationStrings();
            TestBridgeAndLocalFileGuards();
            TestSmartScenarioAndRanking();

            Console.WriteLine();
            Console.WriteLine("Result: " + _passed + " passed, " + _failed + " failed.");
            return (_failed == 0) ? 0 : 1;
        }

        private static void AssertEqual(string name, string expected, string actual)
        {
            if (string.Equals(expected, actual, StringComparison.Ordinal))
            {
                _passed++;
                Console.WriteLine("  [PASS] " + name);
            }
            else
            {
                _failed++;
                Console.WriteLine("  [FAIL] " + name);
                Console.WriteLine("         expected: " + (expected ?? "<null>"));
                Console.WriteLine("         actual  : " + (actual ?? "<null>"));
            }
        }

        private static void AssertTrue(string name, bool condition)
        {
            if (condition)
            {
                _passed++;
                Console.WriteLine("  [PASS] " + name);
            }
            else
            {
                _failed++;
                Console.WriteLine("  [FAIL] " + name);
            }
        }

        private static void TestUrlExtractorValid()
        {
            Console.WriteLine("[Group] UrlExtractor valid inputs");

            AssertEqual(
                "Direct https Spotlight URL",
                "https://www.bing.com/spotlight?spotlightid=DS_SafdarjungsTombIndia&q=Safdarjung+Tomb",
                UrlExtractor.ExtractFromArgs(new string[] { "microsoft-edge:https://www.bing.com/spotlight?spotlightid=DS_SafdarjungsTombIndia&q=Safdarjung+Tomb" }));

            AssertEqual(
                "Direct http URL",
                "http://example.com/path?a=1&b=2#frag",
                UrlExtractor.ExtractFromArgs(new string[] { "microsoft-edge:http://example.com/path?a=1&b=2#frag" }));

            AssertEqual(
                "Double-slash prefix",
                "https://example.com/test?x=1",
                UrlExtractor.ExtractFromArgs(new string[] { "microsoft-edge://https://example.com/test?x=1" }));

            AssertEqual(
                "Triple-slash prefix",
                "https://example.com/triple",
                UrlExtractor.ExtractFromArgs(new string[] { "microsoft-edge:///https://example.com/triple" }));

            AssertEqual(
                "Widgets/Search query with encoded inner ? and Korean",
                "https://www.bing.com/search?q=%ED%95%9C%EA%B8%80&a=1",
                UrlExtractor.ExtractFromArgs(new string[] { "microsoft-edge:?launchContext1=Microsoft.Windows.Search&url=https%3A%2F%2Fwww.bing.com%2Fsearch%3Fq%3D%25ED%2595%259C%25EA%25B8%2580%26a%3D1&ocid=ws" }));

            AssertEqual(
                "Search query with single-encoded Korean",
                "https://www.bing.com/search?q=한글&a=1",
                UrlExtractor.ExtractFromArgs(new string[] { "microsoft-edge:?launchContext1=Search&url=https%3A%2F%2Fwww.bing.com%2Fsearch%3Fq%3D%ED%95%9C%EA%B8%80%26a%3D1&ocid=ws" }));

            AssertEqual(
                "Double-encoded url= parameter",
                "https://example.com/double?a=1",
                UrlExtractor.ExtractFromArgs(new string[] { "microsoft-edge:?url=https%253A%252F%252Fexample.com%252Fdouble%253Fa%253D1" }));

            AssertEqual(
                "Unencoded inner ? and trailing &ocid=",
                "https://www.bing.com/search?q=foo&form=WNSGPH",
                UrlExtractor.ExtractFromArgs(new string[] { "microsoft-edge:?launchContext1=Widget&url=https://www.bing.com/search?q=foo&form=WNSGPH&ocid=winp" }));

            AssertEqual(
                "Holographic prefix",
                "https://example.com/vr",
                UrlExtractor.ExtractFromArgs(new string[] { "microsoft-edge-holographic:https://example.com/vr" }));

            AssertEqual(
                "Bare host with double slash",
                "https://example.com/a?b=1#h",
                UrlExtractor.ExtractFromArgs(new string[] { "microsoft-edge://example.com/a?b=1#h" }));

            AssertEqual(
                "Bare host without slash",
                "https://example.com/hello",
                UrlExtractor.ExtractFromArgs(new string[] { "microsoft-edge:example.com/hello" }));

            AssertEqual(
                "Uppercase scheme preserved path case",
                "https://Example.com/CaseSensitivePath",
                UrlExtractor.ExtractFromArgs(new string[] { "MICROSOFT-EDGE:https://Example.com/CaseSensitivePath" }));

            AssertEqual(
                "IFEO multi-arg array",
                "https://example.com/from-ifeo",
                UrlExtractor.ExtractFromArgs(new string[] { "--ifeo", @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe", "--single-argument", "microsoft-edge:https://example.com/from-ifeo" }));

            AssertEqual(
                "IFEO raw command line with single-argument",
                "https://example.com/raw-arg?x=1",
                UrlExtractor.ExtractFromRawCommandLine("--single-argument microsoft-edge:https://example.com/raw-arg?x=1"));

            AssertEqual(
                "Preserve literal + in URL",
                "https://example.com/search?q=a+b",
                UrlExtractor.ExtractFromArgs(new string[] { "microsoft-edge:?url=https%3A%2F%2Fexample.com%2Fsearch%3Fq%3Da%2Bb" }));

            AssertEqual(
                "Preserve legitimate &source= query parameter",
                "https://example.com/article?id=42&source=newsletter",
                UrlExtractor.ExtractFromArgs(new string[] { "microsoft-edge:?url=https://example.com/article?id=42&source=newsletter&ocid=winp" }));

            AssertEqual(
                "Preserve encoded %22 quote inside search query",
                "https://www.bing.com/search?q=%22hello%22",
                UrlExtractor.ExtractFromArgs(new string[] { "microsoft-edge:?url=https%3A%2F%2Fwww.bing.com%2Fsearch%3Fq%3D%2522hello%2522" }));

            AssertEqual(
                "Trailing backslash encoded safely to %5C",
                "https://example.com/path%5C",
                UrlExtractor.ExtractFromArgs(new string[] { "microsoft-edge:https://example.com/path\\" }));

            AssertEqual(
                "Bare Punycode IDN host",
                "https://example.xn--3e0b707e/test",
                UrlExtractor.ExtractFromArgs(new string[] { "microsoft-edge://example.xn--3e0b707e/test" }));

            AssertEqual(
                "Prefer microsoft-edge: over earlier plain https arg",
                "https://preferred.example/",
                UrlExtractor.ExtractFromArgs(new string[] { "https://decoy.example/", "microsoft-edge:https://preferred.example/" }));

            AssertEqual(
                "Malformed first url= falls through to valid second url=",
                "https://valid.example/ok",
                UrlExtractor.ExtractFromArgs(new string[] { "microsoft-edge:?url=javascript%3Aalert(1)&url=https%3A%2F%2Fvalid.example%2Fok" }));

            AssertEqual(
                "Reject --single-argument payload without falling back to later plain https",
                null,
                UrlExtractor.ExtractFromArgs(new string[] { "--single-argument", "javascript:alert(1)", "https://fallback.example/" }));

            AssertEqual(
                "Standalone --single-argument ignored inside URL text",
                "https://example.com/?x=--single-argument+foo",
                UrlExtractor.ExtractFromRawCommandLine("\"https://example.com/?x=--single-argument+foo\""));
        }

        private static void TestUrlExtractorRejected()
        {
            Console.WriteLine("[Group] UrlExtractor security rejections");

            string[] badInputs = new string[]
            {
                "",
                "   ",
                "microsoft-edge:",
                "microsoft-edge://",
                "microsoft-edge:?spotlightid=DS_OnlyNoUrl",
                "microsoft-edge:file:///C:/Windows/win.ini",
                "microsoft-edge:javascript:alert(1)",
                "microsoft-edge:vbscript:msgbox(1)",
                "microsoft-edge:data:text/html,<script>alert(1)</script>",
                "microsoft-edge:ms-msdt:/id",
                "microsoft-edge:ms-settings:defaultapps",
                "microsoft-edge:edge://settings",
                "microsoft-edge:https://example.com/\" --load-extension=evil",
                "microsoft-edge:https://example.com/\r\nInjected",
                "microsoft-edge:https://example.com/\0Null",
                "microsoft-edge:--remote-debugging-port=9222",
                "microsoft-edge://https://https://evil.com",
                "microsoft-edge:?url=javascript%3Aalert(1)",
                "microsoft-edge:?url=file%3A%2F%2F%2FC%3A%2FWindows%2Fwin.ini"
            };

            for (int i = 0; i < badInputs.Length; i++)
            {
                string res = UrlExtractor.ExtractFromSingle(badInputs[i], true);
                AssertEqual("Reject [" + i + "] " + SanitizeLabel(badInputs[i]), null, res);
            }
        }

        private static void TestIfeoPassthrough()
        {
            Console.WriteLine("[Group] IFEO passthrough flags");
            AssertTrue("Empty args pass through", UrlExtractor.ShouldPassThroughIfeo(new string[0]));
            AssertTrue("--type=renderer passes through", UrlExtractor.ShouldPassThroughIfeo(new string[] { "--type=renderer" }));
            AssertTrue("--no-startup-window passes through", UrlExtractor.ShouldPassThroughIfeo(new string[] { "--no-startup-window" }));
            AssertTrue("--headless passes through", UrlExtractor.ShouldPassThroughIfeo(new string[] { "--headless" }));
            AssertTrue("--app-id passes through", UrlExtractor.ShouldPassThroughIfeo(new string[] { "--app-id=abcdef" }));
            AssertTrue("microsoft-edge URL does NOT pass through", !UrlExtractor.ShouldPassThroughIfeo(new string[] { "--single-argument", "microsoft-edge:https://example.com" }));
        }

        private static void TestBrowserResolver()
        {
            Console.WriteLine("[Group] BrowserResolver guards & discovery");
            AssertTrue("Block msedge.exe", BrowserResolver.IsBlockedTarget(@"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe", null));
            AssertTrue("Block msedgewebview2.exe", BrowserResolver.IsBlockedTarget(@"C:\...\msedgewebview2.exe", null));
            AssertTrue("Block MSEdgeHTM ProgId", BrowserResolver.IsBlockedTarget(@"C:\anything\foo.exe", "MSEdgeHTM"));
            AssertTrue("Block EdgeRedirector.exe", BrowserResolver.IsBlockedTarget(@"C:\Users\u\AppData\Local\EdgeRedirector\EdgeRedirector.exe", null));
            AssertTrue("Block EdgeRedirectorSetup.exe", BrowserResolver.IsBlockedTarget(@"C:\Temp\EdgeRedirectorSetup.exe", null));
            AssertTrue("Allow chrome.exe", !BrowserResolver.IsBlockedTarget(@"C:\Program Files\Google\Chrome\Application\chrome.exe", "ChromeHTML"));

            AssertEqual("ExtractExeFromCommand ignores .exe.dir folder",
                @"C:\Program Files\foo.exe.dir\browser.exe",
                BrowserResolver.ExtractExeFromCommand(@"C:\Program Files\foo.exe.dir\browser.exe --flag"));

            AssertTrue("Short-TTL hop guard blocks within 5s",
                BrowserResolver.IsWithinHopCooldown(DateTime.UtcNow.AddSeconds(-2).Ticks.ToString(), DateTime.UtcNow.Ticks));
            AssertTrue("Short-TTL hop guard allows after 5s",
                !BrowserResolver.IsWithinHopCooldown(DateTime.UtcNow.AddSeconds(-6).Ticks.ToString(), DateTime.UtcNow.Ticks));
            AssertTrue("Invalid hop env does not block",
                !BrowserResolver.IsWithinHopCooldown("1", DateTime.UtcNow.Ticks));

            AssertTrue("IsTrustedEdgeExecutable rejects notepad.exe",
                !RegistryManager.IsTrustedEdgeExecutable(@"C:\Windows\System32\notepad.exe"));

            List<BrowserInfo> installed = BrowserResolver.EnumerateInstalledBrowsers();
            AssertTrue("EnumerateInstalledBrowsers returns >= 1 non-Edge browser", installed.Count >= 1);
            for (int i = 0; i < installed.Count; i++)
            {
                AssertTrue("Discovered browser not blocked: " + installed[i].DisplayName, !BrowserResolver.IsBlockedTarget(installed[i].ExePath, null));
            }

            BrowserInfo def = BrowserResolver.GetSystemDefaultBrowser();
            Console.WriteLine("  [INFO] System default browser: " + def.DisplayName + " => " + def.ExePath + " (IsEdge=" + def.IsEdge + ")");
        }

        private static void TestConfigStoreRoundTrip()
        {
            Console.WriteLine("[Group] ConfigStore round-trip");
            string tempFile = Path.Combine(Path.GetTempPath(), "edgeredirector-test-" + Guid.NewGuid().ToString("N") + ".ini");
            try
            {
                ConfigStore cfg = new ConfigStore();
                cfg.Mode = "custom";
                cfg.CustomBrowserPath = @"C:\프로그램\내 브라우저\browser.exe";
                cfg.FallbackBrowserPath = @"C:\Program Files\Google\Chrome\Application\chrome.exe";
                cfg.HandleHolographic = false;
                AssertEqual("Default Language is en", "en", new ConfigStore().Language);
                cfg.Language = "ko";
                cfg.SaveToPath(tempFile);

                ConfigStore loaded = ConfigStore.LoadFromPath(tempFile);
                AssertEqual("Mode", "custom", loaded.Mode);
                AssertEqual("Korean CustomBrowserPath", cfg.CustomBrowserPath, loaded.CustomBrowserPath);
                AssertEqual("FallbackBrowserPath", cfg.FallbackBrowserPath, loaded.FallbackBrowserPath);
                AssertTrue("HandleHolographic=false", !loaded.HandleHolographic);
                AssertEqual("Language round-trip ko", "ko", loaded.Language);

                loaded.Language = "en";
                loaded.SaveToPath(tempFile);
                ConfigStore loadedEn = ConfigStore.LoadFromPath(tempFile);
                AssertEqual("Language round-trip en", "en", loadedEn.Language);
            }
            finally
            {
                if (File.Exists(tempFile))
                {
                    File.Delete(tempFile);
                }
            }
        }

        private static void TestRegistryDiagnosticsReadOnly()
        {
            Console.WriteLine("[Group] RegistryManager read-only diagnostics & UserChoice alignment");
            DiagnosticInfo diag = RegistryManager.Diagnose();
            AssertTrue("InstallDir ends with EdgeRedirector", diag.InstallDir.EndsWith("EdgeRedirector", StringComparison.OrdinalIgnoreCase));
            AssertTrue("Both UserChoice empty => aligned", RegistryManager.IsUserChoiceAlignedWithUs("", ""));
            AssertTrue("Stale UserChoiceLatest=MSEdgeHTM => NOT aligned", !RegistryManager.IsUserChoiceAlignedWithUs("MSEdgeHTM", "MSEdgeHTM"));
            AssertTrue("Legacy UserChoice=MSEdgeHTM (no latest) => NOT aligned", !RegistryManager.IsUserChoiceAlignedWithUs("MSEdgeHTM", ""));
            AssertTrue("UserChoiceLatest=EdgeRedirector.URL => aligned", RegistryManager.IsUserChoiceAlignedWithUs("", "EdgeRedirector.URL"));
            AssertTrue("UserChoiceLatest=EdgeRedirector.URL overrides stale legacy MSEdgeHTM", RegistryManager.IsUserChoiceAlignedWithUs("MSEdgeHTM", "EdgeRedirector.URL"));
            AssertTrue("UserChoiceLatest=MSEdgeHTM overrides legacy EdgeRedirector.URL", !RegistryManager.IsUserChoiceAlignedWithUs("EdgeRedirector.URL", "MSEdgeHTM"));
            AssertTrue("UserChoiceLatest case/whitespace trimmed", RegistryManager.IsUserChoiceAlignedWithUs("", " edgeredirector.url "));
            Console.WriteLine("  [INFO] EdgeInstalled=" + diag.EdgeInstalled + ", IfeoStatus=" + diag.IfeoStatus + " (" + diag.IfeoConflictDetail + "), ProtocolPointsToUs=" + diag.ProtocolPointsToUs + ", NeedsConfirm=" + diag.NeedsDefaultAppsConfirmation);
        }

        private static void TestEdgeRedirectorArgParsing()
        {
            Console.WriteLine("[Group] EdgeRedirector IFEO raw command line parsing");
            string r1 = EdgeRedirector.Program.ExtractRemainderAfterArg0AndIfeo("\"C:\\Program Files\\EdgeRedirector\\EdgeRedirector.exe\" --ifeo \"C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe\" --single-argument microsoft-edge:https://example.com");
            AssertEqual("Extract remainder after quoted argv[0] and --ifeo",
                "\"C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe\" --single-argument microsoft-edge:https://example.com",
                r1);

            string r2 = EdgeRedirector.Program.ExtractRemainderAfterArg0AndIfeo("\"C:\\--ifeo\\EdgeRedirector.exe\" --protocol microsoft-edge:https://example.com");
            AssertEqual("Do NOT match --ifeo inside argv[0] path", string.Empty, r2);

            string r3 = EdgeRedirector.Program.ExtractRemainderAfterArg0AndIfeo("\"C:\\EdgeRedirector.exe\" --ifeo-other arg");
            AssertEqual("Do NOT match --ifeo prefix substring", string.Empty, r3);
        }

        private static void TestLocalizationStrings()
        {
            Console.WriteLine("[Group] Localization (English default / Korean selectable)");
            string err;
            AssertTrue("Strings EN/KO key parity and non-empty", Strings.ValidateParity(out err));
            if (err != null)
            {
                Console.WriteLine("         " + err);
            }

            string hangulErr;
            AssertTrue("Zero Hangul leakage in English Strings table", Strings.ValidateNoHangulInEnglish(out hangulErr));
            if (hangulErr != null)
            {
                Console.WriteLine("         " + hangulErr);
            }

            AssertEqual("Default language is en", "en", Strings.CurrentLanguage);
            string enTitle = Strings.T("s1.heading");
            Strings.CurrentLanguage = "ko";
            string koTitle = Strings.T("s1.heading");
            Strings.CurrentLanguage = "invalid-lang";
            AssertEqual("Unknown language normalizes to en", "en", Strings.CurrentLanguage);
            AssertTrue("EN and KO strings differ", !string.Equals(enTitle, koTitle, StringComparison.Ordinal));
            AssertEqual("English heading matches", "1-Click Edge Link Redirect Setup", enTitle);
        }

        private static void TestBridgeAndLocalFileGuards()
        {
            Console.WriteLine("[Group] Edge ProgId classification guards");
            AssertTrue("MSEdgeHTM is Edge ProgId", RegistryManager.IsBridgeableEdgeProgId("MSEdgeHTM"));
            AssertTrue("msedgebhtml case-insensitive Edge ProgId", RegistryManager.IsBridgeableEdgeProgId("msedgebhtml"));
            AssertTrue("ChromeHTML is NOT Edge ProgId", !RegistryManager.IsBridgeableEdgeProgId("ChromeHTML"));
            AssertTrue("EdgeRedirector.URL is NOT Edge ProgId", !RegistryManager.IsBridgeableEdgeProgId("EdgeRedirector.URL"));
            AssertTrue("Empty ProgId is NOT Edge ProgId", !RegistryManager.IsBridgeableEdgeProgId(""));
        }

        private static void TestSmartScenarioAndRanking()
        {
            Console.WriteLine("[Group] Smart 1-click scenario classification & browser ranking");

            AssertTrue("IFEO passes through --from-installer",
                UrlExtractor.ShouldPassThroughIfeo(new string[] { "--from-installer" }));

            int pChrome = BrowserResolver.GetBrowserPriority(@"C:\Program Files\Google\Chrome\Application\chrome.exe", "Google Chrome");
            int pFirefox = BrowserResolver.GetBrowserPriority(@"C:\Program Files\Mozilla Firefox\firefox.exe", "Mozilla Firefox");
            int pBrave = BrowserResolver.GetBrowserPriority(@"C:\Program Files\BraveSoftware\Brave-Browser\Application\brave.exe", "Brave");
            int pWhale = BrowserResolver.GetBrowserPriority(@"C:\Program Files\Naver\Naver Whale\Application\whale.exe", "Naver Whale");
            int pOther = BrowserResolver.GetBrowserPriority(@"C:\Tools\MyBrowser\custom.exe", "Custom Browser");
            AssertTrue("Ranking Chrome < Firefox", pChrome < pFirefox);
            AssertTrue("Ranking Firefox < Brave", pFirefox < pBrave);
            AssertTrue("Ranking Brave < Whale", pBrave < pWhale);
            AssertTrue("Ranking Whale < Other", pWhale < pOther);

            AssertTrue("Classify AlreadyActive",
                RegistryManager.ClassifyScenario(true, true, true, false, IfeoState.Ours, 2) == SetupScenario.AlreadyActive);
            AssertTrue("Classify NoOtherBrowserInstalled",
                RegistryManager.ClassifyScenario(false, false, true, false, IfeoState.None, 0) == SetupScenario.NoOtherBrowserInstalled);
            AssertTrue("Classify EdgeRemovedLockout",
                RegistryManager.ClassifyScenario(false, false, false, true, IfeoState.None, 1) == SetupScenario.EdgeRemovedLockout);
            AssertTrue("Classify ConflictReplaceOneClick",
                RegistryManager.ClassifyScenario(false, false, true, false, IfeoState.Conflict, 1) == SetupScenario.ConflictReplaceOneClick);
            AssertTrue("Classify ReadyOneClickIfeo",
                RegistryManager.ClassifyScenario(false, false, true, false, IfeoState.None, 1) == SetupScenario.ReadyOneClickIfeo);
            AssertTrue("Classify DirectProtocolReady",
                RegistryManager.ClassifyScenario(false, false, false, false, IfeoState.None, 1) == SetupScenario.DirectProtocolReady);

            DiagnosticInfo fakeDiag = new DiagnosticInfo();
            ConfigStore smartCfg = EdgeRedirectorSetup.SetupEngine.BuildSmartConfig(fakeDiag, "", true, true, "en");
            AssertEqual("BuildSmartConfig auto mode", "auto", smartCfg.Mode);
            AssertEqual("BuildSmartConfig auto clears custom path", "", smartCfg.CustomBrowserPath);
            AssertEqual("BuildSmartConfig lang en", "en", smartCfg.Language);
            if (BrowserResolver.EnumerateInstalledBrowsers().Count > 0)
            {
                AssertTrue("BuildSmartConfig populates FallbackBrowserPath in auto mode", !string.IsNullOrEmpty(smartCfg.FallbackBrowserPath));
            }

            // Universal multi-browser discovery guards & Naver Whale support
            int pVivaldi = BrowserResolver.GetBrowserPriority(@"C:\Users\u\AppData\Local\Vivaldi\Application\vivaldi.exe", "Vivaldi");
            int pOpera = BrowserResolver.GetBrowserPriority(@"C:\Users\u\AppData\Local\Programs\Opera\opera.exe", "Opera");
            int pArc = BrowserResolver.GetBrowserPriority(@"C:\Users\u\AppData\Local\Microsoft\WindowsApps\Arc.exe", "Arc");
            int pZen = BrowserResolver.GetBrowserPriority(@"C:\Program Files\Zen Browser\zen.exe", "Zen Browser");
            int pFloorp = BrowserResolver.GetBrowserPriority(@"C:\Program Files\Ablaze Floorp\floorp.exe", "Floorp");
            int pLibre = BrowserResolver.GetBrowserPriority(@"C:\Program Files\LibreWolf\librewolf.exe", "LibreWolf");
            int pWaterfox = BrowserResolver.GetBrowserPriority(@"C:\Program Files\Waterfox\waterfox.exe", "Waterfox");
            int pDuck = BrowserResolver.GetBrowserPriority(@"C:\Users\u\AppData\Local\Microsoft\WindowsApps\DuckDuckGo.exe", "DuckDuckGo");
            int pThorium = BrowserResolver.GetBrowserPriority(@"C:\Users\u\AppData\Local\Thorium\Application\thorium.exe", "Thorium");
            int pYandex = BrowserResolver.GetBrowserPriority(@"C:\Users\u\AppData\Local\Yandex\YandexBrowser\Application\browser.exe", "Yandex Browser");
            AssertTrue("Ranking Whale < Vivaldi < Opera < Arc", pWhale < pVivaldi && pVivaldi < pOpera && pOpera < pArc);
            AssertTrue("Ranking Arc < Zen < Floorp < LibreWolf < Waterfox", pArc < pZen && pZen < pFloorp && pFloorp < pLibre && pLibre < pWaterfox);
            AssertTrue("Ranking Waterfox < DuckDuckGo < Thorium < Yandex < Other", pWaterfox < pDuck && pDuck < pThorium && pThorium < pYandex && pYandex < pOther);

            AssertEqual("CleanFriendlyDisplayName strips MUI @ reference", "whale",
                BrowserResolver.CleanFriendlyDisplayName(@"@C:\Program Files\Naver\Naver Whale\Application\whale.exe,-101", @"C:\NonExistent\whale.exe"));
            AssertEqual("CleanFriendlyDisplayName preserves normal name", "Naver Whale",
                BrowserResolver.CleanFriendlyDisplayName("Naver Whale", @"C:\NonExistent\whale.exe"));

            AssertTrue("System binary rejected: explorer.exe", BrowserResolver.IsNonBrowserSystemBinary(@"C:\Windows\explorer.exe"));
            AssertTrue("System binary rejected: iexplore.exe", BrowserResolver.IsNonBrowserSystemBinary(@"C:\Program Files\Internet Explorer\iexplore.exe"));
            AssertTrue("System binary rejected: cmd.exe", BrowserResolver.IsNonBrowserSystemBinary(@"C:\Windows\System32\cmd.exe"));
            AssertTrue("System binary rejected: launchwinapp.exe", BrowserResolver.IsNonBrowserSystemBinary(@"C:\Windows\System32\launchwinapp.exe"));
            AssertTrue("System binary rejected: powershell.exe", BrowserResolver.IsNonBrowserSystemBinary(@"C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe"));
            AssertTrue("Browser allowed: whale.exe", !BrowserResolver.IsNonBrowserSystemBinary(@"C:\Program Files\Naver\Naver Whale\Application\whale.exe"));
            AssertTrue("Browser allowed: zen.exe", !BrowserResolver.IsNonBrowserSystemBinary(@"C:\Program Files\Zen Browser\zen.exe"));
            AssertTrue("Browser allowed: floorp.exe", !BrowserResolver.IsNonBrowserSystemBinary(@"C:\Program Files\Ablaze Floorp\floorp.exe"));
            AssertTrue("Browser allowed: arc.exe", !BrowserResolver.IsNonBrowserSystemBinary(@"C:\Users\u\AppData\Local\Microsoft\WindowsApps\Arc.exe"));
            AssertTrue("Browser allowed: duckduckgo.exe", !BrowserResolver.IsNonBrowserSystemBinary(@"C:\Users\u\AppData\Local\Microsoft\WindowsApps\DuckDuckGo.exe"));

            List<BrowserInfo> edgeAndWhale = new List<BrowserInfo>();
            edgeAndWhale.Add(new BrowserInfo { DisplayName = "Microsoft Edge", ExePath = @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe", IsEdge = true });
            edgeAndWhale.Add(new BrowserInfo { DisplayName = "Naver Whale", ExePath = @"C:\Program Files\Naver\Naver Whale\Application\whale.exe", IsEdge = false });
            BrowserInfo picked = BrowserResolver.SelectBestFallbackBrowser(edgeAndWhale);
            AssertTrue("SelectBestFallbackBrowser picks Naver Whale over Edge", picked != null && picked.DisplayName == "Naver Whale");
        }

        private static string SanitizeLabel(string s)
        {
            return s.Replace("\r", "\\r").Replace("\n", "\\n").Replace("\0", "\\0");
        }
    }
}

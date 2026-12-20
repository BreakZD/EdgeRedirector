using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace EdgeRedirector.Shared
{
    public sealed class BrowserInfo
    {
        public string DisplayName { get; set; }
        public string ExePath { get; set; }
        public string Command { get; set; }
        public string ProgId { get; set; }
        public bool IsEdge { get; set; }
        public bool IsSelf { get; set; }

        public override string ToString()
        {
            if (!string.IsNullOrEmpty(DisplayName))
            {
                return DisplayName;
            }
            return BrowserResolver.SafeGetFileNameWithoutExtension(ExePath);
        }
    }

    public static class BrowserResolver
    {
        public const uint ASSOCSTR_COMMAND = 1;
        public const uint ASSOCSTR_EXECUTABLE = 2;
        public const uint ASSOCSTR_FRIENDLYAPPNAME = 4;
        public const uint ASSOCSTR_PROGID = 20;

        private const uint ASSOCF_INIT_IGNOREUNKNOWN = 0x00000400;
        private const uint ASSOCF_NOTRUNCATE = 0x00000020;

        private const uint DEBUG_ONLY_THIS_PROCESS = 0x00000002;
        public const string HopEnvVar = "EDGEREDIRECTOR_HOP_TS";
        private static readonly long HopWindowTicks = TimeSpan.FromSeconds(5).Ticks;

        [DllImport("Shlwapi.dll", CharSet = CharSet.Unicode, SetLastError = false)]
        private static extern uint AssocQueryStringW(
            uint flags,
            uint str,
            string pszAssoc,
            string pszExtra,
            StringBuilder pszOut,
            ref uint pcchOut);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct STARTUPINFO
        {
            public int cb;
            public string lpReserved;
            public string lpDesktop;
            public string lpTitle;
            public int dwX;
            public int dwY;
            public int dwXSize;
            public int dwYSize;
            public int dwXCountChars;
            public int dwYCountChars;
            public int dwFillAttribute;
            public int dwFlags;
            public short wShowWindow;
            public short cbReserved2;
            public IntPtr lpReserved2;
            public IntPtr hStdInput;
            public IntPtr hStdOutput;
            public IntPtr hStdError;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PROCESS_INFORMATION
        {
            public IntPtr hProcess;
            public IntPtr hThread;
            public uint dwProcessId;
            public uint dwThreadId;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool CreateProcessW(
            string lpApplicationName,
            StringBuilder lpCommandLine,
            IntPtr lpProcessAttributes,
            IntPtr lpThreadAttributes,
            bool bInheritHandles,
            uint dwCreationFlags,
            IntPtr lpEnvironment,
            string lpCurrentDirectory,
            ref STARTUPINFO lpStartupInfo,
            out PROCESS_INFORMATION lpProcessInformation);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool DebugSetProcessKillOnExit(bool killOnExit);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool DebugActiveProcessStop(uint dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        public static string SafeGetFileName(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return string.Empty;
            }
            try
            {
                return Path.GetFileName(path);
            }
            catch
            {
                return string.Empty;
            }
        }

        public static string SafeGetFileNameWithoutExtension(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return string.Empty;
            }
            try
            {
                return Path.GetFileNameWithoutExtension(path);
            }
            catch
            {
                return string.Empty;
            }
        }

        public static bool HasValidExePathChars(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return false;
            }
            char[] invalid = Path.GetInvalidPathChars();
            if (path.IndexOfAny(invalid) >= 0)
            {
                return false;
            }
            return true;
        }

        public static string QueryAssociationString(string protocol, uint assocStr)
        {
            uint len = 0;
            uint flags = ASSOCF_INIT_IGNOREUNKNOWN | ASSOCF_NOTRUNCATE;
            AssocQueryStringW(flags, assocStr, protocol, "open", null, ref len);
            if (len == 0)
            {
                AssocQueryStringW(flags, assocStr, protocol, null, null, ref len);
                if (len == 0)
                {
                    return null;
                }

                StringBuilder sbNullVerb = new StringBuilder((int)len);
                uint hrNull = AssocQueryStringW(flags, assocStr, protocol, null, sbNullVerb, ref len);
                return (hrNull == 0) ? sbNullVerb.ToString() : null;
            }

            StringBuilder sb = new StringBuilder((int)len);
            uint hr = AssocQueryStringW(flags, assocStr, protocol, "open", sb, ref len);
            if (hr != 0)
            {
                return null;
            }
            return sb.ToString();
        }

        public static BrowserInfo GetSystemDefaultBrowser()
        {
            string proto = "https";
            string exe = QueryAssociationString(proto, ASSOCSTR_EXECUTABLE);
            string cmd = QueryAssociationString(proto, ASSOCSTR_COMMAND);
            string friendly = QueryAssociationString(proto, ASSOCSTR_FRIENDLYAPPNAME);
            string progId = QueryAssociationString(proto, ASSOCSTR_PROGID);

            if (string.IsNullOrEmpty(exe) && string.IsNullOrEmpty(cmd))
            {
                proto = "http";
                exe = QueryAssociationString(proto, ASSOCSTR_EXECUTABLE);
                cmd = QueryAssociationString(proto, ASSOCSTR_COMMAND);
                friendly = QueryAssociationString(proto, ASSOCSTR_FRIENDLYAPPNAME);
                progId = QueryAssociationString(proto, ASSOCSTR_PROGID);
            }

            if (string.IsNullOrEmpty(exe) && !string.IsNullOrEmpty(cmd))
            {
                exe = ExtractExeFromCommand(cmd);
            }

            BrowserInfo info = new BrowserInfo();
            info.ExePath = NormalizePathSafe(exe);
            info.Command = cmd ?? string.Empty;
            info.ProgId = progId ?? string.Empty;
            info.DisplayName = !string.IsNullOrEmpty(friendly)
                ? friendly
                : (!string.IsNullOrEmpty(info.ExePath) ? SafeGetFileNameWithoutExtension(info.ExePath) : string.Empty);
            info.IsEdge = IsEdgeTarget(info.ExePath, info.ProgId);
            info.IsSelf = IsSelfTarget(info.ExePath);
            return info;
        }

        public static bool IsEdgeTarget(string exePath, string progId)
        {
            if (!string.IsNullOrEmpty(progId))
            {
                if (progId.Equals("MSEdgeHTM", StringComparison.OrdinalIgnoreCase) ||
                    progId.Equals("MSEdgeBHTML", StringComparison.OrdinalIgnoreCase) ||
                    progId.Equals("MSEdgeDHTML", StringComparison.OrdinalIgnoreCase) ||
                    progId.Equals("MSEdgeMHT", StringComparison.OrdinalIgnoreCase) ||
                    progId.StartsWith("Microsoft.MicrosoftEdge", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            if (!string.IsNullOrEmpty(exePath))
            {
                string file = SafeGetFileName(exePath).ToLowerInvariant();
                if (file == "msedge.exe" || file == "msedge_proxy.exe" || file == "msedgewebview2.exe")
                {
                    return true;
                }
            }

            return false;
        }

        public static bool IsSelfTarget(string exePath)
        {
            if (string.IsNullOrEmpty(exePath))
            {
                return false;
            }

            string file = SafeGetFileName(exePath).ToLowerInvariant();
            if (file == "edgeredirector.exe" || file == "edgeredirectorsetup.exe")
            {
                return true;
            }

            try
            {
                string current = NormalizePathSafe(Process.GetCurrentProcess().MainModule.FileName);
                string target = NormalizePathSafe(exePath);
                if (!string.IsNullOrEmpty(current) && !string.IsNullOrEmpty(target))
                {
                    return string.Equals(current, target, StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                // Ignore MainModule access failures.
            }

            return false;
        }

        public static bool IsBlockedTarget(string exePath, string progId)
        {
            return IsEdgeTarget(exePath, progId) || IsSelfTarget(exePath);
        }

        public static string NormalizePathSafe(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return string.Empty;
            }

            string cleaned = path.Trim();
            if (cleaned.Length >= 2 && cleaned[0] == '"' && cleaned[cleaned.Length - 1] == '"')
            {
                cleaned = cleaned.Substring(1, cleaned.Length - 2).Trim();
            }

            if (!HasValidExePathChars(cleaned))
            {
                return string.Empty;
            }

            try
            {
                return Path.GetFullPath(cleaned);
            }
            catch
            {
                return string.Empty;
            }
        }

        public static string ExtractExeFromCommand(string command)
        {
            if (string.IsNullOrWhiteSpace(command))
            {
                return string.Empty;
            }

            string trimmed = command.Trim();
            if (trimmed[0] == '"')
            {
                int end = trimmed.IndexOf('"', 1);
                if (end > 1)
                {
                    return trimmed.Substring(1, end - 1);
                }
                return string.Empty;
            }

            // Match .exe followed by end-of-string or whitespace (avoids truncating foo.exe.dir\browser.exe).
            int searchPos = 0;
            while (searchPos < trimmed.Length)
            {
                int exeIdx = trimmed.IndexOf(".exe", searchPos, StringComparison.OrdinalIgnoreCase);
                if (exeIdx < 0)
                {
                    break;
                }
                int after = exeIdx + 4;
                if (after == trimmed.Length || char.IsWhiteSpace(trimmed[after]))
                {
                    return trimmed.Substring(0, after).Trim();
                }
                searchPos = after;
            }

            int space = trimmed.IndexOf(' ');
            return (space > 0) ? trimmed.Substring(0, space) : trimmed;
        }

        public static List<BrowserInfo> EnumerateInstalledBrowsers()
        {
            List<BrowserInfo> list = new List<BrowserInfo>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Layer 1: StartMenuInternet registrations (64-bit, 32-bit, per-user)
            ScanStartMenuInternet(RegistryHive.LocalMachine, RegistryView.Registry64, @"SOFTWARE\Clients\StartMenuInternet", list, seen);
            ScanStartMenuInternet(RegistryHive.LocalMachine, RegistryView.Registry32, @"SOFTWARE\Clients\StartMenuInternet", list, seen);
            ScanStartMenuInternet(RegistryHive.CurrentUser, RegistryView.Default, @"Software\Clients\StartMenuInternet", list, seen);

            // Layer 2: RegisteredApplications with both http and https URLAssociations
            ScanRegisteredApplications(RegistryHive.LocalMachine, RegistryView.Registry64, @"SOFTWARE\RegisteredApplications", list, seen);
            ScanRegisteredApplications(RegistryHive.LocalMachine, RegistryView.Registry32, @"SOFTWARE\RegisteredApplications", list, seen);
            ScanRegisteredApplications(RegistryHive.CurrentUser, RegistryView.Default, @"Software\RegisteredApplications", list, seen);

            // Layer 3: Known browser executables under App Paths
            ScanKnownAppPaths(RegistryHive.LocalMachine, RegistryView.Registry64, list, seen);
            ScanKnownAppPaths(RegistryHive.LocalMachine, RegistryView.Registry32, list, seen);
            ScanKnownAppPaths(RegistryHive.CurrentUser, RegistryView.Default, list, seen);

            // Layer 4: Comprehensive filesystem fallback paths (stable, beta, dev, canary, per-user, MSIX/WindowsApps)
            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

            // Naver Whale (64-bit, 32-bit, LocalAppData, Beta)
            AddKnownCandidate("Naver Whale", Path.Combine(programFiles, @"Naver\Naver Whale\Application\whale.exe"), list, seen);
            AddKnownCandidate("Naver Whale", Path.Combine(programFilesX86, @"Naver\Naver Whale\Application\whale.exe"), list, seen);
            AddKnownCandidate("Naver Whale", Path.Combine(localAppData, @"Naver\Naver Whale\Application\whale.exe"), list, seen);
            AddKnownCandidate("Naver Whale Beta", Path.Combine(programFiles, @"Naver\Naver Whale Beta\Application\whale.exe"), list, seen);
            AddKnownCandidate("Naver Whale Beta", Path.Combine(programFilesX86, @"Naver\Naver Whale Beta\Application\whale.exe"), list, seen);
            AddKnownCandidate("Naver Whale Beta", Path.Combine(localAppData, @"Naver\Naver Whale Beta\Application\whale.exe"), list, seen);

            // Google Chrome (Stable, Beta, Dev, Canary)
            AddKnownCandidate("Google Chrome", Path.Combine(programFiles, @"Google\Chrome\Application\chrome.exe"), list, seen);
            AddKnownCandidate("Google Chrome", Path.Combine(programFilesX86, @"Google\Chrome\Application\chrome.exe"), list, seen);
            AddKnownCandidate("Google Chrome", Path.Combine(localAppData, @"Google\Chrome\Application\chrome.exe"), list, seen);
            AddKnownCandidate("Google Chrome Beta", Path.Combine(programFiles, @"Google\Chrome Beta\Application\chrome.exe"), list, seen);
            AddKnownCandidate("Google Chrome Beta", Path.Combine(programFilesX86, @"Google\Chrome Beta\Application\chrome.exe"), list, seen);
            AddKnownCandidate("Google Chrome Beta", Path.Combine(localAppData, @"Google\Chrome Beta\Application\chrome.exe"), list, seen);
            AddKnownCandidate("Google Chrome Dev", Path.Combine(programFiles, @"Google\Chrome Dev\Application\chrome.exe"), list, seen);
            AddKnownCandidate("Google Chrome Dev", Path.Combine(programFilesX86, @"Google\Chrome Dev\Application\chrome.exe"), list, seen);
            AddKnownCandidate("Google Chrome Dev", Path.Combine(localAppData, @"Google\Chrome Dev\Application\chrome.exe"), list, seen);
            AddKnownCandidate("Google Chrome Canary", Path.Combine(localAppData, @"Google\Chrome SxS\Application\chrome.exe"), list, seen);

            // Mozilla Firefox (Stable, Developer Edition, Nightly)
            AddKnownCandidate("Mozilla Firefox", Path.Combine(programFiles, @"Mozilla Firefox\firefox.exe"), list, seen);
            AddKnownCandidate("Mozilla Firefox", Path.Combine(programFilesX86, @"Mozilla Firefox\firefox.exe"), list, seen);
            AddKnownCandidate("Mozilla Firefox", Path.Combine(localAppData, @"Mozilla Firefox\firefox.exe"), list, seen);
            AddKnownCandidate("Firefox Developer Edition", Path.Combine(programFiles, @"Firefox Developer Edition\firefox.exe"), list, seen);
            AddKnownCandidate("Firefox Developer Edition", Path.Combine(programFilesX86, @"Firefox Developer Edition\firefox.exe"), list, seen);
            AddKnownCandidate("Firefox Nightly", Path.Combine(programFiles, @"Firefox Nightly\firefox.exe"), list, seen);
            AddKnownCandidate("Firefox Nightly", Path.Combine(programFilesX86, @"Firefox Nightly\firefox.exe"), list, seen);

            // Brave (Stable, Beta, Nightly)
            AddKnownCandidate("Brave", Path.Combine(programFiles, @"BraveSoftware\Brave-Browser\Application\brave.exe"), list, seen);
            AddKnownCandidate("Brave", Path.Combine(programFilesX86, @"BraveSoftware\Brave-Browser\Application\brave.exe"), list, seen);
            AddKnownCandidate("Brave", Path.Combine(localAppData, @"BraveSoftware\Brave-Browser\Application\brave.exe"), list, seen);
            AddKnownCandidate("Brave Beta", Path.Combine(programFiles, @"BraveSoftware\Brave-Browser-Beta\Application\brave.exe"), list, seen);
            AddKnownCandidate("Brave Beta", Path.Combine(localAppData, @"BraveSoftware\Brave-Browser-Beta\Application\brave.exe"), list, seen);
            AddKnownCandidate("Brave Nightly", Path.Combine(programFiles, @"BraveSoftware\Brave-Browser-Nightly\Application\brave.exe"), list, seen);
            AddKnownCandidate("Brave Nightly", Path.Combine(localAppData, @"BraveSoftware\Brave-Browser-Nightly\Application\brave.exe"), list, seen);

            // Vivaldi
            AddKnownCandidate("Vivaldi", Path.Combine(localAppData, @"Vivaldi\Application\vivaldi.exe"), list, seen);
            AddKnownCandidate("Vivaldi", Path.Combine(programFiles, @"Vivaldi\Application\vivaldi.exe"), list, seen);
            AddKnownCandidate("Vivaldi", Path.Combine(programFilesX86, @"Vivaldi\Application\vivaldi.exe"), list, seen);

            // Opera / Opera GX / Opera Air
            AddKnownCandidate("Opera", Path.Combine(localAppData, @"Programs\Opera\opera.exe"), list, seen);
            AddKnownCandidate("Opera", Path.Combine(programFiles, @"Opera\opera.exe"), list, seen);
            AddKnownCandidate("Opera", Path.Combine(localAppData, @"Programs\Opera\launcher.exe"), list, seen);
            AddKnownCandidate("Opera", Path.Combine(programFiles, @"Opera\launcher.exe"), list, seen);
            AddKnownCandidate("Opera GX", Path.Combine(localAppData, @"Programs\Opera GX\opera.exe"), list, seen);
            AddKnownCandidate("Opera GX", Path.Combine(localAppData, @"Programs\Opera GX\launcher.exe"), list, seen);
            AddKnownCandidate("Opera Air", Path.Combine(localAppData, @"Programs\Opera Air\opera.exe"), list, seen);

            // MSIX / WindowsApps browsers
            AddKnownCandidate("Arc", Path.Combine(localAppData, @"Microsoft\WindowsApps\Arc.exe"), list, seen);
            AddKnownCandidate("DuckDuckGo", Path.Combine(localAppData, @"Microsoft\WindowsApps\DuckDuckGo.exe"), list, seen);
            AddKnownCandidate("Dia", Path.Combine(localAppData, @"Microsoft\WindowsApps\Dia.exe"), list, seen);

            // Indie / Privacy / Power-User browsers
            AddKnownCandidate("Zen Browser", Path.Combine(programFiles, @"Zen Browser\zen.exe"), list, seen);
            AddKnownCandidate("Zen Browser", Path.Combine(localAppData, @"Zen Browser\zen.exe"), list, seen);
            AddKnownCandidate("Floorp", Path.Combine(programFiles, @"Ablaze Floorp\floorp.exe"), list, seen);
            AddKnownCandidate("Floorp", Path.Combine(programFiles, @"Floorp\floorp.exe"), list, seen);
            AddKnownCandidate("Floorp", Path.Combine(localAppData, @"Floorp\floorp.exe"), list, seen);
            AddKnownCandidate("LibreWolf", Path.Combine(programFiles, @"LibreWolf\librewolf.exe"), list, seen);
            AddKnownCandidate("LibreWolf", Path.Combine(localAppData, @"LibreWolf\librewolf.exe"), list, seen);
            AddKnownCandidate("Waterfox", Path.Combine(programFiles, @"Waterfox\waterfox.exe"), list, seen);
            AddKnownCandidate("Waterfox", Path.Combine(localAppData, @"Waterfox\waterfox.exe"), list, seen);
            AddKnownCandidate("Mullvad Browser", Path.Combine(programFiles, @"Mullvad Browser\mullvadbrowser.exe"), list, seen);
            AddKnownCandidate("Mullvad Browser", Path.Combine(localAppData, @"Mullvad Browser\mullvadbrowser.exe"), list, seen);
            if (!string.IsNullOrEmpty(desktop))
            {
                AddKnownCandidate("Tor Browser", Path.Combine(desktop, @"Tor Browser\Browser\firefox.exe"), list, seen);
            }
            AddKnownCandidate("Tor Browser", Path.Combine(localAppData, @"Tor Browser\Browser\firefox.exe"), list, seen);
            AddKnownCandidate("Thorium", Path.Combine(localAppData, @"Thorium\Application\thorium.exe"), list, seen);
            AddKnownCandidate("Thorium", Path.Combine(programFiles, @"Thorium\Application\thorium.exe"), list, seen);
            AddKnownCandidate("Chromium", Path.Combine(localAppData, @"Chromium\Application\chrome.exe"), list, seen);
            AddKnownCandidate("Chromium", Path.Combine(programFiles, @"Chromium\Application\chrome.exe"), list, seen);
            AddKnownCandidate("Yandex Browser", Path.Combine(localAppData, @"Yandex\YandexBrowser\Application\browser.exe"), list, seen);
            AddKnownCandidate("Yandex Browser", Path.Combine(programFilesX86, @"Yandex\YandexBrowser\Application\browser.exe"), list, seen);
            AddKnownCandidate("Comet", Path.Combine(localAppData, @"Perplexity\Comet\Application\comet.exe"), list, seen);
            AddKnownCandidate("Pale Moon", Path.Combine(programFiles, @"Pale Moon\palemoon.exe"), list, seen);
            AddKnownCandidate("Pale Moon", Path.Combine(programFilesX86, @"Pale Moon\palemoon.exe"), list, seen);
            AddKnownCandidate("SeaMonkey", Path.Combine(programFiles, @"SeaMonkey\seamonkey.exe"), list, seen);
            AddKnownCandidate("SeaMonkey", Path.Combine(programFilesX86, @"SeaMonkey\seamonkey.exe"), list, seen);
            AddKnownCandidate("Slimjet", Path.Combine(programFiles, @"Slimjet\slimjet.exe"), list, seen);
            AddKnownCandidate("Slimjet", Path.Combine(programFilesX86, @"Slimjet\slimjet.exe"), list, seen);
            AddKnownCandidate("Cent Browser", Path.Combine(localAppData, @"CentBrowser\Application\chrome.exe"), list, seen);
            AddKnownCandidate("Cent Browser", Path.Combine(programFiles, @"CentBrowser\Application\chrome.exe"), list, seen);
            AddKnownCandidate("Maxthon", Path.Combine(localAppData, @"Maxthon\Maxthon.exe"), list, seen);
            AddKnownCandidate("Maxthon", Path.Combine(programFiles, @"Maxthon\Maxthon.exe"), list, seen);
            AddKnownCandidate("Sidekick", Path.Combine(localAppData, @"Sidekick\Application\sidekick.exe"), list, seen);
            AddKnownCandidate("Wavebox", Path.Combine(localAppData, @"WaveboxApp\Application\wavebox.exe"), list, seen);
            AddKnownCandidate("Falkon", Path.Combine(programFiles, @"Falkon\bin\falkon.exe"), list, seen);
            AddKnownCandidate("Midori", Path.Combine(programFiles, @"Midori Browser\midori.exe"), list, seen);
            AddKnownCandidate("SRWare Iron", Path.Combine(programFiles, @"SRWare Iron (64-Bit)\chrome.exe"), list, seen);

            list.Sort(CompareBrowserPriority);
            return list;
        }

        public static bool IsNonBrowserSystemBinary(string exePath)
        {
            string file = SafeGetFileName(exePath).ToLowerInvariant();
            if (string.IsNullOrEmpty(file))
            {
                return true;
            }
            return file == "iexplore.exe" ||
                   file == "explorer.exe" ||
                   file == "launchwinapp.exe" ||
                   file == "rundll32.exe" ||
                   file == "cmd.exe" ||
                   file == "powershell.exe" ||
                   file == "pwsh.exe" ||
                   file == "mshta.exe" ||
                   file == "wscript.exe" ||
                   file == "cscript.exe" ||
                   file == "conhost.exe" ||
                   file == "control.exe";
        }

        public static string CleanFriendlyDisplayName(string rawName, string exePath)
        {
            string trimmed = (rawName ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(trimmed) && !trimmed.StartsWith("@", StringComparison.Ordinal))
            {
                return trimmed;
            }

            if (!string.IsNullOrEmpty(exePath) && SafeFileExists(exePath))
            {
                try
                {
                    FileVersionInfo vi = FileVersionInfo.GetVersionInfo(exePath);
                    if (!string.IsNullOrWhiteSpace(vi.ProductName))
                    {
                        return vi.ProductName.Trim();
                    }
                    if (!string.IsNullOrWhiteSpace(vi.FileDescription))
                    {
                        return vi.FileDescription.Trim();
                    }
                }
                catch
                {
                }
            }

            return SafeGetFileNameWithoutExtension(exePath);
        }

        public static int GetBrowserPriority(string exePath, string displayName)
        {
            string file = SafeGetFileName(exePath).ToLowerInvariant();
            string name = (displayName ?? string.Empty).ToLowerInvariant();

            if (file == "chrome.exe" && (name.Contains("google chrome") || (!name.Contains("chromium") && !name.Contains("cent") && !name.Contains("iron"))))
            {
                return 1;
            }
            if (name.Contains("google chrome"))
            {
                return 1;
            }
            if (name.Contains("tor browser"))
            {
                return 16;
            }
            if (file == "firefox.exe" || name.Contains("firefox"))
            {
                return 2;
            }
            if (file == "brave.exe" || name.Contains("brave"))
            {
                return 3;
            }
            if (file == "whale.exe" || name.Contains("whale"))
            {
                return 4;
            }
            if (file == "vivaldi.exe" || name.Contains("vivaldi"))
            {
                return 5;
            }
            if (file == "opera.exe" || name.Contains("opera"))
            {
                return 6;
            }
            if (file == "arc.exe" || name.Contains("arc"))
            {
                return 7;
            }
            if (file == "zen.exe" || name.Contains("zen browser"))
            {
                return 8;
            }
            if (file == "floorp.exe" || name.Contains("floorp"))
            {
                return 9;
            }
            if (file == "librewolf.exe" || name.Contains("librewolf"))
            {
                return 10;
            }
            if (file == "waterfox.exe" || name.Contains("waterfox"))
            {
                return 11;
            }
            if (file == "duckduckgo.exe" || name.Contains("duckduckgo"))
            {
                return 12;
            }
            if (file == "thorium.exe" || name.Contains("thorium"))
            {
                return 13;
            }
            if (name.Contains("yandex"))
            {
                return 14;
            }
            if (file == "mullvadbrowser.exe" || name.Contains("mullvad"))
            {
                return 15;
            }
            if (file == "comet.exe" || name.Contains("comet"))
            {
                return 17;
            }
            if (file == "dia.exe" || name.Contains("dia"))
            {
                return 18;
            }
            if (file == "chromium.exe" || name.Contains("chromium"))
            {
                return 19;
            }
            return 100;
        }

        private static int CompareBrowserPriority(BrowserInfo a, BrowserInfo b)
        {
            int pa = GetBrowserPriority(a != null ? a.ExePath : null, a != null ? a.DisplayName : null);
            int pb = GetBrowserPriority(b != null ? b.ExePath : null, b != null ? b.DisplayName : null);
            if (pa != pb)
            {
                return pa.CompareTo(pb);
            }
            string na = (a != null ? a.ToString() : string.Empty);
            string nb = (b != null ? b.ToString() : string.Empty);
            return string.Compare(na, nb, StringComparison.OrdinalIgnoreCase);
        }

        public static BrowserInfo SelectBestFallbackBrowser(List<BrowserInfo> installed)
        {
            if (installed == null || installed.Count == 0)
            {
                return null;
            }

            BrowserInfo best = null;
            for (int i = 0; i < installed.Count; i++)
            {
                BrowserInfo cand = installed[i];
                if (cand == null || string.IsNullOrWhiteSpace(cand.ExePath) || IsBlockedTarget(cand.ExePath, cand.ProgId))
                {
                    continue;
                }
                if (best == null || CompareBrowserPriority(cand, best) < 0)
                {
                    best = cand;
                }
            }
            return best;
        }

        private static void ScanStartMenuInternet(RegistryHive hive, RegistryView view, string subKeyPath, List<BrowserInfo> list, HashSet<string> seen)
        {
            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, view))
                using (RegistryKey clientsKey = baseKey.OpenSubKey(subKeyPath))
                {
                    if (clientsKey == null)
                    {
                        return;
                    }

                    string[] names = clientsKey.GetSubKeyNames();
                    for (int i = 0; i < names.Length; i++)
                    {
                        using (RegistryKey appKey = clientsKey.OpenSubKey(names[i]))
                        {
                            if (appKey == null)
                            {
                                continue;
                            }

                            string displayName = appKey.GetValue(null) as string;
                            string httpsProgId = string.Empty;
                            using (RegistryKey capKey = appKey.OpenSubKey("Capabilities"))
                            {
                                if (capKey != null)
                                {
                                    string capAppName = capKey.GetValue("ApplicationName") as string;
                                    if (!string.IsNullOrWhiteSpace(capAppName) && !capAppName.Trim().StartsWith("@", StringComparison.Ordinal))
                                    {
                                        displayName = capAppName.Trim();
                                    }
                                    using (RegistryKey urlAssoc = capKey.OpenSubKey("URLAssociations"))
                                    {
                                        if (urlAssoc != null)
                                        {
                                            httpsProgId = urlAssoc.GetValue("https") as string;
                                        }
                                    }
                                }
                            }
                            if (string.IsNullOrWhiteSpace(displayName))
                            {
                                displayName = names[i];
                            }

                            string exe = string.Empty;
                            using (RegistryKey cmdKey = appKey.OpenSubKey(@"shell\open\command"))
                            {
                                if (cmdKey != null)
                                {
                                    string cmd = cmdKey.GetValue(null) as string;
                                    exe = ExtractExeFromCommand(cmd);
                                }
                            }

                            if (string.IsNullOrEmpty(exe) && !string.IsNullOrWhiteSpace(httpsProgId))
                            {
                                exe = ResolveExeFromProgId(httpsProgId);
                            }

                            if (!string.IsNullOrEmpty(exe))
                            {
                                AddKnownCandidate(displayName, exe, list, seen);
                            }
                        }
                    }
                }
            }
            catch
            {
                // Ignore unreadable registry branch.
            }
        }

        private static void ScanRegisteredApplications(RegistryHive hive, RegistryView view, string regAppsPath, List<BrowserInfo> list, HashSet<string> seen)
        {
            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, view))
                using (RegistryKey regApps = baseKey.OpenSubKey(regAppsPath))
                {
                    if (regApps == null)
                    {
                        return;
                    }

                    string[] valueNames = regApps.GetValueNames();
                    for (int i = 0; i < valueNames.Length; i++)
                    {
                        string appValueName = valueNames[i];
                        string capPath = regApps.GetValue(appValueName) as string;
                        if (string.IsNullOrWhiteSpace(capPath))
                        {
                            continue;
                        }

                        using (RegistryKey capKey = baseKey.OpenSubKey(capPath))
                        {
                            if (capKey == null)
                            {
                                continue;
                            }

                            using (RegistryKey urlAssoc = capKey.OpenSubKey("URLAssociations"))
                            {
                                if (urlAssoc == null)
                                {
                                    continue;
                                }

                                string httpProgId = urlAssoc.GetValue("http") as string;
                                string httpsProgId = urlAssoc.GetValue("https") as string;
                                // Require BOTH http and https to filter out non-browser apps cleanly.
                                if (string.IsNullOrWhiteSpace(httpProgId) || string.IsNullOrWhiteSpace(httpsProgId))
                                {
                                    continue;
                                }

                                string exe = ResolveExeFromProgId(httpsProgId);
                                if (string.IsNullOrEmpty(exe))
                                {
                                    exe = ResolveExeFromProgId(httpProgId);
                                }
                                if (string.IsNullOrEmpty(exe))
                                {
                                    continue;
                                }

                                string appName = capKey.GetValue("ApplicationName") as string;
                                if (string.IsNullOrWhiteSpace(appName) || appName.Trim().StartsWith("@", StringComparison.Ordinal))
                                {
                                    appName = appValueName;
                                }
                                AddKnownCandidate(appName, exe, list, seen);
                            }
                        }
                    }
                }
            }
            catch
            {
                // Ignore unreadable registry branch.
            }
        }

        private static void ScanKnownAppPaths(RegistryHive hive, RegistryView view, List<BrowserInfo> list, HashSet<string> seen)
        {
            string[] exeNames = new string[]
            {
                "chrome.exe", "whale.exe", "firefox.exe", "brave.exe", "vivaldi.exe", "opera.exe",
                "zen.exe", "waterfox.exe", "floorp.exe", "librewolf.exe", "arc.exe", "duckduckgo.exe",
                "thorium.exe", "comet.exe", "dia.exe", "palemoon.exe", "basilisk.exe", "seamonkey.exe",
                "slimjet.exe", "cent.exe", "maxthon.exe", "sidekick.exe", "mullvadbrowser.exe",
                "falkon.exe", "midori.exe", "wavebox.exe", "chromium.exe", "browser.exe"
            };

            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, view))
                using (RegistryKey appPaths = baseKey.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths"))
                {
                    if (appPaths == null)
                    {
                        return;
                    }

                    for (int i = 0; i < exeNames.Length; i++)
                    {
                        string exeName = exeNames[i];
                        using (RegistryKey entry = appPaths.OpenSubKey(exeName))
                        {
                            if (entry == null)
                            {
                                continue;
                            }

                            string exe = NormalizePathSafe(entry.GetValue(null) as string);
                            if (string.IsNullOrEmpty(exe))
                            {
                                continue;
                            }

                            // Guard generic browser.exe strictly to Yandex Browser paths.
                            if (string.Equals(exeName, "browser.exe", StringComparison.OrdinalIgnoreCase) &&
                                exe.IndexOf("Yandex", StringComparison.OrdinalIgnoreCase) < 0)
                            {
                                continue;
                            }

                            AddKnownCandidate(string.Empty, exe, list, seen);
                        }
                    }
                }
            }
            catch
            {
                // Ignore unreadable registry branch.
            }
        }

        private static string ResolveExeFromProgId(string progId)
        {
            if (string.IsNullOrWhiteSpace(progId))
            {
                return string.Empty;
            }
            string subPath = @"Software\Classes\" + progId.Trim() + @"\shell\open\command";
            try
            {
                using (RegistryKey hkcuCmd = Registry.CurrentUser.OpenSubKey(subPath))
                {
                    if (hkcuCmd != null)
                    {
                        string exe = ExtractExeFromCommand(hkcuCmd.GetValue(null) as string);
                        if (!string.IsNullOrEmpty(exe))
                        {
                            return exe;
                        }
                    }
                }
            }
            catch
            {
            }

            string hklmSubPath = @"SOFTWARE\Classes\" + progId.Trim() + @"\shell\open\command";
            try
            {
                using (RegistryKey hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                using (RegistryKey hklmCmd = hklm.OpenSubKey(hklmSubPath))
                {
                    if (hklmCmd != null)
                    {
                        string exe = ExtractExeFromCommand(hklmCmd.GetValue(null) as string);
                        if (!string.IsNullOrEmpty(exe))
                        {
                            return exe;
                        }
                    }
                }
            }
            catch
            {
            }

            return string.Empty;
        }

        private static void AddKnownCandidate(string displayName, string exePath, List<BrowserInfo> list, HashSet<string> seen)
        {
            string normalized = NormalizePathSafe(exePath);
            if (string.IsNullOrEmpty(normalized))
            {
                return;
            }

            if (IsNonBrowserSystemBinary(normalized) || IsBlockedTarget(normalized, null))
            {
                return;
            }

            if (seen.Contains(normalized))
            {
                return;
            }

            if (!SafeFileExists(normalized))
            {
                return;
            }

            seen.Add(normalized);
            BrowserInfo info = new BrowserInfo();
            info.DisplayName = CleanFriendlyDisplayName(displayName, normalized);
            info.ExePath = normalized;
            info.IsEdge = false;
            info.IsSelf = false;
            list.Add(info);
        }

        public static string ResolveTargetExe(ConfigStore config)
        {
            if (config == null)
            {
                config = new ConfigStore();
            }

            if (string.Equals(config.Mode, "custom", StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrWhiteSpace(config.CustomBrowserPath))
            {
                string custom = NormalizePathSafe(config.CustomBrowserPath);
                if (!string.IsNullOrEmpty(custom) && !IsBlockedTarget(custom, null) && SafeFileExists(custom))
                {
                    return custom;
                }
            }

            BrowserInfo def = GetSystemDefaultBrowser();
            if (!string.IsNullOrEmpty(def.ExePath) &&
                !def.IsEdge &&
                !def.IsSelf &&
                SafeFileExists(def.ExePath))
            {
                return def.ExePath;
            }

            if (!string.IsNullOrWhiteSpace(config.FallbackBrowserPath))
            {
                string fallback = NormalizePathSafe(config.FallbackBrowserPath);
                if (!string.IsNullOrEmpty(fallback) && !IsBlockedTarget(fallback, null) && SafeFileExists(fallback))
                {
                    return fallback;
                }
            }

            BrowserInfo best = SelectBestFallbackBrowser(EnumerateInstalledBrowsers());
            if (best != null && !string.IsNullOrEmpty(best.ExePath))
            {
                return best.ExePath;
            }

            return null;
        }

        public static bool IsWithinHopCooldown(string envValue, long nowUtcTicks)
        {
            if (string.IsNullOrWhiteSpace(envValue))
            {
                return false;
            }

            long lastTicks;
            if (!long.TryParse(envValue.Trim(), out lastTicks))
            {
                return false;
            }

            long elapsed = nowUtcTicks - lastTicks;
            return (elapsed >= 0 && elapsed < HopWindowTicks);
        }

        public static bool LaunchUrl(string safeHttpUrl, ConfigStore config, out string errorMessage)
        {
            errorMessage = null;

            long nowTicks = DateTime.UtcNow.Ticks;
            string prevHop = Environment.GetEnvironmentVariable(HopEnvVar);
            if (IsWithinHopCooldown(prevHop, nowTicks))
            {
                errorMessage = "Redirect loop prevented by short-TTL guard.";
                return false;
            }

            string validated = UrlExtractor.ValidateFinalHttpUrl(safeHttpUrl);
            if (string.IsNullOrEmpty(validated))
            {
                errorMessage = "URL rejected by security policy.";
                return false;
            }

            string targetExe = ResolveTargetExe(config);
            if (string.IsNullOrEmpty(targetExe))
            {
                errorMessage = "No valid non-Edge browser found.";
                return false;
            }

            if (IsBlockedTarget(targetExe, null))
            {
                errorMessage = "Target browser blocked to prevent redirect loop.";
                return false;
            }

            try
            {
                Environment.SetEnvironmentVariable(HopEnvVar, nowTicks.ToString());
                STARTUPINFO si = new STARTUPINFO();
                si.cb = Marshal.SizeOf(typeof(STARTUPINFO));
                PROCESS_INFORMATION pi;

                StringBuilder cmdLine = new StringBuilder();
                cmdLine.Append('"').Append(targetExe).Append("\" \"").Append(validated).Append('"');

                bool ok = CreateProcessW(
                    targetExe,
                    cmdLine,
                    IntPtr.Zero,
                    IntPtr.Zero,
                    false,
                    0,
                    IntPtr.Zero,
                    Path.GetDirectoryName(targetExe),
                    ref si,
                    out pi);

                if (!ok)
                {
                    int err = Marshal.GetLastWin32Error();
                    errorMessage = "CreateProcessW failed (Win32 error " + err + ").";
                    return false;
                }

                CloseHandle(pi.hThread);
                CloseHandle(pi.hProcess);
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
            finally
            {
                Environment.SetEnvironmentVariable(HopEnvVar, prevHop);
            }
        }

        public static bool PassThroughToEdge(string edgeExePath, string rawRemainderArgs, out string errorMessage)
        {
            errorMessage = null;
            string normEdge = NormalizePathSafe(edgeExePath);
            if (string.IsNullOrEmpty(normEdge) || !SafeFileExists(normEdge))
            {
                errorMessage = "msedge.exe not found for passthrough.";
                return false;
            }

            string fileName = SafeGetFileName(normEdge);
            if (!string.Equals(fileName, "msedge.exe", StringComparison.OrdinalIgnoreCase))
            {
                errorMessage = "Passthrough refused: target is not msedge.exe.";
                return false;
            }

            string localError = null;
            bool succeeded = false;

            // CreateProcessW(DEBUG_ONLY_THIS_PROCESS), DebugSetProcessKillOnExit(false), and DebugActiveProcessStop
            // MUST execute on the exact same OS thread.
            Thread t = new Thread(delegate()
            {
                Thread.BeginThreadAffinity();
                PROCESS_INFORMATION pi = new PROCESS_INFORMATION();
                try
                {
                    STARTUPINFO si = new STARTUPINFO();
                    si.cb = Marshal.SizeOf(typeof(STARTUPINFO));

                    StringBuilder cmdLine = new StringBuilder();
                    cmdLine.Append('"').Append(normEdge).Append('"');
                    if (!string.IsNullOrWhiteSpace(rawRemainderArgs))
                    {
                        cmdLine.Append(' ').Append(rawRemainderArgs.TrimStart());
                    }

                    // Preserve caller CWD (null) and inherited handles (true) for Chromium subprocess IPC & relative files.
                    bool ok = CreateProcessW(
                        normEdge,
                        cmdLine,
                        IntPtr.Zero,
                        IntPtr.Zero,
                        true,
                        DEBUG_ONLY_THIS_PROCESS,
                        IntPtr.Zero,
                        null,
                        ref si,
                        out pi);

                    if (!ok)
                    {
                        int err = Marshal.GetLastWin32Error();
                        localError = "Edge passthrough CreateProcessW failed (Win32 error " + err + ").";
                        return;
                    }

                    if (!DebugSetProcessKillOnExit(false))
                    {
                        localError = "DebugSetProcessKillOnExit failed (Win32 error " + Marshal.GetLastWin32Error() + ").";
                        return;
                    }

                    if (!DebugActiveProcessStop(pi.dwProcessId))
                    {
                        localError = "DebugActiveProcessStop failed (Win32 error " + Marshal.GetLastWin32Error() + ").";
                        return;
                    }

                    succeeded = true;
                }
                catch (Exception ex)
                {
                    localError = ex.Message;
                }
                finally
                {
                    if (pi.hThread != IntPtr.Zero)
                    {
                        CloseHandle(pi.hThread);
                    }
                    if (pi.hProcess != IntPtr.Zero)
                    {
                        CloseHandle(pi.hProcess);
                    }
                    Thread.EndThreadAffinity();
                }
            });

            t.IsBackground = false;
            t.Start();
            t.Join();

            errorMessage = localError;
            return succeeded;
        }

        public static string GetFriendlyNameForPath(string exePath)
        {
            string file = SafeGetFileNameWithoutExtension(exePath).ToLowerInvariant();
            if (file == "chrome") return "Google Chrome";
            if (file == "firefox") return "Mozilla Firefox";
            if (file == "whale") return "Naver Whale";
            if (file == "brave") return "Brave";
            if (file == "vivaldi") return "Vivaldi";
            if (file == "opera") return "Opera";
            if (file == "zen") return "Zen Browser";
            if (file == "waterfox") return "Waterfox";
            return SafeGetFileNameWithoutExtension(exePath);
        }

        private static bool SafeFileExists(string path)
        {
            try
            {
                return File.Exists(path);
            }
            catch
            {
                return false;
            }
        }
    }
}

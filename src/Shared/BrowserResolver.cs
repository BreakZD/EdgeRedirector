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

            ScanStartMenuInternet(RegistryHive.LocalMachine, RegistryView.Registry64, @"SOFTWARE\Clients\StartMenuInternet", list, seen);
            ScanStartMenuInternet(RegistryHive.LocalMachine, RegistryView.Registry32, @"SOFTWARE\Clients\StartMenuInternet", list, seen);
            ScanStartMenuInternet(RegistryHive.CurrentUser, RegistryView.Default, @"Software\Clients\StartMenuInternet", list, seen);

            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

            AddKnownCandidate("Google Chrome", Path.Combine(programFiles, @"Google\Chrome\Application\chrome.exe"), list, seen);
            AddKnownCandidate("Google Chrome", Path.Combine(programFilesX86, @"Google\Chrome\Application\chrome.exe"), list, seen);
            AddKnownCandidate("Google Chrome", Path.Combine(localAppData, @"Google\Chrome\Application\chrome.exe"), list, seen);
            AddKnownCandidate("Mozilla Firefox", Path.Combine(programFiles, @"Mozilla Firefox\firefox.exe"), list, seen);
            AddKnownCandidate("Mozilla Firefox", Path.Combine(programFilesX86, @"Mozilla Firefox\firefox.exe"), list, seen);
            AddKnownCandidate("Brave", Path.Combine(programFiles, @"BraveSoftware\Brave-Browser\Application\brave.exe"), list, seen);
            AddKnownCandidate("Brave", Path.Combine(localAppData, @"BraveSoftware\Brave-Browser\Application\brave.exe"), list, seen);
            AddKnownCandidate("Naver Whale", Path.Combine(programFiles, @"Naver\Naver Whale\Application\whale.exe"), list, seen);
            AddKnownCandidate("Naver Whale", Path.Combine(programFilesX86, @"Naver\Naver Whale\Application\whale.exe"), list, seen);
            AddKnownCandidate("Vivaldi", Path.Combine(localAppData, @"Vivaldi\Application\vivaldi.exe"), list, seen);
            AddKnownCandidate("Vivaldi", Path.Combine(programFiles, @"Vivaldi\Application\vivaldi.exe"), list, seen);
            AddKnownCandidate("Opera", Path.Combine(localAppData, @"Programs\Opera\opera.exe"), list, seen);
            AddKnownCandidate("Opera GX", Path.Combine(localAppData, @"Programs\Opera GX\opera.exe"), list, seen);
            AddKnownCandidate("Zen Browser", Path.Combine(programFiles, @"Zen Browser\zen.exe"), list, seen);
            AddKnownCandidate("Waterfox", Path.Combine(programFiles, @"Waterfox\waterfox.exe"), list, seen);

            list.Sort(CompareBrowserPriority);
            return list;
        }

        public static int GetBrowserPriority(string exePath, string displayName)
        {
            string file = SafeGetFileName(exePath).ToLowerInvariant();
            string name = (displayName ?? string.Empty).ToLowerInvariant();

            if (file == "chrome.exe" || name.Contains("google chrome"))
            {
                return 1;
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
                            if (string.IsNullOrWhiteSpace(displayName))
                            {
                                displayName = names[i];
                            }

                            using (RegistryKey cmdKey = appKey.OpenSubKey(@"shell\open\command"))
                            {
                                if (cmdKey == null)
                                {
                                    continue;
                                }

                                string cmd = cmdKey.GetValue(null) as string;
                                string exe = ExtractExeFromCommand(cmd);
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

        private static void AddKnownCandidate(string displayName, string exePath, List<BrowserInfo> list, HashSet<string> seen)
        {
            string normalized = NormalizePathSafe(exePath);
            if (string.IsNullOrEmpty(normalized))
            {
                return;
            }

            string file = SafeGetFileName(normalized).ToLowerInvariant();
            if (file == "iexplore.exe" || IsBlockedTarget(normalized, null))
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
            info.DisplayName = displayName;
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

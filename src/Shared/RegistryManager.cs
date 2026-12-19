using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32;

namespace EdgeRedirector.Shared
{
    public enum IfeoState
    {
        None,
        Ours,
        Conflict
    }

    public enum SetupScenario
    {
        AlreadyActive,
        NoOtherBrowserInstalled,
        EdgeRemovedLockout,
        ConflictReplaceOneClick,
        ReadyOneClickIfeo,
        DirectProtocolReady
    }

    public sealed class DiagnosticInfo
    {
        public bool IsInstalled { get; set; }
        public string InstallDir { get; set; }
        public string RedirectorExePath { get; set; }
        public bool EdgeInstalled { get; set; }
        public string EdgeExePath { get; set; }
        public BrowserInfo DefaultBrowser { get; set; }
        public string ProtocolResolvedExe { get; set; }
        public string ProtocolResolvedCommand { get; set; }
        public string ProtocolResolvedProgId { get; set; }
        public bool ProtocolPointsToUs { get; set; }
        public bool ProtocolRedirectActive { get; set; }
        public bool NeedsDefaultAppsConfirmation { get; set; }
        public bool EdgeRemovedLockout { get; set; }
        public string UserChoiceProgId { get; set; }
        public string UserChoiceLatestProgId { get; set; }
        public string UserChoiceLatestHash { get; set; }
        public IfeoState IfeoStatus { get; set; }
        public bool HasOwnedIfeo { get; set; }
        public string IfeoConflictDetail { get; set; }
        public string IfeoConflictErrorType { get; set; }
        public bool HolographicEnabled { get; set; }
        public string InstalledVersion { get; set; }
        public SetupScenario Scenario { get; set; }
        public string ActiveMethod { get; set; }
        public int InstalledNonEdgeBrowserCount { get; set; }
    }

    public static class RegistryManager
    {
        public const string Version = "0.1";
        public const string OwnerValueName = "EdgeRedirectorOwner";
        public const string ProgIdName = "EdgeRedirector.URL";
        public const string AppName = "EdgeRedirector";
        public const string CapabilitiesKeyPath = @"Software\EdgeRedirector\Capabilities";
        public const string StateKeyPath = @"Software\EdgeRedirector\State";
        public const string RegisteredAppsKeyPath = @"Software\RegisteredApplications";
        public const string UninstallKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\EdgeRedirector";
        public const string IfeoEdgeKeyPath = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\msedge.exe";
        public const string IfeoSubKeyName = "EdgeRedirector";

        private const int SHCNE_ASSOCCHANGED = 0x08000000;
        private const int SHCNF_IDLIST = 0x0000;

        [DllImport("shell32.dll")]
        private static extern void SHChangeNotify(int wEventId, int uFlags, IntPtr dwItem1, IntPtr dwItem2);

        public static string GetInstallDir()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(localAppData, "EdgeRedirector");
        }

        public static string GetRedirectorExePath()
        {
            return Path.Combine(GetInstallDir(), "EdgeRedirector.exe");
        }

        public static string GetUninstallerExePath()
        {
            return Path.Combine(GetInstallDir(), "EdgeRedirectorSetup.exe");
        }

        public static string GetProgramFilesIfeoDir()
        {
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            return Path.Combine(pf, "EdgeRedirector");
        }

        public static string GetProgramFilesIfeoExePath()
        {
            return Path.Combine(GetProgramFilesIfeoDir(), "EdgeRedirector.exe");
        }

        public static void NotifyShellAssocChanged()
        {
            try
            {
                SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST, IntPtr.Zero, IntPtr.Zero);
            }
            catch
            {
                // Non-fatal.
            }
        }

        public static bool IsAdministrator()
        {
            try
            {
                WindowsIdentity identity = WindowsIdentity.GetCurrent();
                WindowsPrincipal principal = new WindowsPrincipal(identity);
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch
            {
                return false;
            }
        }

        public static string FindEdgeExePath()
        {
            string pfx86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string[] candidates = new string[]
            {
                Path.Combine(pfx86, @"Microsoft\Edge\Application\msedge.exe"),
                Path.Combine(pf, @"Microsoft\Edge\Application\msedge.exe")
            };

            for (int i = 0; i < candidates.Length; i++)
            {
                if (File.Exists(candidates[i]))
                {
                    return candidates[i];
                }
            }

            // Fallback: App Paths registration
            try
            {
                using (RegistryKey hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                using (RegistryKey ap = hklm.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\msedge.exe", false))
                {
                    if (ap != null)
                    {
                        string val = BrowserResolver.NormalizePathSafe(ap.GetValue(null) as string);
                        if (!string.IsNullOrEmpty(val) && File.Exists(val) &&
                            string.Equals(BrowserResolver.SafeGetFileName(val), "msedge.exe", StringComparison.OrdinalIgnoreCase))
                        {
                            return val;
                        }
                    }
                }
            }
            catch
            {
            }

            return string.Empty;
        }

        public static bool IsTrustedEdgeExecutable(string candidatePath)
        {
            string norm = BrowserResolver.NormalizePathSafe(candidatePath);
            if (string.IsNullOrEmpty(norm) || !File.Exists(norm))
            {
                return false;
            }

            if (!string.Equals(BrowserResolver.SafeGetFileName(norm), "msedge.exe", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            string known = BrowserResolver.NormalizePathSafe(FindEdgeExePath());
            if (!string.IsNullOrEmpty(known) && string.Equals(norm, known, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            string pfx86 = BrowserResolver.NormalizePathSafe(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"Microsoft\Edge"));
            string pf = BrowserResolver.NormalizePathSafe(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Microsoft\Edge"));
            return (!string.IsNullOrEmpty(pfx86) && norm.StartsWith(pfx86 + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) ||
                   (!string.IsNullOrEmpty(pf) && norm.StartsWith(pf + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
        }

        public static DiagnosticInfo Diagnose()
        {
            DiagnosticInfo info = new DiagnosticInfo();
            info.InstallDir = GetInstallDir();
            info.RedirectorExePath = GetRedirectorExePath();
            info.EdgeExePath = FindEdgeExePath();
            info.EdgeInstalled = !string.IsNullOrEmpty(info.EdgeExePath);
            info.DefaultBrowser = BrowserResolver.GetSystemDefaultBrowser();

            try
            {
                using (RegistryKey stateKey = Registry.CurrentUser.OpenSubKey(StateKeyPath))
                {
                    if (stateKey != null)
                    {
                        info.InstalledVersion = stateKey.GetValue("Version") as string ?? string.Empty;
                        object holo = stateKey.GetValue("HolographicEnabled");
                        int holoVal = 0;
                        if (holo != null)
                        {
                            int.TryParse(holo.ToString(), out holoVal);
                        }
                        info.HolographicEnabled = (holoVal == 1);
                    }
                }
            }
            catch
            {
                info.InstalledVersion = string.Empty;
            }
            info.IsInstalled = File.Exists(info.RedirectorExePath) && !string.IsNullOrEmpty(info.InstalledVersion);

            info.ProtocolResolvedExe = BrowserResolver.QueryAssociationString("microsoft-edge", BrowserResolver.ASSOCSTR_EXECUTABLE) ?? string.Empty;
            info.ProtocolResolvedCommand = BrowserResolver.QueryAssociationString("microsoft-edge", BrowserResolver.ASSOCSTR_COMMAND) ?? string.Empty;
            info.ProtocolResolvedProgId = BrowserResolver.QueryAssociationString("microsoft-edge", BrowserResolver.ASSOCSTR_PROGID) ?? string.Empty;

            string normResolved = BrowserResolver.NormalizePathSafe(info.ProtocolResolvedExe);
            string normCmdExe = BrowserResolver.NormalizePathSafe(BrowserResolver.ExtractExeFromCommand(info.ProtocolResolvedCommand));
            string normOurs = BrowserResolver.NormalizePathSafe(info.RedirectorExePath);
            string normPfOurs = BrowserResolver.NormalizePathSafe(GetProgramFilesIfeoExePath());

            bool assocPointsToUs =
                (!string.IsNullOrEmpty(normResolved) &&
                 (string.Equals(normResolved, normOurs, StringComparison.OrdinalIgnoreCase) ||
                  string.Equals(normResolved, normPfOurs, StringComparison.OrdinalIgnoreCase))) ||
                (!string.IsNullOrEmpty(normCmdExe) &&
                 (string.Equals(normCmdExe, normOurs, StringComparison.OrdinalIgnoreCase) ||
                  string.Equals(normCmdExe, normPfOurs, StringComparison.OrdinalIgnoreCase))) ||
                info.ProtocolResolvedProgId.Equals(ProgIdName, StringComparison.OrdinalIgnoreCase);

            info.UserChoiceProgId = ReadRegString(Registry.CurrentUser,
                @"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\microsoft-edge\UserChoice", "ProgId");
            info.UserChoiceLatestProgId = ReadRegString(Registry.CurrentUser,
                @"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\microsoft-edge\UserChoiceLatest\ProgId", "ProgId");
            info.UserChoiceLatestHash = ReadRegString(Registry.CurrentUser,
                @"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\microsoft-edge\UserChoiceLatest", "Hash");

            string effectiveLatest = !string.IsNullOrWhiteSpace(info.UserChoiceLatestHash) ? info.UserChoiceLatestProgId : string.Empty;
            string activeEdgeProgId = !string.IsNullOrWhiteSpace(effectiveLatest) ? effectiveLatest.Trim() : (info.UserChoiceProgId ?? string.Empty).Trim();
            bool userChoiceAligned = IsUserChoiceAlignedWithUs(info.UserChoiceProgId, effectiveLatest);

            string conflict;
            string conflictErrType;
            bool hasOwned;
            info.IfeoStatus = InspectIfeoInternal(out hasOwned, out conflict, out conflictErrType);
            info.HasOwnedIfeo = hasOwned;
            info.IfeoConflictDetail = conflict;
            info.IfeoConflictErrorType = conflictErrType;

            // On non-EEA Windows 11 Build 26100-26300, when Edge is removed and UserChoiceLatest stays locked to MSEdgeHTM,
            // ShellExecuteExW("microsoft-edge:...") returns ERROR_NO_ASSOCIATION (1155) and MICROSOFT-EDGE is hidden in Default apps.
            info.ProtocolPointsToUs = assocPointsToUs && userChoiceAligned;
            info.ProtocolRedirectActive = info.ProtocolPointsToUs || (info.IfeoStatus == IfeoState.Ours);
            info.EdgeRemovedLockout = !info.EdgeInstalled && !info.ProtocolRedirectActive && IsBridgeableEdgeProgId(activeEdgeProgId);
            info.NeedsDefaultAppsConfirmation = info.IsInstalled && !info.ProtocolRedirectActive && !info.EdgeRemovedLockout;

            if (info.IfeoStatus == IfeoState.Ours)
            {
                info.ActiveMethod = "ifeo";
            }
            else if (info.ProtocolPointsToUs)
            {
                info.ActiveMethod = "protocol";
            }
            else
            {
                info.ActiveMethod = "none";
            }

            List<BrowserInfo> nonEdgeBrowsers = BrowserResolver.EnumerateInstalledBrowsers();
            info.InstalledNonEdgeBrowserCount = (nonEdgeBrowsers != null) ? nonEdgeBrowsers.Count : 0;
            info.Scenario = ClassifyScenario(
                info.IsInstalled,
                info.ProtocolRedirectActive,
                info.EdgeInstalled,
                info.EdgeRemovedLockout,
                info.IfeoStatus,
                info.InstalledNonEdgeBrowserCount);
            return info;
        }

        public static SetupScenario ClassifyScenario(
            bool isInstalled,
            bool protocolRedirectActive,
            bool edgeInstalled,
            bool edgeRemovedLockout,
            IfeoState ifeoStatus,
            int nonEdgeBrowserCount)
        {
            if (isInstalled && protocolRedirectActive)
            {
                return SetupScenario.AlreadyActive;
            }
            if (nonEdgeBrowserCount <= 0)
            {
                return SetupScenario.NoOtherBrowserInstalled;
            }
            if (!edgeInstalled && edgeRemovedLockout)
            {
                return SetupScenario.EdgeRemovedLockout;
            }
            if (edgeInstalled && ifeoStatus == IfeoState.Conflict)
            {
                return SetupScenario.ConflictReplaceOneClick;
            }
            if (edgeInstalled && !protocolRedirectActive)
            {
                return SetupScenario.ReadyOneClickIfeo;
            }
            return SetupScenario.DirectProtocolReady;
        }

        public static bool IsBridgeableEdgeProgId(string progId)
        {
            if (string.IsNullOrWhiteSpace(progId))
            {
                return false;
            }
            string p = progId.Trim();
            return p.Equals("MSEdgeHTM", StringComparison.OrdinalIgnoreCase) ||
                   p.Equals("MSEdgeBHTML", StringComparison.OrdinalIgnoreCase) ||
                   p.Equals("MSEdgeDHTML", StringComparison.OrdinalIgnoreCase) ||
                   p.Equals("MSEdgeMHT", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsUserChoiceAlignedWithUs(string userChoiceProgId, string userChoiceLatestProgId)
        {
            if (!string.IsNullOrWhiteSpace(userChoiceLatestProgId))
            {
                return string.Equals(userChoiceLatestProgId.Trim(), ProgIdName, StringComparison.OrdinalIgnoreCase);
            }
            if (!string.IsNullOrWhiteSpace(userChoiceProgId))
            {
                return string.Equals(userChoiceProgId.Trim(), ProgIdName, StringComparison.OrdinalIgnoreCase);
            }
            // Neither UserChoiceLatest nor UserChoice exists -> direct HKCU protocol key applies immediately.
            return true;
        }

        public static IfeoState InspectIfeo(out string detail)
        {
            bool hasOwned;
            return InspectIfeo(out hasOwned, out detail);
        }

        public static IfeoState InspectIfeo(out bool hasOwnedSubkey, out string detail)
        {
            string errType;
            return InspectIfeoInternal(out hasOwnedSubkey, out detail, out errType);
        }

        private static IfeoState InspectIfeoInternal(out bool hasOwnedSubkey, out string detail, out string errorType)
        {
            hasOwnedSubkey = false;
            detail = string.Empty;
            errorType = string.Empty;
            string normPfOurs = BrowserResolver.NormalizePathSafe(GetProgramFilesIfeoExePath());

            try
            {
                using (RegistryKey hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                using (RegistryKey ifeoKey = hklm.OpenSubKey(IfeoEdgeKeyPath, false))
                {
                    if (ifeoKey == null)
                    {
                        return IfeoState.None;
                    }

                    string rootDebugger = ifeoKey.GetValue("Debugger") as string;
                    if (!string.IsNullOrWhiteSpace(rootDebugger))
                    {
                        string rootExe = BrowserResolver.NormalizePathSafe(BrowserResolver.ExtractExeFromCommand(rootDebugger));
                        if (!string.IsNullOrEmpty(rootExe) && string.Equals(rootExe, normPfOurs, StringComparison.OrdinalIgnoreCase))
                        {
                            return IfeoState.Ours;
                        }
                        detail = DetectToolName(rootDebugger);
                        return IfeoState.Conflict;
                    }

                    List<string> others = new List<string>();
                    string[] subKeys = ifeoKey.GetSubKeyNames();
                    for (int i = 0; i < subKeys.Length; i++)
                    {
                        string name = subKeys[i];
                        using (RegistryKey sub = ifeoKey.OpenSubKey(name, false))
                        {
                            if (sub == null)
                            {
                                continue;
                            }

                            string owner = sub.GetValue(OwnerValueName) as string;
                            string dbg = sub.GetValue("Debugger") as string;
                            if (string.Equals(name, IfeoSubKeyName, StringComparison.OrdinalIgnoreCase) &&
                                !string.IsNullOrEmpty(owner))
                            {
                                hasOwnedSubkey = true;
                            }
                            else if (!string.IsNullOrWhiteSpace(dbg))
                            {
                                string tool = DetectToolName(dbg);
                                if (!others.Contains(tool))
                                {
                                    others.Add(tool);
                                }
                            }
                        }
                    }

                    if (others.Count > 0)
                    {
                        detail = string.Join(", ", others.ToArray());
                        return IfeoState.Conflict;
                    }

                    return hasOwnedSubkey ? IfeoState.Ours : IfeoState.None;
                }
            }
            catch (Exception ex)
            {
                errorType = ex.GetType().Name;
                detail = string.Empty;
                return IfeoState.Conflict;
            }
        }

        public static string FormatIfeoConflictDetail(DiagnosticInfo diag)
        {
            if (diag == null)
            {
                return string.Empty;
            }
            if (!string.IsNullOrEmpty(diag.IfeoConflictErrorType))
            {
                return Strings.F("err.inspect_failed", diag.IfeoConflictErrorType);
            }
            if (string.Equals(diag.IfeoConflictDetail, "__OTHER__", StringComparison.Ordinal))
            {
                return Strings.T("tool.other_redirector");
            }
            return diag.IfeoConflictDetail ?? string.Empty;
        }

        private static string DetectToolName(string debuggerValue)
        {
            if (debuggerValue.IndexOf("MSEdgeRedirect", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "MSEdgeRedirect";
            }
            if (debuggerValue.IndexOf("EdgeDeflector", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "EdgeDeflector";
            }
            if (debuggerValue.IndexOf("ChrEdgeFkOff", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "ChrEdgeFkOff";
            }
            string exe = BrowserResolver.ExtractExeFromCommand(debuggerValue);
            string name = BrowserResolver.SafeGetFileNameWithoutExtension(exe);
            return string.IsNullOrEmpty(name) ? "__OTHER__" : name;
        }

        public static void RegisterHkcu(string redirectorExePath, string uninstallerExePath, bool handleHolographic)
        {
            string cmd = "\"" + redirectorExePath + "\" --protocol \"%1\"";
            string icon = "\"" + redirectorExePath + "\",0";

            WriteProtocolKey("microsoft-edge", "URL:Microsoft Edge Protocol (EdgeRedirector)", cmd, icon);

            if (handleHolographic)
            {
                WriteProtocolKey("microsoft-edge-holographic", "URL:Microsoft Edge Holographic Protocol (EdgeRedirector)", cmd, icon);
            }
            else
            {
                DeleteProtocolKeyIfOwned("microsoft-edge-holographic", redirectorExePath);
            }

            // Ensure any older test-build HKCU\Software\Classes\MSEdgeHTM owned by us is cleaned up.
            DeleteProtocolKeyIfOwned("MSEdgeHTM", redirectorExePath);

            using (RegistryKey progIdKey = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + ProgIdName))
            {
                progIdKey.SetValue(null, "EdgeRedirector URL Handler", RegistryValueKind.String);
                progIdKey.SetValue("URL Protocol", "", RegistryValueKind.String);
                progIdKey.SetValue("FriendlyTypeName", "EdgeRedirector", RegistryValueKind.String);
                progIdKey.SetValue(OwnerValueName, Version, RegistryValueKind.String);
                using (RegistryKey iconKey = progIdKey.CreateSubKey("DefaultIcon"))
                {
                    iconKey.SetValue(null, icon, RegistryValueKind.String);
                }
                using (RegistryKey appInfoKey = progIdKey.CreateSubKey("Application"))
                {
                    appInfoKey.SetValue("ApplicationName", AppName, RegistryValueKind.String);
                    appInfoKey.SetValue("ApplicationDescription", "Redirects microsoft-edge: links to your system default browser.", RegistryValueKind.String);
                    appInfoKey.SetValue("ApplicationIcon", icon, RegistryValueKind.String);
                }
                using (RegistryKey cmdKey = progIdKey.CreateSubKey(@"shell\open\command"))
                {
                    cmdKey.SetValue(null, cmd, RegistryValueKind.String);
                }
            }

            using (RegistryKey capKey = Registry.CurrentUser.CreateSubKey(CapabilitiesKeyPath))
            {
                capKey.SetValue("ApplicationName", AppName, RegistryValueKind.String);
                capKey.SetValue("ApplicationDescription", "Redirects microsoft-edge: links to your system default browser.", RegistryValueKind.String);
                capKey.SetValue("ApplicationIcon", icon, RegistryValueKind.String);
                capKey.SetValue(OwnerValueName, Version, RegistryValueKind.String);
                using (RegistryKey assocKey = capKey.CreateSubKey("URLAssociations"))
                {
                    assocKey.SetValue("microsoft-edge", ProgIdName, RegistryValueKind.String);
                    if (handleHolographic)
                    {
                        assocKey.SetValue("microsoft-edge-holographic", ProgIdName, RegistryValueKind.String);
                    }
                    else
                    {
                        assocKey.DeleteValue("microsoft-edge-holographic", false);
                    }
                }
            }

            using (RegistryKey regAppsKey = Registry.CurrentUser.CreateSubKey(RegisteredAppsKeyPath))
            {
                regAppsKey.SetValue(AppName, CapabilitiesKeyPath, RegistryValueKind.String);
            }

            using (RegistryKey uninstKey = Registry.CurrentUser.CreateSubKey(UninstallKeyPath))
            {
                uninstKey.SetValue("DisplayName", AppName, RegistryValueKind.String);
                uninstKey.SetValue("DisplayVersion", Version, RegistryValueKind.String);
                uninstKey.SetValue("Publisher", "EdgeRedirector", RegistryValueKind.String);
                uninstKey.SetValue("InstallLocation", Path.GetDirectoryName(redirectorExePath), RegistryValueKind.String);
                uninstKey.SetValue("DisplayIcon", icon, RegistryValueKind.String);
                uninstKey.SetValue("UninstallString", "\"" + uninstallerExePath + "\" /uninstall", RegistryValueKind.String);
                uninstKey.SetValue("QuietUninstallString", "\"" + uninstallerExePath + "\" /uninstall /S", RegistryValueKind.String);
                uninstKey.SetValue("NoModify", 0, RegistryValueKind.DWord);
                uninstKey.SetValue("NoRepair", 0, RegistryValueKind.DWord);
                uninstKey.SetValue("EstimatedSize", 200, RegistryValueKind.DWord);
                uninstKey.SetValue(OwnerValueName, Version, RegistryValueKind.String);
            }

            bool hasOwnedIfeo;
            string ignored;
            InspectIfeo(out hasOwnedIfeo, out ignored);

            using (RegistryKey stateKey = Registry.CurrentUser.CreateSubKey(StateKeyPath))
            {
                stateKey.SetValue("Version", Version, RegistryValueKind.String);
                stateKey.SetValue("ExePath", redirectorExePath, RegistryValueKind.String);
                stateKey.SetValue("InstalledUtc", DateTime.UtcNow.ToString("o"), RegistryValueKind.String);
                stateKey.SetValue("HolographicEnabled", handleHolographic ? 1 : 0, RegistryValueKind.DWord);
                stateKey.SetValue("IfeoInstalled", hasOwnedIfeo ? 1 : 0, RegistryValueKind.DWord);
                stateKey.DeleteValue("BridgedProgId", false);
                stateKey.SetValue(OwnerValueName, Version, RegistryValueKind.String);
            }

            NotifyShellAssocChanged();
        }

        private static void WriteProtocolKey(string scheme, string description, string cmd, string icon)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + scheme))
            {
                key.SetValue(null, description, RegistryValueKind.String);
                key.SetValue("URL Protocol", "", RegistryValueKind.String);
                key.SetValue(OwnerValueName, Version, RegistryValueKind.String);
                using (RegistryKey iconKey = key.CreateSubKey("DefaultIcon"))
                {
                    iconKey.SetValue(null, icon, RegistryValueKind.String);
                }
                using (RegistryKey cmdKey = key.CreateSubKey(@"shell\open\command"))
                {
                    cmdKey.SetValue(null, cmd, RegistryValueKind.String);
                }
            }
        }

        public static void UnregisterHkcu()
        {
            string exePath = GetRedirectorExePath();
            string recordedBridged = ReadRegString(Registry.CurrentUser, StateKeyPath, "BridgedProgId");
            DeleteProtocolKeyIfOwned("microsoft-edge", exePath);
            DeleteProtocolKeyIfOwned("microsoft-edge-holographic", exePath);
            if (!string.IsNullOrEmpty(recordedBridged) && IsBridgeableEdgeProgId(recordedBridged))
            {
                DeleteProtocolKeyIfOwned(recordedBridged.Trim(), exePath);
            }
            // Safety sweep in case State key was already missing.
            DeleteProtocolKeyIfOwned("MSEdgeHTM", exePath);

            try
            {
                using (RegistryKey progIdKey = Registry.CurrentUser.OpenSubKey(@"Software\Classes\" + ProgIdName, false))
                {
                    if (progIdKey != null && progIdKey.GetValue(OwnerValueName) != null)
                    {
                        Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\" + ProgIdName, false);
                    }
                }
            }
            catch { }

            try
            {
                using (RegistryKey regAppsKey = Registry.CurrentUser.OpenSubKey(RegisteredAppsKeyPath, true))
                {
                    if (regAppsKey != null)
                    {
                        string val = regAppsKey.GetValue(AppName) as string;
                        if (string.Equals(val, CapabilitiesKeyPath, StringComparison.OrdinalIgnoreCase))
                        {
                            regAppsKey.DeleteValue(AppName, false);
                        }
                    }
                }
            }
            catch { }

            try
            {
                Registry.CurrentUser.DeleteSubKeyTree(@"Software\EdgeRedirector", false);
            }
            catch { }

            try
            {
                Registry.CurrentUser.DeleteSubKeyTree(UninstallKeyPath, false);
            }
            catch { }

            NotifyShellAssocChanged();
        }

        private static void DeleteProtocolKeyIfOwned(string scheme, string expectedExePath)
        {
            string subPath = @"Software\Classes\" + scheme;
            string normExpected = BrowserResolver.NormalizePathSafe(expectedExePath);
            try
            {
                bool owned = false;
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(subPath, false))
                {
                    if (key == null)
                    {
                        return;
                    }

                    if (key.GetValue(OwnerValueName) != null)
                    {
                        owned = true;
                    }
                    else
                    {
                        using (RegistryKey cmdKey = key.OpenSubKey(@"shell\open\command", false))
                        {
                            string cmd = (cmdKey != null) ? (cmdKey.GetValue(null) as string) : null;
                            string cmdExe = BrowserResolver.NormalizePathSafe(BrowserResolver.ExtractExeFromCommand(cmd));
                            if (!string.IsNullOrEmpty(cmdExe) &&
                                !string.IsNullOrEmpty(normExpected) &&
                                string.Equals(cmdExe, normExpected, StringComparison.OrdinalIgnoreCase))
                            {
                                owned = true;
                            }
                        }
                    }
                }

                if (owned)
                {
                    Registry.CurrentUser.DeleteSubKeyTree(subPath, false);
                }
            }
            catch
            {
                // Non-fatal.
            }
        }

        public static int ApplyIfeoFromEmbeddedResource(Assembly setupAssembly, out string message)
        {
            return ApplyIfeoFromEmbeddedResource(setupAssembly, false, out message);
        }

        public static int ApplyIfeoFromEmbeddedResource(Assembly setupAssembly, bool replaceConflict, out string message)
        {
            message = string.Empty;
            if (!IsAdministrator())
            {
                message = "Elevation required.";
                return 5;
            }

            string edgeExe = FindEdgeExePath();
            if (string.IsNullOrEmpty(edgeExe))
            {
                message = "Microsoft Edge is not installed.";
                return 3;
            }

            bool hasOwned;
            string conflict;
            IfeoState state = InspectIfeo(out hasOwned, out conflict);
            if (state == IfeoState.Conflict && !replaceConflict)
            {
                message = "Third-party IFEO entry detected: " + conflict;
                return 6;
            }

            try
            {
                // Extract directly from embedded resource inside the elevated setup binary (NEVER copy from user-writable %LOCALAPPDATA%).
                string pfDir = GetProgramFilesIfeoDir();
                string pfExe = GetProgramFilesIfeoExePath();
                if (!Directory.Exists(pfDir))
                {
                    Directory.CreateDirectory(pfDir);
                }

                using (Stream resStream = setupAssembly.GetManifestResourceStream("EdgeRedirector.exe"))
                {
                    if (resStream == null)
                    {
                        message = "Embedded EdgeRedirector.exe resource not found.";
                        return 1;
                    }

                    string tempExe = pfExe + ".tmp." + Guid.NewGuid().ToString("N");
                    using (FileStream fs = new FileStream(tempExe, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        resStream.CopyTo(fs);
                    }
                    try
                    {
                        if (File.Exists(pfExe))
                        {
                            File.Replace(tempExe, pfExe, null);
                        }
                        else
                        {
                            File.Move(tempExe, pfExe);
                        }
                    }
                    catch
                    {
                        try { if (File.Exists(tempExe)) File.Delete(tempExe); } catch { }
                        throw;
                    }
                }

                using (RegistryKey hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                using (RegistryKey ifeoKey = hklm.CreateSubKey(IfeoEdgeKeyPath))
                {
                    if (replaceConflict)
                    {
                        // Remove conflicting root Debugger value if present.
                        if (ifeoKey.GetValue("Debugger") != null)
                        {
                            ifeoKey.DeleteValue("Debugger", false);
                        }

                        // Remove ONLY conflicting subkeys (other than our own EdgeRedirector key) that register a Debugger.
                        string[] existingSubKeys = ifeoKey.GetSubKeyNames();
                        for (int i = 0; i < existingSubKeys.Length; i++)
                        {
                            string subName = existingSubKeys[i];
                            if (string.Equals(subName, IfeoSubKeyName, StringComparison.OrdinalIgnoreCase))
                            {
                                continue;
                            }
                            bool hasDebugger = false;
                            using (RegistryKey otherSub = ifeoKey.OpenSubKey(subName, false))
                            {
                                if (otherSub != null)
                                {
                                    string dbgVal = otherSub.GetValue("Debugger") as string;
                                    if (!string.IsNullOrWhiteSpace(dbgVal))
                                    {
                                        hasDebugger = true;
                                    }
                                }
                            }
                            if (hasDebugger)
                            {
                                ifeoKey.DeleteSubKeyTree(subName, false);
                            }
                        }
                    }

                    ifeoKey.SetValue("UseFilter", 1, RegistryValueKind.DWord);
                    using (RegistryKey sub = ifeoKey.CreateSubKey(IfeoSubKeyName))
                    {
                        sub.SetValue(OwnerValueName, Version, RegistryValueKind.String);
                        sub.SetValue("FilterFullPath", edgeExe, RegistryValueKind.String);
                        sub.SetValue("Debugger", "\"" + pfExe + "\" --ifeo", RegistryValueKind.String);
                    }
                }

                message = replaceConflict
                    ? ("IFEO replaced and applied for " + edgeExe)
                    : ("IFEO applied for " + edgeExe);
                return 0;
            }
            catch (UnauthorizedAccessException)
            {
                message = "Elevation required.";
                return 5;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return 1;
            }
        }

        public static int RemoveIfeo(out string message)
        {
            message = string.Empty;
            bool hasOwnedSubkey;
            string detail;
            InspectIfeo(out hasOwnedSubkey, out detail);

            // Always remove our own EdgeRedirector subkey even when a third-party tool coexists!
            if (!hasOwnedSubkey)
            {
                message = "No EdgeRedirector-owned IFEO entry to remove.";
                return 0;
            }

            if (!IsAdministrator())
            {
                message = "Elevation required to remove EdgeRedirector IFEO entry.";
                return 5;
            }

            try
            {
                using (RegistryKey hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                using (RegistryKey ifeoKey = hklm.OpenSubKey(IfeoEdgeKeyPath, true))
                {
                    if (ifeoKey != null)
                    {
                        using (RegistryKey sub = ifeoKey.OpenSubKey(IfeoSubKeyName, false))
                        {
                            if (sub != null && sub.GetValue(OwnerValueName) != null)
                            {
                                ifeoKey.DeleteSubKeyTree(IfeoSubKeyName, false);
                            }
                        }

                        // Only remove UseFilter and parent key if zero subkeys and zero Debugger remain.
                        if (ifeoKey.GetSubKeyNames().Length == 0 && ifeoKey.GetValue("Debugger") == null)
                        {
                            ifeoKey.DeleteValue("UseFilter", false);
                            if (ifeoKey.GetValueNames().Length == 0)
                            {
                                hklm.DeleteSubKey(IfeoEdgeKeyPath, false);
                            }
                        }
                    }
                }

                string pfDir = GetProgramFilesIfeoDir();
                if (Directory.Exists(pfDir))
                {
                    try
                    {
                        Directory.Delete(pfDir, true);
                    }
                    catch { }
                }

                message = "EdgeRedirector IFEO entry removed.";
                return 0;
            }
            catch (UnauthorizedAccessException)
            {
                message = "Elevation required.";
                return 5;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return 1;
            }
        }

        private static string ReadRegString(RegistryKey root, string subKeyPath, string valueName)
        {
            try
            {
                using (RegistryKey key = root.OpenSubKey(subKeyPath, false))
                {
                    if (key == null)
                    {
                        return string.Empty;
                    }
                    return key.GetValue(valueName) as string ?? string.Empty;
                }
            }
            catch
            {
                return string.Empty;
            }
        }
    }
}

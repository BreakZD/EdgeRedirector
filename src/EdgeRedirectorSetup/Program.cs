using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using EdgeRedirector.Shared;

namespace EdgeRedirectorSetup
{
    internal static class Program
    {
        private const int STD_OUTPUT_HANDLE = -11;
        private const int ATTACH_PARENT_PROCESS = -1;
        private const uint FILE_TYPE_UNKNOWN = 0x0000;
        private const uint FILE_TYPE_DISK = 0x0001;
        private const uint FILE_TYPE_PIPE = 0x0003;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr GetStdHandle(int nStdHandle);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool AttachConsole(int dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint GetFileType(IntPtr hFile);

        [STAThread]
        private static int Main(string[] args)
        {
            ConfigStore initialCfg = ConfigStore.LoadReadOnly();
            Strings.CurrentLanguage = initialCfg.Language;

            if (args != null && args.Length > 0)
            {
                return RunCli(args);
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new WizardForm(false));
            return 0;
        }

        private static int RunCli(string[] args)
        {
            bool silent = false;
            bool doUninstall = false;
            bool doStatus = false;
            bool doIfeoApply = false;
            bool doIfeoRemove = false;
            bool replaceConflict = false;
            bool doBrowserSet = false;
            bool langSpecified = false;
            string browserArg = null;
            string langArg = null;

            for (int i = 0; i < args.Length; i++)
            {
                string raw = args[i];
                if (string.IsNullOrWhiteSpace(raw))
                {
                    continue;
                }

                string lower = raw.Trim().ToLowerInvariant();
                if (lower == "/s" || lower == "-s" || lower == "--silent")
                {
                    silent = true;
                }
                else if (lower == "/uninstall" || lower == "-uninstall" || lower == "--uninstall")
                {
                    doUninstall = true;
                }
                else if (lower == "/status" || lower == "-status" || lower == "--status")
                {
                    doStatus = true;
                }
                else if (lower == "/ifeo-apply" || lower == "--ifeo-apply")
                {
                    doIfeoApply = true;
                }
                else if (lower == "/replace" || lower == "--replace")
                {
                    replaceConflict = true;
                }
                else if (lower == "/ifeo-remove" || lower == "--ifeo-remove")
                {
                    doIfeoRemove = true;
                }
                else if (lower.StartsWith("/browser=", StringComparison.Ordinal) || lower.StartsWith("--browser=", StringComparison.Ordinal))
                {
                    doBrowserSet = true;
                    int eq = raw.IndexOf('=');
                    browserArg = raw.Substring(eq + 1).Trim();
                }
                else if (lower == "/browser" || lower == "--browser")
                {
                    if (i + 1 >= args.Length)
                    {
                        WriteCliOutput("error=missing argument for /browser");
                        return 2;
                    }
                    doBrowserSet = true;
                    browserArg = args[++i].Trim();
                }
                else if (lower.StartsWith("/lang=", StringComparison.Ordinal) || lower.StartsWith("--lang=", StringComparison.Ordinal))
                {
                    langSpecified = true;
                    int eq = raw.IndexOf('=');
                    langArg = raw.Substring(eq + 1).Trim().ToLowerInvariant();
                }
                else if (lower == "/lang" || lower == "--lang")
                {
                    if (i + 1 >= args.Length)
                    {
                        WriteCliOutput("error=missing argument for /lang");
                        return 2;
                    }
                    langSpecified = true;
                    langArg = args[++i].Trim().ToLowerInvariant();
                }
                else if (lower == "/?" || lower == "-h" || lower == "--help")
                {
                    WriteCliOutput(
                        "EdgeRedirectorSetup v" + RegistryManager.Version + Environment.NewLine +
                        "Usage:" + Environment.NewLine +
                        "  (no args)              Launch GUI setup wizard (English default, Korean selectable)" + Environment.NewLine +
                        "  /lang <en|ko>          Launch or run with specified UI language" + Environment.NewLine +
                        "  /S                     Silent install (preserves existing config.ini)" + Environment.NewLine +
                        "  /uninstall [/S]        Uninstall (GUI or silent)" + Environment.NewLine +
                        "  /status                Read-only status output (key=value)" + Environment.NewLine +
                        "  /browser <path|auto>   Set custom browser or revert to auto" + Environment.NewLine +
                        "  /ifeo-apply [/replace] (Admin) Apply Edge IFEO hook (optional conflict replace)" + Environment.NewLine +
                        "  /ifeo-remove           (Admin) Remove EdgeRedirector-owned IFEO hook");
                    return 0;
                }
                else
                {
                    WriteCliOutput("error=unknown option: " + raw);
                    return 2;
                }
            }

            if (langSpecified)
            {
                if (langArg != "en" && langArg != "ko")
                {
                    WriteCliOutput("error=invalid language (expected en or ko): " + langArg);
                    return 2;
                }
                Strings.CurrentLanguage = langArg;
            }

            // Reject mutually exclusive action flags explicitly.
            int actionCount = (doUninstall ? 1 : 0) + (doStatus ? 1 : 0) + (doIfeoApply ? 1 : 0) + (doIfeoRemove ? 1 : 0) + (doBrowserSet ? 1 : 0);
            if (actionCount > 1)
            {
                WriteCliOutput("error=conflicting options specified");
                return 2;
            }

            // Allow `/lang en|ko` alone to launch the GUI in the requested language.
            if (actionCount == 0 && !silent && langSpecified)
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new WizardForm(false));
                return 0;
            }

            if (doStatus)
            {
                return HandleStatus();
            }

            if (doBrowserSet)
            {
                return HandleBrowserSet(browserArg);
            }

            if (replaceConflict && !doIfeoApply)
            {
                WriteCliOutput("error=/replace requires /ifeo-apply");
                return 2;
            }

            if (doIfeoApply)
            {
                string msg;
                // Extract directly from our embedded resource rather than copying from user-writable %LOCALAPPDATA%.
                int code = RegistryManager.ApplyIfeoFromEmbeddedResource(Assembly.GetExecutingAssembly(), replaceConflict, out msg);
                WriteCliOutput((code == 0 ? "ok=" : "error=") + msg);
                return code;
            }

            if (doIfeoRemove)
            {
                string msg;
                int code = RegistryManager.RemoveIfeo(out msg);
                WriteCliOutput((code == 0 ? "ok=" : "error=") + msg);
                return code;
            }

            if (doUninstall)
            {
                if (!silent)
                {
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    Application.Run(new WizardForm(true));
                    return 0;
                }

                try
                {
                    int code = SetupEngine.Uninstall(true, null);
                    WriteCliOutput(code == 0 ? "uninstalled=true" : "error=uninstall failed (code " + code + ")");
                    return code;
                }
                catch (Exception ex)
                {
                    WriteCliOutput("error=" + ex.Message);
                    return 1;
                }
            }

            if (silent)
            {
                try
                {
                    ConfigStore cfg = new ConfigStore();
                    cfg.Language = Strings.CurrentLanguage;
                    DiagnosticInfo diag = SetupEngine.Install(cfg, true, null);
                    WriteCliOutput("installed=true" + Environment.NewLine + "protocol_points_to_us=" + (diag.ProtocolPointsToUs ? "true" : "false"));
                    return 0;
                }
                catch (Exception ex)
                {
                    WriteCliOutput("error=" + ex.Message);
                    return 1;
                }
            }

            return 2;
        }

        private static int HandleStatus()
        {
            DiagnosticInfo diag = RegistryManager.Diagnose();
            ConfigStore cfg = ConfigStore.LoadReadOnly();
            string resolvedTarget = BrowserResolver.ResolveTargetExe(cfg) ?? string.Empty;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("installed=" + (diag.IsInstalled ? "true" : "false"));
            sb.AppendLine("install_path=" + diag.InstallDir);
            sb.AppendLine("version=" + (string.IsNullOrEmpty(diag.InstalledVersion) ? RegistryManager.Version : diag.InstalledVersion));
            sb.AppendLine("protocol_handler=" + diag.ProtocolResolvedExe);
            sb.AppendLine("protocol_progid=" + diag.ProtocolResolvedProgId);
            sb.AppendLine("protocol_points_to_us=" + (diag.ProtocolPointsToUs ? "true" : "false"));
            sb.AppendLine("protocol_redirect_active=" + (diag.ProtocolRedirectActive ? "true" : "false"));
            sb.AppendLine("active_method=" + (string.IsNullOrEmpty(diag.ActiveMethod) ? "none" : diag.ActiveMethod));
            sb.AppendLine("scenario=" + diag.Scenario.ToString());
            sb.AppendLine("edge_removed_lockout=" + (diag.EdgeRemovedLockout ? "true" : "false"));
            sb.AppendLine("needs_default_apps_confirm=" + (diag.NeedsDefaultAppsConfirmation ? "true" : "false"));
            sb.AppendLine("mode=" + (string.Equals(cfg.Mode, "custom", StringComparison.OrdinalIgnoreCase) ? "override" : "dynamic"));
            sb.AppendLine("config_path=" + ConfigStore.GetConfigPath());
            sb.AppendLine("custom_browser=" + (cfg.CustomBrowserPath ?? string.Empty));
            sb.AppendLine("default_browser=" + (diag.DefaultBrowser != null ? diag.DefaultBrowser.DisplayName : string.Empty));
            sb.AppendLine("default_browser_exe=" + (diag.DefaultBrowser != null ? diag.DefaultBrowser.ExePath : string.Empty));
            sb.AppendLine("resolved_browser=" + resolvedTarget);
            sb.AppendLine("edge_installed=" + (diag.EdgeInstalled ? "true" : "false"));
            sb.AppendLine("edge_is_default=" + ((diag.DefaultBrowser != null && diag.DefaultBrowser.IsEdge) ? "true" : "false"));
            sb.AppendLine("userchoice_progid=" + (diag.UserChoiceProgId ?? string.Empty));
            sb.AppendLine("userchoice_latest_progid=" + (diag.UserChoiceLatestProgId ?? string.Empty));

            string ifeoText = "none";
            if (diag.IfeoStatus == IfeoState.Ours)
            {
                ifeoText = "ours";
            }
            else if (diag.IfeoStatus == IfeoState.Conflict)
            {
                ifeoText = "conflict:" + diag.IfeoConflictDetail;
            }
            sb.AppendLine("ifeo_state=" + ifeoText);

            System.Collections.Generic.List<BrowserInfo> detected = BrowserResolver.EnumerateInstalledBrowsers();
            System.Collections.Generic.List<string> detectedNames = new System.Collections.Generic.List<string>();
            for (int i = 0; i < detected.Count; i++)
            {
                if (detected[i] != null)
                {
                    detectedNames.Add(detected[i].ToString());
                }
            }
            sb.AppendLine("detected_browsers=" + detectedNames.Count);
            sb.AppendLine("detected_browser_names=" + string.Join(", ", detectedNames.ToArray()));

            WriteCliOutput(sb.ToString().TrimEnd());

            if (!diag.IsInstalled)
            {
                return 4;
            }

            if (string.Equals(cfg.Mode, "custom", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrEmpty(cfg.CustomBrowserPath) ||
                    !File.Exists(cfg.CustomBrowserPath) ||
                    BrowserResolver.IsBlockedTarget(cfg.CustomBrowserPath, null))
                {
                    return 3;
                }
            }
            else if (diag.DefaultBrowser != null && (diag.DefaultBrowser.IsSelf || (diag.DefaultBrowser.IsEdge && string.IsNullOrEmpty(resolvedTarget))))
            {
                return 3;
            }

            return 0;
        }

        private static int HandleBrowserSet(string browserArg)
        {
            ConfigStore cfg = ConfigStore.LoadReadOnly();
            if (string.IsNullOrEmpty(browserArg) || string.Equals(browserArg, "auto", StringComparison.OrdinalIgnoreCase))
            {
                cfg.Mode = "auto";
                cfg.CustomBrowserPath = string.Empty;
                cfg.Save();
                WriteCliOutput("mode=dynamic");
                return 0;
            }

            if (!BrowserResolver.HasValidExePathChars(browserArg))
            {
                WriteCliOutput("error=invalid path characters: " + browserArg);
                return 2;
            }

            string normalized = BrowserResolver.NormalizePathSafe(browserArg);
            if (string.IsNullOrEmpty(normalized))
            {
                WriteCliOutput("error=invalid browser path: " + browserArg);
                return 2;
            }

            if (!string.Equals(Path.GetExtension(normalized), ".exe", StringComparison.OrdinalIgnoreCase))
            {
                WriteCliOutput("error=browser path must be an .exe file: " + normalized);
                return 2;
            }

            if (BrowserResolver.IsBlockedTarget(normalized, null))
            {
                WriteCliOutput("error=cannot target Edge or EdgeRedirector (loop guard)");
                return 3;
            }

            if (!File.Exists(normalized))
            {
                WriteCliOutput("error=browser executable not found: " + normalized);
                return 1;
            }

            cfg.Mode = "custom";
            cfg.CustomBrowserPath = normalized;
            cfg.Save();
            WriteCliOutput("mode=override" + Environment.NewLine + "browser=" + normalized);
            return 0;
        }

        private static void WriteCliOutput(string text)
        {
            if (text == null)
            {
                return;
            }

            IntPtr hOut = GetStdHandle(STD_OUTPUT_HANDLE);
            uint fileType = (hOut != IntPtr.Zero && hOut != new IntPtr(-1)) ? GetFileType(hOut) : FILE_TYPE_UNKNOWN;
            bool isRedirected = (fileType == FILE_TYPE_PIPE || fileType == FILE_TYPE_DISK);

            if (isRedirected)
            {
                try
                {
                    Stream stdout = Console.OpenStandardOutput();
                    byte[] bytes = Encoding.UTF8.GetBytes(text + Environment.NewLine);
                    stdout.Write(bytes, 0, bytes.Length);
                    stdout.Flush();
                    return;
                }
                catch
                {
                }
            }

            if (AttachConsole(ATTACH_PARENT_PROCESS))
            {
                try
                {
                    Console.OutputEncoding = Encoding.UTF8;
                    Console.WriteLine(text);
                }
                catch
                {
                }
            }
        }
    }
}

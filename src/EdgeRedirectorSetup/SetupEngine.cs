using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using EdgeRedirector.Shared;

namespace EdgeRedirectorSetup
{
    public static class SetupEngine
    {
        public static DiagnosticInfo Install(ConfigStore config, bool preserveExistingConfig, Action<string> log)
        {
            string installDir = RegistryManager.GetInstallDir();
            string redirectorExe = RegistryManager.GetRedirectorExePath();
            string uninstallerExe = RegistryManager.GetUninstallerExePath();

            if (!Directory.Exists(installDir))
            {
                Directory.CreateDirectory(installDir);
            }

            if (log != null)
            {
                log(Strings.T("eng.saving_files"));
            }

            ExtractEmbeddedRedirector(redirectorExe);

            string selfExe = Process.GetCurrentProcess().MainModule.FileName;
            string normSelf = BrowserResolver.NormalizePathSafe(selfExe);
            string normDest = BrowserResolver.NormalizePathSafe(uninstallerExe);
            if (!string.Equals(normSelf, normDest, StringComparison.OrdinalIgnoreCase))
            {
                string tempSetup = uninstallerExe + ".tmp." + Guid.NewGuid().ToString("N");
                File.Copy(selfExe, tempSetup, true);
                if (File.Exists(uninstallerExe))
                {
                    File.Replace(tempSetup, uninstallerExe, null);
                }
                else
                {
                    File.Move(tempSetup, uninstallerExe);
                }
            }

            string configPath = ConfigStore.GetConfigPath();
            ConfigStore effectiveConfig = config;
            if (preserveExistingConfig && File.Exists(configPath))
            {
                effectiveConfig = ConfigStore.LoadFromPath(configPath);
                if (log != null)
                {
                    log(Strings.T("eng.keep_config"));
                }
            }
            else
            {
                effectiveConfig.Save();
                if (log != null)
                {
                    log(Strings.T("eng.saved_config"));
                }
            }

            if (log != null)
            {
                log(Strings.T("eng.registering"));
            }

            RegistryManager.RegisterHkcu(redirectorExe, uninstallerExe, effectiveConfig.HandleHolographic);

            DiagnosticInfo diag = RegistryManager.Diagnose();
            if (log != null)
            {
                if (diag.ProtocolRedirectActive)
                {
                    log(Strings.T("eng.done_auto"));
                }
                else
                {
                    log(Strings.T("eng.done_manual"));
                }
            }

            return diag;
        }

        public static int Uninstall(bool silent, Action<string> log)
        {
            bool hasOwnedIfeo;
            string conflict;
            RegistryManager.InspectIfeo(out hasOwnedIfeo, out conflict);

            // CRITICAL: Always remove our own HKLM IFEO subkey (even when third-party tools coexist) BEFORE deleting binaries.
            if (hasOwnedIfeo)
            {
                if (RegistryManager.IsAdministrator())
                {
                    string ifeoMsg;
                    int code = RegistryManager.RemoveIfeo(out ifeoMsg);
                    if (code != 0)
                    {
                        if (log != null)
                        {
                            log(Strings.F("eng.ifeo_remove_fail", ifeoMsg));
                        }
                        return code;
                    }
                    if (log != null)
                    {
                        log(Strings.T("eng.ifeo_removed"));
                    }
                }
                else
                {
                    if (silent)
                    {
                        return 5;
                    }

                    string selfExe = Process.GetCurrentProcess().MainModule.FileName;
                    ProcessStartInfo psi = new ProcessStartInfo();
                    psi.FileName = selfExe;
                    psi.Arguments = "/ifeo-remove /S";
                    psi.UseShellExecute = true;
                    psi.Verb = "runas";
                    try
                    {
                        Process proc = Process.Start(psi);
                        if (proc != null)
                        {
                            proc.WaitForExit();
                            if (proc.ExitCode != 0)
                            {
                                return proc.ExitCode;
                            }
                        }
                    }
                    catch
                    {
                        return 5;
                    }
                }
            }

            if (log != null)
            {
                log(Strings.T("eng.unregistering"));
            }
            RegistryManager.UnregisterHkcu();

            string installDir = RegistryManager.GetInstallDir();
            if (!Directory.Exists(installDir))
            {
                if (log != null)
                {
                    log(Strings.T("eng.removed_none"));
                }
                return 0;
            }

            string selfPath = BrowserResolver.NormalizePathSafe(Process.GetCurrentProcess().MainModule.FileName);
            string normDir = BrowserResolver.NormalizePathSafe(installDir);
            bool runningInsideInstallDir = selfPath.StartsWith(normDir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

            TryDeleteFile(ConfigStore.GetConfigPath());
            TryDeleteFile(RegistryManager.GetRedirectorExePath());

            if (runningInsideInstallDir)
            {
                ScheduleSelfFolderDeletion(normDir);
                if (log != null)
                {
                    log(Strings.T("eng.removed_delayed"));
                }
            }
            else
            {
                TryDeleteFile(RegistryManager.GetUninstallerExePath());
                try
                {
                    Directory.Delete(normDir, true);
                }
                catch
                {
                    ScheduleSelfFolderDeletion(normDir);
                }

                if (log != null)
                {
                    log(Strings.T("eng.removed_all"));
                }
            }

            return 0;
        }

        private static void ExtractEmbeddedRedirector(string destinationPath)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream stream = asm.GetManifestResourceStream("EdgeRedirector.exe"))
            {
                if (stream == null)
                {
                    throw new InvalidOperationException(Strings.T("eng.res_missing"));
                }

                string tempPath = destinationPath + ".tmp." + Guid.NewGuid().ToString("N");
                using (FileStream fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.CopyTo(fs);
                }

                try
                {
                    if (File.Exists(destinationPath))
                    {
                        File.Replace(tempPath, destinationPath, null);
                    }
                    else
                    {
                        File.Move(tempPath, destinationPath);
                    }
                }
                catch
                {
                    TryDeleteFile(tempPath);
                    throw;
                }
            }
        }

        private static void TryDeleteFile(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
                // Will be removed by folder cleanup.
            }
        }

        private static void ScheduleSelfFolderDeletion(string installDir)
        {
            string expected = BrowserResolver.NormalizePathSafe(RegistryManager.GetInstallDir());
            string actual = BrowserResolver.NormalizePathSafe(installDir);
            if (!string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            // Pass target directory via env var and invoke cmd.exe with /d (disables AutoRun)
            // and CWD=%TEMP% so special characters (%, !, ^) in usernames cannot be re-parsed.
            string safeDir = actual.TrimEnd('\\');
            string args = "/d /c \"for /l %i in (1,1,10) do (ping 127.0.0.1 -n 2 >nul & rmdir /s /q \"%ER_DEL_DIR%\" 2>nul & if not exist \"%ER_DEL_DIR%\" exit /b 0)\"";

            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = Path.Combine(Environment.SystemDirectory, "cmd.exe");
            psi.Arguments = args;
            psi.WorkingDirectory = Path.GetTempPath();
            psi.EnvironmentVariables["ER_DEL_DIR"] = safeDir;
            psi.CreateNoWindow = true;
            psi.UseShellExecute = false;
            psi.WindowStyle = ProcessWindowStyle.Hidden;

            try
            {
                Process.Start(psi);
            }
            catch
            {
                // Non-fatal.
            }
        }
    }
}

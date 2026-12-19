using System;
using System.IO;
using System.Text;

namespace EdgeRedirector.Shared
{
    public sealed class ConfigStore
    {
        public string Mode { get; set; }
        public string CustomBrowserPath { get; set; }
        public string FallbackBrowserPath { get; set; }
        public bool HandleHolographic { get; set; }
        public string Language { get; set; }

        public ConfigStore()
        {
            Mode = "auto";
            CustomBrowserPath = string.Empty;
            FallbackBrowserPath = string.Empty;
            HandleHolographic = true;
            Language = "en";
        }

        public static string GetConfigPath()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(localAppData, "EdgeRedirector", "config.ini");
        }

        public static ConfigStore LoadReadOnly()
        {
            return LoadFromPath(GetConfigPath());
        }

        public static ConfigStore LoadFromPath(string path)
        {
            ConfigStore cfg = new ConfigStore();
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return cfg;
            }

            try
            {
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (string.IsNullOrWhiteSpace(line))
                    {
                        continue;
                    }

                    string trimmed = line.Trim();
                    if (trimmed.StartsWith(";", StringComparison.Ordinal) ||
                        trimmed.StartsWith("#", StringComparison.Ordinal) ||
                        trimmed.StartsWith("[", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    int eq = trimmed.IndexOf('=');
                    if (eq <= 0)
                    {
                        continue;
                    }

                    string key = trimmed.Substring(0, eq).Trim().ToLowerInvariant();
                    string val = trimmed.Substring(eq + 1).Trim();
                    if (val.Length >= 2 && val[0] == '"' && val[val.Length - 1] == '"')
                    {
                        val = val.Substring(1, val.Length - 2).Trim();
                    }

                    if (key == "mode")
                    {
                        cfg.Mode = string.Equals(val, "custom", StringComparison.OrdinalIgnoreCase) ? "custom" : "auto";
                    }
                    else if (key == "browser")
                    {
                        cfg.CustomBrowserPath = Environment.ExpandEnvironmentVariables(StripLineBreaks(val));
                    }
                    else if (key == "fallback")
                    {
                        cfg.FallbackBrowserPath = Environment.ExpandEnvironmentVariables(StripLineBreaks(val));
                    }
                    else if (key == "holographic")
                    {
                        cfg.HandleHolographic = ParseBool(val, true);
                    }
                    else if (key == "lang")
                    {
                        cfg.Language = string.Equals(val, "ko", StringComparison.OrdinalIgnoreCase) ? "ko" : "en";
                    }
                }
            }
            catch
            {
                // Return defaults on unreadable config rather than crashing redirector.
            }

            return cfg;
        }

        public void Save()
        {
            SaveToPath(GetConfigPath());
        }

        public void SaveToPath(string path)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("; EdgeRedirector configuration");
            sb.AppendLine("; mode=auto (track system default browser) or mode=custom (use browser= path)");
            sb.AppendLine("mode=" + (string.Equals(Mode, "custom", StringComparison.OrdinalIgnoreCase) ? "custom" : "auto"));
            sb.AppendLine("browser=" + StripLineBreaks(CustomBrowserPath ?? string.Empty));
            sb.AppendLine("fallback=" + StripLineBreaks(FallbackBrowserPath ?? string.Empty));
            sb.AppendLine("holographic=" + (HandleHolographic ? "1" : "0"));
            sb.AppendLine("lang=" + (string.Equals(Language, "ko", StringComparison.OrdinalIgnoreCase) ? "ko" : "en"));

            string tempPath = path + ".tmp." + Guid.NewGuid().ToString("N");
            File.WriteAllText(tempPath, sb.ToString(), new UTF8Encoding(true));
            if (File.Exists(path))
            {
                File.Replace(tempPath, path, null);
            }
            else
            {
                File.Move(tempPath, path);
            }
        }

        private static string StripLineBreaks(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }
            return value.Replace("\r", string.Empty).Replace("\n", string.Empty);
        }

        private static bool ParseBool(string value, bool defaultValue)
        {
            if (string.IsNullOrEmpty(value))
            {
                return defaultValue;
            }
            string lower = value.ToLowerInvariant();
            if (lower == "1" || lower == "true" || lower == "yes" || lower == "on")
            {
                return true;
            }
            if (lower == "0" || lower == "false" || lower == "no" || lower == "off")
            {
                return false;
            }
            return defaultValue;
        }
    }
}

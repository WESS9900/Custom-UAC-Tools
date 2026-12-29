using System;
using System.IO;
using System.Text;

namespace CUT
{
    internal static class AppPaths
    {
        public const string AppVersion = "1.1"; //APP版本
        public const string AuthorName = "wess_99";
        public const string GitHubUrl = "https://github.com/WESS9900/Custom-UAC-Tools";
        public const string ReleasesUrl = "https://github.com/WESS9900/Custom-UAC-Tools/releases";
        public const string ReleasesApiUrl = "https://api.github.com/repos/WESS9900/Custom-UAC-Tools/releases?per_page=10";
        public const string YouTubeUrl = "https://www.youtube.com/@wess_9034";

        public static readonly string WorkDir = ResolveWorkDir();
        public static readonly string CertDir = Path.Combine(WorkDir, "UAC_pfx");
        public static readonly string LangDir = Path.Combine(WorkDir, "lang");
        public static readonly string SettingsFile = Path.Combine(WorkDir, "settings.ini");
        public static readonly string TemplatePath = Path.Combine(WorkDir, "test.exe");
        public static readonly string SignToolWin10Path = Path.Combine(WorkDir, "signtool_w10.exe");
        public static readonly string SignToolWin11Path = Path.Combine(WorkDir, "signtool_w11.exe");
        public static readonly string CertLogFile = Path.Combine(CertDir, "_certs.log");

        private static string ResolveWorkDir()
        {
            string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (string.IsNullOrEmpty(docs))
            {
                docs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Documents");
            }
            return Path.Combine(docs, "cut_files");
        }
    }

    internal static class AppSettings
    {
        public static bool RoundedButtons { get; set; }
        public static bool HideWorkDir { get; set; }
        public static bool AutoCheckUpdate { get; set; } = true;
        public static string Language { get; set; } = Lang.DefaultCode;
        public static AppThemeMode Theme { get; set; } = AppThemeMode.System;

        public static void Load(bool defaultRounded)
        {
            RoundedButtons = defaultRounded;
            HideWorkDir = false;
            AutoCheckUpdate = true;
            Language = Lang.DefaultCode;
            Theme = AppThemeMode.System;

            try
            {
                if (!File.Exists(AppPaths.SettingsFile)) return;
                foreach (string rawLine in File.ReadAllLines(AppPaths.SettingsFile, Encoding.UTF8))
                {
                    string line = rawLine.Trim();
                    if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;

                    string key = line.Substring(0, eq).Trim();
                    string val = line.Substring(eq + 1).Trim();

                    if (string.Equals(key, "RoundedButtons", StringComparison.OrdinalIgnoreCase))
                    {
                        RoundedButtons = (val == "1" || string.Equals(val, "true", StringComparison.OrdinalIgnoreCase));
                    }
                    else if (string.Equals(key, "HideWorkDir", StringComparison.OrdinalIgnoreCase))
                    {
                        HideWorkDir = (val == "1" || string.Equals(val, "true", StringComparison.OrdinalIgnoreCase));
                    }
                    else if (string.Equals(key, "AutoCheckUpdate", StringComparison.OrdinalIgnoreCase))
                    {
                        AutoCheckUpdate = (val == "1" || string.Equals(val, "true", StringComparison.OrdinalIgnoreCase));
                    }
                    else if (string.Equals(key, "Language", StringComparison.OrdinalIgnoreCase) && val.Length > 0)
                    {
                        Language = val;
                    }
                    else if (string.Equals(key, "Theme", StringComparison.OrdinalIgnoreCase) && val.Length > 0)
                    {
                        Theme = ThemeHelper.ParseMode(val);
                    }
                }
            }
            catch { }
        }

        public static void Save()
        {
            try
            {
                if (!Directory.Exists(AppPaths.WorkDir))
                    Directory.CreateDirectory(AppPaths.WorkDir);

                if (File.Exists(AppPaths.SettingsFile))
                    File.SetAttributes(AppPaths.SettingsFile, FileAttributes.Normal);

                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# CUT Settings");
                sb.AppendLine("RoundedButtons=" + (RoundedButtons ? "1" : "0"));
                sb.AppendLine("HideWorkDir=" + (HideWorkDir ? "1" : "0"));
                sb.AppendLine("AutoCheckUpdate=" + (AutoCheckUpdate ? "1" : "0"));
                sb.AppendLine("Language=" + (string.IsNullOrEmpty(Language) ? Lang.DefaultCode : Language));
                sb.AppendLine("Theme=" + Theme.ToString());
                File.WriteAllText(AppPaths.SettingsFile, sb.ToString(), new UTF8Encoding(false));
            }
            catch { }
        }
    }
}
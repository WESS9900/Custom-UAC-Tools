using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;

namespace CUT
{
    internal static class WorkspaceHelper
    {
        private static readonly Regex CopyFileRegex = new Regex(@"^test(\d+)\.exe$", RegexOptions.IgnoreCase);

        public static void InitializeWorkspace()
        {
            try
            {
                if (!Directory.Exists(AppPaths.WorkDir)) Directory.CreateDirectory(AppPaths.WorkDir);
                if (!Directory.Exists(AppPaths.CertDir)) Directory.CreateDirectory(AppPaths.CertDir);
                if (!Directory.Exists(AppPaths.LangDir)) Directory.CreateDirectory(AppPaths.LangDir);

                SetDirectoryHidden(AppPaths.WorkDir, AppSettings.HideWorkDir);
                ExtractEmbeddedFiles(false);
                Lang.EnsureDefaultLangFiles();
                EnsureCoreFilesHidden();
            }
            catch { }
        }

        public static void ExtractEmbeddedFiles(bool overwrite)
        {
            Dictionary<string, KeyValuePair<string, bool>> files = new Dictionary<string, KeyValuePair<string, bool>>(StringComparer.OrdinalIgnoreCase)
            {
                { "test.exe",         new KeyValuePair<string, bool>(AppPaths.TemplatePath, true) },
                { "signtool_w10.exe", new KeyValuePair<string, bool>(AppPaths.SignToolWin10Path, true) },
                { "signtool_w11.exe", new KeyValuePair<string, bool>(AppPaths.SignToolWin11Path, true) },
                { "zh-TW.lang",       new KeyValuePair<string, bool>(Path.Combine(AppPaths.LangDir, "zh-TW.lang"), false) },
                { "en-US.lang",       new KeyValuePair<string, bool>(Path.Combine(AppPaths.LangDir, "en-US.lang"), false) }
            };

            Assembly asm = Assembly.GetExecutingAssembly();
            string[] resNames = asm.GetManifestResourceNames();

            foreach (KeyValuePair<string, KeyValuePair<string, bool>> kv in files)
            {
                string fileName = kv.Key;
                string targetPath = kv.Value.Key;
                bool hideAfter = kv.Value.Value;

                if (!overwrite && File.Exists(targetPath)) continue;

                string matchedName = null;
                foreach (string r in resNames)
                {
                    if (r.EndsWith("." + fileName, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(r, fileName, StringComparison.OrdinalIgnoreCase))
                    {
                        matchedName = r;
                        break;
                    }
                }
                if (matchedName == null) continue;

                using (Stream src = asm.GetManifestResourceStream(matchedName))
                {
                    if (src == null) continue;

                    string dir = Path.GetDirectoryName(targetPath);
                    if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

                    if (File.Exists(targetPath))
                        File.SetAttributes(targetPath, FileAttributes.Normal);

                    using (FileStream dst = new FileStream(targetPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        src.CopyTo(dst);
                    }

                    File.SetAttributes(targetPath, hideAfter ? FileAttributes.Hidden : FileAttributes.Normal);
                }
            }
        }

        public static bool IsProtectedCoreFile(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            try
            {
                string full = Path.GetFullPath(path).TrimEnd('\\');
                string[] protectedPaths =
                {
                    Path.GetFullPath(AppPaths.TemplatePath),
                    Path.GetFullPath(AppPaths.SignToolWin10Path),
                    Path.GetFullPath(AppPaths.SignToolWin11Path),
                    Path.GetFullPath(Path.Combine(AppPaths.WorkDir, "signtool.exe"))
                };
                foreach (string p in protectedPaths)
                {
                    if (string.Equals(full, p.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                        return true;
                }
                return false;
            }
            catch
            {
                string name = Path.GetFileName(path);
                return string.Equals(name, "test.exe", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(name, "signtool_w10.exe", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(name, "signtool_w11.exe", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(name, "signtool.exe", StringComparison.OrdinalIgnoreCase);
            }
        }

        public static void SetFileHidden(string path, bool hidden)
        {
            try
            {
                if (!File.Exists(path)) return;
                FileAttributes attr = File.GetAttributes(path);
                if (hidden) attr |= FileAttributes.Hidden;
                else attr &= ~FileAttributes.Hidden;
                File.SetAttributes(path, attr);
            }
            catch { }
        }

        public static void EnsureCoreFilesHidden()
        {
            SetFileHidden(AppPaths.TemplatePath, true);
            SetFileHidden(AppPaths.SignToolWin10Path, true);
            SetFileHidden(AppPaths.SignToolWin11Path, true);
            SetFileHidden(Path.Combine(AppPaths.WorkDir, "signtool.exe"), true);
        }

        public static bool IsDirectoryHidden(string dir)
        {
            try
            {
                if (!Directory.Exists(dir)) return false;
                return (new DirectoryInfo(dir).Attributes & FileAttributes.Hidden) == FileAttributes.Hidden;
            }
            catch { return false; }
        }

        public static void SetDirectoryHidden(string dir, bool hidden)
        {
            if (!Directory.Exists(dir)) return;
            DirectoryInfo di = new DirectoryInfo(dir);
            if (hidden) di.Attributes |= FileAttributes.Hidden;
            else di.Attributes &= ~FileAttributes.Hidden;
        }

        public static List<string> GetGeneratedCopyFiles()
        {
            List<KeyValuePair<int, string>> pairs = new List<KeyValuePair<int, string>>();
            if (Directory.Exists(AppPaths.WorkDir))
            {
                foreach (string path in Directory.GetFiles(AppPaths.WorkDir, "test*.exe"))
                {
                    if (IsProtectedCoreFile(path)) continue;
                    Match m = CopyFileRegex.Match(Path.GetFileName(path));
                    if (m.Success && int.TryParse(m.Groups[1].Value, out int num))
                        pairs.Add(new KeyValuePair<int, string>(num, path));
                }
            }
            pairs.Sort((a, b) => a.Key.CompareTo(b.Key));

            List<string> result = new List<string>();
            foreach (KeyValuePair<int, string> kv in pairs) result.Add(kv.Value);
            return result;
        }

        public static string GetNextCopyPath()
        {
            int idx = 1;
            while (File.Exists(Path.Combine(AppPaths.WorkDir, "test" + idx + ".exe"))) idx++;
            return Path.Combine(AppPaths.WorkDir, "test" + idx + ".exe");
        }

        public static bool DeleteCopyFile(string path, out string err)
        {
            err = "";
            if (IsProtectedCoreFile(path))
            {
                err = "Protected core file.";
                return false;
            }
            try
            {
                if (!File.Exists(path)) return true;
                File.SetAttributes(path, FileAttributes.Normal);
                File.Delete(path);
                return true;
            }
            catch (Exception ex)
            {
                err = ex.Message;
                return false;
            }
        }

        public static void TryDeleteFile(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.SetAttributes(path, FileAttributes.Normal);
                    File.Delete(path);
                }
            }
            catch { }
        }

        public static bool ContainsAny(string text, string invalidChars)
        {
            return text.IndexOfAny(invalidChars.ToCharArray()) >= 0;
        }

        public static string FindSignTool(OsInfo osInfo, out string sourceDesc)
        {
            sourceDesc = Lang.T("sys.notFound");
            string appDir = AppDomain.CurrentDomain.BaseDirectory;
            List<KeyValuePair<string, string>> candidates = new List<KeyValuePair<string, string>>();

            if (osInfo.IsWindows11)
            {
                candidates.Add(new KeyValuePair<string, string>(AppPaths.SignToolWin11Path, Lang.F("tool.src.w11", "signtool_w11.exe")));
                candidates.Add(new KeyValuePair<string, string>(Path.Combine(appDir, "signtool_w11.exe"), Lang.F("tool.src.w11App", "signtool_w11.exe")));
                candidates.Add(new KeyValuePair<string, string>(AppPaths.SignToolWin10Path, Lang.F("tool.src.fallback", "signtool_w10.exe")));
                candidates.Add(new KeyValuePair<string, string>(Path.Combine(appDir, "signtool_w10.exe"), Lang.F("tool.src.fallbackApp", "signtool_w10.exe")));
            }
            else
            {
                candidates.Add(new KeyValuePair<string, string>(AppPaths.SignToolWin10Path, Lang.F("tool.src.w10", "signtool_w10.exe")));
                candidates.Add(new KeyValuePair<string, string>(Path.Combine(appDir, "signtool_w10.exe"), Lang.F("tool.src.w10App", "signtool_w10.exe")));
                candidates.Add(new KeyValuePair<string, string>(AppPaths.SignToolWin11Path, Lang.F("tool.src.fallback", "signtool_w11.exe")));
                candidates.Add(new KeyValuePair<string, string>(Path.Combine(appDir, "signtool_w11.exe"), Lang.F("tool.src.fallbackApp", "signtool_w11.exe")));
            }

            candidates.Add(new KeyValuePair<string, string>(Path.Combine(AppPaths.WorkDir, "signtool.exe"), Lang.F("tool.src.workDir", "signtool.exe")));
            candidates.Add(new KeyValuePair<string, string>(Path.Combine(appDir, "signtool.exe"), Lang.F("tool.src.appDir", "signtool.exe")));

            foreach (KeyValuePair<string, string> kv in candidates)
            {
                if (File.Exists(kv.Key))
                {
                    sourceDesc = kv.Value;
                    return kv.Key;
                }
            }

            string kitsBase = @"C:\Program Files (x86)\Windows Kits\10\bin";
            if (Directory.Exists(kitsBase))
            {
                string[] dirs = Directory.GetDirectories(kitsBase, "10.*");
                Array.Sort(dirs, StringComparer.OrdinalIgnoreCase);
                for (int i = dirs.Length - 1; i >= 0; i--)
                {
                    string ver = Path.GetFileName(dirs[i]);
                    string x64 = Path.Combine(dirs[i], "x64", "signtool.exe");
                    if (File.Exists(x64))
                    {
                        sourceDesc = Lang.F("tool.src.sdk", ver);
                        return x64;
                    }
                    string x86 = Path.Combine(dirs[i], "x86", "signtool.exe");
                    if (File.Exists(x86))
                    {
                        sourceDesc = Lang.F("tool.src.sdkX86", ver);
                        return x86;
                    }
                }
            }
            return null;
        }
    }
}
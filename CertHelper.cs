using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography.X509Certificates;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace CUT
{
    internal static class ProcessRunner
    {
        public static bool IsAdministrator()
        {
            try
            {
                using (WindowsIdentity id = WindowsIdentity.GetCurrent())
                    return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }

        public static string GetPowerShellExePath()
        {
            string winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            if (!Environment.Is64BitProcess && Environment.Is64BitOperatingSystem)
            {
                string sysNativePs = Path.Combine(winDir, @"Sysnative\WindowsPowerShell\v1.0\powershell.exe");
                if (File.Exists(sysNativePs)) return sysNativePs;
            }
            string sysPs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"WindowsPowerShell\v1.0\powershell.exe");
            return File.Exists(sysPs) ? sysPs : "powershell.exe";
        }

        public static string EscapePsSingleQuote(string s)
        {
            return s.Replace("'", "''");
        }

        public static string QuoteCmdArg(string arg)
        {
            if (arg == null) return "\"\"";
            StringBuilder sb = new StringBuilder();
            sb.Append('"');
            int backslashes = 0;
            foreach (char c in arg)
            {
                if (c == '\\') backslashes++;
                else if (c == '"')
                {
                    sb.Append('\\', backslashes * 2 + 1);
                    sb.Append('"');
                    backslashes = 0;
                }
                else
                {
                    if (backslashes > 0) sb.Append('\\', backslashes);
                    backslashes = 0;
                    sb.Append(c);
                }
            }
            if (backslashes > 0) sb.Append('\\', backslashes * 2);
            sb.Append('"');
            return sb.ToString();
        }

        public static string CleanPsOutput(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            StringBuilder sb = new StringBuilder();
            bool skippingXml = false;

            foreach (string rawLine in text.Replace("\r\n", "\n").Split('\n'))
            {
                string trimmed = rawLine.Trim();
                if (trimmed.StartsWith("#< CLIXML", StringComparison.OrdinalIgnoreCase) ||
                    trimmed.StartsWith("<Objs ", StringComparison.OrdinalIgnoreCase))
                    skippingXml = true;

                if (skippingXml)
                {
                    if (trimmed.EndsWith("</Objs>", StringComparison.OrdinalIgnoreCase)) skippingXml = false;
                    continue;
                }
                if (trimmed.Length > 0) sb.AppendLine(trimmed);
            }
            return sb.ToString().Trim();
        }

        private static string DecodeConsoleBytes(byte[] data)
        {
            if (data == null || data.Length == 0) return "";
            try { return new UTF8Encoding(false, true).GetString(data); }
            catch { return Encoding.Default.GetString(data); }
        }

        private static byte[] ReadAllStreamBytes(Stream stream)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                byte[] buffer = new byte[4096];
                int read;
                while ((read = stream.Read(buffer, 0, buffer.Length)) > 0) ms.Write(buffer, 0, read);
                return ms.ToArray();
            }
        }

        public static bool RunProcessCapture(string fileName, string arguments, out string output)
        {
            output = "";
            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using (Process proc = Process.Start(psi))
            {
                byte[] errBytes = null;
                Thread errThread = new Thread(() => errBytes = ReadAllStreamBytes(proc.StandardError.BaseStream)) { IsBackground = true };
                errThread.Start();

                byte[] outBytes = ReadAllStreamBytes(proc.StandardOutput.BaseStream);
                proc.WaitForExit();
                errThread.Join();

                string stdOut = CleanPsOutput(DecodeConsoleBytes(outBytes));
                string stdErr = CleanPsOutput(DecodeConsoleBytes(errBytes));
                output = (stdOut + (string.IsNullOrEmpty(stdErr) ? "" : Environment.NewLine + stdErr)).Trim();
                return proc.ExitCode == 0;
            }
        }

        public static bool RunPowerShell(string script, out string output)
        {
            string fullScript =
                "$ProgressPreference = 'SilentlyContinue'; " +
                "$WarningPreference = 'SilentlyContinue'; " +
                "$InformationPreference = 'SilentlyContinue'; " +
                "[Console]::OutputEncoding = [System.Text.Encoding]::UTF8; " +
                "$ErrorActionPreference = 'Stop'; " +
                script;
            string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(fullScript));
            return RunProcessCapture(GetPowerShellExePath(), "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + encoded, out output);
        }

        public static bool RunPowerShellAuto(string script, out string output, out bool uacCanceled)
        {
            if (IsAdministrator())
            {
                uacCanceled = false;
                return RunPowerShell(script, out output);
            }
            return RunPowerShellElevated(script, out output, out uacCanceled);
        }

        public static bool RunPowerShellElevated(string script, out string output, out bool uacCanceled)
        {
            output = "";
            uacCanceled = false;

            string tempDir = Path.GetTempPath();
            string stamp = Guid.NewGuid().ToString("N");
            string psFile = Path.Combine(tempDir, "utc_cmd_" + stamp + ".ps1");
            string outFile = Path.Combine(tempDir, "utc_out_" + stamp + ".txt");
            string rcFile = Path.Combine(tempDir, "utc_rc_" + stamp + ".txt");

            try
            {
                string wrapped =
                    "$ProgressPreference = 'SilentlyContinue';\r\n" +
                    "$WarningPreference = 'SilentlyContinue';\r\n" +
                    "$InformationPreference = 'SilentlyContinue';\r\n" +
                    "$ErrorActionPreference = 'Stop';\r\n" +
                    "$__utcOut = '" + EscapePsSingleQuote(outFile) + "';\r\n" +
                    "$__utcRc  = '" + EscapePsSingleQuote(rcFile) + "';\r\n" +
                    "try {\r\n" +
                    "  $__res = & {\r\n" + script + "\r\n  } 2>&1 | Out-String;\r\n" +
                    "  [System.IO.File]::WriteAllText($__utcOut, $__res, [System.Text.Encoding]::UTF8);\r\n" +
                    "  [System.IO.File]::WriteAllText($__utcRc, '0', [System.Text.Encoding]::ASCII);\r\n" +
                    "  exit 0;\r\n" +
                    "} catch {\r\n" +
                    "  [System.IO.File]::WriteAllText($__utcOut, $_.Exception.Message, [System.Text.Encoding]::UTF8);\r\n" +
                    "  [System.IO.File]::WriteAllText($__utcRc, '1', [System.Text.Encoding]::ASCII);\r\n" +
                    "  exit 1;\r\n" +
                    "}\r\n";

                File.WriteAllText(psFile, wrapped, new UTF8Encoding(true));

                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = GetPowerShellExePath(),
                    Arguments = "-NoProfile -NonInteractive -WindowStyle Hidden -ExecutionPolicy Bypass -File " + QuoteCmdArg(psFile),
                    UseShellExecute = true,
                    Verb = "runas",
                    WindowStyle = ProcessWindowStyle.Hidden
                };

                using (Process proc = Process.Start(psi))
                {
                    if (proc == null)
                    {
                        output = Lang.T("log.psLaunchFail");
                        return false;
                    }
                    proc.WaitForExit();

                    if (File.Exists(outFile))
                        output = CleanPsOutput(File.ReadAllText(outFile, Encoding.UTF8));

                    if (File.Exists(rcFile))
                        return File.ReadAllText(rcFile, Encoding.ASCII).Trim() == "0";

                    return proc.ExitCode == 0;
                }
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                if (ex.NativeErrorCode == 1223)
                {
                    uacCanceled = true;
                    output = "";
                    return false;
                }
                output = ex.Message;
                return false;
            }
            catch (Exception ex)
            {
                output = ex.Message;
                return false;
            }
            finally
            {
                WorkspaceHelper.TryDeleteFile(psFile);
                WorkspaceHelper.TryDeleteFile(outFile);
                WorkspaceHelper.TryDeleteFile(rcFile);
            }
        }
    }

    internal static class CertHelper
    {
        public static string NormalizeThumbprint(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            StringBuilder sb = new StringBuilder();
            foreach (char c in raw)
            {
                if ((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F'))
                    sb.Append(char.ToUpperInvariant(c));
            }
            return sb.ToString();
        }

        private static string ExtractThumbprintFromOutput(string output)
        {
            if (string.IsNullOrEmpty(output)) return "";
            Match m = Regex.Match(output, @"THUMB:\s*([0-9A-Fa-f]{40})");
            return m.Success ? NormalizeThumbprint(m.Groups[1].Value) : "";
        }

        private static bool ParseCounts(string output, out int myCount, out int rootCount)
        {
            myCount = 0;
            rootCount = 0;
            if (string.IsNullOrEmpty(output)) return false;
            Match m = Regex.Match(output, @"COUNT:\s*(\d+)\s*:\s*(\d+)");
            if (!m.Success) return false;
            myCount = int.Parse(m.Groups[1].Value);
            rootCount = int.Parse(m.Groups[2].Value);
            return true;
        }

        public static void RecordCertThumbprint(string thumb, string subject, string cerName, string pfxName)
        {
            if (string.IsNullOrEmpty(thumb)) return;
            try
            {
                if (!Directory.Exists(AppPaths.CertDir)) Directory.CreateDirectory(AppPaths.CertDir);
                File.AppendAllText(AppPaths.CertLogFile, thumb + "|" + subject + "|" + cerName + "|" + pfxName + Environment.NewLine, Encoding.UTF8);
            }
            catch { }
        }

        public static HashSet<string> CollectAllTrackedThumbprints()
        {
            HashSet<string> thumbs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (File.Exists(AppPaths.CertLogFile))
            {
                try
                {
                    foreach (string line in File.ReadAllLines(AppPaths.CertLogFile, Encoding.UTF8))
                    {
                        string[] parts = line.Split('|');
                        if (parts.Length > 0)
                        {
                            string t = NormalizeThumbprint(parts[0]);
                            if (t.Length == 40) thumbs.Add(t);
                        }
                    }
                }
                catch { }
            }
            if (Directory.Exists(AppPaths.CertDir))
            {
                foreach (string cer in Directory.GetFiles(AppPaths.CertDir, "*.cer"))
                {
                    try
                    {
                        using (X509Certificate2 cert = new X509Certificate2(cer))
                        {
                            string t = NormalizeThumbprint(cert.Thumbprint);
                            if (t.Length == 40) thumbs.Add(t);
                        }
                    }
                    catch { }
                }
            }
            return thumbs;
        }

        public static bool CreateAndTrustCert(
            string certName,
            string certPwd,
            string pfxPath,
            string cerPath,
            out string thumb,
            out bool uacCanceled,
            out bool missingFiles,
            out string error)
        {
            thumb = "";
            uacCanceled = false;
            missingFiles = false;
            error = "";

            string psScript =
                "$certDir = '" + ProcessRunner.EscapePsSingleQuote(AppPaths.CertDir) + "';\n" +
                "if (!(Test-Path $certDir)) { New-Item -ItemType Directory -Path $certDir -Force | Out-Null; }\n" +
                "$name = '" + ProcessRunner.EscapePsSingleQuote(certName) + "';\n" +
                "$pwd = ConvertTo-SecureString -String '" + ProcessRunner.EscapePsSingleQuote(certPwd) + "' -Force -AsPlainText;\n" +
                "$cert = New-SelfSignedCertificate -Subject \"CN=$name\" -FriendlyName $name -CertStoreLocation 'Cert:\\LocalMachine\\My' -Type CodeSigningCert;\n" +
                "Export-PfxCertificate -Cert $cert -FilePath '" + ProcessRunner.EscapePsSingleQuote(pfxPath) + "' -Password $pwd | Out-Null;\n" +
                "Export-Certificate -Cert $cert -FilePath '" + ProcessRunner.EscapePsSingleQuote(cerPath) + "' | Out-Null;\n" +
                "Import-Certificate -FilePath '" + ProcessRunner.EscapePsSingleQuote(cerPath) + "' -CertStoreLocation 'Cert:\\LocalMachine\\Root' | Out-Null;\n" +
                "Write-Output ('THUMB:' + $cert.Thumbprint);";

            if (!ProcessRunner.RunPowerShellAuto(psScript, out string psOut, out uacCanceled))
            {
                error = psOut;
                return false;
            }

            if (!File.Exists(pfxPath) || !File.Exists(cerPath))
            {
                missingFiles = true;
                return false;
            }

            thumb = ExtractThumbprintFromOutput(psOut);
            if (thumb.Length != 40)
            {
                try
                {
                    using (X509Certificate2 cert = new X509Certificate2(cerPath))
                        thumb = NormalizeThumbprint(cert.Thumbprint);
                }
                catch { }
            }

            RecordCertThumbprint(thumb, "CN=" + certName, Path.GetFileName(cerPath), Path.GetFileName(pfxPath));
            return true;
        }

        public static bool SignExecutable(string signTool, string pfxPath, string certPwd, bool useTimestamp, string targetExe, out string output)
        {
            string args = "sign /f " + ProcessRunner.QuoteCmdArg(pfxPath) +
                          " /fd sha256 /p " + ProcessRunner.QuoteCmdArg(certPwd) + " ";
            if (useTimestamp)
                args += "/t http://timestamp.comodoca.com/authenticode ";
            args += ProcessRunner.QuoteCmdArg(targetExe);

            return ProcessRunner.RunProcessCapture(signTool, args, out output);
        }

        public static bool RemoveCertsByThumbprintsAuto(ICollection<string> thumbprints, out int myCount, out int rootCount, out bool uacCanceled, out string error)
        {
            myCount = 0;
            rootCount = 0;
            uacCanceled = false;
            error = "";
            if (thumbprints == null || thumbprints.Count == 0) return true;

            StringBuilder arrBuilder = new StringBuilder();
            foreach (string raw in thumbprints)
            {
                string t = NormalizeThumbprint(raw);
                if (t.Length != 40) continue;
                if (arrBuilder.Length > 0) arrBuilder.Append(',');
                arrBuilder.Append('\'').Append(t).Append('\'');
            }
            if (arrBuilder.Length == 0) return true;

            string psScript =
                "$thumbs = @(" + arrBuilder + ");\n" +
                "$my = @(Get-ChildItem -Path 'Cert:\\LocalMachine\\My' | Where-Object { $thumbs -contains $_.Thumbprint });\n" +
                "$root = @(Get-ChildItem -Path 'Cert:\\LocalMachine\\Root' | Where-Object { $thumbs -contains $_.Thumbprint });\n" +
                "$mc = $my.Count; $rc = $root.Count;\n" +
                "if ($mc -gt 0) { $my | Remove-Item -Force; }\n" +
                "if ($rc -gt 0) { $root | Remove-Item -Force; }\n" +
                "Write-Output ('COUNT:' + $mc + ':' + $rc);";

            if (!ProcessRunner.RunPowerShellAuto(psScript, out string output, out uacCanceled))
            {
                error = output;
                return false;
            }
            ParseCounts(output, out myCount, out rootCount);
            return true;
        }

        public static bool RemoveCertsByExactCNAuto(string cnName, out int myCount, out int rootCount, out bool uacCanceled, out string error)
        {
            myCount = 0;
            rootCount = 0;
            uacCanceled = false;
            error = "";

            string psScript =
                "$target = 'CN=" + ProcessRunner.EscapePsSingleQuote(cnName) + "';\n" +
                "$my = @(Get-ChildItem -Path 'Cert:\\LocalMachine\\My' | Where-Object { $_.Subject.Trim() -ieq $target });\n" +
                "$root = @(Get-ChildItem -Path 'Cert:\\LocalMachine\\Root' | Where-Object { $_.Subject.Trim() -ieq $target });\n" +
                "$mc = $my.Count; $rc = $root.Count;\n" +
                "if ($mc -gt 0) { $my | Remove-Item -Force; }\n" +
                "if ($rc -gt 0) { $root | Remove-Item -Force; }\n" +
                "Write-Output ('COUNT:' + $mc + ':' + $rc);";

            if (!ProcessRunner.RunPowerShellAuto(psScript, out string output, out uacCanceled))
            {
                error = output;
                return false;
            }
            ParseCounts(output, out myCount, out rootCount);
            return true;
        }
    }
}
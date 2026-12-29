using System;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace CUT
{
    internal class OsInfo
    {
        public uint Major;
        public uint Minor;
        public uint Build;
        public int Ubr;
        public string DisplayVersion;
        public string Edition;
        public bool IsWindows11;
        public bool IsWindows10;
        public bool IsWindows7;
        public bool IsSupported;

        public string ShortLabel
        {
            get
            {
                if (IsWindows11) return "Win11 (" + Build + ")";
                if (IsWindows10) return "Win10 (" + Build + ")";
                return "Win " + Major + "." + Minor;
            }
        }

        public string FullLabel
        {
            get
            {
                string name;
                if (IsWindows11) name = "Windows 11";
                else if (IsWindows10) name = "Windows 10";
                else if (IsWindows7) name = "Windows 7";
                else if (Major == 6 && Minor == 3) name = "Windows 8.1";
                else if (Major == 6 && Minor == 2) name = "Windows 8";
                else name = "Windows " + Major + "." + Minor;

                if (!string.IsNullOrEmpty(Edition)) name += " " + Edition;
                if (!string.IsNullOrEmpty(DisplayVersion)) name += " " + DisplayVersion;
                return name;
            }
        }

        public string BuildString
        {
            get
            {
                return Ubr > 0
                    ? Major + "." + Minor + "." + Build + "." + Ubr
                    : Major + "." + Minor + "." + Build;
            }
        }
    }

    internal static class OsDetector
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct OSVERSIONINFOEXW
        {
            public uint dwOSVersionInfoSize;
            public uint dwMajorVersion;
            public uint dwMinorVersion;
            public uint dwBuildNumber;
            public uint dwPlatformId;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string szCSDVersion;
            public ushort wServicePackMajor;
            public ushort wServicePackMinor;
            public ushort wSuiteMask;
            public byte wProductType;
            public byte wReserved;
        }

        [DllImport("ntdll.dll", CharSet = CharSet.Unicode)]
        private static extern int RtlGetVersion(ref OSVERSIONINFOEXW versionInfo);

        public static OsInfo Detect()
        {
            OsInfo info = new OsInfo();
            try
            {
                OSVERSIONINFOEXW vi = new OSVERSIONINFOEXW();
                vi.dwOSVersionInfoSize = (uint)Marshal.SizeOf(typeof(OSVERSIONINFOEXW));
                if (RtlGetVersion(ref vi) == 0)
                {
                    info.Major = vi.dwMajorVersion;
                    info.Minor = vi.dwMinorVersion;
                    info.Build = vi.dwBuildNumber;
                }
            }
            catch { }

            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (key != null)
                    {
                        if (info.Build == 0)
                        {
                            string bStr = key.GetValue("CurrentBuildNumber") as string;
                            if (uint.TryParse(bStr, out uint parsed)) info.Build = parsed;
                            if (info.Major == 0) info.Major = 10;
                        }
                        object ubrObj = key.GetValue("UBR");
                        if (ubrObj != null && int.TryParse(ubrObj.ToString(), out int ubr))
                        {
                            info.Ubr = ubr;
                        }
                        info.DisplayVersion = (key.GetValue("DisplayVersion") as string)
                            ?? (key.GetValue("ReleaseId") as string) ?? "";
                        info.Edition = (key.GetValue("EditionID") as string) ?? "";
                    }
                }
            }
            catch { }

            if (info.Major == 0)
            {
                Version v = Environment.OSVersion.Version;
                info.Major = (uint)v.Major;
                info.Minor = (uint)v.Minor;
                info.Build = (uint)v.Build;
            }

            info.IsWindows7 = (info.Major == 6 && info.Minor == 1);
            info.IsWindows11 = (info.Major == 10 && info.Build >= 22000) || info.Major > 10;
            info.IsWindows10 = (info.Major == 10 && info.Build < 22000);
            info.IsSupported = (info.IsWindows10 || info.IsWindows11);
            return info;
        }

        public static string GetInstalledNetFrameworkLabel()
        {
            string clr = Environment.Version.ToString();
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full"))
                {
                    if (key != null)
                    {
                        object relObj = key.GetValue("Release");
                        if (relObj != null)
                        {
                            int release = Convert.ToInt32(relObj);
                            string ver = null;
                            if (release >= 533320) ver = "4.8.1";
                            else if (release >= 528040) ver = "4.8";
                            else if (release >= 461808) ver = "4.7.2";
                            else if (release >= 461308) ver = "4.7.1";
                            else if (release >= 460798) ver = "4.7";
                            else if (release >= 394802) ver = "4.6.2";

                            if (ver != null)
                                return ver + " (CLR " + clr + ")";
                        }
                    }
                }
            }
            catch { }
            return clr;
        }
    }
}
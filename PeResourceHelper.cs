using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace CUT
{
    internal class IconFrame
    {
        public byte Width;
        public byte Height;
        public byte ColorCount;
        public ushort Planes;
        public ushort BitCount;
        public byte[] Data;
    }

    internal static class PeResourceHelper
    {
        private const int RT_ICON = 3;
        private const int RT_GROUP_ICON = 14;
        private const int RT_VERSION = 16;
        private const ushort CERT_SECTION_TYPE_ANY = 255;
        private const uint LOAD_LIBRARY_AS_DATAFILE = 0x00000002;
        private const uint LOAD_LIBRARY_AS_IMAGE_RESOURCE = 0x00000020;
        private const int SHCNE_UPDATEITEM = 0x00002000;
        private const uint SHCNF_PATHW = 0x0005;

        [DllImport("imagehlp.dll", SetLastError = true)]
        private static extern bool ImageEnumerateCertificates(IntPtr fileHandle, ushort typeFilter, out uint certificateCount, IntPtr indices, uint indexCount);

        [DllImport("imagehlp.dll", SetLastError = true)]
        private static extern bool ImageRemoveCertificate(IntPtr fileHandle, uint index);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibraryExW(string lpFileName, IntPtr hFile, uint dwFlags);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool FreeLibrary(IntPtr hModule);

        private delegate bool EnumResNameProc(IntPtr hModule, IntPtr lpszType, IntPtr lpszName, IntPtr lParam);
        private delegate bool EnumResLangProc(IntPtr hModule, IntPtr lpszType, IntPtr lpszName, ushort wIDLanguage, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool EnumResourceNamesW(IntPtr hModule, IntPtr lpszType, EnumResNameProc lpEnumFunc, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool EnumResourceLanguagesW(IntPtr hModule, IntPtr lpszType, IntPtr lpszName, EnumResLangProc lpEnumFunc, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr BeginUpdateResourceW(string pFileName, bool bDeleteExistingResources);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool UpdateResourceW(IntPtr hUpdate, IntPtr lpType, IntPtr lpName, ushort wLanguage, byte[] lpData, uint cbData);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool EndUpdateResourceW(IntPtr hUpdate, bool fDiscard);

        [DllImport("shell32.dll")]
        private static extern void SHChangeNotify(int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

        private class ResItem
        {
            public bool IsIntName;
            public int IntId;
            public string StrName;
            public ushort Lang;
        }

        // -------------------- 圖片轉多尺寸 ICO --------------------

        public static List<IconFrame> LoadIconFrames(string path)
        {
            byte[] raw = File.ReadAllBytes(path);
            if (string.Equals(Path.GetExtension(path), ".ico", StringComparison.OrdinalIgnoreCase) &&
                TryParseIco(raw, out List<IconFrame> parsed))
                return parsed;

            using (MemoryStream ms = new MemoryStream(raw))
            using (Image src = Image.FromStream(ms))
            {
                int[] sizes = { 256, 128, 64, 48, 32, 16 };
                List<IconFrame> frames = new List<IconFrame>();
                foreach (int size in sizes)
                {
                    using (Bitmap bmp = RenderFitSquareBitmap(src, size))
                    {
                        frames.Add(new IconFrame
                        {
                            Width = (size >= 256) ? (byte)0 : (byte)size,
                            Height = (size >= 256) ? (byte)0 : (byte)size,
                            ColorCount = 0,
                            Planes = 1,
                            BitCount = 32,
                            Data = (size >= 256) ? EncodePngBytes(bmp) : EncodeDibIconBytes(bmp)
                        });
                    }
                }
                return frames;
            }
        }

        private static bool TryParseIco(byte[] raw, out List<IconFrame> frames)
        {
            frames = null;
            if (raw.Length < 6) return false;
            ushort reserved = BitConverter.ToUInt16(raw, 0);
            ushort type = BitConverter.ToUInt16(raw, 2);
            ushort count = BitConverter.ToUInt16(raw, 4);
            if (reserved != 0 || type != 1 || count == 0 || raw.Length < 6 + count * 16) return false;

            List<IconFrame> list = new List<IconFrame>();
            for (int i = 0; i < count; i++)
            {
                int off = 6 + i * 16;
                uint bytesInRes = BitConverter.ToUInt32(raw, off + 8);
                uint imgOffset = BitConverter.ToUInt32(raw, off + 12);
                if (imgOffset > raw.Length || bytesInRes == 0 || imgOffset + bytesInRes > raw.Length) return false;

                byte[] imgData = new byte[bytesInRes];
                Buffer.BlockCopy(raw, (int)imgOffset, imgData, 0, (int)bytesInRes);

                ushort planes = BitConverter.ToUInt16(raw, off + 4);
                ushort bits = BitConverter.ToUInt16(raw, off + 6);
                list.Add(new IconFrame
                {
                    Width = raw[off],
                    Height = raw[off + 1],
                    ColorCount = raw[off + 2],
                    Planes = (planes == 0) ? (ushort)1 : planes,
                    BitCount = (bits == 0) ? (ushort)32 : bits,
                    Data = imgData
                });
            }
            frames = list;
            return true;
        }

        public static Bitmap RenderFitSquareBitmap(Image src, int size)
        {
            Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;

                float scale = Math.Min((float)size / src.Width, (float)size / src.Height);
                int drawW = Math.Max(1, (int)Math.Round(src.Width * scale));
                int drawH = Math.Max(1, (int)Math.Round(src.Height * scale));
                g.DrawImage(src, new Rectangle((size - drawW) / 2, (size - drawH) / 2, drawW, drawH));
            }
            return bmp;
        }

        private static byte[] EncodePngBytes(Bitmap bmp)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                bmp.Save(ms, ImageFormat.Png);
                return ms.ToArray();
            }
        }

        private static byte[] EncodeDibIconBytes(Bitmap bmp)
        {
            int w = bmp.Width;
            int h = bmp.Height;
            int andStride = ((w + 31) / 32) * 4;
            int xorSize = w * h * 4;
            int andSize = andStride * h;

            using (MemoryStream ms = new MemoryStream(40 + xorSize + andSize))
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                bw.Write((uint)40);
                bw.Write(w);
                bw.Write(h * 2);
                bw.Write((ushort)1);
                bw.Write((ushort)32);
                bw.Write((uint)0);
                bw.Write((uint)(xorSize + andSize));
                bw.Write(0);
                bw.Write(0);
                bw.Write((uint)0);
                bw.Write((uint)0);

                BitmapData bd = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                try
                {
                    int srcStride = Math.Abs(bd.Stride);
                    byte[] pixels = new byte[srcStride * h];
                    for (int y = 0; y < h; y++)
                    {
                        IntPtr rowPtr = new IntPtr(bd.Scan0.ToInt64() + (long)y * bd.Stride);
                        Marshal.Copy(rowPtr, pixels, y * srcStride, w * 4);
                    }
                    for (int y = h - 1; y >= 0; y--) bw.Write(pixels, y * srcStride, w * 4);

                    byte[] andRow = new byte[andStride];
                    for (int y = h - 1; y >= 0; y--)
                    {
                        Array.Clear(andRow, 0, andStride);
                        int rowBase = y * srcStride;
                        for (int x = 0; x < w; x++)
                        {
                            if (pixels[rowBase + x * 4 + 3] < 128)
                                andRow[x >> 3] |= (byte)(1 << (7 - (x & 7)));
                        }
                        bw.Write(andRow, 0, andStride);
                    }
                }
                finally { bmp.UnlockBits(bd); }
                return ms.ToArray();
            }
        }

        private static byte[] BuildGroupIconBytes(List<IconFrame> frames)
        {
            using (MemoryStream ms = new MemoryStream(6 + frames.Count * 14))
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                bw.Write((ushort)0);
                bw.Write((ushort)1);
                bw.Write((ushort)frames.Count);
                for (int i = 0; i < frames.Count; i++)
                {
                    IconFrame f = frames[i];
                    bw.Write(f.Width);
                    bw.Write(f.Height);
                    bw.Write(f.ColorCount);
                    bw.Write((byte)0);
                    bw.Write(f.Planes);
                    bw.Write(f.BitCount);
                    bw.Write((uint)f.Data.Length);
                    bw.Write((ushort)(i + 1));
                }
                return ms.ToArray();
            }
        }

        // -------------------- PE 資源寫入與簽章清除 --------------------

        private static bool IsIntResource(IntPtr ptr)
        {
            return (unchecked((ulong)ptr.ToInt64()) >> 16) == 0;
        }

        private static List<ResItem> EnumResources(string exePath, int resType)
        {
            List<ResItem> result = new List<ResItem>();
            IntPtr hMod = LoadLibraryExW(exePath, IntPtr.Zero, LOAD_LIBRARY_AS_DATAFILE | LOAD_LIBRARY_AS_IMAGE_RESOURCE);
            if (hMod == IntPtr.Zero) return result;
            try
            {
                IntPtr typePtr = new IntPtr(resType);
                EnumResNameProc nameProc = (hm, t, name, lp) =>
                {
                    bool isInt = IsIntResource(name);
                    int intId = isInt ? name.ToInt32() : 0;
                    string strName = isInt ? null : Marshal.PtrToStringUni(name);

                    EnumResLangProc langProc = (hm2, t2, n2, lang, lp2) =>
                    {
                        result.Add(new ResItem { IsIntName = isInt, IntId = intId, StrName = strName, Lang = lang });
                        return true;
                    };
                    EnumResourceLanguagesW(hm, t, name, langProc, IntPtr.Zero);
                    GC.KeepAlive(langProc);
                    return true;
                };
                EnumResourceNamesW(hMod, typePtr, nameProc, IntPtr.Zero);
                GC.KeepAlive(nameProc);
            }
            finally { FreeLibrary(hMod); }
            return result;
        }

        private static void DeleteResourceItem(IntPtr hUpdate, int resType, ResItem item)
        {
            IntPtr namePtr = item.IsIntName ? new IntPtr(item.IntId) : Marshal.StringToHGlobalUni(item.StrName);
            try { UpdateResourceW(hUpdate, new IntPtr(resType), namePtr, item.Lang, null, 0); }
            finally { if (!item.IsIntName && namePtr != IntPtr.Zero) Marshal.FreeHGlobal(namePtr); }
        }

        public static void StripExistingSignature(string exePath)
        {
            if (WorkspaceHelper.IsProtectedCoreFile(exePath))
                throw new InvalidOperationException("Protected core file.");

            using (FileStream fs = new FileStream(exePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                IntPtr handle = fs.SafeFileHandle.DangerousGetHandle();
                if (ImageEnumerateCertificates(handle, CERT_SECTION_TYPE_ANY, out uint count, IntPtr.Zero, 0) && count > 0)
                {
                    for (int i = (int)count - 1; i >= 0; i--) ImageRemoveCertificate(handle, (uint)i);
                }
            }
        }

        public static bool UpdateExeResources(string exePath, string fileDesc, string companyName, List<IconFrame> iconFrames, out string errorMsg)
        {
            errorMsg = "";
            if (WorkspaceHelper.IsProtectedCoreFile(exePath))
            {
                errorMsg = "Protected core file.";
                return false;
            }

            List<ResItem> oldVersions = !string.IsNullOrEmpty(fileDesc) ? EnumResources(exePath, RT_VERSION) : null;
            List<ResItem> oldGroupIcons = iconFrames != null ? EnumResources(exePath, RT_GROUP_ICON) : null;
            List<ResItem> oldIcons = iconFrames != null ? EnumResources(exePath, RT_ICON) : null;

            IntPtr hUpdate = BeginUpdateResourceW(exePath, false);
            if (hUpdate == IntPtr.Zero)
            {
                errorMsg = "BeginUpdateResourceW (" + Marshal.GetLastWin32Error() + ")";
                return false;
            }

            bool ok = true;
            try
            {
                if (!string.IsNullOrEmpty(fileDesc))
                {
                    foreach (ResItem item in oldVersions) DeleteResourceItem(hUpdate, RT_VERSION, item);
                    byte[] verData = BuildVersionInfoBytes(fileDesc, companyName, Path.GetFileName(exePath));
                    if (!UpdateResourceW(hUpdate, new IntPtr(RT_VERSION), new IntPtr(1), 0x0409, verData, (uint)verData.Length))
                    {
                        ok = false;
                        errorMsg = "RT_VERSION (" + Marshal.GetLastWin32Error() + ")";
                    }
                }

                if (ok && iconFrames != null && iconFrames.Count > 0)
                {
                    ResItem groupTarget = (oldGroupIcons.Count > 0)
                        ? oldGroupIcons[0]
                        : new ResItem { IsIntName = true, IntId = 1, Lang = 0 };

                    foreach (ResItem item in oldGroupIcons) DeleteResourceItem(hUpdate, RT_GROUP_ICON, item);
                    foreach (ResItem item in oldIcons) DeleteResourceItem(hUpdate, RT_ICON, item);

                    for (int i = 0; i < iconFrames.Count; i++)
                    {
                        byte[] frameBytes = iconFrames[i].Data;
                        if (!UpdateResourceW(hUpdate, new IntPtr(RT_ICON), new IntPtr(i + 1), 0, frameBytes, (uint)frameBytes.Length))
                        {
                            ok = false;
                            errorMsg = "RT_ICON #" + (i + 1) + " (" + Marshal.GetLastWin32Error() + ")";
                            break;
                        }
                    }

                    if (ok)
                    {
                        byte[] grpBytes = BuildGroupIconBytes(iconFrames);
                        IntPtr grpNamePtr = groupTarget.IsIntName
                            ? new IntPtr(groupTarget.IntId)
                            : Marshal.StringToHGlobalUni(groupTarget.StrName);
                        try
                        {
                            if (!UpdateResourceW(hUpdate, new IntPtr(RT_GROUP_ICON), grpNamePtr, 0, grpBytes, (uint)grpBytes.Length))
                            {
                                ok = false;
                                errorMsg = "RT_GROUP_ICON (" + Marshal.GetLastWin32Error() + ")";
                            }
                        }
                        finally
                        {
                            if (!groupTarget.IsIntName && grpNamePtr != IntPtr.Zero) Marshal.FreeHGlobal(grpNamePtr);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ok = false;
                errorMsg = ex.Message;
            }

            bool endOk = EndUpdateResourceW(hUpdate, !ok);
            if (ok && !endOk)
            {
                errorMsg = "EndUpdateResourceW (" + Marshal.GetLastWin32Error() + ")";
                return false;
            }
            return ok;
        }

        private static void Align4(MemoryStream ms, BinaryWriter bw)
        {
            while ((ms.Length % 4) != 0) bw.Write((byte)0);
        }

        private static void WriteWString(BinaryWriter bw, string s)
        {
            bw.Write(Encoding.Unicode.GetBytes(s));
            bw.Write((ushort)0);
        }

        private static void PatchLength(MemoryStream ms, BinaryWriter bw, int pos)
        {
            long saved = ms.Position;
            ushort len = (ushort)(ms.Length - pos);
            ms.Position = pos;
            bw.Write(len);
            ms.Position = saved;
        }

        private static void WriteStringEntry(MemoryStream ms, BinaryWriter bw, string key, string value)
        {
            Align4(ms, bw);
            int pos = (int)ms.Length;
            bw.Write((ushort)0);
            bw.Write((ushort)(value.Length + 1));
            bw.Write((ushort)1);
            WriteWString(bw, key);
            Align4(ms, bw);
            WriteWString(bw, value);
            PatchLength(ms, bw, pos);
        }

        private static byte[] BuildVersionInfoBytes(string fileDesc, string companyName, string origFileName)
        {
            using (MemoryStream ms = new MemoryStream())
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                int rootPos = (int)ms.Length;
                bw.Write((ushort)0);
                bw.Write((ushort)52);
                bw.Write((ushort)0);
                WriteWString(bw, "VS_VERSION_INFO");
                Align4(ms, bw);

                bw.Write((uint)0xFEEF04BD);
                bw.Write((uint)0x00010000);
                bw.Write((uint)0x00010000);
                bw.Write((uint)0x00000000);
                bw.Write((uint)0x00010000);
                bw.Write((uint)0x00000000);
                bw.Write((uint)0x0000003F);
                bw.Write((uint)0x00000000);
                bw.Write((uint)0x00040004);
                bw.Write((uint)0x00000001);
                bw.Write((uint)0x00000000);
                bw.Write((uint)0x00000000);
                bw.Write((uint)0x00000000);

                Align4(ms, bw);
                int sfiPos = (int)ms.Length;
                bw.Write((ushort)0);
                bw.Write((ushort)0);
                bw.Write((ushort)1);
                WriteWString(bw, "StringFileInfo");

                Align4(ms, bw);
                int stPos = (int)ms.Length;
                bw.Write((ushort)0);
                bw.Write((ushort)0);
                bw.Write((ushort)1);
                WriteWString(bw, "040904b0");

                WriteStringEntry(ms, bw, "CompanyName", companyName);
                WriteStringEntry(ms, bw, "FileDescription", fileDesc);
                WriteStringEntry(ms, bw, "FileVersion", "1.0.0.0");
                WriteStringEntry(ms, bw, "InternalName", origFileName);
                WriteStringEntry(ms, bw, "OriginalFilename", origFileName);
                WriteStringEntry(ms, bw, "ProductName", fileDesc);
                WriteStringEntry(ms, bw, "ProductVersion", "1.0.0.0");

                PatchLength(ms, bw, stPos);
                PatchLength(ms, bw, sfiPos);

                Align4(ms, bw);
                int vfiPos = (int)ms.Length;
                bw.Write((ushort)0);
                bw.Write((ushort)0);
                bw.Write((ushort)1);
                WriteWString(bw, "VarFileInfo");

                Align4(ms, bw);
                int varPos = (int)ms.Length;
                bw.Write((ushort)0);
                bw.Write((ushort)4);
                bw.Write((ushort)0);
                WriteWString(bw, "Translation");
                Align4(ms, bw);
                bw.Write((ushort)0x0409);
                bw.Write((ushort)0x04B0);

                PatchLength(ms, bw, varPos);
                PatchLength(ms, bw, vfiPos);
                PatchLength(ms, bw, rootPos);
                return ms.ToArray();
            }
        }

        public static void RefreshShellIcon(string exePath)
        {
            IntPtr ptr = Marshal.StringToHGlobalUni(exePath);
            try { SHChangeNotify(SHCNE_UPDATEITEM, SHCNF_PATHW, ptr, IntPtr.Zero); }
            finally { Marshal.FreeHGlobal(ptr); }
        }
    }
}
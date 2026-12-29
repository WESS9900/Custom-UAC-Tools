using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace CUT
{
    internal enum AppThemeMode
    {
        System,
        Light,
        Dark
    }

    internal static class ThemeHelper
    {
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public static bool IsSystemDarkMode()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("AppsUseLightTheme");
                        if (val != null) return Convert.ToInt32(val) == 0;
                    }
                }
            }
            catch { }
            return false;
        }

        public static bool ResolveIsDark(AppThemeMode mode)
        {
            if (mode == AppThemeMode.Dark) return true;
            if (mode == AppThemeMode.Light) return false;
            return IsSystemDarkMode();
        }

        public static AppThemeMode ParseMode(string raw)
        {
            if (string.Equals(raw, "Dark", StringComparison.OrdinalIgnoreCase)) return AppThemeMode.Dark;
            if (string.Equals(raw, "Light", StringComparison.OrdinalIgnoreCase)) return AppThemeMode.Light;
            return AppThemeMode.System;
        }

        public static void ApplyTitleBarDarkMode(Form form, bool dark)
        {
            if (form == null || form.IsDisposed) return;

            if (!form.IsHandleCreated)
            {
                form.HandleCreated += (s, e) => ApplyTitleBarDarkModeCore(form.Handle, dark);
                return;
            }
            ApplyTitleBarDarkModeCore(form.Handle, dark);
        }

        private static void ApplyTitleBarDarkModeCore(IntPtr handle, bool dark)
        {
            if (handle == IntPtr.Zero) return;
            try
            {
                int useDark = dark ? 1 : 0;
                if (DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref useDark, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1, ref useDark, sizeof(int));
                }
            }
            catch { }
        }

        // 調色盤
        public static Color FormBg(bool dark) => dark ? Color.FromArgb(30, 30, 30) : Color.FromArgb(245, 246, 248);
        public static Color SurfaceBg(bool dark) => dark ? Color.FromArgb(37, 37, 38) : Color.White;
        public static Color BannerBg(bool dark) => dark ? Color.FromArgb(45, 45, 48) : Color.FromArgb(246, 248, 250);
        public static Color InputBg(bool dark) => dark ? Color.FromArgb(51, 51, 55) : Color.White;
        public static Color ReadOnlyBg(bool dark) => dark ? Color.FromArgb(42, 42, 45) : Color.FromArgb(250, 250, 250);
        public static Color TextPrimary(bool dark) => dark ? Color.FromArgb(240, 240, 240) : Color.FromArgb(32, 32, 32);
        public static Color TextMuted(bool dark) => dark ? Color.FromArgb(165, 165, 170) : Color.DimGray;
        public static Color AccentText(bool dark) => dark ? Color.FromArgb(96, 185, 255) : Color.FromArgb(0, 95, 175);
        public static Color DividerColor(bool dark) => dark ? Color.FromArgb(65, 65, 70) : Color.FromArgb(228, 232, 238);
        public static Color LinkColor(bool dark) => dark ? Color.FromArgb(96, 185, 255) : Color.FromArgb(0, 102, 204);
        public static Color TemplateOkColor(bool dark) => dark ? Color.FromArgb(108, 203, 95) : Color.FromArgb(16, 124, 16);
        public static Color TemplateErrColor(bool dark) => dark ? Color.FromArgb(255, 120, 117) : Color.Firebrick;

        public static void ApplyToForm(Form form, bool dark, bool isDialog = false)
        {
            if (form == null || form.IsDisposed) return;

            ApplyTitleBarDarkMode(form, dark);
            form.BackColor = isDialog ? SurfaceBg(dark) : FormBg(dark);
            form.ForeColor = TextPrimary(dark);

            ApplyRecursive(form, dark);
            form.Invalidate(true);
        }

        public static void ApplyToContextMenu(ContextMenuStrip cms, bool dark)
        {
            if (cms == null || cms.IsDisposed) return;
            cms.Renderer = dark ? new DarkToolStripRenderer() : new ToolStripProfessionalRenderer();
            cms.BackColor = dark ? Color.FromArgb(43, 43, 46) : SystemColors.Menu;
            cms.ForeColor = TextPrimary(dark);
            ApplyToolStripItems(cms.Items, dark);
        }

        private static void ApplyRecursive(Control parent, bool dark)
        {
            foreach (Control ctrl in parent.Controls)
            {
                string tag = ctrl.Tag as string;

                if (ctrl is MenuStrip ms)
                {
                    ms.Renderer = dark ? new DarkToolStripRenderer() : new ToolStripProfessionalRenderer();
                    ms.BackColor = SurfaceBg(dark);
                    ms.ForeColor = TextPrimary(dark);
                    ApplyToolStripItems(ms.Items, dark);
                }
                else if (ctrl is StatusStrip ss)
                {
                    ss.Renderer = dark ? new DarkToolStripRenderer() : new ToolStripProfessionalRenderer();
                    ss.BackColor = SurfaceBg(dark);
                    ss.ForeColor = TextPrimary(dark);
                    foreach (ToolStripItem item in ss.Items)
                    {
                        item.ForeColor = TextPrimary(dark);
                    }
                }
                else if (ctrl is FlatRoundedButton btn)
                {
                    ApplyButtonTheme(btn, tag, dark);
                }
                else if (ctrl is TabPage tp)
                {
                    tp.BackColor = SurfaceBg(dark);
                    tp.ForeColor = TextPrimary(dark);
                }
                else if (ctrl is Panel p)
                {
                    if (p.Height == 1)
                        p.BackColor = DividerColor(dark);
                    else if (tag == "banner")
                        p.BackColor = BannerBg(dark);
                    else if (tag == "body")
                        p.BackColor = FormBg(dark);
                    else if (!(p is TableLayoutPanel))
                        p.BackColor = Color.Transparent;
                }
                else if (ctrl is TextBox tb)
                {
                    tb.BackColor = tb.ReadOnly ? ReadOnlyBg(dark) : InputBg(dark);
                    tb.ForeColor = TextPrimary(dark);
                }
                else if (ctrl is ComboBox cb)
                {
                    cb.BackColor = InputBg(dark);
                    cb.ForeColor = TextPrimary(dark);
                }
                else if (ctrl is ListView lv)
                {
                    lv.BackColor = InputBg(dark);
                    lv.ForeColor = TextPrimary(dark);
                }
                else if (ctrl is PictureBox pb)
                {
                    pb.BackColor = ReadOnlyBg(dark);
                }
                else if (ctrl is LinkLabel ll)
                {
                    Color lc = LinkColor(dark);
                    ll.LinkColor = lc;
                    ll.VisitedLinkColor = lc;
                    ll.ActiveLinkColor = dark ? Color.FromArgb(140, 205, 255) : Color.FromArgb(0, 72, 150);
                }
                else if (ctrl is CheckBox chk)
                {
                    chk.ForeColor = TextPrimary(dark);
                }
                else if (ctrl is Label lbl)
                {
                    if (tag == "accent") lbl.ForeColor = AccentText(dark);
                    else if (tag == "muted") lbl.ForeColor = TextMuted(dark);
                    else if (tag == "author") lbl.ForeColor = Color.FromArgb(79, 172, 240);
                    else if (tag != "status") lbl.ForeColor = TextPrimary(dark);
                }

                if (ctrl.HasChildren)
                {
                    ApplyRecursive(ctrl, dark);
                }
            }
        }

        private static void ApplyToolStripItems(ToolStripItemCollection items, bool dark)
        {
            foreach (ToolStripItem item in items)
            {
                if (item.Tag as string == "danger")
                {
                    item.ForeColor = dark ? Color.FromArgb(255, 120, 117) : Color.Firebrick;
                }
                else
                {
                    item.ForeColor = TextPrimary(dark);
                }

                if (item is ToolStripDropDownItem ddi && ddi.HasDropDownItems)
                {
                    ddi.DropDown.BackColor = dark ? Color.FromArgb(43, 43, 46) : SystemColors.Menu;
                    ApplyToolStripItems(ddi.DropDownItems, dark);
                }
            }
        }

        private static void ApplyButtonTheme(FlatRoundedButton btn, string themeTag, bool dark)
        {
            if (themeTag == "primary")
            {
                btn.NormalBackColor = Color.FromArgb(0, 120, 212);
                btn.HoverBackColor = Color.FromArgb(16, 110, 190);
                btn.PressedBackColor = Color.FromArgb(0, 90, 158);
                btn.NormalForeColor = Color.White;
                btn.NormalBorderColor = Color.FromArgb(0, 102, 180);
            }
            else if (themeTag == "danger")
            {
                if (dark)
                {
                    btn.NormalBackColor = Color.FromArgb(74, 34, 36);
                    btn.HoverBackColor = Color.FromArgb(94, 42, 45);
                    btn.PressedBackColor = Color.FromArgb(115, 48, 52);
                    btn.NormalForeColor = Color.FromArgb(255, 150, 148);
                    btn.NormalBorderColor = Color.FromArgb(140, 66, 70);
                }
                else
                {
                    btn.NormalBackColor = Color.FromArgb(255, 245, 245);
                    btn.HoverBackColor = Color.FromArgb(253, 230, 230);
                    btn.PressedBackColor = Color.FromArgb(248, 210, 210);
                    btn.NormalForeColor = Color.Firebrick;
                    btn.NormalBorderColor = Color.FromArgb(230, 176, 170);
                }
            }
            else
            {
                if (dark)
                {
                    btn.NormalBackColor = Color.FromArgb(51, 51, 55);
                    btn.HoverBackColor = Color.FromArgb(66, 66, 72);
                    btn.PressedBackColor = Color.FromArgb(80, 80, 88);
                    btn.NormalForeColor = Color.FromArgb(240, 240, 240);
                    btn.NormalBorderColor = Color.FromArgb(85, 85, 92);
                }
                else
                {
                    btn.NormalBackColor = Color.White;
                    btn.HoverBackColor = Color.FromArgb(242, 245, 249);
                    btn.PressedBackColor = Color.FromArgb(228, 234, 242);
                    btn.NormalForeColor = Color.FromArgb(40, 40, 40);
                    btn.NormalBorderColor = Color.FromArgb(195, 195, 195);
                }
            }

            if (dark)
            {
                btn.DisabledBackColor = Color.FromArgb(44, 44, 48);
                btn.DisabledForeColor = Color.FromArgb(115, 115, 120);
                btn.DisabledBorderColor = Color.FromArgb(65, 65, 70);
            }
            else
            {
                btn.DisabledBackColor = Color.FromArgb(240, 240, 240);
                btn.DisabledForeColor = Color.FromArgb(150, 150, 150);
                btn.DisabledBorderColor = Color.FromArgb(215, 215, 215);
            }

            btn.Invalidate();
        }

        private sealed class DarkColorTable : ProfessionalColorTable
        {
            private static readonly Color Bg = Color.FromArgb(43, 43, 46);
            private static readonly Color Hover = Color.FromArgb(62, 62, 68);
            private static readonly Color Border = Color.FromArgb(72, 72, 78);

            public override Color MenuStripGradientBegin => Color.FromArgb(37, 37, 38);
            public override Color MenuStripGradientEnd => Color.FromArgb(37, 37, 38);
            public override Color MenuItemSelected => Hover;
            public override Color MenuItemSelectedGradientBegin => Hover;
            public override Color MenuItemSelectedGradientEnd => Hover;
            public override Color MenuItemPressedGradientBegin => Hover;
            public override Color MenuItemPressedGradientEnd => Hover;
            public override Color MenuItemBorder => Border;
            public override Color MenuBorder => Border;
            public override Color ToolStripDropDownBackground => Bg;
            public override Color ImageMarginGradientBegin => Bg;
            public override Color ImageMarginGradientMiddle => Bg;
            public override Color ImageMarginGradientEnd => Bg;
            public override Color SeparatorDark => Border;
            public override Color SeparatorLight => Border;
            public override Color CheckBackground => Color.FromArgb(0, 120, 212);
            public override Color CheckSelectedBackground => Color.FromArgb(16, 110, 190);
        }

        private sealed class DarkToolStripRenderer : ToolStripProfessionalRenderer
        {
            public DarkToolStripRenderer() : base(new DarkColorTable()) { }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                if (e.Item.Tag as string == "danger")
                    e.TextColor = Color.FromArgb(255, 120, 117);
                else
                    e.TextColor = e.Item.Enabled ? Color.FromArgb(240, 240, 240) : Color.FromArgb(130, 130, 135);
                base.OnRenderItemText(e);
            }

            protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
            {
                e.ArrowColor = Color.FromArgb(220, 220, 220);
                base.OnRenderArrow(e);
            }
        }
    }
}
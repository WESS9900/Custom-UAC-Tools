using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace CUT
{
    internal enum AppThemeMode
    {
        System = 0,
        Light = 1,
        Dark = 2
    }

    internal enum ButtonTheme
    {
        White,
        Primary,
        Danger
    }

    internal sealed class ThemePalette
    {
        public bool IsDark;
        public Color WindowBg;
        public Color SurfaceBg;
        public Color BannerBg;
        public Color InputBg;
        public Color MenuBg;
        public Color MenuHoverBg;
        public Color HeaderBg;
        public Color TabInactiveBg;
        public Color TabHoverBg;
        public Color Border;
        public Color Divider;
        public Color TextPrimary;
        public Color TextMuted;
        public Color Accent;
        public Color AccentHover;
        public Color AccentPressed;
        public Color AccentText;
        public Color AuthorText;
        public Color LinkText;
        public Color SuccessText;
        public Color DangerText;
        public Color SelectionBg;
        public Color SelectionText;

        public Color BtnWhiteBg, BtnWhiteHover, BtnWhitePressed, BtnWhiteFg, BtnWhiteBorder;
        public Color BtnDangerBg, BtnDangerHover, BtnDangerPressed, BtnDangerFg, BtnDangerBorder;
        public Color BtnDisabledBg, BtnDisabledFg, BtnDisabledBorder;

        public static readonly ThemePalette Light = new ThemePalette
        {
            IsDark = false,
            WindowBg = Color.FromArgb(245, 246, 248),
            SurfaceBg = Color.White,
            BannerBg = Color.FromArgb(246, 248, 250),
            InputBg = Color.White,
            MenuBg = Color.White,
            MenuHoverBg = Color.FromArgb(232, 240, 250),
            HeaderBg = Color.FromArgb(243, 245, 248),
            TabInactiveBg = Color.FromArgb(236, 239, 243),
            TabHoverBg = Color.FromArgb(226, 232, 240),
            Border = Color.FromArgb(208, 213, 221),
            Divider = Color.FromArgb(228, 232, 238),
            TextPrimary = Color.FromArgb(30, 30, 30),
            TextMuted = Color.FromArgb(105, 110, 118),
            Accent = Color.FromArgb(0, 120, 212),
            AccentHover = Color.FromArgb(16, 110, 190),
            AccentPressed = Color.FromArgb(0, 90, 158),
            AccentText = Color.FromArgb(0, 95, 175),
            AuthorText = Color.FromArgb(79, 172, 240),
            LinkText = Color.FromArgb(0, 102, 204),
            SuccessText = Color.FromArgb(16, 124, 16),
            DangerText = Color.Firebrick,
            SelectionBg = Color.FromArgb(204, 232, 255),
            SelectionText = Color.FromArgb(20, 20, 20),

            BtnWhiteBg = Color.White,
            BtnWhiteHover = Color.FromArgb(242, 245, 249),
            BtnWhitePressed = Color.FromArgb(228, 234, 242),
            BtnWhiteFg = Color.FromArgb(40, 40, 40),
            BtnWhiteBorder = Color.FromArgb(195, 195, 195),

            BtnDangerBg = Color.FromArgb(255, 245, 245),
            BtnDangerHover = Color.FromArgb(253, 230, 230),
            BtnDangerPressed = Color.FromArgb(248, 210, 210),
            BtnDangerFg = Color.Firebrick,
            BtnDangerBorder = Color.FromArgb(230, 176, 170),

            BtnDisabledBg = Color.FromArgb(240, 240, 240),
            BtnDisabledFg = Color.FromArgb(150, 150, 150),
            BtnDisabledBorder = Color.FromArgb(215, 215, 215)
        };

        public static readonly ThemePalette Dark = new ThemePalette
        {
            IsDark = true,
            WindowBg = Color.FromArgb(28, 28, 30),
            SurfaceBg = Color.FromArgb(37, 37, 40),
            BannerBg = Color.FromArgb(44, 44, 48),
            InputBg = Color.FromArgb(48, 48, 52),
            MenuBg = Color.FromArgb(34, 34, 37),
            MenuHoverBg = Color.FromArgb(56, 56, 62),
            HeaderBg = Color.FromArgb(46, 46, 50),
            TabInactiveBg = Color.FromArgb(32, 32, 35),
            TabHoverBg = Color.FromArgb(46, 46, 51),
            Border = Color.FromArgb(68, 68, 74),
            Divider = Color.FromArgb(58, 58, 64),
            TextPrimary = Color.FromArgb(238, 238, 240),
            TextMuted = Color.FromArgb(160, 162, 168),
            Accent = Color.FromArgb(0, 120, 212),
            AccentHover = Color.FromArgb(24, 134, 224),
            AccentPressed = Color.FromArgb(0, 96, 170),
            AccentText = Color.FromArgb(88, 178, 255),
            AuthorText = Color.FromArgb(108, 196, 255),
            LinkText = Color.FromArgb(96, 184, 255),
            SuccessText = Color.FromArgb(108, 203, 95),
            DangerText = Color.FromArgb(244, 124, 124),
            SelectionBg = Color.FromArgb(18, 86, 146),
            SelectionText = Color.White,

            BtnWhiteBg = Color.FromArgb(52, 52, 56),
            BtnWhiteHover = Color.FromArgb(64, 64, 70),
            BtnWhitePressed = Color.FromArgb(44, 44, 48),
            BtnWhiteFg = Color.FromArgb(238, 238, 240),
            BtnWhiteBorder = Color.FromArgb(82, 82, 90),

            BtnDangerBg = Color.FromArgb(72, 34, 38),
            BtnDangerHover = Color.FromArgb(92, 42, 46),
            BtnDangerPressed = Color.FromArgb(60, 28, 32),
            BtnDangerFg = Color.FromArgb(255, 165, 165),
            BtnDangerBorder = Color.FromArgb(128, 58, 64),

            BtnDisabledBg = Color.FromArgb(42, 42, 45),
            BtnDisabledFg = Color.FromArgb(118, 118, 124),
            BtnDisabledBorder = Color.FromArgb(62, 62, 66)
        };
    }

    internal static class ThemeHelper
    {
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_OLD = 19;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);

        // Win10 1903+ / Win11 啟用原生深色捲軸
        [DllImport("uxtheme.dll", EntryPoint = "#135")]
        private static extern int SetPreferredAppMode(int preferredAppMode);

        [DllImport("uxtheme.dll", EntryPoint = "#136")]
        private static extern void FlushMenuThemes();

        public static void ApplyAppDarkPreference(bool isDark)
        {
            try
            {
                // 2 = ForceDark, 3 = ForceLight
                SetPreferredAppMode(isDark ? 2 : 3);
                FlushMenuThemes();
            }
            catch { }
        }

        public static ThemePalette Palette(bool isDark)
        {
            return isDark ? ThemePalette.Dark : ThemePalette.Light;
        }

        public static AppThemeMode ParseMode(string raw)
        {
            if (string.Equals(raw, "Dark", StringComparison.OrdinalIgnoreCase)) return AppThemeMode.Dark;
            if (string.Equals(raw, "Light", StringComparison.OrdinalIgnoreCase)) return AppThemeMode.Light;
            return AppThemeMode.System;
        }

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

        public static void ApplyDarkTitleBar(IntPtr handle, bool isDark)
        {
            if (handle == IntPtr.Zero) return;
            int val = isDark ? 1 : 0;
            try
            {
                if (DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref val, sizeof(int)) != 0)
                    DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE_OLD, ref val, sizeof(int));
            }
            catch { }
        }

        public static void ApplyNativeScrollTheme(Control ctrl, bool isDark)
        {
            if (ctrl == null || !ctrl.IsHandleCreated) return;
            try { SetWindowTheme(ctrl.Handle, isDark ? "DarkMode_Explorer" : "Explorer", null); }
            catch { }
        }

        public static ToolStripRenderer CreateRenderer(bool isDark)
        {
            return new ThemedToolStripRenderer(Palette(isDark));
        }

        public static void ApplyButtonPalette(FlatRoundedButton btn, ButtonTheme role, bool isDark)
        {
            ThemePalette p = Palette(isDark);
            btn.Tag = role;
            btn.DisabledBackColor = p.BtnDisabledBg;
            btn.DisabledForeColor = p.BtnDisabledFg;
            btn.DisabledBorderColor = p.BtnDisabledBorder;

            if (role == ButtonTheme.Primary)
            {
                btn.NormalBackColor = p.Accent;
                btn.HoverBackColor = p.AccentHover;
                btn.PressedBackColor = p.AccentPressed;
                btn.NormalForeColor = Color.White;
                btn.NormalBorderColor = p.AccentPressed;
            }
            else if (role == ButtonTheme.Danger)
            {
                btn.NormalBackColor = p.BtnDangerBg;
                btn.HoverBackColor = p.BtnDangerHover;
                btn.PressedBackColor = p.BtnDangerPressed;
                btn.NormalForeColor = p.BtnDangerFg;
                btn.NormalBorderColor = p.BtnDangerBorder;
            }
            else
            {
                btn.NormalBackColor = p.BtnWhiteBg;
                btn.HoverBackColor = p.BtnWhiteHover;
                btn.PressedBackColor = p.BtnWhitePressed;
                btn.NormalForeColor = p.BtnWhiteFg;
                btn.NormalBorderColor = p.BtnWhiteBorder;
            }
            btn.Invalidate();
        }

        public static void ApplyMenuTheme(ToolStrip strip, bool isDark)
        {
            if (strip == null) return;
            ThemePalette p = Palette(isDark);
            strip.Renderer = CreateRenderer(isDark);
            strip.BackColor = p.MenuBg;
            strip.ForeColor = p.TextPrimary;
            ApplyMenuItemsRecursive(strip.Items, p);
        }

        private static void ApplyMenuItemsRecursive(ToolStripItemCollection items, ThemePalette p)
        {
            foreach (ToolStripItem item in items)
            {
                item.ForeColor = (item.Tag as string == "danger") ? p.DangerText : p.TextPrimary;

                if (item is ToolStripDropDownItem dd && dd.HasDropDownItems)
                {
                    dd.DropDown.BackColor = p.MenuBg;
                    dd.DropDown.ForeColor = p.TextPrimary;
                    ApplyMenuItemsRecursive(dd.DropDownItems, p);
                }
            }
        }

        public static void ApplyTheme(Form form, bool isDark, bool isRounded)
        {
            ApplyAppDarkPreference(isDark);
            ThemePalette p = Palette(isDark);
            if (form.IsHandleCreated) ApplyDarkTitleBar(form.Handle, isDark);

            string formTag = form.Tag as string;
            form.BackColor = (formTag == "surface") ? p.SurfaceBg : p.WindowBg;
            form.ForeColor = p.TextPrimary;

            ApplyControlsRecursive(form, p, isDark, isRounded);
            form.Invalidate(true);
        }

        private static void ApplyControlsRecursive(Control parent, ThemePalette p, bool isDark, bool isRounded)
        {
            foreach (Control ctrl in parent.Controls)
            {
                string tag = ctrl.Tag as string;

                if (ctrl is MenuStrip ms)
                {
                    ApplyMenuTheme(ms, isDark);
                }
                else if (ctrl is StatusStrip ss)
                {
                    ss.Renderer = CreateRenderer(isDark);
                    ss.BackColor = p.MenuBg;
                    ss.ForeColor = p.TextPrimary;
                    foreach (ToolStripItem item in ss.Items)
                        item.ForeColor = p.TextPrimary;
                }
                else if (ctrl is ThemedTabControl tc)
                {
                    tc.ApplyPalette(p);
                }
                else if (ctrl is TabPage tp)
                {
                    tp.BackColor = p.SurfaceBg;
                    tp.ForeColor = p.TextPrimary;
                    ApplyNativeScrollTheme(tp, isDark);
                }
                else if (ctrl is ThemedBorderPanel bp)
                {
                    bp.BackColor = (tag == "banner") ? p.BannerBg : p.SurfaceBg;
                    bp.BorderColor = p.Border;
                    bp.Invalidate();
                }
                else if (ctrl is ThemedPictureBox pb)
                {
                    pb.BackColor = p.InputBg;
                    pb.BorderColor = p.Border;
                    pb.Invalidate();
                }
                else if (ctrl is Panel pnl)
                {
                    if (tag == "divider") pnl.BackColor = p.Divider;
                    else if (tag == "windowBg") pnl.BackColor = p.WindowBg;
                    else if (tag == "banner") pnl.BackColor = p.BannerBg;
                    else if (tag == "surface") pnl.BackColor = p.SurfaceBg;
                    else if (!(pnl is TableLayoutPanel)) pnl.BackColor = Color.Transparent;
                }
                else if (ctrl is FlatRoundedButton fbtn)
                {
                    ButtonTheme role = (fbtn.Tag is ButtonTheme bt) ? bt : ButtonTheme.White;
                    fbtn.Rounded = isRounded;
                    ApplyButtonPalette(fbtn, role, isDark);
                }
                else if (ctrl is ThemedTextBox tb)
                {
                    tb.ApplyPalette(p, tag == "readonlyBox");
                }
                else if (ctrl is ThemedCheckBox chk)
                {
                    chk.Rounded = isRounded;
                    chk.ApplyPalette(p);
                }
                else if (ctrl is ThemedListView lv)
                {
                    lv.ApplyPalette(p);
                }
                else if (ctrl is ThemedComboBox cbo)
                {
                    cbo.ApplyPalette(p);
                }
                else if (ctrl is LinkLabel lnk)
                {
                    lnk.LinkColor = p.LinkText;
                    lnk.VisitedLinkColor = p.LinkText;
                    lnk.ActiveLinkColor = p.AccentHover;
                    lnk.ForeColor = p.LinkText;
                }
                else if (ctrl is Label lbl)
                {
                    if (tag == "section" || tag == "title") lbl.ForeColor = p.AccentText;
                    else if (tag == "muted") lbl.ForeColor = p.TextMuted;
                    else if (tag == "author") lbl.ForeColor = p.AuthorText;
                    else if (tag == "success") lbl.ForeColor = p.SuccessText;
                    else if (tag == "danger") lbl.ForeColor = p.DangerText;
                    else lbl.ForeColor = p.TextPrimary;
                }

                if (ctrl.HasChildren)
                    ApplyControlsRecursive(ctrl, p, isDark, isRounded);
            }
        }
    }

    // -------------------- 自訂選單 / 狀態列渲染器 --------------------

    internal sealed class ThemedToolStripRenderer : ToolStripProfessionalRenderer
    {
        private readonly ThemePalette _p;

        public ThemedToolStripRenderer(ThemePalette palette)
            : base(new ThemedColorTable(palette))
        {
            _p = palette;
            RoundedEdges = false;
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (SolidBrush br = new SolidBrush(_p.MenuBg))
                e.Graphics.FillRectangle(br, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (Pen pen = new Pen(_p.Border, 1f))
            {
                if (e.ToolStrip is StatusStrip)
                    e.Graphics.DrawLine(pen, 0, 0, e.ToolStrip.Width, 0);
                else if (e.ToolStrip is MenuStrip)
                    e.Graphics.DrawLine(pen, 0, e.ToolStrip.Height - 1, e.ToolStrip.Width, e.ToolStrip.Height - 1);
                else
                    e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            }
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.Item.Selected || e.Item.Pressed)
            {
                Rectangle r = new Rectangle(2, 1, e.Item.Width - 4, e.Item.Height - 2);
                using (SolidBrush br = new SolidBrush(_p.MenuHoverBg))
                    e.Graphics.FillRectangle(br, r);
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            if (e.Item.Enabled)
                e.TextColor = (e.Item.Tag as string == "danger") ? _p.DangerText : _p.TextPrimary;
            else
                e.TextColor = _p.TextMuted;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            using (Pen pen = new Pen(_p.Divider, 1f))
            {
                if (e.Vertical)
                {
                    int x = e.Item.Width / 2;
                    e.Graphics.DrawLine(pen, x, 3, x, e.Item.Height - 4);
                }
                else
                {
                    int y = e.Item.Height / 2;
                    e.Graphics.DrawLine(pen, 26, y, e.Item.Width - 6, y);
                }
            }
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(e.ImageRectangle.X + 1, e.ImageRectangle.Y + 1, 14, 14);
            using (SolidBrush br = new SolidBrush(_p.Accent))
                g.FillRectangle(br, r);
            using (Pen pen = new Pen(Color.White, 1.8f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                g.DrawLines(pen, new[]
                {
                    new PointF(r.X + 3f, r.Y + 7.2f),
                    new PointF(r.X + 6f, r.Y + 10.2f),
                    new PointF(r.X + 11.2f, r.Y + 4.2f)
                });
            }
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = e.Item.Enabled ? _p.TextPrimary : _p.TextMuted;
            base.OnRenderArrow(e);
        }

        protected override void OnRenderStatusStripSizingGrip(ToolStripRenderEventArgs e)
        {
            Graphics g = e.Graphics;
            int right = e.ToolStrip.Width - 4;
            int bottom = e.ToolStrip.Height - 4;
            using (SolidBrush br = new SolidBrush(_p.Border))
            {
                for (int row = 0; row < 3; row++)
                    for (int col = 0; col <= row; col++)
                        g.FillRectangle(br, right - col * 4, bottom - (2 - row) * 4, 2, 2);
            }
        }

        private sealed class ThemedColorTable : ProfessionalColorTable
        {
            private readonly ThemePalette _p;
            public ThemedColorTable(ThemePalette p) { _p = p; }
            public override Color ToolStripDropDownBackground => _p.MenuBg;
            public override Color ImageMarginGradientBegin => _p.MenuBg;
            public override Color ImageMarginGradientMiddle => _p.MenuBg;
            public override Color ImageMarginGradientEnd => _p.MenuBg;
            public override Color MenuBorder => _p.Border;
            public override Color MenuItemBorder => Color.Transparent;
            public override Color MenuItemSelected => _p.MenuHoverBg;
            public override Color MenuItemSelectedGradientBegin => _p.MenuHoverBg;
            public override Color MenuItemSelectedGradientEnd => _p.MenuHoverBg;
            public override Color MenuItemPressedGradientBegin => _p.MenuHoverBg;
            public override Color MenuItemPressedGradientEnd => _p.MenuHoverBg;
            public override Color MenuStripGradientBegin => _p.MenuBg;
            public override Color MenuStripGradientEnd => _p.MenuBg;
            public override Color StatusStripGradientBegin => _p.MenuBg;
            public override Color StatusStripGradientEnd => _p.MenuBg;
            public override Color SeparatorDark => _p.Divider;
            public override Color SeparatorLight => _p.Divider;
        }
    }

    // -------------------- 自繪深淺色 TabControl --------------------

    internal class ThemedTabControl : TabControl
    {
        private const int WM_ERASEBKGND = 0x0014;
        private const int WM_SETCURSOR = 0x0020;

        private ThemePalette _p = ThemePalette.Light;
        private int _hoverIndex = -1;

        public ThemedTabControl()
        {
            SetStyle(ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
        }

        public void ApplyPalette(ThemePalette p)
        {
            _p = p;
            foreach (TabPage tp in TabPages)
            {
                tp.BackColor = p.SurfaceBg;
                tp.ForeColor = p.TextPrimary;
            }
            Invalidate();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_ERASEBKGND)
            {
                m.Result = new IntPtr(1);
                return;
            }
            if (m.Msg == WM_SETCURSOR && _hoverIndex >= 0 && NativeCursors.HandHandle != IntPtr.Zero)
            {
                NativeCursors.SetCursor(NativeCursors.HandHandle);
                m.Result = new IntPtr(1);
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int idx = -1;
            for (int i = 0; i < TabCount; i++)
            {
                if (GetTabRect(i).Contains(e.Location)) { idx = i; break; }
            }
            if (idx != _hoverIndex) { _hoverIndex = idx; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverIndex != -1) { _hoverIndex = -1; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            using (SolidBrush bg = new SolidBrush(_p.WindowBg))
                g.FillRectangle(bg, ClientRectangle);

            int tabBottom = (TabCount > 0) ? GetTabRect(0).Bottom : 26;
            Rectangle pageArea = new Rectangle(0, tabBottom, Width - 1, Math.Max(0, Height - tabBottom - 1));

            using (SolidBrush pageBr = new SolidBrush(_p.SurfaceBg))
                g.FillRectangle(pageBr, pageArea);

            using (Pen borderPen = new Pen(_p.Border, 1f))
                g.DrawRectangle(borderPen, pageArea);

            for (int i = 0; i < TabCount; i++)
                if (i != SelectedIndex) DrawTabItem(g, i, false);

            if (SelectedIndex >= 0 && SelectedIndex < TabCount)
                DrawTabItem(g, SelectedIndex, true);
        }

        private void DrawTabItem(Graphics g, int index, bool selected)
        {
            Rectangle r = GetTabRect(index);
            if (r.Width <= 0 || r.Height <= 0) return;

            if (selected)
            {
                Rectangle tabRect = new Rectangle(r.X, r.Y, r.Width, r.Height + 1);
                using (SolidBrush br = new SolidBrush(_p.SurfaceBg))
                    g.FillRectangle(br, tabRect);
                using (SolidBrush acc = new SolidBrush(_p.Accent))
                    g.FillRectangle(acc, tabRect.X, tabRect.Y, tabRect.Width, 2);
                using (Pen pen = new Pen(_p.Border, 1f))
                {
                    g.DrawLine(pen, tabRect.Left, tabRect.Top, tabRect.Left, tabRect.Bottom - 1);
                    g.DrawLine(pen, tabRect.Right, tabRect.Top, tabRect.Right, tabRect.Bottom - 1);
                }
                using (Pen coverPen = new Pen(_p.SurfaceBg, 2f))
                    g.DrawLine(coverPen, tabRect.Left + 1, tabRect.Bottom, tabRect.Right - 1, tabRect.Bottom);

                TextRenderer.DrawText(g, TabPages[index].Text, Font, r, _p.TextPrimary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
            else
            {
                Rectangle tabRect = new Rectangle(r.X, r.Y + 2, r.Width, Math.Max(0, r.Height - 2));
                Color fill = (index == _hoverIndex) ? _p.TabHoverBg : _p.TabInactiveBg;
                using (SolidBrush br = new SolidBrush(fill))
                    g.FillRectangle(br, tabRect);
                using (Pen pen = new Pen(_p.Border, 1f))
                {
                    g.DrawLine(pen, tabRect.Left, tabRect.Top, tabRect.Right, tabRect.Top);
                    g.DrawLine(pen, tabRect.Left, tabRect.Top, tabRect.Left, tabRect.Bottom - 1);
                    g.DrawLine(pen, tabRect.Right, tabRect.Top, tabRect.Right, tabRect.Bottom - 1);
                }

                Color textCol = (index == _hoverIndex) ? _p.TextPrimary : _p.TextMuted;
                TextRenderer.DrawText(g, TabPages[index].Text, Font, tabRect, textCol,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }
    }

    // -------------------- 自繪深淺色 TextBox --------------------

    internal class ThemedTextBox : TextBox
    {
        private const int WM_NCPAINT = 0x0085;
        private const int WM_PAINT = 0x000F;
        private const uint RDW_INVALIDATE = 0x0001;
        private const uint RDW_FRAME = 0x0400;

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindowDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("user32.dll")]
        private static extern bool RedrawWindow(IntPtr hWnd, IntPtr lprcUpdate, IntPtr hrgnUpdate, uint flags);

        private Color _borderColor = Color.FromArgb(208, 213, 221);
        private Color _focusBorderColor = Color.FromArgb(0, 120, 212);
        private bool _isDark = false;

        public ThemedTextBox()
        {
            BorderStyle = BorderStyle.FixedSingle;
        }

        public void ApplyPalette(ThemePalette p, bool isReadonlyBox)
        {
            _isDark = p.IsDark;
            _borderColor = p.Border;
            _focusBorderColor = p.Accent;
            BackColor = isReadonlyBox ? p.BannerBg : p.InputBg;
            ForeColor = p.TextPrimary;
            ThemeHelper.ApplyNativeScrollTheme(this, p.IsDark);
            RedrawFrame();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ThemeHelper.ApplyNativeScrollTheme(this, _isDark);
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); RedrawFrame(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); RedrawFrame(); }

        private void RedrawFrame()
        {
            if (IsHandleCreated)
                RedrawWindow(Handle, IntPtr.Zero, IntPtr.Zero, RDW_FRAME | RDW_INVALIDATE);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if ((m.Msg == WM_NCPAINT || m.Msg == WM_PAINT) && BorderStyle == BorderStyle.FixedSingle)
            {
                IntPtr hdc = GetWindowDC(Handle);
                if (hdc != IntPtr.Zero)
                {
                    try
                    {
                        using (Graphics g = Graphics.FromHdc(hdc))
                        using (Pen pen = new Pen(Focused && !ReadOnly ? _focusBorderColor : _borderColor, 1f))
                            g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
                    }
                    finally { ReleaseDC(Handle, hdc); }
                }
            }
        }
    }

    // -------------------- 自繪深淺色 CheckBox --------------------

    internal class ThemedCheckBox : CheckBox
    {
        private const int WM_SETCURSOR = 0x0020;

        private ThemePalette _p = ThemePalette.Light;
        private bool _rounded = false;
        private bool _hovered = false;

        public bool Rounded
        {
            get { return _rounded; }
            set { if (_rounded != value) { _rounded = value; Invalidate(); } }
        }

        public ThemedCheckBox()
        {
            SetStyle(ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            AutoSize = false;
            Cursor = NativeCursors.Hand;
        }

        public void ApplyPalette(ThemePalette p)
        {
            _p = p;
            BackColor = p.SurfaceBg;
            ForeColor = p.TextPrimary;
            Invalidate();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_SETCURSOR && Enabled && NativeCursors.HandHandle != IntPtr.Zero)
            {
                NativeCursors.SetCursor(NativeCursors.HandHandle);
                m.Result = new IntPtr(1);
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnMouseEnter(EventArgs e) { _hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hovered = false; Invalidate(); base.OnMouseLeave(e); }

        private Color ResolveBg()
        {
            Control c = Parent;
            while (c != null)
            {
                if (c.BackColor.A == 255 && c.BackColor != Color.Transparent) return c.BackColor;
                c = c.Parent;
            }
            return _p.SurfaceBg;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(ResolveBg());
            g.SmoothingMode = SmoothingMode.AntiAlias;

            const int boxSize = 15;
            int boxY = (Height - boxSize) / 2;
            RectangleF boxRect = new RectangleF(1f, boxY, boxSize, boxSize);

            Color fillCol;
            Color borderCol;
            if (!Enabled)
            {
                fillCol = _p.BtnDisabledBg;
                borderCol = _p.BtnDisabledBorder;
            }
            else if (Checked)
            {
                fillCol = _hovered ? _p.AccentHover : _p.Accent;
                borderCol = fillCol;
            }
            else
            {
                fillCol = _p.InputBg;
                borderCol = _hovered ? _p.Accent : (_p.IsDark ? Color.FromArgb(115, 115, 125) : Color.FromArgb(135, 140, 150));
            }

            using (GraphicsPath path = CreateBoxPath(boxRect, _rounded ? 3f : 0f))
            using (SolidBrush br = new SolidBrush(fillCol))
            using (Pen pen = new Pen(borderCol, 1.2f))
            {
                g.FillPath(br, path);
                g.DrawPath(pen, path);
            }

            if (Checked)
            {
                using (Pen checkPen = new Pen(Enabled ? Color.White : _p.BtnDisabledFg, 1.9f))
                {
                    checkPen.StartCap = LineCap.Round;
                    checkPen.EndCap = LineCap.Round;
                    checkPen.LineJoin = LineJoin.Round;
                    g.DrawLines(checkPen, new[]
                    {
                        new PointF(boxRect.X + 3.2f, boxRect.Y + 7.8f),
                        new PointF(boxRect.X + 6.4f, boxRect.Y + 11.0f),
                        new PointF(boxRect.X + 11.8f, boxRect.Y + 4.4f)
                    });
                }
            }

            Rectangle textRect = new Rectangle(boxSize + 7, 0, Math.Max(0, Width - boxSize - 7), Height);
            Color textCol = Enabled ? _p.TextPrimary : _p.TextMuted;
            TextRenderer.DrawText(g, Text, Font, textRect, textCol,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private static GraphicsPath CreateBoxPath(RectangleF r, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (radius <= 0f)
            {
                path.AddRectangle(r);
                path.CloseFigure();
                return path;
            }
            float d = radius * 2f;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    // -------------------- 自繪深淺色 ListView（含標題列右側補色） --------------------

    internal class ThemedListView : ListView
    {
        private const int WM_NCPAINT = 0x0085;
        private const int WM_PAINT = 0x000F;
        private const int WM_ERASEBKGND = 0x0014;
        private const int LVM_GETHEADER = 0x101F;
        private const uint RDW_INVALIDATE = 0x0001;
        private const uint RDW_FRAME = 0x0400;

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindowDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("user32.dll")]
        private static extern bool RedrawWindow(IntPtr hWnd, IntPtr lprcUpdate, IntPtr hrgnUpdate, uint flags);

        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        private sealed class HeaderBgPainter : NativeWindow
        {
            private readonly ThemedListView _owner;
            public HeaderBgPainter(ThemedListView owner) { _owner = owner; }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == WM_ERASEBKGND)
                {
                    if (GetClientRect(Handle, out RECT rc))
                    {
                        using (Graphics g = Graphics.FromHdc(m.WParam))
                        using (SolidBrush br = new SolidBrush(_owner._p.HeaderBg))
                        using (Pen pen = new Pen(_owner._p.Border, 1f))
                        {
                            int w = rc.Right - rc.Left;
                            int h = rc.Bottom - rc.Top;
                            g.FillRectangle(br, 0, 0, w, h);
                            g.DrawLine(pen, 0, h - 1, w, h - 1);
                        }
                    }
                    m.Result = new IntPtr(1);
                    return;
                }
                base.WndProc(ref m);
            }
        }

        private ThemePalette _p = ThemePalette.Light;
        private HeaderBgPainter _headerPainter;

        public ThemedListView()
        {
            DoubleBuffered = true;
            OwnerDraw = true;
            View = View.Details;
            FullRowSelect = true;
            MultiSelect = false;
            GridLines = false;
            BorderStyle = BorderStyle.FixedSingle;
        }

        public void ApplyPalette(ThemePalette p)
        {
            _p = p;
            BackColor = p.SurfaceBg;
            ForeColor = p.TextPrimary;
            ThemeHelper.ApplyNativeScrollTheme(this, p.IsDark);
            if (IsHandleCreated)
            {
                RedrawWindow(Handle, IntPtr.Zero, IntPtr.Zero, RDW_FRAME | RDW_INVALIDATE);
                IntPtr hHdr = SendMessage(Handle, LVM_GETHEADER, IntPtr.Zero, IntPtr.Zero);
                if (hHdr != IntPtr.Zero) RedrawWindow(hHdr, IntPtr.Zero, IntPtr.Zero, RDW_INVALIDATE);
            }
            Invalidate();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ThemeHelper.ApplyNativeScrollTheme(this, _p.IsDark);
            IntPtr hHdr = SendMessage(Handle, LVM_GETHEADER, IntPtr.Zero, IntPtr.Zero);
            if (hHdr != IntPtr.Zero)
            {
                if (_headerPainter != null) _headerPainter.ReleaseHandle();
                _headerPainter = new HeaderBgPainter(this);
                _headerPainter.AssignHandle(hHdr);
            }
            FitLastColumn();
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            if (_headerPainter != null)
            {
                _headerPainter.ReleaseHandle();
                _headerPainter = null;
            }
            base.OnHandleDestroyed(e);
        }

        protected override void OnSizeChanged(EventArgs e) { base.OnSizeChanged(e); FitLastColumn(); }
        protected override void OnVisibleChanged(EventArgs e) { base.OnVisibleChanged(e); if (Visible) FitLastColumn(); }
        protected override void OnSelectedIndexChanged(EventArgs e) { base.OnSelectedIndexChanged(e); Invalidate(); }

        public void FitLastColumn()
        {
            if (Columns.Count == 0 || ClientSize.Width <= 40) return;
            int others = 0;
            for (int i = 0; i < Columns.Count - 1; i++) others += Columns[i].Width;
            int remain = ClientSize.Width - others - 2;
            if (remain > 90) Columns[Columns.Count - 1].Width = remain;
        }

        protected override void OnDrawColumnHeader(DrawListViewColumnHeaderEventArgs e)
        {
            using (SolidBrush br = new SolidBrush(_p.HeaderBg))
                e.Graphics.FillRectangle(br, e.Bounds);

            using (Pen pen = new Pen(_p.Border, 1f))
            {
                e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
                e.Graphics.DrawLine(pen, e.Bounds.Right - 1, e.Bounds.Top + 4, e.Bounds.Right - 1, e.Bounds.Bottom - 5);
            }

            Rectangle textRect = new Rectangle(e.Bounds.X + 6, e.Bounds.Y, Math.Max(0, e.Bounds.Width - 10), e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, e.Header.Text, Font, textRect, _p.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        protected override void OnDrawItem(DrawListViewItemEventArgs e)
        {
            bool selected = e.Item.Selected;
            Color bg = selected ? _p.SelectionBg : _p.SurfaceBg;
            Rectangle fullRow = new Rectangle(0, e.Bounds.Y, ClientSize.Width, e.Bounds.Height);

            using (SolidBrush br = new SolidBrush(bg))
                e.Graphics.FillRectangle(br, fullRow);

            using (Pen sep = new Pen(_p.Divider, 1f))
                e.Graphics.DrawLine(sep, 0, e.Bounds.Bottom - 1, ClientSize.Width, e.Bounds.Bottom - 1);
        }

        protected override void OnDrawSubItem(DrawListViewSubItemEventArgs e)
        {
            bool selected = e.Item.Selected;
            Color fg = selected ? _p.SelectionText : _p.TextPrimary;
            Rectangle textRect = new Rectangle(e.Bounds.X + 6, e.Bounds.Y, Math.Max(0, e.Bounds.Width - 10), e.Bounds.Height);

            TextRenderer.DrawText(e.Graphics, e.SubItem.Text, Font, textRect, fg,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if ((m.Msg == WM_NCPAINT || m.Msg == WM_PAINT) && BorderStyle == BorderStyle.FixedSingle)
            {
                IntPtr hdc = GetWindowDC(Handle);
                if (hdc != IntPtr.Zero)
                {
                    try
                    {
                        using (Graphics g = Graphics.FromHdc(hdc))
                        using (Pen pen = new Pen(_p.Border, 1f))
                            g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
                    }
                    finally { ReleaseDC(Handle, hdc); }
                }
            }
        }
    }

    // -------------------- 自繪深淺色邊框 Panel / PictureBox / ComboBox --------------------

    internal class ThemedBorderPanel : Panel
    {
        public Color BorderColor { get; set; } = Color.FromArgb(208, 213, 221);

        public ThemedBorderPanel()
        {
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true);
            BorderStyle = BorderStyle.None;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen pen = new Pen(BorderColor, 1f))
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }
    }

    internal class ThemedPictureBox : PictureBox
    {
        public Color BorderColor { get; set; } = Color.FromArgb(208, 213, 221);

        public ThemedPictureBox()
        {
            BorderStyle = BorderStyle.None;
            SizeMode = PictureBoxSizeMode.Zoom;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen pen = new Pen(BorderColor, 1f))
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }
    }

    internal class ThemedComboBox : ComboBox
    {
        private const int WM_PAINT = 0x000F;
        private ThemePalette _p = ThemePalette.Light;

        public ThemedComboBox()
        {
            DropDownStyle = ComboBoxStyle.DropDownList;
            DrawMode = DrawMode.OwnerDrawFixed;
            FlatStyle = FlatStyle.Flat;
        }

        public void ApplyPalette(ThemePalette p)
        {
            _p = p;
            BackColor = p.InputBg;
            ForeColor = p.TextPrimary;
            ThemeHelper.ApplyNativeScrollTheme(this, p.IsDark);
            Invalidate();
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Color bg = selected ? _p.SelectionBg : _p.InputBg;
            Color fg = !Enabled ? _p.TextMuted : (selected ? _p.SelectionText : _p.TextPrimary);

            using (SolidBrush br = new SolidBrush(bg))
                e.Graphics.FillRectangle(br, e.Bounds);

            string text = GetItemText(Items[e.Index]);
            Rectangle r = new Rectangle(e.Bounds.X + 4, e.Bounds.Y, Math.Max(0, e.Bounds.Width - 6), e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, text, Font, r, fg,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == WM_PAINT)
            {
                using (Graphics g = Graphics.FromHwnd(Handle))
                using (Pen pen = new Pen(_p.Border, 1f))
                    g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            }
        }
    }
}
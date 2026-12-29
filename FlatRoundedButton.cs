using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CUT
{
    internal static class NativeCursors
    {
        private const int IDC_HAND = 32649;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr LoadCursorW(IntPtr hInstance, IntPtr lpCursorName);

        [DllImport("user32.dll")]
        public static extern IntPtr SetCursor(IntPtr hCursor);

        // 直接載入系統手型游標 (aero_link.cur / 跟隨系統滑鼠主題)
        public static readonly IntPtr HandHandle = LoadCursorW(IntPtr.Zero, new IntPtr(IDC_HAND));

        // 傳給 new Cursor(IntPtr) 時 ownHandle 為 false，不會誤釋放系統共用游標資源
        public static readonly Cursor Hand = (HandHandle != IntPtr.Zero) ? new Cursor(HandHandle) : Cursors.Hand;
    }

    public class FlatRoundedButton : Button
    {
        private const int WM_SETCURSOR = 0x0020;

        private bool _rounded = false;
        private int _cornerRadius = 6;
        private bool _isHovered = false;
        private bool _isPressed = false;

        public Color NormalBackColor { get; set; } = Color.White;
        public Color NormalForeColor { get; set; } = Color.FromArgb(40, 40, 40);
        public Color NormalBorderColor { get; set; } = Color.FromArgb(195, 195, 195);
        public Color HoverBackColor { get; set; } = Color.Empty;
        public Color PressedBackColor { get; set; } = Color.Empty;
        public Color DisabledBackColor { get; set; } = Color.FromArgb(240, 240, 240);
        public Color DisabledForeColor { get; set; } = Color.FromArgb(150, 150, 150);
        public Color DisabledBorderColor { get; set; } = Color.FromArgb(215, 215, 215);

        public bool Rounded
        {
            get { return _rounded; }
            set
            {
                if (_rounded != value)
                {
                    _rounded = value;
                    Invalidate();
                }
            }
        }

        public int CornerRadius
        {
            get { return _cornerRadius; }
            set
            {
                if (_cornerRadius != value)
                {
                    _cornerRadius = Math.Max(0, value);
                    Invalidate();
                }
            }
        }

        public FlatRoundedButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = NativeCursors.Hand;
        }

        protected override void WndProc(ref Message m)
        {
            // 強制使用系統新版手型游標 (aero_link.cur)，取代 WinForms 舊版 Cursors.Hand
            if (m.Msg == WM_SETCURSOR && Enabled && NativeCursors.HandHandle != IntPtr.Zero)
            {
                NativeCursors.SetCursor(NativeCursors.HandHandle);
                m.Result = new IntPtr(1);
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnMouseEnter(EventArgs e) { _isHovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _isHovered = false; _isPressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _isPressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _isPressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { _isHovered = false; _isPressed = false; Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        private Color ResolveParentBackColor()
        {
            Control cur = Parent;
            while (cur != null)
            {
                if (cur.BackColor.A == 255) return cur.BackColor;
                cur = cur.Parent;
            }
            return SystemColors.Control;
        }

        private static Color ShiftColor(Color c, int delta)
        {
            int r = Math.Max(0, Math.Min(255, c.R + delta));
            int g = Math.Max(0, Math.Min(255, c.G + delta));
            int b = Math.Max(0, Math.Min(255, c.B + delta));
            return Color.FromArgb(c.A, r, g, b);
        }

        private static GraphicsPath CreateRoundedRectPath(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = radius * 2f;
            if (d <= 0f)
            {
                path.AddRectangle(rect);
                path.CloseFigure();
                return path;
            }
            if (d > rect.Width) d = rect.Width;
            if (d > rect.Height) d = rect.Height;

            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(ResolveParentBackColor());

            Color fillColor;
            Color borderColor;
            Color foreColor;

            if (!Enabled)
            {
                fillColor = DisabledBackColor;
                borderColor = DisabledBorderColor;
                foreColor = DisabledForeColor;
            }
            else
            {
                foreColor = NormalForeColor;
                borderColor = NormalBorderColor;
                if (_isPressed)
                    fillColor = PressedBackColor.IsEmpty ? ShiftColor(NormalBackColor, -26) : PressedBackColor;
                else if (_isHovered)
                    fillColor = HoverBackColor.IsEmpty ? ShiftColor(NormalBackColor, -12) : HoverBackColor;
                else
                    fillColor = NormalBackColor;
            }

            if (_rounded && _cornerRadius > 0)
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f);
                float maxR = Math.Min(rect.Width, rect.Height) / 2f;
                float r = Math.Min(_cornerRadius, maxR);

                using (GraphicsPath path = CreateRoundedRectPath(rect, r))
                using (SolidBrush br = new SolidBrush(fillColor))
                using (Pen pen = new Pen(borderColor, 1f))
                {
                    g.FillPath(br, path);
                    g.DrawPath(pen, path);
                }
            }
            else
            {
                g.SmoothingMode = SmoothingMode.None;
                Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
                using (SolidBrush br = new SolidBrush(fillColor))
                using (Pen pen = new Pen(borderColor, 1f))
                {
                    g.FillRectangle(br, rect);
                    g.DrawRectangle(pen, rect);
                }
            }

            Rectangle textRect = new Rectangle(4, 0, Math.Max(0, Width - 8), Height);
            if (_isPressed && Enabled) textRect.Offset(0, 1);

            TextFormatFlags flags = TextFormatFlags.HorizontalCenter |
                                    TextFormatFlags.VerticalCenter |
                                    TextFormatFlags.SingleLine |
                                    TextFormatFlags.EndEllipsis |
                                    TextFormatFlags.NoPrefix;
            TextRenderer.DrawText(g, Text, Font, textRect, foreColor, flags);

            if (Focused && ShowFocusCues && Enabled)
            {
                Rectangle focusRect = new Rectangle(3, 3, Math.Max(0, Width - 6), Math.Max(0, Height - 6));
                ControlPaint.DrawFocusRectangle(g, focusRect, foreColor, fillColor);
            }
        }
    }
}
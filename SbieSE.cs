using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace SbieSE {

    public static class Theme {
        public static readonly Color BgMain = Color.FromArgb(20, 22, 27);
        public static readonly Color BgCard = Color.FromArgb(30, 33, 40);
        public static readonly Color BgInput = Color.FromArgb(15, 17, 21);
        public static readonly Color BgHover = Color.FromArgb(45, 51, 63);
        public static readonly Color Border = Color.FromArgb(58, 64, 77);
        public static readonly Color BorderSubtle = Color.FromArgb(46, 51, 61);
        public static readonly Color TextMain = Color.FromArgb(230, 232, 236);
        public static readonly Color TextSub = Color.FromArgb(148, 155, 164);
        public static readonly Color TextDesc = Color.FromArgb(203, 213, 225);
        public static readonly Color AccentBlue = Color.FromArgb(78, 161, 243);
        public static readonly Color AccentBlueText = Color.FromArgb(100, 181, 246);
        public static readonly Color AccentOrange = Color.FromArgb(255, 123, 84);
        public static readonly Color AccentGreen = Color.FromArgb(46, 125, 50);
        public static readonly Color AccentGreenText = Color.FromArgb(129, 199, 132);
        public static readonly Color AccentRed = Color.FromArgb(198, 40, 40);
        public static readonly Color AccentRedText = Color.FromArgb(255, 107, 107);
        public static readonly Color AccentWarn = Color.FromArgb(239, 108, 0);
        public static readonly Color AccentGold = Color.FromArgb(255, 179, 0);
        public static readonly Font FontUi = new Font(SystemFonts.MessageBoxFont.FontFamily, SystemFonts.MessageBoxFont.Size, FontStyle.Regular);
        public static readonly Font FontBold = new Font(SystemFonts.MessageBoxFont.FontFamily, SystemFonts.MessageBoxFont.Size, FontStyle.Bold);
        public static readonly Font FontTitle = new Font(SystemFonts.MessageBoxFont.FontFamily, SystemFonts.MessageBoxFont.Size + 1f, FontStyle.Bold);
        public static readonly Font FontMono = new Font("Consolas", SystemFonts.MessageBoxFont.Size, FontStyle.Regular);
        public static readonly Font FontSmall = new Font(SystemFonts.MessageBoxFont.FontFamily, Math.Max(8f, SystemFonts.MessageBoxFont.Size - 1f), FontStyle.Regular);
        public const int CtrlH = 26;
        public const int Gap = 3;
        private class DarkTipForm : Form {
            private string tipText = "";
            [DllImport("user32.dll")]
            private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
            [DllImport("user32.dll")]
            private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

            protected override bool ShowWithoutActivation { get { return true; } }
            protected override CreateParams CreateParams {
                get {
                    var cp = base.CreateParams;
                    cp.ExStyle |= 0x08000000 | 0x00000080 | 0x00000008 | 0x00000020;
                    return cp;
                }
            }
            public DarkTipForm() {
                FormBorderStyle = FormBorderStyle.None;
                StartPosition = FormStartPosition.Manual;
                ShowInTaskbar = false;
                DoubleBuffered = true;
                BackColor = Theme.BgCard;
            }
            public void ShowTip(string text, Point screenPt) {
                tipText = text ?? "";
                if (string.IsNullOrEmpty(tipText)) { ShowWindow(Handle, 0); return; }
                Size sz = TextRenderer.MeasureText(tipText, Theme.FontSmall);
                int w = sz.Width + 14, h = sz.Height + 10;
                Rectangle wa = Screen.GetWorkingArea(screenPt);
                int x = Math.Min(wa.Right - w - 4, Math.Max(wa.Left + 4, screenPt.X + 12));
                int y = screenPt.Y + 20;
                if (y + h > wa.Bottom - 4) y = screenPt.Y - h - 6;
                SetWindowPos(Handle, (IntPtr)(-1), x, y, w, h, 0x0010 | 0x0040);
                Invalidate();
            }
            protected override void OnPaint(PaintEventArgs e) {
                e.Graphics.Clear(Theme.BgCard);
                using (var p = new Pen(Theme.AccentBlue, 1))
                    e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
                TextRenderer.DrawText(e.Graphics, tipText, Theme.FontSmall, ClientRectangle, Theme.TextMain, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }
        private static DarkTipForm darkTip;
        private static System.Windows.Forms.Timer tipTimer;
        private static Control tipTarget;
        private static readonly Dictionary<Control, string> TipTexts = new Dictionary<Control, string>();
        [DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, int wMsg, bool wParam, int lParam);

        public static void SetRedraw(Control c, bool enable) {
            if (c != null && c.IsHandleCreated) SendMessage(c.Handle, 0x000B, enable, 0);
        }

        public static void CenterTextBox(TextBox tb, int h = CtrlH, Action onClear = null) {
            if (tb == null || tb.Multiline) return;
            tb.AutoSize = true;
            if (tb.BorderStyle == BorderStyle.FixedSingle) {
                var host = new Panel {
                    Left = tb.Left, Top = tb.Top, Width = tb.Width, Height = h,
                    BackColor = tb.BackColor, Anchor = tb.Anchor, Margin = tb.Margin, Visible = tb.Visible
                };
                host.Paint += (s, e) => {
                    using (var p = new Pen(Theme.Border, 1))
                        e.Graphics.DrawRectangle(p, 0, 0, host.Width - 1, host.Height - 1);
                };
                tb.BorderStyle = BorderStyle.None;
                FlatBtn btnClr = null;
                if (onClear != null) {
                    btnClr = new FlatBtn {
                        Width = h - 4, Height = h - 4, Top = 2, BackColor = tb.BackColor,
                        Cursor = Cursors.Hand, Visible = !string.IsNullOrEmpty(tb.Text)
                    };
                    btnClr.FlatAppearance.BorderSize = 0;
                    btnClr.SetIcon("close", TextSub, 14);
                    btnClr.Click += (s, e) => { tb.Text = ""; onClear(); tb.Focus(); };
                    host.Controls.Add(btnClr);
                }
                Action alignInner = () => {
                    int rightPad = (btnClr != null && btnClr.Visible) ? (btnClr.Width + 4) : 6;
                    tb.Left = 6;
                    tb.Width = Math.Max(10, host.Width - 6 - rightPad);
                    tb.Top = Math.Max(1, (h - tb.PreferredHeight - 1) / 2);
                    if (btnClr != null) btnClr.Left = host.Width - btnClr.Width - 2;
                };
                if (btnClr != null) {
                    tb.TextChanged += (s, e) => {
                        bool vis = !string.IsNullOrEmpty(tb.Text);
                        if (btnClr.Visible != vis) { btnClr.Visible = vis; alignInner(); }
                    };
                }
                alignInner();
                tb.ParentChanged += (s, e) => { if (tb.Parent == host) alignInner(); };
                host.Resize += (s, e) => alignInner();
                host.Click += (s, e) => tb.Focus();
                bool isAttaching = false;
                Action attachToParent = () => {
                    if (isAttaching) return;
                    var p = tb.Parent;
                    if (p == null || p == host) return;
                    isAttaching = true;
                    try {
                        host.Left = tb.Left; host.Top = tb.Top; host.Width = tb.Width;
                        host.Anchor = tb.Anchor; host.Visible = tb.Visible;
                        int idx = p.Controls.GetChildIndex(tb);
                        p.Controls.Remove(tb);
                        host.Controls.Add(tb);
                        p.Controls.Add(host);
                        p.Controls.SetChildIndex(host, idx);
                    } finally {
                        isAttaching = false;
                    }
                };
                if (tb.Parent != null) attachToParent();
                else tb.ParentChanged += (s, e) => attachToParent();
            } else {
                tb.AutoSize = false;
                tb.Height = h;
            }
        }

        public static void FixHeight(Control c, int h = CtrlH) {
            if (c is TextBox) { CenterTextBox((TextBox)c, h); }
            else if (c is ComboBox) {
                var cb = (ComboBox)c;
                cb.IntegralHeight = false;
                cb.FlatStyle = FlatStyle.Flat;
                cb.ItemHeight = h - 6;
                cb.Height = h;
                if (cb.DrawMode == DrawMode.OwnerDrawFixed) return;
                cb.DrawMode = DrawMode.OwnerDrawFixed;
                new DarkComboPainter(cb);
                cb.DrawItem += (s, e) => {
                    if (e.Index < 0) return;
                    bool sel = (e.State & DrawItemState.Selected) != 0;
                    using (var br = new SolidBrush(sel ? Theme.BgHover : cb.BackColor)) e.Graphics.FillRectangle(br, e.Bounds);
                    TextRenderer.DrawText(e.Graphics, cb.Items.Cast<object>().ElementAt(e.Index).ToString(), cb.Font, e.Bounds, sel ? Color.White : cb.ForeColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                };
            } else c.Height = h;
        }
        private static readonly Dictionary<int, SolidBrush> BrushCache = new Dictionary<int, SolidBrush>();
        private static readonly Dictionary<int, Pen> PenCache = new Dictionary<int, Pen>();
        public static SolidBrush GetBrush(Color c) {
            SolidBrush b;
            int k = c.ToArgb();
            if (!BrushCache.TryGetValue(k, out b)) { b = new SolidBrush(c); BrushCache[k] = b; }
            return b;
        }
        public static Pen GetPen(Color c) {
            Pen p;
            int k = c.ToArgb();
            if (!PenCache.TryGetValue(k, out p)) { p = new Pen(c, 1f); PenCache[k] = p; }
            return p;
        }
        public static void ClearControls(Control parent) {
            if (parent == null) return;
            parent.SuspendLayout();
            while (parent.Controls.Count > 0) {
                var c = parent.Controls[0];
                parent.Controls.RemoveAt(0);
                c.Dispose();
            }
            parent.ResumeLayout(false);
        }
        public static List<int> PickListDialog(string title, IEnumerable<string> items, string okText, bool multi = true, int w = 380, int h = 340) {
            using (var dlg = Dialog(title, w, h)) {
                var btnOk = Btn(okText, AccentGreen, 140);
                btnOk.Dock = DockStyle.Bottom; btnOk.Height = 32;
                var res = new List<int>();
                if (multi) {
                    var clb = new CheckedListBox { Dock = DockStyle.Fill, BackColor = BgInput, ForeColor = TextMain, BorderStyle = BorderStyle.None, CheckOnClick = true, Font = FontMono };
                    foreach (var it in items) clb.Items.Add(it, false);
                    btnOk.Click += (s, e) => { res.AddRange(clb.CheckedIndices.Cast<int>()); dlg.DialogResult = DialogResult.OK; };
                    dlg.Controls.Add(clb);
                } else {
                    var lb = new ListBox { Dock = DockStyle.Fill, BackColor = BgInput, ForeColor = TextMain, BorderStyle = BorderStyle.None, Font = FontMono };
                    foreach (var it in items) lb.Items.Add(it);
                    btnOk.Click += (s, e) => { if (lb.SelectedIndex >= 0) { res.Add(lb.SelectedIndex); dlg.DialogResult = DialogResult.OK; } };
                    dlg.Controls.Add(lb);
                }
                dlg.Controls.Add(btnOk);
                return dlg.ShowDialog() == DialogResult.OK ? res : null;
            }
        }        private static TextureBrush bgBrush;
        public static TextureBrush GetBgBrush() {
            if (bgBrush != null) return bgBrush;
            const string b64 = "iVBORw0KGgoAAAANSUhEUgAAAK0AAACqCAYAAADfqs/7AAAABGdBTUEAALGPC/xhBQAAABh0RVh0U29mdHdhcmUAUGFpbnQuTkVUIHYzLjA4ZXKc4QAAB/5JREFUeF7t3WGOIkcMhuHNFeb+55hEymkWVvk1mgNkIzbDEjbA0G27265yld9ISNHS00DV0x9udwG/nU6nH1/4z3UE3t/fV/f38vLi+njldnZGy81nDN7e3n5ob4z59jH/wuBtH7zr2GmhPtuO8bePP2h3vNPswXr7t8C1wQXtBrReWIFrw3o9uEFrRGsFezr99XHOcLlJf0vi6hCDVolWAvd4/y1WC9zzfsC7jhe0AlovrI+Ipf0CdxkuaBfQSqge7/96fP1VBiyl7O2/H49/UC4o3+UeD2DQPgycFasG6No2mscjde9TF7Q3aDWArtscj3+aknUN7revv5O6htQF7cdgWbDuTdY9qUviXhK3NFoL1stZ/f/tq6j/l54TcIuilWBo21e94FZvi5VK2uxY6edyceGuSW8BG5WgW/YrPe+K5cL0SStNeu9SQANZeg3V4E6LVpro+8Uq8SdYGpzSNtJrqoJ3OrTSxI6QrLTFiqw9mB2r5SRt9sSdImkrgWWZ4+B9WgvW48elUqlmHPF+aQxmTN0hk1aaqNHrVuvBI43HbHCHQitNTjWsVevcIdCCVdeSOx5rrBZLjRasOqzVPhWRFi1gt4Gt0F1Ihxas+7Depu7hsP6RnlFP0NKgBasfVssJ2ojLHLujBWsM1pnr3G5owdoGqyV1RykXuqAFbHuwWrwjwG2K1oJ11suu1qtdUdtLc5EZbxO00gBVvpIVhVKzX2lessINRSsNClj7lgln2NIcZYQbglYaCLD2x2rpLmSD647WAlbzFsY27YBLc5cFrxta6QWTru3w7TnQpXnMAHc3WulFgnUMrLfQpdViveFuRgvW8TBaE3htjnvCNaMF6/xYtRcieq1bMKG1gLUe1Wyf92CQ5r116qrQSk+aujUvOK8wkAy0hLuKVnqit/dz2XV+uFkuRjxFa8F6qWtqTBivM8dPS92hBSsHn/bAlKxElgu/0EpP4vZ+7Qtju7kPgoPwCz1RcE1oQTg3wi3zezy8Nl90o0a75QXxN3WQS+/UnqmrrmkBWAfg1rluBVeNli4BaLWYoy//fmp5rT8gE6eduOrbRaauCS1py0FrORij4JovLlieNNuCPAIuaLmaF35F03t97uLaA2pbUtL7ndIrdUFL0oYnrff63M2rvLyPQvZXK9n3tMVAS9I2TVqP1BUXgVPb1krA1u94W+pc0JK03ZL2eoBYuwsi2vNCB9KWtG2RwNo6F7Qkbfektda5KrSkLUnbImnPj3E4rP+s1NkiaEnaeZOWtCVto9NW6iRcvxxEnbSgBW0kWi1YU3lw/bgEnQTweuO1gAUt9Wz3etYKdhNaygSS1itpt4AFLUnbLWm3gt2MlrQlbfek7R6woCVpmyftXrC70JK2pK01bT3AgpakbZa0XmB3oyVtSVtN2nqCBS1JG5603mBd0JK2pO1S2kaABS1JG5a0UWDd0JK2pK1lIfd1tdbWr/80rfJaexAW0gD3DDcyYa/+3NCStqBtAda1PABtbbStwLqjBW5NuC3BNkfL99vOh7o12BC0pO18MFv3YaWuguuJmOYjOaTtHKh7JGxI9+D2CKEFNgfOZynbE2xYeSCVCKTtuKB7gw1FK8HVrA5im1y4M4Dtipa0zQVSCogsYMPRkrZjwczWJVjqIoR0D7QnZKRtftSZEja8e6CFK70tcX8/2BnBNikPpBKBtO2Hci0QsoJthlaCS5rmgpsZbBq0pG0etNnBNkVL2uaBOUqXoFv3QHtCRtr2RT1CwjbtHmjhUtv2gTsS2OblgVQikLbt0Y4GtgtaCS5p2w7uiGBToiVt26AdFWw3tKRtG5ijdwlSdA+0J2SkbRzqkRO2W/dAC5fa1h/uDGC7lgdSiUDa+qKdBWx3tBJc0tYH7kxg06MlbfejnQ1sCrSk7X6Ys3YJ0nUPtCdkpO021DMmbIrugRYuta0N7sxg05QHUolA2urRzg42FVoJLmkrw60Adii0pO062ipg06ElbeU0zfjdWktn+VH/Hv69B9YnLiUGZcI9bGm8Lu9Qp6lu6dCStvq0rQg2ZXkgoaW2vaCuCjYtWglu9RKhMthh0VZO2+pgU6MlbT/XtoC9nFCmPBHj8i5g1zoeoB3gR51J2PuWXXq01csEwH7uMYM2cdIC9vlFkSHQVkxbwC5fxQNtwqQF7Ppl52HQVklbwMrrJECbKGkBK4Mdok/72K9bm9iRL+8CVgd2SLRrZcKoaAGrBzsd2hHXJADWBnZYtLOkLWDtYKdEO0raAnYb2KHRjtwCA+x2sKDt0O4C7D6ww6MdrbYF7H6wU6M9fnv9+VmqLDfA+oCdAu0IaQtYP7DToM0MF7C+YEEbXD4A1h/sVGizpS1gY8CCNihpARsHdjq0GdIWsLFgQeuctICNBzsl2l5pC9g2YKdFuwQ36kIDYNuBLYc2YgUYYNuCnRpti7QFbHuwJdF6pS1g+4CdHm1U2gK2H9iyaPekLWD7gi2B1jNtAdsfbGm01rQFbA6wZdDuTVvA5gFbHq0mbQGbCyxof/4w3PJHcgCbD2wptNY1CYDNCRa0H0n7rEQAbF6w5dBq0hawucGC9r+k1UC9bnMeNG59x2CoL1X2wmJBerut1+Ozn33oQatMW6Dtg+Y5fiXRrtW2z1LYc8DZ1378oBWSFmT7kXmPYVm0mrT1Hmz253MAgHYhaQHmAyxiHEujXV5Ik3fCniH4+/s/pdpw5dFGJAH7jD3o/wWUD/g9/xyG8gAAAABJRU5ErkJggg==";
            try { bgBrush = new TextureBrush(Image.FromStream(new MemoryStream(Convert.FromBase64String(b64))), System.Drawing.Drawing2D.WrapMode.Tile); }
            catch { bgBrush = new TextureBrush(new Bitmap(1, 1)); }
            return bgBrush;
        }
        public static void SetTip(Control c, string text) {
            if (c == null) return;
            if (tipTimer == null) {
                tipTimer = new System.Windows.Forms.Timer { Interval = 320 };
                tipTimer.Tick += (s, e) => {
                    tipTimer.Stop();
                    string txt;
                    if (tipTarget != null && !tipTarget.IsDisposed && tipTarget.Visible && TipTexts.TryGetValue(tipTarget, out txt) && !string.IsNullOrEmpty(txt)) {
                        if (darkTip == null || darkTip.IsDisposed) darkTip = new DarkTipForm();
                        darkTip.ShowTip(txt, Cursor.Position);
                    }
                };
            }
            bool isNew = !TipTexts.ContainsKey(c);
            TipTexts[c] = text ?? "";
            if (c is TextBox && c.Parent is Panel && c.Parent.Height == CtrlH) {
                SetTip(c.Parent, text);
            }
            if (isNew) {
                c.MouseEnter += (s, e) => {
                    tipTarget = c;
                    tipTimer.Stop();
                    tipTimer.Start();
                };
                c.MouseLeave += (s, e) => {
                    if (tipTarget == c) {
                        tipTarget = null;
                        tipTimer.Stop();
                        if (darkTip != null) darkTip.ShowTip("", Point.Empty);
                    }
                };
                c.MouseDown += (s, e) => {
                    tipTimer.Stop();
                    if (darkTip != null) darkTip.ShowTip("", Point.Empty);
                };
                c.Disposed += (s, e) => {
                    TipTexts.Remove(c);
                    if (tipTarget == c) {
                        tipTarget = null;
                        tipTimer.Stop();
                        if (darkTip != null) darkTip.ShowTip("", Point.Empty);
                    }
                };
            }
        }
        private static string lastDynTip = "";
        public static void UpdateDynamicTip(Control c, string text) {
            string t = text ?? "";
            if (t == lastDynTip && tipTarget == c) return;
            lastDynTip = t;
            SetTip(c, t);
            if (string.IsNullOrEmpty(t)) {
                if (tipTimer != null) tipTimer.Stop();
                if (darkTip != null) darkTip.ShowTip("", Point.Empty);
            } else {
                tipTarget = c;
                if (tipTimer != null) { tipTimer.Stop(); tipTimer.Start(); }
            }
        }
        private class DarkComboPainter : NativeWindow {
            [StructLayout(LayoutKind.Sequential)]
            private struct PAINTSTRUCT {
                public IntPtr hdc;
                public bool fErase;
                public int rcPaintLeft, rcPaintTop, rcPaintRight, rcPaintBottom;
                public bool fRestore, fIncUpdate;
                [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
                public byte[] rgbReserved;
            }
            [StructLayout(LayoutKind.Sequential)]
            private struct RECT { public int Left, Top, Right, Bottom; }
            [StructLayout(LayoutKind.Sequential)]
            private struct COMBOBOXINFO {
                public int cbSize;
                public RECT rcItem;
                public RECT rcButton;
                public int stateButton;
                public IntPtr hwndCombo;
                public IntPtr hwndItem;
                public IntPtr hwndList;
            }
            [DllImport("user32.dll")]
            private static extern bool GetComboBoxInfo(IntPtr hwndCombo, ref COMBOBOXINFO pcbi);
            [DllImport("user32.dll")]
            private static extern IntPtr BeginPaint(IntPtr hWnd, out PAINTSTRUCT lpPaint);
            [DllImport("user32.dll")]
            private static extern bool EndPaint(IntPtr hWnd, ref PAINTSTRUCT lpPaint);

            private readonly ComboBox cb;
            private bool isHover = false;

            public DarkComboPainter(ComboBox box) {
                cb = box;
                cb.MouseEnter += (s, e) => { isHover = true; cb.Invalidate(); };
                cb.MouseLeave += (s, e) => { isHover = false; cb.Invalidate(); };
                cb.DropDown += (s, e) => ApplyDarkListScroll();
                if (cb.IsHandleCreated) OnHandleCreated();
                cb.HandleCreated += (s, e) => OnHandleCreated();
                cb.HandleDestroyed += (s, e) => ReleaseHandle();
            }
            private void ApplyDarkListScroll() {
                if (!cb.IsHandleCreated) return;
                try {
                    var info = new COMBOBOXINFO { cbSize = Marshal.SizeOf(typeof(COMBOBOXINFO)) };
                    if (GetComboBoxInfo(cb.Handle, ref info) && info.hwndList != IntPtr.Zero)
                        WinApi.SetWindowTheme(info.hwndList, "DarkMode_Explorer", null);
                } catch { }
            }
            private void OnHandleCreated() {
                if (Handle == IntPtr.Zero) AssignHandle(cb.Handle);
                try { WinApi.SetWindowTheme(cb.Handle, "DarkMode_CFD", null); } catch { }
                ApplyDarkListScroll();
            }
            protected override void WndProc(ref Message m) {
                if (m.Msg == 0x0014) {
                    m.Result = (IntPtr)1;
                    return;
                }
                if (m.Msg == 0x000F && cb.Width > 2 && cb.Height > 2) {
                    PAINTSTRUCT ps;
                    IntPtr hdc = BeginPaint(cb.Handle, out ps);
                    try {
                        using (var bmp = new Bitmap(cb.Width, cb.Height)) {
                            using (var g = Graphics.FromImage(bmp)) {
                                g.Clear(cb.BackColor);
                                IntPtr memHdc = g.GetHdc();
                                try {
                                    var pm = Message.Create(cb.Handle, 0x0318, memHdc, (IntPtr)4);
                                    base.WndProc(ref pm);
                                } finally {
                                    g.ReleaseHdc(memHdc);
                                }
                                int btnW = 18;
                                Rectangle rBtn = new Rectangle(cb.Width - btnW - 1, 1, btnW, cb.Height - 2);
                                Color btnBg = (isHover || cb.DroppedDown) ? ControlPaint.Light(BgHover, 0.12f) : BgHover;
                                Color brdCol = (isHover || cb.DroppedDown || cb.Focused) ? AccentBlue : Border;
                                g.FillRectangle(GetBrush(btnBg), rBtn);
                                g.DrawLine(GetPen(Border), rBtn.Left, 1, rBtn.Left, cb.Height - 2);
                                int cx = rBtn.Left + rBtn.Width / 2;
                                int cy = cb.Height / 2;
                                Point[] arrow = { new Point(cx - 3, cy - 1), new Point(cx + 4, cy - 1), new Point(cx, cy + 3) };
                                g.FillPolygon(GetBrush(TextMain), arrow);
                                g.DrawRectangle(GetPen(brdCol), 0, 0, cb.Width - 1, cb.Height - 1);
                            }
                            using (var screenG = Graphics.FromHdc(hdc)) {
                                screenG.DrawImageUnscaled(bmp, 0, 0);
                            }
                        }
                    } finally {
                        EndPaint(cb.Handle, ref ps);
                    }
                    return;
                }
                base.WndProc(ref m);
            }
        }
        public static string At(string[] arr, int idx) { return (arr != null && idx >= 0 && idx < arr.Length) ? arr[idx] : ""; }
        public static FlatBtn Btn(string txt, Color bg, int w, string ico = "", Padding? margin = null) {
            var b = new FlatBtn { Text = txt, Width = w, Height = CtrlH, BackColor = bg, ForeColor = Color.White, Font = FontSmall, Margin = margin ?? new Padding(0, 0, Gap, 0) };
            if (!string.IsNullOrEmpty(ico)) { b.SetIcon(ico, Color.White, 18); b.TextImageRelation = string.IsNullOrEmpty(txt) ? TextImageRelation.Overlay : TextImageRelation.ImageBeforeText; }
            return b;
        }
        public static TextBox Tb(int x, int y, int w, string text = "", string cue = "") {
            var tb = new TextBox { Left = x, Top = y, Width = w, Text = text, BackColor = BgInput, ForeColor = TextMain, Font = FontMono, BorderStyle = BorderStyle.FixedSingle };
            FixHeight(tb);
            if (!string.IsNullOrEmpty(cue)) WinApi.SetCue(tb, cue);
            return tb;
        }
        public static ComboBox Combo(int w, Font font = null, Color? back = null, Color? fore = null) {
            var cb = new ComboBox { Width = w, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = back ?? BgCard, ForeColor = fore ?? TextMain, Font = font ?? FontUi, FlatStyle = FlatStyle.Flat };
            FixHeight(cb);
            return cb;
        }
        public static Panel Card(int w, int h = 34, Color? bg = null) {
            return new Panel { Width = w, Height = h, BackColor = bg ?? BgCard, Padding = new Padding(6, 4, 6, 4), Margin = new Padding(0, 0, 0, Gap) };
        }
        public static Rectangle DrawCardBg(Graphics g, Rectangle bounds, Color? bg = null, Color? stripe = null) {
            g.FillRectangle(GetBgBrush(), bounds);
            var r = new Rectangle(bounds.X + 3, bounds.Y, bounds.Width - 6, bounds.Height - Gap);
            g.FillRectangle(GetBrush(bg ?? BgCard), r);
            if (stripe.HasValue) g.FillRectangle(GetBrush(stripe.Value), r.X, r.Y, 3, r.Height);
            return r;
        }
        public static void DrawIconBtn(Graphics g, Rectangle bounds, Rectangle rBtn, string ico, Color bg, Color fg, Color? border, string tip, Action onClick, List<HitZone> hits) {
            g.FillRectangle(GetBrush(bg), rBtn);
            g.DrawRectangle(GetPen(border ?? Border), rBtn);
            g.DrawImageUnscaled(VectorIcons.Get(ico, fg, 18), rBtn.X + (rBtn.Width - 18) / 2, rBtn.Y + (rBtn.Height - 18) / 2);
            if (hits != null && (!string.IsNullOrEmpty(tip) || onClick != null))
                hits.Add(new HitZone { Rect = new Rectangle(rBtn.X - bounds.X, rBtn.Y - bounds.Y, rBtn.Width, rBtn.Height), Tip = tip, OnClick = onClick });
        }        public static Form Dialog(string title, int w, int h) {
            return new Form {
                Text = title, Width = w, Height = h, BackColor = BgCard, ForeColor = TextMain,
                StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false
            };
        }
        public static void SafeInvoke(Control c, Action act) {
            if (c != null && !c.IsDisposed && c.IsHandleCreated) try { c.BeginInvoke(act); } catch { }
        }
    }
    public class SmoothFlowPanel : Panel {
        public SmoothFlowPanel() {
            DoubleBuffered = true;
            AutoScroll = true;
            BackColor = Theme.BgMain;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }
        public int ClientWidth { get { return Math.Max(100, ClientSize.Width); } }
        public void SyncScrollBar() {
            int cw = Math.Max(100, ClientWidth - Padding.Horizontal);
            int y = Padding.Top;
            foreach (Control c in Controls) {
                y += c.Margin.Top;
                c.Left = Padding.Left;
                c.Top = y;
                if (c is Panel) c.Width = cw;
                y += c.Height + c.Margin.Bottom;
            }
        }
        protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.FillRectangle(Theme.GetBgBrush(), ClientRectangle); }
        protected override void OnResize(EventArgs e) { base.OnResize(e); SyncScrollBar(); }
    }    public class HitZone {
        public Rectangle Rect;
        public string Tip;
        public Action OnClick;
    }

    public class SmoothCardList : Control {
        public VScrollBar VScroll;
        public Func<int> GetCount;
        public Func<int, int, int> MeasureItemHeight;
        public Action<Graphics, int, Rectangle, List<HitZone>> DrawItemEx;
        public Action<Graphics, int, Rectangle> DrawItemAt;
        public Action<int, Point> OnItemMove;
        public Action<int, Point> OnItemClick;
private readonly Dictionary<int, List<HitZone>> itemHits = new Dictionary<int, List<HitZone>>();
private List<int> offsets = new List<int>();
private int totalHeight = 0;
private int lastW = -1;
public TextBox EditBox;
private Action<string> onEditChange;
private Action<string> onEditEnd;
protected override void OnPaintBackground(PaintEventArgs e) { }
public SmoothCardList() {
SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque, true);
DoubleBuffered = true;
VScroll = new VScrollBar { Dock = DockStyle.Right, Visible = false };
WinApi.ApplyDarkScroll(VScroll);
VScroll.Scroll += (s, e) => { EndEdit(); Invalidate(); };
VScroll.ValueChanged += (s, e) => { EndEdit(); Invalidate(); };
EditBox = new TextBox { Visible = false, BackColor = Theme.BgInput, BorderStyle = BorderStyle.FixedSingle };
EditBox.TextChanged += (s, e) => { if (EditBox.Visible && onEditChange != null) { onEditChange(EditBox.Text); Invalidate(); } };
EditBox.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; EndEdit(); } };
EditBox.Leave += (s, e) => EndEdit();
Controls.Add(EditBox);
Controls.Add(VScroll);
}
public void BeginEdit(Rectangle rect, string text, Color fg, Font font, Action<string> onChange, Action<string> onCommit = null, Action onFocus = null) {
EndEdit();
onEditChange = onChange;
onEditEnd = onCommit;
EditBox.Bounds = rect;
EditBox.ForeColor = fg;
EditBox.Font = font ?? Theme.FontMono;
EditBox.Text = text ?? "";
EditBox.Visible = true;
EditBox.BringToFront();
if (onFocus != null) onFocus();
EditBox.Focus();
EditBox.SelectAll();
}
public void EndEdit() {
if (EditBox == null || !EditBox.Visible) return;
var cb = onEditEnd;
string val = EditBox.Text;
EditBox.Visible = false;
onEditChange = null;
onEditEnd = null;
if (cb != null) cb(val);
}
        public int ScrollY {
            get { return VScroll.Visible ? VScroll.Value : 0; }
            set {
                if (!VScroll.Visible) return;
                int max = Math.Max(0, totalHeight - ClientSize.Height);
                int v = Math.Max(0, Math.Min(max, value));
                if (VScroll.Value != v) { VScroll.Value = v; Invalidate(); }
            }
        }

        public int TopIndex {
            get {
                if (offsets.Count == 0) return 0;
                int y = ScrollY;
                for (int i = 0; i < offsets.Count; i++) if (offsets[i] + GetItemH(i) > y) return i;
                return offsets.Count - 1;
            }
            set {
                if (offsets.Count == 0) return;
                int idx = Math.Max(0, Math.Min(offsets.Count - 1, value));
                ScrollY = offsets[idx];
            }
        }

        private int GetItemH(int idx) {
            return (idx + 1 < offsets.Count) ? (offsets[idx + 1] - offsets[idx]) : (totalHeight - offsets[idx]);
        }

        public void RebuildLayout(bool keepScroll = false) {
            int oldY = ScrollY;
            offsets.Clear();
            itemHits.Clear();
            totalHeight = 0;            int cnt = GetCount != null ? GetCount() : 0;
            int w = Math.Max(480, ClientSize.Width - (VScroll.Visible ? VScroll.Width : 0));
            lastW = ClientSize.Width;
            for (int i = 0; i < cnt; i++) {
                offsets.Add(totalHeight);
                totalHeight += MeasureItemHeight != null ? MeasureItemHeight(i, w) : 80;
            }
            UpdateScrollBar(keepScroll ? oldY : 0);
            Invalidate();
        }

        private void UpdateScrollBar(int targetY) {
            int viewH = Math.Max(1, ClientSize.Height);
            bool need = totalHeight > viewH;
            VScroll.Visible = need;
            if (need) {
                VScroll.Minimum = 0;
                VScroll.LargeChange = viewH;
                VScroll.SmallChange = 40;
                VScroll.Maximum = totalHeight - 1;
                int maxVal = Math.Max(0, totalHeight - viewH);
                VScroll.Value = Math.Max(0, Math.Min(maxVal, targetY));
            } else {
                VScroll.Value = 0;
            }
        }

        protected override void OnResize(EventArgs e) {
            base.OnResize(e);
            if (!Visible || ClientSize.Width < 100) return;
            if (Math.Abs(ClientSize.Width - lastW) > 4) RebuildLayout(true);
            else UpdateScrollBar(ScrollY);
        }
        protected override void OnMouseWheel(MouseEventArgs e) {
            if (VScroll.Visible) {
                int step = SystemInformation.MouseWheelScrollLines * 22;
                ScrollY -= Math.Sign(e.Delta) * step;
            }
            base.OnMouseWheel(e);
        }

        private int IndexAtY(int y) {
            if (offsets.Count == 0 || y < 0 || y >= totalHeight) return -1;
            int lo = 0, hi = offsets.Count - 1;
            while (lo <= hi) {
                int mid = (lo + hi) >> 1;
                int top = offsets[mid];
                int bot = top + GetItemH(mid);
                if (y < top) hi = mid - 1;
                else if (y >= bot) lo = mid + 1;
                else return mid;
            }
            return -1;
        }

        protected override void OnMouseLeave(EventArgs e) {
            base.OnMouseLeave(e);
            Theme.UpdateDynamicTip(this, "");
        }

        protected override void OnMouseMove(MouseEventArgs e) {
            base.OnMouseMove(e);
            int absY = e.Y + ScrollY;
            int idx = IndexAtY(absY);
            if (idx >= 0) {
                var rel = new Point(e.X, absY - offsets[idx]);
                List<HitZone> hz;
                if (itemHits.TryGetValue(idx, out hz)) {
                    var hit = hz.FirstOrDefault(h => h.Rect.Contains(rel));
                    Cursor = (hit != null && hit.OnClick != null) ? Cursors.Hand : Cursors.Default;
                    Theme.UpdateDynamicTip(this, hit != null ? hit.Tip : "");
                    return;
                }
                if (OnItemMove != null) { OnItemMove(idx, rel); return; }
            }
            Cursor = Cursors.Default;
            Theme.UpdateDynamicTip(this, "");
        }

        protected override void OnMouseClick(MouseEventArgs e) {
            base.OnMouseClick(e);
            Focus();
            int absY = e.Y + ScrollY;
            int idx = IndexAtY(absY);
            if (idx >= 0) {
                var rel = new Point(e.X, absY - offsets[idx]);
                List<HitZone> hz;
                if (itemHits.TryGetValue(idx, out hz)) {
                    var hit = hz.FirstOrDefault(h => h.Rect.Contains(rel));
                    if (hit != null && hit.OnClick != null) hit.OnClick();
                    return;
                }
                if (OnItemClick != null) OnItemClick(idx, rel);
            }
        }

        protected override void OnPaint(PaintEventArgs e) {
            var g = e.Graphics;
            g.FillRectangle(Theme.GetBgBrush(), ClientRectangle);
            if (offsets.Count == 0 || (DrawItemAt == null && DrawItemEx == null)) return;
            int sy = ScrollY;
            int viewBot = sy + ClientSize.Height;
            int w = ClientSize.Width - (VScroll.Visible ? VScroll.Width : 0);
            int start = Math.Max(0, IndexAtY(sy));
            for (int i = start; i < offsets.Count; i++) {
                int top = offsets[i];
                if (top > viewBot) break;
                int h = GetItemH(i);
                var rect = new Rectangle(0, top - sy, w, h);
                if (DrawItemEx != null) {
                    List<HitZone> hz;
                    if (!itemHits.TryGetValue(i, out hz)) { hz = new List<HitZone>(); itemHits[i] = hz; }
                    hz.Clear();
                    DrawItemEx(g, i, rect, hz);
                } else {
                    DrawItemAt(g, i, rect);
                }
            }
        }}
public static class VectorIcons {
        private static readonly Dictionary<string, string> Paths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
            { "folder", "M20 6h-8l-2-2H4c-1.1 0-2 .9-2 2v12c0 1.1.9 2 2 2h16c1.1 0 2-.9 2-2V8c0-1.1-.9-2-2-2zm0 12H4V8h16v10z" },
            { "save", "M17 3H5c-1.11 0-2 .9-2 2v14c0 1.1.89 2 2 2h14c1.1 0 2-.9 2-2V7l-4-4zm-5 16c-1.66 0-3-1.34-3-3s1.34-3 3-3 3 1.34 3 3-1.34 3-3 3zm3-10H5V5h10v4z" },
            { "saveAs", "M17 3H5c-1.1 0-2 .9-2 2v14c0 1.1.9 2 2 2h14c1.1 0 2-.9 2-2V7l-4-4zm-5 16l-4-4h2.5v-3h3v3H16l-4 4zm3-10H5V5h10v4z" },
            { "history", "M13 3c-4.97 0-9 4.03-9 9H1l3.89 3.89.07.14L9 12H6c0-3.87 3.13-7 7-7s7 3.13 7 7-3.13 7-7 7c-1.93 0-3.68-.79-4.94-2.06l-1.42 1.42C8.27 19.99 10.51 21 13 21c4.97 0 9-4.03 9-9s-4.03-9-9-9zm-1 5v5l4.28 2.54.72-1.21-3.5-2.08V8H12z" },
            { "selAll", "M18 7l-1.41-1.41-6.34 6.34 1.41 1.41L18 7zm4.24-1.41L11.66 16.17 7.48 12l-1.41 1.41L11.66 19l12-12-1.42-1.41zM.41 13.41L6 19l1.41-1.41L1.83 12 .41 13.41z" },
            { "deselAll", "M19 3H5c-1.1 0-2 .9-2 2v14c0 1.1.9 2 2 2h14c1.1 0 2-.9 2-2V5c0-1.1-.9-2-2-2zm0 16H5V5h14v14z" },
            { "sendTo", "M2.01 21L23 12 2.01 3 2 10l15 2-15 2z" },
            { "simple", "M3 13h2v-2H3v2zm0 4h2v-2H3v2zm0-8h2V7H3v2zm4 4h14v-2H7v2zm0 4h14v-2H7v2zM7 7v2h14V7H7z" },
            { "pro", "M9.4 16.6L4.8 12l4.6-4.6L8 6l-6 6 6 6 1.4-1.4zm5.2 0l4.6-4.6-4.6-4.6L16 6l6 6-6 6-1.4-1.4z" },
            { "revert", "M12.5 8c-2.65 0-5.05.99-6.9 2.6L2 7v9h9l-3.62-3.62c1.39-1.16 3.16-1.88 5.12-1.88 3.54 0 6.55 2.31 7.6 5.5l2.37-.78C21.08 11.03 17.15 8 12.5 8z" },
            { "arrowBack", "M20 11H7.83l5.59-5.59L12 4l-8 8 8 8 1.41-1.41L7.83 13H20v-2z" },
            { "star", "M12 17.27L18.18 21l-1.64-7.03L22 9.24l-7.19-.61L12 2 9.19 8.63 2 9.24l5.46 4.73L5.82 21z" },
            { "disable", "M12 2C6.48 2 2 6.48 2 12s4.48 10 10 10 10-4.48 10-10S17.52 2 12 2zm0 18c-4.42 0-8-3.58-8-8 0-1.85.63-3.55 1.69-4.9L16.9 18.31C15.55 19.37 13.85 20 12 20zm6.31-3.1L7.1 5.69C8.45 4.63 10.15 4 12 4c4.42 0 8 3.58 8 8 0 1.85-.63 3.55-1.69 4.9z" },
            { "del", "M6 19c0 1.1.9 2 2 2h8c1.1 0 2-.9 2-2V7H6v12zM19 4h-3.5l-1-1h-5l-1 1H5v2h14V4z" },
            { "dup", "M16 1H4c-1.1 0-2 .9-2 2v14h2V3h12V1zm3 4H8c-1.1 0-2 .9-2 2v14c0 1.1.9 2 2 2h11c1.1 0 2-.9 2-2V7c0-1.1-.9-2-2-2zm0 16H8V7h11v14z" },
            { "cloud", "M19.35 10.04C18.67 6.59 15.64 4 12 4 9.11 4 6.6 5.64 5.35 8.04 2.34 8.36 0 10.91 0 14c0 3.31 2.69 6 6 6h13c2.76 0 5-2.24 5-5 0-2.64-2.05-4.78-4.65-4.96zM17 13l-5 5-5-5h3V9h4v4h3z" },
            { "refresh", "M17.65 6.35C16.2 4.9 14.21 4 12 4c-4.42 0-7.99 3.58-7.99 8s3.57 8 7.99 8c3.73 0 6.84-2.55 7.73-6h-2.08c-.82 2.33-3.04 4-5.65 4-3.31 0-6-2.69-6-6s2.69-6 6-6c1.66 0 3.14.69 4.22 1.78L13 11h7V4l-2.35 2.35z" },
            { "install", "M19 9h-4V3H9v6H5l7 7 7-7zM5 18v2h14v-2H5z" },
            { "stop", "M6 6h12v12H6z" },
            { "play", "M8 5v14l11-7z" },
            { "edit", "M3 17.25V21h3.75L17.81 9.94l-3.75-3.75L3 17.25zM20.71 7.04c.39-.39.39-1.02 0-1.41l-2.34-2.34c-.39-.39-1.02-.39-1.41 0l-1.83 1.83 3.75 3.75 1.83-1.83z" },
            { "check", "M9 16.17L4.83 12l-1.42 1.41L9 19 21 7l-1.41-1.41z" },
            { "close", "M19 6.41L17.59 5 12 10.59 6.41 5 5 6.41 10.59 12 5 17.59 6.41 19 12 13.41 17.59 19 19 17.59 13.41 12z" },
            { "rocket", "M12 2C9 6 8 10 8 14l-3 3v2h4l2-2h2l2 2h4v-2l-3-3c0-4-1-8-4-12zm0 7a2 2 0 110 4 2 2 0 010-4z" },
            { "plus", "M19 13h-6v6h-2v-6H5v-2h6V5h2v6h6v2z" },
            { "image", "M21 19V5c0-1.1-.9-2-2-2H5c-1.1 0-2 .9-2 2v14c0 1.1.9 2 2 2h14c1.1 0 2-.9 2-2zM8.5 13.5l2.5 3.01L14.5 12l4.5 6H5l3.5-4.5z" },
            { "upload", "M9 16h6v-6h4l-7-7-7 7h4zm-4 2h14v2H5z" },
            { "book", "M18 2H6c-1.1 0-2 .9-2 2v16c0 1.1.9 2 2 2h12c1.1 0 2-.9 2-2V4c0-1.1-.9-2-2-2zM6 4h5v8l-2.5-1.5L6 12V4z" },
            { "diff", "M9.01 14H2v2h7.01v3L13 15l-3.99-4v3zm5.98-1v-3H22V8h-7.01V5L11 9l3.99 4z" },
            { "funnel", "M4.25 5.61C6.27 8.2 10 13 10 13v6c0 .55.45 1 1 1h2c.55 0 1-.45 1-1v-6s3.72-4.8 5.74-7.39c.51-.66.04-1.61-.79-1.61H5.04c-.83 0-1.3.95-.79 1.61z" },
            { "gear", "M19.14 12.94c.04-.3.06-.61.06-.94 0-.32-.02-.64-.07-.94l2.03-1.58c.18-.14.23-.41.12-.61l-1.92-3.32c-.12-.22-.37-.29-.59-.22l-2.39.96c-.5-.38-1.03-.7-1.62-.94l-.36-2.54c-.05-.24-.24-.41-.48-.41h-3.84c-.24 0-.43.17-.47.41l-.36 2.54c-.59.24-1.13.57-1.62.94l-2.39-.96c-.22-.08-.47 0-.59.22L2.74 8.87c-.12.21-.08.47.12.61l2.03 1.58c-.05.3-.09.63-.09.94s.02.64.07.94l-2.03 1.58c-.18.14-.23.41-.12.61l1.92 3.32c.12.22.37.29.59.22l2.39-.96c.5.38 1.03.7 1.62.94l.36 2.54c.05.24.24.41.48.41h3.84c.24 0 .44-.17.47-.41l.36-2.54c.59-.24 1.13-.56 1.62-.94l2.39.96c.22.08.47 0 .59-.22l1.92-3.32c.12-.22.07-.47-.12-.61l-2.01-1.58zM12 15.6c-1.98 0-3.6-1.62-3.6-3.6s1.62-3.6 3.6-3.6 3.6 1.62 3.6 3.6-1.62 3.6-3.6 3.6z" },
            { "info", "M12 2C6.48 2 2 6.48 2 12s4.48 10 10 10 10-4.48 10-10S17.52 2 12 2zm1 15h-2v-6h2v6zm0-8h-2V7h2v2z" }
        };
        private static readonly Dictionary<string, Bitmap> Cache = new Dictionary<string, Bitmap>();
        public static Bitmap Get(string name, Color col, int size = 18) {
            string key = name + "_" + col.ToArgb() + "_" + size;
            Bitmap bmp;
            if (Cache.TryGetValue(key, out bmp)) return bmp;
            bmp = new Bitmap(size, size);
            using (var g = Graphics.FromImage(bmp)) {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.ScaleTransform(size / 24f, size / 24f);
                string d;
                if (Paths.TryGetValue(name, out d)) {
                    using (var gp = ParseSvgPath(d))
                    using (var br = new SolidBrush(col)) {
                        gp.FillMode = System.Drawing.Drawing2D.FillMode.Winding;
                        var b = gp.GetBounds();
                        if (b.Width > 0 && b.Height > 0) {
                            float cx = b.X + b.Width / 2f;
                            float cy = b.Y + b.Height / 2f;
                            g.TranslateTransform(12f - cx, 12f - cy);
                        }
                        g.FillPath(br, gp);
                    }
                }
            }
            Cache[key] = bmp;
            return bmp;
        }
        private static System.Drawing.Drawing2D.GraphicsPath ParseSvgPath(string d) {
            var gp = new System.Drawing.Drawing2D.GraphicsPath();
            var tokens = Regex.Matches(d, @"[MmLlHhVvCcSsAaZz]|[-+]?(?:\d*\.\d+|\d+)").Cast<Match>().Select(m => m.Value).ToArray();
            float cx = 0, cy = 0, sx = 0, sy = 0, px = 0, py = 0; char cmd = 'M'; int i = 0;
            Func<float> nf = () => {
                float v = 0;
                if (i < tokens.Length && !char.IsLetter(tokens.ElementAt(i).FirstOrDefault()))
                    float.TryParse(tokens.ElementAt(i++), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v);
                return v;
            };
            while (i < tokens.Length) {
                string tk = tokens.ElementAt(i);
                if (tk.Length > 0 && char.IsLetter(tk.FirstOrDefault())) { cmd = tk.FirstOrDefault(); i++; }
                if (cmd == 'Z' || cmd == 'z') { gp.CloseFigure(); cx = sx; cy = sy; continue; }
                bool rel = char.IsLower(cmd); char u = char.ToUpperInvariant(cmd);
                if (u == 'M') { float x = nf() + (rel ? cx : 0), y = nf() + (rel ? cy : 0); gp.StartFigure(); cx = sx = px = x; cy = sy = py = y; cmd = rel ? 'l' : 'L'; }
                else if (u == 'L') { float x = nf() + (rel ? cx : 0), y = nf() + (rel ? cy : 0); gp.AddLine(cx, cy, x, y); cx = px = x; cy = py = y; }
                else if (u == 'H') { float x = nf() + (rel ? cx : 0); gp.AddLine(cx, cy, x, cy); cx = px = x; py = cy; }
                else if (u == 'V') { float y = nf() + (rel ? cy : 0); gp.AddLine(cx, cy, cx, y); cy = py = y; px = cx; }
                else if (u == 'C') {
                    float x1 = nf() + (rel ? cx : 0), y1 = nf() + (rel ? cy : 0), x2 = nf() + (rel ? cx : 0), y2 = nf() + (rel ? cy : 0);
                    float x = nf() + (rel ? cx : 0), y = nf() + (rel ? cy : 0);
                    gp.AddBezier(cx, cy, x1, y1, x2, y2, x, y); px = x2; py = y2; cx = x; cy = y;
                } else if (u == 'S') {
                    float x1 = 2 * cx - px, y1 = 2 * cy - py, x2 = nf() + (rel ? cx : 0), y2 = nf() + (rel ? cy : 0);
                    float x = nf() + (rel ? cx : 0), y = nf() + (rel ? cy : 0);
                    gp.AddBezier(cx, cy, x1, y1, x2, y2, x, y); px = x2; py = y2; cx = x; cy = y;
                } else if (u == 'A') {
                    float rx = nf(), ry = nf(), rot = nf(), flg = nf();
                    float x = nf() + (rel ? cx : 0), y = nf() + (rel ? cy : 0);
                    gp.AddEllipse(Math.Min(cx, x), Math.Min(cy, y) - ry, Math.Max(1, rx * 2), Math.Max(1, ry * 2)); cx = px = x; cy = py = y;
                } else { i++; }
            }
            return gp;
        }
    }
    public class FlatBtn : Button {
        public string IconName = "";
        public int IconSize = 18;
        public Color IconColor = Color.White;
        private bool isHover = false;
        public FlatBtn() {
            FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 1; FlatAppearance.BorderColor = Theme.Border;
            ForeColor = Color.White; Font = Theme.FontSmall; Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            MouseEnter += (s, e) => { isHover = true; Invalidate(); };
            MouseLeave += (s, e) => { isHover = false; Invalidate(); };
        }
        public void SetIcon(string name, Color? col = null, int size = 18) {
            IconName = name; IconSize = size; IconColor = col ?? ForeColor;
            Invalidate();
        }        protected override void OnPaint(PaintEventArgs e) {
            var g = e.Graphics;
            Color bg = !Enabled ? Theme.BgInput : (isHover ? ControlPaint.Light(BackColor, 0.12f) : BackColor);
            Color fg = !Enabled ? Theme.TextSub : IconColor;
            g.Clear(bg);
            if (FlatAppearance.BorderSize > 0) {
                g.DrawRectangle(Theme.GetPen(!Enabled ? Theme.BorderSubtle : FlatAppearance.BorderColor), 0, 0, Width - 1, Height - 1);
            }
            bool hasIco = !string.IsNullOrEmpty(IconName);
            bool hasTxt = !string.IsNullOrEmpty(Text);
            if (hasIco && !hasTxt) {
                var bmp = VectorIcons.Get(IconName, fg, IconSize);
                int ix = (Width - IconSize) / 2;
                int iy = (Height - IconSize) / 2;
                g.DrawImageUnscaled(bmp, ix, iy);
            } else if (hasIco && hasTxt) {
                var bmp = VectorIcons.Get(IconName, IconColor, IconSize);
                Size tSz = TextRenderer.MeasureText(Text, Font);
                int totalW = IconSize + 5 + tSz.Width;
                int sx = Math.Max(4, (Width - totalW) / 2);
                g.DrawImage(bmp, sx, (Height - IconSize) / 2, IconSize, IconSize);
                TextRenderer.DrawText(g, Text, Font, new Rectangle(sx + IconSize + 5, 0, Width - sx - IconSize - 6, Height), ForeColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            } else if (hasTxt) {
                TextRenderer.DrawText(g, Text, Font, ClientRectangle, ForeColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }
    }

    public static class WinApi {
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        public static extern int SHDefExtractIconW(string pszIconFile, int iIndex, uint uFlags, out IntPtr phiconLarge, out IntPtr phiconSmall, uint nIconSize);

        [DllImport("user32.dll")]
        public static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("shell32.dll")]
        public static extern void SHChangeNotify(int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        [DllImport("kernel32.dll")]
        private static extern bool SetProcessWorkingSetSize(IntPtr proc, IntPtr min, IntPtr max);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibrary(string lpFileName);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool FreeLibrary(IntPtr hModule);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
        private static extern IntPtr GetProcAddress(IntPtr hModule, string procName);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr OpenSCManager(string lpMachineName, string lpDatabaseName, uint dwDesiredAccess);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr OpenService(IntPtr hSCManager, string lpServiceName, uint dwDesiredAccess);
        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool QueryServiceStatus(IntPtr hService, out SERVICE_STATUS lpServiceStatus);
        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool CloseServiceHandle(IntPtr hSCObject);
        [StructLayout(LayoutKind.Sequential)]
        private struct SERVICE_STATUS { public int dwServiceType, dwCurrentState, dwControlsAccepted, dwWin32ExitCode, dwServiceSpecificExitCode, dwCheckPoint, dwWaitHint; }

        public static string QueryServiceStateFast(string name) {
            IntPtr scm = OpenSCManager(null, null, 0x0001);
            if (scm == IntPtr.Zero) return "NOT_INSTALLED";
            try {
                IntPtr svc = OpenService(scm, name, 0x0004);
                if (svc == IntPtr.Zero) return "NOT_INSTALLED";
                try {
                    SERVICE_STATUS st;
                    if (!QueryServiceStatus(svc, out st)) return "INSTALLED";
                    if (st.dwCurrentState == 4) return "RUNNING";
                    if (st.dwCurrentState == 1) return "STOPPED";
                    return "INSTALLED";
                } finally { CloseServiceHandle(svc); }
            } finally { CloseServiceHandle(scm); }
        }

        [UnmanagedFunctionPointer(CallingConvention.StdCall, CharSet = CharSet.Unicode)]
        private delegate int SbieApi_QueryProcessDelegate(IntPtr processId, StringBuilder boxName, StringBuilder imageName, StringBuilder sidString, out uint sessionId);

        public static List<string> QueryActiveSandboxesNative(string sbieDllPath) {
            var active = new List<string>();
            if (string.IsNullOrEmpty(sbieDllPath) || !File.Exists(sbieDllPath)) return active;
            IntPtr hMod = LoadLibrary(sbieDllPath);
            if (hMod == IntPtr.Zero) return active;
            try {
                IntPtr pQueryProc = GetProcAddress(hMod, "SbieApi_QueryProcess");
                if (pQueryProc == IntPtr.Zero) return active;
                var queryProc = (SbieApi_QueryProcessDelegate)Marshal.GetDelegateForFunctionPointer(pQueryProc, typeof(SbieApi_QueryProcessDelegate));
                var qBox = new StringBuilder(128);
                var qImg = new StringBuilder(260);
                var qSid = new StringBuilder(128);
                int myPid = Process.GetCurrentProcess().Id;
                foreach (var pr in Process.GetProcesses()) {
                    try {
                        if (pr.Id <= 4 || pr.Id == myPid) continue;
                        qBox.Length = 0; qImg.Length = 0; qSid.Length = 0;
                        uint pSess = 0;
                        if (queryProc((IntPtr)pr.Id, qBox, qImg, qSid, out pSess) == 0) {
                            string bFound = qBox.ToString().Trim();
                            if (!string.IsNullOrEmpty(bFound) && !active.Contains(bFound, StringComparer.OrdinalIgnoreCase))
                                active.Add(bFound);
                        }
                    } catch { } finally { pr.Dispose(); }
                }
            } catch { } finally {
                FreeLibrary(hMod);
            }
            return active;
        }

        public static HashSet<string> GetRunningProcessNames() {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in Process.GetProcesses()) {
                try {
                    if (!string.IsNullOrEmpty(p.ProcessName)) names.Add(p.ProcessName);
                } catch { } finally { p.Dispose(); }
            }
            return names;
        }

        public static void KillProcessByName(string procName) {
            if (string.IsNullOrEmpty(procName)) return;
            foreach (var p in Process.GetProcessesByName(procName)) {
                try { p.Kill(); } catch { } finally { p.Dispose(); }
            }
        }
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        public static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);

        [DllImport("uxtheme.dll", EntryPoint = "#135", SetLastError = true)]
        private static extern int SetPreferredAppMode(int preferredAppMode);

        [DllImport("uxtheme.dll", EntryPoint = "#136", SetLastError = true)]
        private static extern void FlushMenuThemes();

        public static void EnableDarkModeApp() {
            try { SetPreferredAppMode(2); FlushMenuThemes(); } catch { }
        }

        public static void ApplyDarkScroll(Control c) {
            if (c == null) return;
            Action apply = () => {
                try { SetWindowTheme(c.Handle, "DarkMode_Explorer", null); } catch { }
            };
            if (c.IsHandleCreated) apply();
            c.HandleCreated += (s, e) => apply();
        }

        public static void TrimMemory() {
            ThreadPool.QueueUserWorkItem(_ => {
                try {
                    Thread.Sleep(150);
                    GC.Collect(GC.MaxGeneration, GCCollectionMode.Optimized, false);
                    SetProcessWorkingSetSize(Process.GetCurrentProcess().Handle, (IntPtr)(-1), (IntPtr)(-1));
                } catch { }
            });
        }
        public static void SetCue(TextBox tb, string text) {
            if (tb == null || string.IsNullOrEmpty(text)) return;
            if (tb.IsHandleCreated) SendMessage(tb.Handle, 0x1501, (IntPtr)1, text);
            else tb.HandleCreated += (s, e) => SendMessage(tb.Handle, 0x1501, (IntPtr)1, text);
        }

        public static Icon ExtractIcon(string file, int index, bool small = true) {
            if (string.IsNullOrEmpty(file) || !File.Exists(file)) return null;
            IntPtr hL, hS;
            if (SHDefExtractIconW(file, index, 0, out hL, out hS, 0x00100020) == 0) {
                IntPtr h = small ? (hS != IntPtr.Zero ? hS : hL) : (hL != IntPtr.Zero ? hL : hS);
                if (h != IntPtr.Zero) {
                    Icon res = (Icon)Icon.FromHandle(h).Clone();
                    if (hL != IntPtr.Zero) DestroyIcon(hL);
                    if (hS != IntPtr.Zero) DestroyIcon(hS);
                    return res;
                }
            }
            try { return Icon.ExtractAssociatedIcon(file); } catch { return null; }
        }

        public static void CreateShortcut(string lnkPath, string targetPath, string args, string workDir, string iconLoc, string desc) {
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            dynamic shell = Activator.CreateInstance(t);
            dynamic sc = shell.CreateShortcut(lnkPath);
            sc.TargetPath = targetPath;
            sc.Arguments = args ?? "";
            if (!string.IsNullOrEmpty(workDir)) sc.WorkingDirectory = workDir;
            if (!string.IsNullOrEmpty(iconLoc)) sc.IconLocation = iconLoc;
            if (!string.IsNullOrEmpty(desc)) sc.Description = desc;
            sc.Save();
        }

        public static void ReadShortcut(string lnkPath, out string target, out string args, out string iconLoc) {
            target = ""; args = ""; iconLoc = "";
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            dynamic shell = Activator.CreateInstance(t);
            dynamic sc = shell.CreateShortcut(lnkPath);
            target = sc.TargetPath ?? "";
            args = sc.Arguments ?? "";
            iconLoc = sc.IconLocation ?? "";
        }
    }

    public class IniStorage {
        public Dictionary<string, Dictionary<string, string>> Sections = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        public static string EscapeVal(string s) {
            if (s == null) return "";
            return s.Replace("\x5C", "\x5C\x5C").Replace("\r", "").Replace("\u2028", "\x5Cn").Replace("\u2029", "\x5Cn").Replace("\u0085", "\x5Cn").Replace("\n", "\x5Cn");
        }

        public static string UnescapeVal(string s) {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++) {
                if (s[i] == '\x5C' && i + 1 < s.Length) {
                    char n = s[i + 1];
                    if (n == 'n') { sb.Append('\n'); i++; continue; }
                    if (n == '\x5C') { sb.Append('\x5C'); i++; continue; }
                }
                sb.Append(s[i]);
            }
            return sb.ToString();
        }

        public static IniStorage Load(string path) {
            var ini = new IniStorage();
            if (!File.Exists(path)) return ini;
            string curSec = "General";
            ini.Sections[curSec] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var rawLine in File.ReadAllLines(path, Encoding.UTF8)) {
                string tr = rawLine.Trim();
                if (tr.Length == 0 || tr.StartsWith(";")) continue;
                if (tr.StartsWith("[") && tr.EndsWith("]")) {
                    curSec = tr.Substring(1, tr.Length - 2).Trim();
                    if (!ini.Sections.ContainsKey(curSec))
                        ini.Sections[curSec] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                } else {
                    int eq = tr.IndexOf('=');
                    if (eq > 0) {
                        string k = tr.Substring(0, eq).Trim();
                        string v = UnescapeVal(tr.Substring(eq + 1));
                        ini.Sections[curSec][k] = v;
                    }
                }
            }
            return ini;
        }

        private static readonly object SaveLock = new object();

        public void Save(string path) {
            if (string.IsNullOrEmpty(path)) return;
            var sb = new StringBuilder();
            foreach (var sec in Sections) {
                sb.AppendLine("[" + sec.Key + "]");
                foreach (var kv in sec.Value) {
                    sb.AppendLine(kv.Key + "=" + EscapeVal(kv.Value));
                }
                sb.AppendLine();
            }
            lock (SaveLock) {
                string tmp = null;
                try {
                    string dir = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                    tmp = path + "." + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp";
                    File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
                    if (File.Exists(path)) {
                        File.Replace(tmp, path, null, true);
                    } else {
                        File.Move(tmp, path);
                    }
                    tmp = null;
                } catch {
                    try { if (!string.IsNullOrEmpty(tmp) && File.Exists(tmp)) File.Delete(tmp); } catch { }
                }
            }
        }

        public string Get(string sec, string key, string def = "") {
            Dictionary<string, string> d;
            string v;
            if (Sections.TryGetValue(sec, out d) && d.TryGetValue(key, out v)) return v;
            return def;
        }

        public void Set(string sec, string key, string val) {
            Dictionary<string, string> d;
            if (!Sections.TryGetValue(sec, out d)) {
                d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                Sections[sec] = d;
            }
            d[key] = val ?? "";
        }
    }

    public class RefItem {
        public string Name;
        public bool IsTemplate;
        public bool IsService;
        public string AddedVersion = "";
        public string RemovedVersion = "";
        public string ReAddedVersion = "";
        public string RenamedVersion = "";
        public string SupersededBy = "";
        public string DefaultVal = "";
        public string ExampleVal = "";
        public string TypeVal = "";
        public string Category = "";
        public string Context = "";
        public string Requirements = "";
        public Dictionary<string, string> Raw = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public List<string> RawLines = new List<string>();
        public List<string> CatLabels = new List<string>();
        public List<string> CtxLabels = new List<string>();
        public string ReqText = "";
        public string SyntaxText = "";
        public string DescText = "";
        public string CachedTplBody = null;
        public Color DescColor = Color.Empty;
        public bool HasNativeDesc;
        public bool HasNativeSyntax;
    }

    public class EdRow {
        public bool IsRaw;
        public bool Commented;
        public string Key = "";
        public string Val = "";
        public string RawText = "";
    }

    public class EdSection {
        public string Name;
        public List<EdRow> Rows = new List<EdRow>();
    }

    public class ExtAppEntry {
        public string Name;
        public string Exe;
        public string Args;
        public bool Autorun;
        public bool Disabled;
    }

    public static class AppState {
        public static string ExeDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\x5C');
        public static string CustomDir = "";
        public static string ServiceDir { get { return Path.GetFullPath(Path.Combine(ExeDir, "..")); } }
        public static string SbpDir { get { return Path.GetFullPath(Path.Combine(ExeDir, "..", "..")); } }
        public static string ActiveDir { get { return !string.IsNullOrEmpty(CustomDir) && Directory.Exists(CustomDir) ? CustomDir : ExeDir; } }
        public static string ToRelPath(string p) {
            if (string.IsNullOrWhiteSpace(p)) return "";
            try {
                string expanded = ExpandRelPath(p.Trim());
                string full = Path.GetFullPath(expanded);
                if (full.StartsWith(SbpDir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    return "%SBP%" + full.Substring(SbpDir.Length);
                if (full.Equals(SbpDir, StringComparison.OrdinalIgnoreCase))
                    return "%SBP%";
            } catch { }
            return p;
        }
        public static string ExpandRelPath(string p) {
            if (string.IsNullOrWhiteSpace(p)) return "";
            return p.Replace("%SBP%", SbpDir).Replace("%sbp%", SbpDir);
        }
public static string ConfigIniPath { get { return Path.Combine(ActiveDir, "SbieSE_config.ini"); } }
public static string LangIniPath(string lang) { return Path.Combine(ActiveDir, "SbieSE_" + lang.ToUpperInvariant() + "_lang.ini"); }
public static string CurLang = "en";
public static int ActiveTabIdx = 0;
public static string FilterType = "s";
public static string FilterCat = "";
public static string FilterCtx = "";
public static string FilterMeta = "";
public static string SortOrder = "def";
public static int CurSecIdx = 0;
public static int RefScroll = 0;
public static string SavedIniPath = "";
public static Rectangle WinBounds = new Rectangle(100, 100, 1340, 820);
public static List<string> Favorites = new List<string>();
public static Dictionary<string, string> FavNotes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
public static Dictionary<string, string> FavVals = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
public static HashSet<string> FavSelected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
public static List<string> QuickVars = new List<string> { "%Desktop%", "%Personal%", "%AppData%", "%LocalAppData%", "%ProgramFiles%", "%SystemRoot%", "*" + Path.DirectorySeparatorChar, "y", "n" };
public static List<ExtAppEntry> ExtApps = new List<ExtAppEntry>();
public static List<RefItem> RefItems = new List<RefItem>();
public static Dictionary<string, RefItem> RefMap = new Dictionary<string, RefItem>(StringComparer.OrdinalIgnoreCase);
public static Dictionary<string, Dictionary<string, string>> CatsByLang = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
public static Dictionary<string, Dictionary<string, string>> CtxByLang = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
public static Dictionary<string, Dictionary<string, string>> ReqByLang = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
public static SortedDictionary<string, string> Langs = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { "en", "EN" }, { "ru", "RU" } };
public static string RefVer = "";
public static List<EdSection> EdSections = new List<EdSection>();
public static string OriginalIniText = "";
public static string CurrentIniPath = "";
public static bool IsUtf16 = false;
public static bool IsProMode = false;
/*
 * LOCALIZATION POLICY:
 * This codebase uses an English-only master dictionary (UiEn).
 * All existing and newly created UI elements MUST be added to UiEn
 * so they can be automatically translated and cached for the selected language.
 * Hardcoding UI strings in code (especially in non-English languages) is strictly prohibited.
 */
public static Dictionary<string, string> UiEn = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
            { "appTitle", "Sandboxie Settings Editor (SbieSE)" },
            { "tabRef", "Guide (SbieSettings.ini)" },
{ "tabEd", "Editor (Sandboxie.ini)" },
{ "tabDiff", "Changes" },
{ "tabFav", "Favorites" },
{ "tabSrv", "Service & Setup" },
{ "tabAbout", "About program" },
{ "search", "Search..." },
{ "params", "Parameters" },
{ "all", "All" },
{ "tpls", "Templates" },
{ "allCats", "All categories" },            { "navBackTip", "Back to previous position" },
            { "fltBtnTip", "Filter & Sort" },
{ "fltSortDef", "Default (INI order)" },
{ "fltSortAz", "Name: A -> Z" },
{ "fltSortZa", "Name: Z -> A" },
{ "fltSortVerNew", "Version (+v): Newest first" },
{ "fltSortVerOld", "Version (+v): Oldest first" },
{ "fltAllCtx", "All contexts" },
{ "fltMetaAll", "All parameters" },
{ "fltMetaReq", "Has Requirements" },
{ "fltMetaUsed", "Used in Sandboxie.ini" },
{ "fltMetaVer", "Has Version (+v)" },
{ "fltMetaRem", "Removed / Deprecated" },
{ "fltMetaSrv", "Service sections (_...)" },            { "fltResetBtn", "Reset" },
            { "fltDlgTitle", "Filter & Sort Parameters" },
            { "fltTypeLbl", "Section type:" },
            { "fltCatLbl", "Category:" },
            { "fltCtxLbl", "Context:" },
            { "fltMetaLbl", "Status / Metadata:" },
            { "fltSortLbl", "Sort order:" },
            { "fltCloseBtn", "Done" },
            { "openBtn", "Open..." },
{ "saveAsBtn", "Save as..." },
{ "saveBtn", "Save" },
{ "updGhBtn", "Refresh from GitHub" },
{ "shown", "Shown:" },
{ "of", "of" },
{ "trAllBtn", "Translate all" },
{ "trStopBtn", "Stop translation" },
{ "addToCfg", "+ Add to config" },
{ "favAddTip", "Add to favorites" },
{ "favRemTip", "Remove from favorites" },
{ "favEmpty", "No favorites yet. Click the star icon on any reference card." },
{ "favSelAll", "Select all" },
{ "favDeselAll", "Deselect all" },
{ "favApply", "Apply selected to sandbox..." },
{ "favValPh", "Preferred value..." },
{ "favNotePh", "Personal note..." },
{ "favSelectWarn", "Select at least one favorite setting!" },
{ "favOpenIniWarn", "Open Sandboxie.ini in the Editor tab first." },
{ "favApplyTitle", "Apply to Sandbox" },
{ "favApplyBtn", "Apply" },
{ "edNotOpened", "Sandboxie.ini not opened" },
{ "edFilePrefix", "File:" },
{ "edNewFile", "Sandboxie.ini (New)" },
{ "edEnableTip", "Enable directive (uncomment)" },
{ "edDisableTip", "Disable directive (comment out #)" },
{ "edDelRowTip", "Delete directive" },
{ "edDelLineConfirm", "Delete line:" },
{ "edEditVarsTitle", "Edit Quick Variables" },
{ "edVarsHint", "One variable per line. Prefix with # to hide from quick bar:" },
{ "edVarsToggleTip", "Enable / Disable selected line (#)" },
{ "edNoBackups", "No backups found." },
{ "edBackupsTitle", "Backup History" },
{ "edRestoreBtn", "Restore Selected" },
{ "edRenTitle", "Rename Sandbox" },
{ "edNewNameLbl", "New name:" },
{ "edCloneTitle", "Clone Sandbox" },
{ "edCopyNameLbl", "Copy name:" },
{ "edDelSecConfirm", "Delete section" },
{ "edNoMatches", "No matches found." },
{ "confirmTitle", "Confirm" },
{ "addBox", "+ Sandbox" },
{ "delBox", "- Sandbox" },
{ "renBox", "Rename" },
{ "cloneBox", "Clone" },
{ "bkBtn", "Backups" },
{ "modeSimple", "Simple mode" },
{ "modePro", "PRO mode" },
{ "newKeyPh", "Setting name (e.g. OpenIpcPath)" },
{ "newValPh", "Value (e.g. y or path)" },
{ "addRow", "+ Add row" },
{ "varLabel", "Quick select:" },
{ "diffSave", "Save changes" },
{ "diffCancel", "Discard changes" },
{ "diffDiscardConfirm", "Discard all unsaved changes?" },            { "diffRevertLineTip", "Revert this line" },
            { "diffWasTip", "Was:" },
{ "diffNotOpened", "Sandboxie.ini is not opened." },
{ "diffNoChanges", "No changes. Current configuration matches the original file." },
{ "srvRefreshTip", "Refresh status & check GitHub version" },
{ "srvActiveWarn", "Applications are running in sandboxes. Close them before stopping or uninstalling Sandboxie." },
{ "srvUninstConfirm", "Uninstall Sandboxie Classic from system?" },
{ "lnkBoxTip", "Target sandbox" },
{ "lnkExePh", "Program .exe (%SBP%...)" },
{ "lnkArgsPh", "Arguments" },
{ "lnkPickExeTip", "Select executable (.exe)" },
{ "lnkIcoPh", "Icon (.ico/.exe/.dll)" },
{ "lnkIdxPh", "Idx" },
{ "lnkPickIcoTip", "Select icon (.ico/.exe/.dll)" },
{ "lnkNamePh", "Shortcut name" },
{ "lnkLoadTip", "Load existing .lnk shortcut" },
{ "lnkSaveTip", "Save portable .lnk shortcut" },
{ "boxIcoBoxTip", "Sandbox folder" },
{ "boxIcoPathPh", "Icon path (.ico/.exe/.dll)" },
{ "boxIcoPickTip", "Browse icon file..." },
{ "boxIcoApplyTip", "Apply icon to sandbox folder" },
{ "boxIcoResetTip", "Reset default folder icon" },
{ "srvAppAddTip", "Add third-party application" },
{ "srvAppNamePh", "App name" },
{ "srvAppExePh", "Path to .exe (%SBP% supported)" },
{ "srvAppOpenTip", "Open executable (.exe)..." },
{ "srvAppStopTip", "Stop application" },
{ "srvAppStartTip", "Start application" },
{ "srvAppEnTip", "Enable application" },
{ "srvAppDisTip", "Disable application" },
{ "srvAppAutoOnTip", "Startup: ON (click to disable)" },
{ "srvAppAutoOffTip", "Startup: OFF (click to enable)" },
{ "srvAppDelTip", "Remove from list" },
{ "srvTitle", "Portable Sandboxie Classic" },
{ "srvInstall", "Install Sandboxie" },
{ "srvUninstall", "Uninstall Sandboxie" },
{ "srvStart", "Start Sandboxie" },
{ "srvStop", "Stop Sandboxie" },
{ "srvUpdInst", "Download latest installer from GitHub" },
{ "srvLocalInst", "Local:" },
            { "lnkTitle", "Portable Sandboxie Shortcuts (.lnk)" },
            { "boxIcoTitle", "Sandbox Folder Icons (desktop.ini)" },
            { "srvAppsTitle", "Third-Party Applications & Startup (Startup Folder)" },
            { "logAppsSaved", "Saved third-party applications & Startup shortcuts." },
            { "logStatus", "Status -> SbieSvc: {0}, SbieDrv: {1}" },
            { "logGhChecking", "Checking latest Sandboxie Classic release on GitHub..." },
            { "logGhNotFound", "Classic installer asset not found on GitHub." },
            { "logInstUpToDate", "Installer is up to date:" },
            { "logNewOnGh", "New version available on GitHub: v{0} (Local: {1})" },
            { "logLatestAlready", "Latest version v{0} is already downloaded." },
            { "logDownloading", "Downloading {0}..." },
            { "logDownloaded", "Downloaded:" },
            { "logGhErr", "GitHub error:" },
            { "logAlreadyInst", "Already installed." },
            { "logUnpacking", "Unpacking {0}..." },
            { "logInstDone", "Sandboxie installation completed." },
            { "srvInstMissing", "Installer executable not found in Service\\Install folder." },
            { "logStarted", "Sandboxie started." },
            { "logStopCanceled", "Stop canceled: active processes running in sandboxes." },
            { "logStopped", "Sandboxie stopped." },
            { "logUninstCanceled", "Uninstall canceled: active processes running in sandboxes." },
            { "logBackupDone", "Backed up Sandboxie.ini / Templates.ini to BackupINI." },
            { "logUninstDone", "Sandboxie uninstalled." },
            { "logLnkSaved", "Shortcut saved:" },
            { "logLnkLoaded", "Loaded shortcut:" },
            { "logIconApplied", "Applied folder icon ->" },
            { "logStartupEmpty", "Startup error: Startup folder path is empty." },
            { "logStartupSkip", "Startup skip (file not found):" },
            { "logStartupCreated", "Startup shortcuts created: {0} -> {1}" },
            { "logStartupErr", "Startup shortcut error:" },
            { "logRunErr", "Run error ({0}): {1}" },
            { "logNone", "none" },
            { "srvClearLog", "Clear log" },
            { "srvCopiedIni", "Copied Sandboxie.ini from BackupINI:" },
            { "srvCreatedIni", "Basic portable Sandboxie.ini created using template." },
            { "srvEnvSet", "Environment variable %SBP%=" },
            { "srvRegSvc", "Registering SbieSvc and SbieDrv..." },
            { "srvLangReg", "Language recorded in registry SbieSvc:" },
            { "srvSkipDis", "Skipping disabled app:" },
            { "srvWaitApp", "Starting and waiting for initialization:" },
            { "srvAppLoaded", "App loaded:" },
            { "srvSkipMiss", "Skipping launch (file not found):" },
            { "srvCloseApp", "Closing additional application:" },
            { "srvStartAuto", "Starting autorun app:" },
            { "srvStartingSvc", "Starting SbieSvc and autorun apps..." },
            { "srvStoppingSvc", "Closing SbieCtrl.exe and stopping services..." },
            { "srvDelSvcs", "Stopping and deleting SbieSvc & SbieDrv..." },
            { "srvDelFld", "Deleting folder contents Service\\Sandboxie..." },
            { "srvCleanReg", "Cleaning registry, variable %SBP% and startup..." },
            { "srvActivePids", "Active sandboxes ({0}): {1}." },
            { "aboutTitle", "Sandboxie Settings Editor (SbieSE) — Portable Sandboxie Control Center" },
            { "aboutVerLbl", "Version:" },
            { "aboutAuthorLbl", "Author:" },
            { "aboutDesc", "Native Windows application for full-cycle configuration, auditing, and maintenance of portable and system-wide Sandboxie Classic / Plus. Combines interactive documentation for all directives, a visual and raw text configuration editor, change tracking, and a service manager." },
            { "aboutFeatHdr", "Key Features" },
            { "aboutFeat1", "• Guide (SbieSettings.ini): complete database of parameters and templates with filtering by category, context, requirements, added/removed versions, search, and direct GitHub synchronization." },
            { "aboutFeat2", "• Editor (Sandboxie.ini): visual editing of sections and sandboxes, knowledge-base autocomplete, quick insertion of variables (%Desktop%, %Personal%, %AppData%, etc.), instant line commenting (#), duplicate detection, PRO mode, and automatic backups to BackupINI." },
            { "aboutFeat3", "• Changes (Diff): line-by-line comparison of the current configuration against the original file, single-line revert (↩), and applying changes with automatic reload via Start.exe /reload." },
            { "aboutFeat4", "• Favorites: personal library of frequently used parameters with custom values and notes for batch application to selected sandboxes." },
            { "aboutFeat5", "• Service & Setup: installation and removal of SbieSvc and SbieDrv services, checking and downloading the latest Sandboxie Classic releases from GitHub, portable shortcut (.lnk) builder, sandbox folder icon customization (desktop.ini), and third-party startup manager." },
            { "aboutPathsHdr", "Data Storage & Localization" },
            { "aboutPath1", "• Application settings file:" },
            { "aboutPath2", "• UI & description translation cache: SbieSE_<LANG>_lang.ini (in application folder)" },
            { "aboutPath3", "• Configuration backups: Service\\BackupINI\\" },
            { "smTitle", "Add setting to config" },
            { "smSecLbl", "Target section / sandbox:" },
            { "smValLbl", "Parameter value:" },
            { "smInsert", "Paste" },
            { "nbTitle", "New Sandbox" },
            { "nbNameLbl", "Sandbox name (Latin letters, no spaces):" },
            { "nbCopyLbl", "Copy settings from existing sandbox:" },
            { "nbNone", "(Do not copy — create empty)" },
            { "nbCancel", "Cancel" },
            { "nbCreate", "Create" },
            { "auditDup", "Duplicate" },
{ "auditRem", "Removed v" },
{ "auditSup", "Superseded by: " },
{ "badgeReqTip", "Requirements:" },
{ "badgeTypeTip", "Value type:" },
{ "badgeDefaultTip", "Default value:" },
{ "badgeExampleTip", "Example:" },
{ "badgeAddedTip", "Added in version:" },
{ "badgeRenamedTip", "Renamed in version:" },
{ "badgeRemovedTip", "Removed in version:" },
{ "badgeSupersededTip", "Superseded by (click to view):" },
{ "badgeCtxTip", "Application context:" },
{ "badgeCatTip", "Category:" },
{ "badgeUsedInTip", "Used in Sandboxie.ini section (click to open):" },
            { "tplShow", "Template contents" },
            { "tplHide", "Hide contents" },
            { "diffSummaryTitle", "SbieSettings.ini Update Summary" },
            { "diffAdded", "Added: " },
            { "diffRemoved", "Removed: " },
            { "transferBtn", "Transfer selected..." },
            { "transferTitle", "Transfer of selected directives" },
            { "transferMove", "Move" },
            { "searchRefPh", "Search..." },
            { "edSearchPh", "Search in Sandboxie.ini..." }
        };
public static Dictionary<string, string> UiCur = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
public static Dictionary<string, string> DescCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
public static Dictionary<string, string> SyntaxCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
public static string T(string key) {
string v;
if (CurLang != "en" && UiCur.TryGetValue(key, out v) && !string.IsNullOrEmpty(v)) return v;
if (UiEn.TryGetValue(key, out v)) return v;
return key;
}
public static void LoadConfig() {
var ini = IniStorage.Load(ConfigIniPath);
CurLang = ini.Get("General", "Lang", "en");
int tab; if (int.TryParse(ini.Get("General", "Tab", "0"), out tab)) ActiveTabIdx = tab;
FilterType = ini.Get("General", "FilterType", "s");
FilterCat = ini.Get("General", "FilterCat", "");
FilterCtx = ini.Get("General", "FilterCtx", "");
FilterMeta = ini.Get("General", "FilterMeta", "");
SortOrder = ini.Get("General", "SortOrder", "def");
int sec; if (int.TryParse(ini.Get("General", "SecIdx", "0"), out sec)) CurSecIdx = sec;
int sc; if (int.TryParse(ini.Get("General", "RefScroll", "0"), out sc)) RefScroll = sc;
SavedIniPath = ExpandRelPath(ini.Get("General", "IniPath", ""));
int wx, wy, ww, wh;
if (int.TryParse(ini.Get("Window", "W", "1340"), out ww) && int.TryParse(ini.Get("Window", "H", "820"), out wh)) {
int.TryParse(ini.Get("Window", "X", "100"), out wx);
int.TryParse(ini.Get("Window", "Y", "100"), out wy);
WinBounds = new Rectangle(wx, wy, Math.Max(700, ww), Math.Max(500, wh));
}
Favorites.Clear(); FavNotes.Clear(); FavVals.Clear();
Dictionary<string, string> secFav;
if (ini.Sections.TryGetValue("Favorites", out secFav)) {
    foreach (var kv in secFav) {
        if (string.IsNullOrWhiteSpace(kv.Key)) continue;
        Favorites.Add(kv.Key);
        var parts = (kv.Value ?? "").Split(new[] { '|' }, 2);
        string vPart = Theme.At(parts, 0);
        string nPart = Theme.At(parts, 1);
        if (!string.IsNullOrEmpty(vPart)) FavVals[kv.Key] = vPart;
        if (!string.IsNullOrEmpty(nPart)) FavNotes[kv.Key] = nPart;
    }
}
Dictionary<string, string> secQv;
if (ini.Sections.TryGetValue("QuickVars", out secQv) && secQv.Count > 0) {
QuickVars = secQv.OrderBy(k => k.Key).Select(k => k.Value).Where(v => !string.IsNullOrEmpty(v)).ToList();
}
ExtApps.Clear();
Dictionary<string, string> secApps;
if (ini.Sections.TryGetValue("Apps", out secApps)) {
var seenApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
foreach (var kv in secApps.OrderBy(k => k.Key)) {
var parts = kv.Value.Split('|');
if (parts.Length >= 2) {
string nm = Theme.At(parts, 0).Trim();
string ex = ToRelPath(Theme.At(parts, 1).Trim());
string ar = Theme.At(parts, 2).Trim();
if (string.IsNullOrEmpty(nm) && string.IsNullOrEmpty(ex) && string.IsNullOrEmpty(ar)) continue;
string sig = ex + "|" + ar;
if (!string.IsNullOrEmpty(ex) && !seenApps.Add(sig)) continue;
ExtApps.Add(new ExtAppEntry {
Name = nm,
Exe = ex,
Args = ar,
Autorun = Theme.At(parts, 3) == "1",
Disabled = Theme.At(parts, 4) == "1"
});
}
}
}
LoadLangIni(CurLang);
}
public static void SaveConfig() {
var ini = new IniStorage();
ini.Set("General", "Lang", CurLang);
ini.Set("General", "Tab", ActiveTabIdx.ToString());
ini.Set("General", "FilterType", FilterType);
ini.Set("General", "FilterCat", FilterCat);
ini.Set("General", "FilterCtx", FilterCtx);
ini.Set("General", "FilterMeta", FilterMeta);
ini.Set("General", "SortOrder", SortOrder);
ini.Set("General", "SecIdx", CurSecIdx.ToString());
ini.Set("General", "RefScroll", RefScroll.ToString());
ini.Set("General", "IniPath", ToRelPath(SavedIniPath));
ini.Set("Window", "X", WinBounds.X.ToString());
ini.Set("Window", "Y", WinBounds.Y.ToString());
ini.Set("Window", "W", WinBounds.Width.ToString());
ini.Set("Window", "H", WinBounds.Height.ToString());
foreach (var f in Favorites) {
    string v, n;
    FavVals.TryGetValue(f, out v);
    FavNotes.TryGetValue(f, out n);
    ini.Set("Favorites", f, (v ?? "").Replace("|", "/") + "|" + (n ?? "").Replace("|", "/"));
}
for (int i = 0; i < QuickVars.Count; i++) ini.Set("QuickVars", "v" + i.ToString("D2"), QuickVars[i]);
int appIdx = 0;
var savedApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
for (int i = 0; i < ExtApps.Count; i++) {
var a = ExtApps[i];
string nm = (a.Name ?? "").Trim();
string ex = ToRelPath((a.Exe ?? "").Trim());
string ar = (a.Args ?? "").Trim();
if (string.IsNullOrEmpty(nm) && string.IsNullOrEmpty(ex) && string.IsNullOrEmpty(ar)) continue;
string sig = ex + "|" + ar;
if (!string.IsNullOrEmpty(ex) && !savedApps.Add(sig)) continue;
string packed = string.Join("|", new[] {
                    nm.Replace("|", "/"),
                    ex.Replace("|", "/"),
                    ar.Replace("|", "/"),
                    a.Autorun ? "1" : "0",
                    a.Disabled ? "1" : "0"
                });
                ini.Set("Apps", "app" + (appIdx++).ToString("D2"), packed);
}
ini.Save(ConfigIniPath);
}
        private static string ExtractJsonMainArray(string json) {
            if (string.IsNullOrEmpty(json)) return "";
            int first = json.IndexOf('[');
            if (first < 0) return json;
            int start = json.IndexOf('[', first + 1);
            if (start < 0) return json;
            int depth = 0;
            bool inStr = false;
            for (int i = start; i < json.Length; i++) {
                char c = json[i];
                if (inStr) {
                    if (c == '\\') { i++; continue; }
                    if (c == '"') inStr = false;
                } else {
                    if (c == '"') inStr = true;
                    else if (c == '[') depth++;
                    else if (c == ']') {
                        depth--;
                        if (depth == 0) return json.Substring(start, i - start + 1);
                    }
                }
            }
            return json;
        }
        public static string ProtectBrandTerms(string str) {
            string s = str ?? "";
            s = Regex.Replace(s, @"Sandboxie[\s\-]+Plus", "__SBX_PL__", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"Sandboxie\s+Classic", "__SBX_CL__", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"Sandboxie", "__SBX__", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"\[(?!\d+\])([^\]]+)\]", "($1)");
            return s;
        }
        public static string RestoreBrandTerms(string str) {
            string s = str ?? "";
            s = Regex.Replace(s, @"_{1,2}\s*SBX\s*_\s*PL\s*_{1,2}", "Sandboxie-Plus", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"_{1,2}\s*SBX\s*_\s*CL\s*_{1,2}", "Sandboxie Classic", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"_{1,2}\s*SBX\s*_{1,2}", "Sandboxie", RegexOptions.IgnoreCase);
            return s;
        }
        public static void LoadLangIni(string lang) {
            UiCur.Clear(); DescCache.Clear(); SyntaxCache.Clear();
            if (string.IsNullOrEmpty(lang) || lang.Equals("en", StringComparison.OrdinalIgnoreCase)) return;
            var ini = IniStorage.Load(LangIniPath(lang));
            Dictionary<string, string> dUi, dDesc, dSyn;
            if (ini.Sections.TryGetValue("UI", out dUi)) {
                foreach (var kv in dUi) {
                    if (kv.Key.StartsWith("__src_", StringComparison.OrdinalIgnoreCase)) continue;
                    string srcSaved;
                    string enOrig;
                    if (dUi.TryGetValue("__src_" + kv.Key, out srcSaved) && UiEn.TryGetValue(kv.Key, out enOrig) && srcSaved != enOrig) continue;
                    string cleanedVal = Regex.Replace(kv.Value ?? "", @"\b[0-9a-f]{32}\b", "", RegexOptions.IgnoreCase).Trim();
                    if (UiEn.TryGetValue(kv.Key, out enOrig) && enOrig.IndexOf("{0}") >= 0 && cleanedVal.IndexOf("{0}") < 0) continue;
                    if (!string.IsNullOrEmpty(cleanedVal) && !cleanedVal.Equals(kv.Key, StringComparison.OrdinalIgnoreCase))
                        UiCur[kv.Key] = RestoreBrandTerms(cleanedVal);
                }
            }
            if (ini.Sections.TryGetValue("Desc", out dDesc)) {
                foreach (var kv in dDesc) DescCache[kv.Key] = RestoreBrandTerms(kv.Value);
            }
            if (ini.Sections.TryGetValue("Syntax", out dSyn)) {
                foreach (var kv in dSyn) SyntaxCache[kv.Key] = RestoreBrandTerms(kv.Value);
            }
        }
        public static void SaveLangIni(string lang) {
            if (string.IsNullOrEmpty(lang) || lang.Equals("en", StringComparison.OrdinalIgnoreCase)) return;
            var ini = new IniStorage();
            foreach (var kv in UiCur) {
                if (string.IsNullOrEmpty(kv.Value)) continue;
                ini.Set("UI", kv.Key, kv.Value);
                string enSrc;
                if (UiEn.TryGetValue(kv.Key, out enSrc)) ini.Set("UI", "__src_" + kv.Key, enSrc);
            }
            foreach (var kv in DescCache) if (!string.IsNullOrEmpty(kv.Value)) ini.Set("Desc", kv.Key, kv.Value);
            foreach (var kv in SyntaxCache) if (!string.IsNullOrEmpty(kv.Value)) ini.Set("Syntax", kv.Key, kv.Value);
            ini.Save(LangIniPath(lang));
        }
public static string CleanBBCode(string raw, string name) {
            if (string.IsNullOrEmpty(raw)) return "";
            string cleanVer = "1.19.1";
            if (!string.IsNullOrEmpty(RefVer)) {
                string vTmp = RefVer.TrimStart('v', 'V').Trim();
                int sp = vTmp.IndexOf(' ');
                cleanVer = sp > 0 ? vTmp.Substring(0, sp) : vTmp;
            }
            string s = raw.Replace("\\r", "").Replace("\\n", "\n").Replace("[br]", "\n").Replace("\\t", "    ").Trim('\n', '\r');
            s = s.Replace("\\s", " ").Replace("\\#", "#").Replace("\\;", ";").Replace("\\\\", "\\")
                 .Replace("[sn]", name).Replace("[version]", cleanVer)
                 .Replace("[bY]", "y (Yes)").Replace("[bN]", "n (No)").Replace("[sbie]", "Sandboxie-Plus")
                 .Replace("[li]", "\n • ").Replace("[LI]", "\n • ").Replace("[*]", "\n • ");

            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++) {
                if (s[i] == '[') {
                    int close = s.IndexOf(']', i + 1);
                    if (close > i && close - i < 40) {
                        string tag = s.Substring(i + 1, close - i - 1).Trim().ToLowerInvariant();
                        if (tag == "b" || tag == "/b" || tag == "i" || tag == "/i" ||
                            tag == "u" || tag == "/u" || tag == "code" || tag == "/code" ||
                            tag == "quote" || tag == "/quote" || tag == "/li" ||
                            tag == "p" || tag == "/p" || tag == "hr" || tag == "/hr" ||
                            tag == "/url" || tag == "/color" ||
                            tag.StartsWith("url") || tag.StartsWith("color")) {
                            i = close;
                            continue;
                        }
                    }
                }
                sb.Append(s[i]);
            }
            string res = Regex.Replace(sb.ToString(), @"\{(\d+)\}", m => {
                int cnt;
                int.TryParse(m.Groups[1].Value, out cnt);
                return new string(' ', Math.Max(1, Math.Min(cnt, 26)));
            });
            res = Regex.Replace(res, @"[ \t]+:", ":");
            return res.Trim();
        }

        private static void ParseMap(string line, Dictionary<string, Dictionary<string, string>> target) {
            int eq = line.IndexOf('=');
            if (eq <= 0) return;
            string head = line.Substring(0, eq), body = line.Substring(eq + 1);
            int uIdx = head.IndexOf('_', 1);
            string lang = uIdx > 0 ? head.Substring(uIdx + 1) : "en";
            Langs[lang] = lang.ToUpperInvariant();
            if (!target.ContainsKey(lang)) target[lang] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var part in body.Split(';')) {
                var p = part.Split('|');
                if (p.Length >= 2) {
                    string k = Theme.At(p, 0).Trim(), v = Theme.At(p, 1).Trim();
                    if (!string.IsNullOrEmpty(k) && !string.IsNullOrEmpty(v) && k != "w") target[lang][k] = v;
                }
            }
        }

        public static string ReadTextAuto(string path) {
            if (!File.Exists(path)) return "";
            byte[] raw = File.ReadAllBytes(path);
            if (raw.Length >= 2 && BitConverter.ToUInt16(raw, 0) == 0xFEFF)
                return Encoding.Unicode.GetString(raw, 2, raw.Length - 2);
            if (raw.Length >= 3 && raw.ElementAt(0) == 0xEF && raw.ElementAt(1) == 0xBB && raw.ElementAt(2) == 0xBF)
                return Encoding.UTF8.GetString(raw, 3, raw.Length - 3);
            return Encoding.UTF8.GetString(raw);
        }

        public static void ParseSbieSettings(string txt) {
            txt = (txt ?? "").TrimStart('\uFEFF');
            RefItems.Clear(); RefMap.Clear();
            CatsByLang.Clear(); CatsByLang["en"] = new Dictionary<string, string>();
            CtxByLang.Clear(); CtxByLang["en"] = new Dictionary<string, string>();
            ReqByLang.Clear(); ReqByLang["en"] = new Dictionary<string, string>();
            Langs = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { "en", "EN" } };
            RefVer = "";

            RefItem cur = null;
            string[] lines = txt.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var raw in lines) {
                string l = raw.Trim();
                if (string.IsNullOrEmpty(l) || l.StartsWith(";")) continue;
                if (l.StartsWith("# Last updated")) { RefVer = l.Replace("# Last updated", "").Trim(); continue; }
                if (l.StartsWith("_CategoryConf")) { ParseMap(l, CatsByLang); continue; }
                if (l.StartsWith("_ContextConf")) { ParseMap(l, CtxByLang); continue; }
                if (l.StartsWith("_RequirementsConf")) { ParseMap(l, ReqByLang); continue; }
                if (l.StartsWith("[")) {
                    int closeBr = l.IndexOf(']');
                    if (closeBr > 1) {
                        string sec = l.Substring(1, closeBr - 1).Trim();
                        cur = new RefItem {
                            Name = sec,
                            IsTemplate = sec.StartsWith("Template", StringComparison.OrdinalIgnoreCase) || sec.StartsWith("Tmpl.", StringComparison.OrdinalIgnoreCase),
                            IsService = sec.StartsWith("_")
                        };
                        RefItems.Add(cur);
                        RefMap[sec] = cur;
                        continue;
                    }
                }
                if (cur != null && !l.StartsWith("#")) {
                    int eq = l.IndexOf('=');
                    if (eq > 0) {
                        string k = l.Substring(0, eq).Trim(), v = l.Substring(eq + 1);
                        cur.RawLines.Add(l);
                        if (k.Equals("AddedVersion", StringComparison.OrdinalIgnoreCase)) cur.AddedVersion = v;
                        else if (k.Equals("RemovedVersion", StringComparison.OrdinalIgnoreCase)) cur.RemovedVersion = v;
                        else if (k.Equals("ReAddedVersion", StringComparison.OrdinalIgnoreCase)) cur.ReAddedVersion = v;
                        else if (k.Equals("RenamedVersion", StringComparison.OrdinalIgnoreCase)) cur.RenamedVersion = v;
                        else if (k.Equals("SupersededBy", StringComparison.OrdinalIgnoreCase)) cur.SupersededBy = v;
                        else if (k.Equals("Default", StringComparison.OrdinalIgnoreCase) || k.Equals("DefaultValue", StringComparison.OrdinalIgnoreCase)) cur.DefaultVal = v;
                        else if (k.Equals("Example", StringComparison.OrdinalIgnoreCase)) cur.ExampleVal = v;
                        else if (k.Equals("Type", StringComparison.OrdinalIgnoreCase)) cur.TypeVal = v;
                        else if (k.Equals("Category", StringComparison.OrdinalIgnoreCase)) cur.Category = v;
                        else if (k.Equals("Context", StringComparison.OrdinalIgnoreCase)) cur.Context = v;
                        else if (k.Equals("Requirements", StringComparison.OrdinalIgnoreCase)) cur.Requirements = v;
                        else if (cur.Raw.ContainsKey(k) && (k.StartsWith("Description", StringComparison.OrdinalIgnoreCase) || k.StartsWith("Syntax", StringComparison.OrdinalIgnoreCase)))
                            cur.Raw[k] += "[br]" + v.TrimEnd();
                        else
                            cur.Raw[k] = v.TrimEnd();
                    } else if (cur.IsTemplate || cur.IsService) {
                        cur.RawLines.Add(l);
                    }
                }
            }
            ApplyRefLanguage();
        }
public static void ApplyRefLanguage() {
var cMap = CatsByLang.ContainsKey(CurLang) ? CatsByLang[CurLang] : CatsByLang["en"];
var xMap = CtxByLang.ContainsKey(CurLang) ? CtxByLang[CurLang] : CtxByLang["en"];
var rMap = ReqByLang.ContainsKey(CurLang) ? ReqByLang[CurLang] : ReqByLang["en"];
foreach (var it in RefItems) {
string natSyn = (!CurLang.Equals("en", StringComparison.OrdinalIgnoreCase) && it.Raw.ContainsKey("Syntax_" + CurLang)) ? it.Raw["Syntax_" + CurLang] : "";
string syn = !string.IsNullOrEmpty(natSyn) ? natSyn : (it.Raw.ContainsKey("Syntax") ? it.Raw["Syntax"] : "");
string natDsc = (!CurLang.Equals("en", StringComparison.OrdinalIgnoreCase) && it.Raw.ContainsKey("Description_" + CurLang)) ? it.Raw["Description_" + CurLang] : "";
string dsc = !string.IsNullOrEmpty(natDsc) ? natDsc : (it.Raw.ContainsKey("Description") ? it.Raw["Description"] : "");
it.HasNativeSyntax = !string.IsNullOrEmpty(natSyn);
it.HasNativeDesc = !string.IsNullOrEmpty(natDsc);
string synClean = CleanBBCode(syn, it.Name);
string cachedSyn;
if (!CurLang.Equals("en", StringComparison.OrdinalIgnoreCase) && !it.HasNativeSyntax && SyntaxCache.TryGetValue(it.Name, out cachedSyn) && !string.IsNullOrEmpty(cachedSyn))
    it.SyntaxText = cachedSyn;
else
    it.SyntaxText = synClean;
                var mCol = Regex.Match(dsc, @"\[color[=\s]*(#[0-9a-fA-F]{6})\]", RegexOptions.IgnoreCase);
                if (mCol.Success) { try { it.DescColor = ColorTranslator.FromHtml(mCol.Groups.Cast<Match>().First().Value.Substring(mCol.Value.IndexOf('#'), 7)); } catch { } }
                string enClean = CleanBBCode(dsc, it.Name);
string cachedTr;
if (!CurLang.Equals("en", StringComparison.OrdinalIgnoreCase) && !it.HasNativeDesc && DescCache.TryGetValue(it.Name, out cachedTr) && !string.IsNullOrEmpty(cachedTr))
it.DescText = cachedTr;
else
it.DescText = enClean;
it.CatLabels.Clear();
foreach (char ch in it.Category) {
string key = ch.ToString();
string lbl;
if (cMap.TryGetValue(key, out lbl) || CatsByLang["en"].TryGetValue(key, out lbl)) it.CatLabels.Add(lbl);
}
it.CtxLabels.Clear();
foreach (char ch in it.Context) {
string key = ch.ToString();
string lbl;
if (xMap.TryGetValue(key, out lbl) || CtxByLang["en"].TryGetValue(key, out lbl)) it.CtxLabels.Add(lbl);
}
var reqs = new List<System.String>();
for (int i = 0; i < it.Requirements.Length; i++) {
if (it.Requirements[i] == '<') {
int end = it.Requirements.IndexOf('>', i);
if (end > i) { reqs.Add(it.Requirements.Substring(i + 1, end - i - 1)); i = end; continue; }
}
string rk = it.Requirements[i].ToString(), rlbl;
if (rMap.TryGetValue(rk, out rlbl) || ReqByLang["en"].TryGetValue(rk, out rlbl)) reqs.Add(rlbl);
}
it.ReqText = string.Join(", ", reqs);
}
}
public static string TranslateGoogle(string text, string targetLang) {
            if (string.IsNullOrWhiteSpace(text) || targetLang == "en") return text;
            try {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)12288 | SecurityProtocolType.Tls;
                string tl = targetLang == "zh_CN" ? "zh-CN" : (targetLang == "zh_TW" ? "zh-TW" : targetLang);
                string url = "https://translate.googleapis.com/translate_a/single?client=gtx&sl=en&tl=" + Uri.EscapeDataString(tl) + "&dt=t&q=" + Uri.EscapeDataString(ProtectBrandTerms(text));
                var req = (HttpWebRequest)WebRequest.Create(url);
                req.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64)";
                req.Timeout = 10000;
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8)) {
                    string json = sr.ReadToEnd();
                    var sb = new StringBuilder();
                    string mainBlock = ExtractJsonMainArray(json);
                    int idx = 0;
                    while ((idx = mainBlock.IndexOf("[\"", idx)) != -1) {
                        int start = idx + 2, end = start;
                        while (end < mainBlock.Length) {
                            if (mainBlock[end] == '"' && (end == start || mainBlock[end - 1] != '\\' || (end >= start + 2 && mainBlock[end - 2] == '\\'))) break;
                            end++;
                        }
                        if (end > start && end + 3 <= mainBlock.Length && mainBlock.Substring(end, 3) == "\",\"") {
                            string part = UnescapeJsonStr(mainBlock.Substring(start, end - start));
                            if (!Regex.IsMatch(part.Trim(), "^[0-9a-f]{32}$", RegexOptions.IgnoreCase))
                                sb.Append(part);
                        }
                        idx = end + 1;
                    }
                    string res = Regex.Replace(RestoreBrandTerms(sb.ToString().Trim()), @"\b[0-9a-f]{32}\b", "", RegexOptions.IgnoreCase).Trim();
                    return string.IsNullOrEmpty(res) ? "" : res;
                }
            } catch { return ""; }
        }
        private static string UnescapeJsonStr(string s) {
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++) {
                if (s[i] == '\\' && i + 1 < s.Length) {
                    char n = s[++i];
                    if (n == 'n') sb.Append('\n');
                    else if (n == 'r') sb.Append('\r');
                    else if (n == 't') sb.Append('\t');
                    else if (n == '"' || n == '\\' || n == '/') sb.Append(n);
                    else if (n == 'u' && i + 4 < s.Length) {
                        int code;
                        if (int.TryParse(s.Substring(i + 1, 4), System.Globalization.NumberStyles.HexNumber, null, out code)) { sb.Append((char)code); i += 4; }
                    } else sb.Append(n);
                } else sb.Append(s[i]);
            }
            return sb.ToString();
        }
                public static Dictionary<int, string> ParseNumberedBatches(string fullText) {
            var map = new Dictionary<int, string>();
            var matches = Regex.Matches(fullText ?? "", @"\[\s*(?:#|\u2116|No\.?)?\s*(\d+)\s*\]\s*([\s\S]*?)(?=\s*\[\s*(?:#|\u2116|No\.?)?\s*\d+\s*\]|$)", RegexOptions.IgnoreCase);
            foreach (Match m in matches) {
                var gs = m.Groups.Cast<System.Text.RegularExpressions.Group>().ToArray();
                int id;
                if (gs.Length >= 3 && int.TryParse(gs.ElementAt(1).Value, out id)) {
                    string tx = RestoreBrandTerms(gs.ElementAt(2).Value.Trim());
                    if (!string.IsNullOrEmpty(tx)) map[id] = tx;
                }
            }
            return map;
        }

        public static Dictionary<int, string> TranslateBatchGoogle(Dictionary<int, string> batch, string targetLang, bool isUiContext = false) {
            var result = new Dictionary<int, string>();
            if (batch == null || batch.Count == 0 || string.IsNullOrEmpty(targetLang) || targetLang == "en") return result;
            var vars = new List<string>();
            Func<string, string> maskVars = s => Regex.Replace(s ?? "", @"%[A-Za-z0-9_]+%|\{\d+\}", m => {
                int id = vars.IndexOf(m.Value);
                if (id < 0) { id = vars.Count; vars.Add(m.Value); }
                return "__V" + id + "__";
            });
            Func<string, string> unmaskVars = s => Regex.Replace(s ?? "", @"_{1,2}\s*V\s*(\d+)\s*_{1,2}", m => {
                int id;
                return (int.TryParse(m.Groups[1].Value, out id) && id >= 0 && id < vars.Count) ? vars[id] : m.Value;
            }, RegexOptions.IgnoreCase);

            var sb = new StringBuilder();
            sb.Append((char)91).Append("0").Append((char)93).Append(" ");
            sb.AppendLine(isUiContext
                ? "(Windows desktop application UI buttons and tooltips)"
                : "(Sandboxie Windows sandbox software configuration directive documentation)");

            foreach (var kv in batch) {
                string val = maskVars(kv.Value ?? "");
                sb.Append((char)91).Append(kv.Key).Append((char)93).Append(" ").AppendLine(val);
            }

            string rawTranslated = TranslateGoogle(sb.ToString().Trim(), targetLang);
            if (!string.IsNullOrEmpty(rawTranslated)) {
                var parsed = ParseNumberedBatches(rawTranslated);
                foreach (var kv in parsed) {
                    if (batch.ContainsKey(kv.Key) && !string.IsNullOrEmpty(kv.Value)) {
                        string clean = Regex.Replace(kv.Value, @"\{[^}]*\}", "").Trim();
                        result[kv.Key] = unmaskVars(clean);
                    }
                }
            }
            foreach (var kv in batch) {
                if (!result.ContainsKey(kv.Key)) {
                    string single = TranslateGoogle(maskVars(kv.Value), targetLang);
                    if (!string.IsNullOrEmpty(single)) result[kv.Key] = unmaskVars(single);
                    Thread.Sleep(150);
                }
            }
            return result;
        }
    }

    public class RefTabControl : UserControl {
        TextBox tbSearch;
        ComboBox cbType, cbCat, cbSort, cbCtx, cbMeta;
        Button btnGitHub, btnOpen, btnSaveAs, btnTransAll, btnFilter, btnNavBack;
        Label lblCount;
        class RefNavState {
            public string Search;
            public string Meta;
            public int TopIndex;
        }
        Stack<RefNavState> navHistory = new Stack<RefNavState>();

        class CardEntry {
            public RefItem Item;
            public List<System.String> UsedIn;
            public int Height;
        }
        SmoothCardList lstCards;
        List<CardEntry> cardEntries = new List<CardEntry>();
        bool isTranslating = false;
        bool isRestoringScroll = false;
        string lastSearchQuery = "";
        System.Windows.Forms.Timer searchTimer;

        public Action<RefItem> OnSendToEditor;
        public Action<string, string> OnJumpToSectionKey;
        public Action OnFavoritesChanged;
        public Action OnDescriptionsTranslated;

        public RefTabControl() {
            BackColor = Theme.BgMain;
            Dock = DockStyle.Fill;

            var topBar = new Panel { Dock = DockStyle.Top, Height = 50, BackColor = Theme.BgInput, Padding = new Padding(3, 2, 3, 2) };
            var row1 = new Panel { Dock = DockStyle.Top, Height = 26 };

            tbSearch = new TextBox { Width = 240, BackColor = Theme.BgCard, ForeColor = Theme.TextMain, Font = Theme.FontUi, BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 4, 6, 0) };
            Theme.CenterTextBox(tbSearch, Theme.CtrlH, () => {
                if (searchTimer != null) searchTimer.Stop();
                lastSearchQuery = "";
                AppState.RefScroll = 0;
                RenderCards();
            });
            searchTimer = new System.Windows.Forms.Timer { Interval = 180 };
            searchTimer.Tick += (s, e) => {
                searchTimer.Stop();
                string curQ = tbSearch.Text.Trim();
                if (!string.Equals(curQ, lastSearchQuery, StringComparison.Ordinal)) {
                    lastSearchQuery = curQ;
                    AppState.RefScroll = 0;
                }
                RenderCards();
            };
            tbSearch.TextChanged += (s, e) => { searchTimer.Stop(); searchTimer.Start(); };

            cbType = MakeCombo(260);
            cbType.SelectedIndexChanged += (s, e) => {
                string next = cbType.SelectedIndex == 1 ? "a" : (cbType.SelectedIndex == 2 ? "t" : "s");
                if (AppState.FilterType != next) { AppState.FilterType = next; AppState.RefScroll = 0; AppState.SaveConfig(); }
                RenderCards();
            };

            cbCat = MakeCombo(260);
            cbCat.SelectedIndexChanged += (s, e) => {
                string next = cbCat.SelectedIndex > 0 ? cbCat.SelectedItem.ToString() : "";
                if (AppState.FilterCat != next) { AppState.FilterCat = next; AppState.RefScroll = 0; AppState.SaveConfig(); }
                RenderCards();
            };

            cbCtx = MakeCombo(260);
            cbCtx.SelectedIndexChanged += (s, e) => {
                string next = cbCtx.SelectedIndex > 0 ? cbCtx.SelectedItem.ToString() : "";
                if (AppState.FilterCtx != next) { AppState.FilterCtx = next; AppState.RefScroll = 0; AppState.SaveConfig(); }
                RenderCards();
            };

            cbMeta = MakeCombo(260);
            cbMeta.SelectedIndexChanged += (s, e) => {
                string[] codes = { "", "req", "used", "ver", "rem", "srv" };
                string next = Theme.At(codes, cbMeta.SelectedIndex);
                if (AppState.FilterMeta != next) { AppState.FilterMeta = next; AppState.RefScroll = 0; AppState.SaveConfig(); }
                RenderCards();
            };

            cbSort = MakeCombo(260);
            cbSort.SelectedIndexChanged += (s, e) => {
                string[] codes = { "def", "az", "za", "ver_new", "ver_old" };
                string next = Theme.At(codes, cbSort.SelectedIndex);
                if (AppState.SortOrder != next) { AppState.SortOrder = next; AppState.RefScroll = 0; AppState.SaveConfig(); }
                RenderCards();
            };

            btnNavBack = MakeBtn("", Theme.AccentBlue, 26, "arrowBack");
            btnNavBack.Visible = false;
            btnNavBack.Click += (s, e) => NavigateBack();

            btnFilter = MakeBtn("", Theme.BgHover, 26, "funnel");
            btnFilter.Click += (s, e) => ShowFilterDialog();

            btnOpen = MakeBtn("", Theme.BgHover, 26, "folder");
            btnOpen.Click += (s, e) => {
                using (var dlg = new OpenFileDialog { Filter = "INI files (*.ini)|*.ini|All files (*.*)|*.*", InitialDirectory = AppState.ActiveDir }) {
                    if (dlg.ShowDialog() == DialogResult.OK) {
                        string txt = AppState.ReadTextAuto(dlg.FileName);
                        File.WriteAllText(Path.Combine(AppState.ActiveDir, "SbieSettings.ini"), txt, Encoding.UTF8);
                        AppState.ParseSbieSettings(txt);
                        ReloadFilters();
                        RenderCards();
                    }
                }
            };

            btnSaveAs = MakeBtn("", Theme.BgHover, 26, "saveAs");
            btnSaveAs.Click += (s, e) => {
                string srcPath = Path.Combine(AppState.ActiveDir, "SbieSettings.ini");
                if (!File.Exists(srcPath)) return;
                using (var dlg = new SaveFileDialog { FileName = "SbieSettings.ini", Filter = "INI files (*.ini)|*.ini|All files (*.*)|*.*" }) {
                    if (dlg.ShowDialog() == DialogResult.OK) File.Copy(srcPath, dlg.FileName, true);
                }
            };

            btnGitHub = MakeBtn("", Theme.AccentGreen, 26, "refresh");
            btnGitHub.Click += (s, e) => SyncFromGitHub(true);

            row1.Controls.AddRange(new Control[] { btnNavBack, tbSearch, btnFilter, btnOpen, btnSaveAs, btnGitHub });
            Action layoutRefRow1 = () => {
                int w = row1.ClientSize.Width;
                if (w < 100) return;
                bool hasBack = navHistory.Count > 0;
                if (btnNavBack.Visible != hasBack) btnNavBack.Visible = hasBack;
                bool hasDlgFilter = (cbType.SelectedIndex > 0) || (cbCat.SelectedIndex > 0) || (cbCtx.SelectedIndex > 0) || (cbMeta.SelectedIndex > 0) || (cbSort.SelectedIndex > 0);
                btnFilter.BackColor = hasDlgFilter ? Theme.AccentBlue : Theme.BgHover;
                int btnsCount = hasBack ? 5 : 4;
                int btnsW = btnsCount * 26 + (btnsCount - 1) * Theme.Gap;
                int sw = Math.Max(120, w - btnsW - Theme.Gap);
                int x = 0;
                Action<Control, int> place = (c, cw) => { Control t = (c is TextBox && c.Parent is Panel && c.Parent != row1) ? c.Parent : c; t.Left = x; t.Width = cw; t.Top = 0; x += cw + Theme.Gap; };
                if (hasBack) place(btnNavBack, 26);
                place(tbSearch, sw);
                place(btnFilter, 26);
                place(btnOpen, 26);
                place(btnSaveAs, 26);
                btnGitHub.Left = w - 26; btnGitHub.Width = 26; btnGitHub.Top = 0;
            };
            row1.Resize += (s, e) => layoutRefRow1();
            tbSearch.TextChanged += (s, e) => layoutRefRow1();
            cbType.SelectedIndexChanged += (s, e) => layoutRefRow1();
            cbCat.SelectedIndexChanged += (s, e) => layoutRefRow1();
            cbCtx.SelectedIndexChanged += (s, e) => layoutRefRow1();
            cbMeta.SelectedIndexChanged += (s, e) => layoutRefRow1();
            cbSort.SelectedIndexChanged += (s, e) => layoutRefRow1();

            var row2 = new Panel { Dock = DockStyle.Bottom, Height = 20 };
            lblCount = new Label { Dock = DockStyle.Left, AutoSize = true, ForeColor = Theme.TextSub, Font = Theme.FontSmall, TextAlign = ContentAlignment.MiddleLeft };
            btnTransAll = MakeBtn("Translate all", Theme.AccentGreen, 140);
            btnTransAll.Dock = DockStyle.Right;
            btnTransAll.Height = 24;
            btnTransAll.Visible = false;
            btnTransAll.Click += (s, e) => ToggleBatchTranslate();

            row2.Controls.Add(lblCount);
            row2.Controls.Add(btnTransAll);

            topBar.Controls.Add(row1);
            topBar.Controls.Add(row2);

            var topGap = new Panel { Dock = DockStyle.Top, Height = 3, BackColor = Theme.BgMain };

            lstCards = new SmoothCardList { Dock = DockStyle.Fill, BackColor = Theme.BgMain };
            lstCards.VScroll.ValueChanged += (s, e) => {
                if (!isRestoringScroll && lstCards.Visible && lstCards.ClientSize.Height > 50)
                    AppState.RefScroll = lstCards.ScrollY;
            };
            lstCards.VisibleChanged += (s, e) => {
                if (lstCards.Visible && AppState.RefScroll > 0)
                    BeginInvoke((Action)(() => RestoreScroll()));
            };
            lstCards.GetCount = () => cardEntries.Count;
            lstCards.MeasureItemHeight = (idx, w) => MeasureCardHeight(cardEntries[idx], w) + (idx == 0 ? 3 : 0);
            lstCards.DrawItemEx = (g, idx, rect, hits) => {
                var rawBounds = rect;
                if (idx == 0) {
                    g.FillRectangle(Theme.GetBgBrush(), new Rectangle(rect.X, rect.Y, rect.Width, 3));
                    rect = new Rectangle(rect.X, rect.Y + 3, rect.Width, rect.Height - 3);
                }
                DrawCardItem(g, cardEntries[idx], rect, rawBounds, hits);
            };
            Controls.Add(lstCards);
            Controls.Add(topGap);
            Controls.Add(topBar);
        }

        private ComboBox MakeCombo(int w) {
            var cb = Theme.Combo(w);
            cb.Margin = new Padding(0, 3, 6, 0);
            return cb;
        }
        private FlatBtn MakeBtn(string txt, Color bg, int w, string iconName = "") { return Theme.Btn(txt, bg, w, iconName, new Padding(0, 3, 6, 0)); }
        public void FocusSearch() { if (tbSearch != null && !tbSearch.IsDisposed) { tbSearch.Focus(); tbSearch.SelectAll(); } }
        private void SafeInvoke(Action act) { Theme.SafeInvoke(this, act); }
        public void JumpToSuperseded(string targetName) {            if (string.IsNullOrWhiteSpace(targetName)) return;
            string cleanTarget = targetName.Split(',').First().Trim();
            navHistory.Push(new RefNavState {
                Search = tbSearch.Text,
                Meta = AppState.FilterMeta,
                TopIndex = Math.Max(0, lstCards.TopIndex)
            });
            if (AppState.FilterMeta == "rem") {
                AppState.FilterMeta = "";
                if (cbMeta.Items.Count > 0) cbMeta.SelectedIndex = 0;
            }
            tbSearch.Text = cleanTarget;
            if (searchTimer != null) searchTimer.Stop();
            RenderCards();
            int exactIdx = cardEntries.FindIndex(ce => ce.Item.Name.Equals(cleanTarget, StringComparison.OrdinalIgnoreCase));
if (exactIdx >= 0 && exactIdx < cardEntries.Count) lstCards.TopIndex = exactIdx;
else if (cardEntries.Count > 0) lstCards.TopIndex = 0;
}
private void NavigateBack() {
if (navHistory.Count == 0) return;
var prev = navHistory.Pop();
AppState.FilterMeta = prev.Meta ?? "";
string[] metaCodes = { "", "req", "used", "ver", "rem", "srv" };
int mIdx = Array.IndexOf(metaCodes, AppState.FilterMeta);
if (mIdx >= 0 && mIdx < cbMeta.Items.Count) cbMeta.SelectedIndex = mIdx;
tbSearch.Text = prev.Search ?? "";
if (searchTimer != null) searchTimer.Stop();
RenderCards();
if (cardEntries.Count > 0)
lstCards.TopIndex = Math.Max(0, Math.Min(cardEntries.Count - 1, prev.TopIndex));
}
public void SearchAndFocus(string key) {
if (string.IsNullOrEmpty(key)) return;
cbType.SelectedIndex = 1;
cbCat.SelectedIndex = 0;
cbCtx.SelectedIndex = 0;
cbMeta.SelectedIndex = 0;
tbSearch.Text = key;
if (searchTimer != null) searchTimer.Stop();
RenderCards();
if (cardEntries.Count > 0) lstCards.TopIndex = 0;
}

        public void RestoreScroll() {
            if (AppState.RefScroll <= 0 || lstCards == null || !lstCards.Visible || lstCards.ClientSize.Height <= 50) return;
            isRestoringScroll = true;
            try {
                lstCards.RebuildLayout(false);
                lstCards.ScrollY = AppState.RefScroll;
            } finally {
                isRestoringScroll = false;
            }
        }

        public void ApplyUiLanguage() {
            Theme.SetTip(btnNavBack, AppState.T("navBackTip"));
            Theme.SetTip(btnFilter, AppState.T("fltBtnTip"));
            Theme.SetTip(btnOpen, AppState.T("openBtn"));
            Theme.SetTip(btnSaveAs, AppState.T("saveAsBtn"));
            Theme.SetTip(btnGitHub, AppState.T("updGhBtn"));
            Theme.SetTip(tbSearch, AppState.T("searchRefPh"));
            WinApi.SetCue(tbSearch, AppState.T("search"));

            cbType.Items.Clear();
            cbType.Items.AddRange(new object[] { AppState.T("params"), AppState.T("all"), AppState.T("tpls") });
            cbType.SelectedIndex = AppState.FilterType == "a" ? 1 : (AppState.FilterType == "t" ? 2 : 0);

            string[] metaCodes = { "", "req", "used", "ver", "rem", "srv" };
            int mIdx = Array.IndexOf(metaCodes, AppState.FilterMeta ?? "");
            cbMeta.Items.Clear();
            cbMeta.Items.AddRange(new object[] {
                AppState.T("fltMetaAll"), AppState.T("fltMetaReq"), AppState.T("fltMetaUsed"),
                AppState.T("fltMetaVer"), AppState.T("fltMetaRem"), AppState.T("fltMetaSrv")
            });
            cbMeta.SelectedIndex = mIdx >= 0 ? mIdx : 0;

            string[] sortCodes = { "def", "az", "za", "ver_new", "ver_old" };
            int sIdx = Array.IndexOf(sortCodes, AppState.SortOrder ?? "def");
            cbSort.Items.Clear();
            cbSort.Items.AddRange(new object[] {
                AppState.T("fltSortDef"), AppState.T("fltSortAz"), AppState.T("fltSortZa"),
                AppState.T("fltSortVerNew"), AppState.T("fltSortVerOld")
            });
            cbSort.SelectedIndex = sIdx >= 0 ? sIdx : 0;

            UpdateTransBtnState();
        }

        private void ShowFilterDialog() {
            using (var dlg = Theme.Dialog(AppState.T("fltDlgTitle"), 360, 345)) {                var host = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14) };
                string[] labels = {
                    AppState.T("fltTypeLbl"), AppState.T("fltCatLbl"), AppState.T("fltCtxLbl"),
                    AppState.T("fltMetaLbl"), AppState.T("fltSortLbl")
                };
                ComboBox[] combos = { cbType, cbCat, cbCtx, cbMeta, cbSort };
                int y = 12;
                for (int i = 0; i < combos.Length; i++) {
                    var lbl = new Label { Text = labels[i], Left = 14, Top = y, AutoSize = true, ForeColor = Theme.TextSub, Font = Theme.FontSmall };
                    host.Controls.Add(lbl);
                    y += 18;
                    combos[i].Left = 14; combos[i].Top = y; combos[i].Width = 316;
                    host.Controls.Add(combos[i]);
                    y += 32;
                }
                var btnResetDlg = MakeBtn(AppState.T("fltResetBtn"), Theme.AccentRed, 110);
                btnResetDlg.Left = 14; btnResetDlg.Top = y + 6;
                btnResetDlg.Click += (s, e) => {
                    cbType.SelectedIndex = 0; cbCat.SelectedIndex = 0;
                    cbCtx.SelectedIndex = 0; cbMeta.SelectedIndex = 0; cbSort.SelectedIndex = 0;
                };
                var btnDone = MakeBtn(AppState.T("fltCloseBtn"), Theme.AccentGreen, 110);
                btnDone.Left = 220; btnDone.Top = y + 6; btnDone.DialogResult = DialogResult.OK;
                host.Controls.Add(btnResetDlg);
                host.Controls.Add(btnDone);
                dlg.Controls.Add(host);
                dlg.AcceptButton = btnDone;
                dlg.ShowDialog(this);
                host.Controls.Clear();
            }
        }

        public void ReloadFilters() {
            var cats = new SortedSet<System.String>(StringComparer.OrdinalIgnoreCase);
            var ctxs = new SortedSet<System.String>(StringComparer.OrdinalIgnoreCase);
            foreach (var it in AppState.RefItems) {
                foreach (var c in it.CatLabels) cats.Add(c);
                foreach (var x in it.CtxLabels) ctxs.Add(x);
            }
            cbCat.Items.Clear();
cbCat.Items.Add(AppState.T("allCats"));
foreach (var c in cats) cbCat.Items.Add(c);
cbCat.SelectedIndex = !string.IsNullOrEmpty(AppState.FilterCat) && cbCat.Items.Contains(AppState.FilterCat) ? cbCat.Items.IndexOf(AppState.FilterCat) : 0;
cbCtx.Items.Clear();
cbCtx.Items.Add(AppState.T("fltAllCtx"));
foreach (var x in ctxs) cbCtx.Items.Add(x);
cbCtx.SelectedIndex = !string.IsNullOrEmpty(AppState.FilterCtx) && cbCtx.Items.Contains(AppState.FilterCtx) ? cbCtx.Items.IndexOf(AppState.FilterCtx) : 0;
}
private long ParseVerWeight(string v) {
if (string.IsNullOrEmpty(v)) return 0;
var parts = System.Text.RegularExpressions.Regex.Replace(v, "^[^0-9]+", "").Split('.');
long p0 = 0, p1 = 0, p2 = 0;
long.TryParse(Theme.At(parts, 0), out p0);
long.TryParse(Theme.At(parts, 1), out p1);
long.TryParse(Theme.At(parts, 2), out p2);
return p0 * 1000000L + p1 * 1000L + p2;
}
public void RenderCards() {
var usedMap = new Dictionary<string, List<System.String>>(StringComparer.OrdinalIgnoreCase);
foreach (var sec in AppState.EdSections) {
if (sec.Name.Equals("Header", StringComparison.OrdinalIgnoreCase)) continue;
foreach (var r in sec.Rows) {
if (!r.IsRaw && !r.Commented && !string.IsNullOrEmpty(r.Key)) {
List<System.String> list;
if (!usedMap.TryGetValue(r.Key, out list)) { list = new List<System.String>(); usedMap[r.Key] = list; }
if (!list.Contains(sec.Name)) list.Add(sec.Name);
}
}
}
string q = tbSearch.Text.Trim().ToLowerInvariant();
string mt = AppState.FilterMeta;
var valid = AppState.RefItems.Where(it => mt == "srv" ? it.IsService : !it.IsService).ToList();
var filtered = valid.Where(it => {
if (mt != "srv") {
if (AppState.FilterType == "s" && it.IsTemplate) return false;
if (AppState.FilterType == "t" && !it.IsTemplate) return false;
}
if (!string.IsNullOrEmpty(AppState.FilterCat) && !it.CatLabels.Contains(AppState.FilterCat)) return false;
if (!string.IsNullOrEmpty(AppState.FilterCtx) && !it.CtxLabels.Contains(AppState.FilterCtx)) return false;
if (mt == "req" && string.IsNullOrEmpty(it.ReqText)) return false;
if (mt == "used" && !usedMap.ContainsKey(it.Name)) return false;
if (mt == "ver" && string.IsNullOrEmpty(it.AddedVersion) && string.IsNullOrEmpty(it.ReAddedVersion) && string.IsNullOrEmpty(it.RenamedVersion)) return false;
if (mt == "rem" && (string.IsNullOrEmpty(it.RemovedVersion) || !string.IsNullOrEmpty(it.ReAddedVersion))) return false;
if (!string.IsNullOrEmpty(q)) {
return it.Name.ToLowerInvariant().Contains(q) || it.DescText.ToLowerInvariant().Contains(q) || it.SyntaxText.ToLowerInvariant().Contains(q);
}
return true;
}).ToList();
if (AppState.SortOrder == "az") filtered.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
else if (AppState.SortOrder == "za") filtered.Sort((a, b) => string.Compare(b.Name, a.Name, StringComparison.OrdinalIgnoreCase));
else if (AppState.SortOrder == "ver_new" || AppState.SortOrder == "ver_old") {
filtered.Sort((a, b) => {
long va = ParseVerWeight(!string.IsNullOrEmpty(a.ReAddedVersion) ? a.ReAddedVersion : (!string.IsNullOrEmpty(a.AddedVersion) ? a.AddedVersion : a.RenamedVersion));
long vb = ParseVerWeight(!string.IsNullOrEmpty(b.ReAddedVersion) ? b.ReAddedVersion : (!string.IsNullOrEmpty(b.AddedVersion) ? b.AddedVersion : b.RenamedVersion));
if (va == 0 && vb == 0) return 0;
if (va == 0) return 1;
if (vb == 0) return -1;
return AppState.SortOrder == "ver_new" ? vb.CompareTo(va) : va.CompareTo(vb);
});
}
lblCount.Text = AppState.T("shown") + " " + filtered.Count + " " + AppState.T("of") + " " + valid.Count + (string.IsNullOrEmpty(AppState.RefVer) ? "" : " | " + AppState.RefVer);
UpdateTransBtnState();
            cardEntries.Clear();
            foreach (var it in filtered) {
                List<System.String> uList;
                usedMap.TryGetValue(it.Name, out uList);
                cardEntries.Add(new CardEntry { Item = it, UsedIn = uList });
            }
            isRestoringScroll = true;
            try {
                lstCards.RebuildLayout(false);
                if (AppState.RefScroll > 0 && lstCards.IsHandleCreated && lstCards.ClientSize.Height > 50)
                    lstCards.ScrollY = AppState.RefScroll;
            } finally {
                isRestoringScroll = false;
            }
        }
        private int MeasureCardHeight(CardEntry ce, int totalW) {
            var it = ce.Item;
            int innerW = totalW - 18;
            int y = 30;
            if (!string.IsNullOrEmpty(it.SyntaxText)) {
                y += TextRenderer.MeasureText(it.SyntaxText, Theme.FontMono, new Size(innerW - 16, 0), TextFormatFlags.WordBreak).Height + 12;
            }
            if (!string.IsNullOrEmpty(it.DescText)) {
                y += TextRenderer.MeasureText(it.DescText, Theme.FontUi, new Size(innerW, 0), TextFormatFlags.WordBreak).Height + 5;
            }
            string tplBody = GetTemplateBody(it);
            if (!string.IsNullOrEmpty(tplBody)) {
                y += TextRenderer.MeasureText(tplBody, Theme.FontMono, new Size(innerW - 16, 0), TextFormatFlags.WordBreak).Height + 12;
            }
            var allBadges = new List<string>();
            if (!string.IsNullOrEmpty(it.ReqText)) allBadges.Add(it.ReqText);
            if (!string.IsNullOrEmpty(it.TypeVal)) allBadges.Add(it.TypeVal);
            if (!string.IsNullOrEmpty(it.DefaultVal)) allBadges.Add(it.DefaultVal);
            if (!string.IsNullOrEmpty(it.ExampleVal)) allBadges.Add(it.ExampleVal);
            if (!string.IsNullOrEmpty(it.AddedVersion)) allBadges.Add("+v" + it.AddedVersion);
            if (!string.IsNullOrEmpty(it.RenamedVersion)) allBadges.Add("~v" + it.RenamedVersion);
            if (!string.IsNullOrEmpty(it.RemovedVersion)) allBadges.Add("-v" + it.RemovedVersion);
            if (!string.IsNullOrEmpty(it.SupersededBy)) allBadges.Add("-> " + it.SupersededBy);
            allBadges.AddRange(it.CtxLabels);
            allBadges.AddRange(it.CatLabels);
            if (ce.UsedIn != null) allBadges.AddRange(ce.UsedIn);

            if (allBadges.Count > 0) {
                int bx = 0, bRows = 1;
                foreach (var bTxt in allBadges) {
                    int bw = TextRenderer.MeasureText(bTxt, Theme.FontSmall).Width + 14;
                    if (bx + bw > innerW && bx > 0) { bx = 0; bRows++; }
                    bx += bw + Theme.Gap;
                }
                y += bRows * 23 - Theme.Gap;
            }
            ce.Height = Math.Max(56, y + 10);
            return ce.Height;
        }
        private static readonly HashSet<string> TplMetaKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
            "AddedVersion", "RemovedVersion", "ReAddedVersion", "RenamedVersion", "SupersededBy", "Category", "Context", "Requirements", "Syntax", "Description", "Default", "DefaultValue", "Example", "Type"
        };
        private string GetTemplateBody(RefItem it) {
            if (it.CachedTplBody != null) return it.CachedTplBody;
            if ((!it.IsTemplate && !it.IsService) || it.RawLines.Count == 0) { it.CachedTplBody = ""; return ""; }
            var bodyLines = it.RawLines.Where(ln => {
                int eq = ln.IndexOf('=');
                string kp = (eq > 0 ? ln.Substring(0, eq) : ln).Trim();
                return !TplMetaKeys.Contains(kp) && !kp.StartsWith("Description", StringComparison.OrdinalIgnoreCase) && !kp.StartsWith("Syntax", StringComparison.OrdinalIgnoreCase);
            }).ToList();
            it.CachedTplBody = bodyLines.Count > 0 ? string.Join("\n", bodyLines) : "";
            return it.CachedTplBody;
        }
        private void DrawCardItem(Graphics g, CardEntry ce, Rectangle bounds, Rectangle rawBounds, List<HitZone> hits) {
            var it = ce.Item;
            bool isRemoved = !string.IsNullOrEmpty(it.RemovedVersion) && string.IsNullOrEmpty(it.ReAddedVersion);
            Rectangle cardRect = Theme.DrawCardBg(g, bounds, isRemoved ? Color.FromArgb(145, 48, 22, 26) : Theme.BgCard, isRemoved ? (Color?)Color.FromArgb(180, 198, 40, 40) : null);
            int innerW = cardRect.Width - 10, x0 = cardRect.X + 6, y = cardRect.Y + 4;
            TextRenderer.DrawText(g, it.Name, Theme.FontTitle, new Point(x0, y + 2), isRemoved ? Color.FromArgb(215, 130, 130) : Theme.AccentOrange);
            Theme.DrawIconBtn(g, rawBounds, new Rectangle(cardRect.Right - 59, y, 26, 26), "plus", Theme.BgHover, Color.White, Theme.Border, AppState.T("addToCfg"), () => { if (OnSendToEditor != null) OnSendToEditor(it); }, hits);
            bool isFav = AppState.Favorites.Contains(it.Name);
            Theme.DrawIconBtn(g, rawBounds, new Rectangle(cardRect.Right - 30, y, 26, 26), "star", isFav ? Color.FromArgb(55, 46, 22) : Theme.BgInput, isFav ? Theme.AccentGold : Theme.TextSub, isFav ? Theme.AccentGold : Theme.Border, isFav ? AppState.T("favRemTip") : AppState.T("favAddTip"), () => {
                if (AppState.Favorites.Contains(it.Name)) AppState.Favorites.Remove(it.Name);
                else AppState.Favorites.Add(it.Name);
                AppState.SaveConfig();
                if (OnFavoritesChanged != null) OnFavoritesChanged();
                lstCards.Invalidate();
            }, hits);            y += 28;
            if (!string.IsNullOrEmpty(it.SyntaxText)) {
                Size szSyn = TextRenderer.MeasureText(it.SyntaxText, Theme.FontMono, new Size(innerW - 16, 0), TextFormatFlags.WordBreak);
                Rectangle rSyn = new Rectangle(x0, y, innerW, szSyn.Height + 8);
                g.FillRectangle(Theme.GetBrush(Theme.BgInput), rSyn);
                g.DrawRectangle(Theme.GetPen(Theme.BorderSubtle), rSyn);
                g.FillRectangle(Theme.GetBrush(Theme.AccentBlue), rSyn.X, rSyn.Y, 3, rSyn.Height);
                TextRenderer.DrawText(g, it.SyntaxText, Theme.FontMono, new Rectangle(rSyn.X + 8, rSyn.Y + 4, innerW - 16, szSyn.Height + 2), Theme.TextMain, TextFormatFlags.WordBreak);
                y += rSyn.Height + 4;
            }
            if (!string.IsNullOrEmpty(it.DescText)) {
                Size szDesc = TextRenderer.MeasureText(it.DescText, Theme.FontUi, new Size(innerW, 0), TextFormatFlags.WordBreak);
                Color dCol = !it.DescColor.IsEmpty ? it.DescColor : Theme.TextDesc;
                TextRenderer.DrawText(g, it.DescText, Theme.FontUi, new Rectangle(x0, y, innerW, szDesc.Height + 2), dCol, TextFormatFlags.WordBreak);
                y += szDesc.Height + 5;
            }
            string tplBody = GetTemplateBody(it);
            if (!string.IsNullOrEmpty(tplBody)) {
                Size szTpl = TextRenderer.MeasureText(tplBody, Theme.FontMono, new Size(innerW - 16, 0), TextFormatFlags.WordBreak);
                Rectangle rTpl = new Rectangle(x0, y, innerW, szTpl.Height + 12);
                g.FillRectangle(Theme.GetBrush(Theme.BgInput), rTpl);
                g.FillRectangle(Theme.GetBrush(Theme.AccentBlueText), rTpl.X, rTpl.Y, 3, rTpl.Height);
                TextRenderer.DrawText(g, tplBody, Theme.FontMono, new Rectangle(rTpl.X + 10, rTpl.Y + 6, innerW - 18, szTpl.Height + 4), Theme.TextDesc, TextFormatFlags.WordBreak);
                y += rTpl.Height + 6;
            }
            int tx = x0;
            Action<string, string, Color, Color, Action> drawBadge = (txt, tip, bg, fg, clickAct) => {
                Size bsz = TextRenderer.MeasureText(txt, Theme.FontSmall);
                int bw = bsz.Width + 14;
                if (tx + bw > cardRect.Right - 6 && tx > x0) { tx = x0; y += 23; }
                Rectangle rb = new Rectangle(tx, y, bw, 20);
                g.FillRectangle(Theme.GetBrush(bg), rb);
                g.DrawRectangle(Theme.GetPen(Color.FromArgb(145, fg)), rb);
                TextRenderer.DrawText(g, txt, Theme.FontSmall, rb, fg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                if (!string.IsNullOrEmpty(tip) || clickAct != null)
                    hits.Add(new HitZone { Rect = new Rectangle(rb.X - rawBounds.X, rb.Y - rawBounds.Y, rb.Width, rb.Height), Tip = tip, OnClick = clickAct });                tx += bw + Theme.Gap;
            };
            if (!string.IsNullOrEmpty(it.ReqText))
                drawBadge(it.ReqText, AppState.T("badgeReqTip") + " " + it.ReqText, Color.FromArgb(62, 38, 22), Color.FromArgb(255, 167, 108), null);
            if (!string.IsNullOrEmpty(it.TypeVal))
                drawBadge(it.TypeVal, AppState.T("badgeTypeTip") + " " + it.TypeVal, Color.FromArgb(24, 48, 74), Color.FromArgb(116, 192, 252), null);
            if (!string.IsNullOrEmpty(it.DefaultVal))
                drawBadge(it.DefaultVal, AppState.T("badgeDefaultTip") + " " + it.DefaultVal, Color.FromArgb(25, 56, 38), Color.FromArgb(129, 212, 148), null);
            if (!string.IsNullOrEmpty(it.ExampleVal))
                drawBadge(it.ExampleVal, AppState.T("badgeExampleTip") + " " + it.ExampleVal, Color.FromArgb(22, 56, 66), Color.FromArgb(103, 232, 249), null);
            if (!string.IsNullOrEmpty(it.AddedVersion))
                drawBadge("+v" + it.AddedVersion, AppState.T("badgeAddedTip") + " v" + it.AddedVersion, Color.FromArgb(28, 60, 42), Color.FromArgb(134, 239, 172), null);
            if (!string.IsNullOrEmpty(it.RenamedVersion))
                drawBadge("~v" + it.RenamedVersion, AppState.T("badgeRenamedTip") + " v" + it.RenamedVersion, Color.FromArgb(64, 52, 20), Theme.AccentGold, null);
            if (!string.IsNullOrEmpty(it.RemovedVersion))
                drawBadge("-v" + it.RemovedVersion, AppState.T("badgeRemovedTip") + " v" + it.RemovedVersion, Color.FromArgb(68, 26, 30), Theme.AccentRedText, null);
            if (!string.IsNullOrEmpty(it.SupersededBy)) {
                string sup = it.SupersededBy;
                drawBadge("-> " + sup, AppState.T("badgeSupersededTip") + " " + sup, Color.FromArgb(20, 62, 54), Color.FromArgb(94, 234, 212), () => { JumpToSuperseded(sup); });
            }
            foreach (var x in it.CtxLabels)
                drawBadge(x, AppState.T("badgeCtxTip") + " " + x, Color.FromArgb(30, 44, 78), Color.FromArgb(147, 197, 253), null);
            foreach (var c in it.CatLabels)
                drawBadge(c, AppState.T("badgeCatTip") + " " + c, Color.FromArgb(46, 34, 68), Color.FromArgb(216, 180, 254), null);            if (ce.UsedIn != null && ce.UsedIn.Count > 0) {
                foreach (var secName in ce.UsedIn) {
string capSec = secName, capKey = it.Name;
drawBadge(secName, AppState.T("badgeUsedInTip") + " [" + secName + "]", Color.FromArgb(24, 64, 38), Color.FromArgb(110, 231, 183), () => {
if (OnJumpToSectionKey != null) OnJumpToSectionKey(capSec, capKey);
});
}
}
        }

        public void SyncFromGitHub(bool notify) {
            btnGitHub.Enabled = false;
            ThreadPool.QueueUserWorkItem(_ => {
                try {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)12288 | SecurityProtocolType.Tls;
                    string url = "https://raw.githubusercontent.com/sandboxie-plus/Sandboxie/master/Sandboxie/install/SbieSettings.ini?t=" + DateTime.Now.Ticks;
                    using (var wc = new WebClient { Encoding = Encoding.UTF8 }) {
                        wc.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64)");
                        string txt = wc.DownloadString(url);
                        if (!string.IsNullOrEmpty(txt) && txt.Length > 200) {
                            var oldNames = new HashSet<string>(AppState.RefItems.Select(x => x.Name), StringComparer.OrdinalIgnoreCase);
                            File.WriteAllText(Path.Combine(AppState.ActiveDir, "SbieSettings.ini"), txt, Encoding.UTF8);
                            SafeInvoke(() => {
                                AppState.ParseSbieSettings(txt);
                                var newNames = new HashSet<string>(AppState.RefItems.Select(x => x.Name), StringComparer.OrdinalIgnoreCase);
                                int added = newNames.Count(n => !oldNames.Contains(n)), removed = oldNames.Count(o => !newNames.Contains(o));
                                ReloadFilters();
                                RenderCards();
                                btnGitHub.Enabled = true;
                                if (notify && oldNames.Count > 0)
                                    MessageBox.Show(AppState.T("diffSummaryTitle") + "\n" + AppState.T("diffAdded") + added + "\n" + AppState.T("diffRemoved") + removed, "SbieSE");
                            });
                            return;
                        }
                    }
                } catch (Exception ex) {
                    if (notify) SafeInvoke(() => MessageBox.Show("GitHub sync error:\n" + ex.Message, "SbieSE"));
                }
                SafeInvoke(() => { btnGitHub.Enabled = true; });
            });
        }public void UpdateTransBtnState() {
if (AppState.CurLang == "en" || AppState.RefItems.Count == 0) {
btnTransAll.Visible = false;
return;
}
var missing = AppState.RefItems.Where(it => !it.IsService && (
    (!it.HasNativeDesc && !string.IsNullOrEmpty(it.DescText) && !AppState.DescCache.ContainsKey(it.Name)) ||
    (!it.HasNativeSyntax && !string.IsNullOrEmpty(it.SyntaxText) && it.SyntaxText.IndexOf('\n') >= 0 && !AppState.SyntaxCache.ContainsKey(it.Name))
)).ToList();
btnTransAll.Visible = missing.Count > 0 || isTranslating;
btnTransAll.BackColor = isTranslating ? Theme.AccentWarn : Theme.AccentGreen;
btnTransAll.Text = isTranslating ? AppState.T("trStopBtn") : (AppState.T("trAllBtn") + " (" + missing.Count + ")");
}
        private void ToggleBatchTranslate() {
            if (isTranslating) { isTranslating = false; UpdateTransBtnState(); return; }
            isTranslating = true;
            UpdateTransBtnState();
            string lang = AppState.CurLang;
            ThreadPool.QueueUserWorkItem(_ => {
                var descQueue = AppState.RefItems.Where(it => !it.IsService && !it.HasNativeDesc && !string.IsNullOrEmpty(it.DescText) && !AppState.DescCache.ContainsKey(it.Name)).ToList();
                const int batchSize = 15;
                for (int i = 0; i < descQueue.Count; i += batchSize) {
                    if (!isTranslating || AppState.CurLang != lang) break;
                    var chunk = descQueue.Skip(i).Take(batchSize).ToList();
                    var reqMap = new Dictionary<int, string>();
                    for (int j = 0; j < chunk.Count; j++) {
                        string enClean = AppState.CleanBBCode(chunk[j].Raw.ContainsKey("Description") ? chunk[j].Raw["Description"] : "", chunk[j].Name);
                        if (!string.IsNullOrEmpty(enClean)) reqMap[j + 1] = enClean;
                    }
                    var resMap = AppState.TranslateBatchGoogle(reqMap, lang);
                    for (int j = 0; j < chunk.Count; j++) {
                        string tr;
                        if (resMap.TryGetValue(j + 1, out tr) && !string.IsNullOrEmpty(tr)) {
                            AppState.DescCache[chunk[j].Name] = tr;
                            chunk[j].DescText = tr;
                        }
                    }
                    AppState.SaveLangIni(lang);
                    SafeInvoke(() => UpdateTransBtnState());
                    if (i + batchSize < descQueue.Count && isTranslating) Thread.Sleep(350);                }

                var synQueue = AppState.RefItems.Where(it => !it.IsService && !it.HasNativeSyntax && !string.IsNullOrEmpty(it.SyntaxText) && it.SyntaxText.IndexOf('\n') >= 0 && !AppState.SyntaxCache.ContainsKey(it.Name)).ToList();
                const int synBatchSize = 6;
                for (int i = 0; i < synQueue.Count; i += synBatchSize) {
                    if (!isTranslating || AppState.CurLang != lang) break;
                    var chunk = synQueue.Skip(i).Take(synBatchSize).ToList();
                    var reqMap = new Dictionary<int, string>();
                    var headers = new string[chunk.Count];
                    var tails = new string[chunk.Count];
                    for (int j = 0; j < chunk.Count; j++) {
                        string rawSyn = AppState.CleanBBCode(chunk[j].Raw.ContainsKey("Syntax") ? chunk[j].Raw["Syntax"] : "", chunk[j].Name);
                        var lines = rawSyn.Split('\n');
                        int bodyStart = 0;
                        if (lines.Length > 0 && lines[0].IndexOf('=') > 0 && lines[0].IndexOf(' ') < 0) {
                            headers[j] = lines[0];
                            bodyStart = 1;
                        }
                        int bodyEnd = lines.Length;
                        var tailList = new List<string>();
                        for (int k = bodyStart; k < lines.Length; k++) {
                            if (lines[k].TrimStart().StartsWith("Example:", StringComparison.OrdinalIgnoreCase)) {
                                bodyEnd = k;
                                for (int m = k; m < lines.Length; m++) tailList.Add(lines[m]);
                                break;
                            }
                        }
                        tails[j] = tailList.Count > 0 ? string.Join("\n", tailList) : "";
                        var bodyLines = lines.Skip(bodyStart).Take(Math.Max(0, bodyEnd - bodyStart)).ToList();
                        string bodyText = string.Join("\n", bodyLines).Trim();
                        if (!string.IsNullOrEmpty(bodyText)) reqMap[j + 1] = bodyText;
                    }
                    var resMap = AppState.TranslateBatchGoogle(reqMap, lang);
                    for (int j = 0; j < chunk.Count; j++) {
                        string tr;
                        if (resMap.TryGetValue(j + 1, out tr) && !string.IsNullOrEmpty(tr)) {
                            var parts = new List<string>();
                            if (!string.IsNullOrEmpty(headers[j])) parts.Add(headers[j]);
                            parts.Add(tr);
                            if (!string.IsNullOrEmpty(tails[j])) parts.Add(tails[j]);
                            string fullSyn = string.Join("\n", parts);
                            AppState.SyntaxCache[chunk[j].Name] = fullSyn;
                            chunk[j].SyntaxText = fullSyn;
                        }
                    }
                    AppState.SaveLangIni(lang);
                    SafeInvoke(() => UpdateTransBtnState());
                    if (i + synBatchSize < synQueue.Count && isTranslating) Thread.Sleep(400);
                }

                isTranslating = false;
                SafeInvoke(() => {
                    UpdateTransBtnState();
                    RenderCards();
                    if (OnDescriptionsTranslated != null) OnDescriptionsTranslated();
                });            });
        }    }

    public class FavTabControl : UserControl {
        SmoothCardList lstFav;
        FlatBtn btnSelAll, btnDeselAll, btnApply;
        public Action<List<string>, List<string>> OnApplyFavorites;
        public Action OnFavoritesChanged;
        public Action<string> OnOpenInRef;
        public FavTabControl() {
            BackColor = Theme.BgMain; Dock = DockStyle.Fill;
            var topBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 30, BackColor = Theme.BgInput, Padding = new Padding(3, 2, 3, 2) };
            btnSelAll = Theme.Btn("", Theme.BgHover, 26, "selAll");
            btnDeselAll = Theme.Btn("", Theme.BgHover, 26, "deselAll");
            btnApply = Theme.Btn("", Theme.AccentGreen, 26, "sendTo");
            btnSelAll.Click += (s, e) => { foreach (var f in AppState.Favorites) AppState.FavSelected.Add(f); lstFav.Invalidate(); };
            btnDeselAll.Click += (s, e) => { AppState.FavSelected.Clear(); lstFav.Invalidate(); };
            btnApply.Click += (s, e) => ApplySelectedDialog();
            topBar.Controls.AddRange(new Control[] { btnSelAll, btnDeselAll, btnApply });

            lstFav = new SmoothCardList { Dock = DockStyle.Fill, BackColor = Theme.BgMain };
            lstFav.Resize += (s, e) => lstFav.EndEdit();
            lstFav.GetCount = () => Math.Max(1, AppState.Favorites.Count);
            lstFav.MeasureItemHeight = (idx, w) => MeasureFavHeight(idx, w) + (idx == 0 ? 3 : 0);
            lstFav.DrawItemEx = (g, idx, rect, hits) => {
                var rawBounds = rect;
                if (idx == 0) {
                    g.FillRectangle(Theme.GetBgBrush(), new Rectangle(rect.X, rect.Y, rect.Width, 3));
                    rect = new Rectangle(rect.X, rect.Y + 3, rect.Width, rect.Height - 3);
                }
                DrawFavCard(g, idx, rect, rawBounds, hits);
            };
            Controls.Add(lstFav); Controls.Add(topBar);
        }
        public void ApplyUiLanguage() {
            Theme.SetTip(btnSelAll, AppState.T("favSelAll"));
            Theme.SetTip(btnDeselAll, AppState.T("favDeselAll"));
            Theme.SetTip(btnApply, AppState.T("favApply"));
        }private int MeasureFavHeight(int idx, int totalW) {
if (AppState.Favorites.Count == 0) return 40;
if (idx < 0 || idx >= AppState.Favorites.Count) return 37;
string name = AppState.Favorites[idx];
RefItem it; AppState.RefMap.TryGetValue(name, out it);
string descStr = it != null ? (it.DescText ?? "") : "";
int dw = Math.Max(200, totalW - 18);
int h = 34;
if (!string.IsNullOrEmpty(descStr)) {
h += TextRenderer.MeasureText(descStr, Theme.FontSmall, new Size(dw, 0), TextFormatFlags.WordBreak).Height + 5;
}
return h + Theme.Gap;
}
private void DrawFavCard(Graphics g, int idx, Rectangle bounds, Rectangle rawBounds, List<HitZone> hits) {
if (AppState.Favorites.Count == 0) {
g.FillRectangle(Theme.GetBgBrush(), bounds);
TextRenderer.DrawText(g, AppState.T("favEmpty"), Theme.FontUi, new Rectangle(bounds.X + 8, bounds.Y + 6, bounds.Width - 16, bounds.Height - 8), Theme.TextSub, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
return;
}
if (idx < 0 || idx >= AppState.Favorites.Count) return;
string name = AppState.Favorites[idx];
RefItem it; AppState.RefMap.TryGetValue(name, out it);
string descStr = it != null ? (it.DescText ?? "") : "";
Rectangle card = Theme.DrawCardBg(g, bounds);
int w = card.Width, x0 = card.X, y = card.Y;
bool isChk = AppState.FavSelected.Contains(name);
Rectangle rChk = new Rectangle(x0 + 6, y + 9, 16, 16);
g.FillRectangle(Theme.GetBrush(isChk ? Theme.AccentBlue : Theme.BgInput), rChk);
g.DrawRectangle(Theme.GetPen(isChk ? Theme.AccentBlue : Theme.Border), rChk);
if (isChk) g.DrawImageUnscaled(VectorIcons.Get("check", Color.White, 14), rChk.X + 1, rChk.Y + 1);
hits.Add(new HitZone { Rect = new Rectangle(rChk.X - rawBounds.X - 2, rChk.Y - rawBounds.Y - 2, rChk.Width + 4, rChk.Height + 4), OnClick = () => {
if (AppState.FavSelected.Contains(name)) AppState.FavSelected.Remove(name); else AppState.FavSelected.Add(name);
lstFav.Invalidate();
} });
int rightLimit = card.Right - 30 - Theme.Gap;
int desiredTitleW = TextRenderer.MeasureText(name, Theme.FontTitle).Width + 8;
int maxTitleW = Math.Max(120, Math.Min(280, w - 260));
int tw = Math.Max(120, Math.Min(desiredTitleW, maxTitleW));
Rectangle rLbl = new Rectangle(x0 + 26, y + 4, tw, 26);
TextRenderer.DrawText(g, name, Theme.FontTitle, rLbl, Theme.AccentOrange, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
hits.Add(new HitZone { Rect = new Rectangle(rLbl.X - rawBounds.X, rLbl.Y - rawBounds.Y, rLbl.Width, rLbl.Height), OnClick = () => { if (OnOpenInRef != null) OnOpenInRef(name); } });
int inLeft = rLbl.Right + 6;
int totW = Math.Max(120, rightLimit - inLeft);
int vw = Math.Max(55, (totW - Theme.Gap) / 2);
int nw = Math.Max(55, totW - Theme.Gap - vw);
string curVal; AppState.FavVals.TryGetValue(name, out curVal);
Rectangle rVal = new Rectangle(inLeft, y + 4, vw, 26);
g.FillRectangle(Theme.GetBrush(Theme.BgInput), rVal);
g.DrawRectangle(Theme.GetPen(Theme.Border), rVal);
string dispVal = string.IsNullOrEmpty(curVal) ? AppState.T("favValPh") : curVal;
Color colVal = string.IsNullOrEmpty(curVal) ? Theme.TextSub : Theme.AccentGreenText;
TextRenderer.DrawText(g, dispVal, Theme.FontMono, new Rectangle(rVal.X + 6, rVal.Y, rVal.Width - 12, rVal.Height), colVal, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
hits.Add(new HitZone { Rect = new Rectangle(rVal.X - rawBounds.X, rVal.Y - rawBounds.Y, rVal.Width, rVal.Height), OnClick = () => lstFav.BeginEdit(rVal, curVal, Theme.AccentGreenText, Theme.FontMono, v => AppState.FavVals[name] = v, _ => AppState.SaveConfig()) });
string curNote; AppState.FavNotes.TryGetValue(name, out curNote);
Rectangle rNote = new Rectangle(inLeft + vw + Theme.Gap, y + 4, nw, 26);
g.FillRectangle(Theme.GetBrush(Theme.BgInput), rNote);
g.DrawRectangle(Theme.GetPen(Theme.Border), rNote);
string dispNote = string.IsNullOrEmpty(curNote) ? AppState.T("favNotePh") : curNote;
Color colNote = string.IsNullOrEmpty(curNote) ? Theme.TextSub : Theme.AccentGold;
TextRenderer.DrawText(g, dispNote, Theme.FontUi, new Rectangle(rNote.X + 6, rNote.Y, rNote.Width - 12, rNote.Height), colNote, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
hits.Add(new HitZone { Rect = new Rectangle(rNote.X - rawBounds.X, rNote.Y - rawBounds.Y, rNote.Width, rNote.Height), OnClick = () => lstFav.BeginEdit(rNote, curNote, Theme.AccentGold, Theme.FontUi, v => AppState.FavNotes[name] = v, _ => AppState.SaveConfig()) });
Theme.DrawIconBtn(g, rawBounds, new Rectangle(card.Right - 30, y + 4, 26, 26), "star", Color.FromArgb(70, 58, 25), Theme.AccentGold, Theme.Border, AppState.T("favRemTip"), () => {
lstFav.EndEdit();
AppState.Favorites.Remove(name);
AppState.FavSelected.Remove(name);
AppState.FavVals.Remove(name);
AppState.FavNotes.Remove(name);
AppState.SaveConfig();
RenderFavs();
if (OnFavoritesChanged != null) OnFavoritesChanged();
}, hits);
if (!string.IsNullOrEmpty(descStr)) {
int dw = Math.Max(200, w - 12);
int dh = TextRenderer.MeasureText(descStr, Theme.FontSmall, new Size(dw, 0), TextFormatFlags.WordBreak).Height + 2;
TextRenderer.DrawText(g, descStr, Theme.FontSmall, new Rectangle(x0 + 6, y + 33, dw, dh), Theme.TextDesc, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
}
}
public void RenderFavs() { lstFav.EndEdit(); lstFav.RebuildLayout(true); }
private void ApplySelectedDialog() {
var chosen = AppState.Favorites.Where(f => AppState.FavSelected.Contains(f)).ToList();
if (chosen.Count == 0) { MessageBox.Show(AppState.T("favSelectWarn"), "SbieSE"); return; }
if (AppState.EdSections.Count == 0) { MessageBox.Show(AppState.T("favOpenIniWarn"), "SbieSE"); return; }
var secNames = AppState.EdSections.Where(s => !s.Name.Equals("Header", StringComparison.OrdinalIgnoreCase)).Select(s => s.Name).ToList();
var picked = Theme.PickListDialog(AppState.T("favApplyTitle"), secNames, AppState.T("favApplyBtn") + " (" + chosen.Count + ")", true, 360, 340);
if (picked != null && picked.Count > 0 && OnApplyFavorites != null)
OnApplyFavorites(chosen, picked.Select(i => secNames[i]).ToList());
}}    public class EditorTabControl : UserControl {
        private class VarsWheelFilter : IMessageFilter {
            private readonly Control target;
            private readonly Action<int> onWheel;
            public VarsWheelFilter(Control targetCtrl, Action<int> wheelAction) { target = targetCtrl; onWheel = wheelAction; }
            public bool PreFilterMessage(ref Message m) {
                if (m.Msg == 0x020A && target != null && !target.IsDisposed && target.Visible) {
                    Point pt = target.PointToClient(Control.MousePosition);
                    if (target.ClientRectangle.Contains(pt)) {
                        int delta = (short)((long)m.WParam >> 16);
                        onWheel(delta);
                        return true;
                    }
                }
                return false;
            }
        }
        ComboBox cbSections;
TextBox tbSearchIni, tbNewKey, tbNewVal, tbProRaw, lastFocusedVal;
string highlightKeyCur = null;HashSet<EdRow> expandedTpls = new HashSet<EdRow>();
        FlatBtn btnOpen, btnSave, btnSaveAs, btnBackups, btnMode, btnAddSec, btnDelSec, btnRenSec, btnCloneSec, btnAddRow, btnTransfer;
        Label lblFileInfo;
        SmoothCardList lstRows;
        FlowLayoutPanel flowVars;
        Panel pnlVisual;
        public Action OnConfigMutated;
        public Action<string> OnOpenInRef;

        public EditorTabControl() {
            BackColor = Theme.BgMain;
            Dock = DockStyle.Fill;

            var topBar = new Panel { Dock = DockStyle.Top, Height = 45, BackColor = Theme.BgInput, Padding = new Padding(3, 2, 3, 1) };
            var r1 = new Panel { Dock = DockStyle.Top, Height = 26 };

            cbSections = new ComboBox {
                Width = 220, DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Theme.BgCard, ForeColor = Theme.AccentBlue, Font = Theme.FontBold, FlatStyle = FlatStyle.Flat
            };
            Theme.FixHeight(cbSections);
            cbSections.SelectedIndexChanged += (s, e) => {
                if (cbSections.SelectedIndex >= 0 && AppState.CurSecIdx != cbSections.SelectedIndex) {
                    AppState.CurSecIdx = cbSections.SelectedIndex;
                    RenderRows();
                }
            };

            btnAddSec = MakeBtn("", Theme.BgHover, 34, "plus");
            btnAddSec.Click += (s, e) => CreateSandboxDialog();
            Theme.SetTip(btnAddSec, AppState.T("addBox"));

            btnDelSec = MakeBtn("", Theme.AccentRed, 34, "del");
            btnDelSec.Click += (s, e) => DeleteCurrentSection();
            Theme.SetTip(btnDelSec, AppState.T("delBox"));

            btnRenSec = MakeBtn("", Theme.BgHover, 34, "edit");
            btnRenSec.Click += (s, e) => RenameCurrentSection();
            Theme.SetTip(btnRenSec, AppState.T("renBox"));

            btnCloneSec = MakeBtn("", Theme.BgHover, 34, "dup");
            btnCloneSec.Click += (s, e) => CloneCurrentSection();
            Theme.SetTip(btnCloneSec, AppState.T("cloneBox"));

            btnTransfer = MakeBtn("", Theme.BgHover, 34, "sendTo");
            btnTransfer.Click += (s, e) => TransferDirectivesDialog();
            Theme.SetTip(btnTransfer, AppState.T("transferBtn"));

            btnOpen = MakeBtn("", Theme.BgHover, 34, "folder");
            btnOpen.Click += (s, e) => OpenIniDialog();
            Theme.SetTip(btnOpen, AppState.T("openBtn"));

            btnSave = MakeBtn("", Theme.BgHover, 34, "save");
            btnSave.Enabled = false;
            btnSave.Click += (s, e) => SaveIniToDisk();
            Theme.SetTip(btnSave, AppState.T("saveBtn"));

            btnSaveAs = MakeBtn("", Theme.BgHover, 34, "saveAs");
            btnSaveAs.Click += (s, e) => SaveIniAsDialog();
            Theme.SetTip(btnSaveAs, AppState.T("saveAsBtn"));

            btnBackups = MakeBtn("", Theme.BgHover, 34, "history");
            btnBackups.Click += (s, e) => ShowBackupsDialog();
            Theme.SetTip(btnBackups, AppState.T("bkBtn"));

            tbSearchIni = new TextBox {
                Width = 190, BackColor = Theme.BgCard, ForeColor = Theme.TextMain, Font = Theme.FontSmall, BorderStyle = BorderStyle.FixedSingle
            };
            Theme.CenterTextBox(tbSearchIni, Theme.CtrlH, () => RenderRows(null));
            tbSearchIni.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) SearchAllSections(tbSearchIni.Text.Trim()); };
            Theme.SetTip(tbSearchIni, AppState.T("edSearchPh"));

            btnMode = MakeBtn("", Theme.BgHover, 34, "pro");
            btnMode.Click += (s, e) => ToggleEditorMode();
            Theme.SetTip(btnMode, AppState.T("modePro"));

            r1.Controls.AddRange(new Control[] { cbSections, btnAddSec, btnDelSec, btnRenSec, btnCloneSec, btnTransfer, btnOpen, btnSave, btnSaveAs, btnBackups, tbSearchIni, btnMode });
            WinApi.SetCue(tbSearchIni, AppState.T("search"));
            WinApi.SetCue(tbNewKey, AppState.T("newKeyPh"));
            WinApi.SetCue(tbNewVal, AppState.T("newValPh"));
            Action layoutEdRow1 = () => {
                int w = r1.ClientSize.Width;
                if (w < 200) return;
                int x = 0;
                Action<Control, int> put = (c, cw) => { Control t = (c is TextBox && c.Parent is Panel && c.Parent != r1) ? c.Parent : c; t.Left = x; t.Width = cw; t.Top = 0; x += cw + Theme.Gap; };
                put(cbSections, 220);
                Control[] bList = { btnAddSec, btnDelSec, btnRenSec, btnCloneSec, btnTransfer, btnOpen, btnSave, btnSaveAs, btnBackups };
                foreach (var b in bList) put(b, 26);
                btnMode.Width = 26; btnMode.Left = w - 26; btnMode.Top = 0;
                Control sBox = tbSearchIni.Parent != r1 ? tbSearchIni.Parent : (Control)tbSearchIni;
                sBox.Left = x; sBox.Width = Math.Max(90, btnMode.Left - sBox.Left - Theme.Gap); sBox.Top = 0;
            };
            r1.Resize += (s, e) => layoutEdRow1();
            VisibleChanged += (s, e) => { if (Visible) layoutEdRow1(); };

            lblFileInfo = new Label {
                Dock = DockStyle.Bottom, Height = 16, ForeColor = Theme.AccentGreenText, Font = Theme.FontSmall,
                TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(0), Margin = new Padding(0),
                Text = AppState.T("edNotOpened")
            };

            topBar.Controls.Add(r1);
            topBar.Controls.Add(lblFileInfo);

            pnlVisual = new Panel { Dock = DockStyle.Fill };

            var addBar = new Panel { Dock = DockStyle.Top, Height = 61, BackColor = Theme.BgMain, Padding = new Padding(3, 3, 3, 3) };
            var addRow1 = new Panel { Dock = DockStyle.Top, Height = 26 };

            tbNewKey = new TextBox { Left = 0, Width = 220, BackColor = Theme.BgCard, ForeColor = Theme.TextMain, Font = Theme.FontMono, BorderStyle = BorderStyle.FixedSingle };
            Theme.FixHeight(tbNewKey);
            tbNewKey.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
            tbNewKey.AutoCompleteSource = AutoCompleteSource.CustomSource;
            tbNewKey.TextChanged += (s, e) => {
                RefItem it;
                if (AppState.RefMap.TryGetValue(tbNewKey.Text.Trim(), out it) && !string.IsNullOrEmpty(it.SyntaxText)) {
                    int eq = it.SyntaxText.IndexOf('=');
                    if (eq > 0 && string.IsNullOrEmpty(tbNewVal.Text)) tbNewVal.Text = Theme.At(it.SyntaxText.Substring(eq + 1).Split('\n'), 0).Trim();
                }
            };

            tbNewVal = new TextBox { Left = 226, Width = 420, BackColor = Theme.BgCard, ForeColor = Theme.TextMain, Font = Theme.FontMono, BorderStyle = BorderStyle.FixedSingle };
            Theme.FixHeight(tbNewVal);
            tbNewVal.Enter += (s, e) => { lastFocusedVal = tbNewVal; };

            btnAddRow = MakeBtn("", Theme.AccentBlue, 26, "plus");
            Theme.SetTip(btnAddRow, AppState.T("addRow"));
            btnAddRow.Click += (s, e) => {
                string k = tbNewKey.Text.Trim();
                if (string.IsNullOrEmpty(k) || AppState.EdSections.Count == 0) return;
                var sec = AppState.EdSections[Math.Max(0, Math.Min(AppState.CurSecIdx, AppState.EdSections.Count - 1))];
                sec.Rows.Add(new EdRow { Key = k, Val = tbNewVal.Text });
                tbNewKey.Text = ""; tbNewVal.Text = "";
                RenderRows(); NotifyChanged();
            };
            addRow1.Controls.AddRange(new Control[] { tbNewKey, tbNewVal, btnAddRow });
            WinApi.SetCue(tbNewKey, AppState.T("newKeyPh"));
            WinApi.SetCue(tbNewVal, AppState.T("newValPh"));
            addRow1.Resize += (s, e) => {
                int w = addRow1.ClientSize.Width;
                if (w < 260) return;
                Control kBox = tbNewKey.Parent != addRow1 ? tbNewKey.Parent : (Control)tbNewKey;
                Control vBox = tbNewVal.Parent != addRow1 ? tbNewVal.Parent : (Control)tbNewVal;
                kBox.Left = 0; kBox.Width = 220; kBox.Top = 0;
                btnAddRow.Left = w - 26; btnAddRow.Top = 0;
                vBox.Left = 223; vBox.Width = Math.Max(100, btnAddRow.Left - 226); vBox.Top = 0;
            };
            var varsHost = new Panel { Dock = DockStyle.Bottom, Height = 26, Padding = new Padding(0), Margin = new Padding(0) };
            var btnEdVars = MakeBtn("", Theme.AccentBlue, 26, "edit");
            btnEdVars.Dock = DockStyle.Right;
            btnEdVars.Height = 26;
            Theme.SetTip(btnEdVars, AppState.T("edEditVarsTitle"));
            btnEdVars.Click += (s, e) => EditQuickVarsDialog();

            flowVars = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, AutoScroll = false, Padding = new Padding(0, 0, 4, 0), Margin = new Padding(0) };
            Action<int> scrollVarsBy = wheelDelta => {
                if (flowVars.Controls.Count == 0) return;
                int step = 45;
                int delta = wheelDelta > 0 ? step : -step;
                int curShift = flowVars.Padding.Left;
                int totalW = 0;
                foreach (Control c in flowVars.Controls) totalW += c.Width + c.Margin.Horizontal;
                int minShift = Math.Min(0, flowVars.ClientSize.Width - totalW - 6);
                int nextShift = Math.Max(minShift, Math.Min(0, curShift + delta));
                if (nextShift != curShift) flowVars.Padding = new Padding(nextShift, 0, 4, 0);
            };
            var wheelFilter = new VarsWheelFilter(flowVars, scrollVarsBy);
            Application.AddMessageFilter(wheelFilter);
            Disposed += (s, e) => Application.RemoveMessageFilter(wheelFilter);
            varsHost.Controls.Add(flowVars);
            varsHost.Controls.Add(btnEdVars);
            addBar.Controls.Add(addRow1); addBar.Controls.Add(varsHost);lstRows = new SmoothCardList { Dock = DockStyle.Fill, BackColor = Theme.BgMain };
lstRows.Resize += (s, e) => lstRows.EndEdit();
lstRows.GetCount = () => {
var sec = GetCurrentSection();
return sec != null ? sec.Rows.Count : 0;
};
lstRows.MeasureItemHeight = (idx, w) => MeasureEditorRowHeight(idx, w) + (idx == 0 ? 3 : 0);
lstRows.DrawItemEx = (g, idx, rect, hits) => {
var rawBounds = rect;
if (idx == 0) {
g.FillRectangle(Theme.GetBgBrush(), new Rectangle(rect.X, rect.Y, rect.Width, 3));
rect = new Rectangle(rect.X, rect.Y + 3, rect.Width, rect.Height - 3);
}
DrawEditorRow(g, idx, rect, rawBounds, hits);
};pnlVisual.Controls.Add(addBar);
pnlVisual.Controls.Add(lstRows);
lstRows.BringToFront();            tbProRaw = new TextBox {
                Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Both, WordWrap = false,
                BackColor = Theme.BgInput, ForeColor = Theme.TextMain, Font = Theme.FontMono, BorderStyle = BorderStyle.None, Visible = false
            };
            WinApi.ApplyDarkScroll(tbProRaw);
            tbProRaw.TextChanged += (s, e) => { if (AppState.IsProMode && OnConfigMutated != null) OnConfigMutated(); };
            Controls.Add(pnlVisual); Controls.Add(tbProRaw); Controls.Add(topBar);
ApplyUiLanguage();
}
private FlatBtn MakeBtn(string txt, Color bg, int w, string ico = "") { return Theme.Btn(txt, bg, w, ico); }
public void FocusSearch() { if (tbSearchIni != null && !tbSearchIni.IsDisposed) { tbSearchIni.Focus(); tbSearchIni.SelectAll(); } }


        public void ApplyUiLanguage() {
            Theme.SetTip(btnAddSec, AppState.T("addBox"));
            Theme.SetTip(btnDelSec, AppState.T("delBox"));
            Theme.SetTip(btnRenSec, AppState.T("renBox"));
            Theme.SetTip(btnCloneSec, AppState.T("cloneBox"));
            Theme.SetTip(btnTransfer, AppState.T("transferBtn"));
            Theme.SetTip(btnOpen, AppState.T("openBtn"));
            Theme.SetTip(btnSave, AppState.T("saveBtn"));
            Theme.SetTip(btnSaveAs, AppState.T("saveAsBtn"));
            Theme.SetTip(btnBackups, AppState.T("bkBtn"));
            Theme.SetTip(tbSearchIni, AppState.T("edSearchPh"));
            Theme.SetTip(btnMode, AppState.IsProMode ? AppState.T("modeSimple") : AppState.T("modePro"));
            Theme.SetTip(btnAddRow, AppState.T("addRow"));
            WinApi.SetCue(tbSearchIni, AppState.T("search"));
            WinApi.SetCue(tbNewKey, AppState.T("newKeyPh"));
            WinApi.SetCue(tbNewVal, AppState.T("newValPh"));
            UpdateFileInfoLabel();
            RebuildQuickVars();
        }

        public void UpdateAutocomplete() {
            var src = new AutoCompleteStringCollection();
            foreach (var it in AppState.RefItems) if (!it.IsTemplate && !it.IsService) src.Add(it.Name);
            tbNewKey.AutoCompleteCustomSource = src;
        }

        public void RebuildQuickVars() {
            flowVars.SuspendLayout();
            flowVars.Padding = new Padding(0, 0, 4, 0);
            flowVars.Controls.Clear();
            flowVars.Controls.Add(new Label { Text = AppState.T("varLabel"), ForeColor = Theme.TextSub, Font = Theme.FontSmall, AutoSize = true, Margin = new Padding(0, 5, 4, 0) });
            foreach (var v in AppState.QuickVars) {
                if (string.IsNullOrWhiteSpace(v) || v.TrimStart().StartsWith("#")) continue;
                string cap = v;
                int w = Math.Max(26, TextRenderer.MeasureText(v, Theme.FontSmall).Width + 10);
                var chip = MakeBtn(v, Theme.BgHover, w);
                chip.Height = 26;
                chip.Margin = new Padding(0, 0, 3, 0);
                chip.ForeColor = Color.FromArgb(156, 220, 254);
                chip.Click += (s, e) => {
                    var target = (lastFocusedVal != null && !lastFocusedVal.IsDisposed && lastFocusedVal.Visible) ? lastFocusedVal : tbNewVal;
                    int pos = target.SelectionStart;
                    target.Text = target.Text.Insert(pos, cap);
                    target.SelectionStart = pos + cap.Length;
                    target.Focus();
                };
                flowVars.Controls.Add(chip);
            }
            flowVars.ResumeLayout(true);
        }

        private void EditQuickVarsDialog() {
            using (var dlg = Theme.Dialog(AppState.T("edEditVarsTitle"), 420, 360)) {                var lblHint = new Label {
                    Text = AppState.T("edVarsHint"), Dock = DockStyle.Top, Height = 26, ForeColor = Theme.TextSub,
                    Font = Theme.FontSmall, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 8, 0)
                };
                var ta = new TextBox {
                    Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical,
                    BackColor = Theme.BgInput, ForeColor = Theme.TextMain, Font = Theme.FontMono,
                    Text = string.Join(Environment.NewLine, AppState.QuickVars)
                };
                WinApi.ApplyDarkScroll(ta);
                var bot = new Panel { Dock = DockStyle.Bottom, Height = 36, Padding = new Padding(6, 4, 6, 4) };
                var btnToggle = MakeBtn("#", Theme.AccentWarn, 36);
                btnToggle.Left = 6; btnToggle.Top = 4; btnToggle.Height = 28;
                Theme.SetTip(btnToggle, AppState.T("edVarsToggleTip"));
                btnToggle.Click += (s, e) => {
                    int lineIdx = ta.GetLineFromCharIndex(ta.SelectionStart);
                    var lines = ta.Text.Replace("\r\n", "\n").Split('\n').ToList();
                    if (lineIdx >= 0 && lineIdx < lines.Count) {
                        string ln = lines[lineIdx].Trim();
                        if (!string.IsNullOrEmpty(ln)) {
                            lines[lineIdx] = ln.StartsWith("#") ? ln.Substring(1).TrimStart() : ("# " + ln);
                            ta.Text = string.Join(Environment.NewLine, lines);
                            int pos = ta.GetFirstCharIndexFromLine(Math.Min(lineIdx, ta.Lines.Length - 1));
                            if (pos >= 0) { ta.SelectionStart = pos; ta.SelectionLength = 0; }
                        }
                    }
                    ta.Focus();
                };
                var btnSaveV = MakeBtn(AppState.T("saveBtn"), Theme.AccentGreen, 120);
                btnSaveV.Dock = DockStyle.Right; btnSaveV.Height = 28;
                btnSaveV.Click += (s, e) => {
                    var items = ta.Text.Replace("\r\n", "\n").Split('\n').Select(x => x.Trim()).Where(x => !string.IsNullOrEmpty(x)).Distinct().ToList();
                    if (items.Count > 0) AppState.QuickVars = items;
                    AppState.SaveConfig();
                    RebuildQuickVars();
                    dlg.DialogResult = DialogResult.OK;
                };
                bot.Controls.Add(btnToggle);
                bot.Controls.Add(btnSaveV);
                dlg.Controls.Add(ta);
                dlg.Controls.Add(lblHint);
                dlg.Controls.Add(bot);
                dlg.ShowDialog(this);
            }
        }
public void LoadIniFile(string path) {
            if (!File.Exists(path)) return;
            byte[] raw = File.ReadAllBytes(path);
            AppState.IsUtf16 = (raw.Length >= 2 && BitConverter.ToUInt16(raw, 0) == 0xFEFF);
            string txt = AppState.IsUtf16 ? Encoding.Unicode.GetString(raw, 2, raw.Length - 2) : Encoding.UTF8.GetString(raw).TrimStart('\uFEFF');
            AppState.CurrentIniPath = path;
            AppState.SavedIniPath = path;
            AppState.OriginalIniText = txt;
            ParseIniText(txt, true);
            AppState.SaveConfig();
        }

        public void ParseIniText(string txt, bool resetSec) {
            AppState.EdSections.Clear();
            var cur = new EdSection { Name = "Header" };
            AppState.EdSections.Add(cur);

            string[] lines = (txt ?? "").Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var rawLine in lines) {
                string tr = rawLine.Trim();
                if (tr.StartsWith("[") && tr.EndsWith("]") && tr.Length > 2) {
                    cur = new EdSection { Name = tr.Substring(1, tr.Length - 2).Trim() };
                    AppState.EdSections.Add(cur);
                    continue;
                }
                if (tr.Length > 0) {
                    bool isComm = tr.StartsWith("#");
                    string clean = isComm ? tr.Substring(1).Trim() : tr;
                    int eq = clean.IndexOf('=');
                    string kCand = eq > 0 ? clean.Substring(0, eq).Trim() : "";
                    if (eq > 0 && kCand.Length > 0 && kCand.IndexOf(' ') == -1 && kCand.IndexOf(':') == -1) {
                        cur.Rows.Add(new EdRow { Commented = isComm, Key = kCand, Val = clean.Substring(eq + 1) });
                    } else {
                        cur.Rows.Add(new EdRow { IsRaw = true, RawText = rawLine });
                    }
                }
            }
            if (AppState.EdSections.First().Rows.Count == 0 && AppState.EdSections.Count > 1) AppState.EdSections.RemoveAt(0);
            if (resetSec || AppState.CurSecIdx >= AppState.EdSections.Count) AppState.CurSecIdx = 0;

            RefreshSectionsCombo();
            UpdateFileInfoLabel();
            RenderRows();
            if (OnConfigMutated != null) OnConfigMutated();
        }

        public string BuildIniString() {
if (AppState.IsProMode) return tbProRaw.Text;
var sb = new StringBuilder();
foreach (var sec in AppState.EdSections) {
if (!sec.Name.Equals("Header", StringComparison.OrdinalIgnoreCase)) sb.AppendLine("[" + sec.Name + "]");
foreach (var r in sec.Rows) {
if (r.IsRaw) sb.AppendLine(r.RawText);
else sb.AppendLine((r.Commented ? "#" : "") + r.Key + "=" + r.Val);
}
sb.AppendLine();
}
return sb.ToString();
}
public void RefreshSectionsCombo() {
cbSections.Items.Clear();
foreach (var s in AppState.EdSections) cbSections.Items.Add(s.Name);
if (cbSections.Items.Count > 0) cbSections.SelectedIndex = Math.Max(0, Math.Min(AppState.CurSecIdx, cbSections.Items.Count - 1));
}
        private void UpdateFileInfoLabel() {
            if (AppState.EdSections.Count == 0 && string.IsNullOrEmpty(AppState.CurrentIniPath)) {
                lblFileInfo.Text = AppState.T("edNotOpened");
                return;
            }
            string p = string.IsNullOrEmpty(AppState.CurrentIniPath) ? AppState.T("edNewFile") : AppState.CurrentIniPath;
            lblFileInfo.Text = AppState.T("edFilePrefix") + " " + p + (AppState.IsUtf16 ? " (UTF-16 LE)" : " (UTF-8)");
        }
public void JumpToSectionAndKey(string secName, string keyName) {
if (AppState.IsProMode) ToggleEditorMode();
int idx = AppState.EdSections.FindIndex(s => s.Name.Equals(secName, StringComparison.OrdinalIgnoreCase));
if (idx < 0) return;
AppState.CurSecIdx = idx;
cbSections.SelectedIndex = idx;
RenderRows(keyName);
}
private EdSection GetCurrentSection() {
if (AppState.EdSections.Count == 0) return null;
return AppState.EdSections[Math.Max(0, Math.Min(AppState.CurSecIdx, AppState.EdSections.Count - 1))];
}
private void OpenInlineEditor(Rectangle rect, EdRow row, Color fg) {
lstRows.BeginEdit(rect, row.IsRaw ? row.RawText : row.Val, fg, Theme.FontMono, v => {
if (row.IsRaw) row.RawText = v; else row.Val = v;
NotifyChanged();
}, null, () => { lastFocusedVal = lstRows.EditBox; });
}private int MeasureEditorRowHeight(int idx, int totalW) {
var sec = GetCurrentSection();
if (sec == null || idx < 0 || idx >= sec.Rows.Count) return 37;
var row = sec.Rows[idx];
int rowW = Math.Max(360, totalW - 6);
int y = 34;
if (!row.IsRaw) {
RefItem doc; AppState.RefMap.TryGetValue(row.Key, out doc);
bool isDup = !row.Commented && sec.Rows.Count(r => !r.IsRaw && !r.Commented && r.Key.Equals(row.Key, StringComparison.OrdinalIgnoreCase) && r.Val == row.Val) > 1;
bool isRem = doc != null && !string.IsNullOrEmpty(doc.RemovedVersion) && string.IsNullOrEmpty(doc.ReAddedVersion);
string supBy = doc != null ? doc.SupersededBy : "";
if (isDup || isRem || !string.IsNullOrEmpty(supBy)) y += 22;
if (row.Key.Equals("Template", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(row.Val)) {
RefItem tplDoc;
if (AppState.RefMap.TryGetValue("Template_" + row.Val.Trim(), out tplDoc) && tplDoc.RawLines.Count > 0) {
y += 26;
if (expandedTpls.Contains(row)) {
string tplTxt = string.Join("\n", tplDoc.RawLines);
y += TextRenderer.MeasureText(tplTxt, Theme.FontMono, new Size(rowW - 24, 0), TextFormatFlags.WordBreak).Height + 12;
}
}
}
if (doc != null && !string.IsNullOrEmpty(doc.DescText)) {
y += TextRenderer.MeasureText(doc.DescText, Theme.FontSmall, new Size(rowW - 12, 0), TextFormatFlags.WordBreak).Height + 6;
}
}
return y + 3 + Theme.Gap;
}
private void DrawEditorRow(Graphics g, int idx, Rectangle bounds, Rectangle rawBounds, List<HitZone> hits) {
var sec = GetCurrentSection();
if (sec == null || idx < 0 || idx >= sec.Rows.Count) return;
var row = sec.Rows[idx];
bool isHi = !string.IsNullOrEmpty(highlightKeyCur) && !row.IsRaw && row.Key.Equals(highlightKeyCur, StringComparison.OrdinalIgnoreCase);
Rectangle card = Theme.DrawCardBg(g, bounds, isHi ? Color.FromArgb(35, 62, 92) : Theme.BgCard);
int rowW = card.Width, x0 = card.X + 6, y = card.Y + 4;
if (row.IsRaw) {
Rectangle rRaw = new Rectangle(x0, y, Math.Max(120, rowW - 38), 26);
g.FillRectangle(Theme.GetBrush(Theme.BgInput), rRaw);
g.DrawRectangle(Theme.GetPen(Theme.Border), rRaw);
TextRenderer.DrawText(g, row.RawText, Theme.FontMono, new Rectangle(rRaw.X + 4, rRaw.Y, rRaw.Width - 8, rRaw.Height), Theme.TextSub, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
hits.Add(new HitZone { Rect = new Rectangle(rRaw.X - rawBounds.X, rRaw.Y - rawBounds.Y, rRaw.Width, rRaw.Height), OnClick = () => OpenInlineEditor(rRaw, row, Theme.TextSub) });
} else {
RefItem doc; AppState.RefMap.TryGetValue(row.Key, out doc);
Rectangle rKey = new Rectangle(x0, y, 210, 26);
Color kCol = row.Commented ? Theme.TextSub : (doc != null ? Theme.AccentOrange : Theme.TextMain);
TextRenderer.DrawText(g, row.Key, Theme.FontTitle, rKey, kCol, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
if (doc != null) {
string kCap = doc.Name;
hits.Add(new HitZone { Rect = new Rectangle(rKey.X - rawBounds.X, rKey.Y - rawBounds.Y, rKey.Width, rKey.Height), OnClick = () => { if (OnOpenInRef != null) OnOpenInRef(kCap); } });
}
Rectangle rVal = new Rectangle(card.X + 220, y, Math.Max(140, rowW - 281), 26);
Color vCol = row.Commented ? Theme.TextSub : Theme.TextMain;
g.FillRectangle(Theme.GetBrush(Theme.BgInput), rVal);
g.DrawRectangle(Theme.GetPen(Theme.Border), rVal);
TextRenderer.DrawText(g, row.Val, Theme.FontMono, new Rectangle(rVal.X + 6, rVal.Y, rVal.Width - 12, rVal.Height), vCol, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
hits.Add(new HitZone { Rect = new Rectangle(rVal.X - rawBounds.X, rVal.Y - rawBounds.Y, rVal.Width, rVal.Height), OnClick = () => OpenInlineEditor(rVal, row, vCol) });
Theme.DrawIconBtn(g, rawBounds, new Rectangle(card.Right - 58, y, 26, 26), row.Commented ? "check" : "disable", row.Commented ? Theme.AccentGreen : Theme.AccentWarn, Color.White, Theme.Border, row.Commented ? AppState.T("edEnableTip") : AppState.T("edDisableTip"), () => {
row.Commented = !row.Commented; lstRows.Invalidate(); NotifyChanged();
}, hits);
}
Theme.DrawIconBtn(g, rawBounds, new Rectangle(card.Right - 29, y, 26, 26), "del", Theme.AccentRed, Color.White, Theme.Border, AppState.T("edDelRowTip"), () => {
if (MessageBox.Show(AppState.T("edDelLineConfirm") + " " + (row.IsRaw ? row.RawText : (row.Key + "=" + row.Val)) + "?", AppState.T("confirmTitle"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes) {
sec.Rows.RemoveAt(idx); RenderRows(highlightKeyCur); NotifyChanged();
}
}, hits);
y += 30;
if (!row.IsRaw) {
RefItem doc; AppState.RefMap.TryGetValue(row.Key, out doc);
bool isDup = !row.Commented && sec.Rows.Count(r => !r.IsRaw && !r.Commented && r.Key.Equals(row.Key, StringComparison.OrdinalIgnoreCase) && r.Val == row.Val) > 1;
bool isRem = doc != null && !string.IsNullOrEmpty(doc.RemovedVersion) && string.IsNullOrEmpty(doc.ReAddedVersion);
string supBy = doc != null ? doc.SupersededBy : "";
if (isDup || isRem || !string.IsNullOrEmpty(supBy)) {
int bx = x0;
Action<string, Color, Color, Action> drawTag = (txt, bg, fg, act) => {
int bw = TextRenderer.MeasureText(txt, Theme.FontSmall).Width + 10;
Rectangle rb = new Rectangle(bx, y, bw, 18);
g.FillRectangle(Theme.GetBrush(bg), rb);
TextRenderer.DrawText(g, txt, Theme.FontSmall, rb, fg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
if (act != null) hits.Add(new HitZone { Rect = new Rectangle(rb.X - rawBounds.X, rb.Y - rawBounds.Y, rb.Width, rb.Height), OnClick = act });
bx += bw + 6;
};
if (isDup) drawTag(AppState.T("auditDup"), Color.FromArgb(55, 46, 22), Theme.AccentGold, null);
if (isRem) drawTag(AppState.T("auditRem") + doc.RemovedVersion, Color.FromArgb(65, 25, 28), Theme.AccentRedText, null);
if (!string.IsNullOrEmpty(supBy)) drawTag(AppState.T("auditSup") + supBy, Color.FromArgb(58, 36, 18), Theme.AccentWarn, () => { if (OnOpenInRef != null) OnOpenInRef(supBy); });
y += 22;
}
if (row.Key.Equals("Template", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(row.Val)) {
RefItem tplDoc;
if (AppState.RefMap.TryGetValue("Template_" + row.Val.Trim(), out tplDoc) && tplDoc.RawLines.Count > 0) {
bool exp = expandedTpls.Contains(row);
Rectangle rBtnTpl = new Rectangle(x0, y, 155, 22);
g.FillRectangle(Theme.GetBrush(Theme.BgHover), rBtnTpl);
g.DrawRectangle(Theme.GetPen(Theme.Border), rBtnTpl);
TextRenderer.DrawText(g, exp ? AppState.T("tplHide") : AppState.T("tplShow"), Theme.FontSmall, rBtnTpl, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
hits.Add(new HitZone { Rect = new Rectangle(rBtnTpl.X - rawBounds.X, rBtnTpl.Y - rawBounds.Y, rBtnTpl.Width, rBtnTpl.Height), OnClick = () => {
if (expandedTpls.Contains(row)) expandedTpls.Remove(row); else expandedTpls.Add(row);
lstRows.RebuildLayout(true);
} });
y += 26;
if (exp) {
string tplTxt = string.Join("\n", tplDoc.RawLines);
Size szT = TextRenderer.MeasureText(tplTxt, Theme.FontMono, new Size(rowW - 24, 0), TextFormatFlags.WordBreak);
Rectangle rBoxT = new Rectangle(x0, y, rowW - 12, szT.Height + 8);
g.FillRectangle(Theme.GetBrush(Theme.BgInput), rBoxT);
g.DrawRectangle(Theme.GetPen(Theme.BorderSubtle), rBoxT);
TextRenderer.DrawText(g, tplTxt, Theme.FontMono, new Rectangle(rBoxT.X + 6, rBoxT.Y + 4, rBoxT.Width - 12, szT.Height + 2), Theme.TextDesc, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
y += rBoxT.Height + 4;
}
}
}
if (doc != null && !string.IsNullOrEmpty(doc.DescText)) {
Size szH = TextRenderer.MeasureText(doc.DescText, Theme.FontSmall, new Size(rowW - 12, 0), TextFormatFlags.WordBreak);
Color dCol = !doc.DescColor.IsEmpty ? doc.DescColor : Theme.TextSub;
TextRenderer.DrawText(g, doc.DescText, Theme.FontSmall, new Rectangle(x0, y, rowW - 12, szH.Height + 2), dCol, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
}
}
}
public void RenderRows(string highlightKey = null) {
lstRows.EndEdit();
highlightKeyCur = highlightKey;lstRows.RebuildLayout(highlightKey == null);
if (!string.IsNullOrEmpty(highlightKey)) {
var sec = GetCurrentSection();
if (sec != null) {
int hiIdx = sec.Rows.FindIndex(r => !r.IsRaw && r.Key.Equals(highlightKey, StringComparison.OrdinalIgnoreCase));
if (hiIdx >= 0) lstRows.TopIndex = hiIdx;
}
}
}
        public void SetHasChanges(bool hasChanges) {
            if (btnSave != null) {
                btnSave.Enabled = hasChanges;
                btnSave.BackColor = hasChanges ? Theme.AccentGreen : Theme.BgHover;
            }
        }
        private void NotifyChanged() {
if (OnConfigMutated != null) OnConfigMutated();
}
private void ToggleEditorMode() {
if (!AppState.IsProMode) {
tbProRaw.Text = BuildIniString();
pnlVisual.Visible = false;
tbProRaw.Visible = true;
btnMode.Text = "";
btnMode.BackColor = Theme.AccentBlue;
btnMode.SetIcon("simple", Color.White, 18);
Theme.SetTip(btnMode, AppState.T("modeSimple"));
AppState.IsProMode = true;
} else {
ParseIniText(tbProRaw.Text, false);
tbProRaw.Visible = false;
pnlVisual.Visible = true;
btnMode.Text = "";
btnMode.BackColor = Theme.BgHover;
btnMode.SetIcon("pro", Color.White, 18);
Theme.SetTip(btnMode, AppState.T("modePro"));
AppState.IsProMode = false;
}
}
private void OpenIniDialog() {
string defDir = Path.Combine(AppState.ServiceDir, "Sandboxie");
using (var dlg = new OpenFileDialog {
Filter = "Sandboxie INI (*.ini)|*.ini|All files (*.*)|*.*",
InitialDirectory = Directory.Exists(defDir) ? defDir : AppState.ActiveDir
}) {
if (dlg.ShowDialog() == DialogResult.OK) LoadIniFile(dlg.FileName);
}
}
        public void SaveIniToDisk() {
            if (string.IsNullOrEmpty(AppState.CurrentIniPath)) { SaveIniAsDialog(); return; }
            string content = BuildIniString();
            try {
                CreateBackup();
                WriteIniEncoded(AppState.CurrentIniPath, content, AppState.IsUtf16);
                AppState.OriginalIniText = content;
                UpdateFileInfoLabel();
                NotifyChanged();
                ReloadSandboxieStartExe();
            } catch (Exception ex) {
                MessageBox.Show(ex.Message, "SbieSE", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void SaveIniAsDialog() {
            using (var dlg = new SaveFileDialog { FileName = "Sandboxie.ini", Filter = "INI files (*.ini)|*.ini|All files (*.*)|*.*" }) {
                if (dlg.ShowDialog() == DialogResult.OK) {
                    AppState.CurrentIniPath = dlg.FileName;
                    AppState.SavedIniPath = dlg.FileName;
                    AppState.SaveConfig();
                    SaveIniToDisk();
                }
            }
        }
        private void WriteIniEncoded(string path, string content, bool utf16) {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            if (File.Exists(path)) {
                var attr = File.GetAttributes(path);
                if ((attr & FileAttributes.ReadOnly) != 0)
                    File.SetAttributes(path, attr & ~FileAttributes.ReadOnly);
            }
            byte[] data;
            if (utf16) {
                byte[] body = Encoding.Unicode.GetBytes(content);
                data = new byte[body.Length + 2];
                data[0] = 0xFF; data[1] = 0xFE;
                Buffer.BlockCopy(body, 0, data, 2, body.Length);
            } else {
                data = new UTF8Encoding(false).GetBytes(content);
            }
            string tmp = path + ".tmp";
            File.WriteAllBytes(tmp, data);
            if (File.Exists(path)) File.Replace(tmp, path, null, true);
            else File.Move(tmp, path);
        }
        private void CreateBackup() {
            if (string.IsNullOrEmpty(AppState.OriginalIniText)) return;
            try {
                string bkDir = Path.Combine(AppState.ServiceDir, "BackupINI");
                Directory.CreateDirectory(bkDir);
                var existing = Directory.GetFiles(bkDir, "Sandboxie_*.ini")
                    .Where(f => Regex.IsMatch(Path.GetFileName(f), @"^Sandboxie_\d{8}_\d{6}\.ini$", RegexOptions.IgnoreCase))
                    .OrderByDescending(f => File.GetLastWriteTimeUtc(f))
                    .ToList();
                if (existing.Count > 0) {
                    string lastTxt = AppState.ReadTextAuto(existing.First());
                    if (lastTxt == AppState.OriginalIniText) return;
                }
                string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                WriteIniEncoded(Path.Combine(bkDir, "Sandboxie_" + stamp + ".ini"), AppState.OriginalIniText, AppState.IsUtf16);
                foreach (var old in existing.Skip(9)) {
                    try { File.Delete(old); } catch { }
                }
            } catch { }
        }
private void ReloadSandboxieStartExe() {
string[] cands = {
!string.IsNullOrEmpty(AppState.CurrentIniPath) ? Path.Combine(Path.GetDirectoryName(AppState.CurrentIniPath), "Start.exe") : "",
Path.Combine(AppState.ServiceDir, "Sandboxie", "Start.exe")
};
foreach (var c in cands) {
if (!string.IsNullOrEmpty(c) && File.Exists(c)) {
try { Process.Start(new ProcessStartInfo(c, "/reload") { UseShellExecute = false, CreateNoWindow = true }); } catch { }
break;
}
}
}
        private void ShowBackupsDialog() {
            string bkDir = Path.Combine(AppState.ServiceDir, "BackupINI");
            var files = Directory.Exists(bkDir) ? Directory.GetFiles(bkDir, "*.ini").OrderByDescending(f => f).Take(20).ToList() : new List<string>();
            if (files.Count == 0) { MessageBox.Show(AppState.T("edNoBackups"), AppState.T("bkBtn")); return; }
            var picked = Theme.PickListDialog(AppState.T("edBackupsTitle"), files.Select(Path.GetFileName), AppState.T("edRestoreBtn"), false, 460, 340);
            if (picked != null && picked.Count > 0) ParseIniText(AppState.ReadTextAuto(files[picked[0]]), false);
        }        private void CreateSandboxDialog() {
            using (var f = Theme.Dialog(AppState.T("nbTitle"), 380, 215)) {                var l1 = new Label { Text = AppState.T("nbNameLbl"), Left = 14, Top = 12, AutoSize = true };
                var tb = new TextBox { Text = "WorkBox", Left = 14, Top = 34, Width = 336, BackColor = Theme.BgInput, ForeColor = Theme.TextMain, Font = Theme.FontMono };
                var l2 = new Label { Text = AppState.T("nbCopyLbl"), Left = 14, Top = 68, AutoSize = true };
                var cb = new ComboBox { Left = 14, Top = 90, Width = 336, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Theme.BgInput, ForeColor = Theme.TextMain, FlatStyle = FlatStyle.Flat };
                Theme.FixHeight(cb);
                cb.Items.Add(AppState.T("nbNone"));
                var boxSecs = AppState.EdSections.Where(s => !s.Name.Equals("Header", StringComparison.OrdinalIgnoreCase) && !s.Name.Equals("GlobalSettings", StringComparison.OrdinalIgnoreCase)).ToList();
                foreach (var s in boxSecs) cb.Items.Add(s.Name);
                cb.SelectedIndex = 0;
                var ok = MakeBtn(AppState.T("nbCreate"), Theme.AccentGreen, 100); ok.Left = 250; ok.Top = 132; ok.DialogResult = DialogResult.OK;
                f.Controls.AddRange(new Control[] { l1, tb, l2, cb, ok }); f.AcceptButton = ok;
                if (f.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(tb.Text)) return;
                var sec = new EdSection { Name = tb.Text.Trim() };
                if (cb.SelectedIndex > 0) {
                    foreach (var r in boxSecs[cb.SelectedIndex - 1].Rows) sec.Rows.Add(new EdRow { IsRaw = r.IsRaw, Commented = r.Commented, Key = r.Key, Val = r.Val, RawText = r.RawText });
                } else {
                    sec.Rows.Add(new EdRow { Key = "Enabled", Val = "y" }); sec.Rows.Add(new EdRow { Key = "ConfigLevel", Val = "10" });
                }
                AppState.EdSections.Add(sec); AppState.CurSecIdx = AppState.EdSections.Count - 1;
                RefreshSectionsCombo(); RenderRows(); NotifyChanged();
            }
        }
        private void TransferDirectivesDialog() {
            if (AppState.EdSections.Count < 2) return;
            var src = AppState.EdSections[Math.Max(0, Math.Min(AppState.CurSecIdx, AppState.EdSections.Count - 1))];
            var kvRows = src.Rows.Where(r => !r.IsRaw).ToList();
            if (kvRows.Count == 0) return;
            using (var f = Theme.Dialog(AppState.T("transferTitle"), 420, 360)) {                var clb = new CheckedListBox { Dock = DockStyle.Fill, BackColor = Theme.BgInput, ForeColor = Theme.TextMain, BorderStyle = BorderStyle.None, CheckOnClick = true, Font = Theme.FontMono };
                foreach (var r in kvRows) clb.Items.Add((r.Commented ? "#" : "") + r.Key + "=" + r.Val);
                var bot = new Panel { Dock = DockStyle.Bottom, Height = 42, Padding = new Padding(8, 6, 8, 6) };
                var cbTgt = new ComboBox { Left = 8, Top = 8, Width = 240, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Theme.BgInput, ForeColor = Theme.TextMain, FlatStyle = FlatStyle.Flat };
                Theme.FixHeight(cbTgt);
                foreach (var s in AppState.EdSections) if (s != src && !s.Name.Equals("Header", StringComparison.OrdinalIgnoreCase)) cbTgt.Items.Add(s.Name);
                if (cbTgt.Items.Count > 0) cbTgt.SelectedIndex = 0;
                var btnMv = MakeBtn(AppState.T("transferMove"), Theme.AccentGreen, 130, "sendTo"); btnMv.Left = 260; btnMv.Top = 6;
                btnMv.Click += (s, e) => {
                    if (cbTgt.SelectedItem == null || clb.CheckedIndices.Count == 0) return;
                    var tgt = AppState.EdSections.FirstOrDefault(x => x.Name == cbTgt.SelectedItem.ToString());
                    if (tgt == null) return;
                    var toMove = clb.CheckedIndices.Cast<int>().Select(i => kvRows[i]).ToList();
                    foreach (var r in toMove) { tgt.Rows.Add(r); src.Rows.Remove(r); }
                    f.DialogResult = DialogResult.OK;
                };
                bot.Controls.AddRange(new Control[] { cbTgt, btnMv }); f.Controls.Add(clb); f.Controls.Add(bot);
                if (f.ShowDialog(this) == DialogResult.OK) { RenderRows(); NotifyChanged(); }
            }
        }
private void RenameCurrentSection() {
if (AppState.EdSections.Count == 0) return;
var sec = AppState.EdSections[AppState.CurSecIdx];
if (sec.Name.Equals("Header", StringComparison.OrdinalIgnoreCase) || sec.Name.Equals("GlobalSettings", StringComparison.OrdinalIgnoreCase)) return;
string nm = PromptInput(AppState.T("edRenTitle"), AppState.T("edNewNameLbl"), sec.Name);
if (!string.IsNullOrWhiteSpace(nm)) {
sec.Name = nm.Trim();
RefreshSectionsCombo();
NotifyChanged();
}
}
private void CloneCurrentSection() {
if (AppState.EdSections.Count == 0) return;
var sec = AppState.EdSections[AppState.CurSecIdx];
string nm = PromptInput(AppState.T("edCloneTitle"), AppState.T("edCopyNameLbl"), sec.Name + "_Copy");
if (!string.IsNullOrWhiteSpace(nm)) {
var clone = new EdSection { Name = nm.Trim() };
foreach (var r in sec.Rows) clone.Rows.Add(new EdRow { IsRaw = r.IsRaw, Commented = r.Commented, Key = r.Key, Val = r.Val, RawText = r.RawText });
AppState.EdSections.Add(clone);
AppState.CurSecIdx = AppState.EdSections.Count - 1;
RefreshSectionsCombo();
RenderRows();
NotifyChanged();
}
}
private void DeleteCurrentSection() {
if (AppState.EdSections.Count == 0) return;
var sec = AppState.EdSections[AppState.CurSecIdx];
if (sec.Name.Equals("GlobalSettings", StringComparison.OrdinalIgnoreCase)) return;
if (MessageBox.Show(AppState.T("edDelSecConfirm") + " (" + sec.Name + ")?", AppState.T("confirmTitle"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes) {
AppState.EdSections.RemoveAt(AppState.CurSecIdx);
AppState.CurSecIdx = Math.Max(0, AppState.CurSecIdx - 1);
RefreshSectionsCombo();
RenderRows();
NotifyChanged();
}
}
private void SearchAllSections(string q) {
if (string.IsNullOrEmpty(q)) return;
for (int i = 0; i < AppState.EdSections.Count; i++) {
var hit = AppState.EdSections[i].Rows.FirstOrDefault(r => (r.Key + "=" + r.Val + r.RawText).IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0);
if (hit != null) {
JumpToSectionAndKey(AppState.EdSections[i].Name, hit.Key);
return;
}
}
MessageBox.Show(AppState.T("edNoMatches"), AppState.T("search"));
}
private string PromptInput(string title, string label, string defVal) {
using (var f = Theme.Dialog(title, 360, 155)) {var lbl = new Label { Text = label, Left = 12, Top = 12, AutoSize = true };
var tb = new TextBox { Text = defVal, Left = 12, Top = 36, Width = 320, BackColor = Theme.BgInput, ForeColor = Theme.TextMain, Font = Theme.FontMono };
var ok = MakeBtn("OK", Theme.AccentGreen, 90);
ok.Left = 242; ok.Top = 72; ok.DialogResult = DialogResult.OK;
f.Controls.AddRange(new Control[] { lbl, tb, ok });
f.AcceptButton = ok;
return f.ShowDialog(this) == DialogResult.OK ? tb.Text : "";
}
}    }

    public class DiffTabControl : UserControl {
        private class DiffRowItem {
            public bool IsHeader;
            public string Section;
            public DiffEntry Entry;
        }
        SmoothCardList lstDiff;
        List<DiffRowItem> diffRows = new List<DiffRowItem>();
        FlatBtn btnSave, btnDiscard;
        public Func<string> GetCurrentIni;
        public Action OnSaveRequested;
        public Action OnDiscardRequested;
        public Action<string> OnApplyIniText;
        public DiffTabControl() {
            BackColor = Theme.BgMain; Dock = DockStyle.Fill;
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 30, BackColor = Theme.BgInput, Padding = new Padding(3, 2, 3, 2) };
            btnSave = Theme.Btn("", Theme.BgHover, 26, "save", new Padding(0, 0, 3, 0)); btnSave.Enabled = false;
            btnDiscard = Theme.Btn("", Theme.BgHover, 26, "revert", new Padding(0)); btnDiscard.Enabled = false;
            ApplyUiLanguage();
            btnSave.Click += (s, e) => { if (OnSaveRequested != null) OnSaveRequested(); };
            btnDiscard.Click += (s, e) => {
                if (MessageBox.Show(AppState.T("diffDiscardConfirm"), AppState.T("confirmTitle"), MessageBoxButtons.YesNo) == DialogResult.Yes && OnDiscardRequested != null) OnDiscardRequested();
            };
            top.Controls.AddRange(new Control[] { btnSave, btnDiscard });

            lstDiff = new SmoothCardList { Dock = DockStyle.Fill, BackColor = Theme.BgMain };
            lstDiff.Resize += (s, e) => lstDiff.EndEdit();
            lstDiff.GetCount = () => Math.Max(1, diffRows.Count);
            lstDiff.MeasureItemHeight = (idx, w) => {
                if (diffRows.Count == 0) return 40;
                return (diffRows[idx].IsHeader ? 24 : 37) + (idx == 0 ? 3 : 0);
            };
            lstDiff.DrawItemEx = (g, idx, rect, hits) => {
                var rawBounds = rect;
                if (idx == 0) {
                    g.FillRectangle(Theme.GetBgBrush(), new Rectangle(rect.X, rect.Y, rect.Width, 3));
                    rect = new Rectangle(rect.X, rect.Y + 3, rect.Width, rect.Height - 3);
                }
                DrawDiffItem(g, idx, rect, rawBounds, hits);
            };
            Controls.Add(lstDiff); Controls.Add(top);
        }

        private void OpenInlineEditor(Rectangle rect, DiffRowItem rowItem) {
            lstDiff.BeginEdit(rect, rowItem.Entry.NewVal, Theme.TextMain, Theme.FontMono, null, nextVal => {
                var item = rowItem.Entry;
                if (item == null || nextVal == item.NewVal) return;
                bool isComm = item.RawLine.StartsWith("#");
                string nextLine = (isComm ? "#" : "") + item.Key + "=" + nextVal;
                ReplaceLineInSection(rowItem.Section, item.RawLine, nextLine);
                item.RawLine = nextLine;
                item.NewVal = nextVal;
                if (item.Kind == "mod" && nextVal == item.OldVal) RenderDiff();
                else lstDiff.Invalidate();
            });
        }        public void ApplyUiLanguage() {
            Theme.SetTip(btnSave, AppState.T("diffSave"));
            Theme.SetTip(btnDiscard, AppState.T("diffCancel"));
        }

        public void SetHasChanges(bool hasChanges) {
            if (btnSave != null) {
                btnSave.Enabled = hasChanges;
                btnSave.BackColor = hasChanges ? Theme.AccentGreen : Theme.BgHover;
            }
            if (btnDiscard != null) {
                btnDiscard.Enabled = hasChanges;
                btnDiscard.BackColor = hasChanges ? Theme.AccentRed : Theme.BgHover;
            }
        }
        private class DiffEntry {
            public string Kind; // "mod", "add", "del"
            public string Key;
            public string OldVal;
            public string NewVal;
            public string RawLine;
        }

        private List<DiffEntry> BuildSectionDiff(List<string> origLines, List<string> currLines) {
            var res = new List<DiffEntry>();
            var oList = new List<string>(origLines);
            var cList = new List<string>(currLines);
            foreach (var line in oList.ToList()) {
                if (cList.Remove(line)) oList.Remove(line);
            }
            var oKv = new List<Tuple<string, string, string>>();
            var cKv = new List<Tuple<string, string, string>>();
            var oRaw = new List<string>();
            var cRaw = new List<string>();

            Func<string, Tuple<string, string, string>> splitKv = ln => {
                string clean = ln.StartsWith("#") ? ln.Substring(1).Trim() : ln;
                int eq = clean.IndexOf('=');
                if (eq > 0) {
                    string k = clean.Substring(0, eq).Trim();
                    if (k.Length > 0 && k.IndexOf(' ') < 0 && k.IndexOf(':') < 0)
                        return Tuple.Create(k, clean.Substring(eq + 1), ln);
                }
                return null;
            };

            foreach (var ln in oList) {
                var kv = splitKv(ln);
                if (kv != null) oKv.Add(kv); else oRaw.Add(ln);
            }
            foreach (var ln in cList) {
                var kv = splitKv(ln);
                if (kv != null) cKv.Add(kv); else cRaw.Add(ln);
            }

            foreach (var cItem in cKv.ToList()) {
                var match = oKv.FirstOrDefault(oItem => oItem.Item1.Equals(cItem.Item1, StringComparison.OrdinalIgnoreCase));
                if (match != null) {
                    res.Add(new DiffEntry {
                        Kind = "mod",
                        Key = cItem.Item1,
                        OldVal = match.Item2,
                        NewVal = cItem.Item2,
                        RawLine = cItem.Item3
                    });
                    oKv.Remove(match);
                    cKv.Remove(cItem);
                }
            }
            foreach (var oItem in oKv) {
                res.Add(new DiffEntry { Kind = "del", Key = oItem.Item1, OldVal = oItem.Item2, RawLine = oItem.Item3 });
            }
            foreach (var r in oRaw) {
                res.Add(new DiffEntry { Kind = "del", RawLine = r });
            }
            foreach (var cItem in cKv) {
                res.Add(new DiffEntry { Kind = "add", Key = cItem.Item1, NewVal = cItem.Item2, RawLine = cItem.Item3 });
            }
            foreach (var r in cRaw) {
                res.Add(new DiffEntry { Kind = "add", RawLine = r });
            }
            return res;
        }

        public int ComputeDiffCount() {
            if (AppState.EdSections.Count == 0 || GetCurrentIni == null) return 0;
            var orig = ParseMap(AppState.OriginalIniText);
            var curr = ParseMap(GetCurrentIni());
            int cnt = 0;
            foreach (var sec in orig.Keys.Union(curr.Keys)) {
                var o = orig.ContainsKey(sec) ? orig[sec] : new List<string>();
                var c = curr.ContainsKey(sec) ? curr[sec] : new List<string>();
                cnt += BuildSectionDiff(o, c).Count;
            }
            return cnt;
        }

        private Dictionary<string, List<string>> ParseMap(string txt) {
            var map = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            string cur = "Header";
            map[cur] = new List<string>();
            foreach (var raw in (txt ?? "").Replace(Environment.NewLine, "\n").Split('\n')) {
                string tr = raw.Trim();
                if (string.IsNullOrEmpty(tr)) continue;
                if (tr.StartsWith("[") && tr.EndsWith("]")) {
                    cur = tr.Substring(1, tr.Length - 2);
                    if (!map.ContainsKey(cur)) map[cur] = new List<string>();
                } else {
                    map[cur].Add(tr);
                }
            }
            return map;
        }public void RenderDiff() {
lstDiff.EndEdit();
diffRows.Clear();if (AppState.EdSections.Count > 0 && GetCurrentIni != null) {
var orig = ParseMap(AppState.OriginalIniText);
var curr = ParseMap(GetCurrentIni());
foreach (var sec in orig.Keys.Union(curr.Keys)) {
var o = orig.ContainsKey(sec) ? orig[sec] : new List<string>();
                    var c = curr.ContainsKey(sec) ? curr[sec] : new List<string>();
var entries = BuildSectionDiff(o, c);
if (entries.Count == 0) continue;
diffRows.Add(new DiffRowItem { IsHeader = true, Section = sec });
foreach (var ent in entries) diffRows.Add(new DiffRowItem { Section = sec, Entry = ent });
}
}
lstDiff.RebuildLayout(true);
}
private void DrawDiffItem(Graphics g, int idx, Rectangle bounds, Rectangle rawBounds, List<HitZone> hits) {
if (diffRows.Count == 0) {
g.FillRectangle(Theme.GetBgBrush(), bounds);
bool notOpened = AppState.EdSections.Count == 0 || GetCurrentIni == null;
string msg = notOpened ? AppState.T("diffNotOpened") : AppState.T("diffNoChanges");
Color col = notOpened ? Theme.TextSub : Theme.AccentGreenText;
TextRenderer.DrawText(g, msg, Theme.FontUi, new Rectangle(bounds.X + 8, bounds.Y + 6, bounds.Width - 16, bounds.Height - 8), col, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
return;
}
if (idx < 0 || idx >= diffRows.Count) return;
var rowItem = diffRows[idx];
if (rowItem.IsHeader) {
g.FillRectangle(Theme.GetBgBrush(), bounds);
TextRenderer.DrawText(g, "[" + rowItem.Section + "]", Theme.FontBold, new Rectangle(bounds.X + 6, bounds.Y + 2, bounds.Width - 12, bounds.Height - 2), Theme.AccentBlue, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
return;
}
var item = rowItem.Entry;
string secCap = rowItem.Section;
Color badgeBg = item.Kind == "del" ? Color.FromArgb(65, 25, 28) : (item.Kind == "mod" ? Color.FromArgb(24, 46, 72) : Color.FromArgb(24, 58, 32));
Rectangle card = Theme.DrawCardBg(g, bounds);
int w = card.Width, x0 = card.X + 6, y = card.Y + 4;
Rectangle rRev = new Rectangle(card.Right - 32, y, 26, 26);
Theme.DrawIconBtn(g, rawBounds, rRev, "revert", Theme.BgHover, Color.White, Theme.Border, AppState.T("diffRevertLineTip"), () => {
lstDiff.EndEdit();if (item.Kind == "mod") {
bool isComm = item.RawLine.StartsWith("#");
string origLine = (isComm ? "#" : "") + item.Key + "=" + item.OldVal;
ReplaceLineInSection(secCap, item.RawLine, origLine);
RenderDiff();
} else {
RevertLineInSection(secCap, item.RawLine, item.Kind == "del");
}
}, hits);
if ((item.Kind == "mod" || item.Kind == "add") && !string.IsNullOrEmpty(item.Key)) {
bool isComm = item.RawLine.StartsWith("#");
string dispKey = (item.Kind == "add" ? "+ " : "") + (isComm ? "#" : "") + item.Key;
int keyW = Math.Min(210, Math.Max(110, TextRenderer.MeasureText(dispKey, Theme.FontTitle).Width + 12));
Rectangle rKey = new Rectangle(x0, y, keyW, 26);
g.FillRectangle(Theme.GetBrush(badgeBg), rKey);
Color kCol = item.Kind == "mod" ? Theme.AccentBlueText : Theme.AccentGreenText;
TextRenderer.DrawText(g, dispKey, Theme.FontTitle, new Rectangle(rKey.X + 6, rKey.Y, rKey.Width - 10, rKey.Height), kCol, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
string wasTip = item.Kind == "mod" ? (AppState.T("diffWasTip") + " " + item.OldVal) : "";
if (!string.IsNullOrEmpty(wasTip)) hits.Add(new HitZone { Rect = new Rectangle(rKey.X - rawBounds.X, rKey.Y - rawBounds.Y, rKey.Width, rKey.Height), Tip = wasTip });
int edLeft = rKey.Right + Theme.Gap;
int edW = Math.Max(100, rRev.Left - Theme.Gap - edLeft);
Rectangle rVal = new Rectangle(edLeft, y, edW, 26);
g.FillRectangle(Theme.GetBrush(Theme.BgInput), rVal);
g.DrawRectangle(Theme.GetPen(Theme.Border), rVal);
TextRenderer.DrawText(g, item.NewVal ?? "", Theme.FontMono, new Rectangle(rVal.X + 6, rVal.Y, rVal.Width - 12, rVal.Height), Theme.TextMain, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
hits.Add(new HitZone { Rect = new Rectangle(rVal.X - rawBounds.X, rVal.Y - rawBounds.Y, rVal.Width, rVal.Height), Tip = wasTip, OnClick = () => OpenInlineEditor(rVal, rowItem) });
} else {
string prefix = item.Kind == "del" ? "- " : "+ ";
Color txtCol = item.Kind == "del" ? Theme.AccentRedText : Theme.AccentGreenText;
Rectangle rLine = new Rectangle(x0, y, Math.Max(120, rRev.Left - Theme.Gap - x0), 26);
g.FillRectangle(Theme.GetBrush(badgeBg), rLine);
TextRenderer.DrawText(g, prefix + item.RawLine, Theme.FontMono, new Rectangle(rLine.X + 6, rLine.Y, rLine.Width - 12, rLine.Height), txtCol, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
}
}private void ReplaceLineInSection(string secName, string oldLine, string newLine) {
if (GetCurrentIni == null || OnApplyIniText == null) return;
var lines = GetCurrentIni().Split(new[] { '\r', '\n' }, StringSplitOptions.None).ToList();
int secIdx = lines.FindIndex(l => l.Trim().Equals("[" + secName + "]", StringComparison.OrdinalIgnoreCase));
if (secIdx >= 0) {
int nextSec = lines.FindIndex(secIdx + 1, l => l.Trim().StartsWith("[") && l.Trim().EndsWith("]"));
if (nextSec < 0) nextSec = lines.Count;
for (int i = secIdx + 1; i < nextSec; i++) {
if (lines[i].Trim() == oldLine) { lines[i] = newLine; break; }
}
}
OnApplyIniText(string.Join(Environment.NewLine, lines));
}
private void RevertLineInSection(string secName, string line, bool restoreDeleted) {
if (GetCurrentIni == null || OnApplyIniText == null) return;
var lines = GetCurrentIni().Split(new[] { '\r', '\n' }, StringSplitOptions.None).ToList();
int secIdx = lines.FindIndex(l => l.Trim().Equals("[" + secName + "]", StringComparison.OrdinalIgnoreCase));
if (secIdx < 0) {
if (restoreDeleted) {
lines.Add("[" + secName + "]");
lines.Add(line);
}
} else {
int nextSec = lines.FindIndex(secIdx + 1, l => l.Trim().StartsWith("[") && l.Trim().EndsWith("]"));
if (nextSec < 0) nextSec = lines.Count;
if (restoreDeleted) {
lines.Insert(nextSec, line);
} else {
for (int i = secIdx + 1; i < nextSec; i++) {
if (lines[i].Trim() == line) { lines.RemoveAt(i); break; }
}
}
}
OnApplyIniText(string.Join(Environment.NewLine, lines));
RenderDiff();
}
    }
    public class ServiceTabControl : UserControl {
        TextBox tbLog;
        Label lblVer;
        Panel cardSrv, cardLnk, cardIco, cardApps;
        FlatBtn btnAppAdd, btnAppSave, bRef, bClearLog, bLnkExe, bLnkIco, bLnkLoad, bLnkSave, bIcoPick, bIcoApply, bIcoReset;        string remoteClassicVer = "";
        public ComboBox LangBox;
        private void SafeInvoke(Action act) { Theme.SafeInvoke(this, act); }FlatBtn btnUpdInst, btnSrvInstToggle, btnSrvRunToggle;
        bool isSrvInstalled = false, isSrvRunning = false;
        string lastStatusSig = "";
        int lastSrvLayoutW = -1;
        ComboBox cbLnkBox, cbIcoBox;        TextBox tbLnkExe, tbLnkArgs, tbLnkIco, tbLnkIdx, tbLnkName, tbLnkDir;
        TextBox tbIcoPath, tbIcoIdx;
        FlowLayoutPanel flowApps;

        string InstallDir { get { return Path.Combine(AppState.ServiceDir, "Install"); } }
        string SandboxieDir { get { return Path.Combine(AppState.ServiceDir, "Sandboxie"); } }
        string SandboxRoot { get { return Path.Combine(AppState.SbpDir, "Sandbox"); } }
        string SevenZipPath { get { return Path.Combine(AppState.ServiceDir, "7z.exe"); } }

        public ServiceTabControl() {
            BackColor = Theme.BgMain;
            Dock = DockStyle.Fill;
            AutoScroll = false;
            Padding = new Padding(0);

            Directory.CreateDirectory(InstallDir);
            Directory.CreateDirectory(SandboxieDir);
            Directory.CreateDirectory(SandboxRoot);

            var rootFlow = new SmoothFlowPanel { Dock = DockStyle.Fill, Padding = new Padding(3) };
            rootFlow.Paint += (s, e) => e.Graphics.FillRectangle(Theme.GetBgBrush(), rootFlow.ClientRectangle);

            cardSrv = MakeCard("Portable Sandboxie Classic", 151);
            lblVer = new Label { Text = "Checking GitHub...", Left = cardSrv.Controls[0].Right + 3, Top = cardSrv.Controls[0].Top, AutoSize = true, ForeColor = Theme.AccentGreenText, Font = Theme.FontBold };            cardSrv.Controls[0].SizeChanged += (s, e) => { lblVer.Left = cardSrv.Controls[0].Right + 3; lblVer.Top = cardSrv.Controls[0].Top; };
            cardSrv.Controls.Add(lblVer);
            var srvBtns = new FlowLayoutPanel { Left = 3, Top = 32, Width = 860, Height = 26, Padding = new Padding(0), Margin = new Padding(0) };
            btnSrvInstToggle = MakeBtn("", Theme.AccentGreen, 26, "install");
            btnSrvInstToggle.Click += (s, e) => { if (isSrvInstalled) UninstallSandboxie(); else InstallSandboxie(); };
            Theme.SetTip(btnSrvInstToggle, AppState.T("srvInstall"));

            btnSrvRunToggle = MakeBtn("", Theme.AccentGreen, 26, "play");
            btnSrvRunToggle.Click += (s, e) => { if (isSrvRunning) StopSandboxie(); else StartSandboxie(); };
            Theme.SetTip(btnSrvRunToggle, AppState.T("srvStart"));

            btnUpdInst = MakeBtn("", Theme.AccentBlue, 26, "cloud"); btnUpdInst.Click += (s, e) => DownloadInstaller();
            bRef = MakeBtn("", Theme.BgHover, 26, "refresh"); bRef.Click += (s, e) => { RefreshStatus(); CheckAndDownloadInstaller(false); };
            foreach (var b in new Control[] { btnSrvInstToggle, btnSrvRunToggle, btnUpdInst, bRef }) b.Margin = new Padding(0, 0, 3, 0);
            srvBtns.Controls.AddRange(new Control[] { btnSrvInstToggle, btnSrvRunToggle, btnUpdInst, bRef });
            cardSrv.Layout += (s, e) => {
                var titleLbl = cardSrv.Controls.OfType<Label>().FirstOrDefault(l => l != lblVer);
                if (titleLbl != null) {
                    int realTextW = TextRenderer.MeasureText(titleLbl.Text, titleLbl.Font, Size.Empty, TextFormatFlags.NoPadding).Width;
                    lblVer.Left = titleLbl.Left + realTextW + 3;
                    lblVer.Top = titleLbl.Top;
                }
            };
            cardSrv.Controls.Add(srvBtns);
            tbLog = new TextBox {
                Left = 3, Top = 61, Width = 860, Height = 87, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                BackColor = Theme.BgInput, ForeColor = Theme.AccentGreenText, Font = Theme.FontMono, BorderStyle = BorderStyle.FixedSingle
            };
            WinApi.ApplyDarkScroll(tbLog);
            bClearLog = MakeBtn("", Theme.BgCard, 22, "del");
            bClearLog.Width = 22; bClearLog.Height = 22; bClearLog.Top = 64;
            bClearLog.Click += (s, e) => { tbLog.Text = ""; };
            cardSrv.Controls.Add(bClearLog);
            cardSrv.Controls.Add(tbLog);
            bClearLog.BringToFront();
            cardLnk = MakeCard(AppState.T("lnkTitle"), 111);
            cbLnkBox = new ComboBox { Left = 3, Top = 24, Width = 140, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Theme.BgInput, ForeColor = Theme.TextMain, Font = Theme.FontUi, FlatStyle = FlatStyle.Flat };
Theme.FixHeight(cbLnkBox);
tbLnkExe = MakeTb(150, 25, 340, "", AppState.T("lnkExePh"));
tbLnkArgs = MakeTb(494, 25, 200, "", AppState.T("lnkArgsPh"));
bLnkExe = MakeBtn("", Theme.BgHover, 26, "folder"); bLnkExe.Left = 700; bLnkExe.Top = 25;
            bLnkExe.Click += (s, e) => {
                string selBox = cbLnkBox.SelectedItem != null ? cbLnkBox.SelectedItem.ToString() : "";
                string startDir = (!string.IsNullOrEmpty(selBox) && !selBox.Equals("ask", StringComparison.OrdinalIgnoreCase))
                    ? Path.Combine(SandboxRoot, selBox) : SandboxRoot;
                if (!Directory.Exists(startDir)) startDir = SandboxRoot;
                using (var d = new OpenFileDialog { Filter = "Executables (*.exe)|*.exe|All files (*.*)|*.*", InitialDirectory = startDir }) {
                    if (d.ShowDialog() == DialogResult.OK) {
                        tbLnkExe.Text = ToSbp(d.FileName);
                        if (string.IsNullOrEmpty(tbLnkName.Text)) tbLnkName.Text = Path.GetFileNameWithoutExtension(d.FileName);
                        if (string.IsNullOrEmpty(tbLnkIco.Text)) tbLnkIco.Text = ToSbp(d.FileName);
                    }
                }
            };

            tbLnkIco = MakeTb(12, 68, 440, "", AppState.T("lnkIcoPh"));
            tbLnkIdx = MakeTb(458, 68, 38, "0", AppState.T("lnkIdxPh"));
            bLnkIco = MakeBtn("", Theme.BgHover, 26, "image"); bLnkIco.Left = 509; bLnkIco.Top = 67;
            bLnkIco.Click += (s, e) => {
                using (var d = new OpenFileDialog { Filter = "Icons (*.ico;*.exe;*.dll)|*.ico;*.exe;*.dll" }) {
                    if (d.ShowDialog() == DialogResult.OK) tbLnkIco.Text = ToSbp(d.FileName);
                }
            };

            tbLnkName = MakeTb(12, 100, 220, "", AppState.T("lnkNamePh"));
            tbLnkDir = MakeTb(238, 100, 270, "", "%Desktop%");
            bLnkLoad = MakeBtn("", Theme.BgHover, 26, "upload"); bLnkLoad.Left = 514; bLnkLoad.Top = 99;
            bLnkLoad.Click += (s, e) => LoadShortcut();
            bLnkSave = MakeBtn("", Theme.AccentGreen, 26, "save"); bLnkSave.Left = 554; bLnkSave.Top = 99;
            bLnkSave.Click += (s, e) => SaveShortcut();

            cardLnk.Controls.AddRange(new Control[] { cbLnkBox, tbLnkExe, tbLnkArgs, bLnkExe, tbLnkIco, tbLnkIdx, bLnkIco, tbLnkName, tbLnkDir, bLnkLoad, bLnkSave });

            char sep = Path.DirectorySeparatorChar;
            string defBoxIco = ".." + sep + ".." + sep + "Service" + sep + "Sandboxie" + sep + "SbieCtrl.exe";
            cardIco = MakeCard(AppState.T("boxIcoTitle"), 53);
            var pbBoxIcon = new PictureBox {
                Left = 3, Top = 24, Width = Theme.CtrlH, Height = Theme.CtrlH, BackColor = Theme.BgInput,
                SizeMode = PictureBoxSizeMode.Zoom, Padding = new Padding(2), BorderStyle = BorderStyle.FixedSingle
            };
            cbIcoBox = new ComboBox {
                Left = 32, Top = 24, Width = 175, DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Theme.BgInput, ForeColor = Theme.TextMain, Font = Theme.FontUi, FlatStyle = FlatStyle.Flat
            };
            Theme.FixHeight(cbIcoBox);
            tbIcoPath = MakeTb(235, 35, 355, defBoxIco, AppState.T("boxIcoPathPh"));
            tbIcoIdx = MakeTb(596, 35, 38, "9", AppState.T("lnkIdxPh"));

            Action updateIconPreview = () => {
                try {
                    string rawP = tbIcoPath.Text.Trim();
                    string resolved = ExpandSbp(rawP);
                    if (!Path.IsPathRooted(resolved) && cbIcoBox.SelectedItem != null) {
                        string boxDir = Path.Combine(SandboxRoot, cbIcoBox.SelectedItem.ToString());
                        resolved = Path.GetFullPath(Path.Combine(boxDir, resolved));
                    }
                    int icIdx = 0;
                    int.TryParse(tbIcoIdx.Text.Trim(), out icIdx);
                    Icon ic = WinApi.ExtractIcon(resolved, icIdx, false);
                    if (pbBoxIcon.Image != null) { pbBoxIcon.Image.Dispose(); pbBoxIcon.Image = null; }
                    if (ic != null) { pbBoxIcon.Image = ic.ToBitmap(); ic.Dispose(); }
                } catch { }
            };

            cbIcoBox.SelectedIndexChanged += (s, e) => {
                if (cbIcoBox.SelectedItem != null) {
                    string dIni = Path.Combine(SandboxRoot, cbIcoBox.SelectedItem.ToString(), "desktop.ini");
                    if (File.Exists(dIni)) {
                        string rawTxt = AppState.ReadTextAuto(dIni);
                        string f = "", ix = "0";
                        foreach (var line in rawTxt.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)) {
                            string tr = line.Trim();
                            if (tr.StartsWith("IconFile=", StringComparison.OrdinalIgnoreCase)) f = tr.Substring(9).Trim();
                            else if (tr.StartsWith("IconIndex=", StringComparison.OrdinalIgnoreCase)) ix = tr.Substring(10).Trim();
                            else if (tr.StartsWith("IconResource=", StringComparison.OrdinalIgnoreCase) && string.IsNullOrEmpty(f)) {
                                var parts = tr.Substring(13).Split(',');
                                f = Theme.At(parts, 0).Trim();
                                if (!string.IsNullOrEmpty(Theme.At(parts, 1))) ix = Theme.At(parts, 1).Trim();
                            }
                        }
                        if (!string.IsNullOrEmpty(f)) {
                            tbIcoPath.Text = f;
                            tbIcoIdx.Text = ix;
                        } else {
                            tbIcoPath.Text = defBoxIco;
                            tbIcoIdx.Text = "9";
                        }
                    } else {
                        tbIcoPath.Text = defBoxIco;
                        tbIcoIdx.Text = "9";
                    }
                }
                updateIconPreview();
            };
            tbIcoPath.TextChanged += (s, e) => updateIconPreview();
            tbIcoIdx.TextChanged += (s, e) => updateIconPreview();

            bIcoPick = MakeBtn("", Theme.BgHover, 26, "image"); bIcoPick.Left = 647; bIcoPick.Top = 35;
            bIcoPick.Click += (s, e) => {
                string selBox = cbIcoBox.SelectedItem != null ? cbIcoBox.SelectedItem.ToString() : "";
                string startDir = !string.IsNullOrEmpty(selBox) ? Path.Combine(SandboxRoot, selBox) : SandboxRoot;
                if (!Directory.Exists(startDir)) startDir = SandboxRoot;
                using (var d = new OpenFileDialog { Filter = "Icons (*.ico;*.exe;*.dll)|*.ico;*.exe;*.dll", InitialDirectory = startDir }) {
                    if (d.ShowDialog() == DialogResult.OK) {
tbIcoPath.Text = d.FileName;
updateIconPreview();
}
}
};
bIcoApply = MakeBtn("", Theme.AccentGreen, 26, "check"); bIcoApply.Top = 34;
bIcoApply.Click += (s, e) => { ApplyFolderIcon(tbIcoPath.Text.Trim(), tbIcoIdx.Text.Trim()); updateIconPreview(); };
bIcoReset = MakeBtn("", Theme.AccentRed, 26, "revert"); bIcoReset.Top = 34;
            bIcoReset.Click += (s, e) => {
                tbIcoPath.Text = defBoxIco;
                tbIcoIdx.Text = "9";
                ApplyFolderIcon(tbIcoPath.Text, "9");
                updateIconPreview();
            };
            cardIco.Controls.AddRange(new Control[] { pbBoxIcon, cbIcoBox, tbIcoPath, tbIcoIdx, bIcoPick, bIcoApply, bIcoReset });
            updateIconPreview();

            cardApps = MakeCard(AppState.T("srvAppsTitle"), 32);
            btnAppAdd = MakeBtn("", Theme.AccentBlue, 26, "plus");
            btnAppAdd.Top = 3;
            Theme.SetTip(btnAppAdd, AppState.T("srvAppAddTip"));
            btnAppAdd.Click += (s, e) => {
                var entry = new ExtAppEntry {
                    Name = "", Exe = "", Args = "", Autorun = false
                };
                AppState.ExtApps.Add(entry);
                MarkAppsDirty(true);
                RenderExtApps();
            };

            btnAppSave = MakeBtn("", Theme.BgHover, 26, "save");
            btnAppSave.Top = 3;
            btnAppSave.Enabled = false;
            Theme.SetTip(btnAppSave, AppState.T("saveBtn"));
            btnAppSave.Click += (s, e) => {
                var cleanList = new List<ExtAppEntry>();
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var a in AppState.ExtApps) {
                    a.Name = (a.Name ?? "").Trim();
                    a.Exe = AppState.ToRelPath((a.Exe ?? "").Trim());
                    a.Args = (a.Args ?? "").Trim();
                    if (string.IsNullOrEmpty(a.Name) && string.IsNullOrEmpty(a.Exe) && string.IsNullOrEmpty(a.Args)) continue;
                    string sig = a.Exe + "|" + a.Args;
                    if (!string.IsNullOrEmpty(a.Exe) && !seen.Add(sig)) continue;
                    cleanList.Add(a);
                }
                AppState.ExtApps = cleanList;
                SyncAllStartupShortcuts();
                AppState.SaveConfig();
                MarkAppsDirty(false);
                RenderExtApps();
                Log(AppState.T("logAppsSaved"));
            };

            flowApps = new FlowLayoutPanel { Left = 3, Top = 32, Width = 860, Height = 0, AutoScroll = false, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(0), Margin = new Padding(0) };
            cardApps.Controls.AddRange(new Control[] { btnAppAdd, btnAppSave, flowApps });
            Action layoutSrv = () => {
                int sidePad = 3;
                int cw = Math.Max(360, rootFlow.ClientWidth - sidePad * 2);
                if (cw < 200 || cw == lastSrvLayoutW) return;
                lastSrvLayoutW = cw;
                rootFlow.SuspendLayout();                if (rootFlow.Padding.Left != sidePad) rootFlow.Padding = new Padding(sidePad, 3, sidePad, 3);
                Func<Control, Control> hOf = c => (c is TextBox && c.Parent is Panel && c.Parent.Parent is SmoothFlowPanel == false) ? c.Parent : c;
                Action<Control, int> cy = (c, rowTop) => { Control t = hOf(c); t.Top = rowTop + (26 - t.Height) / 2; };
                int g = Theme.Gap, rx = cw - 3 - 26;
                cardSrv.Width = cw; srvBtns.Width = cw - 6; tbLog.Width = cw - 6;
                if (bClearLog != null) bClearLog.Left = tbLog.Right - 42;
                if (LangBox != null) {
                    if (LangBox.Parent != cardSrv) {
                        LangBox.Top = 3;
                        cardSrv.Controls.Add(LangBox);
                    }
                    LangBox.Left = cw - 3 - LangBox.Width;
                }
                int maxVerX = (LangBox != null ? LangBox.Left : cw - 3) - lblVer.Width - 6;
                lblVer.Left = Math.Min(maxVerX, 235);
                cardLnk.Width = cw;
                Control hLnkExe = hOf(tbLnkExe), hLnkArgs = hOf(tbLnkArgs), hLnkIco = hOf(tbLnkIco), hLnkIdx = hOf(tbLnkIdx), hLnkName = hOf(tbLnkName), hLnkDir = hOf(tbLnkDir);
                cbLnkBox.Left = 3;
                bLnkExe.Left = rx; cy(bLnkExe, 24); cy(cbLnkBox, 24);
                hLnkExe.Left = cbLnkBox.Right + g;
                int remLnk = bLnkExe.Left - hLnkExe.Left - g;
                hLnkExe.Width = Math.Max(160, (int)(remLnk * 0.62)); cy(tbLnkExe, 24);
                hLnkArgs.Left = hLnkExe.Right + g; hLnkArgs.Width = Math.Max(100, bLnkExe.Left - hLnkArgs.Left - g); cy(tbLnkArgs, 24);
                bLnkIco.Left = rx; cy(bLnkIco, 53);
                hLnkIdx.Width = 38; hLnkIdx.Left = bLnkIco.Left - 38 - g; cy(tbLnkIdx, 53);
                hLnkIco.Left = 3; hLnkIco.Width = Math.Max(200, hLnkIdx.Left - 3 - g); cy(tbLnkIco, 53);
                bLnkSave.Left = rx; cy(bLnkSave, 82);
                bLnkLoad.Left = bLnkSave.Left - 26 - g; cy(bLnkLoad, 82);
                hLnkName.Left = 3; hLnkName.Width = Math.Max(130, (int)((bLnkLoad.Left - 3 - g) * 0.42)); cy(tbLnkName, 82);
                hLnkDir.Left = hLnkName.Right + g; hLnkDir.Width = Math.Max(140, bLnkLoad.Left - hLnkDir.Left - g); cy(tbLnkDir, 82);
                cardIco.Width = cw;
Control hIcoIdx = hOf(tbIcoIdx), hIcoPath = hOf(tbIcoPath);
pbBoxIcon.Left = 3; cy(pbBoxIcon, 24);
bIcoReset.Left = rx; cy(bIcoReset, 24);
bIcoApply.Left = bIcoReset.Left - 26 - g; cy(bIcoApply, 24);
bIcoPick.Left = bIcoApply.Left - 26 - g; cy(bIcoPick, 24);
hIcoIdx.Width = 38; hIcoIdx.Left = bIcoPick.Left - 38 - g; cy(tbIcoIdx, 24);
cbIcoBox.Left = pbBoxIcon.Right + g; cbIcoBox.Width = 155; cy(cbIcoBox, 24);
hIcoPath.Left = cbIcoBox.Right + g; hIcoPath.Width = Math.Max(140, hIcoIdx.Left - hIcoPath.Left - g); cy(tbIcoPath, 24);
cardApps.Width = cw;
btnAppSave.Left = rx;
btnAppSave.Top = 3;
btnAppAdd.Left = rx - 26 - g;
btnAppAdd.Top = 3;
int rowW = cw - 6;
flowApps.Left = 3;
flowApps.Width = rowW;
foreach (Control r in flowApps.Controls) {
    if (r is Panel) {
        r.Width = rowW;
        var btns = new List<FlatBtn>();
        var boxes = new List<Panel>();
        foreach (Control sub in r.Controls) {
            if (sub is FlatBtn) btns.Add((FlatBtn)sub);
            else if (sub is Panel) boxes.Add((Panel)sub);
        }
        if (btns.Count == 5 && boxes.Count == 3) {
            int bx = rowW - 26;
            for (int bi = 4; bi >= 0; bi--) {
                var btn = btns.ElementAt(bi);
                btn.Top = 0;
                btn.Height = 26;
                btn.Left = bx;
                bx -= (26 + g);
            }
            int fieldsRight = btns.First().Left - g;
            int wName = 150;
            int rem = Math.Max(180, fieldsRight - wName - g * 2);
            int wPath = (int)(rem * 0.68);
            int wArgs = Math.Max(60, fieldsRight - wName - wPath - g * 2);
            var b0 = boxes.ElementAt(0);
            var b1 = boxes.ElementAt(1);
            var b2 = boxes.ElementAt(2);
            b0.Left = 0; b0.Top = 0; b0.Height = 26; b0.Width = wName;
            b1.Left = b0.Right + g; b1.Top = 0; b1.Height = 26; b1.Width = wPath;
            b2.Left = b1.Right + g; b2.Top = 0; b2.Height = 26; b2.Width = wArgs;
        }
    }
}
rootFlow.ResumeLayout(false);
            };
            rootFlow.Resize += (s, e) => layoutSrv();
            cbLnkBox.HandleCreated += (s, e) => layoutSrv();
            cbIcoBox.HandleCreated += (s, e) => layoutSrv();

            rootFlow.Controls.AddRange(new Control[] { cardSrv, cardLnk, cardIco, cardApps });
            Controls.Add(rootFlow);
            VisibleChanged += (s, e) => { if (Visible) BeginInvoke(layoutSrv); };

            ApplyUiLanguage();
            RefreshBoxLists();
            RenderExtApps();
            RefreshStatus();
        }

        bool isApplyingLang = false;
        public void ApplyUiLanguage() {
            if (isApplyingLang) return;
            isApplyingLang = true;
            try {
            if (cardSrv != null && cardSrv.Controls.Count > 0) cardSrv.Controls.OfType<Label>().First().Text = AppState.T("srvTitle");
            if (cardLnk != null && cardLnk.Controls.Count > 0) cardLnk.Controls.OfType<Label>().First().Text = AppState.T("lnkTitle");
            if (cardIco != null && cardIco.Controls.Count > 0) cardIco.Controls.OfType<Label>().First().Text = AppState.T("boxIcoTitle");
            if (cardApps != null && cardApps.Controls.Count > 0) cardApps.Controls.OfType<Label>().First().Text = AppState.T("srvAppsTitle");
            Theme.SetTip(btnSrvInstToggle, isSrvInstalled ? AppState.T("srvUninstall") : AppState.T("srvInstall"));
            Theme.SetTip(btnSrvRunToggle, isSrvRunning ? AppState.T("srvStop") : AppState.T("srvStart"));
            string localInstTip = Directory.Exists(InstallDir) ? Directory.GetFiles(InstallDir, "*.exe").Select(Path.GetFileName).FirstOrDefault() : "";
            Theme.SetTip(btnUpdInst, AppState.T("srvUpdInst") + (string.IsNullOrEmpty(localInstTip) ? "" : "\n" + AppState.T("srvLocalInst") + " " + localInstTip));
            Theme.SetTip(bRef, AppState.T("srvRefreshTip"));
            if (bClearLog != null) Theme.SetTip(bClearLog, AppState.T("srvClearLog"));
            Theme.SetTip(cbLnkBox, AppState.T("lnkBoxTip"));
            Theme.SetTip(bLnkExe, AppState.T("lnkPickExeTip"));
            Theme.SetTip(bLnkIco, AppState.T("lnkPickIcoTip"));
            Theme.SetTip(bLnkLoad, AppState.T("lnkLoadTip"));
            Theme.SetTip(bLnkSave, AppState.T("lnkSaveTip"));
            Theme.SetTip(cbIcoBox, AppState.T("boxIcoBoxTip"));
            Theme.SetTip(bIcoPick, AppState.T("boxIcoPickTip"));
            Theme.SetTip(bIcoApply, AppState.T("boxIcoApplyTip"));
            Theme.SetTip(bIcoReset, AppState.T("boxIcoResetTip"));
            Theme.SetTip(btnAppAdd, AppState.T("srvAppAddTip"));
            Theme.SetTip(btnAppSave, AppState.T("saveBtn"));
            WinApi.SetCue(tbLnkExe, AppState.T("lnkExePh"));
            WinApi.SetCue(tbLnkArgs, AppState.T("lnkArgsPh"));
            WinApi.SetCue(tbLnkIco, AppState.T("lnkIcoPh"));
            WinApi.SetCue(tbLnkIdx, AppState.T("lnkIdxPh"));
            WinApi.SetCue(tbLnkName, AppState.T("lnkNamePh"));
            WinApi.SetCue(tbIcoPath, AppState.T("boxIcoPathPh"));
            WinApi.SetCue(tbIcoIdx, AppState.T("lnkIdxPh"));
            if (AppState.ExtApps.Count > 0) RenderExtApps();
            } finally {
                isApplyingLang = false;
            }
        }        private Panel MakeCard(string title, int h) {
            var p = Theme.Card(890, h);
            p.Controls.Add(new Label { Text = title, ForeColor = Theme.AccentBlue, Font = Theme.FontBold, Left = 6, Top = 4, AutoSize = true });
            return p;
        }

        private TextBox MakeTb(int x, int y, int w, string text = "", string cue = "") { return Theme.Tb(x, y, w, text, cue); }
private FlatBtn MakeBtn(string txt, Color bg, int w, string ico = "") { return Theme.Btn(txt, bg, w, ico, new Padding(0)); }
private void Log(string msg) {
tbLog.Text = "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + msg + Environment.NewLine + tbLog.Text;
}
private string ToSbp(string p) { return AppState.ToRelPath(p); }
private string ExpandSbp(string p) { return AppState.ExpandRelPath(p); }public void RefreshBoxLists() {
var boxes = new SortedSet<System.String>(StringComparer.OrdinalIgnoreCase) { "DefaultBox" };
foreach (var s in AppState.EdSections) {
if (!s.Name.Equals("Header", StringComparison.OrdinalIgnoreCase) && !s.Name.Equals("GlobalSettings", StringComparison.OrdinalIgnoreCase) && !s.Name.StartsWith("UserSettings_", StringComparison.OrdinalIgnoreCase))
boxes.Add(s.Name);
}
if (Directory.Exists(SandboxRoot)) {
foreach (var d in Directory.GetDirectories(SandboxRoot)) boxes.Add(Path.GetFileName(d));
}
cbLnkBox.Items.Clear();
cbLnkBox.Items.Add("ask");
cbIcoBox.Items.Clear();
foreach (var b in boxes) { cbLnkBox.Items.Add(b); cbIcoBox.Items.Add(b); }
cbLnkBox.SelectedItem = "DefaultBox";
if (cbIcoBox.Items.Count > 0) cbIcoBox.SelectedIndex = 0;
}
private string QueryServiceState(string name) { return WinApi.QueryServiceStateFast(name); }
        private string NormVer(string v) {
            if (string.IsNullOrEmpty(v)) return "";
            var m = Regex.Match(v, @"([0-9]+\.[0-9]+\.[0-9]+)");
            return m.Success ? m.Groups[1].Value : "";
        }

        private int CmpVer(string a, string b) {
            var pa = NormVer(a).Split('.');
            var pb = NormVer(b).Split('.');
            if (pa.Length < 3 || pb.Length < 3) return 0;
            for (int i = 0; i < 3; i++) {
                int na = 0, nb = 0;
                int.TryParse(pa[i], out na);
                int.TryParse(pb[i], out nb);
                if (na > nb) return 1;
                if (na < nb) return -1;
            }
            return 0;
        }

        private string GetLocalSandboxieVersion() {
            string[] cands = { Path.Combine(SandboxieDir, "SbieSvc.exe"), Path.Combine(SandboxieDir, "Start.exe") };
            foreach (var c in cands) {
                if (File.Exists(c)) {
                    try {
                        string fv = NormVer(FileVersionInfo.GetVersionInfo(c).FileVersion);
                        if (!string.IsNullOrEmpty(fv)) return fv;
                    } catch { }
                }
            }
            string instExe = Directory.Exists(InstallDir) ? Directory.GetFiles(InstallDir, "*.exe").FirstOrDefault() : "";
            if (!string.IsNullOrEmpty(instExe)) {
                string iv = NormVer(Path.GetFileName(instExe));
                if (!string.IsNullOrEmpty(iv)) return iv;
            }
            return "";
        }

        private void UpdateVerLabel() {
            string localVer = GetLocalSandboxieVersion();
            if (!string.IsNullOrEmpty(remoteClassicVer)) {
                if (string.IsNullOrEmpty(localVer)) {
                    lblVer.ForeColor = Theme.AccentWarn;
                    lblVer.Text = "v" + remoteClassicVer;
                } else if (CmpVer(remoteClassicVer, localVer) > 0) {
                    lblVer.ForeColor = Theme.AccentOrange;
                    lblVer.Text = "v" + localVer + " -> v" + remoteClassicVer;
                } else {
                    lblVer.ForeColor = Theme.AccentGreenText;
                    lblVer.Text = "v" + localVer;
                }
            } else {
                lblVer.ForeColor = string.IsNullOrEmpty(localVer) ? Theme.TextSub : Theme.AccentGreenText;
                lblVer.Text = string.IsNullOrEmpty(localVer) ? "" : ("v" + localVer);
            }
        }

        public void RefreshStatus(bool logAlways = true) {
            ThreadPool.QueueUserWorkItem(_ => {
                string svc = QueryServiceState("SbieSvc");
                string drv = QueryServiceState("SbieDrv");
                bool hasFiles = Directory.Exists(SandboxieDir) && Directory.EnumerateFileSystemEntries(SandboxieDir).Any();
                string localInst = Directory.Exists(InstallDir) ? Directory.EnumerateFiles(InstallDir, "*.exe").Select(Path.GetFileName).FirstOrDefault() : "";
                SafeInvoke(() => {
                    isSrvInstalled = (svc != "NOT_INSTALLED" && svc != "NOT INSTALLED") || (drv != "NOT_INSTALLED" && drv != "NOT INSTALLED") || hasFiles;
                    isSrvRunning = svc == "RUNNING" || drv == "RUNNING";
                    if (btnSrvInstToggle != null) {
                        btnSrvInstToggle.BackColor = isSrvInstalled ? Theme.AccentRed : Theme.AccentGreen;
                        btnSrvInstToggle.SetIcon(isSrvInstalled ? "del" : "install", Color.White, 18);
                        Theme.SetTip(btnSrvInstToggle, isSrvInstalled ? AppState.T("srvUninstall") : AppState.T("srvInstall"));
                    }
                    if (btnSrvRunToggle != null) {
                        btnSrvRunToggle.Enabled = (svc != "NOT_INSTALLED" && svc != "NOT INSTALLED") || (drv != "NOT_INSTALLED" && drv != "NOT INSTALLED");
                        btnSrvRunToggle.BackColor = isSrvRunning ? Theme.AccentWarn : Theme.AccentGreen;
                        btnSrvRunToggle.SetIcon(isSrvRunning ? "stop" : "play", Color.White, 18);
                        Theme.SetTip(btnSrvRunToggle, isSrvRunning ? AppState.T("srvStop") : AppState.T("srvStart"));
                    }
                    UpdateVerLabel();
                    if (btnUpdInst != null) Theme.SetTip(btnUpdInst, AppState.T("srvUpdInst") + (string.IsNullOrEmpty(localInst) ? "" : "\n" + AppState.T("srvLocalInst") + " " + localInst));
                    string sig = svc + "|" + drv + "|" + isSrvInstalled;
                    if (logAlways || sig != lastStatusSig) {
                        lastStatusSig = sig;
                        Log(string.Format(AppState.T("logStatus"), svc, drv));
                    }
                });
            });
        }
        private int RunHidden(string exe, string args) {
            var psi = new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true };
            using (var p = Process.Start(psi)) { p.WaitForExit(); return p.ExitCode; }
        }

        private void CheckAndDownloadInstaller(bool autoDownload) {
            Log(AppState.T("logGhChecking"));
            ThreadPool.QueueUserWorkItem(_ => {
                try {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)12288 | SecurityProtocolType.Tls;
                    var req = (HttpWebRequest)WebRequest.Create("https://api.github.com/repos/sandboxie-plus/Sandboxie/releases?per_page=15");
                    req.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64)";
                    req.Accept = "application/vnd.github.v3+json";
                    req.Timeout = 12000;
                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8)) {
                        string json = sr.ReadToEnd();
                        string arch = Environment.Is64BitOperatingSystem ? "x64" : "x86";
                        var m = Regex.Match(json, "https://[^\"]+Sandboxie-Classic-" + arch + "-v([0-9.]+)\\.exe", RegexOptions.IgnoreCase);
                        if (!m.Success) { SafeInvoke(() => Log(AppState.T("logGhNotFound"))); return; }
                        string dlUrl = m.Value;
                        string remoteVer = NormVer(m.Groups.Cast<System.Text.RegularExpressions.Group>().ElementAt(1).Value);
                        string fileName = Path.GetFileName(new Uri(dlUrl).LocalPath);
                        string localInst = Directory.Exists(InstallDir) ? Directory.GetFiles(InstallDir, "*.exe").Select(Path.GetFileName).FirstOrDefault() : "";
                        if (!autoDownload) {
                            SafeInvoke(() => {
                                remoteClassicVer = remoteVer;
                                UpdateVerLabel();
                                if (!string.IsNullOrEmpty(localInst) && localInst.IndexOf("v" + remoteVer, StringComparison.OrdinalIgnoreCase) >= 0) {
                                    Log(AppState.T("logInstUpToDate") + " " + localInst);
                                } else {
                                    Log(string.Format(AppState.T("logNewOnGh"), remoteVer, string.IsNullOrEmpty(localInst) ? AppState.T("logNone") : localInst));
                                }
                            });
                            return;
                        }
                        if (!string.IsNullOrEmpty(localInst) && localInst.IndexOf("v" + remoteVer, StringComparison.OrdinalIgnoreCase) >= 0) {
                            SafeInvoke(() => Log(string.Format(AppState.T("logLatestAlready"), remoteVer)));
                            return;
                        }
                        string dest = Path.Combine(InstallDir, fileName);
                        string part = dest + ".part";
                        if (File.Exists(part)) File.Delete(part);
                        SafeInvoke(() => Log(string.Format(AppState.T("logDownloading"), fileName)));
                        using (var wc = new WebClient()) {
                            wc.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64)");
                            wc.DownloadFile(dlUrl, part);
                        }
                        foreach (var old in Directory.GetFiles(InstallDir, "*.exe")) {
                            try { File.Delete(old); } catch { }
                        }
                        if (File.Exists(dest)) File.Delete(dest);
                        File.Move(part, dest);
                        SafeInvoke(() => {
                            remoteClassicVer = remoteVer;
                            Log(AppState.T("logDownloaded") + " " + fileName);
                            RefreshStatus();
                        });
                    }
                } catch (Exception ex) {
                    SafeInvoke(() => Log(AppState.T("logGhErr") + " " + ex.Message));
                }});
}
private void DownloadInstaller() {
CheckAndDownloadInstaller(true);
}
private string GetLatestBackupIni() {
string bkDir = Path.Combine(AppState.ServiceDir, "BackupINI");
if (!Directory.Exists(bkDir)) return "";
return Directory.GetFiles(bkDir, "*.ini").OrderByDescending(f => File.GetLastWriteTime(f)).FirstOrDefault() ?? "";
}
private void LaunchExtAppAndWait(string rExe, string rArgs) {
var psi = new ProcessStartInfo(rExe, rArgs ?? "") {
WorkingDirectory = Path.GetDirectoryName(rExe),                UseShellExecute = true
};
using (var p = Process.Start(psi)) {
if (p != null) {
try { p.WaitForInputIdle(3500); } catch { }
Thread.Sleep(500);
}
}
}private void InstallSandboxie() {
if (!EnsureAdminRights()) return;
if (QueryServiceState("SbieSvc") != "NOT_INSTALLED" || QueryServiceState("SbieDrv") != "NOT_INSTALLED") {
Log(AppState.T("logAlreadyInst"));
RefreshStatus();
return;
}
string inst = Directory.GetFiles(InstallDir, "*.exe").FirstOrDefault();
if (string.IsNullOrEmpty(inst)) {
MessageBox.Show(AppState.T("srvInstMissing"), "SbieSE", MessageBoxButtons.OK, MessageBoxIcon.Warning);
return;
}
if (!File.Exists(SevenZipPath)) {
MessageBox.Show("7z.exe not found in " + AppState.ServiceDir, "SbieSE", MessageBoxButtons.OK, MessageBoxIcon.Error);
return;
}
try {
Log(string.Format(AppState.T("logUnpacking"), Path.GetFileName(inst)));
Directory.CreateDirectory(SandboxieDir);
char q = '"';
int rc7z = RunHidden(SevenZipPath, "x " + q + inst + q + " -o" + q + SandboxieDir + q + " -y");
if (rc7z != 0) throw new Exception("7z.exe exit code: " + rc7z);
string iniPath = Path.Combine(SandboxieDir, "Sandboxie.ini");
string bkIni = GetLatestBackupIni();
if (!string.IsNullOrEmpty(bkIni) && File.Exists(bkIni)) {
File.Copy(bkIni, iniPath, true);
Log(AppState.T("srvCopiedIni") + " " + Path.GetFileName(bkIni));
} else if (!File.Exists(iniPath)) {
string nl = Environment.NewLine;
string[] defLines = {
"[GlobalSettings]",
"FileRootPath=",
"Language=",
"TemplateReject=OnScreenKeyboard",
"TemplateReject=WindowsLive",
"TemplateReject=Edge_Fix",
"TemplateReject=OfficeLicensing",
"",
"[DefaultBox]",
"ConfigLevel=10",
"AutoRecover=n",
"Enabled=y",
"BoxNameTitle=n",
"",
"[UserSettings_Portable]",
"SbieCtrl_UserName=Portable",
"SbieCtrl_EnableLogonStart=y",
"SbieCtrl_EnableAutoStart=y",
"SbieCtrl_Hidden=y",
"SbieCtrl_ShowWelcome=n",
"SbieCtrl_ReSyncContextMenu=n",
"SbieCtrl_NextUpdateCheck=-1",
"SbieCtrl_UpdateCheckNotify=y",
"SbieCtrl_HideWindowNotify=n",
"SbieCtrl_AddDesktopIcon=n",
"SbieCtrl_AddQuickLaunchIcon=n",
"SbieCtrl_AddContextMenu=y",
"SbieCtrl_AddSendToMenu=n",
"SbieCtrl_ShortcutNotify=n",
"SbieCtrl_AutoApplySettings=y",
"SbieCtrl_SettingChangeNotify=n",
"SbieCtrl_TerminateNotify=y",
"SbieCtrl_TerminateWarn=n",
"SbieCtrl_ExplorerNotify=n",
"SbieCtrl_ExplorerWarn=y",
"SbieCtrl_EditConfNotify=n",
"SbieCtrl_ReloadConfNotify=n",
"SbieCtrl_ProcSettingsNotify=n",
"SbieCtrl_ShouldDeleteNotify=n",
"SbieCtrl_AutoRunSoftCompat=n",
""
};
File.WriteAllText(iniPath, string.Join(nl, defLines), Encoding.Unicode);
Log(AppState.T("srvCreatedIni"));
}
Environment.SetEnvironmentVariable("SBP", AppState.SbpDir, EnvironmentVariableTarget.User);
RunHidden("cmd.exe", "/c setx SBP " + q + AppState.SbpDir + q);
Log(AppState.T("srvEnvSet") + AppState.SbpDir);
string langDec = "1049";
try {
object hexLang = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Nls\Language", "InstallLanguage", null);
if (hexLang != null) {
int parsed = Convert.ToInt32(hexLang.ToString().Trim(), 16);
if (parsed > 0) langDec = parsed.ToString();
}
} catch { }
string iniTxt = AppState.ReadTextAuto(iniPath);
var lines = iniTxt.Replace("\r\n", "\n").Split('\n');
bool inGlob = false, hasGlob = false, setRoot = false, setLang = false;
string rootVal = "FileRootPath=" + Path.Combine(SandboxRoot, "%SANDBOX%");
string langVal = "Language=" + langDec;                var outLines = new List<string>();
foreach (var ln in lines) {
string tr = ln.Trim();
if (tr.StartsWith("[") && tr.EndsWith("]")) {
if (inGlob) {
if (!setRoot) { outLines.Add(rootVal); setRoot = true; }
if (!setLang) { outLines.Add(langVal); setLang = true; }
}
inGlob = tr.Equals("[GlobalSettings]", StringComparison.OrdinalIgnoreCase);
if (inGlob) hasGlob = true;
outLines.Add(ln);
} else if (inGlob && tr.StartsWith("FileRootPath=", StringComparison.OrdinalIgnoreCase)) {
outLines.Add(rootVal); setRoot = true;
} else if (inGlob && tr.StartsWith("Language=", StringComparison.OrdinalIgnoreCase)) {
outLines.Add(langVal); setLang = true;
} else {
outLines.Add(ln);
}
}
if (!hasGlob) {
outLines.Insert(0, "");
outLines.Insert(0, langVal);
outLines.Insert(0, rootVal);
outLines.Insert(0, "[GlobalSettings]");
} else if (inGlob) {
if (!setRoot) outLines.Add(rootVal);
if (!setLang) outLines.Add(langVal);
}
File.WriteAllText(iniPath, string.Join(Environment.NewLine, outLines), Encoding.Unicode);
Log("[GlobalSettings]: FileRootPath & Language=" + langDec);
string kmd = Path.Combine(SandboxieDir, "$PLUGINSDIR", "KmdUtil.exe");
string svc = Path.Combine(SandboxieDir, "SbieSvc.exe");
string drv = Path.Combine(SandboxieDir, "SbieDrv.sys");
string msg = Path.Combine(SandboxieDir, "SbieMsg.dll");
Log(AppState.T("srvRegSvc"));
int rcSvc = RunHidden(kmd, "install SbieSvc " + q + svc + q + " " + q + "Display=Sandboxie Service" + q + " type=own start=auto group=UIGroup " + q + "msgfile=" + msg + q);
if (rcSvc != 0) throw new Exception("SbieSvc install error: " + rcSvc);
int rcDrv = RunHidden(kmd, "install SbieDrv " + q + drv + q + " type=kernel start=demand " + q + "msgfile=" + msg + q + " altitude=86900");
if (rcDrv != 0) throw new Exception("SbieDrv install error: " + rcDrv);
try {
int langDword = 1049;
int.TryParse(langDec, out langDword);
Registry.SetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\SbieSvc", "Language", langDword, RegistryValueKind.DWord);
Log(AppState.T("srvLangReg") + " " + langDec);
} catch { }
SyncAllStartupShortcuts();
foreach (var app in AppState.ExtApps) {
if (string.IsNullOrWhiteSpace(app.Exe)) continue;
if (app.Disabled) {
Log(AppState.T("srvSkipDis") + " " + (string.IsNullOrEmpty(app.Name) ? app.Exe : app.Name));
continue;
}
string rExe = ExpandSbp(app.Exe);
string rArgs = ExpandSbp(app.Args);
if (File.Exists(rExe)) {
try {
string label = string.IsNullOrEmpty(app.Name) ? rExe : app.Name;
Log(AppState.T("srvWaitApp") + " " + label + "...");
LaunchExtAppAndWait(rExe, rArgs);
Log(AppState.T("srvAppLoaded") + " " + label);
} catch (Exception runEx) {
Log(string.Format(AppState.T("logRunErr"), rExe, runEx.Message));
}
} else {
Log(AppState.T("srvSkipMiss") + " " + rExe);
}
}
int rcStart = RunHidden(kmd, "start SbieSvc");
if (rcStart != 0) throw new Exception("SbieSvc start error: " + rcStart);
string ctrl = Path.Combine(SandboxieDir, "SbieCtrl.exe");
if (File.Exists(ctrl)) Process.Start(ctrl, "/sync");
Log(AppState.T("logInstDone"));
RefreshStatus();
RenderExtApps();
} catch (Exception ex) {
Log("ERR: " + ex.Message);
}
}
private void StartSandboxie() {
    try {
        Log(AppState.T("srvStartingSvc"));
        var running = WinApi.GetRunningProcessNames();
        foreach (var app in AppState.ExtApps.Where(a => !a.Disabled && a.Autorun && !string.IsNullOrWhiteSpace(a.Exe))) {
            string exe = ExpandSbp(app.Exe);
            string proc = Path.GetFileNameWithoutExtension(exe);
            if (File.Exists(exe) && (string.IsNullOrEmpty(proc) || !running.Contains(proc))) {
                try {
                    Log(AppState.T("srvStartAuto") + " " + (string.IsNullOrEmpty(app.Name) ? exe : app.Name) + "...");
                    LaunchExtAppAndWait(exe, ExpandSbp(app.Args));
                } catch (Exception runEx) {
                    Log(string.Format(AppState.T("logRunErr"), exe, runEx.Message));
                }
            }
        }string kmd = Path.Combine(SandboxieDir, "$PLUGINSDIR", "KmdUtil.exe");
if (File.Exists(kmd)) RunHidden(kmd, "start SbieSvc");
else RunHidden("sc.exe", "start SbieSvc");
string ctrl = Path.Combine(SandboxieDir, "SbieCtrl.exe");
if (File.Exists(ctrl)) Process.Start(ctrl, "/sync");
Log(AppState.T("logStarted"));
RefreshStatus();
RenderExtApps();
} catch (Exception ex) {
Log("ERR: " + ex.Message);
}
}        private bool EnsureAdminRights() {
            try {
                using (var id = System.Security.Principal.WindowsIdentity.GetCurrent()) {
                    var p = new System.Security.Principal.WindowsPrincipal(id);
                    if (p.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator)) return true;
                }
            } catch { }
            try {
                var psi = new ProcessStartInfo(Application.ExecutablePath) {
                    UseShellExecute = true,
                    Verb = "runas"
                };
                Process.Start(psi);
                Application.Exit();
            } catch (Exception ex) {
                Log("Admin elevation canceled: " + ex.Message);
            }
            return false;
        }

        private List<string> GetActiveSandboxes() {
            if (QueryServiceState("SbieSvc") != "RUNNING" && QueryServiceState("SbieDrv") != "RUNNING") return new List<string>();
return WinApi.QueryActiveSandboxesNative(Path.Combine(SandboxieDir, "SbieDll.dll"));
}
private void StopExtApps() {
    var running = WinApi.GetRunningProcessNames();
    foreach (var app in AppState.ExtApps) {
        if (string.IsNullOrWhiteSpace(app.Exe)) continue;
        string exeName = Path.GetFileName(ExpandSbp(app.Exe));
        string procName = Path.GetFileNameWithoutExtension(exeName);
        if (!string.IsNullOrEmpty(procName) && running.Contains(procName)) {
            WinApi.KillProcessByName(procName);
            Log(AppState.T("srvCloseApp") + " " + (string.IsNullOrEmpty(app.Name) ? exeName : app.Name));
        }
    }
}        private void StopSandboxie() {
            if (!EnsureAdminRights()) return;
            var activeBoxes = GetActiveSandboxes();
            if (activeBoxes.Count > 0) {
                string boxStr = string.Format(AppState.T("srvActivePids"), activeBoxes.Count, string.Join(", ", activeBoxes));
                Log(AppState.T("logStopCanceled") + " " + boxStr);
                MessageBox.Show(boxStr + Environment.NewLine + AppState.T("srvActiveWarn"), "SbieSE", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            StopExtApps();
            Log(AppState.T("srvStoppingSvc"));
            string ctrlExe = Path.Combine(SandboxieDir, "SbieCtrl.exe");
if (File.Exists(ctrlExe) && WinApi.GetRunningProcessNames().Contains("SbieCtrl")) {
try { RunHidden(ctrlExe, "/exit"); Thread.Sleep(300); } catch { }
}WinApi.KillProcessByName("SbieCtrl");
            string kmd = Path.Combine(SandboxieDir, "$PLUGINSDIR", "KmdUtil.exe");
            if (File.Exists(kmd)) {
                int r1 = RunHidden(kmd, "stop SbieSvc");
                int r2 = RunHidden(kmd, "stop SbieDrv");
                if (r1 != 0 || r2 != 0) Log("KmdUtil stop -> SbieSvc:" + r1 + ", SbieDrv:" + r2);
            }
            RunHidden("sc.exe", "stop SbieSvc");
            RunHidden("sc.exe", "stop SbieDrv");
            Thread.Sleep(250);
            Log(AppState.T("logStopped"));
            RefreshStatus();
            RenderExtApps();
        }

        private void UninstallSandboxie() {
            if (!EnsureAdminRights()) return;
            var activeBoxes = GetActiveSandboxes();
            if (activeBoxes.Count > 0) {
                string boxStr = string.Format(AppState.T("srvActivePids"), activeBoxes.Count, string.Join(", ", activeBoxes));
                Log(AppState.T("logUninstCanceled") + " " + boxStr);
                MessageBox.Show(boxStr + Environment.NewLine + AppState.T("srvActiveWarn"), "SbieSE", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (MessageBox.Show(AppState.T("srvUninstConfirm"), AppState.T("confirmTitle"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            try {
                string bkDir = Path.Combine(AppState.ServiceDir, "BackupINI");
                Directory.CreateDirectory(bkDir);
                string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string iniSrc = Path.Combine(SandboxieDir, "Sandboxie.ini");
                string tplSrc = Path.Combine(SandboxieDir, "Templates.ini");
                if (File.Exists(iniSrc)) File.Copy(iniSrc, Path.Combine(bkDir, "Sandboxie_uninst_" + stamp + ".ini"), true);
                if (File.Exists(tplSrc)) File.Copy(tplSrc, Path.Combine(bkDir, "Templates_uninst_" + stamp + ".ini"), true);
                Log(AppState.T("logBackupDone"));
            } catch { }

            StopExtApps();
            WinApi.KillProcessByName("SbieCtrl");

            Log(AppState.T("srvDelSvcs"));
            string kmd = Path.Combine(SandboxieDir, "$PLUGINSDIR", "KmdUtil.exe");
            if (File.Exists(kmd)) {
                RunHidden(kmd, "stop SbieSvc");
                RunHidden(kmd, "stop SbieDrv");
                int d1 = RunHidden(kmd, "delete SbieSvc");
                int d2 = RunHidden(kmd, "delete SbieDrv");
                if (d1 != 0 || d2 != 0) Log("KmdUtil delete -> SbieSvc:" + d1 + ", SbieDrv:" + d2);
            }
            RunHidden("sc.exe", "stop SbieSvc");
            RunHidden("sc.exe", "delete SbieSvc");
            RunHidden("sc.exe", "stop SbieDrv");
            RunHidden("sc.exe", "delete SbieDrv");
            Thread.Sleep(300);
Log(AppState.T("srvDelFld"));
try {
foreach (var f in Directory.GetFiles(SandboxieDir)) { try { File.Delete(f); } catch { } }
foreach (var d in Directory.GetDirectories(SandboxieDir)) { try { Directory.Delete(d, true); } catch { } }
} catch { }
Log(AppState.T("srvCleanReg"));
RunHidden("reg.exe", @"delete ""HKCU\Software\Classes\Folder\shell\sandbox"" /f");
RunHidden("reg.exe", @"delete ""HKCR\*\shell\sandbox"" /f");
RunHidden("reg.exe", @"delete ""HKCR\CLSID\{98E6BD24-2D93-41A5-BC6D-CB7C1507318B}"" /f");RunHidden("reg.exe", @"delete ""HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Run"" /v ""SandboxieControl"" /f");
RunHidden("reg.exe", @"delete ""HKCU\Environment"" /v ""SBP"" /f");
try { Environment.SetEnvironmentVariable("SBP", null, EnvironmentVariableTarget.User); } catch { }
try {
string startupDir = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
if (Directory.Exists(startupDir)) {
foreach (var oldLnk in Directory.GetFiles(startupDir, "SbieSE_*.lnk")) { try { File.Delete(oldLnk); } catch { } }
}
} catch { }
Log(AppState.T("logUninstDone"));
RefreshStatus();
RenderExtApps();
}
private void SaveShortcut() {
string exe = tbLnkExe.Text.Trim();
if (string.IsNullOrEmpty(exe)) return;
string box = cbLnkBox.SelectedItem != null ? cbLnkBox.SelectedItem.ToString() : "DefaultBox";
string name = string.IsNullOrWhiteSpace(tbLnkName.Text) ? Path.GetFileNameWithoutExtension(exe) : tbLnkName.Text.Trim();
string dir = string.IsNullOrWhiteSpace(tbLnkDir.Text) ? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory) : ExpandSbp(tbLnkDir.Text.Trim());
if (dir.Equals("%Desktop%", StringComparison.OrdinalIgnoreCase)) dir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
Directory.CreateDirectory(dir);
string lnk = Path.Combine(dir, name + ".lnk");
char s = Path.DirectorySeparatorChar;
string target = "%SBP%" + s + "Service" + s + "Sandboxie" + s + "Start.exe";
char q = '"';
string args = "/box:" + box + " " + q + exe + q + (string.IsNullOrWhiteSpace(tbLnkArgs.Text) ? "" : " " + tbLnkArgs.Text.Trim());
string ico = (string.IsNullOrWhiteSpace(tbLnkIco.Text) ? exe : tbLnkIco.Text.Trim()) + "," + (string.IsNullOrWhiteSpace(tbLnkIdx.Text) ? "0" : tbLnkIdx.Text.Trim());
WinApi.CreateShortcut(lnk, target, args, Path.GetDirectoryName(exe), ico, name);
Log(AppState.T("logLnkSaved") + " " + lnk);
}
private void LoadShortcut() {
            using (var d = new OpenFileDialog { Filter = "Shortcuts (*.lnk)|*.lnk", DereferenceLinks = false }) {
                if (d.ShowDialog() != DialogResult.OK) return;
                string tgt, args, ico;
                WinApi.ReadShortcut(d.FileName, out tgt, out args, out ico);
                tbLnkName.Text = Path.GetFileNameWithoutExtension(d.FileName);
                int bIdx = args.IndexOf("/box:", StringComparison.OrdinalIgnoreCase);
                if (bIdx >= 0) {
                    int bEnd = args.IndexOf(' ', bIdx);
                    string bToken = bEnd > bIdx ? args.Substring(bIdx, bEnd - bIdx) : args.Substring(bIdx);
                    cbLnkBox.SelectedItem = bToken.Substring(5).Trim('"');
                    args = args.Replace(bToken, "").Trim();
                }
                tbLnkExe.Text = args;
                var icParts = ico.Split(',');
                tbLnkIco.Text = Theme.At(icParts, 0);
                tbLnkIdx.Text = !string.IsNullOrEmpty(Theme.At(icParts, 1)) ? Theme.At(icParts, 1) : "0";
                Log(AppState.T("logLnkLoaded") + " " + d.FileName);
            }
        }

        private void ApplyFolderIcon(string icoPath, string idx) {
if (cbIcoBox.SelectedItem == null || string.IsNullOrEmpty(icoPath)) return;
string boxDir = Path.Combine(SandboxRoot, cbIcoBox.SelectedItem.ToString());
Directory.CreateDirectory(boxDir);
string deskIni = Path.Combine(boxDir, "desktop.ini");
if (File.Exists(deskIni)) File.SetAttributes(deskIni, FileAttributes.Normal);
string nl = Environment.NewLine;
            string content = "[.ShellClassInfo]" + nl + "IconFile=" + icoPath + nl + "IconIndex=" + idx + nl + "IconResource=" + icoPath + "," + idx + nl;
            File.WriteAllText(deskIni, content, Encoding.Unicode);
File.SetAttributes(deskIni, FileAttributes.Hidden | FileAttributes.System);
File.SetAttributes(boxDir, File.GetAttributes(boxDir) | FileAttributes.ReadOnly);
WinApi.SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero);
Log(AppState.T("logIconApplied") + " " + cbIcoBox.SelectedItem);
}        private void MarkAppsDirty(bool dirty) {
if (btnAppSave != null) {
btnAppSave.Enabled = dirty;
btnAppSave.BackColor = dirty ? Theme.AccentGreen : Theme.BgHover;
}
}private void SyncAllStartupShortcuts() {
            try {
                string startupDir = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
                if (string.IsNullOrEmpty(startupDir)) {
                    Log(AppState.T("logStartupEmpty"));
                    return;
                }
                Directory.CreateDirectory(startupDir);
                foreach (var oldLnk in Directory.GetFiles(startupDir, "SbieSE_*.lnk")) {
                    try { File.Delete(oldLnk); } catch { }
                }
                int idx = 1, created = 0;
                foreach (var app in AppState.ExtApps) {
                    if (!app.Autorun || app.Disabled) continue;
                    string rawExe = AppState.ExpandRelPath(app.Exe);
                    if (string.IsNullOrWhiteSpace(rawExe)) continue;
                    string exe = Path.GetFullPath(rawExe);
                    if (!File.Exists(exe)) {
                        Log(AppState.T("logStartupSkip") + " " + exe);
                        continue;
                    }
                    string rawName = !string.IsNullOrWhiteSpace(app.Name) ? app.Name.Trim() : Path.GetFileNameWithoutExtension(exe);
                    foreach (char c in Path.GetInvalidFileNameChars()) rawName = rawName.Replace(c, '_');
                    string lnkPath = Path.Combine(startupDir, "SbieSE_" + rawName + ".lnk");
                    if (File.Exists(lnkPath)) lnkPath = Path.Combine(startupDir, "SbieSE_" + rawName + "_" + (idx++) + ".lnk");
                    WinApi.CreateShortcut(lnkPath, exe, AppState.ExpandRelPath(app.Args), Path.GetDirectoryName(exe), exe + ",0", app.Name);
                    created++;
                }
                if (created > 0) Log(string.Format(AppState.T("logStartupCreated"), created, startupDir));
} catch (Exception ex) {
Log(AppState.T("logStartupErr") + " " + ex.Message);
            }
        }
        public void RenderExtApps() {
            flowApps.SuspendLayout();
            Theme.ClearControls(flowApps);
            var running = WinApi.GetRunningProcessNames();
            int g = Theme.Gap;
            int rowW = Math.Max(430, (cardApps != null ? cardApps.Width : 890) - 6);
flowApps.Left = 3;
flowApps.Width = rowW;

            for (int i = 0; i < AppState.ExtApps.Count; i++) {
                var app = AppState.ExtApps[i];
                int idx = i;
                string fullExe = ExpandSbp(app.Exe);
                string procName = Path.GetFileNameWithoutExtension(fullExe).ToLowerInvariant();
                bool isRun = !string.IsNullOrEmpty(procName) && running.Contains(procName);

                var row = new Panel { Width = rowW, Height = 26, BackColor = Color.Transparent, Margin = new Padding(0, 0, 0, g) };

                var tbN = MakeTb(0, 0, 150, app.Name, AppState.T("srvAppNamePh"));
var tbP = MakeTb(153, 0, 320, app.Exe, AppState.T("srvAppExePh"));
var tbA = MakeTb(476, 0, 140, app.Args, AppState.T("lnkArgsPh"));

                tbN.ForeColor = app.Disabled ? Theme.TextSub : Theme.AccentOrange;
                tbP.ForeColor = (string.IsNullOrEmpty(app.Exe) || File.Exists(fullExe)) ? Theme.TextMain : Theme.AccentRedText;

                tbN.TextChanged += (s, e) => { app.Name = tbN.Text; MarkAppsDirty(true); };
                tbP.TextChanged += (s, e) => {
                    app.Exe = AppState.ToRelPath(tbP.Text);
                    string fe = ExpandSbp(app.Exe);
                    tbP.ForeColor = (string.IsNullOrEmpty(app.Exe) || File.Exists(fe)) ? Theme.TextMain : Theme.AccentRedText;
                    MarkAppsDirty(true);
                };
                tbA.TextChanged += (s, e) => { app.Args = tbA.Text; MarkAppsDirty(true); };

                var bOpen = MakeBtn("", Theme.BgHover, 26, "folder");
                Theme.SetTip(bOpen, AppState.T("srvAppOpenTip"));
                bOpen.Click += (s, e) => {
                    using (var d = new OpenFileDialog { Filter = "Executables (*.exe)|*.exe|All files (*.*)|*.*", InitialDirectory = AppState.SbpDir }) {
                        if (d.ShowDialog() == DialogResult.OK) {
                            tbP.Text = ToSbp(d.FileName);
                            if (string.IsNullOrWhiteSpace(tbN.Text)) tbN.Text = Path.GetFileNameWithoutExtension(d.FileName);
                        }
                    }
                };

                var bRun = MakeBtn("", isRun ? Theme.AccentWarn : Theme.AccentGreen, 26, isRun ? "stop" : "play");
                Theme.SetTip(bRun, isRun ? AppState.T("srvAppStopTip") : AppState.T("srvAppStartTip"));
                bRun.Click += (s, e) => {
                    string curExe = ExpandSbp(app.Exe);
                    string curProc = Path.GetFileNameWithoutExtension(curExe).ToLowerInvariant();
                    bool curRun = !string.IsNullOrEmpty(curProc) && WinApi.GetRunningProcessNames().Contains(curProc);
if (curRun) {
WinApi.KillProcessByName(curProc);
} else if (File.Exists(curExe)) {try { Process.Start(new ProcessStartInfo(curExe, ExpandSbp(app.Args)) { WorkingDirectory = Path.GetDirectoryName(curExe) }); }
                        catch (Exception ex) { Log(string.Format(AppState.T("logRunErr"), app.Name, ex.Message)); }
                    }
                    Thread.Sleep(250);
                    RenderExtApps();
                };                var bDis = MakeBtn("", app.Disabled ? Theme.AccentGreen : Theme.AccentWarn, 26, app.Disabled ? "check" : "disable");
                Theme.SetTip(bDis, app.Disabled ? AppState.T("srvAppEnTip") : AppState.T("srvAppDisTip"));
                bDis.Click += (s, e) => { app.Disabled = !app.Disabled; MarkAppsDirty(true); RenderExtApps(); };

                var bAuto = MakeBtn("", app.Autorun ? Theme.AccentBlue : Theme.BgHover, 26, "rocket");
                Theme.SetTip(bAuto, app.Autorun ? AppState.T("srvAppAutoOnTip") : AppState.T("srvAppAutoOffTip"));
                bAuto.Click += (s, e) => { app.Autorun = !app.Autorun; MarkAppsDirty(true); RenderExtApps(); };

                var bDel = MakeBtn("", Theme.AccentRed, 26, "del");
                Theme.SetTip(bDel, AppState.T("srvAppDelTip"));
                bDel.Click += (s, e) => {
                    AppState.ExtApps.RemoveAt(idx);
                    MarkAppsDirty(true);
                    RenderExtApps();
                };
                int bx = rowW - 26;
                foreach (var b in new[] { bDel, bAuto, bDis, bRun, bOpen }) {
                    b.Top = 0;
                    b.Height = 26;
                    b.Margin = new Padding(0);
                    b.Left = bx;
                    bx -= (26 + g);
                }
                int fieldsRight = bOpen.Left - g;
                int wName = 150;
                int rem = Math.Max(180, fieldsRight - wName - g * 2);
                int wPath = (int)(rem * 0.68);
                int wArgs = Math.Max(80, fieldsRight - wName - wPath - g * 2);
                Control hN = tbN.Parent != null ? tbN.Parent : (Control)tbN;
                Control hP = tbP.Parent != null ? tbP.Parent : (Control)tbP;
                Control hA = tbA.Parent != null ? tbA.Parent : (Control)tbA;
                hN.Left = 0; hN.Top = 0; hN.Height = 26; hN.Width = wName;
                hP.Left = hN.Right + g; hP.Top = 0; hP.Height = 26; hP.Width = wPath;
                hA.Left = hP.Right + g; hA.Top = 0; hA.Height = 26; hA.Width = wArgs;
                row.Controls.AddRange(new Control[] { hN, hP, hA, bOpen, bRun, bDis, bAuto, bDel });
                flowApps.Controls.Add(row);
            }
            int listH = AppState.ExtApps.Count == 0 ? 0 : (AppState.ExtApps.Count * 26 + (AppState.ExtApps.Count - 1) * g);
            flowApps.Height = listH;
            if (cardApps != null) {
                cardApps.Height = AppState.ExtApps.Count == 0 ? 32 : (32 + listH + 3);
                var sfp = cardApps.Parent != null ? cardApps.Parent.Parent as SmoothFlowPanel : null;
                if (sfp != null) { sfp.SyncScrollBar(); sfp.Invalidate(true); }
            }
            flowApps.ResumeLayout();
}    }

    public class FlatTabControl : TabControl {
        private bool adjustingSize = false;
        public FlatTabControl() {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }
        public override Rectangle DisplayRectangle {
            get { return new Rectangle(0, ItemSize.Height, Width, Math.Max(0, Height - ItemSize.Height)); }
        }
        private void FitTabsToWidth() {
            if (adjustingSize || TabCount == 0 || Width < 60) return;
            int w = Math.Max(40, (Width - 6) / TabCount);
            if (ItemSize.Width != w || ItemSize.Height != 26) {
                adjustingSize = true;
                try { ItemSize = new Size(w, 26); } finally { adjustingSize = false; }
            }
        }
        protected override void OnHandleCreated(EventArgs e) {
            base.OnHandleCreated(e);
            FitTabsToWidth();
        }
        protected override void OnResize(EventArgs e) {
            base.OnResize(e);
            FitTabsToWidth();
        }
        protected override void OnPaint(PaintEventArgs e) {
            e.Graphics.Clear(Theme.BgInput);
            for (int i = 0; i < TabCount; i++) {
                Rectangle r = GetTabRect(i);
                r = new Rectangle(r.X - 2, 0, (i == TabCount - 1) ? (Width - r.X + 2) : (r.Width + 2), ItemSize.Height);
                OnDrawItem(new DrawItemEventArgs(e.Graphics, Font, r, i, i == SelectedIndex ? DrawItemState.Selected : DrawItemState.None));
            }
            using (var pen = new Pen(Theme.BorderSubtle, 1))
                e.Graphics.DrawLine(pen, 0, ItemSize.Height, Width, ItemSize.Height);
        }
    }

    public class MainForm : Form {
        FlatTabControl tabs;
        RefTabControl tabRef;
        EditorTabControl tabEd;
        DiffTabControl tabDiff;
        FavTabControl tabFav;
        ServiceTabControl tabSrv;
        ComboBox cbLang;

        protected override void WndProc(ref Message m) {
            if (m.Msg == 0x0231) {
                Theme.SetRedraw(tabs, false);
            } else if (m.Msg == 0x0232) {
                Theme.SetRedraw(tabs, true);
                tabs.Invalidate(true);
            }
            base.WndProc(ref m);
        }
        public MainForm() {
            AppState.LoadConfig();
            Text = AppState.T("appTitle");
            KeyPreview = true;
            KeyDown += (s, e) => {
                if (e.Control && e.KeyCode == Keys.S) {
                    if (tabDiff.ComputeDiffCount() > 0) { tabEd.SaveIniToDisk(); if (tabs.SelectedIndex == 2) tabDiff.RenderDiff(); }
                    e.SuppressKeyPress = true;
                } else if (e.Control && e.KeyCode == Keys.F) {
                    if (tabs.SelectedIndex == 0) tabRef.FocusSearch();
                    else if (tabs.SelectedIndex == 1) tabEd.FocusSearch();
                    e.SuppressKeyPress = true;
                } else if (e.KeyCode == Keys.F5) {
                    RefreshAllViews();
                    e.SuppressKeyPress = true;
                }
            };
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            FormBorderStyle = FormBorderStyle.Sizable;
            Padding = new Padding(0);
            DoubleBuffered = true;
            BackColor = Theme.BgMain;
            ForeColor = Theme.TextMain;
            Font = Theme.FontUi;
            StartPosition = FormStartPosition.Manual;
            Bounds = AppState.WinBounds;

            cbLang = new ComboBox { Width = 76, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Theme.BgInput, ForeColor = Theme.TextMain, Font = Theme.FontBold, FlatStyle = FlatStyle.Flat };
            Theme.FixHeight(cbLang);
            tabs = new FlatTabControl {
                Dock = DockStyle.Fill,
                Font = Theme.FontBold,
                DrawMode = TabDrawMode.OwnerDrawFixed,
                SizeMode = TabSizeMode.Fixed,
                ItemSize = new Size(168, 26),
                Padding = new Point(8, 3)
            };
            tabs.DrawItem += (s, e) => {
                bool isSel = (e.Index == tabs.SelectedIndex);
                Rectangle r = e.Bounds;
                e.Graphics.FillRectangle(Theme.GetBrush(isSel ? Color.FromArgb(30, 48, 76) : Theme.BgInput), r);
                if (isSel) e.Graphics.FillRectangle(Theme.GetBrush(Theme.AccentBlue), r.X, r.Bottom - 3, r.Width, 3);
                e.Graphics.DrawRectangle(Theme.GetPen(Theme.BorderSubtle), r.X, r.Y, r.Width - 1, r.Height - 1);

                string[] tabIcons = { "book", "edit", "diff", "star", "gear", "info" };
                string txt = tabs.TabPages.OfType<TabPage>().ElementAt(e.Index).Text;
                Color fg = isSel ? Theme.AccentBlue : Theme.TextSub;
                string icoKey = e.Index < tabIcons.Length ? tabIcons.ElementAt(e.Index) : "";
                if (!string.IsNullOrEmpty(icoKey)) {
                    e.Graphics.DrawImage(VectorIcons.Get(icoKey, fg, 18), r.X + 8, r.Y + (r.Height - 18) / 2, 18, 18);
                    TextRenderer.DrawText(e.Graphics, txt, isSel ? Theme.FontBold : Theme.FontUi, new Rectangle(r.X + 30, r.Y, r.Width - 34, r.Height), fg, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                } else {
                    TextRenderer.DrawText(e.Graphics, txt, isSel ? Theme.FontBold : Theme.FontUi, r, fg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
            };


            tabRef = new RefTabControl();
            tabEd = new EditorTabControl();
            tabDiff = new DiffTabControl();
            tabFav = new FavTabControl();
            tabSrv = new ServiceTabControl();

            var aboutFlow = new SmoothFlowPanel { Dock = DockStyle.Fill, Padding = new Padding(3) };Label lblAbMainH = null, lblAbMainB = null, lblAbFeatH = null, lblAbFeatB = null, lblAbPathH = null, lblAbPathB = null;
Func<Action<Label, Label>, Panel> makeAboutBlock = bind => {
var card = Theme.Card(860, 60);
var lh = new Label { ForeColor = Theme.AccentBlue, Font = Theme.FontTitle, Left = 6, Top = 4, AutoSize = true };
var lb = new Label { ForeColor = Theme.TextDesc, Font = Theme.FontUi, Left = 6, Top = 26, Width = 840 };
card.Controls.AddRange(new Control[] { lh, lb });
if (bind != null) bind(lh, lb);
return card;
};
Action layoutAboutCards = () => {
int aw = Math.Max(360, aboutFlow.ClientWidth - 6);
aboutFlow.SuspendLayout();
foreach (Control c in aboutFlow.Controls) {
c.Width = aw;
if (c.Controls.Count >= 2) {
var lb = c.Controls[1];
int bw = aw - 12;
int bh = TextRenderer.MeasureText(lb.Text, lb.Font, new Size(bw, 0), TextFormatFlags.WordBreak).Height + 4;
lb.Width = bw;
lb.Height = bh;
c.Height = lb.Top + bh + 6;
}
}
aboutFlow.ResumeLayout(true);
};
Action refreshAboutTexts = () => {
string nlAbout = Environment.NewLine;
string appVer = string.IsNullOrWhiteSpace(Application.ProductVersion) ? "1.0.0" : Application.ProductVersion;
if (lblAbMainH != null) lblAbMainH.Text = AppState.T("aboutTitle");
if (lblAbMainB != null) lblAbMainB.Text =
AppState.T("aboutVerLbl") + " " + appVer + "   |   " + AppState.T("aboutAuthorLbl") + " DSAnd" + nlAbout +
AppState.T("aboutDesc");
if (lblAbFeatH != null) lblAbFeatH.Text = AppState.T("aboutFeatHdr");
if (lblAbFeatB != null) lblAbFeatB.Text =
AppState.T("aboutFeat1") + nlAbout +
AppState.T("aboutFeat2") + nlAbout +
AppState.T("aboutFeat3") + nlAbout +
AppState.T("aboutFeat4") + nlAbout +
AppState.T("aboutFeat5");
if (lblAbPathH != null) lblAbPathH.Text = AppState.T("aboutPathsHdr");
if (lblAbPathB != null) lblAbPathB.Text =
AppState.T("aboutPath1") + " " + AppState.ConfigIniPath + nlAbout +
AppState.T("aboutPath2") + nlAbout +
AppState.T("aboutPath3");
layoutAboutCards();
};
tabSrv.LangBox = cbLang;
var cAbMain = makeAboutBlock((h, b) => { lblAbMainH = h; lblAbMainB = b; });
var cAbFeatures = makeAboutBlock((h, b) => { lblAbFeatH = h; lblAbFeatB = b; });
var cAbPaths = makeAboutBlock((h, b) => { lblAbPathH = h; lblAbPathB = b; });
refreshAboutTexts();
aboutFlow.Resize += (s, e) => layoutAboutCards();

            aboutFlow.Controls.AddRange(new Control[] { cAbMain, cAbFeatures, cAbPaths });
tabs.SelectedIndexChanged += (s, e) => { if (tabs.SelectedIndex == 5) refreshAboutTexts(); };
var tpRef = WrapPage(AppState.T("tabRef"), tabRef);
var tpEd = WrapPage(AppState.T("tabEd"), tabEd);
var tpDiff = WrapPage(AppState.T("tabDiff"), tabDiff);
var tpFav = WrapPage(AppState.T("tabFav"), tabFav);
var tpSrv = WrapPage(AppState.T("tabSrv"), tabSrv);
var tpAbout = WrapPage(AppState.T("tabAbout"), aboutFlow);
            tabs.TabPages.AddRange(new TabPage[] { tpRef, tpEd, tpDiff, tpFav, tpSrv, tpAbout });

            Controls.Add(tabs);
            tabRef.OnSendToEditor = it => {
                if (AppState.EdSections.Count == 0) {
                    string nl = Environment.NewLine;
                    tabEd.ParseIniText("[GlobalSettings]" + nl + nl + "[DefaultBox]" + nl + "Enabled=y" + nl + "ConfigLevel=10" + nl, true);
                }
                string defVal = (!string.IsNullOrEmpty(it.SyntaxText) && it.SyntaxText.Contains("=")) ? (Theme.At(it.SyntaxText.Split('\n'), 0).Split('=').Skip(1).FirstOrDefault() ?? "").Trim() : "";
                var secs = AppState.EdSections.Where(s => !s.Name.Equals("Header", StringComparison.OrdinalIgnoreCase)).ToList();
                using (var dlg = Theme.Dialog(AppState.T("smTitle"), 380, 220)) {                    var lP = new Label { Text = it.Name, ForeColor = Theme.AccentOrange, Font = Theme.FontTitle, Left = 14, Top = 10, AutoSize = true };
                    var lS = new Label { Text = AppState.T("smSecLbl"), ForeColor = Theme.TextSub, Left = 14, Top = 36, AutoSize = true };
                    var cbS = new ComboBox { Left = 14, Top = 56, Width = 336, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Theme.BgInput, ForeColor = Theme.TextMain, FlatStyle = FlatStyle.Flat };
                    Theme.FixHeight(cbS);
                    foreach (var s in secs) cbS.Items.Add(s.Name);
                    if (cbS.Items.Count > 0) cbS.SelectedIndex = Math.Max(0, Math.Min(AppState.CurSecIdx, cbS.Items.Count - 1));
                    var lV = new Label { Text = AppState.T("smValLbl"), ForeColor = Theme.TextSub, Left = 14, Top = 88, AutoSize = true };
                    var tbV = new TextBox { Text = defVal, Left = 14, Top = 108, Width = 336, BackColor = Theme.BgInput, ForeColor = Theme.TextMain, Font = Theme.FontMono };
                    var bOk = new FlatBtn { Text = AppState.T("smInsert"), Left = 250, Top = 144, Width = 100, Height = 28, BackColor = Theme.AccentGreen, DialogResult = DialogResult.OK };
                    dlg.Controls.AddRange(new Control[] { lP, lS, cbS, lV, tbV, bOk }); dlg.AcceptButton = bOk;
                    if (dlg.ShowDialog(this) != DialogResult.OK || cbS.SelectedItem == null) return;
                    int tIdx = AppState.EdSections.FindIndex(s => s.Name == cbS.SelectedItem.ToString());
                    if (tIdx >= 0) { AppState.CurSecIdx = tIdx; AppState.EdSections[tIdx].Rows.Add(new EdRow { Key = it.Name, Val = tbV.Text }); tabEd.RefreshSectionsCombo(); tabs.SelectedIndex = 1; tabEd.RenderRows(it.Name); UpdateBadges(); }
                }
            };
tabRef.OnJumpToSectionKey = (sec, key) => {
tabs.SelectedIndex = 1;
tabEd.JumpToSectionAndKey(sec, key);
};
tabRef.OnFavoritesChanged = () => UpdateBadges();
tabFav.OnFavoritesChanged = () => { UpdateBadges(); tabRef.Invalidate(true); };
tabFav.OnOpenInRef = key => {
    tabs.SelectedIndex = 0;
    tabRef.SearchAndFocus(key);
};
tabRef.OnDescriptionsTranslated = () => {
    tabEd.RenderRows();
    if (tabs.SelectedIndex == 3) tabFav.RenderFavs();
};
tabEd.OnConfigMutated = () => {
UpdateBadges();
tabSrv.RefreshBoxLists();
};            tabEd.OnOpenInRef = key => {
                tabs.SelectedIndex = 0;
                tabRef.SearchAndFocus(key);
            };            tabDiff.GetCurrentIni = () => tabEd.BuildIniString();
            tabDiff.OnSaveRequested = () => { tabEd.SaveIniToDisk(); tabDiff.RenderDiff(); };
            tabDiff.OnDiscardRequested = () => { tabEd.ParseIniText(AppState.OriginalIniText, false); tabDiff.RenderDiff(); };
            tabDiff.OnApplyIniText = txt => { tabEd.ParseIniText(txt, false); UpdateBadges(); };
tabFav.OnApplyFavorites = (keys, secs) => {
foreach (var sName in secs) {
var sec = AppState.EdSections.FirstOrDefault(s => s.Name.Equals(sName, StringComparison.OrdinalIgnoreCase));
if (sec == null) continue;
foreach (var k in keys) {
string v;
AppState.FavVals.TryGetValue(k, out v);
sec.Rows.Add(new EdRow { Key = k, Val = v ?? "" });
}
}
tabs.SelectedIndex = 1;
tabEd.RenderRows();
UpdateBadges();
};
tabs.SelectedIndexChanged += (s, e) => {
    AppState.ActiveTabIdx = tabs.SelectedIndex;
    if (tabs.SelectedIndex == 2) tabDiff.RenderDiff();
    if (tabs.SelectedIndex == 3) tabFav.RenderFavs();
    if (tabs.SelectedIndex == 4) tabSrv.RefreshStatus(false);
    WinApi.TrimMemory();
};
Resize += (s, e) => { if (WindowState == FormWindowState.Minimized) WinApi.TrimMemory(); };cbLang.SelectedIndexChanged += (s, e) => {
if (cbLang.SelectedItem == null) return;
string newLang = cbLang.SelectedItem.ToString().ToLowerInvariant();
if (newLang == AppState.CurLang) return;
AppState.CurLang = newLang;
AppState.LoadLangIni(newLang);
AppState.SaveConfig();
TranslateUiAsync(newLang);
RefreshAllViews();
};
FormClosing += (s, e) => {
if (WindowState == FormWindowState.Normal) AppState.WinBounds = Bounds;
AppState.SaveConfig();
};            LoadInitialData();
            Shown += (s, e) => tabRef.RestoreScroll();
        }
private TabPage WrapPage(string title, Control c) {
            var tp = new TabPage(title) { BackColor = Theme.BgMain };
            tp.Controls.Add(c);
            return tp;
        }

        private void LoadInitialData() {
            string localSettings = Path.Combine(AppState.ActiveDir, "SbieSettings.ini");
            if (File.Exists(localSettings)) {
                AppState.ParseSbieSettings(AppState.ReadTextAuto(localSettings));
            } else {
                tabRef.SyncFromGitHub(false);
            }

            cbLang.Items.Clear();
            foreach (var lg in AppState.Langs.Keys) cbLang.Items.Add(lg.ToUpperInvariant());
            if (!cbLang.Items.Contains("EN")) cbLang.Items.Insert(0, "EN");
            if (!cbLang.Items.Contains("RU")) cbLang.Items.Insert(1, "RU");
            cbLang.SelectedItem = AppState.CurLang.ToUpperInvariant();

            string iniToLoad = AppState.SavedIniPath;
            if (string.IsNullOrEmpty(iniToLoad) || !File.Exists(iniToLoad)) {
                string portIni = Path.Combine(AppState.ServiceDir, "Sandboxie", "Sandboxie.ini");
                string winIni = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Sandboxie.ini");
                if (File.Exists(portIni)) iniToLoad = portIni;
                else if (File.Exists(winIni)) iniToLoad = winIni;
            }
            if (!string.IsNullOrEmpty(iniToLoad) && File.Exists(iniToLoad)) tabEd.LoadIniFile(iniToLoad);

            RefreshAllViews();
            if (!AppState.CurLang.Equals("en", StringComparison.OrdinalIgnoreCase))
                TranslateUiAsync(AppState.CurLang);
            if (AppState.ActiveTabIdx >= 0 && AppState.ActiveTabIdx < tabs.TabPages.Count)
                tabs.SelectedIndex = AppState.ActiveTabIdx;
            WinApi.TrimMemory();
        }

        private void RefreshAllViews() {
            Text = AppState.T("appTitle");
            AppState.ApplyRefLanguage();
            tabRef.ApplyUiLanguage();
            tabEd.ApplyUiLanguage();
            tabDiff.ApplyUiLanguage();
            tabFav.ApplyUiLanguage();
            tabSrv.ApplyUiLanguage();
            tabRef.ReloadFilters();
            tabRef.RenderCards();
            tabEd.UpdateAutocomplete();
            tabEd.RenderRows();
            tabFav.RenderFavs();
            tabDiff.RenderDiff();            UpdateTabTitles();
            UpdateBadges();
        }

                private void UpdateTabTitles() {
            var p = tabs.TabPages.OfType<TabPage>().ToArray();
            if (p.Length >= 6) {
                p.ElementAt(0).Text = AppState.T("tabRef");
                p.ElementAt(1).Text = AppState.T("tabEd");
                p.ElementAt(4).Text = AppState.T("tabSrv");
                p.ElementAt(5).Text = AppState.T("tabAbout");
            }
            tabs.Invalidate();
        }

        private void UpdateBadges() {
            var p = tabs.TabPages.OfType<TabPage>().ToArray();
            if (p.Length >= 4) {
                int diffCnt = tabDiff.ComputeDiffCount();
                bool dirty = diffCnt > 0;
                tabEd.SetHasChanges(dirty);
                tabDiff.SetHasChanges(dirty);
                p.ElementAt(2).Text = AppState.T("tabDiff") + (dirty ? " (" + diffCnt + ")" : "");
                int favCnt = AppState.Favorites.Count;
                p.ElementAt(3).Text = AppState.T("tabFav") + (favCnt > 0 ? " (" + favCnt + ")" : "");
            }
            tabs.Invalidate();
        }

        private void TranslateUiAsync(string lang) {
            if (string.IsNullOrEmpty(lang) || lang.Equals("en", StringComparison.OrdinalIgnoreCase)) return;
            ThreadPool.QueueUserWorkItem(_ => {
                var missing = AppState.UiEn.Where(kv => !AppState.UiCur.ContainsKey(kv.Key)).ToList();
                if (missing.Count == 0) return;
                bool anyChanged = false;
                const int batchSize = 35;
                for (int i = 0; i < missing.Count; i += batchSize) {
                    if (!AppState.CurLang.Equals(lang, StringComparison.OrdinalIgnoreCase)) break;
                    var chunk = missing.Skip(i).Take(batchSize).ToList();
                    var reqMap = new Dictionary<int, string>();
                    for (int j = 0; j < chunk.Count; j++) reqMap[j + 1] = chunk[j].Value;
                    var resMap = AppState.TranslateBatchGoogle(reqMap, lang, true);
                    for (int j = 0; j < chunk.Count; j++) {
                        string tr;
                        if (resMap.TryGetValue(j + 1, out tr) && !string.IsNullOrEmpty(tr)) {
                            AppState.UiCur[chunk[j].Key] = tr;
                            anyChanged = true;
                        }
                    }
                }
                if (anyChanged && AppState.CurLang.Equals(lang, StringComparison.OrdinalIgnoreCase)) {
                    AppState.SaveLangIni(lang);
                    Theme.SafeInvoke(this, RefreshAllViews);
                }
            });
        }

        [STAThread]
        static void Main() {
            try {
ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)12288 | SecurityProtocolType.Tls;
Application.EnableVisualStyles();
Application.SetCompatibleTextRenderingDefault(false);
WinApi.EnableDarkModeApp();
Application.Run(new MainForm());
            } catch (Exception ex) {
                string msg = ex.ToString();
                try { File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SbieSE_crash.log"), msg); } catch {}
                MessageBox.Show(msg, "SbieSE Startup Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
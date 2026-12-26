// COMB Portable v4
// ادغام دسته‌ای DWGها کنار هم با accoreconsole (بدون پنجرهٔ AutoCAD) — ظاهر مطابق DWG2PDF Portable v12.
// سازگار با C# 5 (csc.exe همراه ویندوز) - بدون Visual Studio، بدون NuGet.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace CombPortable
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try { Theme.Apply(Settings.Load().Light); } catch { }
            Application.Run(new MainForm());
        }
    }

    // ================================================================= تم: ویندوز ۱۱، آبی نفتی
    static class Theme
    {
        public static bool Light = false;
        public static Color Accent, AccentHover, AccentDark, AccentSoft, Bg, Card, Input, Border, Text, Muted,
                            Track, DisabledBg, DisabledFg, Good, Header, Idle, IdleText;
        static Color H(string h) { return ColorTranslator.FromHtml(h); }
        static Theme() { Apply(false); }

        public static void Apply(bool light)
        {
            Light = light;
            if (!light)
            {
                Accent = H("#1490D6"); AccentHover = H("#3AA8EC"); AccentDark = H("#0C6CA6"); AccentSoft = H("#10283A");
                Bg = H("#080C11"); Card = H("#10171F"); Input = H("#0A1017"); Border = H("#1F2D3A");
                Text = H("#E8EFF4"); Muted = H("#8DA2B1"); Track = H("#1B2733");
                DisabledBg = H("#141C25"); DisabledFg = H("#566878"); Good = H("#2FBF71");
                Header = H("#0A2438"); Idle = Color.FromArgb(120, 138, 152); IdleText = Color.FromArgb(176, 192, 204);
            }
            else
            {
                Accent = H("#1490D6"); AccentHover = H("#0E7BBB"); AccentDark = H("#0A5F96"); AccentSoft = H("#DCEEFA");
                Bg = H("#EEF2F6"); Card = H("#FFFFFF"); Input = H("#F6F8FA"); Border = H("#CBD5DF");
                Text = H("#14202B"); Muted = H("#506273"); Track = H("#DCE4EB");
                DisabledBg = H("#E6EBF0"); DisabledFg = H("#9AA7B3"); Good = H("#1FA35C");
                Header = H("#1A78B8"); Idle = Color.FromArgb(120, 138, 152); IdleText = Color.FromArgb(70, 86, 100);
            }
        }

        public static Font Ui(float size, FontStyle st) { return new Font("Segoe UI", size, st); }

        public static GraphicsPath Round(Rectangle r, int d)
        {
            GraphicsPath p = new GraphicsPath();
            if (d <= 0) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    class RoundButton : Button
    {
        public bool Primary;
        bool hover, down;

        public RoundButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            Font = Theme.Ui(9.5f, FontStyle.Regular);
            Height = 36;
            AutoSize = true;
            Margin = new Padding(4);
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            Size s = TextRenderer.MeasureText(Text, Font);
            return new Size(Math.Max(78, s.Width + 36), 36);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Card);
            Color bg, fg, bd;
            if (!Enabled) { bg = Theme.DisabledBg; fg = Theme.DisabledFg; bd = Theme.DisabledBg; }
            else if (Primary)
            {
                bg = down ? Theme.AccentDark : (hover ? Theme.AccentHover : Theme.Accent);
                fg = Color.White; bd = bg;
            }
            else
            {
                bg = down ? Theme.Track : (hover ? Theme.AccentSoft : Theme.Input);
                fg = Theme.Text; bd = hover ? Theme.AccentHover : Theme.Border;
            }
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Theme.Round(r, 10))
            {
                using (SolidBrush b = new SolidBrush(bg)) g.FillPath(b, p);
                using (Pen pen = new Pen(bd)) g.DrawPath(pen, p);
            }
            TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Width, Height), fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }

    // کارت سفید با گوشهٔ گرد و عنوان
    class Card : TableLayoutPanel
    {
        public Card(string title, bool fillContent)
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Card;
            ColumnCount = 1;
            RowCount = 2;
            Padding = new Padding(16, 12, 16, 14);
            Dock = DockStyle.Fill;
            Margin = new Padding(0, 0, 0, 10);
            AutoSize = !fillContent;
            Label l = new Label();
            l.Text = title;
            l.AutoSize = true;
            l.Font = Theme.Ui(10f, FontStyle.Bold);
            l.ForeColor = Theme.Accent;
            l.Margin = new Padding(0, 0, 0, 8);
            RowStyles.Add(new RowStyle(SizeType.AutoSize));
            RowStyles.Add(fillContent ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));
            Controls.Add(l, 0, 0);
        }

        public void SetContent(Control c)
        {
            c.Dock = DockStyle.Fill;
            Controls.Add(c, 0, 1);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Bg);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Theme.Round(r, 14))
            {
                using (SolidBrush b = new SolidBrush(Theme.Card)) g.FillPath(b, p);
                using (Pen pen = new Pen(Theme.Border)) g.DrawPath(pen, p);
            }
        }
    }

    // کادر متنی گرد
    class Field : Panel
    {
        public TextBox Box = new TextBox();
        bool focus;

        public Field()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 38;
            MinimumSize = new Size(40, 38);
            Padding = new Padding(10, 9, 10, 5);
            Margin = new Padding(4);
            Dock = DockStyle.Fill;
            Box.BorderStyle = BorderStyle.None;
            Box.Dock = DockStyle.Fill;
            Box.Font = Theme.Ui(9.5f, FontStyle.Regular);
            Box.BackColor = Theme.Input;
            Box.ForeColor = Theme.Text;
            Box.RightToLeft = RightToLeft.No;
            Box.Enter += delegate { focus = true; Invalidate(); };
            Box.Leave += delegate { focus = false; Invalidate(); };
            Controls.Add(Box);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Card);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Theme.Round(r, 10))
            {
                using (SolidBrush b = new SolidBrush(Theme.Input)) g.FillPath(b, p);
                using (Pen pen = new Pen(focus ? Theme.Accent : Theme.Border, focus ? 2f : 1f)) g.DrawPath(pen, p);
            }
        }
    }

    // نوار پیشرفت باریک و گرد
    class ProgressPill : Control
    {
        int pct;
        public int Pct { get { return pct; } set { pct = Math.Max(0, Math.Min(100, value)); Invalidate(); } }

        public ProgressPill()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 10;
            MinimumSize = new Size(40, 10);
            Dock = DockStyle.Fill;
            Margin = new Padding(4, 10, 4, 10);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Bg);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Theme.Round(r, Height - 1))
            using (SolidBrush b = new SolidBrush(Theme.Track)) g.FillPath(b, p);
            int w = (int)((Width - 1) * pct / 100.0);
            if (w > Height / 2)
            {
                bool rtl = RightToLeft == RightToLeft.Yes;
                Rectangle f = rtl ? new Rectangle(Width - 1 - w, 0, w, Height - 1) : new Rectangle(0, 0, w, Height - 1);
                using (GraphicsPath p2 = Theme.Round(f, Height - 1))
                using (SolidBrush b2 = new SolidBrush(Theme.Accent)) g.FillPath(b2, p2);
            }
        }
    }

    // ================================================================= پنل مراحل اجرا
    class StepsPanel : Control
    {
        public static readonly string[] Titles = new string[] {
            "آماده‌سازی سیستم", "اجرای AutoCAD Core Console", "درج و چیدمان صفحات", "ذخیرهٔ خروجی" };
        public static readonly string[] Descs = new string[] {
            "بررسی AutoCAD، ساخت LISP و اسکریپت، اسکن پوشه",
            "اجرای پس‌زمینه — پنجرهٔ AutoCAD باز نمی‌شود",
            "درج DWGها، هم‌ترازی، فاصله و شماره‌گذاری صفحات",
            "ذخیرهٔ DWG و DXF ترکیبی در همان پوشه" };
        // طیف رنگ هر مرحله: از آبی روشن تا آبی پررنگ
        static readonly Color[] RampL = new Color[] {
            Color.FromArgb(104, 178, 226), Color.FromArgb(20, 126, 200),
            Color.FromArgb(12, 102, 176), Color.FromArgb(8, 78, 146) };
        static Color[] Ramp { get { return Theme.Light ? RampL : RampD; } }
        static readonly Color[] RampD = new Color[] {
            Color.FromArgb(143, 211, 250), Color.FromArgb(42, 164, 234),
            Color.FromArgb(20, 144, 214), Color.FromArgb(14, 112, 190) };
        static readonly string[] Glyphs = new string[] { "\uE713", "\uE756", "\uE8C8", "\uE74E" };
        static readonly double[] Weights = new double[] { 5, 15, 70, 10 };
        const int RowH = 66;
        double[] pct = new double[4];
        bool hasGlyphFont;

        public StepsPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = Titles.Length * RowH;
            MinimumSize = new Size(200, Titles.Length * RowH);
            Dock = DockStyle.Fill;
            try
            {
                foreach (FontFamily f in FontFamily.Families)
                    if (f.Name == "Segoe MDL2 Assets") { hasGlyphFont = true; break; }
            }
            catch (Exception) { }
        }

        public void Reset() { for (int i = 0; i < pct.Length; i++) pct[i] = 0; Invalidate(); }
        public void Set(int i, double p)
        {
            if (i < 0 || i >= pct.Length) return;
            p = Math.Max(0, Math.Min(100, p));
            if (p > pct[i]) { pct[i] = p; Invalidate(); }
        }
        public void FinishAll() { for (int i = 0; i < pct.Length; i++) pct[i] = 100; Invalidate(); }
        public double Overall()
        {
            double t = 0, w = 0;
            for (int i = 0; i < pct.Length; i++) { t += Weights[i] * pct[i]; w += Weights[i]; }
            return t / w;
        }

        static string Fa(string t)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in t) sb.Append(c >= '0' && c <= '9' ? (char)(0x06F0 + (c - '0')) : c);
            return sb.ToString();
        }

        static Color Mix(Color a, Color b, double t)
        {
            return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Theme.Card);
            int active = -1;
            for (int i = 0; i < pct.Length; i++) { if (pct[i] < 100) { active = i; break; } }
            int rowH = Math.Max(RowH, Height / pct.Length);
            using (StringFormat sf = new StringFormat())
            using (Font ft = Theme.Ui(13.5f, FontStyle.Bold))
            using (Font fd = Theme.Ui(10.5f, FontStyle.Bold))
            using (Font fp = Theme.Ui(11.5f, FontStyle.Bold))
            using (Font fg = new Font(hasGlyphFont ? "Segoe MDL2 Assets" : "Segoe UI", 17f, FontStyle.Regular))
            {
                sf.FormatFlags = StringFormatFlags.DirectionRightToLeft | StringFormatFlags.NoWrap;
                sf.Alignment = StringAlignment.Near;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                for (int i = 0; i < pct.Length; i++)
                {
                    int y = i * rowH;
                    bool done = pct[i] >= 100, act = i == active;
                    Color sc = Ramp[i];
                    Color main = (done || act || pct[i] > 0) ? sc : Theme.Idle;
                    Rectangle rr = new Rectangle(3, y + 3, Width - 7, rowH - 6);
                    if (act)
                    {
                        using (GraphicsPath gp = Theme.Round(rr, 14))
                        {
                            using (SolidBrush b = new SolidBrush(Mix(Theme.Card, sc, 0.14))) g.FillPath(b, gp);
                            using (Pen pn = new Pen(Mix(Theme.Card, sc, 0.55), 1.5f)) g.DrawPath(pn, gp);
                        }
                    }
                    // دایرهٔ آیکون (سمت راست)
                    int d = 48;
                    int cx = Width - 18 - d / 2, cy = y + rowH / 2;
                    Rectangle ic = new Rectangle(cx - d / 2, cy - d / 2, d, d);
                    using (SolidBrush b = new SolidBrush(Mix(Theme.Card, main, 0.10))) g.FillEllipse(b, ic);
                    using (Pen pn = new Pen(main, 2f)) g.DrawEllipse(pn, ic);
                    string gl = hasGlyphFont ? Glyphs[i] : Fa((i + 1).ToString(CultureInfo.InvariantCulture));
                    TextRenderer.DrawText(g, gl, fg, ic, main,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    if (done)
                    {
                        Rectangle bd = new Rectangle(ic.Right - 15, ic.Bottom - 15, 17, 17);
                        using (SolidBrush b = new SolidBrush(Theme.Good)) g.FillEllipse(b, bd);
                        using (Pen pn = new Pen(Theme.Card, 1.6f)) g.DrawEllipse(pn, bd);
                        using (Pen pn = new Pen(Color.White, 2f))
                        {
                            pn.StartCap = LineCap.Round; pn.EndCap = LineCap.Round; pn.LineJoin = LineJoin.Round;
                            g.DrawLines(pn, new Point[] { new Point(bd.Left + 4, bd.Top + 9), new Point(bd.Left + 7, bd.Top + 12), new Point(bd.Left + 13, bd.Top + 5) });
                        }
                    }
                    int x2 = ic.Left - 14, x1 = 16;
                    Color tcol = (act || done || pct[i] > 0) ? Theme.Text : Theme.IdleText;
                    RectangleF tr = new RectangleF(x1, y + 5, x2 - x1, 25);
                    using (SolidBrush b = new SolidBrush(tcol)) g.DrawString(Titles[i], ft, b, tr, sf);
                    RectangleF dr = new RectangleF(x1, y + 27, x2 - x1, 19);
                    using (SolidBrush b = new SolidBrush(Mix(Theme.Muted, sc, 0.25))) g.DrawString(Descs[i], fd, b, dr, sf);
                    // نوار پیشرفت (از راست پر می‌شود) و درصد در سمت چپ
                    int bx1 = x1 + 58, bw = x2 - bx1, by = y + rowH - 15;
                    if (bw > 10)
                    {
                        Rectangle tk = new Rectangle(bx1, by, bw, 8);
                        using (GraphicsPath gp = Theme.Round(tk, 8))
                        using (SolidBrush b = new SolidBrush(Theme.Track)) g.FillPath(b, gp);
                        int fw = (int)(bw * pct[i] / 100.0);
                        if (fw > 8)
                        {
                            Rectangle fr = new Rectangle(bx1 + bw - fw, by, fw, 8);
                            using (GraphicsPath gp = Theme.Round(fr, 8))
                            using (SolidBrush b = new SolidBrush(sc)) g.FillPath(b, gp);
                        }
                    }
                    TextRenderer.DrawText(g, Fa(((int)Math.Round(pct[i])).ToString(CultureInfo.InvariantCulture)) + "٪", fp,
                        new Rectangle(x1, by - 8, 56, 24), done || act || pct[i] > 0 ? sc : Theme.Muted,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
            }
        }
    }

    // ================================================================= تنظیمات (کنار برنامه، پوشهٔ Data)
    class Settings
    {
        public string AcadExe = "";
        public string RootDir = "";
        public double Gap = 50.0;
        public bool Light = false;         // Theme=light برای تم روشن

        public static string ExeDir { get { return Path.GetDirectoryName(Application.ExecutablePath); } }
        public static string DataDir
        {
            get
            {
                string d = Path.Combine(ExeDir, "Data");
                try { Directory.CreateDirectory(d); } catch (Exception) { }
                return d;
            }
        }
        public static string LogDir
        {
            get
            {
                string d = Path.Combine(DataDir, "logs");
                try { Directory.CreateDirectory(d); } catch (Exception) { }
                return d;
            }
        }
        static string FilePath { get { return Path.Combine(DataDir, "settings.ini"); } }

        public static Settings Load()
        {
            Settings s = new Settings();
            try
            {
                if (File.Exists(FilePath))
                {
                    foreach (string line in File.ReadAllLines(FilePath, Encoding.UTF8))
                    {
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        string k = line.Substring(0, eq).Trim();
                        string v = line.Substring(eq + 1).Trim();
                        switch (k)
                        {
                            case "AcadExe": s.AcadExe = v; break;
                            case "RootDir": s.RootDir = v; break;
                            case "LastFolder": if (s.RootDir.Length == 0) s.RootDir = v; break;
                            case "Theme": s.Light = v.ToLowerInvariant() == "light"; break;
                            case "Gap":
                                double g;
                                if (double.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out g)) s.Gap = g;
                                break;
                        }
                    }
                }
            }
            catch (Exception) { }
            return s;
        }

        public void Save()
        {
            try
            {
                string[] lines = new string[] {
                    "AcadExe=" + AcadExe,
                    "RootDir=" + RootDir,
                    "Gap=" + Gap.ToString(CultureInfo.InvariantCulture),
                    "Theme=" + (Light ? "light" : "dark") };
                File.WriteAllLines(FilePath, lines, new UTF8Encoding(false));
            }
            catch (Exception) { }
        }
    }

    // ================================================================= پیدا کردن AutoCAD
    static class AcadFinder
    {
        public static string Find()
        {
            List<string> list = new List<string>();
            foreach (string root in new string[] { @"SOFTWARE\Autodesk\AutoCAD", @"SOFTWARE\WOW6432Node\Autodesk\AutoCAD" })
            {
                try
                {
                    using (RegistryKey rk = Registry.LocalMachine.OpenSubKey(root))
                    {
                        if (rk == null) continue;
                        foreach (string ver in rk.GetSubKeyNames())
                        {
                            using (RegistryKey vk = rk.OpenSubKey(ver))
                            {
                                if (vk == null) continue;
                                foreach (string prod in vk.GetSubKeyNames())
                                {
                                    using (RegistryKey pk = vk.OpenSubKey(prod))
                                    {
                                        if (pk == null) continue;
                                        object loc = pk.GetValue("AcadLocation");
                                        if (loc == null) continue;
                                        string exe = Path.Combine(loc.ToString(), "acad.exe");
                                        if (File.Exists(exe)) list.Add(exe);
                                    }
                                }
                            }
                        }
                    }
                }
                catch (Exception) { }
            }
            list.Sort(StringComparer.OrdinalIgnoreCase);
            list.Reverse();
            if (list.Count > 0) return list[0];
            for (int y = 2030; y >= 2016; y--)
            {
                string g = @"C:\Program Files\Autodesk\AutoCAD " + y + @"\acad.exe";
                if (File.Exists(g)) return g;
            }
            return "";
        }

        public static string CoreConsole(string acadExe)
        {
            if (string.IsNullOrEmpty(acadExe)) return "";
            string core = Path.Combine(Path.GetDirectoryName(acadExe), "accoreconsole.exe");
            return File.Exists(core) ? core : "";
        }
    }

    // ================================================================= کمکی‌ها
    static class Util
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
        static extern int GetShortPathName(string longPath, StringBuilder shortPath, int bufSize);

        // آیا رشته با کدپیج ANSI سیستم بدون تغییر ذخیره می‌شود؟ (AutoCAD فایل‌های LISP/SCR را ANSI می‌خواند)
        public static bool AnsiSafe(string s)
        {
            try
            {
                Encoding e = Encoding.Default;
                return e.GetString(e.GetBytes(s)) == s;
            }
            catch (Exception) { return false; }
        }

        public static string Short(string p)
        {
            try
            {
                StringBuilder sb = new StringBuilder(520);
                int n = GetShortPathName(p, sb, sb.Capacity);
                if (n > 0 && n < 520) return sb.ToString();
            }
            catch (Exception) { }
            return p;
        }

        public static string Slash(string p) { return (p ?? "").Replace("\\", "/"); }

        // کلید ترتیب طبیعی (همان منطق combine.lsp): ارقام تا ۸ رقم صفر می‌گیرند
        public static string NatKey(string name)
        {
            string s = name.ToUpperInvariant();
            StringBuilder o = new StringBuilder();
            StringBuilder run = new StringBuilder();
            foreach (char c in s)
            {
                if (c >= '0' && c <= '9') run.Append(c);
                else
                {
                    if (run.Length > 0) { o.Append(run.ToString().PadLeft(8, '0')); run.Length = 0; }
                    o.Append(c);
                }
            }
            if (run.Length > 0) o.Append(run.ToString().PadLeft(8, '0'));
            return o.ToString() + "|" + s;
        }

        // فایل‌های DWG پوشه به ترتیب صفحه (خروجی‌های قبلی *_combined حذف می‌شوند)
        public static List<string> PageFiles(string folder)
        {
            List<KeyValuePair<string, string>> l = new List<KeyValuePair<string, string>>();
            foreach (string f in Directory.GetFiles(folder, "*.dwg"))
            {
                string nm = Path.GetFileName(f);
                if (Path.GetFileNameWithoutExtension(nm).ToUpperInvariant().EndsWith("_COMBINED")) continue;
                l.Add(new KeyValuePair<string, string>(NatKey(nm), nm));
            }
            l.Sort(delegate (KeyValuePair<string, string> a, KeyValuePair<string, string> b)
            { return string.CompareOrdinal(a.Key, b.Key); });
            List<string> r = new List<string>();
            foreach (KeyValuePair<string, string> kv in l) r.Add(kv.Value);
            return r;
        }

        public static string OutTag(string folder)
        {
            string tag = Path.GetFileName(folder.TrimEnd('\\', '/'));
            return string.IsNullOrEmpty(tag) ? "combined" : tag + "_combined";
        }

        public static string Fa(string t)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in t) sb.Append(c >= '0' && c <= '9' ? (char)(0x06F0 + (c - '0')) : c);
            return sb.ToString();
        }
    }

    // ================================================================= منابع داخل exe
    static class Res
    {
        public static void Extract(string resName, string dest)
        {
            string beside = Path.Combine(Settings.ExeDir, resName);
            if (File.Exists(beside)) { File.Copy(beside, dest, true); return; }
            using (Stream s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(resName))
            {
                if (s == null) throw new Exception("منبع " + resName + " داخل exe پیدا نشد.");
                using (FileStream fs = File.Create(dest)) s.CopyTo(fs);
            }
        }
    }

    // ================================================================= پنجرهٔ اصلی
    class MainForm : Form
    {
        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int size);

        Settings S = Settings.Load();
        Field fRoot, fAcad, fGap;
        ListBox lst;
        ProgressPill bar;
        Label lblStatus, lblTime;
        StepsPanel steps;
        System.Windows.Forms.Timer tick;
        DateTime tStart;
        TextBox txtLog;
        RoundButton btnStart, btnCancel;
        Thread worker;
        volatile bool cancel;
        Process proc;
        volatile bool foundMarker;
        readonly object logLock = new object();
        string logFile;

        public MainForm()
        {
            Text = "ادغام دسته‌ای DWGها (COMB)";
            Font = Theme.Ui(9.5f, FontStyle.Regular);
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            int hh = Math.Min(1040, Screen.PrimaryScreen.WorkingArea.Height - 20);
            Size = new Size(1000, hh);
            MinimumSize = new Size(860, Math.Min(900, hh));
            StartPosition = FormStartPosition.CenterScreen;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            DoubleBuffered = true;

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 6;
            root.Padding = new Padding(16, 12, 16, 8);
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));          // پوشهٔ اصلی
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 40));       // فهرست فایل‌ها
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));          // تنظیمات
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));          // مراحل اجرا
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));          // پیشرفت کلی
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 60));       // گزارش
            Panel scroll = new Panel();
            scroll.Dock = DockStyle.Fill;
            scroll.AutoScroll = true;
            scroll.AutoScrollMinSize = new Size(820, 960);   // اگر پنجره کوتاه بود، اسکرول می‌آید و هیچ بخشی بریده نمی‌شود
            scroll.BackColor = Theme.Bg;
            scroll.Controls.Add(root);
            Controls.Add(scroll);

            // --- هدر
            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 56;
            header.BackColor = Theme.Header;
            Label t1 = new Label();
            t1.Text = "ادغام دسته‌ای DWGها (COMB)";
            t1.Font = Theme.Ui(16f, FontStyle.Bold);
            t1.ForeColor = Color.White;
            t1.AutoSize = true;
            t1.Location = new Point(0, 0);
            TableLayoutPanel ht = new TableLayoutPanel();
            ht.Dock = DockStyle.Fill;
            ht.ColumnCount = 1;
            ht.RowCount = 1;
            ht.Padding = new Padding(22, 10, 22, 6);
            ht.BackColor = Theme.Header;
            ht.Controls.Add(t1, 0, 0);
            header.Controls.Add(ht);
            Controls.Add(header);

            // --- پوشهٔ اصلی
            Card c1 = new Card("پوشهٔ اصلی نقشه‌ها", false);
            fRoot = new Field();
            RoundButton bRoot = new RoundButton(); bRoot.Text = "انتخاب پوشه...";
            bRoot.Click += delegate { BrowseRoot(); };
            fRoot.Box.Leave += delegate { Rescan(); };
            fRoot.Box.KeyDown += delegate (object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) Rescan(); };
            c1.SetContent(MakeRow(fRoot, bRoot));
            root.Controls.Add(c1, 0, 0);

            // --- فهرست فایل‌ها
            Card c2 = new Card("فایل‌های DWG پیدا‌شده (به ترتیب صفحه) و خروجی مورد انتظار", true);
            lst = new ListBox();
            lst.BorderStyle = BorderStyle.None;
            lst.BackColor = Theme.Input;
            lst.ForeColor = Theme.Text;
            lst.RightToLeft = RightToLeft.No;
            lst.HorizontalScrollbar = true;
            lst.IntegralHeight = false;
            lst.Font = Theme.Ui(9f, FontStyle.Regular);
            c2.SetContent(lst);
            c2.MinimumSize = new Size(0, 96);
            root.Controls.Add(c2, 0, 1);

            // --- تنظیمات
            Card c3 = new Card("تنظیمات", false);
            TableLayoutPanel st = new TableLayoutPanel();
            st.AutoSize = true;
            st.ColumnCount = 1;
            st.RowCount = 3;
            st.BackColor = Theme.Card;
            fAcad = new Field();
            RoundButton bAcad = new RoundButton(); bAcad.Text = "انتخاب...";
            RoundButton bFind = new RoundButton(); bFind.Text = "تشخیص خودکار";
            bAcad.Click += delegate
            {
                using (OpenFileDialog d = new OpenFileDialog())
                {
                    d.Filter = "acad.exe|acad.exe|همهٔ فایل‌ها|*.*";
                    if (d.ShowDialog() == DialogResult.OK) fAcad.Box.Text = d.FileName;
                }
            };
            bFind.Click += delegate
            {
                string p = AcadFinder.Find();
                if (p.Length == 0) MessageBox.Show("AutoCAD (acad.exe) پیدا نشد. مسیر را دستی انتخاب کنید.", Text);
                else fAcad.Box.Text = p;
            };
            Label la = MakeLabel("مسیر AutoCAD (acad.exe) — accoreconsole.exe از همان پوشه استفاده می‌شود (پنجرهٔ AutoCAD باز نمی‌شود):");
            st.Controls.Add(la, 0, 0);
            st.Controls.Add(MakeRow(fAcad, bAcad, bFind), 0, 1);

            FlowLayoutPanel opts = new FlowLayoutPanel();
            opts.AutoSize = true;
            opts.BackColor = Theme.Card;
            opts.WrapContents = true;
            Label lg = MakeLabel("فاصلهٔ بین صفحات (Gap):");
            lg.Margin = new Padding(4, 14, 4, 4);
            fGap = new Field();
            fGap.Dock = DockStyle.None;
            fGap.Width = 110;
            fGap.Margin = new Padding(4, 6, 14, 4);
            fGap.Box.TextAlign = HorizontalAlignment.Center;
            Label lgh = MakeLabel("(۵۰ = ۵۰ میلی‌متر؛ صفحهٔ اول از 0,0 شروع می‌شود و همهٔ صفحه‌ها با لبهٔ پایین روی y=0 هم‌تراز می‌شوند)");
            lgh.Margin = new Padding(4, 14, 4, 4);
            opts.Controls.AddRange(new Control[] { lg, fGap, lgh });
            st.Controls.Add(opts, 0, 2);
            c3.SetContent(st);
            root.Controls.Add(c3, 0, 2);

            // --- پیشرفت
            TableLayoutPanel pr = new TableLayoutPanel();
            pr.Dock = DockStyle.Fill;
            pr.AutoSize = true;
            pr.ColumnCount = 3;
            pr.RowCount = 1;
            pr.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            pr.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            pr.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bar = new ProgressPill();
            lblStatus = new Label();
            lblStatus.AutoSize = true;
            lblStatus.ForeColor = Theme.Muted;
            lblStatus.Anchor = AnchorStyles.None;
            lblStatus.Text = "آماده";
            pr.Controls.Add(bar, 0, 0);
            pr.Controls.Add(lblStatus, 1, 0);
            lblTime = new Label();
            lblTime.AutoSize = true;
            lblTime.ForeColor = Theme.Text;
            lblTime.Anchor = AnchorStyles.None;
            lblTime.Margin = new Padding(14, 3, 4, 3);
            lblTime.Text = "";
            pr.Controls.Add(lblTime, 2, 0);
            root.Controls.Add(pr, 0, 4);

            // --- مراحل اجرا
            Card cs = new Card("مراحل اجرا", false);
            steps = new StepsPanel();
            cs.SetContent(steps);
            root.Controls.Add(cs, 0, 3);
            tick = new System.Windows.Forms.Timer();
            tick.Interval = 500;
            tick.Tick += delegate { UpdateTimes(); };

            // --- گزارش
            Card c5 = new Card("گزارش", true);
            txtLog = new TextBox();
            txtLog.Multiline = true;
            txtLog.ReadOnly = true;
            txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.BorderStyle = BorderStyle.None;
            txtLog.BackColor = Theme.Input;
            txtLog.ForeColor = Theme.Text;
            txtLog.RightToLeft = RightToLeft.No;
            txtLog.Font = new Font("Consolas", 9f);
            c5.SetContent(txtLog);
            c5.MinimumSize = new Size(0, 120);
            root.Controls.Add(c5, 0, 5);

            // --- دکمه‌ها
            FlowLayoutPanel bt = new FlowLayoutPanel();
            bt.AutoSize = true;
            bt.Dock = DockStyle.Fill;
            btnStart = new RoundButton(); btnStart.Text = "شروع ادغام"; btnStart.Primary = true;
            btnCancel = new RoundButton(); btnCancel.Text = "لغو"; btnCancel.Enabled = false;
            RoundButton bRescan = new RoundButton(); bRescan.Text = "اسکن دوبارهٔ پوشه";
            RoundButton bOpen = new RoundButton(); bOpen.Text = "باز کردن پوشه";
            RoundButton bLogs = new RoundButton(); bLogs.Text = "پوشهٔ گزارش‌ها";
            RoundButton bTheme = new RoundButton(); bTheme.Text = Theme.Light ? "تم تیره" : "تم روشن";
            bTheme.Click += delegate
            {
                if (worker != null && worker.IsAlive) { MessageBox.Show("بعد از پایان اجرا می‌توانید تم را عوض کنید.", Text); return; }
                ReadUi(); S.Light = !Theme.Light; S.Save();
                Application.Restart();
            };
            btnStart.Click += delegate { OnStart(); };
            btnCancel.Click += delegate { cancel = true; KillAcad(); };
            bRescan.Click += delegate { Rescan(); };
            bOpen.Click += delegate
            {
                string r = fRoot.Box.Text.Trim();
                if (Directory.Exists(r)) Process.Start("explorer.exe", "\"" + r + "\"");
            };
            bLogs.Click += delegate { Directory.CreateDirectory(Settings.LogDir); Process.Start("explorer.exe", "\"" + Settings.LogDir + "\""); };
            bt.Controls.AddRange(new Control[] { btnStart, btnCancel, bRescan, bOpen, bLogs, bTheme });
            bt.Dock = DockStyle.Fill;
            TableLayoutPanel bottom = new TableLayoutPanel();
            bottom.Dock = DockStyle.Fill;
            bottom.AutoSize = true;
            bottom.ColumnCount = 2;
            bottom.RowCount = 1;
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bottom.Controls.Add(bt, 0, 0);
            try
            {
                using (Stream ls = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.png"))
                {
                    if (ls != null)
                    {
                        Image logo = Image.FromStream(ls);
                        PictureBox pb = new PictureBox();
                        pb.Image = logo;
                        pb.SizeMode = PictureBoxSizeMode.Zoom;
                        pb.Size = new Size(250, 106);
                        pb.BackColor = Color.Transparent;
                        pb.Margin = new Padding(4, 2, 4, 2);
                        bottom.Controls.Add(pb, 1, 0);
                    }
                }
            }
            catch { }
            // دکمه‌ها و لوگو: همیشه چسبیده به پایین پنجره (جدا از جدول وسط)
            Panel bottomHost = new Panel();
            bottomHost.Dock = DockStyle.Bottom;
            bottomHost.Height = 122;
            bottomHost.Padding = new Padding(16, 4, 16, 8);
            bottomHost.BackColor = Theme.Bg;
            bottom.Dock = DockStyle.Fill;
            bottomHost.Controls.Add(bottom);
            Controls.Add(bottomHost);

            // کشیدن و رها کردن پوشه (یا یک فایل DWG) روی پنجره
            AllowDrop = true;
            DragEnter += OnDragEnterPath;
            DragDrop += OnDropPath;
            foreach (Control dc in new Control[] { root, fRoot, fRoot.Box, lst, c1, c2 })
            {
                dc.AllowDrop = true;
                dc.DragEnter += OnDragEnterPath;
                dc.DragDrop += OnDropPath;
            }

            // مقداردهی از تنظیمات
            fRoot.Box.Text = S.RootDir;
            fAcad.Box.Text = S.AcadExe;
            if (fAcad.Box.Text.Length == 0 || !File.Exists(fAcad.Box.Text)) fAcad.Box.Text = AcadFinder.Find();
            fGap.Box.Text = S.Gap.ToString(CultureInfo.InvariantCulture);
            Rescan();

            FormClosing += delegate (object s, FormClosingEventArgs e)
            {
                if (worker != null && worker.IsAlive)
                {
                    if (MessageBox.Show("اجرا در جریان است. خارج شوید و AutoCAD بسته شود؟", Text, MessageBoxButtons.YesNo) != DialogResult.Yes)
                    { e.Cancel = true; return; }
                    cancel = true;
                    KillAcad();
                }
                ReadUi();
                S.Save();
            };
        }

        // نوار عنوان ویندوز ۱۱ هم آبی نفتی شود (در نسخه‌های قدیمی‌تر بی‌اثر است)
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int cap = Theme.Bg.R | (Theme.Bg.G << 8) | (Theme.Bg.B << 16);
                int txt = Theme.Light ? 0x00000000 : 0x00FFFFFF;
                int round = 2;
                int dark = Theme.Light ? 0 : 1;
                DwmSetWindowAttribute(Handle, 20, ref dark, 4);
                DwmSetWindowAttribute(Handle, 35, ref cap, 4);
                DwmSetWindowAttribute(Handle, 36, ref txt, 4);
                DwmSetWindowAttribute(Handle, 33, ref round, 4);
            }
            catch { }
        }

        static string Fmt(TimeSpan t)
        {
            return ((int)t.TotalHours).ToString("00", CultureInfo.InvariantCulture) + ":" +
                   t.Minutes.ToString("00", CultureInfo.InvariantCulture) + ":" +
                   t.Seconds.ToString("00", CultureInfo.InvariantCulture);
        }

        void UpdateTimes()
        {
            TimeSpan el = DateTime.Now - tStart;
            // تا وقتی accoreconsole هنوز خروجی نداده، مرحلهٔ دوم آهسته جلو می‌رود (فقط نمایشی)
            if (!foundMarker && steps.Overall() < 99) steps.Set(1, Math.Min(90, el.TotalSeconds * 6));
            double ov = steps.Overall();
            bar.Pct = (int)ov;
            string rem = "—";
            if (ov >= 100) rem = "00:00:00";
            else if (ov >= 3 && el.TotalSeconds >= 3)
                rem = "~" + Fmt(TimeSpan.FromSeconds(el.TotalSeconds * (100.0 - ov) / ov));
            lblTime.Text = "زمان اجرا: " + Fmt(el) + "    باقی‌مانده: " + rem + "    " + ((int)ov) + "٪";
        }

        void StepSet(int stage, double pct)
        {
            Ui(delegate { steps.Set(stage, pct); });
        }

        void Ui(Action a)
        {
            try
            {
                if (IsDisposed || !IsHandleCreated) return;
                if (InvokeRequired) BeginInvoke(a); else a();
            }
            catch (Exception) { }
        }

        void SetStatus(string t) { Ui(delegate { lblStatus.Text = t; }); }

        void Log(string m)
        {
            string line = "[" + DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + "] " + m;
            lock (logLock)
            {
                try { if (logFile != null) File.AppendAllText(logFile, line + "\r\n", Encoding.UTF8); } catch (Exception) { }
            }
            Ui(delegate { txtLog.AppendText(line + Environment.NewLine); });
        }

        Label MakeLabel(string text)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = true;
            l.ForeColor = Theme.Muted;
            l.Margin = new Padding(4, 4, 4, 0);
            return l;
        }

        TableLayoutPanel MakeRow(Field f, params RoundButton[] btns)
        {
            TableLayoutPanel t = new TableLayoutPanel();
            t.Dock = DockStyle.Fill;
            t.AutoSize = true;
            t.BackColor = Theme.Card;
            t.ColumnCount = 1 + btns.Length;
            t.RowCount = 1;
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < btns.Length; i++) t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.Controls.Add(f, 0, 0);
            for (int i = 0; i < btns.Length; i++) { btns[i].Anchor = AnchorStyles.None; t.Controls.Add(btns[i], 1 + i, 0); }
            return t;
        }

        double ReadGap()
        {
            double g;
            if (!double.TryParse((fGap.Box.Text ?? "").Trim().Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out g) || g < 0)
                g = S.Gap;
            return g;
        }

        void ReadUi()
        {
            S.RootDir = fRoot.Box.Text.Trim();
            S.AcadExe = fAcad.Box.Text.Trim();
            S.Gap = ReadGap();
        }

        void OnDragEnterPath(object sender, DragEventArgs e)
        {
            e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        }

        void OnDropPath(object sender, DragEventArgs e)
        {
            try
            {
                string[] items = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (items == null || items.Length == 0) return;
                string p = items[0];
                if (File.Exists(p)) p = Path.GetDirectoryName(p);
                if (Directory.Exists(p)) { fRoot.Box.Text = p; Rescan(); }
            }
            catch (Exception) { }
        }

        void BrowseRoot()
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                fbd.Description = "پوشهٔ حاوی فایل‌های DWG";
                if (Directory.Exists(fRoot.Box.Text)) fbd.SelectedPath = fRoot.Box.Text;
                if (fbd.ShowDialog() == DialogResult.OK) { fRoot.Box.Text = fbd.SelectedPath; Rescan(); }
            }
        }

        // فهرست فایل‌های پوشه به ترتیب صفحه
        void Rescan()
        {
            lst.Items.Clear();
            string r = fRoot.Box.Text.Trim();
            if (r.Length == 0 || !Directory.Exists(r)) { lst.Items.Add("پوشهٔ معتبر انتخاب کنید یا آن را روی پنجره رها کنید."); return; }
            List<string> files = Util.PageFiles(r);
            if (files.Count == 0) { lst.Items.Add("هیچ فایل DWG در این پوشه نیست."); return; }
            string tag = Util.OutTag(r);
            lst.Items.Add("خروجی: " + tag + ".dwg  و  " + tag + ".dxf   (" + files.Count + " صفحه)");
            for (int i = 0; i < files.Count; i++)
                lst.Items.Add((i + 1).ToString("000", CultureInfo.InvariantCulture) + "  :  " + files[i]);
        }

        void KillAcad()
        {
            try { if (proc != null && !proc.HasExited) proc.Kill(); } catch (Exception) { }
        }

        // ------------------------------------------------------------ شروع
        void OnStart()
        {
            if (worker != null && worker.IsAlive) return;
            ReadUi();
            string folder = S.RootDir;
            if (folder.Length == 0 || !Directory.Exists(folder))
            {
                MessageBox.Show("پوشهٔ معتبر انتخاب کنید.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (Util.PageFiles(folder).Count == 0)
            {
                MessageBox.Show("در این پوشه فایل DWG پیدا نشد.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (S.AcadExe.Length == 0 || !File.Exists(S.AcadExe))
            {
                MessageBox.Show("مسیر acad.exe معتبر نیست.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string core = AcadFinder.CoreConsole(S.AcadExe);
            if (core.Length == 0)
            {
                MessageBox.Show("accoreconsole.exe کنار acad.exe پیدا نشد:\n" + Path.GetDirectoryName(S.AcadExe) +
                    "\n\nبدون این فایل اجرای پس‌زمینه ممکن نیست.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            S.Save();
            cancel = false;
            foundMarker = false;
            txtLog.Clear();
            steps.Reset();
            bar.Pct = 0;
            tStart = DateTime.Now;
            tick.Start();
            btnStart.Enabled = false;
            btnCancel.Enabled = true;
            lblStatus.Text = "در حال اجرا...";
            Directory.CreateDirectory(Settings.LogDir);
            logFile = Path.Combine(Settings.LogDir, "comb-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".txt");
            double gap = S.Gap;
            worker = new Thread(delegate () { RunJob(folder, core, gap); });
            worker.IsBackground = true;
            worker.Start();
        }

        void Finish(bool ok)
        {
            Ui(delegate
            {
                tick.Stop();
                if (ok) steps.FinishAll();
                UpdateTimes();
                bar.Pct = ok ? 100 : bar.Pct;
                lblStatus.Text = ok ? "پایان" : (cancel ? "لغو شد" : "ناموفق");
                btnStart.Enabled = true;
                btnCancel.Enabled = false;
            });
        }

        // ------------------------------------------------------------ اجرا
        void RunJob(string folder, string core, double gap)
        {
            bool ok = false;
            try
            {
                // --- مرحلهٔ ۱: آماده‌سازی
                SetStatus("آماده‌سازی...");
                StepSet(0, 10);
                string work = Path.Combine(Path.GetTempPath(), "COMB-Portable");
                Directory.CreateDirectory(work);
                if (!Util.AnsiSafe(work)) work = Util.Short(work);
                string lsp = Path.Combine(work, "combine.lsp");
                string jobLsp = Path.Combine(work, "job.lsp");
                string scr = Path.Combine(work, "run.scr");
                Res.Extract("combine.lsp", lsp);
                StepSet(0, 40);

                string jobFolder = folder;
                if (!Util.AnsiSafe(jobFolder))
                {
                    string sf = Util.Short(jobFolder);
                    if (Util.AnsiSafe(sf)) { jobFolder = sf; Log("مسیر پوشه ANSI نیست؛ مسیر کوتاه (8.3) استفاده شد: " + sf); }
                    else Log("هشدار: مسیر پوشه نویسه‌های غیر ANSI دارد و AutoCAD ممکن است آن را نخواند. پوشه را به مسیر انگلیسی ببرید.");
                }
                File.WriteAllLines(jobLsp, new string[] {
                    "(setq comb:job-folder \"" + Util.Slash(jobFolder) + "\")",
                    "(setq comb:gap " + gap.ToString(CultureInfo.InvariantCulture) + ")" }, Encoding.Default);
                File.WriteAllLines(scr, new string[] {
                    "_FILEDIA", "0", "_CMDECHO", "0",
                    "(load \"" + Util.Slash(lsp) + "\")",
                    "(load \"" + Util.Slash(jobLsp) + "\")",
                    "(comb:run-job)",
                    "_QUIT", "_Y" }, Encoding.Default);
                StepSet(0, 100);
                List<string> files = Util.PageFiles(folder);
                Log(files.Count + " فایل DWG در پوشه: " + folder);
                Log("accoreconsole: " + core);
                if (cancel) throw new OperationCanceledException();

                // --- مرحلهٔ ۲ و ۳: اجرای accoreconsole
                SetStatus("اجرای accoreconsole...");
                StepSet(1, 5);
                string tag = Util.OutTag(folder);
                string outDwg = Path.Combine(folder, tag + ".dwg");
                string outDxf = Path.Combine(folder, tag + ".dxf");
                DateTime started = DateTime.Now.AddSeconds(-2);

                ProcessStartInfo psi = new ProcessStartInfo(core, "/s \"" + scr + "\" /l en-US");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.RedirectStandardInput = true;
                psi.WorkingDirectory = Path.GetDirectoryName(core);
                StringBuilder sb = new StringBuilder();
                Regex rxPage = new Regex(@"\[(\d+)/(\d+)\]");
                DataReceivedEventHandler onLine = delegate (object s, DataReceivedEventArgs e)
                {
                    if (e.Data == null) return;
                    string ln = e.Data.Replace("\0", "").Trim();   // خروجی accoreconsole گاهی UTF-16 است
                    if (ln.Length == 0) return;
                    lock (sb) { sb.AppendLine(ln); }
                    if (ln.IndexOf("DWG file(s) found", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        foundMarker = true; StepSet(1, 100); StepSet(2, 2); SetStatus("درج صفحه‌ها...");
                        Log(ln);
                    }
                    Match m = rxPage.Match(ln);
                    if (m.Success)
                    {
                        double a = double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                        double b = double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                        if (b > 0) StepSet(2, Math.Min(98, a * 100.0 / b));
                        Log("صفحه " + m.Groups[1].Value + " از " + m.Groups[2].Value + " :  " + ln.Substring(m.Index + m.Length).Trim());
                    }
                    else if (ln.IndexOf("Inserted", StringComparison.OrdinalIgnoreCase) >= 0 ||
                             ln.IndexOf("Page numbers", StringComparison.OrdinalIgnoreCase) >= 0 ||
                             ln.IndexOf("**", StringComparison.Ordinal) >= 0 ||
                             ln.IndexOf("Error", StringComparison.OrdinalIgnoreCase) >= 0 ||
                             ln.IndexOf("No DWG", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        Log(ln);
                        if (ln.IndexOf("Inserted", StringComparison.OrdinalIgnoreCase) >= 0) { StepSet(2, 100); SetStatus("ذخیرهٔ خروجی..."); StepSet(3, 10); }
                    }
                };
                proc = new Process();
                proc.StartInfo = psi;
                proc.OutputDataReceived += onLine;
                proc.ErrorDataReceived += onLine;
                proc.Start();
                try { proc.StandardInput.Close(); } catch (Exception) { }
                proc.BeginOutputReadLine();
                proc.BeginErrorReadLine();
                DateTime end = DateTime.Now.AddMinutes(60);
                bool timedOut = false;
                while (!proc.WaitForExit(500))
                {
                    if (cancel) { KillAcad(); break; }
                    if (DateTime.Now > end) { timedOut = true; KillAcad(); break; }
                }
                try { proc.WaitForExit(); } catch (Exception) { }
                int code = -1;
                try { code = proc.ExitCode; } catch (Exception) { }
                try { File.WriteAllText(Path.Combine(Settings.LogDir, "accore-" + Path.GetFileName(logFile)), sb.ToString() + "\r\nExitCode=" + code + "\r\n", Encoding.UTF8); } catch (Exception) { }
                Log("کد خروج accoreconsole: " + code);
                if (cancel) throw new OperationCanceledException();
                if (timedOut) throw new Exception("accoreconsole بیش از حد طول کشید و بسته شد.");
                StepSet(1, 100);

                // --- مرحلهٔ ۴: بررسی خروجی
                SetStatus("بررسی خروجی...");
                StepSet(3, 60);
                bool okDwg = File.Exists(outDwg) && File.GetLastWriteTime(outDwg) >= started;
                bool okDxf = File.Exists(outDxf) && File.GetLastWriteTime(outDxf) >= started;
                Log((okDwg ? "[OK]      " : "[missing] ") + outDwg);
                Log((okDxf ? "[OK]      " : "[missing] ") + outDxf);
                ok = okDwg || okDxf;
                if (ok)
                {
                    StepSet(2, 100); StepSet(3, 100);
                    Log("پایان. گزارش کامل: " + logFile);
                }
                else Log("خروجی ساخته نشد. فایل accore-" + Path.GetFileName(logFile) + " را در پوشهٔ گزارش‌ها ببینید.");
            }
            catch (OperationCanceledException) { Log("لغو شد."); }
            catch (Exception ex) { Log("خطا: " + ex.Message); }
            finally { proc = null; }
            Finish(ok);
        }
    }
}

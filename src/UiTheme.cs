using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TrippyTerminal
{
    public static class UiTheme
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        // Dynamic Theme-Reactive Lofi Coding Palette (adapts live to selected theme!)
        public static Color Bg = Color.FromArgb(19, 17, 28);             // #13111C deep lofi midnight
        public static Color Surface = Color.FromArgb(28, 25, 41);        // #1C1929 cozy card surface
        public static Color SurfaceAlt = Color.FromArgb(35, 31, 51);     // #231F33 elevated surface
        public static Color SurfaceHover = Color.FromArgb(44, 39, 64);   // #2C2740 hover highlight
        public static Color Border = Color.FromArgb(58, 52, 84);         // #3A3454 muted border
        public static Color HeaderStart = Color.FromArgb(30, 24, 48);
        public static Color HeaderEnd = Color.FromArgb(20, 22, 36);
        public static Color TextPrimary = Color.FromArgb(236, 232, 248); // #ECE8F8 warm cream white
        public static Color TextMuted = Color.FromArgb(156, 148, 186);   // #9C94BA chill comment
        public static Color TextDim = Color.FromArgb(114, 108, 142);     // #726C8E subtle meta

        public static Color LofiLilac = Color.FromArgb(180, 138, 255);   // primary theme accent
        public static Color LofiMint = Color.FromArgb(124, 228, 184);    // secondary theme accent
        public static Color LofiPeach = Color.FromArgb(246, 176, 126);   // warm highlight
        public static Color LofiRose = Color.FromArgb(242, 138, 172);    // error / alert
        public static Color LofiSky = Color.FromArgb(132, 198, 255);     // info / link highlight

        private static Color Blend(Color a, Color b, double t)
        {
            if (t < 0) t = 0; if (t > 1) t = 1;
            int r = (int)Math.Round(a.R + (b.R - a.R) * t);
            int g = (int)Math.Round(a.G + (b.G - a.G) * t);
            int bl = (int)Math.Round(a.B + (b.B - a.B) * t);
            return Color.FromArgb(Math.Max(0, Math.Min(255, r)), Math.Max(0, Math.Min(255, g)), Math.Max(0, Math.Min(255, bl)));
        }

        private static Color EnsureBrightAccent(Color c)
        {
            double luma = 0.299 * c.R + 0.587 * c.G + 0.114 * c.B;
            if (luma < 140.0) return Blend(c, Color.White, 0.36);
            return c;
        }

        public static void ApplyThemePalette(Color preview1, Color preview2, Color preview3, Color accent)
        {
            Color darkBase = Color.FromArgb(13, 13, 19);
            Color tintSrc = Blend(preview1, accent, 0.22);
            Bg = Blend(darkBase, tintSrc, 0.28);
            Surface = Blend(Bg, Blend(accent, Color.White, 0.35), 0.085);
            SurfaceAlt = Blend(Bg, Blend(accent, Color.White, 0.38), 0.145);
            SurfaceHover = Blend(Bg, Blend(accent, Color.White, 0.42), 0.21);
            Border = Blend(Surface, accent, 0.32);
            HeaderStart = Blend(Bg, accent, 0.16);
            HeaderEnd = Blend(Bg, preview2, 0.10);

            TextPrimary = Blend(Color.FromArgb(240, 238, 248), accent, 0.05);
            TextMuted = Blend(Color.FromArgb(164, 162, 184), accent, 0.18);
            TextDim = Blend(Color.FromArgb(118, 118, 138), accent, 0.14);

            LofiLilac = EnsureBrightAccent(accent);
            LofiMint = EnsureBrightAccent(Blend(preview3, Color.FromArgb(124, 228, 184), 0.30));
            LofiPeach = EnsureBrightAccent(Blend(preview2, Color.FromArgb(246, 186, 132), 0.38));
            LofiSky = EnsureBrightAccent(Blend(accent, Color.FromArgb(132, 198, 255), 0.45));
        }

        public static void RethemeControlTree(Control root)
        {
            if (root == null) return;
            if (root is Form)
            {
                root.BackColor = Bg;
                root.ForeColor = TextPrimary;
            }
            foreach (Control c in root.Controls)
            {
                string tag = c.Tag as string;
                if (tag == "trippy_card")
                {
                    c.BackColor = Surface;
                    c.Invalidate();
                }
                else if (tag == "trippy_header")
                {
                    c.Invalidate();
                }
                else if (tag == "trippy_comment")
                {
                    c.ForeColor = LofiLilac;
                }
                else if (tag == "trippy_btn_surface")
                {
                    Button b = c as Button;
                    if (b != null)
                    {
                        b.BackColor = Surface;
                        b.FlatAppearance.BorderColor = Border;
                        b.FlatAppearance.MouseOverBackColor = SurfaceHover;
                    }
                }
                else if (tag == "trippy_btn_alt")
                {
                    Button b = c as Button;
                    if (b != null)
                    {
                        b.BackColor = SurfaceAlt;
                        b.FlatAppearance.BorderColor = Border;
                        b.FlatAppearance.MouseOverBackColor = SurfaceHover;
                    }
                }
                else if (c is CheckBox)
                {
                    c.BackColor = (c.Parent != null) ? c.Parent.BackColor : Surface;
                    if (tag == "trippy_chk_sky") c.ForeColor = LofiSky;
                    else if (tag == "trippy_chk_mint") c.ForeColor = LofiMint;
                    else c.ForeColor = TextPrimary;
                }
                else if (c is ComboBox)
                {
                    c.BackColor = Surface;
                    c.ForeColor = TextPrimary;
                    c.Invalidate();
                }
                else if (c is TrackBar)
                {
                    c.BackColor = (c.Parent != null) ? c.Parent.BackColor : Surface;
                }
                else if (tag == "trippy_lbl_peach")
                {
                    c.ForeColor = LofiPeach;
                }
                else if (tag == "trippy_lbl_muted")
                {
                    c.ForeColor = TextMuted;
                }
                else if (c is LinkLabel)
                {
                    LinkLabel ll = (LinkLabel)c;
                    ll.ActiveLinkColor = TextPrimary;
                    if (tag == "trippy_link_sky") ll.LinkColor = LofiSky;
                    else if (tag == "trippy_link_mint") ll.LinkColor = LofiMint;
                    else if (tag == "trippy_link_peach") ll.LinkColor = LofiPeach;
                }
                if (c.Controls.Count > 0) RethemeControlTree(c);
            }
            root.Invalidate(true);
        }

        private static string cachedMonoFamily;
        private static float cachedDpiScale = -1f;

        public static float DpiScale
        {
            get
            {
                if (cachedDpiScale < 0f)
                {
                    try
                    {
                        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                        {
                            cachedDpiScale = Math.Max(1.0f, g.DpiX / 96.0f);
                        }
                    }
                    catch
                    {
                        cachedDpiScale = 1.0f;
                    }
                }
                return cachedDpiScale;
            }
        }

        public static int S(int px)
        {
            return (int)Math.Round(px * DpiScale);
        }

        public static Point Pt(int x, int y)
        {
            return new Point(S(x), S(y));
        }

        public static Size Sz(int w, int h)
        {
            return new Size(S(w), S(h));
        }

        public static string MonoFamily
        {
            get
            {
                if (cachedMonoFamily == null)
                {
                    cachedMonoFamily = PickMonoFont();
                }
                return cachedMonoFamily;
            }
        }

        private static string PickMonoFont()
        {
            string[] preferred = new string[]
            {
                "JetBrainsMono Nerd Font",
                "JetBrainsMono NF",
                "JetBrains Mono",
                "Cascadia Mono",
                "Cascadia Code",
                "Consolas"
            };
            try
            {
                using (InstalledFontCollection ifc = new InstalledFontCollection())
                {
                    foreach (string name in preferred)
                    {
                        foreach (FontFamily ff in ifc.Families)
                        {
                            if (ff.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                            {
                                return ff.Name;
                            }
                        }
                    }
                }
            }
            catch { }
            return "Consolas";
        }

        public static Font Mono(float pt, FontStyle style)
        {
            return new Font(MonoFamily, pt, style);
        }

        public static Font Mono(float pt)
        {
            return new Font(MonoFamily, pt, FontStyle.Regular);
        }

        public static void EnableDarkTitleBar(IntPtr handle)
        {
            try
            {
                int useDark = 1;
                if (DwmSetWindowAttribute(handle, 20, ref useDark, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(handle, 19, ref useDark, sizeof(int));
                }
            }
            catch { }
        }

        public static Icon CreateAppIcon()
        {
            try
            {
                string exe = Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(exe) && File.Exists(exe))
                {
                    Icon assoc = Icon.ExtractAssociatedIcon(exe);
                    if (assoc != null) return assoc;
                }
            }
            catch { }

            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (LinearGradientBrush bg = new LinearGradientBrush(new Rectangle(0, 0, 32, 32),
                    LofiLilac, LofiMint, 45f))
                {
                    g.FillEllipse(bg, 1, 1, 30, 30);
                }
                using (SolidBrush inner = new SolidBrush(Bg))
                    g.FillEllipse(inner, 4, 4, 24, 24);
                using (Pen p = new Pen(LofiMint, 2.3f))
                {
                    g.DrawLine(p, 9, 12, 15, 16);
                    g.DrawLine(p, 15, 16, 9, 20);
                    g.DrawLine(p, 16, 20, 23, 20);
                }
                return Icon.FromHandle(bmp.GetHicon());
            }
        }

        public static Panel CreateCard(int x, int y, int w, int h)
        {
            Panel p = new Panel();
            p.Tag = "trippy_card";
            p.Location = Pt(x, y);
            p.Size = Sz(w, h);
            p.BackColor = Surface;
            p.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen pen = new Pen(Border, 1f))
                    e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
            };
            return p;
        }

        public static Button CreateButton(string text, int x, int y, int w, int h, Color bg, Color fg, bool bordered)
        {
            Button b = new Button();
            b.Text = text;
            b.UseMnemonic = false;
            b.Location = Pt(x, y);
            b.Size = Sz(w, h);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = bordered ? 1 : 0;
            b.FlatAppearance.BorderColor = Border;
            b.FlatAppearance.MouseOverBackColor = bordered ? SurfaceHover : ControlPaint.Light(bg, 0.12f);
            b.BackColor = bg;
            b.ForeColor = fg;
            b.Font = Mono(8.6f, FontStyle.Bold);
            b.Cursor = Cursors.Hand;
            if (bordered) b.Tag = (bg == SurfaceAlt) ? "trippy_btn_alt" : "trippy_btn_surface";
            return b;
        }

        public static CheckBox CreateCheck(string text, int x, int y, int w, int h, bool isChecked, Color bg, Color fg)
        {
            CheckBox cb = new CheckBox();
            cb.Text = text;
            cb.UseMnemonic = false;
            cb.Location = Pt(x, y);
            cb.Size = Sz(w, h);
            cb.Checked = isChecked;
            cb.ForeColor = fg;
            cb.BackColor = bg;
            cb.Font = Mono(8.3f);
            cb.TextAlign = ContentAlignment.MiddleLeft;
            cb.CheckAlign = ContentAlignment.MiddleLeft;
            return cb;
        }

        public static Label CreateCommentLabel(string text, int x, int y, int w)
        {
            Label lbl = new Label();
            lbl.Tag = "trippy_comment";
            lbl.Text = text;
            lbl.UseMnemonic = false;
            lbl.Location = Pt(x, y);
            lbl.Size = Sz(w, 20);
            lbl.ForeColor = LofiLilac;
            lbl.Font = Mono(8.5f, FontStyle.Bold);
            return lbl;
        }

        public static LinkLabel CreateLink(string text, int x, int y, Color col)
        {
            LinkLabel ll = new LinkLabel();
            ll.Text = text;
            ll.Location = Pt(x, y);
            ll.AutoSize = true;
            ll.LinkColor = col;
            ll.ActiveLinkColor = TextPrimary;
            ll.LinkBehavior = LinkBehavior.HoverUnderline;
            ll.Font = Mono(8.2f);
            return ll;
        }

        public static Panel CreateLofiHeader(int width, string title, string subtitle)
        {
            Panel hdr = new Panel();
            hdr.Tag = "trippy_header";
            hdr.Location = new Point(0, 0);
            hdr.Size = Sz(width, 58);
            hdr.Paint += delegate(object s, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(0, 0, hdr.Width, hdr.Height);
                using (LinearGradientBrush bg = new LinearGradientBrush(r, HeaderStart, HeaderEnd, 15f))
                    g.FillRectangle(bg, r);
                // Soft lofi gradient top accent line (3px)
                using (LinearGradientBrush line = new LinearGradientBrush(new Rectangle(0, 0, hdr.Width, S(3)), LofiLilac, LofiMint, 0f))
                    g.FillRectangle(line, 0, 0, hdr.Width, S(3));

                using (Font ft = Mono(10.5f, FontStyle.Bold))
                using (SolidBrush bt = new SolidBrush(TextPrimary))
                    g.DrawString(title, ft, bt, S(18), S(11));
                using (Font fs = Mono(8.0f))
                using (SolidBrush bs = new SolidBrush(TextMuted))
                    g.DrawString(subtitle, fs, bs, S(18), S(34));

                using (Pen p = new Pen(Border, 1f))
                    g.DrawLine(p, 0, hdr.Height - 1, hdr.Width, hdr.Height - 1);
            };
            return hdr;
        }
    }
}

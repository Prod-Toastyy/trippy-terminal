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

        // Lofi Midnight Coding Palette
        public static readonly Color Bg = Color.FromArgb(19, 17, 28);             // #13111C deep lofi midnight
        public static readonly Color Surface = Color.FromArgb(28, 25, 41);        // #1C1929 cozy card surface
        public static readonly Color SurfaceAlt = Color.FromArgb(35, 31, 51);     // #231F33 elevated surface
        public static readonly Color SurfaceHover = Color.FromArgb(44, 39, 64);   // #2C2740 hover highlight
        public static readonly Color Border = Color.FromArgb(58, 52, 84);         // #3A3454 muted lilac border
        public static readonly Color TextPrimary = Color.FromArgb(236, 232, 248); // #ECE8F8 warm cream white
        public static readonly Color TextMuted = Color.FromArgb(156, 148, 186);   // #9C94BA chill lavender comment
        public static readonly Color TextDim = Color.FromArgb(114, 108, 142);     // #726C8E subtle meta

        public static readonly Color LofiLilac = Color.FromArgb(180, 138, 255);   // #B48AFF
        public static readonly Color LofiMint = Color.FromArgb(124, 228, 184);    // #7CE4B8
        public static readonly Color LofiPeach = Color.FromArgb(246, 176, 126);   // #F6B07E
        public static readonly Color LofiRose = Color.FromArgb(242, 138, 172);    // #F28AAC
        public static readonly Color LofiSky = Color.FromArgb(132, 198, 255);     // #84C6FF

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
            return b;
        }

        public static CheckBox CreateCheck(string text, int x, int y, int w, int h, bool isChecked, Color bg, Color fg)
        {
            CheckBox cb = new CheckBox();
            cb.Text = text;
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
            lbl.Text = text;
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
            hdr.Location = new Point(0, 0);
            hdr.Size = Sz(width, 58);
            hdr.Paint += delegate(object s, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(0, 0, hdr.Width, hdr.Height);
                using (LinearGradientBrush bg = new LinearGradientBrush(r, Color.FromArgb(30, 24, 48), Color.FromArgb(20, 22, 36), 15f))
                    g.FillRectangle(bg, r);
                // Soft lofi gradient top accent line (2px)
                using (LinearGradientBrush line = new LinearGradientBrush(new Rectangle(0, 0, hdr.Width, S(3)), LofiLilac, LofiMint, 0f))
                    g.FillRectangle(line, 0, 0, hdr.Width, S(3));
                // Little lofi terminal window dots on the right
                int dotY = S(18);
                int dotSz = S(8);
                using (SolidBrush b1 = new SolidBrush(LofiRose)) g.FillEllipse(b1, hdr.Width - S(58), dotY, dotSz, dotSz);
                using (SolidBrush b2 = new SolidBrush(LofiPeach)) g.FillEllipse(b2, hdr.Width - S(42), dotY, dotSz, dotSz);
                using (SolidBrush b3 = new SolidBrush(LofiMint)) g.FillEllipse(b3, hdr.Width - S(26), dotY, dotSz, dotSz);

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

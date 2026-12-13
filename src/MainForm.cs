using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TrippyTerminal
{
    public class PreviewPanel : Panel
    {
        public PreviewPanel()
        {
            this.DoubleBuffered = true;
            this.ResizeRedraw = true;
        }
    }

    public class MainForm : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private List<ThemeInfo> themes;
        private string activeThemeId;

        private PreviewPanel previewPanel;
        private ComboBox themeCombo;
        private CheckBox chkWt;
        private CheckBox chkPrompt;
        private CheckBox chkStatusline;
        private Button btnApply;
        private Button btnDefault;
        private Label lblStatus;
        private LinkLabel lnkFolder;
        private LinkLabel lnkRefresh;
        private Timer animTimer;
        private float animTime;

        private static readonly Color BgDark = Color.FromArgb(18, 20, 30);
        private static readonly Color SurfaceDark = Color.FromArgb(28, 32, 46);
        private static readonly Color SurfaceHover = Color.FromArgb(38, 44, 62);
        private static readonly Color BorderSubtle = Color.FromArgb(52, 58, 82);
        private static readonly Color TextPrimary = Color.FromArgb(240, 243, 250);
        private static readonly Color TextMuted = Color.FromArgb(154, 162, 186);

        private static readonly string[] MatrixGlyphs = new string[] {
            "\uFF71", "\uFF72", "\uFF73", "\uFF75", "\uFF76", "\uFF77", "\uFF7A", "\uFF7B",
            "\uFF7C", "\uFF7D", "\uFF80", "\uFF82", "\uFF84", "0", "1", "3", "7", "9", ":", "+", "=", "Z", "N", "R"
        };

        public MainForm()
        {
            this.Text = "Trippy Terminal v2";
            this.ClientSize = new Size(470, 392);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = BgDark;
            this.ForeColor = TextPrimary;
            this.Font = new Font("Segoe UI", 9.5f);

            BuildUi();
            LoadThemes(true);

            animTimer = new Timer();
            animTimer.Interval = 33;
            animTimer.Tick += delegate
            {
                animTime += 0.055f;
                if (previewPanel != null) previewPanel.Invalidate();
            };
            animTimer.Start();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            EnableDarkTitleBar();
        }

        private void EnableDarkTitleBar()
        {
            try
            {
                int useDark = 1;
                if (DwmSetWindowAttribute(this.Handle, 20, ref useDark, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(this.Handle, 19, ref useDark, sizeof(int));
                }
            }
            catch { }
        }

        private void BuildUi()
        {
            previewPanel = new PreviewPanel();
            previewPanel.Location = new Point(20, 18);
            previewPanel.Size = new Size(430, 126);
            previewPanel.Paint += PreviewPanel_Paint;
            this.Controls.Add(previewPanel);

            Label lblSelect = new Label();
            lblSelect.Text = "Terminal Theme";
            lblSelect.Location = new Point(20, 156);
            lblSelect.Size = new Size(200, 20);
            lblSelect.ForeColor = TextMuted;
            lblSelect.Font = new Font("Segoe UI Semibold", 9f);
            this.Controls.Add(lblSelect);

            themeCombo = new ComboBox();
            themeCombo.Location = new Point(20, 180);
            themeCombo.Size = new Size(430, 34);
            themeCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            themeCombo.DrawMode = DrawMode.OwnerDrawFixed;
            themeCombo.ItemHeight = 28;
            themeCombo.MaxDropDownItems = 12;
            themeCombo.BackColor = SurfaceDark;
            themeCombo.ForeColor = TextPrimary;
            themeCombo.FlatStyle = FlatStyle.Flat;
            themeCombo.Font = new Font("Segoe UI", 10f);
            themeCombo.DrawItem += ThemeCombo_DrawItem;
            themeCombo.SelectedIndexChanged += delegate
            {
                UpdateAccentForSelection();
                if (previewPanel != null) previewPanel.Invalidate();
            };
            this.Controls.Add(themeCombo);

            Label lblTargets = new Label();
            lblTargets.Text = "Apply to:";
            lblTargets.Location = new Point(20, 226);
            lblTargets.Size = new Size(70, 22);
            lblTargets.ForeColor = TextMuted;
            lblTargets.Font = new Font("Segoe UI", 9f);
            this.Controls.Add(lblTargets);

            chkWt = CreateCheckBox("Windows Terminal", 88, 225, 138, true);
            chkPrompt = CreateCheckBox("PS Prompt", 230, 225, 96, true);
            chkStatusline = CreateCheckBox("Statusline", 332, 225, 118, true);
            this.Controls.Add(chkWt);
            this.Controls.Add(chkPrompt);
            this.Controls.Add(chkStatusline);

            btnApply = new Button();
            btnApply.Text = "Apply Theme";
            btnApply.Location = new Point(20, 264);
            btnApply.Size = new Size(222, 44);
            btnApply.FlatStyle = FlatStyle.Flat;
            btnApply.FlatAppearance.BorderSize = 0;
            btnApply.BackColor = Color.FromArgb(142, 68, 232);
            btnApply.ForeColor = Color.White;
            btnApply.Font = new Font("Segoe UI Semibold", 10.5f);
            btnApply.Cursor = Cursors.Hand;
            btnApply.Click += BtnApply_Click;
            this.Controls.Add(btnApply);

            btnDefault = new Button();
            btnDefault.Text = "Set to Default";
            btnDefault.Location = new Point(254, 264);
            btnDefault.Size = new Size(196, 44);
            btnDefault.FlatStyle = FlatStyle.Flat;
            btnDefault.FlatAppearance.BorderSize = 1;
            btnDefault.FlatAppearance.BorderColor = BorderSubtle;
            btnDefault.FlatAppearance.MouseOverBackColor = Color.FromArgb(62, 34, 44);
            btnDefault.BackColor = SurfaceDark;
            btnDefault.ForeColor = TextPrimary;
            btnDefault.Font = new Font("Segoe UI Semibold", 10f);
            btnDefault.Cursor = Cursors.Hand;
            btnDefault.Click += BtnDefault_Click;
            this.Controls.Add(btnDefault);

            lblStatus = new Label();
            lblStatus.Location = new Point(20, 322);
            lblStatus.Size = new Size(430, 32);
            lblStatus.ForeColor = TextMuted;
            lblStatus.Font = new Font("Segoe UI", 8.8f);
            lblStatus.Text = "Pick any theme and click Apply. Windows Terminal reloads shaders live.";
            this.Controls.Add(lblStatus);

            lnkFolder = new LinkLabel();
            lnkFolder.Text = "Open Shaders Folder";
            lnkFolder.Location = new Point(20, 360);
            lnkFolder.AutoSize = true;
            lnkFolder.LinkColor = Color.FromArgb(116, 178, 255);
            lnkFolder.ActiveLinkColor = Color.White;
            lnkFolder.LinkBehavior = LinkBehavior.HoverUnderline;
            lnkFolder.Font = new Font("Segoe UI", 8.5f);
            lnkFolder.Click += delegate
            {
                try
                {
                    Directory.CreateDirectory(ThemeManager.ShadersDir);
                    Process.Start("explorer.exe", ThemeManager.ShadersDir);
                }
                catch (Exception ex)
                {
                    SetStatus("Could not open folder: " + ex.Message, true);
                }
            };
            this.Controls.Add(lnkFolder);

            lnkRefresh = new LinkLabel();
            lnkRefresh.Text = "Refresh List";
            lnkRefresh.Location = new Point(378, 360);
            lnkRefresh.AutoSize = true;
            lnkRefresh.LinkColor = Color.FromArgb(116, 178, 255);
            lnkRefresh.ActiveLinkColor = Color.White;
            lnkRefresh.LinkBehavior = LinkBehavior.HoverUnderline;
            lnkRefresh.Font = new Font("Segoe UI", 8.5f);
            lnkRefresh.Click += delegate
            {
                LoadThemes(false);
                SetStatus("Refreshed theme list (" + themes.Count + " themes found).", false);
            };
            this.Controls.Add(lnkRefresh);
        }

        private CheckBox CreateCheckBox(string text, int x, int y, int width, bool isChecked)
        {
            CheckBox cb = new CheckBox();
            cb.Text = text;
            cb.Location = new Point(x, y);
            cb.Size = new Size(width, 22);
            cb.Checked = isChecked;
            cb.ForeColor = TextPrimary;
            cb.BackColor = BgDark;
            cb.Font = new Font("Segoe UI", 8.8f);
            return cb;
        }

        private void LoadThemes(bool selectActive)
        {
            string prevId = null;
            ThemeInfo currentSel = themeCombo.SelectedItem as ThemeInfo;
            if (currentSel != null) prevId = currentSel.Id;

            themes = ThemeManager.GetThemes();
            activeThemeId = ThemeManager.GetActiveThemeId();

            themeCombo.BeginUpdate();
            themeCombo.Items.Clear();
            foreach (ThemeInfo t in themes)
            {
                themeCombo.Items.Add(t);
            }
            themeCombo.EndUpdate();

            string targetId = selectActive ? activeThemeId : prevId;
            int idx = 0;
            if (!string.IsNullOrEmpty(targetId))
            {
                for (int i = 0; i < themes.Count; i++)
                {
                    if (themes[i].Id.Equals(targetId, StringComparison.OrdinalIgnoreCase))
                    {
                        idx = i;
                        break;
                    }
                }
            }

            if (themeCombo.Items.Count > 0)
            {
                themeCombo.SelectedIndex = idx;
            }
            UpdateAccentForSelection();
            if (previewPanel != null) previewPanel.Invalidate();
        }

        private void UpdateAccentForSelection()
        {
            ThemeInfo t = themeCombo.SelectedItem as ThemeInfo;
            if (t == null) return;
            btnApply.BackColor = t.AccentColor;
            int r = Math.Min(255, t.AccentColor.R + 22);
            int g = Math.Min(255, t.AccentColor.G + 22);
            int b = Math.Min(255, t.AccentColor.B + 22);
            btnApply.FlatAppearance.MouseOverBackColor = Color.FromArgb(r, g, b);
            // Keep button text high contrast on bright accents like Gold / Cyan
            double luma = t.AccentColor.R * 0.299 + t.AccentColor.G * 0.587 + t.AccentColor.B * 0.114;
            btnApply.ForeColor = (luma > 175) ? Color.FromArgb(16, 18, 26) : Color.White;
        }

        private void ThemeCombo_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= themeCombo.Items.Count) return;
            ThemeInfo item = themeCombo.Items[e.Index] as ThemeInfo;
            if (item == null) return;

            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Color bg = selected ? SurfaceHover : SurfaceDark;
            using (SolidBrush bgBrush = new SolidBrush(bg))
            {
                e.Graphics.FillRectangle(bgBrush, e.Bounds);
            }

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle dotRect = new Rectangle(e.Bounds.X + 10, e.Bounds.Y + 8, 12, 12);
            using (SolidBrush dotBrush = new SolidBrush(item.AccentColor))
            {
                e.Graphics.FillEllipse(dotBrush, dotRect);
            }

            string label = item.DisplayName;
            if (item.Id.Equals(activeThemeId, StringComparison.OrdinalIgnoreCase))
            {
                label += "   [Active]";
            }

            using (SolidBrush textBrush = new SolidBrush(TextPrimary))
            {
                e.Graphics.DrawString(label, e.Font, textBrush, e.Bounds.X + 30, e.Bounds.Y + 5);
            }
        }

        private Color HueToColor(float h, int alpha)
        {
            h = ((h % 360f) + 360f) % 360f;
            float x = 1f - Math.Abs((h / 60f) % 2f - 1f);
            float r = 0, g = 0, b = 0;
            if (h < 60) { r = 1; g = x; }
            else if (h < 120) { r = x; g = 1; }
            else if (h < 180) { g = 1; b = x; }
            else if (h < 240) { g = x; b = 1; }
            else if (h < 300) { r = x; b = 1; }
            else { r = 1; b = x; }
            return Color.FromArgb(alpha, (int)(r * 255), (int)(g * 255), (int)(b * 255));
        }

        private void PreviewPanel_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, previewPanel.Width - 1, previewPanel.Height - 1);

            ThemeInfo theme = themeCombo.SelectedItem as ThemeInfo;
            if (theme == null) return;

            using (LinearGradientBrush bgBrush = new LinearGradientBrush(rect, theme.PreviewColor1, theme.PreviewColor2, 35f))
            {
                g.FillRectangle(bgBrush, rect);
            }

            if (theme.Id == "matrix-aurora")
            {
                using (SolidBrush darkBg = new SolidBrush(Color.FromArgb(4, 12, 10)))
                {
                    g.FillRectangle(darkBg, rect);
                }
                // Aurora borealis curtains
                for (int i = 0; i < 3; i++)
                {
                    float yOff = 18f + i * 16f + (float)Math.Sin(animTime * 0.9f + i) * 6f;
                    Color ac = (i == 1) ? Color.FromArgb(75, 110, 45, 220) : Color.FromArgb(80, 15, 225, 145);
                    using (Pen ap = new Pen(ac, 18f))
                    {
                        g.DrawBezier(ap, new PointF(-10, yOff), new PointF(140, yOff - 16), new PointF(290, yOff + 16), new PointF(440, yOff));
                    }
                }
                // Cascading mirrored Katakana/digit rain
                using (Font mf = new Font("Consolas", 9.5f, FontStyle.Bold))
                {
                    for (int col = 0; col < 24; col++)
                    {
                        float x = 8 + col * 18;
                        float speed = 1.6f + (col % 5) * 0.55f;
                        float headY = ((animTime * speed * 14f + col * 37f) % (rect.Height + 60)) - 20;
                        for (int k = 0; k < 5; k++)
                        {
                            float gy = headY - k * 13;
                            if (gy < -12 || gy > rect.Height) continue;
                            int idx = (col * 7 + k * 3 + (int)(animTime * 3)) % MatrixGlyphs.Length;
                            Color c = (k == 0) ? Color.FromArgb(245, 215, 255, 230) : Color.FromArgb(Math.Max(30, 210 - k * 42), 20, 240, 110);
                            using (SolidBrush mb = new SolidBrush(c))
                            {
                                g.DrawString(MatrixGlyphs[idx], mf, mb, x, gy);
                            }
                        }
                    }
                }
            }
            else if (theme.Id == "trippy-aurora")
            {
                for (int i = 0; i < 4; i++)
                {
                    float yOff = 24f + i * 20f + (float)Math.Sin(animTime + i * 1.4f) * 8f;
                    Color ribbonCol = (i % 2 == 0) ? Color.FromArgb(95, 210, 48, 255) : Color.FromArgb(85, 0, 232, 240);
                    using (Pen p = new Pen(ribbonCol, 14f))
                    {
                        g.DrawBezier(p, new PointF(-10, yOff),
                            new PointF(140, yOff - 24f * (float)Math.Sin(animTime * 0.8f + i)),
                            new PointF(280, yOff + 24f * (float)Math.Cos(animTime * 0.7f + i)),
                            new PointF(440, yOff));
                    }
                }
            }
            else if (theme.Id == "winter-campfire")
            {
                using (LinearGradientBrush night = new LinearGradientBrush(rect, Color.FromArgb(10, 18, 42), Color.FromArgb(8, 14, 28), 90f))
                {
                    g.FillRectangle(night, rect);
                }
                float cx = rect.Width * 0.5f, cy = rect.Height * 0.64f;
                float flick = 0.88f + 0.12f * (float)Math.Sin(animTime * 4.5f);
                using (SolidBrush glow1 = new SolidBrush(Color.FromArgb((int)(55 * flick), 255, 110, 28)))
                    g.FillEllipse(glow1, cx - 78, cy - 52, 156, 98);
                using (SolidBrush glow2 = new SolidBrush(Color.FromArgb((int)(135 * flick), 255, 138, 32)))
                    g.FillEllipse(glow2, cx - 22, cy - 28, 44, 48);
                using (SolidBrush core = new SolidBrush(Color.FromArgb(225, 255, 228, 128)))
                    g.FillEllipse(core, cx - 10, cy - 16, 20, 26);
                using (Pen logPen = new Pen(Color.FromArgb(115, 58, 28), 5f))
                {
                    g.DrawLine(logPen, cx - 24, cy + 16, cx + 24, cy + 8);
                    g.DrawLine(logPen, cx - 24, cy + 8, cx + 24, cy + 16);
                }
                // Crystalline 6-arm snowflakes
                using (Pen sp = new Pen(Color.FromArgb(195, 225, 245, 255), 1.2f))
                {
                    for (int i = 0; i < 18; i++)
                    {
                        float sx = ((i * 59 + (float)Math.Sin(animTime + i) * 14f) % rect.Width + rect.Width) % rect.Width;
                        float sy = ((i * 29 + animTime * (10f + (i % 3) * 5f)) % rect.Height);
                        float r = 2.5f + (i % 3) * 1.8f;
                        for (int a = 0; a < 3; a++)
                        {
                            double ang = animTime * 0.8 + i + a * Math.PI / 3.0;
                            float dx = (float)Math.Cos(ang) * r;
                            float dy = (float)Math.Sin(ang) * r;
                            g.DrawLine(sp, sx - dx, sy - dy, sx + dx, sy + dy);
                        }
                    }
                }
                using (LinearGradientBrush festBrush = new LinearGradientBrush(rect, Color.FromArgb(245, 48, 72), Color.FromArgb(32, 225, 118), (animTime * 40f) % 360f))
                using (Pen festPen = new Pen(festBrush, 3f))
                {
                    g.DrawRectangle(festPen, 1, 1, rect.Width - 2, rect.Height - 2);
                }
            }
            else if (theme.Id == "pixel-snow")
            {
                using (LinearGradientBrush night = new LinearGradientBrush(rect, Color.FromArgb(4, 8, 24), Color.FromArgb(12, 24, 62), 90f))
                    g.FillRectangle(night, rect);
                for (int i = 0; i < 22; i++)
                {
                    float sx = (float)Math.Floor((((i * 47 + (float)Math.Sin(animTime * 0.7f + i) * 12f) % rect.Width + rect.Width) % rect.Width) / 4f) * 4f;
                    float sy = (float)Math.Floor(((i * 31 + animTime * (9f + (i % 3) * 7f)) % rect.Height) / 4f) * 4f;
                    int px = (i % 3 == 0) ? 3 : 2;
                    using (SolidBrush pb = new SolidBrush(Color.FromArgb(215, 200, 228, 255)))
                    {
                        g.FillRectangle(pb, sx, sy, px, px);
                        g.FillRectangle(pb, sx - px, sy, px, px);
                        g.FillRectangle(pb, sx + px, sy, px, px);
                        g.FillRectangle(pb, sx, sy - px, px, px);
                        g.FillRectangle(pb, sx, sy + px, px, px);
                    }
                }
            }
            else if (theme.Id == "midnight-fireworks")
            {
                using (LinearGradientBrush night = new LinearGradientBrush(rect, Color.FromArgb(8, 10, 28), Color.FromArgb(24, 14, 48), 90f))
                    g.FillRectangle(night, rect);
                float[] bxs = new float[] { 95f, 220f, 345f };
                float[] bys = new float[] { 42f, 34f, 48f };
                for (int b = 0; b < 3; b++)
                {
                    float phase = (animTime * 0.45f + b * 0.35f) % 1f;
                    float rad = phase * 36f;
                    int alpha = (int)((1f - phase) * 235);
                    Color fc = HueToColor((b * 120 + animTime * 25f), Math.Max(20, alpha));
                    using (Pen fp = new Pen(fc, 2f))
                    {
                        for (int s = 0; s < 14; s++)
                        {
                            double a = s * (Math.PI * 2.0 / 14.0);
                            float x1 = bxs[b] + (float)Math.Cos(a) * rad * 0.55f;
                            float y1 = bys[b] + (float)Math.Sin(a) * rad * 0.55f + phase * phase * 10f;
                            float x2 = bxs[b] + (float)Math.Cos(a) * rad;
                            float y2 = bys[b] + (float)Math.Sin(a) * rad + phase * phase * 16f;
                            g.DrawLine(fp, x1, y1, x2, y2);
                        }
                    }
                }
            }
            else if (theme.Id == "liquid-gold")
            {
                using (LinearGradientBrush gbg = new LinearGradientBrush(rect, Color.FromArgb(18, 13, 6), Color.FromArgb(62, 42, 10), 25f))
                    g.FillRectangle(gbg, rect);
                for (int i = 0; i < 6; i++)
                {
                    float y = 14 + i * 18 + (float)Math.Sin(animTime * 0.8f + i) * 7f;
                    using (Pen gp = new Pen(Color.FromArgb(115, 250, 200, 62), 7f))
                    {
                        g.DrawBezier(gp, new PointF(-10, y), new PointF(140, y + 18 * (float)Math.Sin(animTime + i)),
                            new PointF(290, y - 18 * (float)Math.Cos(animTime + i)), new PointF(440, y));
                    }
                }
                using (SolidBrush dust = new SolidBrush(Color.FromArgb(220, 255, 240, 165)))
                {
                    for (int i = 0; i < 16; i++)
                    {
                        float sx = (i * 67 + 13) % rect.Width;
                        float sy = (rect.Height - ((i * 23 + animTime * 11f) % rect.Height));
                        g.FillEllipse(dust, sx, sy, 3, 3);
                    }
                }
            }
            else if (theme.Id == "rgb-hyperdrive")
            {
                using (SolidBrush dark = new SolidBrush(Color.FromArgb(10, 10, 20)))
                    g.FillRectangle(dark, rect);
                float cx = rect.Width * 0.5f, cy = rect.Height * 0.45f;
                for (int i = 0; i < 28; i++)
                {
                    double a = i * (Math.PI * 2.0 / 28.0);
                    float prog = ((animTime * 0.8f + (i * 0.13f)) % 1f);
                    float r1 = 10 + prog * 180f;
                    float r2 = r1 + 12 + prog * 28f;
                    using (Pen rp = new Pen(HueToColor(i * 14f + animTime * 80f, (int)(prog * 220)), 2.2f))
                    {
                        g.DrawLine(rp, cx + (float)Math.Cos(a) * r1, cy + (float)Math.Sin(a) * r1,
                            cx + (float)Math.Cos(a) * r2, cy + (float)Math.Sin(a) * r2);
                    }
                }
            }
            else if (theme.Id == "sakura-pink")
            {
                using (LinearGradientBrush pbg = new LinearGradientBrush(rect, Color.FromArgb(36, 8, 28), Color.FromArgb(95, 18, 66), 65f))
                    g.FillRectangle(pbg, rect);
                for (int i = 0; i < 18; i++)
                {
                    float px = ((rect.Width - ((i * 53 + animTime * 16f) % rect.Width)) + rect.Width) % rect.Width;
                    float py = (i * 29 + animTime * (10f + (i % 3) * 4f)) % rect.Height;
                    using (SolidBrush pb = new SolidBrush(Color.FromArgb(210, 255, 165 + (i % 4) * 18, 215)))
                    {
                        g.FillEllipse(pb, px, py, 8, 5);
                    }
                }
            }
            else if (theme.Id == "purple-ocean")
            {
                using (LinearGradientBrush vsky = new LinearGradientBrush(rect, Color.FromArgb(16, 6, 44), Color.FromArgb(78, 24, 128), 90f))
                    g.FillRectangle(vsky, rect);
                // Lavender moon
                using (SolidBrush mg = new SolidBrush(Color.FromArgb(70, 185, 110, 255)))
                    g.FillEllipse(mg, rect.Width / 2 - 36, 6, 72, 72);
                using (SolidBrush md = new SolidBrush(Color.FromArgb(235, 242, 224, 255)))
                    g.FillEllipse(md, rect.Width / 2 - 16, 22, 32, 32);
                // 4 animated rolling purple water waves
                for (int w = 0; w < 4; w++)
                {
                    List<PointF> pts = new List<PointF>();
                    float baseY = 58 + w * 16;
                    pts.Add(new PointF(0, rect.Height));
                    for (int x = 0; x <= rect.Width; x += 14)
                    {
                        float wy = baseY + (float)Math.Sin(x * 0.032 + animTime * (1.2f + w * 0.4f) * (w % 2 == 0 ? 1 : -1) + w) * (5f + w * 1.5f);
                        pts.Add(new PointF(x, wy));
                    }
                    pts.Add(new PointF(rect.Width, rect.Height));
                    Color wc = Color.FromArgb(210, 56 + w * 22, 18 + w * 12, 115 + w * 28);
                    using (SolidBrush wb = new SolidBrush(wc))
                        g.FillPolygon(wb, pts.ToArray());
                    using (Pen foam = new Pen(Color.FromArgb(150, 225, 185, 255), 1.6f))
                    {
                        for (int k = 1; k < pts.Count - 2; k++)
                            g.DrawLine(foam, pts[k], pts[k + 1]);
                    }
                }
            }
            else if (theme.Id == "cyber-synthwave")
            {
                using (LinearGradientBrush sbg = new LinearGradientBrush(rect, Color.FromArgb(14, 5, 36), Color.FromArgb(88, 12, 92), 90f))
                    g.FillRectangle(sbg, rect);
                // Retro sun
                using (LinearGradientBrush sunB = new LinearGradientBrush(new Rectangle(175, 10, 80, 72), Color.FromArgb(255, 224, 56), Color.FromArgb(255, 34, 138), 90f))
                    g.FillEllipse(sunB, 175, 10, 80, 72);
                // Perspective neon grid
                using (SolidBrush gnd = new SolidBrush(Color.FromArgb(220, 18, 6, 36)))
                    g.FillRectangle(gnd, 0, 66, rect.Width, rect.Height - 66);
                using (Pen gp = new Pen(Color.FromArgb(175, 255, 45, 175), 1.2f))
                {
                    g.DrawLine(gp, 0, 66, rect.Width, 66);
                    for (int i = -6; i <= 6; i++)
                        g.DrawLine(gp, rect.Width * 0.5f + i * 24, 66, rect.Width * 0.5f + i * 78, rect.Height);
                    for (int r = 0; r < 5; r++)
                    {
                        float t = ((r / 5f + animTime * 0.12f) % 1f);
                        float gy = 66 + t * t * (rect.Height - 66);
                        g.DrawLine(gp, 0, gy, rect.Width, gy);
                    }
                }
            }
            else if (theme.Id == "volcanic-lava")
            {
                using (SolidBrush obs = new SolidBrush(Color.FromArgb(20, 11, 10)))
                    g.FillRectangle(obs, rect);
                float pulse = 0.78f + 0.22f * (float)Math.Sin(animTime * 2.2f);
                using (Pen lp1 = new Pen(Color.FromArgb((int)(210 * pulse), 255, 78, 18), 5f))
                using (Pen lp2 = new Pen(Color.FromArgb((int)(230 * pulse), 255, 215, 80), 1.8f))
                {
                    PointF[] crack1 = new PointF[] { new PointF(10, 115), new PointF(95, 72), new PointF(175, 92), new PointF(265, 44), new PointF(360, 68), new PointF(430, 26) };
                    PointF[] crack2 = new PointF[] { new PointF(65, 14), new PointF(140, 48), new PointF(220, 32), new PointF(315, 86), new PointF(415, 112) };
                    g.DrawLines(lp1, crack1); g.DrawLines(lp2, crack1);
                    g.DrawLines(lp1, crack2); g.DrawLines(lp2, crack2);
                }
            }
            else if (theme.Id == "cosmic-blackhole")
            {
                using (SolidBrush sp = new SolidBrush(Color.FromArgb(6, 7, 18)))
                    g.FillRectangle(sp, rect);
                float cx = rect.Width * 0.5f, cy = rect.Height * 0.44f;
                using (SolidBrush st = new SolidBrush(Color.FromArgb(180, 200, 220, 255)))
                {
                    for (int i = 0; i < 24; i++)
                        g.FillEllipse(st, (i * 73 + 11) % rect.Width, (i * 41 + 7) % rect.Height, 2, 2);
                }
                // Accretion disk & photon ring
                using (Pen diskPen = new Pen(Color.FromArgb(190, 255, 142, 42), 7f))
                    g.DrawEllipse(diskPen, cx - 88, cy - 15, 176, 30);
                using (Pen ringPen = new Pen(Color.FromArgb(225, 255, 198, 95), 3f))
                    g.DrawEllipse(ringPen, cx - 26, cy - 26, 52, 52);
                using (SolidBrush bh = new SolidBrush(Color.Black))
                    g.FillEllipse(bh, cx - 22, cy - 22, 44, 44);
                using (Pen frontArc = new Pen(Color.FromArgb(230, 255, 214, 128), 3f))
                    g.DrawArc(frontArc, cx - 88, cy - 15, 176, 30, 5, 170);
            }

            // Bottom scrim for legible title + description
            using (LinearGradientBrush scrim = new LinearGradientBrush(
                new Rectangle(0, 54, rect.Width, rect.Height - 54),
                Color.FromArgb(15, 10, 14, 22),
                Color.FromArgb(225, 12, 14, 22),
                90f))
            {
                g.FillRectangle(scrim, 0, 54, rect.Width, rect.Height - 54);
            }

            using (Font titleFont = new Font("Segoe UI Semibold", 13.5f))
            using (SolidBrush titleBrush = new SolidBrush(Color.White))
            {
                g.DrawString(theme.DisplayName, titleFont, titleBrush, 14, 66);
            }

            if (theme.Id.Equals(activeThemeId, StringComparison.OrdinalIgnoreCase))
            {
                Rectangle badge = new Rectangle(rect.Width - 76, 12, 64, 21);
                using (SolidBrush badgeBg = new SolidBrush(Color.FromArgb(220, 22, 168, 92)))
                using (Font badgeFont = new Font("Segoe UI Semibold", 7.8f))
                using (SolidBrush badgeText = new SolidBrush(Color.White))
                {
                    g.FillRectangle(badgeBg, badge);
                    g.DrawString("ACTIVE", badgeFont, badgeText, badge.X + 11, badge.Y + 3);
                }
            }

            using (Font descFont = new Font("Segoe UI", 8.5f))
            using (SolidBrush descBrush = new SolidBrush(Color.FromArgb(220, 228, 242)))
            {
                g.DrawString(theme.Description, descFont, descBrush, new RectangleF(14, 94, rect.Width - 28, 28));
            }

            using (Pen borderPen = new Pen(BorderSubtle, 1f))
            {
                g.DrawRectangle(borderPen, rect);
            }
        }

        private void BtnApply_Click(object sender, EventArgs e)
        {
            ThemeInfo theme = themeCombo.SelectedItem as ThemeInfo;
            if (theme == null) return;

            try
            {
                string msg = ThemeManager.ApplyTheme(theme, chkWt.Checked, chkPrompt.Checked, chkStatusline.Checked);
                activeThemeId = theme.Id;
                themeCombo.Invalidate();
                previewPanel.Invalidate();
                SetStatus(msg + " (Open a new tab to reload PS prompt.)", false);
            }
            catch (Exception ex)
            {
                SetStatus("Error applying theme: " + ex.Message, true);
            }
        }

        private void BtnDefault_Click(object sender, EventArgs e)
        {
            try
            {
                string msg = ThemeManager.ResetToDefault(chkWt.Checked, chkPrompt.Checked, chkStatusline.Checked);
                activeThemeId = "default";
                themeCombo.Invalidate();
                previewPanel.Invalidate();
                SetStatus(msg + " (Windows Terminal shader cleared.)", false);
            }
            catch (Exception ex)
            {
                SetStatus("Error resetting to default: " + ex.Message, true);
            }
        }

        private void SetStatus(string text, bool isError)
        {
            lblStatus.Text = text;
            lblStatus.ForeColor = isError
                ? Color.FromArgb(255, 110, 110)
                : Color.FromArgb(118, 232, 165);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && animTimer != null)
            {
                animTimer.Stop();
                animTimer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}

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

        public MainForm()
        {
            this.Text = "Trippy Terminal";
            this.ClientSize = new Size(460, 382);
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
                animTime += 0.05f;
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
            // Animated Preview Card
            previewPanel = new PreviewPanel();
            previewPanel.Location = new Point(20, 18);
            previewPanel.Size = new Size(420, 118);
            previewPanel.Paint += PreviewPanel_Paint;
            this.Controls.Add(previewPanel);

            // Section label
            Label lblSelect = new Label();
            lblSelect.Text = "Terminal Theme";
            lblSelect.Location = new Point(20, 148);
            lblSelect.Size = new Size(200, 20);
            lblSelect.ForeColor = TextMuted;
            lblSelect.Font = new Font("Segoe UI Semibold", 9f);
            this.Controls.Add(lblSelect);

            // Owner-drawn Dark Dropdown
            themeCombo = new ComboBox();
            themeCombo.Location = new Point(20, 172);
            themeCombo.Size = new Size(420, 34);
            themeCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            themeCombo.DrawMode = DrawMode.OwnerDrawFixed;
            themeCombo.ItemHeight = 28;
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

            // Targets row
            Label lblTargets = new Label();
            lblTargets.Text = "Apply to:";
            lblTargets.Location = new Point(20, 218);
            lblTargets.Size = new Size(70, 22);
            lblTargets.ForeColor = TextMuted;
            lblTargets.Font = new Font("Segoe UI", 9f);
            this.Controls.Add(lblTargets);

            chkWt = CreateCheckBox("Windows Terminal", 88, 217, 134, true);
            chkPrompt = CreateCheckBox("PS Prompt", 226, 217, 94, true);
            chkStatusline = CreateCheckBox("Statusline", 326, 217, 114, true);
            this.Controls.Add(chkWt);
            this.Controls.Add(chkPrompt);
            this.Controls.Add(chkStatusline);

            // Apply Theme button
            btnApply = new Button();
            btnApply.Text = "Apply Theme";
            btnApply.Location = new Point(20, 256);
            btnApply.Size = new Size(216, 44);
            btnApply.FlatStyle = FlatStyle.Flat;
            btnApply.FlatAppearance.BorderSize = 0;
            btnApply.BackColor = Color.FromArgb(142, 68, 232);
            btnApply.ForeColor = Color.White;
            btnApply.Font = new Font("Segoe UI Semibold", 10.5f);
            btnApply.Cursor = Cursors.Hand;
            btnApply.Click += BtnApply_Click;
            this.Controls.Add(btnApply);

            // Set to Default button
            btnDefault = new Button();
            btnDefault.Text = "Set to Default";
            btnDefault.Location = new Point(248, 256);
            btnDefault.Size = new Size(192, 44);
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

            // Status bar & links
            lblStatus = new Label();
            lblStatus.Location = new Point(20, 314);
            lblStatus.Size = new Size(420, 32);
            lblStatus.ForeColor = TextMuted;
            lblStatus.Font = new Font("Segoe UI", 8.8f);
            lblStatus.Text = "Pick a theme and hit Apply. Windows Terminal updates live.";
            this.Controls.Add(lblStatus);

            lnkFolder = new LinkLabel();
            lnkFolder.Text = "Open Shaders Folder";
            lnkFolder.Location = new Point(20, 352);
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
            lnkRefresh.Location = new Point(368, 352);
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

        private void PreviewPanel_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, previewPanel.Width - 1, previewPanel.Height - 1);

            ThemeInfo theme = themeCombo.SelectedItem as ThemeInfo;
            if (theme == null) return;

            // Theme background preview
            using (LinearGradientBrush bgBrush = new LinearGradientBrush(rect, theme.PreviewColor1, theme.PreviewColor2, 35f))
            {
                g.FillRectangle(bgBrush, rect);
            }

            if (theme.Id == "trippy-aurora")
            {
                // Flowing neon aurora ribbons
                for (int i = 0; i < 4; i++)
                {
                    float yOff = 24f + i * 20f + (float)Math.Sin(animTime + i * 1.4f) * 8f;
                    Color ribbonCol = (i % 2 == 0)
                        ? Color.FromArgb(90, 210, 48, 255)
                        : Color.FromArgb(80, 0, 232, 240);
                    using (Pen p = new Pen(ribbonCol, 14f))
                    {
                        g.DrawBezier(p,
                            new PointF(-10, yOff),
                            new PointF(140, yOff - 24f * (float)Math.Sin(animTime * 0.8f + i)),
                            new PointF(280, yOff + 24f * (float)Math.Cos(animTime * 0.7f + i)),
                            new PointF(430, yOff));
                    }
                }
            }
            else if (theme.Id == "winter-campfire")
            {
                // Deep winter night gradient
                using (LinearGradientBrush night = new LinearGradientBrush(rect, Color.FromArgb(10, 18, 42), Color.FromArgb(8, 14, 28), 90f))
                {
                    g.FillRectangle(night, rect);
                }

                // Warm radial glow in the middle
                float cx = rect.Width * 0.5f;
                float cy = rect.Height * 0.66f;
                float flick = 0.88f + 0.12f * (float)Math.Sin(animTime * 4.5f);
                using (SolidBrush glow1 = new SolidBrush(Color.FromArgb((int)(55 * flick), 255, 110, 28)))
                {
                    g.FillEllipse(glow1, cx - 75, cy - 52, 150, 96);
                }
                using (SolidBrush glow2 = new SolidBrush(Color.FromArgb((int)(120 * flick), 255, 138, 32)))
                {
                    g.FillEllipse(glow2, cx - 22, cy - 28, 44, 48);
                }
                using (SolidBrush core = new SolidBrush(Color.FromArgb(220, 255, 228, 128)))
                {
                    g.FillEllipse(core, cx - 10, cy - 16, 20, 26);
                }

                // Crossed logs
                using (Pen logPen = new Pen(Color.FromArgb(115, 58, 28), 5f))
                {
                    g.DrawLine(logPen, cx - 24, cy + 16, cx + 24, cy + 8);
                    g.DrawLine(logPen, cx - 24, cy + 8, cx + 24, cy + 16);
                }

                // Falling snow dots
                using (SolidBrush snowBrush = new SolidBrush(Color.FromArgb(185, 220, 240, 255)))
                {
                    for (int i = 0; i < 24; i++)
                    {
                        float sx = ((i * 53 + (float)Math.Sin(animTime + i) * 14f) % rect.Width + rect.Width) % rect.Width;
                        float sy = ((i * 29 + animTime * (12f + (i % 3) * 6f)) % rect.Height);
                        float sz = 2f + (i % 3);
                        g.FillEllipse(snowBrush, sx, sy, sz, sz);
                    }
                }

                // Red & green rainbow border trim
                Color cRed = Color.FromArgb(245, 48, 72);
                Color cGreen = Color.FromArgb(32, 225, 118);
                using (LinearGradientBrush festBrush = new LinearGradientBrush(rect, cRed, cGreen, (animTime * 40f) % 360f))
                using (Pen festPen = new Pen(festBrush, 3f))
                {
                    g.DrawRectangle(festPen, 1, 1, rect.Width - 2, rect.Height - 2);
                }
            }
            else if (theme.Id == "pixel-snow")
            {
                using (LinearGradientBrush night = new LinearGradientBrush(rect, Color.FromArgb(4, 8, 24), Color.FromArgb(12, 24, 62), 90f))
                {
                    g.FillRectangle(night, rect);
                }
                for (int i = 0; i < 26; i++)
                {
                    float sx = (float)Math.Floor((((i * 47 + (float)Math.Sin(animTime * 0.7f + i) * 12f) % rect.Width + rect.Width) % rect.Width) / 4f) * 4f;
                    float sy = (float)Math.Floor(((i * 31 + animTime * (10f + (i % 3) * 8f)) % rect.Height) / 4f) * 4f;
                    int sz = (i % 3 == 0) ? 6 : (i % 3 == 1 ? 4 : 2);
                    int alpha = (sz == 6) ? 235 : (sz == 4 ? 175 : 120);
                    using (SolidBrush pxBrush = new SolidBrush(Color.FromArgb(alpha, 195, 225, 255)))
                    {
                        g.FillRectangle(pxBrush, sx, sy, sz, sz);
                    }
                }
            }

            // Subtle dark gradient scrim at bottom so title & description are always crisp
            using (LinearGradientBrush scrim = new LinearGradientBrush(
                new Rectangle(0, 48, rect.Width, rect.Height - 48),
                Color.FromArgb(10, 10, 14, 22),
                Color.FromArgb(215, 12, 14, 22),
                90f))
            {
                g.FillRectangle(scrim, 0, 48, rect.Width, rect.Height - 48);
            }

            // Theme Name + Active Badge
            using (Font titleFont = new Font("Segoe UI Semibold", 13.5f))
            using (SolidBrush titleBrush = new SolidBrush(Color.White))
            {
                g.DrawString(theme.DisplayName, titleFont, titleBrush, 14, 58);
            }

            if (theme.Id.Equals(activeThemeId, StringComparison.OrdinalIgnoreCase))
            {
                Rectangle badge = new Rectangle(rect.Width - 76, 12, 64, 21);
                using (SolidBrush badgeBg = new SolidBrush(Color.FromArgb(215, 22, 168, 92)))
                using (Font badgeFont = new Font("Segoe UI Semibold", 7.8f))
                using (SolidBrush badgeText = new SolidBrush(Color.White))
                {
                    g.FillRectangle(badgeBg, badge);
                    g.DrawString("ACTIVE", badgeFont, badgeText, badge.X + 11, badge.Y + 3);
                }
            }

            using (Font descFont = new Font("Segoe UI", 8.5f))
            using (SolidBrush descBrush = new SolidBrush(Color.FromArgb(215, 224, 240)))
            {
                g.DrawString(theme.Description, descFont, descBrush, new RectangleF(14, 86, rect.Width - 28, 28));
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

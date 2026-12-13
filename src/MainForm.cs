using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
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
        private CheckBox chkStylizedBar;
        private Button btnCustomize;
        private Button btnApply;
        private Button btnDefault;
        private Button btnInstallFont;
        private Label lblFontStatus;
        private Label lblStatus;
        private Label lblVersion;
        private LinkLabel lnkFolder;
        private LinkLabel lnkSubmit;
        private LinkLabel lnkRefresh;
        private System.Windows.Forms.Timer animTimer;
        private float animTime;
        private readonly bool skipAutoUpdate;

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

        public MainForm() : this(false) { }

        public MainForm(bool skipAutoUpdate)
        {
            this.skipAutoUpdate = skipAutoUpdate;
            this.Text = "Trippy Terminal v" + ThemeManager.AppVersion;
            this.ClientSize = new Size(480, 470);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = BgDark;
            this.ForeColor = TextPrimary;
            this.Font = new Font("Segoe UI", 9.5f);
            this.Icon = CreateAppIcon();

            BuildUi();
            LoadThemes(true);
            RefreshNerdFontBadge();

            animTimer = new System.Windows.Forms.Timer();
            animTimer.Interval = 33;
            animTimer.Tick += delegate
            {
                animTime += 0.055f;
                if (previewPanel != null) previewPanel.Invalidate();
            };
            animTimer.Start();

            this.Shown += delegate
            {
                if (this.skipAutoUpdate)
                {
                    SetVersionBadge("v" + ThemeManager.AppVersion + " \u00B7 Updated", Color.FromArgb(110, 224, 156));
                }
                else if (!ThemeManager.GetPreferences().AutoUpdateOnLaunch)
                {
                    SetVersionBadge("v" + ThemeManager.AppVersion + " \u00B7 Auto-update off (change in Customize)", Color.FromArgb(116, 124, 148));
                }
                else
                {
                    StartAutoUpdateCheck();
                }
            };
        }

        public static Icon CreateAppIcon()
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (LinearGradientBrush bg = new LinearGradientBrush(new Rectangle(0, 0, 32, 32),
                    Color.FromArgb(148, 45, 255), Color.FromArgb(12, 215, 232), 45f))
                {
                    g.FillEllipse(bg, 1, 1, 30, 30);
                }
                using (SolidBrush inner = new SolidBrush(Color.FromArgb(16, 18, 28)))
                {
                    g.FillEllipse(inner, 4, 4, 24, 24);
                }
                using (Pen p = new Pen(Color.FromArgb(88, 242, 198), 2.4f))
                {
                    g.DrawLine(p, 9, 12, 15, 16);
                    g.DrawLine(p, 15, 16, 9, 20);
                    g.DrawLine(p, 16, 20, 23, 20);
                }
                return Icon.FromHandle(bmp.GetHicon());
            }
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
            previewPanel.Size = new Size(440, 128);
            previewPanel.Paint += PreviewPanel_Paint;
            this.Controls.Add(previewPanel);

            Label lblSelect = new Label();
            lblSelect.Text = "Terminal Theme";
            lblSelect.Location = new Point(20, 156);
            lblSelect.Size = new Size(140, 20);
            lblSelect.ForeColor = TextMuted;
            lblSelect.Font = new Font("Segoe UI Semibold", 9f);
            this.Controls.Add(lblSelect);

            lblFontStatus = new Label();
            lblFontStatus.Location = new Point(195, 156);
            lblFontStatus.Size = new Size(165, 20);
            lblFontStatus.TextAlign = ContentAlignment.MiddleRight;
            lblFontStatus.Font = new Font("Segoe UI", 8.2f);
            this.Controls.Add(lblFontStatus);

            btnInstallFont = new Button();
            btnInstallFont.Text = "Install Nerd Font";
            btnInstallFont.Location = new Point(362, 153);
            btnInstallFont.Size = new Size(98, 23);
            btnInstallFont.FlatStyle = FlatStyle.Flat;
            btnInstallFont.FlatAppearance.BorderSize = 0;
            btnInstallFont.BackColor = Color.FromArgb(215, 128, 32);
            btnInstallFont.ForeColor = Color.White;
            btnInstallFont.Font = new Font("Segoe UI Semibold", 7.8f);
            btnInstallFont.Cursor = Cursors.Hand;
            btnInstallFont.Visible = false;
            btnInstallFont.Click += BtnInstallFont_Click;
            this.Controls.Add(btnInstallFont);

            themeCombo = new ComboBox();
            themeCombo.Location = new Point(20, 180);
            themeCombo.Size = new Size(440, 34);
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

            // Targets row 1: Shader + PS Prompt
            chkWt = CreateCheckBox("Windows Terminal Shader", 20, 224, 185, true);
            chkPrompt = CreateCheckBox("Themed PowerShell Prompt", 218, 224, 210, true);
            this.Controls.Add(chkWt);
            this.Controls.Add(chkPrompt);

            // Stylized Status Bar option row + AI CLI Setup button
            chkStylizedBar = CreateCheckBox("Enable Stylized Status Bar (uses Nerd Font)", 20, 250, 316, ThemeManager.GetStylizedStatusBarEnabled());
            chkStylizedBar.ForeColor = Color.FromArgb(196, 216, 255);
            chkStylizedBar.CheckedChanged += delegate
            {
                ThemeManager.SetStylizedStatusBarEnabled(chkStylizedBar.Checked);
            };
            this.Controls.Add(chkStylizedBar);

            Button btnAiCli = new Button();
            btnAiCli.Text = "AI CLI Setup...";
            btnAiCli.Location = new Point(342, 247);
            btnAiCli.Size = new Size(118, 25);
            btnAiCli.FlatStyle = FlatStyle.Flat;
            btnAiCli.FlatAppearance.BorderSize = 1;
            btnAiCli.FlatAppearance.BorderColor = BorderSubtle;
            btnAiCli.FlatAppearance.MouseOverBackColor = SurfaceHover;
            btnAiCli.BackColor = SurfaceDark;
            btnAiCli.ForeColor = Color.FromArgb(148, 218, 255);
            btnAiCli.Font = new Font("Segoe UI Semibold", 8.2f);
            btnAiCli.Cursor = Cursors.Hand;
            btnAiCli.Click += delegate
            {
                ThemeInfo sel = themeCombo.SelectedItem as ThemeInfo;
                if (sel == null && themes != null && themes.Count > 0) sel = themes[0];
                if (sel == null) return;
                using (AiCliDialog dlg = new AiCliDialog(sel))
                {
                    dlg.ShowDialog(this);
                }
                chkStylizedBar.Checked = ThemeManager.GetStylizedStatusBarEnabled();
            };
            this.Controls.Add(btnAiCli);

            // Customize & Preferences button (Readability modes, Acrylic, Brightness, Auto-Update!)
            btnCustomize = new Button();
            btnCustomize.Text = "\u2699  Customize Look, Text Readability & Preferences...";
            btnCustomize.Location = new Point(20, 276);
            btnCustomize.Size = new Size(440, 28);
            btnCustomize.FlatStyle = FlatStyle.Flat;
            btnCustomize.FlatAppearance.BorderSize = 1;
            btnCustomize.FlatAppearance.BorderColor = BorderSubtle;
            btnCustomize.FlatAppearance.MouseOverBackColor = SurfaceHover;
            btnCustomize.BackColor = SurfaceDark;
            btnCustomize.ForeColor = Color.FromArgb(198, 236, 214);
            btnCustomize.Font = new Font("Segoe UI Semibold", 8.6f);
            btnCustomize.Cursor = Cursors.Hand;
            btnCustomize.Click += delegate
            {
                using (CustomizeDialog dlg = new CustomizeDialog())
                {
                    dlg.ShowDialog(this);
                }
                UserPreferences p = ThemeManager.GetPreferences();
                if (!p.AutoUpdateOnLaunch)
                {
                    SetVersionBadge("v" + ThemeManager.AppVersion + " \u00B7 Auto-update off", Color.FromArgb(116, 124, 148));
                }
            };
            this.Controls.Add(btnCustomize);

            // Primary Action Buttons
            btnApply = new Button();
            btnApply.Text = "Apply Theme";
            btnApply.Location = new Point(20, 314);
            btnApply.Size = new Size(228, 44);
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
            btnDefault.Location = new Point(260, 314);
            btnDefault.Size = new Size(200, 44);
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

            // Status Strip
            lblStatus = new Label();
            lblStatus.Location = new Point(20, 366);
            lblStatus.Size = new Size(440, 34);
            lblStatus.ForeColor = TextMuted;
            lblStatus.Font = new Font("Segoe UI", 8.8f);
            lblStatus.Text = "Pick any theme and click Apply. Windows Terminal reloads shaders live.";
            this.Controls.Add(lblStatus);

            // Footer links: Shaders Folder | Submit a Theme | Refresh List
            lnkFolder = CreateLink("Open Shaders Folder", 20, 410);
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

            lnkSubmit = CreateLink("Submit a Theme (Get Credited)", 168, 410);
            lnkSubmit.LinkColor = Color.FromArgb(130, 238, 178);
            lnkSubmit.Click += delegate
            {
                try
                {
                    Process.Start(new ProcessStartInfo(ThemeManager.SubmitThemeUrl) { UseShellExecute = true });
                }
                catch (Exception ex)
                {
                    SetStatus("Could not open browser: " + ex.Message, true);
                }
            };
            this.Controls.Add(lnkSubmit);

            lnkRefresh = CreateLink("Refresh", 410, 410);
            lnkRefresh.Click += delegate
            {
                LoadThemes(false);
                RefreshNerdFontBadge();
                SetStatus("Refreshed theme list (" + themes.Count + " themes found).", false);
            };
            this.Controls.Add(lnkRefresh);

            lblVersion = new Label();
            lblVersion.Location = new Point(20, 440);
            lblVersion.Size = new Size(440, 18);
            lblVersion.ForeColor = Color.FromArgb(116, 124, 148);
            lblVersion.Font = new Font("Segoe UI", 8.0f);
            lblVersion.Text = "v" + ThemeManager.AppVersion + " \u00B7 Checking GitHub for updates...";
            this.Controls.Add(lblVersion);
        }

        private void SetVersionBadge(string text, Color color)
        {
            if (lblVersion == null || lblVersion.IsDisposed) return;
            if (this.InvokeRequired)
            {
                try { this.BeginInvoke((Action)delegate { SetVersionBadge(text, color); }); } catch { }
                return;
            }
            lblVersion.Text = text;
            lblVersion.ForeColor = color;
        }

        private void StartAutoUpdateCheck()
        {
            Thread t = new Thread(delegate()
            {
                try
                {
                    UpdateCheckResult info = AutoUpdater.CheckForUpdate();
                    if (!info.Success)
                    {
                        SetVersionBadge("v" + ThemeManager.AppVersion + " \u00B7 Offline", Color.FromArgb(116, 124, 148));
                        return;
                    }
                    if (!info.UpdateAvailable)
                    {
                        SetVersionBadge("v" + ThemeManager.AppVersion + " \u00B7 Up to date", Color.FromArgb(110, 188, 148));
                        return;
                    }

                    SetVersionBadge("v" + ThemeManager.AppVersion + " \u2192 " + info.LatestTag + " available! Auto-updating...", Color.FromArgb(255, 206, 92));
                    this.BeginInvoke((Action)delegate
                    {
                        btnApply.Enabled = false;
                        btnDefault.Enabled = false;
                        SetStatus("New version " + info.LatestTag + " found on GitHub! Downloading update...", false);
                    });

                    AutoUpdater.DownloadAndScheduleSwap(info, true, delegate(string prog)
                    {
                        try { this.BeginInvoke((Action)delegate { SetStatus(prog, false); }); } catch { }
                    });

                    this.BeginInvoke((Action)delegate
                    {
                        Application.Exit();
                    });
                }
                catch (Exception ex)
                {
                    SetVersionBadge("v" + ThemeManager.AppVersion + " \u00B7 Update skipped", Color.FromArgb(215, 148, 96));
                    try
                    {
                        this.BeginInvoke((Action)delegate
                        {
                            btnApply.Enabled = true;
                            btnDefault.Enabled = true;
                            SetStatus("Auto-update skipped: " + ex.Message, true);
                        });
                    }
                    catch { }
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        private LinkLabel CreateLink(string text, int x, int y)
        {
            LinkLabel ll = new LinkLabel();
            ll.Text = text;
            ll.Location = new Point(x, y);
            ll.AutoSize = true;
            ll.LinkColor = Color.FromArgb(116, 178, 255);
            ll.ActiveLinkColor = Color.White;
            ll.LinkBehavior = LinkBehavior.HoverUnderline;
            ll.Font = new Font("Segoe UI", 8.5f);
            return ll;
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

        private void RefreshNerdFontBadge()
        {
            bool hasFont = ThemeManager.IsNerdFontInstalled();
            if (hasFont)
            {
                lblFontStatus.Text = "\u2713 Nerd Font ready";
                lblFontStatus.ForeColor = Color.FromArgb(110, 224, 156);
                lblFontStatus.Location = new Point(290, 156);
                lblFontStatus.Size = new Size(170, 20);
                btnInstallFont.Visible = false;
            }
            else
            {
                lblFontStatus.Text = "\u26A0 Nerd Font missing";
                lblFontStatus.ForeColor = Color.FromArgb(255, 186, 86);
                lblFontStatus.Location = new Point(220, 156);
                lblFontStatus.Size = new Size(138, 20);
                btnInstallFont.Visible = true;
            }
        }

        private void BtnInstallFont_Click(object sender, EventArgs e)
        {
            btnInstallFont.Enabled = false;
            btnInstallFont.Text = "Installing...";
            SetStatus("Downloading JetBrainsMono Nerd Font...", false);

            Thread worker = new Thread(delegate()
            {
                try
                {
                    ThemeManager.InstallJetBrainsMonoNerdFont(delegate(string msg)
                    {
                        this.BeginInvoke((Action)delegate { SetStatus(msg, false); });
                    });
                    this.BeginInvoke((Action)delegate
                    {
                        RefreshNerdFontBadge();
                        SetStatus("JetBrainsMono Nerd Font installed! Restart Windows Terminal to use it.", false);
                    });
                }
                catch (Exception ex)
                {
                    this.BeginInvoke((Action)delegate
                    {
                        btnInstallFont.Enabled = true;
                        btnInstallFont.Text = "Install Nerd Font";
                        SetStatus("Font install failed: " + ex.Message, true);
                    });
                }
            });
            worker.IsBackground = true;
            worker.Start();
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
                    g.FillRectangle(darkBg, rect);
                for (int i = 0; i < 3; i++)
                {
                    float yOff = 18f + i * 16f + (float)Math.Sin(animTime * 0.9f + i) * 6f;
                    Color ac = (i == 1) ? Color.FromArgb(75, 110, 45, 220) : Color.FromArgb(80, 15, 225, 145);
                    using (Pen ap = new Pen(ac, 18f))
                        g.DrawBezier(ap, new PointF(-10, yOff), new PointF(140, yOff - 16), new PointF(290, yOff + 16), new PointF(450, yOff));
                }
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
                                g.DrawString(MatrixGlyphs[idx], mf, mb, x, gy);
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
                        g.DrawBezier(p, new PointF(-10, yOff),
                            new PointF(140, yOff - 24f * (float)Math.Sin(animTime * 0.8f + i)),
                            new PointF(280, yOff + 24f * (float)Math.Cos(animTime * 0.7f + i)),
                            new PointF(450, yOff));
                }
            }
            else if (theme.Id == "winter-campfire")
            {
                using (LinearGradientBrush night = new LinearGradientBrush(rect, Color.FromArgb(12, 14, 34), Color.FromArgb(20, 14, 16), 90f))
                    g.FillRectangle(night, rect);
                // Twinkling night stars
                using (SolidBrush starB = new SolidBrush(Color.FromArgb(190, 230, 238, 255)))
                {
                    for (int i = 0; i < 18; i++)
                        g.FillEllipse(starB, (i * 61 + 19) % rect.Width, (i * 23 + 7) % 52, 2, 2);
                }
                float cx = rect.Width * 0.5f, cy = rect.Height * 0.64f;
                float flick = 0.88f + 0.12f * (float)Math.Sin(animTime * 4.5f);
                // Warm radial hearth glow
                using (SolidBrush glow1 = new SolidBrush(Color.FromArgb((int)(68 * flick), 255, 112, 26)))
                    g.FillEllipse(glow1, cx - 92, cy - 58, 184, 112);
                // Cozy stone fire ring
                using (SolidBrush stoneB = new SolidBrush(Color.FromArgb(185, 82, 56, 44)))
                {
                    for (int s = 0; s < 7; s++)
                    {
                        double a = -0.15 + (s / 6.0) * (Math.PI + 0.30);
                        g.FillEllipse(stoneB, cx + (float)Math.Cos(a) * 32 - 5, cy + 14 + (float)Math.Sin(a) * 8 - 3, 10, 6);
                    }
                }
                using (Pen logPen = new Pen(Color.FromArgb(125, 62, 28), 5f))
                {
                    g.DrawLine(logPen, cx - 26, cy + 16, cx + 26, cy + 8);
                    g.DrawLine(logPen, cx - 26, cy + 8, cx + 26, cy + 16);
                }
                using (SolidBrush glow2 = new SolidBrush(Color.FromArgb((int)(160 * flick), 255, 138, 32)))
                    g.FillEllipse(glow2, cx - 24, cy - 30, 48, 52);
                using (SolidBrush core = new SolidBrush(Color.FromArgb(235, 255, 232, 135)))
                    g.FillEllipse(core, cx - 11, cy - 17, 22, 28);
                // Rising warm embers & forest fireflies
                using (SolidBrush sparkB = new SolidBrush(Color.FromArgb(220, 255, 195, 72)))
                {
                    for (int i = 0; i < 16; i++)
                    {
                        float sx = cx + ((i - 8) * 14f) + (float)Math.Sin(animTime * 1.4f + i) * 12f;
                        float sy = rect.Height - ((i * 21 + animTime * (12f + (i % 3) * 5f)) % rect.Height);
                        g.FillEllipse(sparkB, sx, sy, 2.5f, 2.5f);
                    }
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
                float[] bxs = new float[] { 95f, 225f, 355f };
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
                        g.DrawBezier(gp, new PointF(-10, y), new PointF(140, y + 18 * (float)Math.Sin(animTime + i)),
                            new PointF(290, y - 18 * (float)Math.Cos(animTime + i)), new PointF(450, y));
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
                    float r1 = 10 + prog * 185f;
                    float r2 = r1 + 12 + prog * 28f;
                    using (Pen rp = new Pen(HueToColor(i * 14f + animTime * 80f, (int)(prog * 220)), 2.2f))
                        g.DrawLine(rp, cx + (float)Math.Cos(a) * r1, cy + (float)Math.Sin(a) * r1,
                            cx + (float)Math.Cos(a) * r2, cy + (float)Math.Sin(a) * r2);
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
                        g.FillEllipse(pb, px, py, 8, 5);
                }
            }
            else if (theme.Id == "purple-ocean")
            {
                using (LinearGradientBrush vsky = new LinearGradientBrush(rect, Color.FromArgb(16, 6, 44), Color.FromArgb(78, 24, 128), 90f))
                    g.FillRectangle(vsky, rect);
                using (SolidBrush mg = new SolidBrush(Color.FromArgb(70, 185, 110, 255)))
                    g.FillEllipse(mg, rect.Width / 2 - 36, 6, 72, 72);
                using (SolidBrush md = new SolidBrush(Color.FromArgb(235, 242, 224, 255)))
                    g.FillEllipse(md, rect.Width / 2 - 16, 22, 32, 32);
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
                using (LinearGradientBrush sunB = new LinearGradientBrush(new Rectangle(180, 10, 80, 72), Color.FromArgb(255, 224, 56), Color.FromArgb(255, 34, 138), 90f))
                    g.FillEllipse(sunB, 180, 10, 80, 72);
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
                    PointF[] crack1 = new PointF[] { new PointF(10, 115), new PointF(95, 72), new PointF(175, 92), new PointF(265, 44), new PointF(360, 68), new PointF(440, 26) };
                    PointF[] crack2 = new PointF[] { new PointF(65, 14), new PointF(140, 48), new PointF(220, 32), new PointF(315, 86), new PointF(425, 112) };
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
                using (Pen diskPen = new Pen(Color.FromArgb(190, 255, 142, 42), 7f))
                    g.DrawEllipse(diskPen, cx - 88, cy - 15, 176, 30);
                using (Pen ringPen = new Pen(Color.FromArgb(225, 255, 198, 95), 3f))
                    g.DrawEllipse(ringPen, cx - 26, cy - 26, 52, 52);
                using (SolidBrush bh = new SolidBrush(Color.Black))
                    g.FillEllipse(bh, cx - 22, cy - 22, 44, 44);
                using (Pen frontArc = new Pen(Color.FromArgb(230, 255, 214, 128), 3f))
                    g.DrawArc(frontArc, cx - 88, cy - 15, 176, 30, 5, 170);
            }

            // Bottom scrim for legible title, author credit & description
            using (LinearGradientBrush scrim = new LinearGradientBrush(
                new Rectangle(0, 52, rect.Width, rect.Height - 52),
                Color.FromArgb(15, 10, 14, 22),
                Color.FromArgb(230, 12, 14, 22),
                90f))
            {
                g.FillRectangle(scrim, 0, 52, rect.Width, rect.Height - 52);
            }

            // Theme Name + Author credit ("by: toastyy") inside the app preview card only
            using (Font titleFont = new Font("Segoe UI Semibold", 13.5f))
            using (SolidBrush titleBrush = new SolidBrush(Color.White))
            {
                g.DrawString(theme.DisplayName, titleFont, titleBrush, 14, 66);
                SizeF titleSize = g.MeasureString(theme.DisplayName, titleFont);
                string credit = "by: " + (string.IsNullOrEmpty(theme.Author) ? "toastyy" : theme.Author);
                using (Font creditFont = new Font("Segoe UI", 8.8f, FontStyle.Italic))
                using (SolidBrush creditBrush = new SolidBrush(Color.FromArgb(195, 188, 204, 232)))
                {
                    g.DrawString(credit, creditFont, creditBrush, 14 + titleSize.Width + 4, 72);
                }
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
                g.DrawString(theme.Description, descFont, descBrush, new RectangleF(14, 96, rect.Width - 28, 28));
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
                string msg = ThemeManager.ApplyTheme(theme, chkWt.Checked, chkPrompt.Checked, chkStylizedBar.Checked);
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
                string msg = ThemeManager.ResetToDefault(chkWt.Checked, chkPrompt.Checked, true);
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

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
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

        private static readonly string[] MatrixGlyphs = new string[] {
            "\uFF71", "\uFF72", "\uFF73", "\uFF75", "\uFF76", "\uFF77", "\uFF7A", "\uFF7B",
            "\uFF7C", "\uFF7D", "\uFF80", "\uFF82", "\uFF84", "0", "1", "3", "7", "9", ":", "+", "=", "Z", "N", "R"
        };

        public MainForm() : this(false) { }

        public MainForm(bool skipAutoUpdate)
        {
            this.skipAutoUpdate = skipAutoUpdate;
            this.AutoScaleMode = AutoScaleMode.None;
            this.Text = "trippy-terminal :: v" + ThemeManager.AppVersion;
            this.ClientSize = UiTheme.Sz(560, 574);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = UiTheme.Bg;
            this.ForeColor = UiTheme.TextPrimary;
            this.Font = UiTheme.Mono(8.8f);
            this.Icon = UiTheme.CreateAppIcon();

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
                    SetVersionBadge("v" + ThemeManager.AppVersion + " :: updated", UiTheme.LofiMint);
                }
                else if (!ThemeManager.GetPreferences().AutoUpdateOnLaunch)
                {
                    SetVersionBadge("v" + ThemeManager.AppVersion + " :: auto_update=off", UiTheme.TextDim);
                }
                else
                {
                    StartAutoUpdateCheck();
                }
            };
        }

        public static Icon CreateAppIcon()
        {
            return UiTheme.CreateAppIcon();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UiTheme.EnableDarkTitleBar(this.Handle);
        }

        private void BuildUi()
        {
            // Lofi Terminal Header
            Panel hdr = UiTheme.CreateLofiHeader(560, ">_ trippy-terminal", "// lofi shader, prompt & status bar studio");
            this.Controls.Add(hdr);

            // Live Animated Theme Preview Card
            previewPanel = new PreviewPanel();
            previewPanel.Location = UiTheme.Pt(20, 72);
            previewPanel.Size = UiTheme.Sz(520, 134);
            previewPanel.Paint += PreviewPanel_Paint;
            this.Controls.Add(previewPanel);

            // Section label + Nerd Font status
            Label lblSelect = UiTheme.CreateCommentLabel("// 01. select_theme", 20, 218, 220);
            this.Controls.Add(lblSelect);

            lblFontStatus = new Label();
            lblFontStatus.Location = UiTheme.Pt(240, 218);
            lblFontStatus.Size = UiTheme.Sz(170, 20);
            lblFontStatus.TextAlign = ContentAlignment.MiddleRight;
            lblFontStatus.Font = UiTheme.Mono(8.0f);
            this.Controls.Add(lblFontStatus);

            btnInstallFont = UiTheme.CreateButton("install_font", 418, 215, 122, 24, UiTheme.LofiPeach, Color.FromArgb(20, 16, 26), false);
            btnInstallFont.Font = UiTheme.Mono(7.8f, FontStyle.Bold);
            btnInstallFont.Visible = false;
            btnInstallFont.Click += BtnInstallFont_Click;
            this.Controls.Add(btnInstallFont);

            // Owner-drawn Lofi Theme Dropdown
            themeCombo = new ComboBox();
            themeCombo.Location = UiTheme.Pt(20, 242);
            themeCombo.Size = UiTheme.Sz(520, 34);
            themeCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            themeCombo.DrawMode = DrawMode.OwnerDrawFixed;
            themeCombo.ItemHeight = UiTheme.S(28);
            themeCombo.MaxDropDownItems = 12;
            themeCombo.BackColor = UiTheme.Surface;
            themeCombo.ForeColor = UiTheme.TextPrimary;
            themeCombo.FlatStyle = FlatStyle.Flat;
            themeCombo.Font = UiTheme.Mono(9.2f);
            themeCombo.DrawItem += ThemeCombo_DrawItem;
            themeCombo.SelectedIndexChanged += delegate
            {
                UpdateAccentForSelection();
                if (previewPanel != null) previewPanel.Invalidate();
            };
            this.Controls.Add(themeCombo);

            // Targets & AI CLI Card
            Panel optsCard = UiTheme.CreateCard(20, 286, 520, 74);
            this.Controls.Add(optsCard);

            chkWt = UiTheme.CreateCheck("wt_shader (Windows Terminal)", 12, 10, 250, 24, true, UiTheme.Surface, UiTheme.TextPrimary);
            chkPrompt = UiTheme.CreateCheck("ps_prompt (PowerShell)", 272, 10, 236, 24, true, UiTheme.Surface, UiTheme.TextPrimary);
            optsCard.Controls.Add(chkWt);
            optsCard.Controls.Add(chkPrompt);

            chkStylizedBar = UiTheme.CreateCheck("stylized_status_bar (Nerd Font)", 12, 40, 316, 24, ThemeManager.GetStylizedStatusBarEnabled(), UiTheme.Surface, UiTheme.LofiSky);
            chkStylizedBar.CheckedChanged += delegate
            {
                ThemeManager.SetStylizedStatusBarEnabled(chkStylizedBar.Checked);
            };
            optsCard.Controls.Add(chkStylizedBar);

            Button btnAiCli = UiTheme.CreateButton("[ ai_cli_setup ]", 342, 38, 164, 26, UiTheme.SurfaceAlt, UiTheme.LofiMint, true);
            btnAiCli.Font = UiTheme.Mono(8.0f, FontStyle.Bold);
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
            optsCard.Controls.Add(btnAiCli);

            // Customize & Preferences Button (passes selected theme for per-theme saved settings!)
            btnCustomize = UiTheme.CreateButton(":: customize_&_per_theme_settings ::", 20, 370, 520, 32, UiTheme.Surface, UiTheme.LofiLilac, true);
            btnCustomize.Font = UiTheme.Mono(8.5f, FontStyle.Bold);
            btnCustomize.Click += delegate
            {
                ThemeInfo sel = themeCombo.SelectedItem as ThemeInfo;
                string selId = (sel != null) ? sel.Id : ThemeManager.GetActiveThemeId();
                using (CustomizeDialog dlg = new CustomizeDialog(selId))
                {
                    dlg.ShowDialog(this);
                }
                UserPreferences p = ThemeManager.GetPreferences();
                if (!p.AutoUpdateOnLaunch)
                {
                    SetVersionBadge("v" + ThemeManager.AppVersion + " :: auto_update=off", UiTheme.TextDim);
                }
            };
            this.Controls.Add(btnCustomize);

            // Theme Studio & Community Browser Row
            Button btnStudio = UiTheme.CreateButton("[ theme_studio_&_remix ]", 20, 408, 254, 30, UiTheme.SurfaceAlt, UiTheme.LofiPeach, true);
            btnStudio.Font = UiTheme.Mono(8.2f, FontStyle.Bold);
            btnStudio.Click += delegate
            {
                ThemeInfo sel = themeCombo.SelectedItem as ThemeInfo;
                string selId = (sel != null) ? sel.Id : ThemeManager.GetActiveThemeId();
                using (ThemeStudioDialog dlg = new ThemeStudioDialog(selId))
                {
                    dlg.ShowDialog(this);
                    if (!string.IsNullOrEmpty(dlg.SavedNewThemeId))
                    {
                        LoadThemes(true);
                        SelectThemeById(dlg.SavedNewThemeId);
                        SetStatus("[ok] saved & applied remix '" + dlg.SavedNewThemeId + "'!", false);
                    }
                }
            };
            this.Controls.Add(btnStudio);

            Button btnCommunity = UiTheme.CreateButton("[ community_themes ]", 286, 408, 254, 30, UiTheme.SurfaceAlt, UiTheme.LofiMint, true);
            btnCommunity.Font = UiTheme.Mono(8.2f, FontStyle.Bold);
            btnCommunity.Click += delegate
            {
                using (CommunityBrowserDialog dlg = new CommunityBrowserDialog())
                {
                    dlg.ShowDialog(this);
                    LoadThemes(true);
                    if (!string.IsNullOrEmpty(dlg.InstalledThemeId))
                    {
                        SelectThemeById(dlg.InstalledThemeId);
                        SetStatus("[ok] installed & applied community theme '" + dlg.InstalledThemeId + "'!", false);
                    }
                }
            };
            this.Controls.Add(btnCommunity);

            // Primary Action Row
            btnApply = UiTheme.CreateButton("> apply_theme", 20, 448, 262, 42, UiTheme.LofiLilac, Color.FromArgb(18, 16, 28), false);
            btnApply.Font = UiTheme.Mono(9.6f, FontStyle.Bold);
            btnApply.Click += BtnApply_Click;
            this.Controls.Add(btnApply);

            btnDefault = UiTheme.CreateButton("reset_default", 294, 448, 246, 42, UiTheme.Surface, UiTheme.TextPrimary, true);
            btnDefault.FlatAppearance.MouseOverBackColor = Color.FromArgb(58, 32, 46);
            btnDefault.Font = UiTheme.Mono(9.2f, FontStyle.Bold);
            btnDefault.Click += BtnDefault_Click;
            this.Controls.Add(btnDefault);

            // Terminal Log Feedback
            lblStatus = new Label();
            lblStatus.UseMnemonic = false;
            lblStatus.Location = UiTheme.Pt(20, 498);
            lblStatus.Size = UiTheme.Sz(520, 24);
            lblStatus.ForeColor = UiTheme.TextMuted;
            lblStatus.Font = UiTheme.Mono(8.0f);
            lblStatus.Text = "[>>] ready. pick a theme & hit apply (wt hot-reloads live).";
            this.Controls.Add(lblStatus);

            // Footer Links
            lnkFolder = UiTheme.CreateLink("./shaders", 20, 526, UiTheme.LofiSky);
            lnkFolder.Click += delegate
            {
                try
                {
                    Directory.CreateDirectory(ThemeManager.ShadersDir);
                    Process.Start("explorer.exe", ThemeManager.ShadersDir);
                }
                catch (Exception ex) { SetStatus("[err] " + ex.Message, true); }
            };
            this.Controls.Add(lnkFolder);

            lnkSubmit = UiTheme.CreateLink("+ submit_theme (get_credited)", 128, 526, UiTheme.LofiMint);
            lnkSubmit.Click += delegate
            {
                try { Process.Start(new ProcessStartInfo(ThemeManager.SubmitThemeUrl) { UseShellExecute = true }); }
                catch (Exception ex) { SetStatus("[err] " + ex.Message, true); }
            };
            this.Controls.Add(lnkSubmit);

            lnkRefresh = UiTheme.CreateLink("[refresh]", 464, 526, UiTheme.LofiPeach);
            lnkRefresh.Click += delegate
            {
                LoadThemes(false);
                RefreshNerdFontBadge();
                SetStatus("[ok] refreshed (" + themes.Count + " themes loaded).", false);
            };
            this.Controls.Add(lnkRefresh);

            lblVersion = new Label();
            lblVersion.Location = UiTheme.Pt(20, 548);
            lblVersion.Size = UiTheme.Sz(520, 18);
            lblVersion.ForeColor = UiTheme.TextDim;
            lblVersion.Font = UiTheme.Mono(7.6f);
            lblVersion.Text = "v" + ThemeManager.AppVersion + " :: checking_github...";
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
                        SetVersionBadge("v" + ThemeManager.AppVersion + " :: offline", UiTheme.TextDim);
                        return;
                    }
                    if (!info.UpdateAvailable)
                    {
                        SetVersionBadge("v" + ThemeManager.AppVersion + " :: up_to_date", UiTheme.LofiMint);
                        return;
                    }

                    SetVersionBadge("v" + ThemeManager.AppVersion + " -> " + info.LatestTag + " :: updating...", UiTheme.LofiPeach);
                    this.BeginInvoke((Action)delegate
                    {
                        btnApply.Enabled = false;
                        btnDefault.Enabled = false;
                        SetStatus("[>>] downloading update " + info.LatestTag + " from github...", false);
                    });

                    AutoUpdater.DownloadAndScheduleSwap(info, true, delegate(string prog)
                    {
                        try { this.BeginInvoke((Action)delegate { SetStatus("[>>] " + prog, false); }); } catch { }
                    });

                    this.BeginInvoke((Action)delegate { Application.Exit(); });
                }
                catch (Exception ex)
                {
                    SetVersionBadge("v" + ThemeManager.AppVersion + " :: update_skipped", UiTheme.LofiPeach);
                    try
                    {
                        this.BeginInvoke((Action)delegate
                        {
                            btnApply.Enabled = true;
                            btnDefault.Enabled = true;
                            SetStatus("[!] auto-update skipped: " + ex.Message, true);
                        });
                    }
                    catch { }
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        private void RefreshNerdFontBadge()
        {
            bool hasFont = ThemeManager.IsNerdFontInstalled();
            if (hasFont)
            {
                lblFontStatus.Text = "[ok] nerd_font_ready";
                lblFontStatus.ForeColor = UiTheme.LofiMint;
                lblFontStatus.Location = UiTheme.Pt(330, 218);
                lblFontStatus.Size = UiTheme.Sz(210, 20);
                btnInstallFont.Visible = false;
            }
            else
            {
                lblFontStatus.Text = "[!] nerd_font_missing";
                lblFontStatus.ForeColor = UiTheme.LofiPeach;
                lblFontStatus.Location = UiTheme.Pt(236, 218);
                lblFontStatus.Size = UiTheme.Sz(176, 20);
                btnInstallFont.Visible = true;
            }
        }

        private void BtnInstallFont_Click(object sender, EventArgs e)
        {
            btnInstallFont.Enabled = false;
            btnInstallFont.Text = "installing...";
            SetStatus("[>>] downloading JetBrainsMono Nerd Font...", false);

            Thread worker = new Thread(delegate()
            {
                try
                {
                    ThemeManager.InstallJetBrainsMonoNerdFont(delegate(string msg)
                    {
                        this.BeginInvoke((Action)delegate { SetStatus("[>>] " + msg, false); });
                    });
                    this.BeginInvoke((Action)delegate
                    {
                        RefreshNerdFontBadge();
                        SetStatus("[ok] JetBrainsMono Nerd Font installed! Restart WT to apply.", false);
                    });
                }
                catch (Exception ex)
                {
                    this.BeginInvoke((Action)delegate
                    {
                        btnInstallFont.Enabled = true;
                        btnInstallFont.Text = "install_font";
                        SetStatus("[err] font install failed: " + ex.Message, true);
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
            foreach (ThemeInfo t in themes) themeCombo.Items.Add(t);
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

            if (themeCombo.Items.Count > 0) themeCombo.SelectedIndex = idx;
            UpdateAccentForSelection();
            if (previewPanel != null) previewPanel.Invalidate();
        }

        private void SelectThemeById(string themeId)
        {
            if (string.IsNullOrEmpty(themeId) || themes == null) return;
            for (int i = 0; i < themes.Count; i++)
            {
                if (themes[i].Id.Equals(themeId, StringComparison.OrdinalIgnoreCase))
                {
                    themeCombo.SelectedIndex = i;
                    UpdateAccentForSelection();
                    if (previewPanel != null) previewPanel.Invalidate();
                    return;
                }
            }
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
            btnApply.ForeColor = (luma > 160) ? Color.FromArgb(16, 14, 24) : Color.White;
        }

        private void ThemeCombo_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= themeCombo.Items.Count) return;
            ThemeInfo item = themeCombo.Items[e.Index] as ThemeInfo;
            if (item == null) return;

            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Color bg = selected ? UiTheme.SurfaceHover : UiTheme.Surface;
            using (SolidBrush bgBrush = new SolidBrush(bg))
                e.Graphics.FillRectangle(bgBrush, e.Bounds);

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            int dotSz = UiTheme.S(10);
            int dotY = e.Bounds.Y + (e.Bounds.Height - dotSz) / 2;
            using (SolidBrush dotBrush = new SolidBrush(item.AccentColor))
                e.Graphics.FillEllipse(dotBrush, e.Bounds.X + UiTheme.S(10), dotY, dotSz, dotSz);

            string label = item.DisplayName;
            if (item.Id.Equals(activeThemeId, StringComparison.OrdinalIgnoreCase))
            {
                label += "   [active]";
            }

            using (SolidBrush textBrush = new SolidBrush(UiTheme.TextPrimary))
            using (StringFormat sf = new StringFormat())
            {
                sf.LineAlignment = StringAlignment.Center;
                Rectangle textRect = new Rectangle(e.Bounds.X + UiTheme.S(28), e.Bounds.Y, e.Bounds.Width - UiTheme.S(32), e.Bounds.Height);
                e.Graphics.DrawString(label, e.Font, textBrush, textRect, sf);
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
            float w = rect.Width;
            float h = rect.Height;

            ThemeInfo theme = themeCombo.SelectedItem as ThemeInfo;
            if (theme == null) return;

            using (LinearGradientBrush bgBrush = new LinearGradientBrush(rect, theme.PreviewColor1, theme.PreviewColor2, 35f))
                g.FillRectangle(bgBrush, rect);

            if (theme.Id == "matrix-aurora")
            {
                using (SolidBrush darkBg = new SolidBrush(Color.FromArgb(4, 12, 10))) g.FillRectangle(darkBg, rect);
                for (int i = 0; i < 3; i++)
                {
                    float yOff = h * (0.16f + i * 0.14f) + (float)Math.Sin(animTime * 0.9f + i) * UiTheme.S(6);
                    Color ac = (i == 1) ? Color.FromArgb(75, 110, 45, 220) : Color.FromArgb(80, 15, 225, 145);
                    using (Pen ap = new Pen(ac, UiTheme.S(18)))
                        g.DrawBezier(ap, new PointF(-10, yOff), new PointF(w * 0.33f, yOff - UiTheme.S(16)), new PointF(w * 0.66f, yOff + UiTheme.S(16)), new PointF(w + 10, yOff));
                }
                using (Font mf = UiTheme.Mono(8.5f, FontStyle.Bold))
                {
                    int cols = 26;
                    float stepX = w / cols;
                    for (int col = 0; col < cols; col++)
                    {
                        float x = col * stepX + 4;
                        float speed = 1.6f + (col % 5) * 0.55f;
                        float headY = ((animTime * speed * UiTheme.S(14) + col * UiTheme.S(37)) % (h + UiTheme.S(60))) - UiTheme.S(20);
                        for (int k = 0; k < 5; k++)
                        {
                            float gy = headY - k * UiTheme.S(13);
                            if (gy < -UiTheme.S(12) || gy > h) continue;
                            int idx = (col * 7 + k * 3 + (int)(animTime * 3)) % MatrixGlyphs.Length;
                            Color c = (k == 0) ? Color.FromArgb(245, 215, 255, 230) : Color.FromArgb(Math.Max(30, 210 - k * 42), 20, 240, 110);
                            using (SolidBrush mb = new SolidBrush(c)) g.DrawString(MatrixGlyphs[idx], mf, mb, x, gy);
                        }
                    }
                }
            }
            else if (theme.Id == "trippy-aurora")
            {
                for (int i = 0; i < 4; i++)
                {
                    float yOff = h * (0.18f + i * 0.16f) + (float)Math.Sin(animTime + i * 1.4f) * UiTheme.S(8);
                    Color ribbonCol = (i % 2 == 0) ? Color.FromArgb(95, 210, 48, 255) : Color.FromArgb(85, 0, 232, 240);
                    using (Pen p = new Pen(ribbonCol, UiTheme.S(14)))
                        g.DrawBezier(p, new PointF(-10, yOff),
                            new PointF(w * 0.33f, yOff - UiTheme.S(24) * (float)Math.Sin(animTime * 0.8f + i)),
                            new PointF(w * 0.66f, yOff + UiTheme.S(24) * (float)Math.Cos(animTime * 0.7f + i)),
                            new PointF(w + 10, yOff));
                }
            }
            else if (theme.Id == "winter-campfire")
            {
                using (LinearGradientBrush night = new LinearGradientBrush(rect, Color.FromArgb(12, 14, 34), Color.FromArgb(20, 14, 16), 90f))
                    g.FillRectangle(night, rect);
                using (SolidBrush starB = new SolidBrush(Color.FromArgb(190, 230, 238, 255)))
                {
                    for (int i = 0; i < 18; i++)
                        g.FillEllipse(starB, (i * 61 + 19) % w, (i * 23 + 7) % (h * 0.42f), UiTheme.S(2), UiTheme.S(2));
                }
                float cx = w * 0.5f, cy = h * 0.64f;
                float flick = 0.88f + 0.12f * (float)Math.Sin(animTime * 4.5f);
                using (SolidBrush glow1 = new SolidBrush(Color.FromArgb((int)(68 * flick), 255, 112, 26)))
                    g.FillEllipse(glow1, cx - UiTheme.S(92), cy - UiTheme.S(58), UiTheme.S(184), UiTheme.S(112));
                using (SolidBrush stoneB = new SolidBrush(Color.FromArgb(185, 82, 56, 44)))
                {
                    for (int s = 0; s < 7; s++)
                    {
                        double a = -0.15 + (s / 6.0) * (Math.PI + 0.30);
                        g.FillEllipse(stoneB, cx + (float)Math.Cos(a) * UiTheme.S(32) - UiTheme.S(5), cy + UiTheme.S(14) + (float)Math.Sin(a) * UiTheme.S(8) - UiTheme.S(3), UiTheme.S(10), UiTheme.S(6));
                    }
                }
                using (Pen logPen = new Pen(Color.FromArgb(125, 62, 28), UiTheme.S(5)))
                {
                    g.DrawLine(logPen, cx - UiTheme.S(26), cy + UiTheme.S(16), cx + UiTheme.S(26), cy + UiTheme.S(8));
                    g.DrawLine(logPen, cx - UiTheme.S(26), cy + UiTheme.S(8), cx + UiTheme.S(26), cy + UiTheme.S(16));
                }
                using (SolidBrush glow2 = new SolidBrush(Color.FromArgb((int)(160 * flick), 255, 138, 32)))
                    g.FillEllipse(glow2, cx - UiTheme.S(24), cy - UiTheme.S(30), UiTheme.S(48), UiTheme.S(52));
                using (SolidBrush core = new SolidBrush(Color.FromArgb(235, 255, 232, 135)))
                    g.FillEllipse(core, cx - UiTheme.S(11), cy - UiTheme.S(17), UiTheme.S(22), UiTheme.S(28));
                using (SolidBrush sparkB = new SolidBrush(Color.FromArgb(220, 255, 195, 72)))
                {
                    for (int i = 0; i < 16; i++)
                    {
                        float sx = cx + ((i - 8) * UiTheme.S(14)) + (float)Math.Sin(animTime * 1.4f + i) * UiTheme.S(12);
                        float sy = h - ((i * UiTheme.S(21) + animTime * (UiTheme.S(12) + (i % 3) * UiTheme.S(5))) % h);
                        g.FillEllipse(sparkB, sx, sy, UiTheme.S(3), UiTheme.S(3));
                    }
                }
            }
            else if (theme.Id == "pixel-snow")
            {
                using (LinearGradientBrush night = new LinearGradientBrush(rect, Color.FromArgb(4, 8, 24), Color.FromArgb(12, 24, 62), 90f))
                    g.FillRectangle(night, rect);
                for (int i = 0; i < 24; i++)
                {
                    float sx = (float)Math.Floor((((i * 47 + (float)Math.Sin(animTime * 0.7f + i) * 14f) % w + w) % w) / 4f) * 4f;
                    float sy = (float)Math.Floor(((i * 31 + animTime * (9f + (i % 3) * 7f)) % h) / 4f) * 4f;
                    int px = UiTheme.S(i % 3 == 0 ? 3 : 2);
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
                float[] bxs = new float[] { w * 0.22f, w * 0.50f, w * 0.78f };
                float[] bys = new float[] { h * 0.34f, h * 0.28f, h * 0.38f };
                for (int b = 0; b < 3; b++)
                {
                    float phase = (animTime * 0.45f + b * 0.35f) % 1f;
                    float rad = phase * UiTheme.S(38);
                    int alpha = (int)((1f - phase) * 235);
                    Color fc = HueToColor((b * 120 + animTime * 25f), Math.Max(20, alpha));
                    using (Pen fp = new Pen(fc, UiTheme.S(2)))
                    {
                        for (int s = 0; s < 14; s++)
                        {
                            double a = s * (Math.PI * 2.0 / 14.0);
                            g.DrawLine(fp,
                                bxs[b] + (float)Math.Cos(a) * rad * 0.55f, bys[b] + (float)Math.Sin(a) * rad * 0.55f + phase * phase * UiTheme.S(10),
                                bxs[b] + (float)Math.Cos(a) * rad, bys[b] + (float)Math.Sin(a) * rad + phase * phase * UiTheme.S(16));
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
                    float y = h * (0.12f + i * 0.14f) + (float)Math.Sin(animTime * 0.8f + i) * UiTheme.S(7);
                    using (Pen gp = new Pen(Color.FromArgb(115, 250, 200, 62), UiTheme.S(7)))
                        g.DrawBezier(gp, new PointF(-10, y), new PointF(w * 0.33f, y + UiTheme.S(18) * (float)Math.Sin(animTime + i)),
                            new PointF(w * 0.66f, y - UiTheme.S(18) * (float)Math.Cos(animTime + i)), new PointF(w + 10, y));
                }
                using (SolidBrush dust = new SolidBrush(Color.FromArgb(220, 255, 240, 165)))
                {
                    for (int i = 0; i < 16; i++)
                        g.FillEllipse(dust, (i * 67 + 13) % w, h - ((i * 23 + animTime * 11f) % h), UiTheme.S(3), UiTheme.S(3));
                }
            }
            else if (theme.Id == "rgb-hyperdrive")
            {
                using (SolidBrush dark = new SolidBrush(Color.FromArgb(10, 10, 20))) g.FillRectangle(dark, rect);
                float cx = w * 0.5f, cy = h * 0.45f;
                for (int i = 0; i < 28; i++)
                {
                    double a = i * (Math.PI * 2.0 / 28.0);
                    float prog = ((animTime * 0.8f + (i * 0.13f)) % 1f);
                    float r1 = UiTheme.S(10) + prog * (w * 0.44f);
                    float r2 = r1 + UiTheme.S(12) + prog * UiTheme.S(28);
                    using (Pen rp = new Pen(HueToColor(i * 14f + animTime * 80f, (int)(prog * 220)), UiTheme.S(2)))
                        g.DrawLine(rp, cx + (float)Math.Cos(a) * r1, cy + (float)Math.Sin(a) * r1, cx + (float)Math.Cos(a) * r2, cy + (float)Math.Sin(a) * r2);
                }
            }
            else if (theme.Id == "sakura-pink")
            {
                using (LinearGradientBrush pbg = new LinearGradientBrush(rect, Color.FromArgb(36, 8, 28), Color.FromArgb(95, 18, 66), 65f))
                    g.FillRectangle(pbg, rect);
                for (int i = 0; i < 18; i++)
                {
                    float px = ((w - ((i * 53 + animTime * 16f) % w)) + w) % w;
                    float py = (i * 29 + animTime * (10f + (i % 3) * 4f)) % h;
                    using (SolidBrush pb = new SolidBrush(Color.FromArgb(210, 255, 165 + (i % 4) * 18, 215)))
                        g.FillEllipse(pb, px, py, UiTheme.S(8), UiTheme.S(5));
                }
            }
            else if (theme.Id == "purple-ocean")
            {
                using (LinearGradientBrush vsky = new LinearGradientBrush(rect, Color.FromArgb(16, 6, 44), Color.FromArgb(78, 24, 128), 90f))
                    g.FillRectangle(vsky, rect);
                using (SolidBrush mg = new SolidBrush(Color.FromArgb(70, 185, 110, 255)))
                    g.FillEllipse(mg, w / 2 - UiTheme.S(36), UiTheme.S(6), UiTheme.S(72), UiTheme.S(72));
                using (SolidBrush md = new SolidBrush(Color.FromArgb(235, 242, 224, 255)))
                    g.FillEllipse(md, w / 2 - UiTheme.S(16), UiTheme.S(22), UiTheme.S(32), UiTheme.S(32));
                for (int wi = 0; wi < 4; wi++)
                {
                    List<PointF> pts = new List<PointF>();
                    float baseY = h * (0.46f + wi * 0.13f);
                    pts.Add(new PointF(0, h));
                    for (int x = 0; x <= (int)w + 14; x += 14)
                    {
                        float wy = baseY + (float)Math.Sin(x * 0.025 + animTime * (1.2f + wi * 0.4f) * (wi % 2 == 0 ? 1 : -1) + wi) * UiTheme.S(5 + wi * 2);
                        pts.Add(new PointF(x, wy));
                    }
                    pts.Add(new PointF(w, h));
                    Color wc = Color.FromArgb(210, 56 + wi * 22, 18 + wi * 12, 115 + wi * 28);
                    using (SolidBrush wb = new SolidBrush(wc)) g.FillPolygon(wb, pts.ToArray());
                    using (Pen foam = new Pen(Color.FromArgb(150, 225, 185, 255), 1.6f))
                    {
                        for (int k = 1; k < pts.Count - 2; k++) g.DrawLine(foam, pts[k], pts[k + 1]);
                    }
                }
            }
            else if (theme.Id == "cyber-synthwave")
            {
                using (LinearGradientBrush sbg = new LinearGradientBrush(rect, Color.FromArgb(14, 5, 36), Color.FromArgb(88, 12, 92), 90f))
                    g.FillRectangle(sbg, rect);
                int sunW = UiTheme.S(82), sunH = UiTheme.S(74);
                using (LinearGradientBrush sunB = new LinearGradientBrush(new Rectangle((int)(w / 2 - sunW / 2), UiTheme.S(10), sunW, sunH), Color.FromArgb(255, 224, 56), Color.FromArgb(255, 34, 138), 90f))
                    g.FillEllipse(sunB, w / 2 - sunW / 2, UiTheme.S(10), sunW, sunH);
                float horY = h * 0.52f;
                using (SolidBrush gnd = new SolidBrush(Color.FromArgb(220, 18, 6, 36)))
                    g.FillRectangle(gnd, 0, horY, w, h - horY);
                using (Pen gp = new Pen(Color.FromArgb(175, 255, 45, 175), 1.3f))
                {
                    g.DrawLine(gp, 0, horY, w, horY);
                    for (int i = -6; i <= 6; i++)
                        g.DrawLine(gp, w * 0.5f + i * UiTheme.S(26), horY, w * 0.5f + i * UiTheme.S(84), h);
                    for (int r = 0; r < 5; r++)
                    {
                        float t = ((r / 5f + animTime * 0.12f) % 1f);
                        float gy = horY + t * t * (h - horY);
                        g.DrawLine(gp, 0, gy, w, gy);
                    }
                }
            }
            else if (theme.Id == "volcanic-lava")
            {
                using (SolidBrush obs = new SolidBrush(Color.FromArgb(20, 11, 10))) g.FillRectangle(obs, rect);
                float pulse = 0.78f + 0.22f * (float)Math.Sin(animTime * 2.2f);
                using (Pen lp1 = new Pen(Color.FromArgb((int)(210 * pulse), 255, 78, 18), UiTheme.S(5)))
                using (Pen lp2 = new Pen(Color.FromArgb((int)(230 * pulse), 255, 215, 80), UiTheme.S(2)))
                {
                    PointF[] c1 = new PointF[] { new PointF(0, h * 0.88f), new PointF(w * 0.22f, h * 0.55f), new PointF(w * 0.42f, h * 0.72f), new PointF(w * 0.62f, h * 0.34f), new PointF(w * 0.84f, h * 0.54f), new PointF(w, h * 0.20f) };
                    PointF[] c2 = new PointF[] { new PointF(w * 0.15f, h * 0.12f), new PointF(w * 0.34f, h * 0.38f), new PointF(w * 0.52f, h * 0.25f), new PointF(w * 0.74f, h * 0.68f), new PointF(w * 0.96f, h * 0.88f) };
                    g.DrawLines(lp1, c1); g.DrawLines(lp2, c1);
                    g.DrawLines(lp1, c2); g.DrawLines(lp2, c2);
                }
            }
            else if (theme.Id == "cosmic-blackhole")
            {
                using (SolidBrush sp = new SolidBrush(Color.FromArgb(6, 7, 18))) g.FillRectangle(sp, rect);
                float cx = w * 0.5f, cy = h * 0.42f;
                using (SolidBrush st = new SolidBrush(Color.FromArgb(180, 200, 220, 255)))
                {
                    for (int i = 0; i < 24; i++)
                        g.FillEllipse(st, (i * 73 + 11) % w, (i * 41 + 7) % h, UiTheme.S(2), UiTheme.S(2));
                }
                using (Pen diskPen = new Pen(Color.FromArgb(190, 255, 142, 42), UiTheme.S(7)))
                    g.DrawEllipse(diskPen, cx - UiTheme.S(92), cy - UiTheme.S(15), UiTheme.S(184), UiTheme.S(30));
                using (Pen ringPen = new Pen(Color.FromArgb(225, 255, 198, 95), UiTheme.S(3)))
                    g.DrawEllipse(ringPen, cx - UiTheme.S(26), cy - UiTheme.S(26), UiTheme.S(52), UiTheme.S(52));
                using (SolidBrush bh = new SolidBrush(Color.Black))
                    g.FillEllipse(bh, cx - UiTheme.S(22), cy - UiTheme.S(22), UiTheme.S(44), UiTheme.S(44));
                using (Pen frontArc = new Pen(Color.FromArgb(230, 255, 214, 128), UiTheme.S(3)))
                    g.DrawArc(frontArc, cx - UiTheme.S(92), cy - UiTheme.S(15), UiTheme.S(184), UiTheme.S(30), 5, 170);
            }

            // Bottom dark lofi scrim for crisp monospace title, credit & description
            int scrimTop = (int)(h * 0.44f);
            using (LinearGradientBrush scrim = new LinearGradientBrush(
                new Rectangle(0, scrimTop, (int)w, (int)h - scrimTop + 1),
                Color.FromArgb(15, 14, 12, 24),
                Color.FromArgb(238, 16, 14, 26),
                90f))
            {
                g.FillRectangle(scrim, 0, scrimTop, w, h - scrimTop + 1);
            }

            // Theme Name + "by: toastyy" credit (strictly inside app preview card)
            using (Font titleFont = UiTheme.Mono(11.5f, FontStyle.Bold))
            using (SolidBrush titleBrush = new SolidBrush(Color.White))
            {
                g.DrawString(theme.DisplayName, titleFont, titleBrush, UiTheme.S(14), (int)(h * 0.50f));
                SizeF titleSize = g.MeasureString(theme.DisplayName, titleFont);
                string credit = "by: " + (string.IsNullOrEmpty(theme.Author) ? "toastyy" : theme.Author);
                using (Font creditFont = UiTheme.Mono(8.2f, FontStyle.Italic))
                using (SolidBrush creditBrush = new SolidBrush(UiTheme.LofiPeach))
                {
                    g.DrawString(credit, creditFont, creditBrush, UiTheme.S(14) + titleSize.Width + UiTheme.S(6), (int)(h * 0.54f));
                }
            }

            if (theme.Id.Equals(activeThemeId, StringComparison.OrdinalIgnoreCase))
            {
                int bw = UiTheme.S(78), bh = UiTheme.S(22);
                Rectangle badge = new Rectangle((int)w - bw - UiTheme.S(12), UiTheme.S(10), bw, bh);
                using (SolidBrush badgeBg = new SolidBrush(Color.FromArgb(225, 24, 162, 102)))
                using (Font badgeFont = UiTheme.Mono(7.5f, FontStyle.Bold))
                using (SolidBrush badgeText = new SolidBrush(Color.White))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    g.FillRectangle(badgeBg, badge);
                    g.DrawString("[ACTIVE]", badgeFont, badgeText, badge, sf);
                }
            }

            using (Font descFont = UiTheme.Mono(7.8f))
            using (SolidBrush descBrush = new SolidBrush(Color.FromArgb(220, 224, 240)))
            {
                g.DrawString(theme.Description, descFont, descBrush, new RectangleF(UiTheme.S(14), (int)(h * 0.72f), w - UiTheme.S(28), h * 0.26f));
            }

            using (Pen borderPen = new Pen(UiTheme.Border, 1f))
                g.DrawRectangle(borderPen, rect);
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
                SetStatus("[ok] " + msg, false);
            }
            catch (Exception ex)
            {
                SetStatus("[err] " + ex.Message, true);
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
                SetStatus("[ok] " + msg, false);
            }
            catch (Exception ex)
            {
                SetStatus("[err] " + ex.Message, true);
            }
        }

        private void SetStatus(string text, bool isError)
        {
            lblStatus.Text = text;
            lblStatus.ForeColor = isError ? UiTheme.LofiRose : UiTheme.LofiMint;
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

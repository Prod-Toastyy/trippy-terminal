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
        private TrackBar trkMainOpacity;
        private Label lblMainOpacityVal;
        private Button btnSolidOpacity;
        private CheckBox chkMainAcrylic;
        private bool syncingOpacityUi;
        private System.Windows.Forms.Timer opacityApplyTimer;
        private Button btnCustomize;
        private Button btnStudio;
        private Button btnAiCli;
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
            this.ClientSize = UiTheme.Sz(560, 630);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = UiTheme.Bg;
            this.ForeColor = UiTheme.TextPrimary;
            this.Font = UiTheme.Mono(8.8f);
            this.Icon = UiTheme.CreateAppIcon();

            BuildUi();
            SyncMainOpacityFromPrefs();
            LoadThemes(true);
            RefreshNerdFontBadge();

            opacityApplyTimer = new System.Windows.Forms.Timer();
            opacityApplyTimer.Interval = 110;
            opacityApplyTimer.Tick += delegate
            {
                opacityApplyTimer.Stop();
                ApplyMainOpacityLive();
            };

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

            // Live Animated Terminal Preview Window (shows accurate scene + Nerd Font code & emoji bar!)
            previewPanel = new PreviewPanel();
            previewPanel.Location = UiTheme.Pt(20, 70);
            previewPanel.Size = UiTheme.Sz(520, 192);
            previewPanel.Paint += PreviewPanel_Paint;
            this.Controls.Add(previewPanel);

            // Section label + Nerd Font status
            Label lblSelect = UiTheme.CreateCommentLabel("// 01. select_theme", 20, 272, 220);
            this.Controls.Add(lblSelect);

            lblFontStatus = new Label();
            lblFontStatus.Location = UiTheme.Pt(240, 272);
            lblFontStatus.Size = UiTheme.Sz(170, 20);
            lblFontStatus.TextAlign = ContentAlignment.MiddleRight;
            lblFontStatus.Font = UiTheme.Mono(8.0f);
            this.Controls.Add(lblFontStatus);

            btnInstallFont = UiTheme.CreateButton("install_font", 418, 269, 122, 24, UiTheme.LofiPeach, Color.FromArgb(20, 16, 26), false);
            btnInstallFont.Font = UiTheme.Mono(7.8f, FontStyle.Bold);
            btnInstallFont.Visible = false;
            btnInstallFont.Click += BtnInstallFont_Click;
            this.Controls.Add(btnInstallFont);

            // Owner-drawn Lofi Theme Dropdown
            themeCombo = new ComboBox();
            themeCombo.Location = UiTheme.Pt(20, 296);
            themeCombo.Size = UiTheme.Sz(520, 34);
            themeCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            themeCombo.DrawMode = DrawMode.OwnerDrawFixed;
            themeCombo.ItemHeight = UiTheme.S(28);
            themeCombo.MaxDropDownItems = 15;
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

            // Targets, Live Opacity & AI CLI Card
            Panel optsCard = UiTheme.CreateCard(20, 338, 520, 110);
            this.Controls.Add(optsCard);

            chkWt = UiTheme.CreateCheck("wt_shader (Windows Terminal)", 12, 10, 250, 24, true, UiTheme.Surface, UiTheme.TextPrimary);
            chkPrompt = UiTheme.CreateCheck("ps_prompt (PowerShell)", 272, 10, 236, 24, true, UiTheme.Surface, UiTheme.TextPrimary);
            optsCard.Controls.Add(chkWt);
            optsCard.Controls.Add(chkPrompt);

            chkStylizedBar = UiTheme.CreateCheck("stylized_status_bar (Nerd Font)", 12, 40, 316, 24, ThemeManager.GetStylizedStatusBarEnabled(), UiTheme.Surface, UiTheme.LofiSky);
            chkStylizedBar.Tag = "trippy_chk_sky";
            chkStylizedBar.CheckedChanged += delegate
            {
                ThemeManager.SetStylizedStatusBarEnabled(chkStylizedBar.Checked);
            };
            optsCard.Controls.Add(chkStylizedBar);

            btnAiCli = UiTheme.CreateButton("[ ai_cli_setup ]", 342, 38, 164, 26, UiTheme.SurfaceAlt, UiTheme.LofiMint, true);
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

            // Live Window Opacity (Transparency) Row
            Label lblOpTitle = new Label();
            lblOpTitle.UseMnemonic = false;
            lblOpTitle.Text = "window_opacity:";
            lblOpTitle.Location = UiTheme.Pt(12, 76);
            lblOpTitle.Size = UiTheme.Sz(110, 20);
            lblOpTitle.ForeColor = UiTheme.TextMuted;
            lblOpTitle.Font = UiTheme.Mono(7.8f);
            lblOpTitle.Tag = "trippy_lbl_muted";
            optsCard.Controls.Add(lblOpTitle);

            trkMainOpacity = new TrackBar();
            trkMainOpacity.AutoSize = false;
            trkMainOpacity.Location = UiTheme.Pt(122, 72);
            trkMainOpacity.Size = UiTheme.Sz(188, 26);
            trkMainOpacity.Minimum = 20;
            trkMainOpacity.Maximum = 100;
            trkMainOpacity.Value = 100;
            trkMainOpacity.TickStyle = TickStyle.None;
            trkMainOpacity.BackColor = UiTheme.Surface;
            trkMainOpacity.ValueChanged += delegate
            {
                if (lblMainOpacityVal != null) lblMainOpacityVal.Text = trkMainOpacity.Value + "%";
                if (!syncingOpacityUi && opacityApplyTimer != null)
                {
                    opacityApplyTimer.Stop();
                    opacityApplyTimer.Start();
                }
            };
            trkMainOpacity.MouseUp += delegate
            {
                if (!syncingOpacityUi)
                {
                    if (opacityApplyTimer != null) opacityApplyTimer.Stop();
                    ApplyMainOpacityLive();
                }
            };
            optsCard.Controls.Add(trkMainOpacity);
            lblOpTitle.BringToFront();

            lblMainOpacityVal = new Label();
            lblMainOpacityVal.UseMnemonic = false;
            lblMainOpacityVal.Location = UiTheme.Pt(312, 76);
            lblMainOpacityVal.Size = UiTheme.Sz(44, 20);
            lblMainOpacityVal.TextAlign = ContentAlignment.MiddleRight;
            lblMainOpacityVal.ForeColor = UiTheme.LofiPeach;
            lblMainOpacityVal.Font = UiTheme.Mono(8.1f, FontStyle.Bold);
            lblMainOpacityVal.Text = "100%";
            lblMainOpacityVal.Tag = "trippy_lbl_peach";
            optsCard.Controls.Add(lblMainOpacityVal);
            lblMainOpacityVal.BringToFront();

            btnSolidOpacity = UiTheme.CreateButton("solid", 362, 73, 52, 24, UiTheme.SurfaceAlt, UiTheme.LofiMint, true);
            btnSolidOpacity.Font = UiTheme.Mono(7.5f, FontStyle.Bold);
            btnSolidOpacity.Click += delegate
            {
                syncingOpacityUi = true;
                trkMainOpacity.Value = 100;
                lblMainOpacityVal.Text = "100%";
                chkMainAcrylic.Checked = false;
                syncingOpacityUi = false;
                ApplyMainOpacityLive();
            };
            optsCard.Controls.Add(btnSolidOpacity);

            chkMainAcrylic = UiTheme.CreateCheck("acrylic", 422, 73, 88, 24, false, UiTheme.Surface, UiTheme.LofiSky);
            chkMainAcrylic.Font = UiTheme.Mono(7.8f);
            chkMainAcrylic.Tag = "trippy_chk_sky";
            chkMainAcrylic.CheckedChanged += delegate
            {
                if (syncingOpacityUi) return;
                syncingOpacityUi = true;
                if (chkMainAcrylic.Checked && trkMainOpacity.Value == 100)
                {
                    trkMainOpacity.Value = 85;
                }
                else if (!chkMainAcrylic.Checked && trkMainOpacity.Value < 100)
                {
                    trkMainOpacity.Value = 100;
                }
                lblMainOpacityVal.Text = trkMainOpacity.Value + "%";
                syncingOpacityUi = false;
                ApplyMainOpacityLive();
            };
            optsCard.Controls.Add(chkMainAcrylic);

            // Customize + Theme Studio Row (Community Browser removed for now)
            btnCustomize = UiTheme.CreateButton(":: customize_per_theme ::", 20, 456, 254, 34, UiTheme.Surface, UiTheme.LofiLilac, true);
            btnCustomize.Font = UiTheme.Mono(8.3f, FontStyle.Bold);
            btnCustomize.Click += delegate
            {
                ThemeInfo sel = themeCombo.SelectedItem as ThemeInfo;
                string selId = (sel != null) ? sel.Id : ThemeManager.GetActiveThemeId();
                using (CustomizeDialog dlg = new CustomizeDialog(selId))
                {
                    dlg.ShowDialog(this);
                }
                SyncMainOpacityFromPrefs();
                UserPreferences p = ThemeManager.GetPreferences();
                if (!p.AutoUpdateOnLaunch)
                {
                    SetVersionBadge("v" + ThemeManager.AppVersion + " :: auto_update=off", UiTheme.TextDim);
                }
            };
            this.Controls.Add(btnCustomize);

            btnStudio = UiTheme.CreateButton("[ theme_studio_&_remix ]", 286, 456, 254, 34, UiTheme.SurfaceAlt, UiTheme.LofiPeach, true);
            btnStudio.Font = UiTheme.Mono(8.3f, FontStyle.Bold);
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
                SyncMainOpacityFromPrefs();
            };
            this.Controls.Add(btnStudio);

            // Primary Action Row
            btnApply = UiTheme.CreateButton("> apply_theme", 20, 500, 262, 42, UiTheme.LofiLilac, Color.FromArgb(18, 16, 28), false);
            btnApply.Font = UiTheme.Mono(9.6f, FontStyle.Bold);
            btnApply.Click += BtnApply_Click;
            this.Controls.Add(btnApply);

            btnDefault = UiTheme.CreateButton("reset_default", 294, 500, 246, 42, UiTheme.Surface, UiTheme.TextPrimary, true);
            btnDefault.FlatAppearance.MouseOverBackColor = Color.FromArgb(58, 32, 46);
            btnDefault.Font = UiTheme.Mono(9.2f, FontStyle.Bold);
            btnDefault.Click += BtnDefault_Click;
            this.Controls.Add(btnDefault);

            // Terminal Log Feedback
            lblStatus = new Label();
            lblStatus.UseMnemonic = false;
            lblStatus.Location = UiTheme.Pt(20, 550);
            lblStatus.Size = UiTheme.Sz(520, 24);
            lblStatus.ForeColor = UiTheme.TextMuted;
            lblStatus.Font = UiTheme.Mono(8.0f);
            lblStatus.Text = "[>>] ready. pick a theme & hit apply (wt hot-reloads live).";
            this.Controls.Add(lblStatus);

            // Footer Links
            lnkFolder = UiTheme.CreateLink("./shaders", 20, 578, UiTheme.LofiSky);
            lnkFolder.Tag = "trippy_link_sky";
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

            lnkSubmit = UiTheme.CreateLink("+ submit_theme (get_credited)", 128, 578, UiTheme.LofiMint);
            lnkSubmit.Tag = "trippy_link_mint";
            lnkSubmit.Click += delegate
            {
                try { Process.Start(new ProcessStartInfo(ThemeManager.SubmitThemeUrl) { UseShellExecute = true }); }
                catch (Exception ex) { SetStatus("[err] " + ex.Message, true); }
            };
            this.Controls.Add(lnkSubmit);

            lnkRefresh = UiTheme.CreateLink("[refresh]", 464, 578, UiTheme.LofiPeach);
            lnkRefresh.Tag = "trippy_link_peach";
            lnkRefresh.Click += delegate
            {
                LoadThemes(false);
                RefreshNerdFontBadge();
                SetStatus("[ok] refreshed (" + themes.Count + " themes loaded).", false);
            };
            this.Controls.Add(lnkRefresh);

            lblVersion = new Label();
            lblVersion.Location = UiTheme.Pt(20, 602);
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

        private void SyncMainOpacityFromPrefs()
        {
            if (trkMainOpacity == null || chkMainAcrylic == null) return;
            syncingOpacityUi = true;
            try
            {
                UserPreferences p = ThemeManager.GetPreferences();
                int op = Math.Max(trkMainOpacity.Minimum, Math.Min(trkMainOpacity.Maximum, p.WindowOpacity));
                trkMainOpacity.Value = op;
                if (lblMainOpacityVal != null) lblMainOpacityVal.Text = op + "%";
                chkMainAcrylic.Checked = p.UseAcrylic;
            }
            finally
            {
                syncingOpacityUi = false;
            }
        }

        private void ApplyMainOpacityLive()
        {
            if (trkMainOpacity == null || chkMainAcrylic == null) return;
            try
            {
                int op = trkMainOpacity.Value;
                bool acr = chkMainAcrylic.Checked;
                ThemeManager.SetWindowOpacityLive(op, acr);
                string desc = (op == 100 && !acr) ? "100% (solid)" : (op + "% (acrylic " + (acr ? "ON" : "OFF") + ")");
                SetStatus("[ok] window opacity set to " + desc + " live in Windows Terminal!", false);
            }
            catch (Exception ex)
            {
                SetStatus("[err] " + ex.Message, true);
            }
        }

        private void RefreshNerdFontBadge()
        {
            bool hasFont = ThemeManager.IsNerdFontInstalled();
            if (hasFont)
            {
                lblFontStatus.Text = "[ok] nerd_font_ready";
                lblFontStatus.ForeColor = UiTheme.LofiMint;
                lblFontStatus.Location = UiTheme.Pt(330, 272);
                lblFontStatus.Size = UiTheme.Sz(210, 20);
                btnInstallFont.Visible = false;
            }
            else
            {
                lblFontStatus.Text = "[!] nerd_font_missing";
                lblFontStatus.ForeColor = UiTheme.LofiPeach;
                lblFontStatus.Location = UiTheme.Pt(236, 272);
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

            // Dynamically re-theme the ENTIRE app window (and future child dialogs!) to match selected theme!
            UiTheme.ApplyThemePalette(t.PreviewColor1, t.PreviewColor2, t.PreviewColor3, t.AccentColor);
            UiTheme.RethemeControlTree(this);

            if (btnCustomize != null) btnCustomize.ForeColor = UiTheme.LofiLilac;
            if (btnStudio != null) btnStudio.ForeColor = UiTheme.LofiPeach;
            if (btnAiCli != null) btnAiCli.ForeColor = UiTheme.LofiMint;
            if (btnSolidOpacity != null) btnSolidOpacity.ForeColor = UiTheme.LofiMint;
            if (btnDefault != null) btnDefault.ForeColor = UiTheme.TextPrimary;
            if (lblVersion != null && lblVersion.ForeColor == UiTheme.TextDim) lblVersion.ForeColor = UiTheme.TextDim;

            btnApply.BackColor = t.AccentColor;
            int r = Math.Min(255, t.AccentColor.R + 22);
            int g = Math.Min(255, t.AccentColor.G + 22);
            int b = Math.Min(255, t.AccentColor.B + 22);
            btnApply.FlatAppearance.MouseOverBackColor = Color.FromArgb(r, g, b);
            double luma = t.AccentColor.R * 0.299 + t.AccentColor.G * 0.587 + t.AccentColor.B * 0.114;
            btnApply.ForeColor = (luma > 155) ? Color.FromArgb(14, 14, 22) : Color.White;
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

        private static void DrawCodeRun(Graphics g, Font f, string text, Color col, ref float x, float y)
        {
            TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            TextRenderer.DrawText(g, text, f, new Point((int)Math.Round(x) + 1, (int)Math.Round(y) + 1), Color.FromArgb(14, 12, 22), Color.Transparent, flags);
            TextRenderer.DrawText(g, text, f, new Point((int)Math.Round(x), (int)Math.Round(y)), col, Color.Transparent, flags);
            Size sz = TextRenderer.MeasureText(g, text, f, new Size(int.MaxValue, int.MaxValue), flags);
            x += sz.Width;
        }

        private static string GetPreviewEmojiForTheme(string id)
        {
            if (id == "matrix-aurora") return "\u26A1";
            if (id == "winter-campfire") return "\uD83D\uDD25";
            if (id == "pixel-snow") return "\u2744\uFE0F";
            if (id == "midnight-fireworks") return "\uD83C\uDF86";
            if (id == "liquid-gold") return "\uD83D\uDC51";
            if (id == "rgb-hyperdrive") return "\uD83C\uDF08";
            if (id == "sakura-pink") return "\uD83C\uDF38";
            if (id == "purple-ocean") return "\uD83C\uDF0A";
            if (id == "cyber-synthwave") return "\uD83D\uDD79\uFE0F";
            if (id == "volcanic-lava") return "\uD83C\uDF0B";
            if (id == "cosmic-blackhole") return "\uD83C\uDF0C";
            if (id == "rainy-lofi") return "\uD83C\uDF27\uFE0F";
            if (id == "biolum-abyss") return "\uD83E\uDEBC";
            if (id == "storm-clouds") return "\u26C8\uFE0F";
            return "\uD83E\uDDCA";
        }

        private void PreviewPanel_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            Rectangle rect = new Rectangle(0, 0, previewPanel.Width - 1, previewPanel.Height - 1);
            float w = rect.Width;
            float h = rect.Height;

            ThemeInfo theme = themeCombo.SelectedItem as ThemeInfo;
            if (theme == null) return;

            ThemeVisualSettings ts = ThemeManager.GetThemeSettings(theme.Id);
            float t = animTime * (ts.AnimationSpeed / 100.0f);

            using (LinearGradientBrush bgBrush = new LinearGradientBrush(rect, theme.PreviewColor1, theme.PreviewColor2, 35f))
                g.FillRectangle(bgBrush, rect);

            if (theme.Id == "matrix-aurora")
            {
                using (SolidBrush darkBg = new SolidBrush(Color.FromArgb(4, 11, 12))) g.FillRectangle(darkBg, rect);
                for (int i = 0; i < 3; i++)
                {
                    float yOff = h * (0.16f + i * 0.14f) + (float)Math.Sin(t * 0.65f + i) * UiTheme.S(6);
                    Color ac = (i == 1) ? Color.FromArgb(65, 95, 38, 195) : Color.FromArgb(72, 12, 195, 130);
                    using (Pen ap = new Pen(ac, UiTheme.S(20)))
                        g.DrawBezier(ap, new PointF(-10, yOff), new PointF(w * 0.33f, yOff - UiTheme.S(16)), new PointF(w * 0.66f, yOff + UiTheme.S(16)), new PointF(w + 10, yOff));
                }
                using (Font mf = UiTheme.Mono(8.2f, FontStyle.Bold))
                {
                    int cols = 20;
                    float stepX = w / cols;
                    for (int col = 0; col < cols; col++)
                    {
                        if ((col * 7) % 5 == 0) continue; // calm spaced columns!
                        float x = col * stepX + 6;
                        float speed = 1.0f + (col % 4) * 0.38f;
                        float headY = ((t * speed * UiTheme.S(12) + col * UiTheme.S(41)) % (h + UiTheme.S(80))) - UiTheme.S(20);
                        for (int k = 0; k < 5; k++)
                        {
                            float gy = headY - k * UiTheme.S(14);
                            if (gy < -UiTheme.S(12) || gy > h) continue;
                            int idx = (col * 7 + k * 3 + (int)(t * 1.4f)) % MatrixGlyphs.Length;
                            Color c = (k == 0) ? Color.FromArgb(205, 190, 250, 218) : Color.FromArgb(Math.Max(22, 155 - k * 32), 18, 210, 98);
                            using (SolidBrush mb = new SolidBrush(c)) g.DrawString(MatrixGlyphs[idx], mf, mb, x, gy);
                        }
                    }
                }
            }
            else if (theme.Id == "trippy-aurora")
            {
                using (SolidBrush dark = new SolidBrush(Color.FromArgb(14, 15, 28))) g.FillRectangle(dark, rect);
                for (int i = 0; i < 4; i++)
                {
                    float yOff = h * (0.20f + i * 0.18f) + (float)Math.Sin(t + i * 1.4f) * UiTheme.S(9);
                    Color ribbonCol = (i % 2 == 0) ? Color.FromArgb(85, 210, 48, 255) : Color.FromArgb(80, 0, 224, 240);
                    using (Pen p = new Pen(ribbonCol, UiTheme.S(18)))
                        g.DrawBezier(p, new PointF(-10, yOff),
                            new PointF(w * 0.33f, yOff - UiTheme.S(24) * (float)Math.Sin(t * 0.8f + i)),
                            new PointF(w * 0.66f, yOff + UiTheme.S(24) * (float)Math.Cos(t * 0.7f + i)),
                            new PointF(w + 10, yOff));
                }
            }
            else if (theme.Id == "winter-campfire")
            {
                // Cozy Fireplace Window: dark soot-brick firebox, glowing coal bed, charred logs, iron grate & volumetric flames
                using (SolidBrush fbg = new SolidBrush(Color.FromArgb(14, 10, 9))) g.FillRectangle(fbg, rect);
                float cx = w * 0.5f, hy = h * 0.88f;
                float flick = 0.88f + 0.08f * (float)Math.Sin(t * 4.5f) + 0.04f * (float)Math.Cos(t * 7.1f);
                int bw = UiTheme.S(36), bh = UiTheme.S(16);
                for (int row = 0; row * bh < h; row++)
                {
                    int offX = (row % 2) * (bw / 2);
                    for (int col = -1; col * bw < w + bw; col++)
                    {
                        float bx = col * bw + offX;
                        float by = row * bh;
                        float dist = (float)Math.Sqrt((bx - cx) * (bx - cx) * 0.6 + (by - (hy - UiTheme.S(26))) * (by - (hy - UiTheme.S(26))));
                        float gl = (float)Math.Exp(-dist / UiTheme.S(145)) * flick;
                        Color bc = Color.FromArgb(
                            Math.Min(255, (int)(22 + gl * 92)),
                            Math.Min(255, (int)(14 + gl * 34)),
                            Math.Min(255, (int)(12 + gl * 10)));
                        using (SolidBrush brB = new SolidBrush(bc)) g.FillRectangle(brB, bx + 1, by + 1, bw - 2, bh - 2);
                    }
                }
                // Warm hearth glow + coal bed
                using (SolidBrush hearthGlow = new SolidBrush(Color.FromArgb((int)(66 * flick), 255, 118, 28)))
                    g.FillEllipse(hearthGlow, cx - UiTheme.S(140), hy - UiTheme.S(90), UiTheme.S(280), UiTheme.S(130));
                using (SolidBrush coals = new SolidBrush(Color.FromArgb((int)(185 * flick), 245, 92, 18)))
                    g.FillEllipse(coals, cx - UiTheme.S(95), hy - UiTheme.S(12), UiTheme.S(190), UiTheme.S(26));
                // Charred firewood logs
                using (Pen logPen = new Pen(Color.FromArgb(46, 24, 14), UiTheme.S(7)))
                {
                    logPen.StartCap = LineCap.Round; logPen.EndCap = LineCap.Round;
                    g.DrawLine(logPen, cx - UiTheme.S(72), hy + UiTheme.S(2), cx + UiTheme.S(16), hy - UiTheme.S(10));
                    g.DrawLine(logPen, cx + UiTheme.S(72), hy + UiTheme.S(3), cx - UiTheme.S(16), hy - UiTheme.S(11));
                    g.DrawLine(logPen, cx - UiTheme.S(48), hy + UiTheme.S(7), cx + UiTheme.S(48), hy + UiTheme.S(5));
                }
                // 3 organic rising fireplace flame plumes
                float[] oxs = new float[] { -UiTheme.S(38), 0f, UiTheme.S(40) };
                float[] rxs = new float[] { UiTheme.S(24), UiTheme.S(34), UiTheme.S(26) };
                float[] rys = new float[] { UiTheme.S(46), UiTheme.S(66), UiTheme.S(50) };
                for (int f = 0; f < 3; f++)
                {
                    float fx = cx + oxs[f];
                    float sw = (float)Math.Sin(t * 3.8f + f * 1.9f) * UiTheme.S(7);
                    PointF[] outer = new PointF[] { new PointF(fx - rxs[f], hy), new PointF(fx - rxs[f] * 0.6f, hy - rys[f] * 0.55f), new PointF(fx + sw, hy - rys[f] * flick), new PointF(fx + rxs[f] * 0.6f, hy - rys[f] * 0.55f), new PointF(fx + rxs[f], hy) };
                    PointF[] mid   = new PointF[] { new PointF(fx - rxs[f] * 0.65f, hy), new PointF(fx + sw * 0.7f, hy - rys[f] * 0.72f * flick), new PointF(fx + rxs[f] * 0.65f, hy) };
                    PointF[] core  = new PointF[] { new PointF(fx - rxs[f] * 0.32f, hy), new PointF(fx + sw * 0.4f, hy - rys[f] * 0.42f * flick), new PointF(fx + rxs[f] * 0.32f, hy) };
                    using (SolidBrush b1 = new SolidBrush(Color.FromArgb(148, 224, 52, 12))) g.FillClosedCurve(b1, outer);
                    using (SolidBrush b2 = new SolidBrush(Color.FromArgb(182, 255, 146, 24))) g.FillPolygon(b2, mid);
                    using (SolidBrush b3 = new SolidBrush(Color.FromArgb(215, 255, 238, 165))) g.FillPolygon(b3, core);
                }
                // Rising glowing embers
                using (SolidBrush sparkB = new SolidBrush(Color.FromArgb(210, 255, 178, 56)))
                {
                    for (int i = 0; i < 16; i++)
                    {
                        float p = ((t * (0.18f + (i % 4) * 0.04f) + i * 0.17f) % 1f);
                        float sx = cx + ((i - 8) * UiTheme.S(16)) + (float)Math.Sin(t * 1.4f + i) * UiTheme.S(12);
                        float sy = hy - p * (h * 0.85f);
                        g.FillEllipse(sparkB, sx, sy, UiTheme.S(2), UiTheme.S(2));
                    }
                }
            }
            else if (theme.Id == "pixel-snow")
            {
                using (LinearGradientBrush night = new LinearGradientBrush(rect, Color.FromArgb(4, 8, 24), Color.FromArgb(14, 28, 68), 90f))
                    g.FillRectangle(night, rect);
                using (SolidBrush st = new SolidBrush(Color.FromArgb(170, 195, 225, 255)))
                {
                    for (int i = 0; i < 20; i++)
                        g.FillEllipse(st, (i * 71 + 17) % w, (i * 29 + 9) % (h * 0.55f), UiTheme.S(2), UiTheme.S(2));
                }
                for (int i = 0; i < 24; i++)
                {
                    float sx = (float)Math.Floor((((i * 47 + (float)Math.Sin(t * 0.7f + i) * 14f) % w + w) % w) / 4f) * 4f;
                    float sy = (float)Math.Floor(((i * 31 + t * (9f + (i % 3) * 7f)) % h) / 4f) * 4f;
                    int px = UiTheme.S(i % 3 == 0 ? 3 : 2);
                    using (SolidBrush pb = new SolidBrush(Color.FromArgb(210, 200, 228, 255)))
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
                // Midnight Harbor Fireworks: sky + city skyline + dual-ring/willow shells + harbor water reflection
                float wl = h * 0.74f;
                using (LinearGradientBrush night = new LinearGradientBrush(new Rectangle(0, 0, (int)w, (int)wl + 1), Color.FromArgb(6, 9, 24), Color.FromArgb(22, 16, 46), 90f))
                    g.FillRectangle(night, 0, 0, w, wl);
                using (LinearGradientBrush water = new LinearGradientBrush(new Rectangle(0, (int)wl, (int)w, (int)(h - wl) + 1), Color.FromArgb(16, 13, 38), Color.FromArgb(5, 7, 18), 90f))
                    g.FillRectangle(water, 0, wl, w, h - wl);
                float[] bxs = new float[] { w * 0.22f, w * 0.52f, w * 0.80f };
                float[] bys = new float[] { wl * 0.36f, wl * 0.28f, wl * 0.40f };
                for (int b = 0; b < 3; b++)
                {
                    float phase = (t * 0.38f + b * 0.34f) % 1f;
                    bool willow = (b == 1);
                    float rad = (1f - (float)Math.Exp(-phase * 4.0f)) * UiTheme.S(willow ? 46 : 36);
                    int alpha = (int)(Math.Pow(1f - phase, 1.5f) * 235);
                    Color fc = willow ? Color.FromArgb(Math.Max(15, alpha), 255, 204, 88) : HueToColor((b * 135 + t * 20f), Math.Max(15, alpha));
                    using (Pen fp = new Pen(fc, UiTheme.S(2)))
                    {
                        for (int s = 0; s < 16; s++)
                        {
                            double a = s * (Math.PI * 2.0 / 16.0);
                            float grav = phase * phase * UiTheme.S(willow ? 28 : 14);
                            g.DrawLine(fp,
                                bxs[b] + (float)Math.Cos(a) * rad * (willow ? 0.52f : 0.70f), bys[b] + (float)Math.Sin(a) * rad * (willow ? 0.52f : 0.70f) + grav * 0.6f,
                                bxs[b] + (float)Math.Cos(a) * rad, bys[b] + (float)Math.Sin(a) * rad + grav);
                        }
                    }
                    // Harbor water reflection
                    using (SolidBrush rf = new SolidBrush(Color.FromArgb(Math.Max(10, alpha / 3), fc.R, fc.G, fc.B)))
                        g.FillEllipse(rf, bxs[b] - rad * 0.7f, wl + UiTheme.S(4), rad * 1.4f, (h - wl) * 0.7f);
                }
                // City skyline silhouette
                using (SolidBrush city = new SolidBrush(Color.FromArgb(8, 10, 20)))
                {
                    int cw = UiTheme.S(14);
                    for (int i = 0; i * cw < w + cw; i++)
                    {
                        int ch = UiTheme.S(6 + ((i * 37) % 18));
                        g.FillRectangle(city, i * cw, wl - ch, cw - 1, ch);
                    }
                }
            }
            else if (theme.Id == "liquid-gold")
            {
                using (LinearGradientBrush gbg = new LinearGradientBrush(rect, Color.FromArgb(14, 10, 5), Color.FromArgb(54, 36, 9), 25f))
                    g.FillRectangle(gbg, rect);
                for (int i = 0; i < 6; i++)
                {
                    float y = h * (0.14f + i * 0.14f) + (float)Math.Sin(t * 0.8f + i) * UiTheme.S(8);
                    using (Pen gp = new Pen(Color.FromArgb(105, 248, 196, 56), UiTheme.S(8)))
                        g.DrawBezier(gp, new PointF(-10, y), new PointF(w * 0.33f, y + UiTheme.S(20) * (float)Math.Sin(t + i)),
                            new PointF(w * 0.66f, y - UiTheme.S(20) * (float)Math.Cos(t + i)), new PointF(w + 10, y));
                }
                using (SolidBrush dust = new SolidBrush(Color.FromArgb(210, 255, 240, 165)))
                {
                    for (int i = 0; i < 18; i++)
                        g.FillEllipse(dust, (i * 67 + 13) % w, h - ((i * 23 + t * 11f) % h), UiTheme.S(2), UiTheme.S(2));
                }
            }
            else if (theme.Id == "rgb-hyperdrive")
            {
                // RGB Prism: sleek obsidian glass + 3 glowing holographic iridescent silk ribbons
                using (SolidBrush dark = new SolidBrush(Color.FromArgb(10, 10, 18))) g.FillRectangle(dark, rect);
                for (int i = 0; i < 3; i++)
                {
                    float y = h * (0.24f + i * 0.25f);
                    Color cA = HueToColor(t * 28f + i * 115f, 110);
                    Color cB = HueToColor(t * 28f + i * 115f + 130f, 110);
                    using (LinearGradientBrush rb = new LinearGradientBrush(rect, cA, cB, 0f))
                    using (Pen rp = new Pen(rb, UiTheme.S(16)))
                    using (Pen coreP = new Pen(Color.FromArgb(70, 255, 255, 255), UiTheme.S(2)))
                    {
                        PointF p1 = new PointF(-10, y);
                        PointF p2 = new PointF(w * 0.33f, y + (float)Math.Sin(t * 0.9f + i * 2f) * UiTheme.S(28));
                        PointF p3 = new PointF(w * 0.66f, y - (float)Math.Cos(t * 0.8f + i) * UiTheme.S(28));
                        PointF p4 = new PointF(w + 10, y);
                        g.DrawBezier(rp, p1, p2, p3, p4);
                        g.DrawBezier(coreP, p1, p2, p3, p4);
                    }
                }
            }
            else if (theme.Id == "sakura-pink")
            {
                // Sakura Twilight: indigo->rose sky, ivory-rose moon upper-right, cherry bough upper-left & fluttering petals
                using (LinearGradientBrush pbg = new LinearGradientBrush(rect, Color.FromArgb(10, 8, 28), Color.FromArgb(62, 16, 44), 90f))
                    g.FillRectangle(pbg, rect);
                float mx = w * 0.82f, my = h * 0.26f;
                using (SolidBrush mh = new SolidBrush(Color.FromArgb(60, 232, 118, 175)))
                    g.FillEllipse(mh, mx - UiTheme.S(36), my - UiTheme.S(36), UiTheme.S(72), UiTheme.S(72));
                using (SolidBrush md = new SolidBrush(Color.FromArgb(235, 255, 236, 244)))
                    g.FillEllipse(md, mx - UiTheme.S(14), my - UiTheme.S(14), UiTheme.S(28), UiTheme.S(28));
                // Swaying sakura bough upper-left
                float br = (float)Math.Sin(t * 0.9f) * UiTheme.S(4);
                using (Pen bp = new Pen(Color.FromArgb(215, 22, 10, 24), UiTheme.S(4)))
                    g.DrawBezier(bp, new PointF(-4, UiTheme.S(4)), new PointF(w * 0.14f, UiTheme.S(24) + br * 0.5f), new PointF(w * 0.26f, UiTheme.S(34) + br), new PointF(w * 0.36f, UiTheme.S(38) + br));
                using (SolidBrush bl = new SolidBrush(Color.FromArgb(175, 255, 168, 212)))
                {
                    g.FillEllipse(bl, w * 0.10f, UiTheme.S(12) + br * 0.4f, UiTheme.S(24), UiTheme.S(18));
                    g.FillEllipse(bl, w * 0.22f, UiTheme.S(22) + br * 0.8f, UiTheme.S(22), UiTheme.S(16));
                    g.FillEllipse(bl, w * 0.31f, UiTheme.S(28) + br, UiTheme.S(18), UiTheme.S(14));
                }
                for (int i = 0; i < 20; i++)
                {
                    float px = ((w - ((i * 59 + t * 14f) % w)) + w) % w;
                    float py = (i * 31 + t * (9f + (i % 3) * 4f)) % h;
                    using (SolidBrush pb = new SolidBrush(Color.FromArgb(200, 255, 172 + (i % 4) * 18, 222)))
                        g.FillEllipse(pb, px, py, UiTheme.S(7), UiTheme.S(4));
                }
            }
            else if (theme.Id == "purple-ocean")
            {
                // 3D Moonlit Purple Ocean: twilight sky + lavender moon + shimmering perspective moonlight path
                float horY = h * 0.50f;
                using (LinearGradientBrush vsky = new LinearGradientBrush(new Rectangle(0, 0, (int)w, (int)horY + 1), Color.FromArgb(10, 5, 32), Color.FromArgb(72, 24, 112), 90f))
                    g.FillRectangle(vsky, 0, 0, w, horY);
                using (SolidBrush mg = new SolidBrush(Color.FromArgb(65, 185, 110, 255)))
                    g.FillEllipse(mg, w * 0.5f - UiTheme.S(34), UiTheme.S(6), UiTheme.S(68), UiTheme.S(68));
                using (SolidBrush md = new SolidBrush(Color.FromArgb(240, 244, 230, 255)))
                    g.FillEllipse(md, w * 0.5f - UiTheme.S(14), UiTheme.S(20), UiTheme.S(28), UiTheme.S(28));
                using (LinearGradientBrush sea = new LinearGradientBrush(new Rectangle(0, (int)horY, (int)w, (int)(h - horY) + 1), Color.FromArgb(56, 20, 92), Color.FromArgb(10, 4, 28), 90f))
                    g.FillRectangle(sea, 0, horY, w, h - horY);
                for (int i = 0; i < 24; i++)
                {
                    float f = i / 24f;
                    float sy = horY + (float)Math.Pow(f, 1.55) * (h - horY);
                    float span = UiTheme.S(16) + f * w * 0.28f;
                    float shift = (float)Math.Sin(t * (1.2f + f * 1.4f) + i * 1.7f) * UiTheme.S(6 + (int)(f * 14));
                    int alpha = (int)((0.20 + 0.50 * (0.5 + 0.5 * Math.Sin(t * 2.2 + i * 2.9))) * (0.4 + 0.6 * f) * 255);
                    using (Pen sp = new Pen(Color.FromArgb(Math.Min(255, alpha), 236, 198, 255), 1.0f + f * 1.8f))
                        g.DrawLine(sp, w * 0.5f - span * 0.5f + shift, sy, w * 0.5f + span * 0.5f + shift, sy);
                }
            }
            else if (theme.Id == "cyber-synthwave")
            {
                using (LinearGradientBrush sbg = new LinearGradientBrush(rect, Color.FromArgb(14, 5, 36), Color.FromArgb(88, 12, 92), 90f))
                    g.FillRectangle(sbg, rect);
                int sunW = UiTheme.S(82), sunH = UiTheme.S(74);
                using (LinearGradientBrush sunB = new LinearGradientBrush(new Rectangle((int)(w / 2 - sunW / 2), UiTheme.S(16), sunW, sunH), Color.FromArgb(255, 224, 56), Color.FromArgb(255, 34, 138), 90f))
                    g.FillEllipse(sunB, w / 2 - sunW / 2, UiTheme.S(16), sunW, sunH);
                float horY = h * 0.54f;
                using (SolidBrush gnd = new SolidBrush(Color.FromArgb(225, 18, 6, 36)))
                    g.FillRectangle(gnd, 0, horY, w, h - horY);
                using (Pen gp = new Pen(Color.FromArgb(175, 255, 45, 175), 1.3f))
                {
                    g.DrawLine(gp, 0, horY, w, horY);
                    for (int i = -6; i <= 6; i++)
                        g.DrawLine(gp, w * 0.5f + i * UiTheme.S(26), horY, w * 0.5f + i * UiTheme.S(84), h);
                    for (int r = 0; r < 5; r++)
                    {
                        float p = ((r / 5f + t * 0.12f) % 1f);
                        float gy = horY + p * p * (h - horY);
                        g.DrawLine(gp, 0, gy, w, gy);
                    }
                }
            }
            else if (theme.Id == "volcanic-lava")
            {
                using (SolidBrush obs = new SolidBrush(Color.FromArgb(18, 10, 9))) g.FillRectangle(obs, rect);
                float pulse = 0.78f + 0.22f * (float)Math.Sin(t * 2.0f);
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
                float cx = w * 0.5f, cy = h * 0.48f;
                using (SolidBrush st = new SolidBrush(Color.FromArgb(180, 200, 220, 255)))
                {
                    for (int i = 0; i < 24; i++)
                        g.FillEllipse(st, (i * 73 + 11) % w, (i * 41 + 7) % h, UiTheme.S(2), UiTheme.S(2));
                }
                using (Pen diskPen = new Pen(Color.FromArgb(190, 255, 142, 42), UiTheme.S(7)))
                    g.DrawEllipse(diskPen, cx - UiTheme.S(98), cy - UiTheme.S(16), UiTheme.S(196), UiTheme.S(32));
                using (Pen ringPen = new Pen(Color.FromArgb(225, 255, 198, 95), UiTheme.S(3)))
                    g.DrawEllipse(ringPen, cx - UiTheme.S(28), cy - UiTheme.S(28), UiTheme.S(56), UiTheme.S(56));
                using (SolidBrush bh = new SolidBrush(Color.Black))
                    g.FillEllipse(bh, cx - UiTheme.S(24), cy - UiTheme.S(24), UiTheme.S(48), UiTheme.S(48));
                using (Pen frontArc = new Pen(Color.FromArgb(230, 255, 214, 128), UiTheme.S(3)))
                    g.DrawArc(frontArc, cx - UiTheme.S(98), cy - UiTheme.S(16), UiTheme.S(196), UiTheme.S(32), 5, 170);
            }
            else if (theme.Id == "rainy-lofi")
            {
                using (LinearGradientBrush rbg = new LinearGradientBrush(rect, Color.FromArgb(9, 12, 28), Color.FromArgb(28, 19, 44), 90f))
                    g.FillRectangle(rbg, rect);
                Color[] bCols = new Color[] { Color.FromArgb(52, 255, 176, 78), Color.FromArgb(52, 68, 196, 255), Color.FromArgb(52, 248, 96, 158) };
                for (int i = 0; i < 12; i++)
                {
                    float bx = (i * 79 + 24) % w;
                    float by = h * 0.35f + ((i * 37) % (h * 0.58f));
                    int br = UiTheme.S(16 + (i % 3) * 10);
                    using (SolidBrush bb = new SolidBrush(bCols[i % 3])) g.FillEllipse(bb, bx - br, by - br, br * 2, br * 2);
                }
                for (int i = 0; i < 20; i++)
                {
                    float raw = t * (0.16f + (i % 5) * 0.03f) + i * 0.37f;
                    float sticky = raw + (float)Math.Sin(raw * Math.PI * 2.0) * 0.08f;
                    float dy = (((sticky % 1f) + 1f) % 1f) * (h + UiTheme.S(30)) - UiTheme.S(15);
                    float dx = ((i * 57 + 19) % w) + (float)Math.Sin(dy * 0.04f + i) * UiTheme.S(4);
                    using (Pen tp = new Pen(Color.FromArgb(52, 185, 218, 255), 1.2f))
                        g.DrawLine(tp, dx, Math.Max(0, dy - UiTheme.S(26)), dx, dy);
                    using (SolidBrush db = new SolidBrush(Color.FromArgb(140, 215, 236, 255)))
                        g.FillEllipse(db, dx - UiTheme.S(2), dy - UiTheme.S(3), UiTheme.S(4), UiTheme.S(6));
                }
            }
            else if (theme.Id == "biolum-abyss")
            {
                using (LinearGradientBrush abg = new LinearGradientBrush(rect, Color.FromArgb(8, 28, 48), Color.FromArgb(4, 9, 22), 90f))
                    g.FillRectangle(abg, rect);
                for (int j = 0; j < 3; j++)
                {
                    float jx = w * (0.22f + j * 0.28f) + (float)Math.Sin(t * 0.4f + j * 2f) * UiTheme.S(14);
                    float jy = h * (0.36f + (j % 2) * 0.18f) + (float)Math.Cos(t * 0.5f + j) * UiTheme.S(8);
                    float pulse = (float)Math.Sin(t * 1.8f + j * 2.1f);
                    int r = UiTheme.S(14 + (int)(pulse * 2));
                    Color jc = (j == 1) ? Color.FromArgb(170, 140, 118, 255) : Color.FromArgb(175, 40, 240, 210);
                    using (SolidBrush jg = new SolidBrush(Color.FromArgb(45, jc.R, jc.G, jc.B)))
                        g.FillEllipse(jg, jx - r * 1.7f, jy - r * 1.3f, r * 3.4f, r * 2.8f);
                    using (Pen jp = new Pen(jc, 2f))
                    {
                        g.DrawArc(jp, jx - r, jy - r, r * 2, r * 2, 180, 180);
                        for (int k = -2; k <= 2; k++)
                            g.DrawBezier(jp, jx + k * UiTheme.S(4), jy, jx + k * UiTheme.S(4) + (float)Math.Sin(t * 2f + k) * UiTheme.S(6), jy + UiTheme.S(14), jx + k * UiTheme.S(3) - (float)Math.Sin(t * 2f + k) * UiTheme.S(5), jy + UiTheme.S(26), jx + k * UiTheme.S(3), jy + UiTheme.S(36));
                    }
                }
            }
            else if (theme.Id == "storm-clouds")
            {
                using (LinearGradientBrush sbg = new LinearGradientBrush(rect, Color.FromArgb(10, 14, 28), Color.FromArgb(24, 30, 50), 90f))
                    g.FillRectangle(sbg, rect);
                // Rolling dark storm cloud billows
                for (int c = 0; c < 6; c++)
                {
                    float cx = ((c * UiTheme.S(105) + t * UiTheme.S(12)) % (w + UiTheme.S(120))) - UiTheme.S(60);
                    using (SolidBrush cb = new SolidBrush(Color.FromArgb(110, 38, 48, 76)))
                        g.FillEllipse(cb, cx, UiTheme.S(8 + (c % 2) * 14), UiTheme.S(130), UiTheme.S(48));
                }
                float cyc = 4.2f;
                int sid = (int)(t / cyc);
                float lt = t % cyc;
                float flash = (float)(Math.Exp(-lt * 8.0) + Math.Exp(-Math.Abs(lt - 0.14) * 28.0) * 0.75);
                if (flash > 0.05f)
                {
                    float bx = w * (0.22f + ((sid * 37) % 56) * 0.01f);
                    using (SolidBrush fl = new SolidBrush(Color.FromArgb((int)(Math.Min(1f, flash) * 95), 145, 188, 255)))
                        g.FillEllipse(fl, bx - UiTheme.S(90), -UiTheme.S(20), UiTheme.S(180), UiTheme.S(95));
                    PointF[] pts = new PointF[6];
                    float px = bx;
                    for (int i = 0; i < 6; i++)
                    {
                        if (i > 0) px += (((sid * 19 + i * 31) % 34) - 17);
                        pts[i] = new PointF(px, UiTheme.S(14) + i * (h * 0.15f));
                    }
                    using (Pen glowP = new Pen(Color.FromArgb((int)(Math.Min(1f, flash) * 120), 120, 175, 255), UiTheme.S(5)))
                    using (Pen coreP = new Pen(Color.FromArgb((int)(Math.Min(1f, flash) * 245), 240, 248, 255), UiTheme.S(2)))
                    {
                        g.DrawLines(glowP, pts);
                        g.DrawLines(coreP, pts);
                        g.DrawLine(coreP, pts[2], new PointF(pts[2].X + UiTheme.S(28), pts[2].Y + UiTheme.S(32)));
                        g.DrawLine(coreP, pts[3], new PointF(pts[3].X - UiTheme.S(24), pts[3].Y + UiTheme.S(28)));
                    }
                }
            }

            // Top translucent title strip (shows theme name + "by: toastyy" credit + [ACTIVE] badge without hiding the shader!)
            using (LinearGradientBrush topScrim = new LinearGradientBrush(new Rectangle(0, 0, (int)w, UiTheme.S(34)), Color.FromArgb(195, 10, 10, 18), Color.FromArgb(0, 10, 10, 18), 90f))
                g.FillRectangle(topScrim, 0, 0, w, UiTheme.S(34));

            using (Font titleFont = UiTheme.Mono(9.4f, FontStyle.Bold))
            using (SolidBrush titleBrush = new SolidBrush(Color.White))
            {
                g.DrawString(theme.DisplayName, titleFont, titleBrush, UiTheme.S(12), UiTheme.S(7));
                SizeF titleSize = g.MeasureString(theme.DisplayName, titleFont);
                string credit = "by: " + (string.IsNullOrEmpty(theme.Author) ? "toastyy" : theme.Author);
                using (Font creditFont = UiTheme.Mono(7.6f, FontStyle.Italic))
                using (SolidBrush creditBrush = new SolidBrush(UiTheme.LofiPeach))
                    g.DrawString(credit, creditFont, creditBrush, UiTheme.S(12) + titleSize.Width + UiTheme.S(4), UiTheme.S(9));
            }

            if (theme.Id.Equals(activeThemeId, StringComparison.OrdinalIgnoreCase))
            {
                int bw = UiTheme.S(70), bh = UiTheme.S(20);
                Rectangle badge = new Rectangle((int)w - bw - UiTheme.S(10), UiTheme.S(6), bw, bh);
                using (SolidBrush badgeBg = new SolidBrush(Color.FromArgb(220, 24, 162, 102)))
                using (Font badgeFont = UiTheme.Mono(7.2f, FontStyle.Bold))
                using (SolidBrush badgeText = new SolidBrush(Color.White))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    g.FillRectangle(badgeBg, badge);
                    g.DrawString("[ACTIVE]", badgeFont, badgeText, badge, sf);
                }
            }

            // === MOCK TERMINAL CODE + NERD FONT + COLORED EMOJI STATUS BAR PREVIEW ===
            using (Font codeFont = UiTheme.Mono(8.0f))
            using (Font codeBold = UiTheme.Mono(8.0f, FontStyle.Bold))
            using (Font barFont = UiTheme.Mono(7.6f, FontStyle.Bold))
            {
                // Line 1: Stylized Nerd Font PowerShell prompt
                float x1 = UiTheme.S(14), y1 = UiTheme.S(40);
                DrawCodeRun(g, codeBold, "\u279C ", UiTheme.LofiLilac, ref x1, y1);
                DrawCodeRun(g, codeBold, "~/dark_tides ", UiTheme.LofiSky, ref x1, y1);
                DrawCodeRun(g, codeBold, "\u26A1 ", Color.FromArgb(255, 218, 92), ref x1, y1);
                DrawCodeRun(g, codeFont, "agy --theme " + theme.Id, Color.FromArgb(236, 236, 248), ref x1, y1);

                // Line 2: Syntax-colored code preview
                float x2 = UiTheme.S(14), y2 = UiTheme.S(62);
                DrawCodeRun(g, codeBold, "func ", Color.FromArgb(212, 138, 255), ref x2, y2);
                DrawCodeRun(g, codeBold, "spawn_tide", Color.FromArgb(118, 206, 255), ref x2, y2);
                DrawCodeRun(g, codeFont, "(dt: ", Color.FromArgb(228, 228, 242), ref x2, y2);
                DrawCodeRun(g, codeFont, "float", Color.FromArgb(120, 238, 184), ref x2, y2);
                DrawCodeRun(g, codeFont, ") -> ", Color.FromArgb(228, 228, 242), ref x2, y2);
                DrawCodeRun(g, codeFont, "void", Color.FromArgb(255, 178, 118), ref x2, y2);
                DrawCodeRun(g, codeFont, ":", Color.FromArgb(228, 228, 242), ref x2, y2);

                // Line 3: Code body with colored string & hex literal
                float x3 = UiTheme.S(14), y3 = UiTheme.S(82);
                DrawCodeRun(g, codeFont, "    emit(", Color.FromArgb(215, 220, 238), ref x3, y3);
                DrawCodeRun(g, codeFont, "\"trippy_live\"", Color.FromArgb(158, 242, 168), ref x3, y3);
                DrawCodeRun(g, codeFont, ", ", Color.FromArgb(215, 220, 238), ref x3, y3);
                DrawCodeRun(g, codeFont, "0xFF", Color.FromArgb(255, 198, 108), ref x3, y3);
                DrawCodeRun(g, codeFont, ")  ", Color.FromArgb(215, 220, 238), ref x3, y3);
                DrawCodeRun(g, codeFont, "# 60fps shader", Color.FromArgb(132, 140, 168), ref x3, y3);

                // Bottom frosted statusbar preview strip
                int barY = (int)h - UiTheme.S(26);
                using (SolidBrush barBg = new SolidBrush(Color.FromArgb(155, 10, 10, 18)))
                    g.FillRectangle(barBg, 0, barY, w, UiTheme.S(26));

                float bx = UiTheme.S(10), by = barY + UiTheme.S(5);
                string themeIcon = GetPreviewEmojiForTheme(theme.Id);
                DrawCodeRun(g, barFont, "\u27E6\uD83D\uDCC1 dark_tides \uD83C\uDF3F main\u27E7 ", UiTheme.LofiLilac, ref bx, by);
                DrawCodeRun(g, barFont, "\u2727 ", UiTheme.LofiPeach, ref bx, by);
                DrawCodeRun(g, barFont, "\u27E6" + themeIcon + " \u25CF\u25CF\u25CB\u25CB\u25CB\u25CB\u25CB\u25CB 20%\u27E7 ", UiTheme.LofiMint, ref bx, by);
                DrawCodeRun(g, barFont, "\u22C6 ", UiTheme.LofiSky, ref bx, by);
                DrawCodeRun(g, barFont, "\u27E6\u23F3 5h 89%\u27E7", UiTheme.LofiPeach, ref bx, by);
            }

            using (Pen borderPen = new Pen(UiTheme.Border, 1.5f))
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
                SyncMainOpacityFromPrefs();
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
            if (disposing)
            {
                if (animTimer != null)
                {
                    animTimer.Stop();
                    animTimer.Dispose();
                }
                if (opacityApplyTimer != null)
                {
                    opacityApplyTimer.Stop();
                    opacityApplyTimer.Dispose();
                }
            }
            base.Dispose(disposing);
        }
    }
}

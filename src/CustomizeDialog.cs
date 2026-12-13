using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace TrippyTerminal
{
    public class CustomizeDialog : Form
    {
        private CheckBox chkPerTheme;
        private CheckBox chkTextShadow;
        private ComboBox cmbWavy;
        private string targetThemeId;
        private string targetThemeLabel;
        private TrackBar trkIntensity;
        private Label lblIntensityVal;
        private TrackBar trkCrt;
        private Label lblCrtVal;
        private TrackBar trkBloom;
        private Label lblBloomVal;
        private TrackBar trkOpacity;
        private Label lblOpacityVal;
        private TrackBar trkFontSize;
        private Label lblFontVal;
        private TrackBar trkSpeed;
        private Label lblSpeedVal;
        private CheckBox chkAcrylic;
        private CheckBox chkSlimEdges;
        private CheckBox chkHideBanner;
        private CheckBox chkVsCode;
        private CheckBox chkVsCodeAnim;
        private CheckBox chkAutoUpdate;
        private Button btnCheckNow;
        private Label lblFeedback;
        private bool isLoading;

        private static readonly string[] WavyIds = new string[] { "auto", "on", "off" };
        private static readonly string[] WavyLabels = new string[]
        {
            "auto :: aurora, gold, rgb, purple",
            "on   :: wavy text on all themes",
            "off  :: disabled"
        };

        public CustomizeDialog() : this(ThemeManager.GetActiveThemeId()) { }

        public CustomizeDialog(string themeId)
        {
            targetThemeId = string.IsNullOrWhiteSpace(themeId) ? ThemeManager.GetActiveThemeId() : themeId.Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(targetThemeId) || targetThemeId == "default") targetThemeId = "matrix-aurora";
            ThemeInfo ti = ThemeManager.FindTheme(targetThemeId);
            targetThemeLabel = (ti != null) ? ti.DisplayName : targetThemeId;

            this.AutoScaleMode = AutoScaleMode.None;
            this.Text = "customize_&_preferences";
            this.ClientSize = UiTheme.Sz(680, 704);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = UiTheme.Bg;
            this.ForeColor = UiTheme.TextPrimary;
            this.Font = UiTheme.Mono(8.4f);
            this.Icon = UiTheme.CreateAppIcon();

            BuildUi();
            LoadFromPrefs(ThemeManager.GetPreferences());
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UiTheme.EnableDarkTitleBar(this.Handle);
        }

        private void BuildUi()
        {
            Panel hdr = UiTheme.CreateLofiHeader(680, ":: customize_&_preferences",
                "// crt, wavy text, readability, acrylic, vs code & updates");
            this.Controls.Add(hdr);

            // === CARD 1: VISUALS, CRT & READABILITY (clean 2-column layout) ===
            Panel cardVis = UiTheme.CreateCard(20, 72, 640, 428);
            this.Controls.Add(cardVis);

            cardVis.Controls.Add(UiTheme.CreateCommentLabel("// 01. visuals_speed_&_crt", 16, 10, 260));

            chkPerTheme = UiTheme.CreateCheck("per_theme (" + targetThemeLabel + ")", 284, 8, 340, 22, true, UiTheme.Surface, UiTheme.LofiPeach);
            chkPerTheme.Font = UiTheme.Mono(7.8f, FontStyle.Bold);
            chkPerTheme.CheckedChanged += delegate
            {
                LoadVisualSliders();
            };
            cardVis.Controls.Add(chkPerTheme);

            // Row 1: Text Visibility Shadow checkbox + Wavy Text dropdown
            AddSmallLabel(cardVis, "text_visibility (optional):", 16, 36, 296);
            chkTextShadow = UiTheme.CreateCheck("clean_text_shadow (default off)", 16, 56, 296, 26, false, UiTheme.Surface, UiTheme.LofiMint);
            cardVis.Controls.Add(chkTextShadow);

            AddSmallLabel(cardVis, "wavy_text (side-to-side):", 328, 36, 296);
            cmbWavy = CreateDropdown(328, 56, 296, WavyLabels);
            cardVis.Controls.Add(cmbWavy);

            // Row 2: Shader Brightness + CRT Slider
            AddSliderCell(cardVis, "shader_brightness", 16, 96, 296, 20, 100, out trkIntensity, out lblIntensityVal, "%");
            AddSliderCell(cardVis, "crt_effect (scanlines + rgb)", 328, 96, 296, 0, 100, out trkCrt, out lblCrtVal, "%");

            // Row 3: Phosphor Bloom + Window Opacity (Transparency)
            AddSliderCell(cardVis, "phosphor_bloom", 16, 154, 296, 0, 100, out trkBloom, out lblBloomVal, "%");
            AddSliderCell(cardVis, "window_opacity (transparency)", 328, 154, 296, 20, 100, out trkOpacity, out lblOpacityVal, "%");
            trkOpacity.MouseUp += delegate
            {
                if (!isLoading)
                {
                    ThemeManager.SetWindowOpacityLive(trkOpacity.Value, chkAcrylic.Checked);
                    ShowFeedback("[ok] window opacity set to " + trkOpacity.Value + "% live in Windows Terminal!", false);
                }
            };

            // Row 4: Font Size + Animation Speed Slider
            AddSliderCell(cardVis, "terminal_font_size", 16, 212, 296, 9, 18, out trkFontSize, out lblFontVal, " pt");
            AddSliderCell(cardVis, "animation_speed", 328, 212, 296, 10, 200, out trkSpeed, out lblSpeedVal, "%");

            // Row 5: Checkboxes (Acrylic, Slim edges, Hide PS banner, VS Code sync & direct visuals)
            chkAcrylic = UiTheme.CreateCheck("enable_acrylic_blur (Windows Terminal frosted glass)", 16, 272, 608, 22, false, UiTheme.Surface, UiTheme.LofiSky);
            chkAcrylic.CheckedChanged += delegate
            {
                if (isLoading) return;
                if (chkAcrylic.Checked && trkOpacity.Value == 100) trkOpacity.Value = 85;
                else if (!chkAcrylic.Checked && trkOpacity.Value < 100) trkOpacity.Value = 100;
                ThemeManager.SetWindowOpacityLive(trkOpacity.Value, chkAcrylic.Checked);
                ShowFeedback("[ok] acrylic " + (chkAcrylic.Checked ? "ON" : "OFF") + " (opacity " + trkOpacity.Value + "%) applied live!", false);
            };
            cardVis.Controls.Add(chkAcrylic);

            chkSlimEdges = UiTheme.CreateCheck("slim_borderless_edges (0px padding, hide scrollbar & tabs)", 16, 296, 608, 22, true, UiTheme.Surface, UiTheme.TextPrimary);
            cardVis.Controls.Add(chkSlimEdges);

            chkHideBanner = UiTheme.CreateCheck("hide_ps_copyright_banner (adds -NoLogo to PowerShell)", 16, 320, 608, 22, true, UiTheme.Surface, UiTheme.TextPrimary);
            cardVis.Controls.Add(chkHideBanner);

            bool hasVsCode = ThemeManager.FindVsCodeSettingsPaths().Count > 0;
            string vsLabel = hasVsCode
                ? "sync_vs_code_terminal (Nerd Font, theme colors, cursor & -NoLogo)"
                : "sync_vs_code_terminal (VS Code not detected yet)";
            chkVsCode = UiTheme.CreateCheck(vsLabel, 16, 344, 608, 22, true, UiTheme.Surface, UiTheme.LofiMint);
            cardVis.Controls.Add(chkVsCode);

            chkVsCodeAnim = UiTheme.CreateCheck("vscode_animated_visuals (direct patch — no extension needed!)", 16, 370, 608, 24, false, UiTheme.Surface, UiTheme.LofiPeach);
            chkVsCodeAnim.CheckedChanged += delegate
            {
                if (chkVsCodeAnim.Checked)
                {
                    chkVsCode.Checked = true;
                    ShowFeedback("[!] After applying, restart VS Code once. Click 'Don't Show Again' on the harmless corrupt toast!", false);
                }
            };
            cardVis.Controls.Add(chkVsCodeAnim);

            Label lblVsNote = new Label();
            lblVsNote.UseMnemonic = false;
            lblVsNote.Location = UiTheme.Pt(36, 396);
            lblVsNote.Size = UiTheme.Sz(588, 18);
            lblVsNote.ForeColor = UiTheme.TextDim;
            lblVsNote.Font = UiTheme.Mono(7.4f);
            lblVsNote.Text = "note: restart VS Code once after enabling; click \"Don't Show Again\" on the corrupt warning.";
            cardVis.Controls.Add(lblVsNote);

            // === CARD 2: APP & STATUS BAR PREFERENCES ===
            Panel cardPref = UiTheme.CreateCard(20, 512, 640, 112);
            this.Controls.Add(cardPref);

            cardPref.Controls.Add(UiTheme.CreateCommentLabel("// 02. status_bar_&_app_preferences", 16, 10, 420));

            Label lblBarHint = new Label();
            lblBarHint.UseMnemonic = false;
            lblBarHint.Location = UiTheme.Pt(16, 38);
            lblBarHint.Size = UiTheme.Sz(400, 22);
            lblBarHint.ForeColor = UiTheme.TextMuted;
            lblBarHint.Font = UiTheme.Mono(8.0f);
            lblBarHint.Text = "toggle folder, git, context, 5h limit, cost, clock:";
            cardPref.Controls.Add(lblBarHint);

            Button btnWidgets = UiTheme.CreateButton("[ status_bar_widgets... ]", 420, 34, 204, 28, UiTheme.SurfaceAlt, UiTheme.LofiMint, true);
            btnWidgets.Font = UiTheme.Mono(7.9f, FontStyle.Bold);
            btnWidgets.Click += delegate
            {
                using (StatusBarDialog dlg = new StatusBarDialog())
                {
                    dlg.ShowDialog(this);
                }
                ShowFeedback("[ok] status bar widgets saved (updates live in claude & agy).", false);
            };
            cardPref.Controls.Add(btnWidgets);

            chkAutoUpdate = UiTheme.CreateCheck("auto_update from github releases on open", 16, 72, 440, 26, true, UiTheme.Surface, UiTheme.TextPrimary);
            cardPref.Controls.Add(chkAutoUpdate);

            btnCheckNow = UiTheme.CreateButton("[ check_now ]", 492, 69, 132, 30, UiTheme.SurfaceAlt, UiTheme.LofiSky, true);
            btnCheckNow.Font = UiTheme.Mono(8.0f, FontStyle.Bold);
            btnCheckNow.Click += BtnCheckNow_Click;
            cardPref.Controls.Add(btnCheckNow);

            // Feedback line
            lblFeedback = new Label();
            lblFeedback.UseMnemonic = false;
            lblFeedback.Location = UiTheme.Pt(20, 632);
            lblFeedback.Size = UiTheme.Sz(640, 22);
            lblFeedback.ForeColor = UiTheme.TextMuted;
            lblFeedback.Font = UiTheme.Mono(7.8f);
            lblFeedback.Text = "[>>] tip: click [ apply_live ] to preview in Windows Terminal & VS Code.";
            this.Controls.Add(lblFeedback);

            // Bottom Action Buttons
            Button btnReset = UiTheme.CreateButton("reset_defaults", 20, 660, 154, 32, UiTheme.Surface, UiTheme.TextMuted, true);
            btnReset.Font = UiTheme.Mono(8.2f, FontStyle.Bold);
            btnReset.Click += delegate
            {
                if (chkPerTheme.Checked)
                {
                    ThemeManager.ClearThemeOverride(targetThemeId);
                    ThemeManager.SetWindowOpacityLive(100, false);
                    LoadFromPrefs(ThemeManager.GetPreferences());
                    ShowFeedback("[ok] cleared per-theme overrides for " + targetThemeLabel + " & restored 100% solid opacity.", false);
                }
                else
                {
                    UserPreferences def = new UserPreferences();
                    def.StylizedStatusBar = ThemeManager.GetPreferences().StylizedStatusBar;
                    LoadFromPrefs(def);
                    ThemeManager.ApplyPreferencesLive(def);
                    ShowFeedback("[ok] restored global defaults (opacity=100%, speed=100%, crt=45%, text_shadow=off).", false);
                }
            };
            this.Controls.Add(btnReset);

            Button btnLive = UiTheme.CreateButton("[ apply_live ]", 350, 660, 148, 32, UiTheme.SurfaceAlt, UiTheme.LofiMint, true);
            btnLive.Font = UiTheme.Mono(8.4f, FontStyle.Bold);
            btnLive.Click += delegate
            {
                ApplyCurrent();
                if (!string.IsNullOrEmpty(ThemeManager.LastVsCodeWorkbenchError))
                {
                    ShowFeedback("[!] " + ThemeManager.LastVsCodeWorkbenchError, true);
                }
                else
                {
                    ShowFeedback(chkVsCodeAnim.Checked
                        ? "[ok] VS Code patched directly! Restart VS Code once (future theme switches update live!)."
                        : "[ok] applied live to Windows Terminal & VS Code!", false);
                }
            };
            this.Controls.Add(btnLive);

            Button btnSaveClose = UiTheme.CreateButton("> save_&_close", 508, 660, 152, 32, UiTheme.LofiLilac, Color.FromArgb(18, 16, 28), false);
            btnSaveClose.Font = UiTheme.Mono(8.5f, FontStyle.Bold);
            btnSaveClose.Click += delegate
            {
                ApplyCurrent();
                this.DialogResult = DialogResult.OK;
                this.Close();
            };
            this.Controls.Add(btnSaveClose);
        }

        private void AddSmallLabel(Panel parent, string text, int x, int y, int w)
        {
            Label lbl = new Label();
            lbl.Text = text;
            lbl.UseMnemonic = false;
            lbl.Location = UiTheme.Pt(x, y);
            lbl.Size = UiTheme.Sz(w, 18);
            lbl.ForeColor = UiTheme.TextMuted;
            lbl.Font = UiTheme.Mono(7.9f);
            parent.Controls.Add(lbl);
        }

        private ComboBox CreateDropdown(int x, int y, int w, string[] items)
        {
            ComboBox cb = new ComboBox();
            cb.Location = UiTheme.Pt(x, y);
            cb.Size = UiTheme.Sz(w, 28);
            cb.DropDownStyle = ComboBoxStyle.DropDownList;
            cb.BackColor = UiTheme.Bg;
            cb.ForeColor = UiTheme.TextPrimary;
            cb.FlatStyle = FlatStyle.Flat;
            cb.Font = UiTheme.Mono(8.0f);
            foreach (string s in items) cb.Items.Add(s);
            return cb;
        }

        private void AddSliderCell(Panel parent, string title, int x, int y, int w, int min, int max, out TrackBar bar, out Label valLabel, string suffix)
        {
            Label lbl = new Label();
            lbl.Text = title;
            lbl.UseMnemonic = false;
            lbl.Location = UiTheme.Pt(x, y);
            lbl.Size = UiTheme.Sz(w - 58, 18);
            lbl.ForeColor = UiTheme.TextMuted;
            lbl.Font = UiTheme.Mono(7.9f);
            parent.Controls.Add(lbl);

            Label vl = new Label();
            vl.UseMnemonic = false;
            vl.Location = UiTheme.Pt(x + w - 58, y);
            vl.Size = UiTheme.Sz(58, 18);
            vl.TextAlign = ContentAlignment.MiddleRight;
            vl.ForeColor = UiTheme.LofiPeach;
            vl.Font = UiTheme.Mono(8.2f, FontStyle.Bold);
            parent.Controls.Add(vl);

            TrackBar tb = new TrackBar();
            tb.AutoSize = false;
            tb.Location = UiTheme.Pt(x - 4, y + 20);
            tb.Size = UiTheme.Sz(w + 6, 26);
            tb.Minimum = min;
            tb.Maximum = max;
            tb.TickStyle = TickStyle.None;
            tb.BackColor = UiTheme.Surface;
            tb.ValueChanged += delegate
            {
                vl.Text = tb.Value.ToString() + suffix;
            };
            parent.Controls.Add(tb);
            lbl.BringToFront();
            vl.BringToFront();

            bar = tb;
            valLabel = vl;
        }

        private void LoadVisualSliders()
        {
            ThemeVisualSettings ts = chkPerTheme.Checked
                ? ThemeManager.GetThemeSettings(targetThemeId)
                : ThemeVisualSettings.FromGlobalPrefs(ThemeManager.GetPreferences());

            chkTextShadow.Checked = (ts.TextReadabilityMode == "shadow");

            int wavyIdx = 0;
            for (int i = 0; i < WavyIds.Length; i++)
            {
                if (WavyIds[i].Equals(ts.WavyTextMode, StringComparison.OrdinalIgnoreCase))
                {
                    wavyIdx = i;
                    break;
                }
            }
            cmbWavy.SelectedIndex = wavyIdx;

            trkIntensity.Value = Math.Max(trkIntensity.Minimum, Math.Min(trkIntensity.Maximum, ts.BackgroundIntensity));
            lblIntensityVal.Text = trkIntensity.Value + "%";
            trkCrt.Value = Math.Max(trkCrt.Minimum, Math.Min(trkCrt.Maximum, ts.CrtStrength));
            lblCrtVal.Text = trkCrt.Value + "%";
            trkBloom.Value = Math.Max(trkBloom.Minimum, Math.Min(trkBloom.Maximum, ts.BloomStrength));
            lblBloomVal.Text = trkBloom.Value + "%";
            trkSpeed.Value = Math.Max(trkSpeed.Minimum, Math.Min(trkSpeed.Maximum, ts.AnimationSpeed));
            lblSpeedVal.Text = trkSpeed.Value + "%";
        }

        private void LoadFromPrefs(UserPreferences prefs)
        {
            isLoading = true;
            try
            {
                LoadVisualSliders();

                trkOpacity.Value = Math.Max(trkOpacity.Minimum, Math.Min(trkOpacity.Maximum, prefs.WindowOpacity));
                lblOpacityVal.Text = trkOpacity.Value + "%";
                trkFontSize.Value = Math.Max(trkFontSize.Minimum, Math.Min(trkFontSize.Maximum, prefs.FontSize));
                lblFontVal.Text = trkFontSize.Value + " pt";
                chkAcrylic.Checked = prefs.UseAcrylic;
                chkSlimEdges.Checked = prefs.SlimEdgesNoScrollbar;
                chkHideBanner.Checked = prefs.HidePowerShellBanner;
                chkVsCode.Checked = prefs.SyncVsCodeTerminal;
                chkVsCodeAnim.Checked = prefs.VsCodeAnimatedVisuals;
                chkAutoUpdate.Checked = prefs.AutoUpdateOnLaunch;
            }
            finally
            {
                isLoading = false;
            }
        }

        private void ApplyCurrent()
        {
            UserPreferences prefs = ThemeManager.GetPreferences();
            int wIdx = cmbWavy.SelectedIndex;
            string wavyMode = (wIdx >= 0 && wIdx < WavyIds.Length) ? WavyIds[wIdx] : "auto";
            string readMode = chkTextShadow.Checked ? "shadow" : "off";

            prefs.WindowOpacity = trkOpacity.Value;
            prefs.FontSize = trkFontSize.Value;
            prefs.UseAcrylic = chkAcrylic.Checked;
            prefs.SlimEdgesNoScrollbar = chkSlimEdges.Checked;
            prefs.HidePowerShellBanner = chkHideBanner.Checked;
            prefs.SyncVsCodeTerminal = chkVsCode.Checked;
            prefs.VsCodeAnimatedVisuals = chkVsCodeAnim.Checked;
            prefs.AutoUpdateOnLaunch = chkAutoUpdate.Checked;

            if (chkPerTheme.Checked)
            {
                // Preserve existing HueShift & Saturation from Theme Studio while updating per-theme sliders!
                ThemeVisualSettings existing = ThemeManager.GetThemeSettings(targetThemeId);
                existing.TextReadabilityMode = readMode;
                existing.WavyTextMode = wavyMode;
                existing.BackgroundIntensity = trkIntensity.Value;
                existing.CrtStrength = trkCrt.Value;
                existing.BloomStrength = trkBloom.Value;
                existing.AnimationSpeed = trkSpeed.Value;
                ThemeManager.SavePreferences(prefs);
                ThemeManager.SaveThemeSettings(targetThemeId, existing);
                ThemeManager.PatchWindowsTerminalVisualPrefs(prefs);
                if (prefs.SyncVsCodeTerminal)
                {
                    ThemeInfo active = ThemeManager.FindTheme(ThemeManager.GetActiveThemeId());
                    if (active != null) ThemeManager.PatchVsCodeTerminals(active, prefs);
                }
            }
            else
            {
                prefs.TextReadabilityMode = readMode;
                prefs.WavyTextMode = wavyMode;
                prefs.BackgroundIntensity = trkIntensity.Value;
                prefs.CrtStrength = trkCrt.Value;
                prefs.BloomStrength = trkBloom.Value;
                prefs.AnimationSpeed = trkSpeed.Value;
                ThemeManager.ApplyPreferencesLive(prefs);
            }
        }

        private void BtnCheckNow_Click(object sender, EventArgs e)
        {
            btnCheckNow.Enabled = false;
            btnCheckNow.Text = "checking...";
            ShowFeedback("[>>] checking github releases...", false);

            Thread t = new Thread(delegate()
            {
                try
                {
                    UpdateCheckResult info = AutoUpdater.CheckForUpdate();
                    if (!info.Success)
                    {
                        this.BeginInvoke((Action)delegate
                        {
                            btnCheckNow.Enabled = true;
                            btnCheckNow.Text = "[ check_now ]";
                            ShowFeedback("[--] offline or unreachable: " + info.Error, true);
                        });
                        return;
                    }
                    if (!info.UpdateAvailable)
                    {
                        this.BeginInvoke((Action)delegate
                        {
                            btnCheckNow.Enabled = true;
                            btnCheckNow.Text = "[ check_now ]";
                            ShowFeedback("[ok] already on latest version (v" + ThemeManager.AppVersion + ").", false);
                        });
                        return;
                    }
                    this.BeginInvoke((Action)delegate { ShowFeedback("[>>] downloading " + info.LatestTag + "...", false); });
                    AutoUpdater.DownloadAndScheduleSwap(info, true, delegate(string msg)
                    {
                        try { this.BeginInvoke((Action)delegate { ShowFeedback("[>>] " + msg, false); }); } catch { }
                    });
                    this.BeginInvoke((Action)delegate { Application.Exit(); });
                }
                catch (Exception ex)
                {
                    this.BeginInvoke((Action)delegate
                    {
                        btnCheckNow.Enabled = true;
                        btnCheckNow.Text = "[ check_now ]";
                        ShowFeedback("[err] update failed: " + ex.Message, true);
                    });
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        private void ShowFeedback(string text, bool isError)
        {
            lblFeedback.Text = text;
            lblFeedback.ForeColor = isError ? UiTheme.LofiRose : UiTheme.LofiMint;
        }
    }
}

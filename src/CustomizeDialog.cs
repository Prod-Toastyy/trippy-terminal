using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace TrippyTerminal
{
    public class CustomizeDialog : Form
    {
        private ComboBox cmbReadability;
        private TrackBar trkIntensity;
        private Label lblIntensityVal;
        private TrackBar trkBloom;
        private Label lblBloomVal;
        private CheckBox chkAcrylic;
        private TrackBar trkOpacity;
        private Label lblOpacityVal;
        private TrackBar trkFontSize;
        private Label lblFontVal;
        private CheckBox chkSlimEdges;
        private CheckBox chkHideBanner;
        private CheckBox chkAutoUpdate;
        private Button btnCheckNow;
        private Label lblFeedback;

        private static readonly string[] ModeIds = new string[] { "auto", "glass", "cards", "halo", "shadow", "off" };
        private static readonly string[] ModeLabels = new string[]
        {
            "auto   :: black rounded boxes + theme outline (off on aurora & snow)",
            "theme  :: black rounded boxes + theme-colored outline (all themes)",
            "white  :: black rounded boxes + crisp white outline (all themes)",
            "clean  :: solid black rounded boxes (no outline)",
            "shadow :: crisp dark drop-shadow behind each letter (no boxes)",
            "off    :: pure unfiltered shader"
        };

        public CustomizeDialog()
        {
            this.AutoScaleMode = AutoScaleMode.None;
            this.Text = "customize_&_preferences";
            this.ClientSize = UiTheme.Sz(640, 692);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = UiTheme.Bg;
            this.ForeColor = UiTheme.TextPrimary;
            this.Font = UiTheme.Mono(8.5f);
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
            Panel hdr = UiTheme.CreateLofiHeader(640, ":: customize_&_preferences", "// tune readability, acrylic blur, glow & updates");
            this.Controls.Add(hdr);

            // === CARD 1: TEXT READABILITY & VISUALS ===
            Panel cardVis = UiTheme.CreateCard(20, 72, 600, 452);
            this.Controls.Add(cardVis);

            cardVis.Controls.Add(UiTheme.CreateCommentLabel("// 01. readability_&_visuals", 16, 12, 560));

            Label lblMode = new Label();
            lblMode.Text = "text_readability_mode:";
            lblMode.UseMnemonic = false;
            lblMode.Location = UiTheme.Pt(16, 38);
            lblMode.Size = UiTheme.Sz(320, 20);
            lblMode.ForeColor = UiTheme.TextMuted;
            lblMode.Font = UiTheme.Mono(8.2f);
            cardVis.Controls.Add(lblMode);

            cmbReadability = new ComboBox();
            cmbReadability.Location = UiTheme.Pt(16, 62);
            cmbReadability.Size = UiTheme.Sz(568, 30);
            cmbReadability.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbReadability.BackColor = UiTheme.Bg;
            cmbReadability.ForeColor = UiTheme.TextPrimary;
            cmbReadability.FlatStyle = FlatStyle.Flat;
            cmbReadability.Font = UiTheme.Mono(8.4f);
            foreach (string lbl in ModeLabels) cmbReadability.Items.Add(lbl);
            cardVis.Controls.Add(cmbReadability);

            AddSliderRow(cardVis, "shader_brightness  (lower = calmer behind code)", 104, 20, 100, out trkIntensity, out lblIntensityVal, "%");
            AddSliderRow(cardVis, "phosphor_bloom     (0% = sharpest text)", 164, 0, 100, out trkBloom, out lblBloomVal, "%");

            chkAcrylic = UiTheme.CreateCheck("enable_acrylic_blur (Windows Terminal frosted desktop glass)", 16, 228, 568, 24, false, UiTheme.Surface, UiTheme.LofiSky);
            chkAcrylic.CheckedChanged += delegate
            {
                if (chkAcrylic.Checked && trkOpacity.Value == 100) trkOpacity.Value = 85;
            };
            cardVis.Controls.Add(chkAcrylic);

            AddSliderRow(cardVis, "window_opacity     (pairs with acrylic blur)", 260, 40, 100, out trkOpacity, out lblOpacityVal, "%");
            AddSliderRow(cardVis, "terminal_font_size", 320, 9, 18, out trkFontSize, out lblFontVal, " pt");

            chkSlimEdges = UiTheme.CreateCheck("slim_borderless_edges (0px padding, hide scrollbar & tabs)", 16, 386, 568, 24, true, UiTheme.Surface, UiTheme.TextPrimary);
            cardVis.Controls.Add(chkSlimEdges);

            chkHideBanner = UiTheme.CreateCheck("hide_ps_copyright_banner (adds -NoLogo to PowerShell)", 16, 416, 568, 24, true, UiTheme.Surface, UiTheme.TextPrimary);
            cardVis.Controls.Add(chkHideBanner);

            // === CARD 2: APP PREFERENCES ===
            Panel cardPref = UiTheme.CreateCard(20, 536, 600, 78);
            this.Controls.Add(cardPref);

            cardPref.Controls.Add(UiTheme.CreateCommentLabel("// 02. app_preferences", 16, 10, 300));

            chkAutoUpdate = UiTheme.CreateCheck("auto_update from github releases on open", 16, 38, 420, 26, true, UiTheme.Surface, UiTheme.TextPrimary);
            cardPref.Controls.Add(chkAutoUpdate);

            btnCheckNow = UiTheme.CreateButton("[ check_now ]", 452, 35, 132, 30, UiTheme.SurfaceAlt, UiTheme.LofiSky, true);
            btnCheckNow.Font = UiTheme.Mono(8.0f, FontStyle.Bold);
            btnCheckNow.Click += BtnCheckNow_Click;
            cardPref.Controls.Add(btnCheckNow);

            // Feedback line
            lblFeedback = new Label();
            lblFeedback.UseMnemonic = false;
            lblFeedback.Location = UiTheme.Pt(20, 622);
            lblFeedback.Size = UiTheme.Sz(600, 20);
            lblFeedback.ForeColor = UiTheme.TextMuted;
            lblFeedback.Font = UiTheme.Mono(8.0f);
            lblFeedback.Text = "[>>] tip: click [ apply_live ] to preview in Windows Terminal.";
            this.Controls.Add(lblFeedback);

            // Bottom Action Buttons
            Button btnReset = UiTheme.CreateButton("reset_defaults", 20, 648, 152, 32, UiTheme.Surface, UiTheme.TextMuted, true);
            btnReset.Font = UiTheme.Mono(8.2f, FontStyle.Bold);
            btnReset.Click += delegate
            {
                UserPreferences def = new UserPreferences();
                def.StylizedStatusBar = ThemeManager.GetPreferences().StylizedStatusBar;
                LoadFromPrefs(def);
                ThemeManager.ApplyPreferencesLive(def);
                ShowFeedback("[ok] restored default visual & readability settings.", false);
            };
            this.Controls.Add(btnReset);

            Button btnLive = UiTheme.CreateButton("[ apply_live ]", 312, 648, 146, 32, UiTheme.SurfaceAlt, UiTheme.LofiMint, true);
            btnLive.Font = UiTheme.Mono(8.4f, FontStyle.Bold);
            btnLive.Click += delegate
            {
                ApplyCurrent();
                ShowFeedback("[ok] applied live! check Windows Terminal.", false);
            };
            this.Controls.Add(btnLive);

            Button btnSaveClose = UiTheme.CreateButton("> save_&_close", 468, 648, 152, 32, UiTheme.LofiLilac, Color.FromArgb(18, 16, 28), false);
            btnSaveClose.Font = UiTheme.Mono(8.5f, FontStyle.Bold);
            btnSaveClose.Click += delegate
            {
                ApplyCurrent();
                this.DialogResult = DialogResult.OK;
                this.Close();
            };
            this.Controls.Add(btnSaveClose);
        }

        private void AddSliderRow(Panel parent, string title, int y, int min, int max, out TrackBar bar, out Label valLabel, string suffix)
        {
            Label lbl = new Label();
            lbl.Text = title;
            lbl.UseMnemonic = false;
            lbl.Location = UiTheme.Pt(16, y);
            lbl.Size = UiTheme.Sz(480, 20);
            lbl.ForeColor = UiTheme.TextMuted;
            lbl.Font = UiTheme.Mono(8.0f);
            parent.Controls.Add(lbl);

            Label vl = new Label();
            vl.UseMnemonic = false;
            vl.Location = UiTheme.Pt(504, y);
            vl.Size = UiTheme.Sz(80, 20);
            vl.TextAlign = ContentAlignment.MiddleRight;
            vl.ForeColor = UiTheme.LofiPeach;
            vl.Font = UiTheme.Mono(8.4f, FontStyle.Bold);
            parent.Controls.Add(vl);

            TrackBar tb = new TrackBar();
            tb.AutoSize = false;
            tb.Location = UiTheme.Pt(12, y + 22);
            tb.Size = UiTheme.Sz(574, 28);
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

        private void LoadFromPrefs(UserPreferences prefs)
        {
            int modeIdx = 0;
            for (int i = 0; i < ModeIds.Length; i++)
            {
                if (ModeIds[i].Equals(prefs.TextReadabilityMode, StringComparison.OrdinalIgnoreCase))
                {
                    modeIdx = i;
                    break;
                }
            }
            cmbReadability.SelectedIndex = modeIdx;
            trkIntensity.Value = Math.Max(trkIntensity.Minimum, Math.Min(trkIntensity.Maximum, prefs.BackgroundIntensity));
            lblIntensityVal.Text = trkIntensity.Value + "%";
            trkBloom.Value = Math.Max(trkBloom.Minimum, Math.Min(trkBloom.Maximum, prefs.BloomStrength));
            lblBloomVal.Text = trkBloom.Value + "%";
            chkAcrylic.Checked = prefs.UseAcrylic;
            trkOpacity.Value = Math.Max(trkOpacity.Minimum, Math.Min(trkOpacity.Maximum, prefs.WindowOpacity));
            lblOpacityVal.Text = trkOpacity.Value + "%";
            trkFontSize.Value = Math.Max(trkFontSize.Minimum, Math.Min(trkFontSize.Maximum, prefs.FontSize));
            lblFontVal.Text = trkFontSize.Value + " pt";
            chkSlimEdges.Checked = prefs.SlimEdgesNoScrollbar;
            chkHideBanner.Checked = prefs.HidePowerShellBanner;
            chkAutoUpdate.Checked = prefs.AutoUpdateOnLaunch;
        }

        private void ApplyCurrent()
        {
            UserPreferences prefs = ThemeManager.GetPreferences();
            int idx = cmbReadability.SelectedIndex;
            prefs.TextReadabilityMode = (idx >= 0 && idx < ModeIds.Length) ? ModeIds[idx] : "auto";
            prefs.BackgroundIntensity = trkIntensity.Value;
            prefs.BloomStrength = trkBloom.Value;
            prefs.UseAcrylic = chkAcrylic.Checked;
            prefs.WindowOpacity = trkOpacity.Value;
            prefs.FontSize = trkFontSize.Value;
            prefs.SlimEdgesNoScrollbar = chkSlimEdges.Checked;
            prefs.HidePowerShellBanner = chkHideBanner.Checked;
            prefs.AutoUpdateOnLaunch = chkAutoUpdate.Checked;
            ThemeManager.ApplyPreferencesLive(prefs);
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

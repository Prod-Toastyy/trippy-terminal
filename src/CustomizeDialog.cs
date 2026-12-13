using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace TrippyTerminal
{
    public class CustomizeDialog : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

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

        private static readonly Color BgDark = Color.FromArgb(18, 20, 30);
        private static readonly Color SurfaceDark = Color.FromArgb(28, 32, 46);
        private static readonly Color SurfaceHover = Color.FromArgb(38, 44, 62);
        private static readonly Color BorderSubtle = Color.FromArgb(52, 58, 82);
        private static readonly Color TextPrimary = Color.FromArgb(240, 243, 250);
        private static readonly Color TextMuted = Color.FromArgb(156, 165, 190);
        private static readonly Color AccentPurple = Color.FromArgb(136, 72, 245);

        private static readonly string[] ModeIds = new string[] { "auto", "off", "shadow", "halo", "glass", "cards" };
        private static readonly string[] ModeLabels = new string[]
        {
            "Auto (Intense themes only \u2014 clean on Aurora & Snow)",
            "Off (Pure unfiltered shader)",
            "Crisp Text Shadow (clean outline behind every letter)",
            "Soft Dim Halo (gentle dark veil behind text)",
            "Frosted Glass Boxes (rounded boxes + themed rim)",
            "High-Contrast Cards (solid dark reading cards)"
        };

        public CustomizeDialog()
        {
            this.Text = "Customize & Preferences";
            this.ClientSize = new Size(510, 566);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = BgDark;
            this.ForeColor = TextPrimary;
            this.Font = new Font("Segoe UI", 9.2f);
            this.Icon = MainForm.CreateAppIcon();

            BuildUi();
            LoadFromPrefs(ThemeManager.GetPreferences());
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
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
            // === CARD 1: READABILITY & VISUALS ===
            Panel cardVis = CreateCard(20, 16, 470, 366);
            this.Controls.Add(cardVis);

            Label lblVisTitle = new Label();
            lblVisTitle.Text = "Text Readability & Visual Customization";
            lblVisTitle.Location = new Point(14, 10);
            lblVisTitle.Size = new Size(440, 20);
            lblVisTitle.Font = new Font("Segoe UI Semibold", 10f);
            lblVisTitle.ForeColor = Color.White;
            cardVis.Controls.Add(lblVisTitle);

            Label lblMode = new Label();
            lblMode.Text = "Text Readability Mode:";
            lblMode.Location = new Point(14, 38);
            lblMode.Size = new Size(200, 18);
            lblMode.ForeColor = TextMuted;
            lblMode.Font = new Font("Segoe UI", 8.6f);
            cardVis.Controls.Add(lblMode);

            cmbReadability = new ComboBox();
            cmbReadability.Location = new Point(14, 58);
            cmbReadability.Size = new Size(442, 28);
            cmbReadability.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbReadability.BackColor = BgDark;
            cmbReadability.ForeColor = TextPrimary;
            cmbReadability.FlatStyle = FlatStyle.Flat;
            cmbReadability.Font = new Font("Segoe UI", 9f);
            foreach (string lbl in ModeLabels) cmbReadability.Items.Add(lbl);
            cardVis.Controls.Add(cmbReadability);

            // Shader Background Intensity
            AddSliderRow(cardVis, "Shader Brightness (lower = calmer behind text)", 96, 20, 100, out trkIntensity, out lblIntensityVal, "%");

            // Text Glow / Bloom
            AddSliderRow(cardVis, "Phosphor Glow / Bloom (0% = sharpest text)", 148, 0, 100, out trkBloom, out lblBloomVal, "%");

            // Acrylic Blur checkbox
            chkAcrylic = new CheckBox();
            chkAcrylic.Text = "Enable Windows Terminal Acrylic Blur (frosted desktop glass)";
            chkAcrylic.Location = new Point(14, 202);
            chkAcrylic.Size = new Size(442, 22);
            chkAcrylic.ForeColor = Color.FromArgb(182, 224, 255);
            chkAcrylic.BackColor = SurfaceDark;
            chkAcrylic.Font = new Font("Segoe UI Semibold", 8.8f);
            chkAcrylic.CheckedChanged += delegate
            {
                // Auto-nudge opacity to 85% when enabling Acrylic from 100% so blur is immediately visible
                if (chkAcrylic.Checked && trkOpacity.Value == 100)
                {
                    trkOpacity.Value = 85;
                }
            };
            cardVis.Controls.Add(chkAcrylic);

            // Window Opacity
            AddSliderRow(cardVis, "Window Opacity (works with Acrylic Blur)", 228, 40, 100, out trkOpacity, out lblOpacityVal, "%");

            // Font Size
            AddSliderRow(cardVis, "Terminal Font Size", 274, 9, 18, out trkFontSize, out lblFontVal, " pt");

            // Borderless / Slim Edges + Hide PS Banner
            chkSlimEdges = new CheckBox();
            chkSlimEdges.Text = "Slim borderless edges (0px padding, hide scrollbar & tab bar — no black bars)";
            chkSlimEdges.Location = new Point(14, 318);
            chkSlimEdges.Size = new Size(446, 20);
            chkSlimEdges.ForeColor = TextPrimary;
            chkSlimEdges.BackColor = SurfaceDark;
            chkSlimEdges.Font = new Font("Segoe UI", 8.4f);
            cardVis.Controls.Add(chkSlimEdges);

            chkHideBanner = new CheckBox();
            chkHideBanner.Text = "Hide PowerShell copyright startup banner (-NoLogo)";
            chkHideBanner.Location = new Point(14, 340);
            chkHideBanner.Size = new Size(446, 20);
            chkHideBanner.ForeColor = TextPrimary;
            chkHideBanner.BackColor = SurfaceDark;
            chkHideBanner.Font = new Font("Segoe UI", 8.4f);
            cardVis.Controls.Add(chkHideBanner);

            // === CARD 2: PREFERENCES ===
            Panel cardPref = CreateCard(20, 394, 470, 84);
            this.Controls.Add(cardPref);

            Label lblPrefTitle = new Label();
            lblPrefTitle.Text = "App Preferences";
            lblPrefTitle.Location = new Point(14, 10);
            lblPrefTitle.Size = new Size(200, 20);
            lblPrefTitle.Font = new Font("Segoe UI Semibold", 10f);
            lblPrefTitle.ForeColor = Color.White;
            cardPref.Controls.Add(lblPrefTitle);

            chkAutoUpdate = new CheckBox();
            chkAutoUpdate.Text = "Auto-update from GitHub Releases when opening app";
            chkAutoUpdate.Location = new Point(14, 38);
            chkAutoUpdate.Size = new Size(340, 24);
            chkAutoUpdate.ForeColor = TextPrimary;
            chkAutoUpdate.BackColor = SurfaceDark;
            chkAutoUpdate.Font = new Font("Segoe UI", 8.8f);
            cardPref.Controls.Add(chkAutoUpdate);

            btnCheckNow = new Button();
            btnCheckNow.Text = "Check Now";
            btnCheckNow.Location = new Point(362, 34);
            btnCheckNow.Size = new Size(94, 28);
            btnCheckNow.FlatStyle = FlatStyle.Flat;
            btnCheckNow.FlatAppearance.BorderSize = 1;
            btnCheckNow.FlatAppearance.BorderColor = BorderSubtle;
            btnCheckNow.BackColor = BgDark;
            btnCheckNow.ForeColor = Color.FromArgb(148, 218, 255);
            btnCheckNow.Font = new Font("Segoe UI Semibold", 8.3f);
            btnCheckNow.Cursor = Cursors.Hand;
            btnCheckNow.Click += BtnCheckNow_Click;
            cardPref.Controls.Add(btnCheckNow);

            // Feedback label
            lblFeedback = new Label();
            lblFeedback.Location = new Point(20, 488);
            lblFeedback.Size = new Size(470, 22);
            lblFeedback.ForeColor = TextMuted;
            lblFeedback.Font = new Font("Segoe UI", 8.5f);
            lblFeedback.Text = "Tip: Click 'Apply Live' to preview changes in Windows Terminal immediately.";
            this.Controls.Add(lblFeedback);

            // Bottom Action Bar
            Button btnReset = new Button();
            btnReset.Text = "Reset Defaults";
            btnReset.Location = new Point(20, 518);
            btnReset.Size = new Size(118, 34);
            btnReset.FlatStyle = FlatStyle.Flat;
            btnReset.FlatAppearance.BorderSize = 1;
            btnReset.FlatAppearance.BorderColor = BorderSubtle;
            btnReset.BackColor = SurfaceDark;
            btnReset.ForeColor = TextMuted;
            btnReset.Font = new Font("Segoe UI", 8.8f);
            btnReset.Cursor = Cursors.Hand;
            btnReset.Click += delegate
            {
                UserPreferences def = new UserPreferences();
                def.StylizedStatusBar = ThemeManager.GetPreferences().StylizedStatusBar;
                LoadFromPrefs(def);
                ThemeManager.ApplyPreferencesLive(def);
                ShowFeedback("Restored default visual & readability settings.", false);
            };
            this.Controls.Add(btnReset);

            Button btnLive = new Button();
            btnLive.Text = "Apply Live";
            btnLive.Location = new Point(244, 518);
            btnLive.Size = new Size(116, 34);
            btnLive.FlatStyle = FlatStyle.Flat;
            btnLive.FlatAppearance.BorderSize = 1;
            btnLive.FlatAppearance.BorderColor = AccentPurple;
            btnLive.BackColor = SurfaceDark;
            btnLive.ForeColor = Color.White;
            btnLive.Font = new Font("Segoe UI Semibold", 9.2f);
            btnLive.Cursor = Cursors.Hand;
            btnLive.Click += delegate
            {
                ApplyCurrent();
                ShowFeedback("Applied live! Look at Windows Terminal to preview.", false);
            };
            this.Controls.Add(btnLive);

            Button btnSaveClose = new Button();
            btnSaveClose.Text = "Save & Close";
            btnSaveClose.Location = new Point(370, 518);
            btnSaveClose.Size = new Size(120, 34);
            btnSaveClose.FlatStyle = FlatStyle.Flat;
            btnSaveClose.FlatAppearance.BorderSize = 0;
            btnSaveClose.BackColor = AccentPurple;
            btnSaveClose.ForeColor = Color.White;
            btnSaveClose.Font = new Font("Segoe UI Semibold", 9.2f);
            btnSaveClose.Cursor = Cursors.Hand;
            btnSaveClose.Click += delegate
            {
                ApplyCurrent();
                this.DialogResult = DialogResult.OK;
                this.Close();
            };
            this.Controls.Add(btnSaveClose);
        }

        private Panel CreateCard(int x, int y, int w, int h)
        {
            Panel p = new Panel();
            p.Location = new Point(x, y);
            p.Size = new Size(w, h);
            p.BackColor = SurfaceDark;
            p.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen pen = new Pen(BorderSubtle, 1f))
                    e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
            };
            return p;
        }

        private void AddSliderRow(Panel parent, string title, int y, int min, int max, out TrackBar bar, out Label valLabel, string suffix)
        {
            Label lbl = new Label();
            lbl.Text = title;
            lbl.Location = new Point(14, y);
            lbl.Size = new Size(370, 18);
            lbl.ForeColor = TextMuted;
            lbl.Font = new Font("Segoe UI", 8.4f);
            parent.Controls.Add(lbl);

            Label vl = new Label();
            vl.Location = new Point(392, y);
            vl.Size = new Size(64, 18);
            vl.TextAlign = ContentAlignment.MiddleRight;
            vl.ForeColor = TextPrimary;
            vl.Font = new Font("Segoe UI Semibold", 8.6f);
            parent.Controls.Add(vl);

            TrackBar tb = new TrackBar();
            tb.Location = new Point(10, y + 17);
            tb.Size = new Size(450, 26);
            tb.Minimum = min;
            tb.Maximum = max;
            tb.TickStyle = TickStyle.None;
            tb.BackColor = SurfaceDark;
            tb.ValueChanged += delegate
            {
                vl.Text = tb.Value.ToString() + suffix;
            };
            parent.Controls.Add(tb);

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
            btnCheckNow.Text = "Checking...";
            ShowFeedback("Checking GitHub Releases...", false);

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
                            btnCheckNow.Text = "Check Now";
                            ShowFeedback("Offline or unreachable: " + info.Error, true);
                        });
                        return;
                    }
                    if (!info.UpdateAvailable)
                    {
                        this.BeginInvoke((Action)delegate
                        {
                            btnCheckNow.Enabled = true;
                            btnCheckNow.Text = "Check Now";
                            ShowFeedback("You are on the latest version (v" + ThemeManager.AppVersion + ")!", false);
                        });
                        return;
                    }
                    this.BeginInvoke((Action)delegate { ShowFeedback("Downloading " + info.LatestTag + "...", false); });
                    AutoUpdater.DownloadAndScheduleSwap(info, true, delegate(string msg)
                    {
                        try { this.BeginInvoke((Action)delegate { ShowFeedback(msg, false); }); } catch { }
                    });
                    this.BeginInvoke((Action)delegate { Application.Exit(); });
                }
                catch (Exception ex)
                {
                    this.BeginInvoke((Action)delegate
                    {
                        btnCheckNow.Enabled = true;
                        btnCheckNow.Text = "Check Now";
                        ShowFeedback("Update failed: " + ex.Message, true);
                    });
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        private void ShowFeedback(string text, bool isError)
        {
            lblFeedback.Text = text;
            lblFeedback.ForeColor = isError
                ? Color.FromArgb(255, 112, 112)
                : Color.FromArgb(118, 232, 168);
        }
    }
}

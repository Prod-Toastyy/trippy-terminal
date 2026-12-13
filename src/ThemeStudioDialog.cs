using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace TrippyTerminal
{
    public class ThemeStudioDialog : Form
    {
        private ComboBox cmbBase;
        private Panel pnlPreview;
        private Timer animTimer;
        private float animTick;

        private TrackBar trkHue;
        private Label lblHueVal;
        private TrackBar trkSat;
        private Label lblSatVal;
        private TrackBar trkBright;
        private Label lblBrightVal;
        private TrackBar trkSpeed;
        private Label lblSpeedVal;
        private TrackBar trkCrt;
        private Label lblCrtVal;
        private TrackBar trkOpacity;
        private Label lblOpacityVal;
        private CheckBox chkAcrylic;
        private bool loadingStudio;
        private ComboBox cmbWavy;

        private TextBox txtName;
        private TextBox txtAuthor;
        private TextBox txtDesc;
        private Label lblFeedback;

        private List<ThemeInfo> baseThemes;
        public string SavedNewThemeId;

        private static readonly string[] WavyIds = new string[] { "auto", "on", "off" };
        private static readonly string[] WavyLabels = new string[]
        {
            "auto :: theme default",
            "on   :: wavy enabled",
            "off  :: wavy disabled"
        };

        public ThemeStudioDialog(string initialThemeId)
        {
            this.AutoScaleMode = AutoScaleMode.None;
            this.Text = "theme_studio_&_remix";
            this.ClientSize = UiTheme.Sz(700, 744);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = UiTheme.Bg;
            this.ForeColor = UiTheme.TextPrimary;
            this.Font = UiTheme.Mono(8.4f);
            this.Icon = UiTheme.CreateAppIcon();

            baseThemes = new List<ThemeInfo>();
            foreach (ThemeInfo t in ThemeManager.GetThemes())
            {
                if (!string.IsNullOrEmpty(t.ShaderFileName)) baseThemes.Add(t);
            }

            BuildUi();
            SelectInitialBase(initialThemeId);

            animTimer = new Timer();
            animTimer.Interval = 45;
            animTimer.Tick += delegate
            {
                animTick += 0.045f * (trkSpeed.Value / 100.0f);
                if (pnlPreview != null) pnlPreview.Invalidate();
            };
            animTimer.Start();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UiTheme.EnableDarkTitleBar(this.Handle);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (animTimer != null)
            {
                animTimer.Stop();
                animTimer.Dispose();
            }
            base.OnFormClosed(e);
        }

        private void BuildUi()
        {
            Panel hdr = UiTheme.CreateLofiHeader(700, ":: theme_studio_&_palette_remixer",
                "// remix any theme's hue, saturation, speed & crt — save locally or export for github");
            this.Controls.Add(hdr);

            // === CARD 1: BASE THEME & LIVE PREVIEW ===
            Panel cardTop = UiTheme.CreateCard(20, 72, 660, 146);
            this.Controls.Add(cardTop);

            cardTop.Controls.Add(UiTheme.CreateCommentLabel("// 01. base_canvas_&_live_palette", 16, 10, 400));

            Label lblBase = new Label();
            lblBase.UseMnemonic = false;
            lblBase.Text = "base_shader:";
            lblBase.Location = UiTheme.Pt(16, 36);
            lblBase.Size = UiTheme.Sz(270, 18);
            lblBase.ForeColor = UiTheme.TextMuted;
            lblBase.Font = UiTheme.Mono(7.9f);
            cardTop.Controls.Add(lblBase);

            cmbBase = new ComboBox();
            cmbBase.Location = UiTheme.Pt(16, 56);
            cmbBase.Size = UiTheme.Sz(276, 28);
            cmbBase.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbBase.BackColor = UiTheme.Bg;
            cmbBase.ForeColor = UiTheme.TextPrimary;
            cmbBase.FlatStyle = FlatStyle.Flat;
            cmbBase.Font = UiTheme.Mono(8.2f);
            foreach (ThemeInfo t in baseThemes) cmbBase.Items.Add(t);
            cmbBase.SelectedIndexChanged += delegate
            {
                OnBaseChanged();
            };
            cardTop.Controls.Add(cmbBase);

            // Quick palette presets
            AddPresetButton(cardTop, "orig",    16,  96, 50,   0, 100);
            AddPresetButton(cardTop, "cyan",    70,  96, 54, 155, 115);
            AddPresetButton(cardTop, "rose",   128,  96, 54, 305, 115);
            AddPresetButton(cardTop, "jade",   186,  96, 54,  95, 115);
            AddPresetButton(cardTop, "noir",   244,  96, 48,   0,  15);

            // Live animated preview panel
            pnlPreview = new PreviewPanel();
            pnlPreview.Location = UiTheme.Pt(310, 14);
            pnlPreview.Size = UiTheme.Sz(334, 118);
            pnlPreview.Paint += PnlPreview_Paint;
            cardTop.Controls.Add(pnlPreview);

            // === CARD 2: COLOR TINT, SPEED, CRT & TRANSPARENCY SLIDERS ===
            Panel cardTune = UiTheme.CreateCard(20, 228, 660, 268);
            this.Controls.Add(cardTune);

            cardTune.Controls.Add(UiTheme.CreateCommentLabel("// 02. color_palette_motion_&_opacity_sliders", 16, 10, 480));

            AddSlider(cardTune, "hue_shift (rotate palette)", 16, 36, 304, 0, 360, out trkHue, out lblHueVal, " deg");
            AddSlider(cardTune, "saturation (color vibrancy)", 340, 36, 304, 0, 200, out trkSat, out lblSatVal, "%");

            AddSlider(cardTune, "shader_brightness", 16, 94, 304, 20, 100, out trkBright, out lblBrightVal, "%");
            AddSlider(cardTune, "animation_speed", 340, 94, 304, 10, 200, out trkSpeed, out lblSpeedVal, "%");

            AddSlider(cardTune, "crt_effect (scanlines + rgb)", 16, 152, 304, 0, 100, out trkCrt, out lblCrtVal, "%");
            AddSlider(cardTune, "window_opacity (transparency)", 340, 152, 304, 20, 100, out trkOpacity, out lblOpacityVal, "%");
            trkOpacity.MouseUp += delegate
            {
                if (!loadingStudio)
                {
                    ThemeManager.SetWindowOpacityLive(trkOpacity.Value, chkAcrylic.Checked);
                    ShowFeedback("[ok] window opacity set to " + trkOpacity.Value + "% live in Windows Terminal!", false);
                }
            };

            Label lblWavy = new Label();
            lblWavy.UseMnemonic = false;
            lblWavy.Text = "wavy_text:";
            lblWavy.Location = UiTheme.Pt(16, 210);
            lblWavy.Size = UiTheme.Sz(304, 18);
            lblWavy.ForeColor = UiTheme.TextMuted;
            lblWavy.Font = UiTheme.Mono(7.9f);
            cardTune.Controls.Add(lblWavy);

            cmbWavy = new ComboBox();
            cmbWavy.Location = UiTheme.Pt(16, 230);
            cmbWavy.Size = UiTheme.Sz(304, 28);
            cmbWavy.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbWavy.BackColor = UiTheme.Bg;
            cmbWavy.ForeColor = UiTheme.TextPrimary;
            cmbWavy.FlatStyle = FlatStyle.Flat;
            cmbWavy.Font = UiTheme.Mono(8.0f);
            foreach (string wl in WavyLabels) cmbWavy.Items.Add(wl);
            cmbWavy.SelectedIndex = 0;
            cardTune.Controls.Add(cmbWavy);

            chkAcrylic = UiTheme.CreateCheck("enable_acrylic_blur (frosted glass)", 340, 230, 304, 26, false, UiTheme.Surface, UiTheme.LofiSky);
            chkAcrylic.Font = UiTheme.Mono(7.9f);
            chkAcrylic.CheckedChanged += delegate
            {
                if (loadingStudio) return;
                if (chkAcrylic.Checked && trkOpacity.Value == 100) trkOpacity.Value = 85;
                else if (!chkAcrylic.Checked && trkOpacity.Value < 100) trkOpacity.Value = 100;
                ThemeManager.SetWindowOpacityLive(trkOpacity.Value, chkAcrylic.Checked);
                ShowFeedback("[ok] acrylic " + (chkAcrylic.Checked ? "ON" : "OFF") + " (opacity " + trkOpacity.Value + "%) applied live!", false);
            };
            cardTune.Controls.Add(chkAcrylic);

            // === CARD 3: SAVE / EXPORT METADATA ===
            Panel cardMeta = UiTheme.CreateCard(20, 506, 660, 148);
            this.Controls.Add(cardMeta);

            cardMeta.Controls.Add(UiTheme.CreateCommentLabel("// 03. remix_name_&_credit (for saving or github submission)", 16, 10, 620));

            AddFieldLabel(cardMeta, "theme_name:", 16, 36, 360);
            txtName = CreateTextBox(16, 56, 360, "My Custom Remix");
            cardMeta.Controls.Add(txtName);

            AddFieldLabel(cardMeta, "author_handle (your credit):", 392, 36, 252);
            txtAuthor = CreateTextBox(392, 56, 252, Environment.UserName);
            cardMeta.Controls.Add(txtAuthor);

            AddFieldLabel(cardMeta, "short_description:", 16, 92, 628);
            txtDesc = CreateTextBox(16, 112, 628, "Custom color-remixed shader made in Trippy Terminal Studio");
            cardMeta.Controls.Add(txtDesc);

            // Feedback line
            lblFeedback = new Label();
            lblFeedback.UseMnemonic = false;
            lblFeedback.Location = UiTheme.Pt(20, 664);
            lblFeedback.Size = UiTheme.Sz(660, 22);
            lblFeedback.ForeColor = UiTheme.TextMuted;
            lblFeedback.Font = UiTheme.Mono(7.8f);
            lblFeedback.Text = "[>>] tweak hue/sat/speed/opacity and hit [ preview_live ] to see it full-screen in Windows Terminal!";
            this.Controls.Add(lblFeedback);

            // Bottom Action Row
            Button btnPreview = UiTheme.CreateButton("[ preview_live ]", 20, 694, 166, 36, UiTheme.SurfaceAlt, UiTheme.LofiSky, true);
            btnPreview.Font = UiTheme.Mono(8.3f, FontStyle.Bold);
            btnPreview.Click += BtnPreviewLive_Click;
            this.Controls.Add(btnPreview);

            Button btnExport = UiTheme.CreateButton("[ export_for_github ]", 198, 694, 198, 36, UiTheme.SurfaceAlt, UiTheme.LofiPeach, true);
            btnExport.Font = UiTheme.Mono(8.2f, FontStyle.Bold);
            btnExport.Click += BtnExport_Click;
            this.Controls.Add(btnExport);

            Button btnSave = UiTheme.CreateButton("> save_to_my_themes", 408, 694, 272, 36, UiTheme.LofiMint, Color.FromArgb(14, 18, 26), false);
            btnSave.Font = UiTheme.Mono(8.6f, FontStyle.Bold);
            btnSave.Click += BtnSaveMyThemes_Click;
            this.Controls.Add(btnSave);
        }

        private void AddPresetButton(Panel parent, string text, int x, int y, int w, int hue, int sat)
        {
            Button b = UiTheme.CreateButton(text, x, y, w, 26, UiTheme.Bg, UiTheme.TextPrimary, true);
            b.Font = UiTheme.Mono(7.4f, FontStyle.Bold);
            b.Click += delegate
            {
                trkHue.Value = hue;
                trkSat.Value = sat;
                if (pnlPreview != null) pnlPreview.Invalidate();
            };
            parent.Controls.Add(b);
        }

        private void AddFieldLabel(Panel parent, string text, int x, int y, int w)
        {
            Label lbl = new Label();
            lbl.UseMnemonic = false;
            lbl.Text = text;
            lbl.Location = UiTheme.Pt(x, y);
            lbl.Size = UiTheme.Sz(w, 18);
            lbl.ForeColor = UiTheme.TextMuted;
            lbl.Font = UiTheme.Mono(7.8f);
            parent.Controls.Add(lbl);
        }

        private TextBox CreateTextBox(int x, int y, int w, string initial)
        {
            TextBox tb = new TextBox();
            tb.Location = UiTheme.Pt(x, y);
            tb.Size = UiTheme.Sz(w, 26);
            tb.BackColor = UiTheme.Bg;
            tb.ForeColor = UiTheme.TextPrimary;
            tb.BorderStyle = BorderStyle.FixedSingle;
            tb.Font = UiTheme.Mono(8.4f);
            tb.Text = initial;
            return tb;
        }

        private void AddSlider(Panel parent, string label, int x, int y, int w, int min, int max, out TrackBar bar, out Label valLabel, string suffix)
        {
            Label lbl = new Label();
            lbl.UseMnemonic = false;
            lbl.Text = label;
            lbl.Location = UiTheme.Pt(x, y);
            lbl.Size = UiTheme.Sz(w - 64, 18);
            lbl.ForeColor = UiTheme.TextMuted;
            lbl.Font = UiTheme.Mono(7.8f);
            parent.Controls.Add(lbl);

            Label vl = new Label();
            vl.UseMnemonic = false;
            vl.Location = UiTheme.Pt(x + w - 64, y);
            vl.Size = UiTheme.Sz(64, 18);
            vl.TextAlign = ContentAlignment.TopRight;
            vl.ForeColor = UiTheme.LofiPeach;
            vl.Font = UiTheme.Mono(8.0f, FontStyle.Bold);
            parent.Controls.Add(vl);

            TrackBar tb = new TrackBar();
            tb.AutoSize = false;
            tb.Location = UiTheme.Pt(x, y + 20);
            tb.Size = UiTheme.Sz(w, 28);
            tb.Minimum = min;
            tb.Maximum = max;
            tb.Value = min;
            tb.TickStyle = TickStyle.None;
            tb.BackColor = UiTheme.Surface;
            tb.ValueChanged += delegate
            {
                vl.Text = tb.Value.ToString() + suffix;
                if (pnlPreview != null) pnlPreview.Invalidate();
            };
            parent.Controls.Add(tb);
            lbl.BringToFront();
            vl.BringToFront();

            bar = tb;
            valLabel = vl;
        }

        private void SelectInitialBase(string initialThemeId)
        {
            int idx = 0;
            if (!string.IsNullOrEmpty(initialThemeId))
            {
                for (int i = 0; i < baseThemes.Count; i++)
                {
                    if (baseThemes[i].Id.Equals(initialThemeId, StringComparison.OrdinalIgnoreCase))
                    {
                        idx = i;
                        break;
                    }
                }
            }
            if (baseThemes.Count > 0) cmbBase.SelectedIndex = idx;
        }

        private void OnBaseChanged()
        {
            ThemeInfo sel = cmbBase.SelectedItem as ThemeInfo;
            if (sel == null) return;
            loadingStudio = true;
            try
            {
                ThemeVisualSettings ts = ThemeManager.GetThemeSettings(sel.Id);
                UserPreferences prefs = ThemeManager.GetPreferences();
                trkHue.Value = Math.Max(0, Math.Min(360, ts.HueShift));
                lblHueVal.Text = trkHue.Value + " deg";
                trkSat.Value = Math.Max(0, Math.Min(200, ts.Saturation));
                lblSatVal.Text = trkSat.Value + "%";
                trkBright.Value = Math.Max(20, Math.Min(100, ts.BackgroundIntensity));
                lblBrightVal.Text = trkBright.Value + "%";
                trkSpeed.Value = Math.Max(10, Math.Min(200, ts.AnimationSpeed));
                lblSpeedVal.Text = trkSpeed.Value + "%";
                trkCrt.Value = Math.Max(0, Math.Min(100, ts.CrtStrength));
                lblCrtVal.Text = trkCrt.Value + "%";
                trkOpacity.Value = Math.Max(20, Math.Min(100, prefs.WindowOpacity));
                lblOpacityVal.Text = trkOpacity.Value + "%";
                chkAcrylic.Checked = prefs.UseAcrylic;

                int wi = 0;
                for (int i = 0; i < WavyIds.Length; i++)
                {
                    if (WavyIds[i].Equals(ts.WavyTextMode, StringComparison.OrdinalIgnoreCase)) { wi = i; break; }
                }
                cmbWavy.SelectedIndex = wi;

                txtName.Text = sel.DisplayName + " Remix";
                txtDesc.Text = "Custom palette remix of " + sel.DisplayName;
                if (pnlPreview != null) pnlPreview.Invalidate();
            }
            finally
            {
                loadingStudio = false;
            }
        }

        private ThemeVisualSettings ReadCurrentSettings()
        {
            ThemeVisualSettings ts = new ThemeVisualSettings();
            ts.HueShift = trkHue.Value;
            ts.Saturation = trkSat.Value;
            ts.BackgroundIntensity = trkBright.Value;
            ts.AnimationSpeed = trkSpeed.Value;
            ts.CrtStrength = trkCrt.Value;
            ts.BloomStrength = ThemeManager.GetPreferences().BloomStrength;
            ts.TextReadabilityMode = ThemeManager.GetPreferences().TextReadabilityMode;
            int wi = cmbWavy.SelectedIndex;
            ts.WavyTextMode = (wi >= 0 && wi < WavyIds.Length) ? WavyIds[wi] : "auto";
            return ts;
        }

        private void BtnPreviewLive_Click(object sender, EventArgs e)
        {
            ThemeInfo sel = cmbBase.SelectedItem as ThemeInfo;
            if (sel == null) return;
            try
            {
                ThemeVisualSettings ts = ReadCurrentSettings();
                ThemeManager.SetWindowOpacityLive(trkOpacity.Value, chkAcrylic.Checked);
                ThemeManager.SaveThemeSettings(sel.Id, ts);
                ThemeManager.ApplyTheme(sel, true, false, ThemeManager.GetStylizedStatusBarEnabled());
                ShowFeedback("[ok] live preview applied to Windows Terminal! (saved as per-theme settings for " + sel.DisplayName + ")", false);
            }
            catch (Exception ex)
            {
                ShowFeedback("[err] " + ex.Message, true);
            }
        }

        private void BtnSaveMyThemes_Click(object sender, EventArgs e)
        {
            ThemeInfo sel = cmbBase.SelectedItem as ThemeInfo;
            if (sel == null) return;
            string name = txtName.Text.Trim();
            if (name.Length == 0)
            {
                ShowFeedback("[err] please enter a theme_name first.", true);
                return;
            }
            try
            {
                ThemeVisualSettings ts = ReadCurrentSettings();
                string slug = ThemeManager.SaveRemixedTheme(sel, ts, name, txtAuthor.Text.Trim(), txtDesc.Text.Trim(), null);
                ThemeInfo created = ThemeManager.FindTheme(slug);
                if (created != null)
                {
                    ThemeManager.ApplyTheme(created, true, true, ThemeManager.GetStylizedStatusBarEnabled());
                }
                SavedNewThemeId = slug;
                ShowFeedback("[ok] saved '" + name + "' to ~/.terminal-shaders/" + slug + ".hlsl and applied live!", false);
            }
            catch (Exception ex)
            {
                ShowFeedback("[err] " + ex.Message, true);
            }
        }

        private void BtnExport_Click(object sender, EventArgs e)
        {
            ThemeInfo sel = cmbBase.SelectedItem as ThemeInfo;
            if (sel == null) return;
            string name = txtName.Text.Trim();
            if (name.Length == 0) name = sel.DisplayName + " Remix";
            string slug = ThemeManager.SlugifyThemeName(name);

            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                fbd.Description = "Choose a folder to export " + slug + ".hlsl + theme.json (ready for GitHub submission):";
                fbd.SelectedPath = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                if (fbd.ShowDialog(this) != DialogResult.OK) return;

                try
                {
                    string outDir = Path.Combine(fbd.SelectedPath, "trippy-theme-" + slug);
                    ThemeVisualSettings ts = ReadCurrentSettings();
                    ThemeManager.SaveRemixedTheme(sel, ts, name, txtAuthor.Text.Trim(), txtDesc.Text.Trim(), outDir);
                    Process.Start("explorer.exe", outDir);
                    ShowFeedback("[ok] exported " + slug + ".hlsl + theme.json to " + outDir, false);

                    DialogResult dr = MessageBox.Show(this,
                        "Exported " + slug + ".hlsl and theme.json!\n\nOpen GitHub 'Submit Theme' page now so you can share it with the community and get credited?",
                        "Export Ready for GitHub",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Information);
                    if (dr == DialogResult.Yes)
                    {
                        Process.Start(new ProcessStartInfo(ThemeManager.SubmitThemeUrl) { UseShellExecute = true });
                    }
                }
                catch (Exception ex)
                {
                    ShowFeedback("[err] " + ex.Message, true);
                }
            }
        }

        private void PnlPreview_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = pnlPreview.ClientRectangle;
            ThemeInfo sel = cmbBase.SelectedItem as ThemeInfo;
            if (sel == null) return;

            Color c1 = ThemeManager.RotateColorHueSat(sel.PreviewColor1, trkHue.Value, trkSat.Value);
            Color c2 = ThemeManager.RotateColorHueSat(sel.PreviewColor2, trkHue.Value, trkSat.Value);
            Color c3 = ThemeManager.RotateColorHueSat(sel.PreviewColor3, trkHue.Value, trkSat.Value);
            Color acc = ThemeManager.RotateColorHueSat(sel.AccentColor, trkHue.Value, trkSat.Value);

            // Animated gradient backdrop reflecting brightness & hue/sat
            float br = trkBright.Value / 100.0f;
            Color b1 = Color.FromArgb((int)(c1.R * br), (int)(c1.G * br), (int)(c1.B * br));
            Color b2 = Color.FromArgb((int)(c2.R * br), (int)(c2.G * br), (int)(c2.B * br));
            using (LinearGradientBrush lgb = new LinearGradientBrush(r, b1, b2, 35f + (float)Math.Sin(animTick) * 18f))
            {
                g.FillRectangle(lgb, r);
            }

            // Soft animated ribbon glow
            for (int i = 0; i < 3; i++)
            {
                float y = r.Height * (0.28f + i * 0.22f) + (float)Math.Sin(animTick * 1.4f + i * 1.9f) * 10f;
                using (Pen p = new Pen(Color.FromArgb(65, i == 1 ? c3 : acc), 12f))
                {
                    g.DrawBezier(p, 0, y, r.Width * 0.35f, y - 16f, r.Width * 0.65f, y + 16f, r.Width, y);
                }
            }

            // Palette swatches in top-right
            int sw = UiTheme.S(16);
            int pad = UiTheme.S(8);
            Color[] swatches = new Color[] { c1, c2, c3, acc };
            for (int i = 0; i < swatches.Length; i++)
            {
                Rectangle sr = new Rectangle(r.Width - pad - (sw + 4) * (4 - i), pad, sw, sw);
                using (SolidBrush sb = new SolidBrush(swatches[i])) g.FillEllipse(sb, sr);
                using (Pen sp = new Pen(Color.FromArgb(140, 255, 255, 255), 1f)) g.DrawEllipse(sp, sr);
            }

            // Preview title & mock prompt
            using (SolidBrush titleBr = new SolidBrush(Color.FromArgb(245, 245, 255)))
            using (SolidBrush mutedBr = new SolidBrush(Color.FromArgb(210, 215, 232)))
            using (Font fTitle = UiTheme.Mono(9.2f, FontStyle.Bold))
            using (Font fSub = UiTheme.Mono(7.6f))
            {
                g.DrawString(string.IsNullOrWhiteSpace(txtName.Text) ? sel.DisplayName : txtName.Text, fTitle, titleBr, UiTheme.S(12), UiTheme.S(12));
                g.DrawString("by: " + (string.IsNullOrWhiteSpace(txtAuthor.Text) ? "toastyy" : txtAuthor.Text), fSub, mutedBr, UiTheme.S(12), UiTheme.S(34));
                g.DrawString("hue " + trkHue.Value + "deg | sat " + trkSat.Value + "% | spd " + trkSpeed.Value + "%", fSub, mutedBr, UiTheme.S(12), r.Height - UiTheme.S(26));
            }

            // Border
            using (Pen bp = new Pen(Color.FromArgb(120, acc), 1.5f))
            {
                g.DrawRectangle(bp, 0, 0, r.Width - 1, r.Height - 1);
            }
        }

        private void ShowFeedback(string text, bool isError)
        {
            lblFeedback.ForeColor = isError ? UiTheme.LofiRose : UiTheme.LofiMint;
            lblFeedback.Text = text;
        }
    }
}

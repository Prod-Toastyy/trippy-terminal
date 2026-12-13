using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Windows.Forms;

namespace TrippyTerminal
{
    public class CommunityBrowserDialog : Form
    {
        private TextBox txtSearch;
        private ListBox lstThemes;
        private Button btnRefresh;
        private Button btnInstall;
        private Button btnUninstall;
        private Label lblStatus;

        private List<CommunityThemeEntry> allEntries = new List<CommunityThemeEntry>();
        private List<CommunityThemeEntry> filteredEntries = new List<CommunityThemeEntry>();
        public string InstalledThemeId;

        public CommunityBrowserDialog()
        {
            this.AutoScaleMode = AutoScaleMode.None;
            this.Text = "community_theme_browser";
            this.ClientSize = UiTheme.Sz(680, 560);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = UiTheme.Bg;
            this.ForeColor = UiTheme.TextPrimary;
            this.Font = UiTheme.Mono(8.4f);
            this.Icon = UiTheme.CreateAppIcon();

            BuildUi();
            FetchAsync();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UiTheme.EnableDarkTitleBar(this.Handle);
        }

        private void BuildUi()
        {
            Panel hdr = UiTheme.CreateLofiHeader(680, ":: community_theme_browser",
                "// pull approved community themes straight from github with 1-click install");
            this.Controls.Add(hdr);

            // Search + Refresh bar
            Label lblFind = new Label();
            lblFind.UseMnemonic = false;
            lblFind.Text = "filter:";
            lblFind.Location = UiTheme.Pt(20, 78);
            lblFind.Size = UiTheme.Sz(56, 24);
            lblFind.ForeColor = UiTheme.TextMuted;
            lblFind.Font = UiTheme.Mono(8.2f);
            this.Controls.Add(lblFind);

            txtSearch = new TextBox();
            txtSearch.Location = UiTheme.Pt(80, 76);
            txtSearch.Size = UiTheme.Sz(460, 26);
            txtSearch.BackColor = UiTheme.Surface;
            txtSearch.ForeColor = UiTheme.TextPrimary;
            txtSearch.BorderStyle = BorderStyle.FixedSingle;
            txtSearch.Font = UiTheme.Mono(8.6f);
            txtSearch.TextChanged += delegate { ApplyFilter(); };
            this.Controls.Add(txtSearch);

            btnRefresh = UiTheme.CreateButton("[ refresh ]", 550, 75, 110, 28, UiTheme.SurfaceAlt, UiTheme.LofiSky, true);
            btnRefresh.Font = UiTheme.Mono(8.0f, FontStyle.Bold);
            btnRefresh.Click += delegate { FetchAsync(); };
            this.Controls.Add(btnRefresh);

            // Owner-drawn theme cards list
            lstThemes = new ListBox();
            lstThemes.Location = UiTheme.Pt(20, 114);
            lstThemes.Size = UiTheme.Sz(640, 356);
            lstThemes.DrawMode = DrawMode.OwnerDrawFixed;
            lstThemes.ItemHeight = UiTheme.S(76);
            lstThemes.BackColor = UiTheme.Surface;
            lstThemes.ForeColor = UiTheme.TextPrimary;
            lstThemes.BorderStyle = BorderStyle.FixedSingle;
            lstThemes.IntegralHeight = false;
            lstThemes.DrawItem += LstThemes_DrawItem;
            lstThemes.SelectedIndexChanged += delegate { UpdateActionButtons(); };
            lstThemes.DoubleClick += delegate { InstallSelected(); };
            this.Controls.Add(lstThemes);

            // Status line
            lblStatus = new Label();
            lblStatus.UseMnemonic = false;
            lblStatus.Location = UiTheme.Pt(20, 478);
            lblStatus.Size = UiTheme.Sz(640, 22);
            lblStatus.ForeColor = UiTheme.TextMuted;
            lblStatus.Font = UiTheme.Mono(7.9f);
            lblStatus.Text = "[>>] fetching community catalog from github...";
            this.Controls.Add(lblStatus);

            // Bottom Action Row
            Button btnSubmit = UiTheme.CreateButton("+ submit_your_theme", 20, 508, 196, 36, UiTheme.Surface, UiTheme.LofiPeach, true);
            btnSubmit.Font = UiTheme.Mono(8.2f, FontStyle.Bold);
            btnSubmit.Click += delegate
            {
                try { Process.Start(new ProcessStartInfo(ThemeManager.SubmitThemeUrl) { UseShellExecute = true }); }
                catch (Exception ex) { SetStatus("[err] " + ex.Message, true); }
            };
            this.Controls.Add(btnSubmit);

            btnUninstall = UiTheme.CreateButton("[ uninstall ]", 296, 508, 134, 36, UiTheme.Surface, UiTheme.LofiRose, true);
            btnUninstall.Font = UiTheme.Mono(8.2f, FontStyle.Bold);
            btnUninstall.Enabled = false;
            btnUninstall.Click += delegate { UninstallSelected(); };
            this.Controls.Add(btnUninstall);

            btnInstall = UiTheme.CreateButton("> install_&_apply", 442, 508, 218, 36, UiTheme.LofiMint, Color.FromArgb(14, 18, 26), false);
            btnInstall.Font = UiTheme.Mono(8.8f, FontStyle.Bold);
            btnInstall.Enabled = false;
            btnInstall.Click += delegate { InstallSelected(); };
            this.Controls.Add(btnInstall);
        }

        private void FetchAsync()
        {
            btnRefresh.Enabled = false;
            SetStatus("[>>] fetching approved themes from github manifest...", false);
            Thread t = new Thread(delegate()
            {
                string err;
                List<CommunityThemeEntry> fetched = ThemeManager.FetchCommunityThemes(out err);
                try
                {
                    if (!this.IsDisposed && this.IsHandleCreated)
                    {
                        this.BeginInvoke((MethodInvoker)delegate
                        {
                            btnRefresh.Enabled = true;
                            allEntries = fetched ?? new List<CommunityThemeEntry>();
                            ApplyFilter();
                            if (!string.IsNullOrEmpty(err))
                            {
                                SetStatus("[!] " + err, true);
                            }
                            else
                            {
                                SetStatus("[ok] loaded " + allEntries.Count + " community themes. double-click or hit > install_&_apply!", false);
                            }
                        });
                    }
                }
                catch { }
            });
            t.IsBackground = true;
            t.Start();
        }

        private void ApplyFilter()
        {
            string q = (txtSearch.Text ?? "").Trim().ToLowerInvariant();
            filteredEntries = new List<CommunityThemeEntry>();
            lstThemes.BeginUpdate();
            lstThemes.Items.Clear();
            foreach (CommunityThemeEntry e in allEntries)
            {
                bool match = q.Length == 0
                    || (e.DisplayName != null && e.DisplayName.ToLowerInvariant().IndexOf(q) >= 0)
                    || (e.Author != null && e.Author.ToLowerInvariant().IndexOf(q) >= 0)
                    || (e.Description != null && e.Description.ToLowerInvariant().IndexOf(q) >= 0)
                    || (e.TagsText != null && e.TagsText.ToLowerInvariant().IndexOf(q) >= 0);
                if (match)
                {
                    filteredEntries.Add(e);
                    lstThemes.Items.Add(e);
                }
            }
            if (lstThemes.Items.Count > 0) lstThemes.SelectedIndex = 0;
            lstThemes.EndUpdate();
            UpdateActionButtons();
        }

        private void UpdateActionButtons()
        {
            CommunityThemeEntry sel = lstThemes.SelectedItem as CommunityThemeEntry;
            if (sel == null)
            {
                btnInstall.Enabled = false;
                btnUninstall.Enabled = false;
                return;
            }
            bool installed = ThemeManager.IsCommunityThemeInstalled(sel.Id);
            btnInstall.Enabled = true;
            btnInstall.Text = installed ? "> reinstall_&_apply" : "> install_&_apply";
            btnUninstall.Enabled = installed;
        }

        private void InstallSelected()
        {
            CommunityThemeEntry sel = lstThemes.SelectedItem as CommunityThemeEntry;
            if (sel == null) return;
            btnInstall.Enabled = false;
            btnUninstall.Enabled = false;
            SetStatus("[>>] downloading " + sel.DisplayName + " from github...", false);

            Thread t = new Thread(delegate()
            {
                string err = "";
                try
                {
                    ThemeManager.InstallCommunityTheme(sel);
                    ThemeInfo installed = ThemeManager.FindTheme(sel.Id);
                    if (installed != null)
                    {
                        ThemeManager.ApplyTheme(installed, true, true, ThemeManager.GetStylizedStatusBarEnabled());
                    }
                }
                catch (Exception ex) { err = ex.Message; }

                try
                {
                    if (!this.IsDisposed && this.IsHandleCreated)
                    {
                        this.BeginInvoke((MethodInvoker)delegate
                        {
                            if (err.Length > 0)
                            {
                                SetStatus("[err] install failed: " + err, true);
                            }
                            else
                            {
                                InstalledThemeId = sel.Id;
                                SetStatus("[ok] installed & applied '" + sel.DisplayName + "' (by: " + sel.Author + ") live!", false);
                            }
                            lstThemes.Invalidate();
                            UpdateActionButtons();
                        });
                    }
                }
                catch { }
            });
            t.IsBackground = true;
            t.Start();
        }

        private void UninstallSelected()
        {
            CommunityThemeEntry sel = lstThemes.SelectedItem as CommunityThemeEntry;
            if (sel == null) return;
            try
            {
                ThemeManager.UninstallCustomTheme(sel.Id);
                SetStatus("[ok] removed '" + sel.DisplayName + "' from ~/.terminal-shaders.", false);
                lstThemes.Invalidate();
                UpdateActionButtons();
            }
            catch (Exception ex)
            {
                SetStatus("[err] " + ex.Message, true);
            }
        }

        private void LstThemes_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= lstThemes.Items.Count) return;
            CommunityThemeEntry item = lstThemes.Items[e.Index] as CommunityThemeEntry;
            if (item == null) return;

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;

            Color bg = selected ? UiTheme.SurfaceAlt : UiTheme.Surface;
            using (SolidBrush bgBr = new SolidBrush(bg)) g.FillRectangle(bgBr, e.Bounds);

            // Gradient swatch preview block on left
            int pad = UiTheme.S(10);
            Rectangle swRect = new Rectangle(e.Bounds.X + pad, e.Bounds.Y + pad, UiTheme.S(76), e.Bounds.Height - pad * 2);
            using (LinearGradientBrush lgb = new LinearGradientBrush(swRect, item.PreviewColor1, item.PreviewColor2, 30f))
            {
                g.FillRectangle(lgb, swRect);
            }
            using (SolidBrush dotBr = new SolidBrush(item.PreviewColor3))
            {
                g.FillEllipse(dotBr, swRect.Right - UiTheme.S(18), swRect.Bottom - UiTheme.S(18), UiTheme.S(12), UiTheme.S(12));
            }
            using (Pen swPen = new Pen(selected ? item.AccentColor : UiTheme.Border, 1.5f))
            {
                g.DrawRectangle(swPen, swRect);
            }

            int textX = swRect.Right + UiTheme.S(12);
            int textW = e.Bounds.Right - textX - UiTheme.S(12);
            bool isInstalled = ThemeManager.IsCommunityThemeInstalled(item.Id);

            using (Font fTitle = UiTheme.Mono(9.0f, FontStyle.Bold))
            using (Font fAuthor = UiTheme.Mono(7.6f))
            using (Font fDesc = UiTheme.Mono(7.7f))
            using (SolidBrush brTitle = new SolidBrush(UiTheme.TextPrimary))
            using (SolidBrush brAuthor = new SolidBrush(item.AccentColor))
            using (SolidBrush brDesc = new SolidBrush(UiTheme.TextMuted))
            using (SolidBrush brTag = new SolidBrush(UiTheme.TextDim))
            {
                g.DrawString(item.DisplayName, fTitle, brTitle, textX, e.Bounds.Y + UiTheme.S(8));
                string metaLine = "by: " + item.Author + (string.IsNullOrEmpty(item.TagsText) ? "" : "   " + item.TagsText);
                g.DrawString(metaLine, fAuthor, brAuthor, textX, e.Bounds.Y + UiTheme.S(27));
                RectangleF descRect = new RectangleF(textX, e.Bounds.Y + UiTheme.S(45), textW, UiTheme.S(26));
                g.DrawString(item.Description, fDesc, brDesc, descRect);

                if (isInstalled)
                {
                    string badge = "[ installed ]";
                    SizeF bs = g.MeasureString(badge, fAuthor);
                    using (SolidBrush brInst = new SolidBrush(UiTheme.LofiMint))
                    {
                        g.DrawString(badge, fAuthor, brInst, e.Bounds.Right - bs.Width - UiTheme.S(12), e.Bounds.Y + UiTheme.S(10));
                    }
                }
            }

            using (Pen sep = new Pen(UiTheme.Border, 1f))
            {
                g.DrawLine(sep, e.Bounds.X, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            }
        }

        private void SetStatus(string text, bool isError)
        {
            lblStatus.ForeColor = isError ? UiTheme.LofiRose : UiTheme.LofiMint;
            lblStatus.Text = text;
        }
    }
}

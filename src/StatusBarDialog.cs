using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace TrippyTerminal
{
    public class StatusBarDialog : Form
    {
        private CheckBox chkFolder;
        private CheckBox chkBranch;
        private CheckBox chkContextBar;
        private CheckBox chkContextEmoji;
        private CheckBox chkModel;
        private CheckBox chkRateLimit5h;
        private CheckBox chkCost;
        private CheckBox chkClock;
        private CheckBox chkSparkles;
        private Label lblPreview;
        private Label lblFeedback;

        public StatusBarDialog()
        {
            this.AutoScaleMode = AutoScaleMode.None;
            this.Text = "status_bar_widgets";
            this.ClientSize = UiTheme.Sz(640, 442);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = UiTheme.Bg;
            this.ForeColor = UiTheme.TextPrimary;
            this.Font = UiTheme.Mono(8.4f);
            this.Icon = UiTheme.CreateAppIcon();

            BuildUi();
            LoadFromWidgets(ThemeManager.GetStatusBarWidgets());
            UpdateLivePreview();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UiTheme.EnableDarkTitleBar(this.Handle);
        }

        private void BuildUi()
        {
            Panel hdr = UiTheme.CreateLofiHeader(640, ":: status_bar_widgets",
                "// check any item on or off — updates live in claude & agy");
            this.Controls.Add(hdr);

            // Widgets Card (2 columns)
            Panel card = UiTheme.CreateCard(20, 72, 600, 196);
            this.Controls.Add(card);

            card.Controls.Add(UiTheme.CreateCommentLabel("// toggle_widgets", 16, 10, 400));

            chkFolder       = AddWidgetCheck(card, "folder          (dark_tides)", 16, 38, 280);
            chkBranch       = AddWidgetCheck(card, "git_branch      (main)", 16, 68, 280);
            chkContextBar   = AddWidgetCheck(card, "context_bar     (●●○○○ 20%)", 16, 98, 280);
            chkContextEmoji = AddWidgetCheck(card, "context_emoji   (progressing)", 16, 128, 280);
            chkModel        = AddWidgetCheck(card, "model           (Opus 5.5)", 16, 158, 280);

            chkRateLimit5h  = AddWidgetCheck(card, "rate_limit_5h   (5h 89%)", 312, 38, 276);
            chkCost         = AddWidgetCheck(card, "session_cost    (~$4.01)", 312, 68, 276);
            chkClock        = AddWidgetCheck(card, "clock           (HH:MM)", 312, 98, 276);
            chkSparkles     = AddWidgetCheck(card, "sparkles        (✧ ⋆ ˚ ❀)", 312, 128, 276);

            // Live Preview Card
            Panel prevCard = UiTheme.CreateCard(20, 280, 600, 86);
            this.Controls.Add(prevCard);

            prevCard.Controls.Add(UiTheme.CreateCommentLabel("// live_preview", 16, 10, 240));

            lblPreview = new Label();
            lblPreview.UseMnemonic = false;
            lblPreview.Location = UiTheme.Pt(16, 36);
            lblPreview.Size = UiTheme.Sz(568, 40);
            lblPreview.ForeColor = UiTheme.LofiMint;
            lblPreview.Font = UiTheme.Mono(8.1f);
            prevCard.Controls.Add(lblPreview);

            lblFeedback = new Label();
            lblFeedback.UseMnemonic = false;
            lblFeedback.Location = UiTheme.Pt(20, 374);
            lblFeedback.Size = UiTheme.Sz(600, 20);
            lblFeedback.ForeColor = UiTheme.TextMuted;
            lblFeedback.Font = UiTheme.Mono(7.8f);
            lblFeedback.Text = "[>>] changes save to ~/.trippy-terminal/state.json and update live.";
            this.Controls.Add(lblFeedback);

            // Bottom buttons
            Button btnReset = UiTheme.CreateButton("reset_defaults", 20, 398, 152, 32, UiTheme.Surface, UiTheme.TextMuted, true);
            btnReset.Font = UiTheme.Mono(8.2f, FontStyle.Bold);
            btnReset.Click += delegate
            {
                StatusBarWidgets def = new StatusBarWidgets();
                LoadFromWidgets(def);
                ThemeManager.SaveStatusBarWidgets(def);
                UpdateLivePreview();
                lblFeedback.Text = "[ok] restored defaults (5h rate limit ON, clock OFF).";
                lblFeedback.ForeColor = UiTheme.LofiMint;
            };
            this.Controls.Add(btnReset);

            Button btnApply = UiTheme.CreateButton("[ apply_live ]", 312, 398, 146, 32, UiTheme.SurfaceAlt, UiTheme.LofiMint, true);
            btnApply.Font = UiTheme.Mono(8.3f, FontStyle.Bold);
            btnApply.Click += delegate
            {
                ThemeManager.SaveStatusBarWidgets(BuildCurrent());
                lblFeedback.Text = "[ok] saved! next redraw in claude / agy updates live.";
                lblFeedback.ForeColor = UiTheme.LofiMint;
            };
            this.Controls.Add(btnApply);

            Button btnSave = UiTheme.CreateButton("> save_&_close", 468, 398, 152, 32, UiTheme.LofiLilac, Color.FromArgb(18, 16, 28), false);
            btnSave.Font = UiTheme.Mono(8.4f, FontStyle.Bold);
            btnSave.Click += delegate
            {
                ThemeManager.SaveStatusBarWidgets(BuildCurrent());
                this.DialogResult = DialogResult.OK;
                this.Close();
            };
            this.Controls.Add(btnSave);
        }

        private CheckBox AddWidgetCheck(Panel parent, string text, int x, int y, int w)
        {
            CheckBox cb = UiTheme.CreateCheck(text, x, y, w, 24, true, UiTheme.Surface, UiTheme.TextPrimary);
            cb.CheckedChanged += delegate { UpdateLivePreview(); };
            parent.Controls.Add(cb);
            return cb;
        }

        private void LoadFromWidgets(StatusBarWidgets w)
        {
            chkFolder.Checked = w.Folder;
            chkBranch.Checked = w.Branch;
            chkContextBar.Checked = w.ContextBar;
            chkContextEmoji.Checked = w.ContextEmoji;
            chkModel.Checked = w.Model;
            chkRateLimit5h.Checked = w.RateLimit5h;
            chkCost.Checked = w.Cost;
            chkClock.Checked = w.Clock;
            chkSparkles.Checked = w.Sparkles;
        }

        private StatusBarWidgets BuildCurrent()
        {
            StatusBarWidgets w = new StatusBarWidgets();
            w.Folder = chkFolder.Checked;
            w.Branch = chkBranch.Checked;
            w.ContextBar = chkContextBar.Checked;
            w.ContextEmoji = chkContextEmoji.Checked;
            w.Model = chkModel.Checked;
            w.RateLimit5h = chkRateLimit5h.Checked;
            w.Cost = chkCost.Checked;
            w.Clock = chkClock.Checked;
            w.Sparkles = chkSparkles.Checked;
            return w;
        }

        private void UpdateLivePreview()
        {
            chkContextEmoji.Enabled = chkContextBar.Checked;
            List<string> boxes = new List<string>();

            if (chkFolder.Checked || chkBranch.Checked)
            {
                List<string> p = new List<string>();
                if (chkFolder.Checked) p.Add("[dir] dark_tides");
                if (chkBranch.Checked) p.Add("[git] main");
                boxes.Add("\u27E6" + string.Join(" ", p.ToArray()) + "\u27E7");
            }
            if (chkContextBar.Checked)
            {
                string prefix = chkContextEmoji.Checked ? "[ice] " : "";
                boxes.Add("\u27E6" + prefix + "\u25CF\u25CF\u25CB\u25CB\u25CB\u25CB\u25CB\u25CB\u25CB\u25CB 20%\u27E7");
            }
            if (chkModel.Checked)
            {
                boxes.Add("\u27E6[bot] Opus 5.5\u27E7");
            }
            if (chkRateLimit5h.Checked)
            {
                boxes.Add("\u27E6[5h] 5h 89%\u27E7");
            }
            if (chkCost.Checked)
            {
                boxes.Add("\u27E6[$] ~$4.01\u27E7");
            }
            if (chkClock.Checked)
            {
                boxes.Add("\u27E6[time] 02:27\u27E7");
            }

            if (boxes.Count == 0)
            {
                lblPreview.Text = "(all widgets hidden)";
                return;
            }

            string[] seps = new string[] { "\u2727", "\u22C6", "\u02DA", "\u2740" };
            string result = boxes[0];
            for (int i = 1; i < boxes.Count; i++)
            {
                result += chkSparkles.Checked
                    ? (" " + seps[(i - 1) % seps.Length] + " " + boxes[i])
                    : (" " + boxes[i]);
            }
            lblPreview.Text = result;
        }
    }
}

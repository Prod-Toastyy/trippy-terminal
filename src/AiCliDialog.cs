using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TrippyTerminal
{
    public class AiCliDialog : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private readonly ThemeInfo selectedTheme;
        private Label lblClaudeState;
        private Label lblCodexState;
        private Label lblToast;

        private static readonly Color BgDark = Color.FromArgb(18, 20, 30);
        private static readonly Color SurfaceDark = Color.FromArgb(28, 32, 46);
        private static readonly Color BorderSubtle = Color.FromArgb(52, 58, 82);
        private static readonly Color TextPrimary = Color.FromArgb(240, 243, 250);
        private static readonly Color TextMuted = Color.FromArgb(156, 165, 190);

        public AiCliDialog(ThemeInfo theme)
        {
            this.selectedTheme = theme;
            this.Text = "AI CLI Status Bar Setup";
            this.ClientSize = new Size(510, 442);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = BgDark;
            this.ForeColor = TextPrimary;
            this.Font = new Font("Segoe UI", 9.2f);
            this.Icon = MainForm.CreateAppIcon();

            BuildUi();
            RefreshStates();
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
            Label lblTitle = new Label();
            lblTitle.Text = "Enable Status Bar in AI CLIs  (" + selectedTheme.DisplayName + ")";
            lblTitle.Location = new Point(20, 16);
            lblTitle.Size = new Size(470, 24);
            lblTitle.Font = new Font("Segoe UI Semibold", 11.5f);
            lblTitle.ForeColor = Color.White;
            this.Controls.Add(lblTitle);

            Label lblNote = new Label();
            lblNote.Text = "Your Windows Terminal shader already works automatically in Claude, Gemini, ChatGPT/Codex, and every CLI. Use these buttons to enable the Stylized Status Bar:";
            lblNote.Location = new Point(20, 44);
            lblNote.Size = new Size(470, 34);
            lblNote.ForeColor = TextMuted;
            lblNote.Font = new Font("Segoe UI", 8.6f);
            this.Controls.Add(lblNote);

            int y = 88;

            // 1. Claude Code (Auto 1-click!)
            Panel pClaude = CreateCard(20, y, 470, 62);
            AddCardHeader(pClaude, "Claude Code  (claude)", "Auto-configures ~/.claude/settings.json directly");
            lblClaudeState = new Label();
            lblClaudeState.Location = new Point(12, 38);
            lblClaudeState.Size = new Size(210, 18);
            lblClaudeState.Font = new Font("Segoe UI", 8.2f);
            pClaude.Controls.Add(lblClaudeState);

            Button btnClaudeOn = CreateActionBtn("Enable Auto", 278, 16, 98, Color.FromArgb(24, 168, 96));
            btnClaudeOn.Click += delegate
            {
                try
                {
                    ThemeManager.EnableClaudeStatuslineForTheme(selectedTheme);
                    ThemeManager.SetStylizedStatusBarEnabled(true);
                    RefreshStates();
                    ShowToast("Enabled Stylized Status Bar in Claude Code!", false);
                }
                catch (Exception ex) { ShowToast("Claude error: " + ex.Message, true); }
            };
            pClaude.Controls.Add(btnClaudeOn);

            Button btnClaudeOff = CreateActionBtn("Disable", 384, 16, 74, SurfaceDark);
            btnClaudeOff.FlatAppearance.BorderSize = 1;
            btnClaudeOff.FlatAppearance.BorderColor = BorderSubtle;
            btnClaudeOff.Click += delegate
            {
                try
                {
                    ThemeManager.RemoveClaudeStatusline();
                    RefreshStates();
                    ShowToast("Disabled custom statusLine in Claude Code.", false);
                }
                catch (Exception ex) { ShowToast("Claude error: " + ex.Message, true); }
            };
            pClaude.Controls.Add(btnClaudeOff);
            this.Controls.Add(pClaude);
            y += 70;

            // 2. Antigravity (agy)
            Panel pAgy = CreateCard(20, y, 470, 56);
            AddCardHeader(pAgy, "Antigravity CLI  (agy)", "Paste the copied /statusline command inside agy");
            Button btnAgyCopy = CreateActionBtn("Copy /statusline", 322, 13, 136, Color.FromArgb(124, 72, 235));
            btnAgyCopy.Click += delegate
            {
                string slashCmd = ThemeManager.GetAgyStatuslineSlashCommand(selectedTheme);
                CopyAndToast(slashCmd, "Copied! Paste into agy: " + slashCmd);
            };
            pAgy.Controls.Add(btnAgyCopy);
            this.Controls.Add(pAgy);
            y += 64;

            // 3. Gemini CLI (Copy tailored AI prompt)
            Panel pGemini = CreateCard(20, y, 470, 56);
            AddCardHeader(pGemini, "Gemini CLI  (gemini)", "Copies a smart setup prompt to paste directly into Gemini CLI");
            Button btnGeminiCopy = CreateActionBtn("Copy Setup Prompt", 322, 13, 136, Color.FromArgb(46, 138, 240));
            btnGeminiCopy.Click += delegate
            {
                string prompt = ThemeManager.GetAiCliSetupPrompt("Gemini CLI", selectedTheme);
                CopyAndToast(prompt, "Copied Gemini CLI setup prompt! Paste it into Gemini CLI.");
            };
            pGemini.Controls.Add(btnGeminiCopy);
            this.Controls.Add(pGemini);
            y += 64;

            // 4. ChatGPT / OpenAI Codex CLI (Auto config.toml + Copy prompt)
            Panel pCodex = CreateCard(20, y, 470, 62);
            AddCardHeader(pCodex, "ChatGPT / Codex CLI  (codex)", "Enables built-in TUI bar in ~/.codex/config.toml or copies prompt");
            lblCodexState = new Label();
            lblCodexState.Location = new Point(12, 38);
            lblCodexState.Size = new Size(210, 18);
            lblCodexState.Font = new Font("Segoe UI", 8.2f);
            pCodex.Controls.Add(lblCodexState);

            Button btnCodexAuto = CreateActionBtn("Enable Bar", 252, 16, 94, Color.FromArgb(20, 152, 138));
            btnCodexAuto.Click += delegate
            {
                try
                {
                    ThemeManager.EnableCodexStatusBar();
                    RefreshStates();
                    ShowToast("Enabled TUI status bar in ~/.codex/config.toml!", false);
                }
                catch (Exception ex) { ShowToast("Codex error: " + ex.Message, true); }
            };
            pCodex.Controls.Add(btnCodexAuto);

            Button btnCodexPrompt = CreateActionBtn("Copy Prompt", 354, 16, 104, SurfaceDark);
            btnCodexPrompt.FlatAppearance.BorderSize = 1;
            btnCodexPrompt.FlatAppearance.BorderColor = BorderSubtle;
            btnCodexPrompt.Click += delegate
            {
                string prompt = ThemeManager.GetAiCliSetupPrompt("ChatGPT / Codex CLI", selectedTheme);
                CopyAndToast(prompt, "Copied Codex / ChatGPT CLI prompt! Paste it into Codex.");
            };
            pCodex.Controls.Add(btnCodexPrompt);
            this.Controls.Add(pCodex);
            y += 70;

            // 5. Any Other AI CLI (Universal Prompt)
            Panel pOther = CreateCard(20, y, 470, 56);
            AddCardHeader(pOther, "Any Other AI CLI  (Cursor, OpenCode, Aider...)", "Universal prompt with exact statusline script path & instructions");
            Button btnOtherCopy = CreateActionBtn("Copy Universal Prompt", 306, 13, 152, SurfaceDark);
            btnOtherCopy.FlatAppearance.BorderSize = 1;
            btnOtherCopy.FlatAppearance.BorderColor = BorderSubtle;
            btnOtherCopy.Click += delegate
            {
                string prompt = ThemeManager.GetAiCliSetupPrompt("this AI CLI", selectedTheme);
                CopyAndToast(prompt, "Copied universal AI CLI prompt to clipboard!");
            };
            pOther.Controls.Add(btnOtherCopy);
            this.Controls.Add(pOther);
            y += 66;

            // Feedback toast + Close button
            lblToast = new Label();
            lblToast.Location = new Point(20, y + 4);
            lblToast.Size = new Size(375, 28);
            lblToast.ForeColor = TextMuted;
            lblToast.Font = new Font("Segoe UI", 8.4f);
            lblToast.Text = "Tip: You can also run 'trippy bar on' or 'trippy bar off' anytime.";
            this.Controls.Add(lblToast);

            Button btnClose = CreateActionBtn("Close", 408, y, 82, SurfaceDark);
            btnClose.FlatAppearance.BorderSize = 1;
            btnClose.FlatAppearance.BorderColor = BorderSubtle;
            btnClose.Click += delegate { this.Close(); };
            this.Controls.Add(btnClose);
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

        private void AddCardHeader(Panel card, string title, string subtitle)
        {
            Label lt = new Label();
            lt.Text = title;
            lt.Location = new Point(12, 7);
            lt.Size = new Size(280, 18);
            lt.Font = new Font("Segoe UI Semibold", 9.2f);
            lt.ForeColor = TextPrimary;
            card.Controls.Add(lt);

            Label ls = new Label();
            ls.Text = subtitle;
            ls.Location = new Point(12, 24);
            ls.Size = new Size(295, 16);
            ls.Font = new Font("Segoe UI", 7.8f);
            ls.ForeColor = TextMuted;
            card.Controls.Add(ls);
        }

        private Button CreateActionBtn(string text, int x, int y, int w, Color bg)
        {
            Button b = new Button();
            b.Text = text;
            b.Location = new Point(x, y);
            b.Size = new Size(w, 30);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = bg;
            b.ForeColor = Color.White;
            b.Font = new Font("Segoe UI Semibold", 8.5f);
            b.Cursor = Cursors.Hand;
            return b;
        }

        private void RefreshStates()
        {
            bool claudeOn = ThemeManager.IsClaudeStatuslineConfigured();
            lblClaudeState.Text = claudeOn ? "\u2713 Status bar active in Claude Code" : "Not configured yet";
            lblClaudeState.ForeColor = claudeOn ? Color.FromArgb(110, 228, 158) : TextMuted;

            bool codexOn = ThemeManager.IsCodexStatusBarConfigured();
            lblCodexState.Text = codexOn ? "\u2713 TUI status bar active in Codex" : "Not configured yet";
            lblCodexState.ForeColor = codexOn ? Color.FromArgb(110, 228, 158) : TextMuted;
        }

        private void CopyAndToast(string text, string toastMsg)
        {
            try
            {
                Clipboard.SetText(text);
                ShowToast(toastMsg, false);
            }
            catch (Exception ex)
            {
                ShowToast("Could not copy to clipboard: " + ex.Message, true);
            }
        }

        private void ShowToast(string msg, bool isError)
        {
            lblToast.Text = msg;
            lblToast.ForeColor = isError
                ? Color.FromArgb(255, 112, 112)
                : Color.FromArgb(118, 232, 168);
        }
    }
}

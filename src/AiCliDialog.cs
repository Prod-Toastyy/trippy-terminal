using System;
using System.Drawing;
using System.Windows.Forms;

namespace TrippyTerminal
{
    public class AiCliDialog : Form
    {
        private readonly ThemeInfo selectedTheme;
        private Label lblClaudeState;
        private Label lblAgyState;
        private Label lblCodexState;
        private Label lblToast;

        public AiCliDialog(ThemeInfo theme)
        {
            this.selectedTheme = theme;
            this.AutoScaleMode = AutoScaleMode.None;
            this.Text = "ai_cli_status_bar_setup";
            this.ClientSize = UiTheme.Sz(640, 578);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = UiTheme.Bg;
            this.ForeColor = UiTheme.TextPrimary;
            this.Font = UiTheme.Mono(8.4f);
            this.Icon = UiTheme.CreateAppIcon();

            BuildUi();
            RefreshStates();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UiTheme.EnableDarkTitleBar(this.Handle);
        }

        private void BuildUi()
        {
            Panel hdr = UiTheme.CreateLofiHeader(640, ":: ai_cli_setup  [" + selectedTheme.Id + "]",
                "// shaders already run in all clis; wire up stylized status bar below");
            this.Controls.Add(hdr);

            int y = 72;

            // 1. Claude Code
            Panel pClaude = UiTheme.CreateCard(20, y, 600, 78);
            AddCardText(pClaude, "claude_code  (claude)", "auto-patches ~/.claude/settings.json directly", 336);
            lblClaudeState = new Label();
            lblClaudeState.Location = UiTheme.Pt(14, 52);
            lblClaudeState.Size = UiTheme.Sz(330, 18);
            lblClaudeState.Font = UiTheme.Mono(7.8f);
            pClaude.Controls.Add(lblClaudeState);

            Button btnClaudeOn = UiTheme.CreateButton("enable_auto", 362, 22, 124, 34, UiTheme.LofiMint, Color.FromArgb(16, 20, 24), false);
            btnClaudeOn.Font = UiTheme.Mono(8.0f, FontStyle.Bold);
            btnClaudeOn.Click += delegate
            {
                try
                {
                    ThemeManager.EnableClaudeStatuslineForTheme(selectedTheme);
                    ThemeManager.SetStylizedStatusBarEnabled(true);
                    RefreshStates();
                    ShowToast("[ok] enabled stylized status bar in claude code!", false);
                }
                catch (Exception ex) { ShowToast("[err] " + ex.Message, true); }
            };
            pClaude.Controls.Add(btnClaudeOn);

            Button btnClaudeOff = UiTheme.CreateButton("disable", 494, 22, 92, 34, UiTheme.SurfaceAlt, UiTheme.TextPrimary, true);
            btnClaudeOff.Font = UiTheme.Mono(8.0f, FontStyle.Bold);
            btnClaudeOff.Click += delegate
            {
                try
                {
                    ThemeManager.RemoveClaudeStatusline();
                    RefreshStates();
                    ShowToast("[ok] disabled custom statusLine in claude code.", false);
                }
                catch (Exception ex) { ShowToast("[err] " + ex.Message, true); }
            };
            pClaude.Controls.Add(btnClaudeOff);
            this.Controls.Add(pClaude);
            y += 88;

            // 2. Antigravity / Gemini CLI (agy) — 1-click Auto + /statusline copy
            Panel pAgy = UiTheme.CreateCard(20, y, 600, 78);
            AddCardText(pAgy, "antigravity / gemini_cli  (agy)", "auto-patches ~/.gemini/antigravity-cli/settings.json", 336);
            lblAgyState = new Label();
            lblAgyState.Location = UiTheme.Pt(14, 52);
            lblAgyState.Size = UiTheme.Sz(330, 18);
            lblAgyState.Font = UiTheme.Mono(7.8f);
            pAgy.Controls.Add(lblAgyState);

            Button btnAgyOn = UiTheme.CreateButton("enable_auto", 362, 22, 124, 34, UiTheme.LofiLilac, Color.FromArgb(18, 16, 28), false);
            btnAgyOn.Font = UiTheme.Mono(8.0f, FontStyle.Bold);
            btnAgyOn.Click += delegate
            {
                try
                {
                    ThemeManager.EnableAgyCliStatuslineForTheme(selectedTheme);
                    ThemeManager.SetStylizedStatusBarEnabled(true);
                    RefreshStates();
                    ShowToast("[ok] enabled live-synced status bar in agy / gemini cli!", false);
                }
                catch (Exception ex) { ShowToast("[err] " + ex.Message, true); }
            };
            pAgy.Controls.Add(btnAgyOn);

            Button btnAgyCopy = UiTheme.CreateButton("copy_cmd", 494, 22, 92, 34, UiTheme.SurfaceAlt, UiTheme.TextPrimary, true);
            btnAgyCopy.Font = UiTheme.Mono(8.0f, FontStyle.Bold);
            btnAgyCopy.Click += delegate
            {
                string slashCmd = ThemeManager.GetAgyStatuslineSlashCommand(selectedTheme);
                CopyAndToast(slashCmd, "[ok] copied /statusline command!");
            };
            pAgy.Controls.Add(btnAgyCopy);
            this.Controls.Add(pAgy);
            y += 88;

            // 3. Gemini CLI
            Panel pGemini = UiTheme.CreateCard(20, y, 600, 68);
            AddCardText(pGemini, "gemini_cli  (gemini)", "copies a setup prompt to paste into gemini cli", 380);
            Button btnGeminiCopy = UiTheme.CreateButton("copy_setup_prompt", 408, 17, 178, 34, UiTheme.LofiSky, Color.FromArgb(16, 18, 28), false);
            btnGeminiCopy.Font = UiTheme.Mono(8.0f, FontStyle.Bold);
            btnGeminiCopy.Click += delegate
            {
                string prompt = ThemeManager.GetAiCliSetupPrompt("Gemini CLI", selectedTheme);
                CopyAndToast(prompt, "[ok] copied gemini cli prompt — paste into gemini!");
            };
            pGemini.Controls.Add(btnGeminiCopy);
            this.Controls.Add(pGemini);
            y += 78;

            // 4. ChatGPT / Codex CLI
            Panel pCodex = UiTheme.CreateCard(20, y, 600, 78);
            AddCardText(pCodex, "chatgpt / codex_cli  (codex)", "enables built-in tui bar in ~/.codex/config.toml", 336);
            lblCodexState = new Label();
            lblCodexState.Location = UiTheme.Pt(14, 52);
            lblCodexState.Size = UiTheme.Sz(330, 18);
            lblCodexState.Font = UiTheme.Mono(7.8f);
            pCodex.Controls.Add(lblCodexState);

            Button btnCodexAuto = UiTheme.CreateButton("enable_bar", 362, 22, 108, 34, UiTheme.LofiPeach, Color.FromArgb(20, 16, 24), false);
            btnCodexAuto.Font = UiTheme.Mono(8.0f, FontStyle.Bold);
            btnCodexAuto.Click += delegate
            {
                try
                {
                    ThemeManager.EnableCodexStatusBar();
                    RefreshStates();
                    ShowToast("[ok] enabled tui status bar in ~/.codex/config.toml!", false);
                }
                catch (Exception ex) { ShowToast("[err] " + ex.Message, true); }
            };
            pCodex.Controls.Add(btnCodexAuto);

            Button btnCodexPrompt = UiTheme.CreateButton("copy_prompt", 478, 22, 108, 34, UiTheme.SurfaceAlt, UiTheme.TextPrimary, true);
            btnCodexPrompt.Font = UiTheme.Mono(8.0f, FontStyle.Bold);
            btnCodexPrompt.Click += delegate
            {
                string prompt = ThemeManager.GetAiCliSetupPrompt("ChatGPT / Codex CLI", selectedTheme);
                CopyAndToast(prompt, "[ok] copied codex prompt — paste into codex!");
            };
            pCodex.Controls.Add(btnCodexPrompt);
            this.Controls.Add(pCodex);
            y += 88;

            // 5. Any Other AI CLI
            Panel pOther = UiTheme.CreateCard(20, y, 600, 68);
            AddCardText(pOther, "any_other_cli  (cursor, aider, opencode...)", "universal setup prompt with exact statusline path", 374);
            Button btnOtherCopy = UiTheme.CreateButton("copy_universal", 408, 17, 178, 34, UiTheme.SurfaceAlt, UiTheme.LofiMint, true);
            btnOtherCopy.Font = UiTheme.Mono(8.0f, FontStyle.Bold);
            btnOtherCopy.Click += delegate
            {
                string prompt = ThemeManager.GetAiCliSetupPrompt("this AI CLI", selectedTheme);
                CopyAndToast(prompt, "[ok] copied universal prompt to clipboard!");
            };
            pOther.Controls.Add(btnOtherCopy);
            this.Controls.Add(pOther);
            y += 82;

            // Toast + Close
            lblToast = new Label();
            lblToast.Location = UiTheme.Pt(20, y + 6);
            lblToast.Size = UiTheme.Sz(480, 26);
            lblToast.ForeColor = UiTheme.TextMuted;
            lblToast.Font = UiTheme.Mono(7.9f);
            lblToast.Text = "[>>] tip: run 'trippy bar on' or 'trippy bar off' anytime.";
            this.Controls.Add(lblToast);

            Button btnClose = UiTheme.CreateButton("close", 516, y, 104, 34, UiTheme.Surface, UiTheme.TextPrimary, true);
            btnClose.Font = UiTheme.Mono(8.5f, FontStyle.Bold);
            btnClose.Click += delegate { this.Close(); };
            this.Controls.Add(btnClose);
        }

        private void AddCardText(Panel card, string title, string subtitle, int textWidth)
        {
            Label lt = new Label();
            lt.Text = title;
            lt.Location = UiTheme.Pt(14, 10);
            lt.Size = UiTheme.Sz(textWidth, 20);
            lt.Font = UiTheme.Mono(8.8f, FontStyle.Bold);
            lt.ForeColor = UiTheme.TextPrimary;
            card.Controls.Add(lt);

            Label ls = new Label();
            ls.Text = subtitle;
            ls.Location = UiTheme.Pt(14, 31);
            ls.Size = UiTheme.Sz(textWidth, 18);
            ls.Font = UiTheme.Mono(7.7f);
            ls.ForeColor = UiTheme.TextMuted;
            card.Controls.Add(ls);
        }

        private void RefreshStates()
        {
            bool claudeOn = ThemeManager.IsClaudeStatuslineConfigured();
            lblClaudeState.Text = claudeOn ? "[ok] live status_bar active in claude" : "[--] not configured yet";
            lblClaudeState.ForeColor = claudeOn ? UiTheme.LofiMint : UiTheme.TextDim;

            bool agyOn = ThemeManager.IsAgyCliStatuslineConfigured();
            lblAgyState.Text = agyOn ? "[ok] live status_bar active in agy/gemini" : "[--] not configured yet";
            lblAgyState.ForeColor = agyOn ? UiTheme.LofiMint : UiTheme.TextDim;

            bool codexOn = ThemeManager.IsCodexStatusBarConfigured();
            lblCodexState.Text = codexOn ? "[ok] tui status_line active in codex" : "[--] not configured yet";
            lblCodexState.ForeColor = codexOn ? UiTheme.LofiMint : UiTheme.TextDim;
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
                ShowToast("[err] clipboard failed: " + ex.Message, true);
            }
        }

        private void ShowToast(string msg, bool isError)
        {
            lblToast.Text = msg;
            lblToast.ForeColor = isError ? UiTheme.LofiRose : UiTheme.LofiMint;
        }
    }
}

using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace TrippyTerminalSetup
{
    public class SetupForm : Form
    {
        private const string AppVersion = "2.4.0";
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
        private static extern int AddFontResourceW(string lpszFilename);

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        private TextBox txtInstallDir;
        private Button btnBrowse;
        private Label lblFontPrereq;
        private Label lblWtPrereq;
        private Label lblNodePrereq;
        private CheckBox chkPathCli;
        private CheckBox chkStartMenu;
        private CheckBox chkDesktop;
        private CheckBox chkStylizedBar;
        private ProgressBar progressBar;
        private Label lblStatus;
        private Button btnInstall;
        private Button btnCancel;

        private bool installedDone;
        private string installedExePath;

        private static readonly Color BgDark = Color.FromArgb(16, 18, 28);
        private static readonly Color SurfaceDark = Color.FromArgb(26, 30, 44);
        private static readonly Color BorderSubtle = Color.FromArgb(52, 58, 82);
        private static readonly Color TextPrimary = Color.FromArgb(240, 243, 250);
        private static readonly Color TextMuted = Color.FromArgb(156, 165, 190);
        private static readonly Color AccentPurple = Color.FromArgb(136, 72, 245);

        [STAThread]
        public static void Main()
        {
            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SetupForm());
        }

        public SetupForm()
        {
            this.Text = "Trippy Terminal Setup";
            this.ClientSize = new Size(520, 488);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = BgDark;
            this.ForeColor = TextPrimary;
            this.Font = new Font("Segoe UI", 9.5f);
            this.Icon = CreateSetupIcon();

            BuildUi();
            CheckPrerequisites();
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

        private static Icon CreateSetupIcon()
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (LinearGradientBrush bg = new LinearGradientBrush(new Rectangle(0, 0, 32, 32),
                    Color.FromArgb(148, 45, 255), Color.FromArgb(12, 215, 232), 45f))
                {
                    g.FillEllipse(bg, 1, 1, 30, 30);
                }
                using (SolidBrush inner = new SolidBrush(Color.FromArgb(16, 18, 28)))
                    g.FillEllipse(inner, 4, 4, 24, 24);
                using (Pen p = new Pen(Color.FromArgb(88, 242, 198), 2.4f))
                {
                    g.DrawLine(p, 9, 12, 15, 16);
                    g.DrawLine(p, 15, 16, 9, 20);
                    g.DrawLine(p, 16, 20, 23, 20);
                }
                return Icon.FromHandle(bmp.GetHicon());
            }
        }

        private void BuildUi()
        {
            // Gradient Header Banner
            Panel banner = new Panel();
            banner.Location = new Point(0, 0);
            banner.Size = new Size(520, 82);
            banner.Paint += delegate(object s, PaintEventArgs e)
            {
                Rectangle r = new Rectangle(0, 0, banner.Width, banner.Height);
                using (LinearGradientBrush bg = new LinearGradientBrush(r, Color.FromArgb(42, 16, 84), Color.FromArgb(12, 58, 84), 25f))
                    e.Graphics.FillRectangle(bg, r);
                using (Font fTitle = new Font("Segoe UI Semibold", 15f))
                using (SolidBrush bWhite = new SolidBrush(Color.White))
                    e.Graphics.DrawString("Trippy Terminal Setup", fTitle, bWhite, 22, 16);
                using (Font fSub = new Font("Segoe UI", 9f))
                using (SolidBrush bSub = new SolidBrush(Color.FromArgb(205, 218, 242)))
                    e.Graphics.DrawString("Version " + AppVersion + "   \u2022   12 Animated Windows Terminal Themes   \u2022   by: toastyy", fSub, bSub, 24, 48);
                using (Pen p = new Pen(BorderSubtle, 1f))
                    e.Graphics.DrawLine(p, 0, banner.Height - 1, banner.Width, banner.Height - 1);
            };
            this.Controls.Add(banner);

            // Install Location
            Label lblLoc = new Label();
            lblLoc.Text = "Install Location";
            lblLoc.Location = new Point(22, 98);
            lblLoc.Size = new Size(200, 20);
            lblLoc.ForeColor = TextMuted;
            lblLoc.Font = new Font("Segoe UI Semibold", 9f);
            this.Controls.Add(lblLoc);

            string defaultDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                @"Programs\trippy-terminal");

            txtInstallDir = new TextBox();
            txtInstallDir.Text = defaultDir;
            txtInstallDir.Location = new Point(22, 122);
            txtInstallDir.Size = new Size(382, 28);
            txtInstallDir.BackColor = SurfaceDark;
            txtInstallDir.ForeColor = TextPrimary;
            txtInstallDir.BorderStyle = BorderStyle.FixedSingle;
            txtInstallDir.Font = new Font("Segoe UI", 9.5f);
            this.Controls.Add(txtInstallDir);

            btnBrowse = new Button();
            btnBrowse.Text = "Browse...";
            btnBrowse.Location = new Point(412, 121);
            btnBrowse.Size = new Size(86, 27);
            btnBrowse.FlatStyle = FlatStyle.Flat;
            btnBrowse.FlatAppearance.BorderColor = BorderSubtle;
            btnBrowse.BackColor = SurfaceDark;
            btnBrowse.ForeColor = TextPrimary;
            btnBrowse.Cursor = Cursors.Hand;
            btnBrowse.Click += BtnBrowse_Click;
            this.Controls.Add(btnBrowse);

            // Prerequisites Box
            Panel prereqCard = new Panel();
            prereqCard.Location = new Point(22, 164);
            prereqCard.Size = new Size(476, 98);
            prereqCard.BackColor = SurfaceDark;
            prereqCard.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(BorderSubtle, 1f))
                    e.Graphics.DrawRectangle(p, 0, 0, prereqCard.Width - 1, prereqCard.Height - 1);
            };
            this.Controls.Add(prereqCard);

            Label lblPreTitle = new Label();
            lblPreTitle.Text = "Prerequisites (checked automatically)";
            lblPreTitle.Location = new Point(12, 8);
            lblPreTitle.Size = new Size(350, 18);
            lblPreTitle.ForeColor = TextMuted;
            lblPreTitle.Font = new Font("Segoe UI Semibold", 8.5f);
            prereqCard.Controls.Add(lblPreTitle);

            lblFontPrereq = new Label();
            lblFontPrereq.Location = new Point(14, 30);
            lblFontPrereq.Size = new Size(448, 20);
            lblFontPrereq.Font = new Font("Segoe UI", 8.8f);
            prereqCard.Controls.Add(lblFontPrereq);

            lblNodePrereq = new Label();
            lblNodePrereq.Location = new Point(14, 51);
            lblNodePrereq.Size = new Size(448, 20);
            lblNodePrereq.Font = new Font("Segoe UI", 8.8f);
            prereqCard.Controls.Add(lblNodePrereq);

            lblWtPrereq = new Label();
            lblWtPrereq.Location = new Point(14, 72);
            lblWtPrereq.Size = new Size(448, 20);
            lblWtPrereq.Font = new Font("Segoe UI", 8.8f);
            prereqCard.Controls.Add(lblWtPrereq);

            // Options
            Label lblOpts = new Label();
            lblOpts.Text = "Install Options";
            lblOpts.Location = new Point(22, 274);
            lblOpts.Size = new Size(200, 20);
            lblOpts.ForeColor = TextMuted;
            lblOpts.Font = new Font("Segoe UI Semibold", 9f);
            this.Controls.Add(lblOpts);

            chkPathCli = CreateCheck("Add 'trippy' terminal command & User PATH", 22, 298, 460, true);
            chkStartMenu = CreateCheck("Create Start Menu shortcut & Windows Apps entry", 22, 322, 460, true);
            chkDesktop = CreateCheck("Create Desktop shortcut", 22, 346, 220, false);
            chkStylizedBar = CreateCheck("Enable Stylized Status Bar (Claude / agy \u2014 optional)", 22, 370, 460, true);
            chkStylizedBar.ForeColor = Color.FromArgb(196, 218, 255);
            this.Controls.Add(chkPathCli);
            this.Controls.Add(chkStartMenu);
            this.Controls.Add(chkDesktop);
            this.Controls.Add(chkStylizedBar);

            // Progress Bar + Status
            progressBar = new ProgressBar();
            progressBar.Location = new Point(22, 404);
            progressBar.Size = new Size(476, 12);
            progressBar.Style = ProgressBarStyle.Continuous;
            progressBar.Minimum = 0;
            progressBar.Maximum = 100;
            this.Controls.Add(progressBar);

            lblStatus = new Label();
            lblStatus.Location = new Point(22, 420);
            lblStatus.Size = new Size(476, 20);
            lblStatus.ForeColor = TextMuted;
            lblStatus.Font = new Font("Segoe UI", 8.5f);
            lblStatus.Text = "Ready to install. No admin privileges required.";
            this.Controls.Add(lblStatus);

            // Bottom Buttons
            btnInstall = new Button();
            btnInstall.Text = "Install";
            btnInstall.Location = new Point(268, 444);
            btnInstall.Size = new Size(134, 34);
            btnInstall.FlatStyle = FlatStyle.Flat;
            btnInstall.FlatAppearance.BorderSize = 0;
            btnInstall.BackColor = AccentPurple;
            btnInstall.ForeColor = Color.White;
            btnInstall.Font = new Font("Segoe UI Semibold", 10f);
            btnInstall.Cursor = Cursors.Hand;
            btnInstall.Click += BtnInstall_Click;
            this.Controls.Add(btnInstall);

            btnCancel = new Button();
            btnCancel.Text = "Cancel";
            btnCancel.Location = new Point(410, 444);
            btnCancel.Size = new Size(88, 34);
            btnCancel.FlatStyle = FlatStyle.Flat;
            btnCancel.FlatAppearance.BorderColor = BorderSubtle;
            btnCancel.BackColor = SurfaceDark;
            btnCancel.ForeColor = TextPrimary;
            btnCancel.Cursor = Cursors.Hand;
            btnCancel.Click += delegate { this.Close(); };
            this.Controls.Add(btnCancel);
        }

        private CheckBox CreateCheck(string text, int x, int y, int width, bool isChecked)
        {
            CheckBox cb = new CheckBox();
            cb.Text = text;
            cb.Location = new Point(x, y);
            cb.Size = new Size(width, 22);
            cb.Checked = isChecked;
            cb.ForeColor = TextPrimary;
            cb.BackColor = BgDark;
            cb.Font = new Font("Segoe UI", 9f);
            return cb;
        }

        private void CheckPrerequisites()
        {
            bool hasFont = IsNerdFontInstalled();
            lblFontPrereq.Text = hasFont
                ? "\u2713  JetBrainsMono Nerd Font (Required): Already installed"
                : "\u2B07  JetBrainsMono Nerd Font (Required): Will auto-install during setup";
            lblFontPrereq.ForeColor = hasFont ? Color.FromArgb(110, 228, 158) : Color.FromArgb(255, 198, 92);

            bool hasNode = IsNodeInstalled();
            lblNodePrereq.Text = hasNode
                ? "\u2713  Node.js (for Stylized Status Bar): Already installed"
                : "\u2B07  Node.js (for Stylized Status Bar): Portable LTS will auto-install if enabled";
            lblNodePrereq.ForeColor = hasNode ? Color.FromArgb(110, 228, 158) : Color.FromArgb(255, 198, 92);

            bool hasWt = FindWindowsTerminalSettings() != null;
            lblWtPrereq.Text = hasWt
                ? "\u2713  Windows Terminal: Detected"
                : "\u26A0  Windows Terminal: Not detected yet (install from Microsoft Store)";
            lblWtPrereq.ForeColor = hasWt ? Color.FromArgb(110, 228, 158) : Color.FromArgb(255, 165, 105);
        }

        private void BtnBrowse_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                fbd.Description = "Choose where to install Trippy Terminal";
                if (Directory.Exists(txtInstallDir.Text))
                {
                    fbd.SelectedPath = txtInstallDir.Text;
                }
                if (fbd.ShowDialog() == DialogResult.OK)
                {
                    string chosen = fbd.SelectedPath;
                    if (!chosen.EndsWith("trippy-terminal", StringComparison.OrdinalIgnoreCase))
                    {
                        chosen = Path.Combine(chosen, "trippy-terminal");
                    }
                    txtInstallDir.Text = chosen;
                }
            }
        }

        private void BtnInstall_Click(object sender, EventArgs e)
        {
            if (installedDone)
            {
                try
                {
                    if (!string.IsNullOrEmpty(installedExePath) && File.Exists(installedExePath))
                    {
                        Process.Start(installedExePath);
                    }
                }
                catch { }
                this.Close();
                return;
            }

            string targetDir = txtInstallDir.Text.Trim();
            if (string.IsNullOrWhiteSpace(targetDir))
            {
                MessageBox.Show("Please select a valid install folder.", "Trippy Terminal Setup", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            bool doPathCli = chkPathCli.Checked;
            bool doStartMenu = chkStartMenu.Checked;
            bool doDesktop = chkDesktop.Checked;
            bool doStylizedBar = chkStylizedBar.Checked;

            btnInstall.Enabled = false;
            btnBrowse.Enabled = false;
            txtInstallDir.Enabled = false;
            chkPathCli.Enabled = false;
            chkStartMenu.Enabled = false;
            chkDesktop.Enabled = false;
            chkStylizedBar.Enabled = false;

            Thread worker = new Thread(delegate()
            {
                try
                {
                    RunInstall(targetDir, doPathCli, doStartMenu, doDesktop, doStylizedBar);
                    this.BeginInvoke((Action)delegate
                    {
                        installedDone = true;
                        progressBar.Value = 100;
                        lblStatus.Text = "Installed successfully! Ready to launch.";
                        lblStatus.ForeColor = Color.FromArgb(115, 232, 162);
                        btnInstall.Text = "Launch App";
                        btnInstall.BackColor = Color.FromArgb(24, 178, 102);
                        btnInstall.Enabled = true;
                        btnCancel.Text = "Close";
                        CheckPrerequisites();
                    });
                }
                catch (Exception ex)
                {
                    this.BeginInvoke((Action)delegate
                    {
                        lblStatus.Text = "Install error: " + ex.Message;
                        lblStatus.ForeColor = Color.FromArgb(255, 110, 110);
                        btnInstall.Enabled = true;
                        btnBrowse.Enabled = true;
                        txtInstallDir.Enabled = true;
                        chkPathCli.Enabled = true;
                        chkStartMenu.Enabled = true;
                        chkDesktop.Enabled = true;
                        chkStylizedBar.Enabled = true;
                    });
                }
            });
            worker.IsBackground = true;
            worker.Start();
        }

        private void Report(int pct, string msg)
        {
            this.BeginInvoke((Action)delegate
            {
                progressBar.Value = Math.Max(0, Math.Min(100, pct));
                lblStatus.Text = msg;
                lblStatus.ForeColor = TextMuted;
            });
        }

        private void RunInstall(string targetDir, bool addPathCli, bool addStartMenu, bool addDesktop, bool stylizedBar)
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2

            // 1. Prerequisite: JetBrainsMono Nerd Font
            if (!IsNerdFontInstalled())
            {
                Report(12, "Installing required prerequisite: JetBrainsMono Nerd Font...");
                InstallJetBrainsMonoNerdFont();
            }
            Report(38, "Prerequisite JetBrainsMono Nerd Font ready.");

            // 2. Optional prerequisite: Node.js LTS if Stylized Status Bar is enabled and missing
            if (stylizedBar && !IsNodeInstalled())
            {
                Report(45, "Installing portable Node.js LTS for Stylized Status Bar...");
                InstallPortableNodeJs();
            }

            // 3. Extract trippy-terminal.exe to chosen install location
            Report(62, "Extracting trippy-terminal.exe to " + targetDir + "...");
            Directory.CreateDirectory(targetDir);
            string exeDest = Path.Combine(targetDir, "trippy-terminal.exe");
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("trippy-terminal.exe"))
            {
                if (s == null) throw new Exception("Embedded trippy-terminal.exe payload missing.");
                using (FileStream fs = new FileStream(exeDest, FileMode.Create, FileAccess.Write))
                {
                    s.CopyTo(fs);
                }
            }
            installedExePath = exeDest;

            // Write clean uninstall.ps1 right inside the install folder
            string uninstallScript = Path.Combine(targetDir, "uninstall.ps1");
            WriteUninstallScript(uninstallScript, targetDir);

            // 4. Extract built-in shaders & save stylized bar preference
            Report(74, "Setting up shaders, statuslines, and preferences...");
            SaveStylizedBarPreference(stylizedBar);
            RunExeSilent(exeDest, "--reinstall-assets");

            // 5. Add to PATH & install `trippy` PowerShell command pointing to exact chosen folder
            if (addPathCli)
            {
                Report(84, "Adding to User PATH and PowerShell 'trippy' command...");
                AddToUserPath(targetDir);
                InstallPowerShellCliWrapper(exeDest);
            }

            // 6. Shortcuts & Windows Installed Apps registration
            if (addStartMenu)
            {
                Report(92, "Creating Start Menu shortcut & Windows Apps entry...");
                string startMenu = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Start Menu\Programs");
                CreateShortcut(Path.Combine(startMenu, "Trippy Terminal.lnk"), exeDest, targetDir, "Trippy Terminal Theme Switcher");
                RegisterWindowsUninstallEntry(targetDir, exeDest, uninstallScript);
            }

            if (addDesktop)
            {
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                CreateShortcut(Path.Combine(desktop, "Trippy Terminal.lnk"), exeDest, targetDir, "Trippy Terminal Theme Switcher");
            }

            Report(100, "Done!");
        }

        private static bool IsNerdFontInstalled()
        {
            try
            {
                string localFonts = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Windows\Fonts");
                if (Directory.Exists(localFonts) && Directory.GetFiles(localFonts, "JetBrainsMono*NerdFont*.ttf").Length > 0) return true;
                string sysFonts = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
                if (Directory.Exists(sysFonts) && Directory.GetFiles(sysFonts, "JetBrainsMono*NerdFont*.ttf").Length > 0) return true;
                using (InstalledFontCollection ifc = new InstalledFontCollection())
                {
                    foreach (FontFamily ff in ifc.Families)
                    {
                        if (ff.Name.IndexOf("JetBrainsMono", StringComparison.OrdinalIgnoreCase) >= 0 &&
                            ff.Name.IndexOf("Nerd", StringComparison.OrdinalIgnoreCase) >= 0)
                            return true;
                    }
                }
            }
            catch { }
            return false;
        }

        private static bool IsNodeInstalled()
        {
            string pathEnv = Environment.GetEnvironmentVariable("Path") ?? "";
            string userPath = Environment.GetEnvironmentVariable("Path", EnvironmentVariableTarget.User) ?? "";
            string combined = pathEnv + ";" + userPath;
            foreach (string dir in combined.Split(';'))
            {
                if (string.IsNullOrWhiteSpace(dir)) continue;
                try
                {
                    if (File.Exists(Path.Combine(dir.Trim(), "node.exe"))) return true;
                }
                catch { }
            }
            string portable = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\nodejs\node.exe");
            return File.Exists(portable);
        }

        private static string FindWindowsTerminalSettings()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string[] paths = new string[]
            {
                Path.Combine(local, @"Packages\Microsoft.WindowsTerminal_8wekyb3d8bbwe\LocalState\settings.json"),
                Path.Combine(local, @"Packages\Microsoft.WindowsTerminalPreview_8wekyb3d8bbwe\LocalState\settings.json"),
                Path.Combine(local, @"Microsoft\Windows Terminal\settings.json")
            };
            foreach (string p in paths) if (File.Exists(p)) return p;
            return null;
        }

        private void InstallJetBrainsMonoNerdFont()
        {
            string fontDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Windows\Fonts");
            Directory.CreateDirectory(fontDir);
            string zip = Path.Combine(Path.GetTempPath(), "JetBrainsMonoNF.zip");
            string tmp = Path.Combine(Path.GetTempPath(), "JetBrainsMonoNF-extract");
            try
            {
                if (File.Exists(zip)) File.Delete(zip);
                if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
                using (WebClient wc = new WebClient())
                {
                    wc.Headers.Add("User-Agent", "TrippyTerminalSetup/" + AppVersion);
                    wc.DownloadFile("https://github.com/ryanoasis/nerd-fonts/releases/latest/download/JetBrainsMono.zip", zip);
                }
                Report(26, "Extracting JetBrainsMono Nerd Font...");
                ZipFile.ExtractToDirectory(zip, tmp);
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts"))
                {
                    foreach (string ttf in Directory.GetFiles(tmp, "*.ttf", SearchOption.AllDirectories))
                    {
                        string dest = Path.Combine(fontDir, Path.GetFileName(ttf));
                        File.Copy(ttf, dest, true);
                        if (key != null) key.SetValue(Path.GetFileNameWithoutExtension(ttf) + " (TrueType)", dest, RegistryValueKind.String);
                        try { AddFontResourceW(dest); } catch { }
                    }
                }
            }
            finally
            {
                try { if (File.Exists(zip)) File.Delete(zip); } catch { }
                try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch { }
            }
        }

        private void InstallPortableNodeJs()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string nodeDir = Path.Combine(local, @"Programs\nodejs");
            string zip = Path.Combine(Path.GetTempPath(), "node-lts-win-x64.zip");
            string tmp = Path.Combine(Path.GetTempPath(), "node-lts-extract");
            try
            {
                string ltsVer = "v22.14.0";
                using (WebClient wc = new WebClient())
                {
                    wc.Headers.Add("User-Agent", "TrippyTerminalSetup/" + AppVersion);
                    string json = wc.DownloadString("https://nodejs.org/dist/index.json");
                    Match m = Regex.Match(json, @"""version""\s*:\s*""(v\d+\.\d+\.\d+)""[^}]*""lts""\s*:\s*""[^""]+""");
                    if (m.Success) ltsVer = m.Groups[1].Value;
                    wc.DownloadFile("https://nodejs.org/dist/" + ltsVer + "/node-" + ltsVer + "-win-x64.zip", zip);
                }
                if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
                ZipFile.ExtractToDirectory(zip, tmp);
                string[] dirs = Directory.GetDirectories(tmp);
                if (dirs.Length > 0)
                {
                    Directory.CreateDirectory(Path.Combine(local, "Programs"));
                    if (Directory.Exists(nodeDir)) Directory.Delete(nodeDir, true);
                    Directory.Move(dirs[0], nodeDir);
                    AddToUserPath(nodeDir);
                }
            }
            finally
            {
                try { if (File.Exists(zip)) File.Delete(zip); } catch { }
                try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch { }
            }
        }

        private static void SaveStylizedBarPreference(bool enabled)
        {
            string stateDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".trippy-terminal");
            Directory.CreateDirectory(stateDir);
            string statePath = Path.Combine(stateDir, "state.json");
            if (File.Exists(statePath))
            {
                string raw = File.ReadAllText(statePath, Utf8NoBom);
                if (raw.IndexOf("\"stylizedStatusBar\"", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    raw = Regex.Replace(raw, @"""stylizedStatusBar""\s*:\s*(true|false)", "\"stylizedStatusBar\": " + (enabled ? "true" : "false"));
                    File.WriteAllText(statePath, raw, Utf8NoBom);
                    return;
                }
            }
            string json = "{\n  \"stylizedStatusBar\": " + (enabled ? "true" : "false") + "\n}\n";
            File.WriteAllText(statePath, json, Utf8NoBom);
        }

        private static void RunExeSilent(string exePath, string args)
        {
            ProcessStartInfo psi = new ProcessStartInfo(exePath, args);
            psi.CreateNoWindow = true;
            psi.UseShellExecute = false;
            using (Process p = Process.Start(psi))
            {
                if (p != null) p.WaitForExit(10000);
            }
        }

        private static void AddToUserPath(string dir)
        {
            string current = Environment.GetEnvironmentVariable("Path", EnvironmentVariableTarget.User) ?? "";
            string[] parts = current.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string p in parts)
            {
                if (p.Trim().Equals(dir.Trim(), StringComparison.OrdinalIgnoreCase)) return;
            }
            string updated = string.IsNullOrEmpty(current) ? dir : (current.TrimEnd(';') + ";" + dir);
            Environment.SetEnvironmentVariable("Path", updated, EnvironmentVariableTarget.User);
        }

        private static void InstallPowerShellCliWrapper(string exePath)
        {
            string escapedExe = exePath.Replace("'", "''");
            string cliBlock =
@"# --- TRIPPY-TERMINAL-CLI START ---
function trippy {
    param([Parameter(ValueFromRemainingArguments = $true)][string[]]$ArgsList)
    $exe = '" + escapedExe + @"'
    if (-not (Test-Path $exe)) {
        Write-Warning ""trippy-terminal.exe not found at $exe""
        return
    }
    if (-not $ArgsList -or $ArgsList.Count -eq 0 -or $ArgsList[0] -eq ""gui"") {
        Start-Process $exe
        return
    }
    $cmd = $ArgsList[0].ToLowerInvariant()
    if ($cmd -in @(""list"", ""-l"", ""--list"", ""status"", ""--status"", ""help"", ""-h"", ""--help"", ""bar"", ""--bar"", ""statusbar"", ""boxes"", ""--boxes"", ""textboxes"", ""version"", ""-v"", ""--version"", ""update"", ""--update"")) {
        $p = Start-Process -FilePath $exe -ArgumentList $ArgsList -NoNewWindow -Wait -PassThru
        return
    }
    $p = Start-Process -FilePath $exe -ArgumentList $ArgsList -NoNewWindow -Wait -PassThru
    if ($p.ExitCode -eq 0 -and (Test-Path $PROFILE)) {
        if ($cmd -in @(""default"", ""--default"", ""reset"")) {
            function global:prompt { ""PS $($executionContext.SessionState.Path.CurrentLocation)$('>' * ($nestedPromptLevel + 1)) "" }
        }
        . $PROFILE
    }
}
Set-Alias -Name trippy-theme -Value trippy -Scope Global -ErrorAction SilentlyContinue
# --- TRIPPY-TERMINAL-CLI END ---";

            string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            string[] profiles = new string[]
            {
                Path.Combine(docs, @"WindowsPowerShell\Microsoft.PowerShell_profile.ps1"),
                Path.Combine(docs, @"PowerShell\Microsoft.PowerShell_profile.ps1")
            };

            for (int i = 0; i < profiles.Length; i++)
            {
                string prof = profiles[i];
                if (i == 1 && !Directory.Exists(Path.GetDirectoryName(prof))) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(prof));
                string content = File.Exists(prof) ? File.ReadAllText(prof, Utf8NoBom) : "";
                if (Regex.IsMatch(content, @"(?s)# --- TRIPPY-TERMINAL-CLI START ---.*?# --- TRIPPY-TERMINAL-CLI END ---"))
                {
                    content = Regex.Replace(content, @"(?s)# --- TRIPPY-TERMINAL-CLI START ---.*?# --- TRIPPY-TERMINAL-CLI END ---", cliBlock);
                }
                else
                {
                    content = content.TrimEnd('\r', '\n');
                    if (content.Length > 0) content += "\n\n";
                    content += cliBlock + "\n";
                }
                File.WriteAllText(prof, content, Utf8NoBom);
            }
        }

        private static void CreateShortcut(string lnkPath, string targetPath, string workingDir, string description)
        {
            string ps = string.Format(
                "$s=(New-Object -ComObject WScript.Shell).CreateShortcut('{0}');$s.TargetPath='{1}';$s.WorkingDirectory='{2}';$s.Description='{3}';$s.Save()",
                lnkPath.Replace("'", "''"),
                targetPath.Replace("'", "''"),
                workingDir.Replace("'", "''"),
                description.Replace("'", "''"));
            ProcessStartInfo psi = new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -Command \"" + ps + "\"");
            psi.CreateNoWindow = true;
            psi.UseShellExecute = false;
            using (Process p = Process.Start(psi))
            {
                if (p != null) p.WaitForExit(6000);
            }
        }

        private static void WriteUninstallScript(string scriptPath, string installDir)
        {
            string content =
@"$ErrorActionPreference = 'SilentlyContinue'
$exe = Join-Path '" + installDir.Replace("'", "''") + @"' 'trippy-terminal.exe'
if (Test-Path $exe) { Start-Process -FilePath $exe -ArgumentList '--default' -NoNewWindow -Wait }
Remove-Item ""$env:APPDATA\Microsoft\Windows\Start Menu\Programs\Trippy Terminal.lnk"" -Force
Remove-Item ""$([Environment]::GetFolderPath('Desktop'))\Trippy Terminal.lnk"" -Force
Remove-Item 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\TrippyTerminal' -Recurse -Force
$docs = [Environment]::GetFolderPath('MyDocuments')
foreach ($prof in @(""$docs\WindowsPowerShell\Microsoft.PowerShell_profile.ps1"", ""$docs\PowerShell\Microsoft.PowerShell_profile.ps1"")) {
    if (Test-Path $prof) {
        $c = Get-Content $prof -Raw
        $c = [regex]::Replace($c, '(?s)\r?\n?# --- TRIPPY-TERMINAL-CLI START ---.*?# --- TRIPPY-TERMINAL-CLI END ---\r?\n?', ""`n"")
        [System.IO.File]::WriteAllText($prof, $c.TrimEnd() + ""`n"", (New-Object System.Text.UTF8Encoding($false)))
    }
}
$up = [Environment]::GetEnvironmentVariable('Path', 'User')
if ($up) {
    $parts = $up.Split(';') | Where-Object { $_ -and ($_.Trim() -ne '" + installDir.Replace("'", "''") + @"') }
    [Environment]::SetEnvironmentVariable('Path', ($parts -join ';'), 'User')
}
Write-Host 'Trippy Terminal uninstalled! You can delete the install folder now.' -ForegroundColor Green
";
            File.WriteAllText(scriptPath, content, Utf8NoBom);
        }

        private static void RegisterWindowsUninstallEntry(string installDir, string exePath, string uninstallScript)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\TrippyTerminal"))
                {
                    if (key == null) return;
                    key.SetValue("DisplayName", "Trippy Terminal");
                    key.SetValue("DisplayVersion", AppVersion);
                    key.SetValue("Publisher", "toastyy");
                    key.SetValue("InstallLocation", installDir);
                    key.SetValue("DisplayIcon", exePath);
                    key.SetValue("UninstallString", "powershell.exe -NoProfile -ExecutionPolicy Bypass -File \"" + uninstallScript + "\"");
                    key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                }
            }
            catch { }
        }
    }
}

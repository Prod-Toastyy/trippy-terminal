using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TrippyTerminal
{
    public static class Program
    {
        [DllImport("kernel32.dll")]
        private static extern bool AttachConsole(int dwProcessId);

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        private const int ATTACH_PARENT_PROCESS = -1;

        [STAThread]
        public static int Main(string[] args)
        {
            bool skipAutoUpdate = false;
            if (args != null && args.Length > 0)
            {
                string cmd = args[0].Trim().ToLowerInvariant();
                if (cmd == "--no-update")
                {
                    skipAutoUpdate = true;
                }
                else if (cmd != "--gui" && cmd != "gui")
                {
                    AttachConsole(ATTACH_PARENT_PROCESS);
                    return RunCli(args);
                }
            }

            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm(skipAutoUpdate));
            return 0;
        }

        private static int RunCli(string[] args)
        {
            string cmd = args[0].Trim().ToLowerInvariant();
            try
            {
                if (cmd == "--help" || cmd == "-h" || cmd == "help")
                {
                    PrintHelp();
                    return 0;
                }

                if (cmd == "--list" || cmd == "-l" || cmd == "list")
                {
                    string active = ThemeManager.GetActiveThemeId();
                    List<ThemeInfo> themes = ThemeManager.GetThemes();
                    Console.WriteLine("Available themes (active: " + active + ", stylized bar: " + (ThemeManager.GetStylizedStatusBarEnabled() ? "ON" : "OFF") + "):");
                    foreach (ThemeInfo t in themes)
                    {
                        string mark = t.Id.Equals(active, StringComparison.OrdinalIgnoreCase) ? "*" : " ";
                        Console.WriteLine("  " + mark + " " + t.Id.PadRight(18) + " " + t.DisplayName + " - " + t.Description);
                    }
                    return 0;
                }

                if (cmd == "--version" || cmd == "-v" || cmd == "version")
                {
                    Console.WriteLine("Trippy Terminal v" + ThemeManager.AppVersion);
                    return 0;
                }

                if (cmd == "--update" || cmd == "update")
                {
                    Console.WriteLine("Checking GitHub Releases for updates (current: v" + ThemeManager.AppVersion + ")...");
                    UpdateCheckResult info = AutoUpdater.CheckForUpdate();
                    if (!info.Success)
                    {
                        Console.WriteLine("Update check failed: " + info.Error);
                        return 1;
                    }
                    if (!info.UpdateAvailable)
                    {
                        Console.WriteLine("Already up to date (v" + ThemeManager.AppVersion + ").");
                        return 0;
                    }
                    Console.WriteLine("Found " + info.LatestTag + "! Downloading and installing...");
                    AutoUpdater.DownloadAndScheduleSwap(info, false, delegate(string msg) { Console.WriteLine(msg); });
                    Console.WriteLine("Update scheduled! Restarting binary in background.");
                    return 0;
                }

                if (cmd == "--status" || cmd == "status")
                {
                    UserPreferences stPrefs = ThemeManager.GetPreferences();
                    Console.WriteLine("Version: v" + ThemeManager.AppVersion);
                    Console.WriteLine("Active theme: " + ThemeManager.GetActiveThemeId());
                    Console.WriteLine("Window opacity: " + stPrefs.WindowOpacity + "% (acrylic: " + (stPrefs.UseAcrylic ? "ON" : "OFF") + ")");
                    Console.WriteLine("Stylized status bar: " + (ThemeManager.GetStylizedStatusBarEnabled() ? "ON" : "OFF"));
                    Console.WriteLine("Text visibility shadow: " + (ThemeManager.GetTextBoxesEnabled() ? "ON" : "OFF"));
                    Console.WriteLine("JetBrainsMono Nerd Font: " + (ThemeManager.IsNerdFontInstalled() ? "Installed" : "Not installed"));
                    return 0;
                }

                if (cmd == "--boxes" || cmd == "boxes" || cmd == "textboxes" || cmd == "readability" || cmd == "shadow")
                {
                    UserPreferences prefs = ThemeManager.GetPreferences();
                    if (args.Length < 2)
                    {
                        Console.WriteLine("Text readability mode: " + prefs.TextReadabilityMode);
                        Console.WriteLine("Usage: trippy shadow on | off");
                        return 0;
                    }
                    string mode = args[1].Trim().ToLowerInvariant();
                    prefs.TextReadabilityMode = (mode == "shadow" || mode == "on" || mode == "true" || mode == "1") ? "shadow" : "off";
                    ThemeManager.ApplyPreferencesLive(prefs);
                    Console.WriteLine("Text readability mode set to '" + prefs.TextReadabilityMode + "' (Windows Terminal updates live).");
                    return 0;
                }

                if (cmd == "--wavy" || cmd == "wavy")
                {
                    UserPreferences prefs = ThemeManager.GetPreferences();
                    if (args.Length < 2)
                    {
                        Console.WriteLine("Wavy text mode: " + prefs.WavyTextMode);
                        Console.WriteLine("Usage: trippy wavy auto | on | off");
                        return 0;
                    }
                    string mode = args[1].Trim().ToLowerInvariant();
                    prefs.WavyTextMode = (mode == "on" || mode == "off") ? mode : "auto";
                    ThemeManager.ApplyPreferencesLive(prefs);
                    Console.WriteLine("Wavy text set to '" + prefs.WavyTextMode + "' (Windows Terminal updates live).");
                    return 0;
                }

                if (cmd == "--crt" || cmd == "crt")
                {
                    UserPreferences prefs = ThemeManager.GetPreferences();
                    if (args.Length < 2)
                    {
                        Console.WriteLine("CRT strength: " + prefs.CrtStrength + "%");
                        Console.WriteLine("Usage: trippy crt <0-100>");
                        return 0;
                    }
                    int val;
                    if (!int.TryParse(args[1].Trim().TrimEnd('%'), out val))
                    {
                        Console.WriteLine("Usage: trippy crt <0-100>");
                        return 1;
                    }
                    prefs.CrtStrength = Math.Max(0, Math.Min(100, val));
                    ThemeManager.ApplyPreferencesLive(prefs);
                    Console.WriteLine("CRT strength set to " + prefs.CrtStrength + "% (Windows Terminal updates live).");
                    return 0;
                }

                if (cmd == "--speed" || cmd == "speed")
                {
                    UserPreferences prefs = ThemeManager.GetPreferences();
                    if (args.Length < 2)
                    {
                        Console.WriteLine("Animation speed: " + prefs.AnimationSpeed + "%");
                        Console.WriteLine("Usage: trippy speed <10-200>");
                        return 0;
                    }
                    int val;
                    if (!int.TryParse(args[1].Trim().TrimEnd('%'), out val))
                    {
                        Console.WriteLine("Usage: trippy speed <10-200>");
                        return 1;
                    }
                    prefs.AnimationSpeed = Math.Max(10, Math.Min(200, val));
                    ThemeManager.ApplyPreferencesLive(prefs);
                    Console.WriteLine("Animation speed set to " + prefs.AnimationSpeed + "% (Windows Terminal updates live).");
                    return 0;
                }

                if (cmd == "--opacity" || cmd == "opacity" || cmd == "--transparency" || cmd == "transparency")
                {
                    UserPreferences prefs = ThemeManager.GetPreferences();
                    if (args.Length < 2)
                    {
                        Console.WriteLine("Window opacity: " + prefs.WindowOpacity + "% (acrylic: " + (prefs.UseAcrylic ? "ON" : "OFF") + ")");
                        Console.WriteLine("Usage: trippy opacity <20-100>");
                        return 0;
                    }
                    int val;
                    if (!int.TryParse(args[1].Trim().TrimEnd('%'), out val))
                    {
                        Console.WriteLine("Usage: trippy opacity <20-100>");
                        return 1;
                    }
                    int clamped = Math.Max(20, Math.Min(100, val));
                    ThemeManager.SetWindowOpacityLive(clamped, null);
                    Console.WriteLine("Window opacity set to " + clamped + "% (Windows Terminal updates live).");
                    return 0;
                }

                if (cmd == "--acrylic" || cmd == "acrylic")
                {
                    UserPreferences prefs = ThemeManager.GetPreferences();
                    if (args.Length < 2)
                    {
                        Console.WriteLine("Acrylic blur: " + (prefs.UseAcrylic ? "ON" : "OFF") + " (opacity: " + prefs.WindowOpacity + "%)");
                        Console.WriteLine("Usage: trippy acrylic on | off");
                        return 0;
                    }
                    string mode = args[1].Trim().ToLowerInvariant();
                    bool on = (mode == "on" || mode == "true" || mode == "1" || mode == "enable");
                    int nextOp = on ? (prefs.WindowOpacity == 100 ? 85 : prefs.WindowOpacity) : 100;
                    ThemeManager.SetWindowOpacityLive(nextOp, on);
                    Console.WriteLine("Acrylic blur turned " + (on ? "ON" : "OFF") + " (window opacity: " + nextOp + "%).");
                    return 0;
                }

                if (cmd == "--bar" || cmd == "bar" || cmd == "statusbar")
                {
                    if (args.Length < 2)
                    {
                        Console.WriteLine("Stylized status bar is currently: " + (ThemeManager.GetStylizedStatusBarEnabled() ? "ON" : "OFF"));
                        Console.WriteLine("Usage: trippy bar on | off");
                        return 0;
                    }
                    string mode = args[1].Trim().ToLowerInvariant();
                    bool on = (mode == "on" || mode == "true" || mode == "1" || mode == "enable");
                    ThemeManager.SetStylizedStatusBarEnabled(on);
                    string activeId = ThemeManager.GetActiveThemeId();
                    ThemeInfo activeTheme = ThemeManager.FindTheme(activeId);
                    if (on && activeTheme != null)
                    {
                        ThemeManager.ApplyTheme(activeTheme, false, false, true);
                        Console.WriteLine("Stylized status bar turned ON for \"" + activeTheme.DisplayName + "\".");
                    }
                    else if (!on)
                    {
                        ThemeManager.RemoveClaudeStatusline();
                        ThemeManager.RemoveAgyCliStatusline();
                        Console.WriteLine("Stylized status bar turned OFF.");
                    }
                    else
                    {
                        Console.WriteLine("Stylized status bar preference saved (" + (on ? "ON" : "OFF") + ").");
                    }
                    return 0;
                }

                if (cmd == "--default" || cmd == "default" || cmd == "reset")
                {
                    string msg = ThemeManager.ResetToDefault(true, true, true);
                    Console.WriteLine(msg);
                    return 0;
                }

                if (cmd == "--reinstall-assets" || cmd == "reinstall-assets")
                {
                    ThemeManager.EnsureBuiltInAssets(true);
                    Console.WriteLine("Reinstalled built-in shaders and statuslines.");
                    return 0;
                }

                string query = cmd;
                if (cmd == "--apply" || cmd == "-a" || cmd == "apply" || cmd == "use")
                {
                    if (args.Length < 2)
                    {
                        Console.WriteLine("Usage: trippy-terminal --apply <theme-name>");
                        return 1;
                    }
                    query = args[1];
                }

                ThemeInfo found = ThemeManager.FindTheme(query);
                if (found == null)
                {
                    Console.WriteLine("Unknown theme: " + query);
                    Console.WriteLine("Run `trippy list` to see available themes.");
                    return 1;
                }

                bool barEnabled = ThemeManager.GetStylizedStatusBarEnabled();
                string applied = ThemeManager.ApplyTheme(found, true, true, barEnabled);
                Console.WriteLine(applied);
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error: " + ex.Message);
                return 1;
            }
        }

        private static void PrintHelp()
        {
            Console.WriteLine("Trippy Terminal v" + ThemeManager.AppVersion + " - Windows Terminal Theme Switcher");
            Console.WriteLine("Usage:");
            Console.WriteLine("  trippy-terminal                  Open the GUI");
            Console.WriteLine("  trippy-terminal --list           List installed themes");
            Console.WriteLine("  trippy-terminal --apply <name>   Apply a theme (matrix, winter, fireworks, ...)");
            Console.WriteLine("  trippy-terminal --bar on|off     Toggle stylized status bar on/off");
            Console.WriteLine("  trippy-terminal --opacity <20-100> Set Windows Terminal opacity/transparency live");
            Console.WriteLine("  trippy-terminal --acrylic on|off Toggle Windows Terminal frosted glass acrylic blur");
            Console.WriteLine("  trippy-terminal --boxes on|off   Toggle text visibility shadow");
            Console.WriteLine("  trippy-terminal --update         Check & install latest release from GitHub");
            Console.WriteLine("  trippy-terminal --version        Show current version");
            Console.WriteLine("  trippy-terminal --default        Reset terminal, prompt, and statusline to default");
            Console.WriteLine("  trippy-terminal --status         Show active theme & prerequisites");
        }
    }
}

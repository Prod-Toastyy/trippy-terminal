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
            if (args != null && args.Length > 0)
            {
                string cmd = args[0].Trim().ToLowerInvariant();
                if (cmd != "--gui" && cmd != "gui")
                {
                    AttachConsole(ATTACH_PARENT_PROCESS);
                    return RunCli(args);
                }
            }

            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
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
                    Console.WriteLine("Available themes (active: " + active + "):");
                    foreach (ThemeInfo t in themes)
                    {
                        string mark = t.Id.Equals(active, StringComparison.OrdinalIgnoreCase) ? "*" : " ";
                        Console.WriteLine("  " + mark + " " + t.Id.PadRight(18) + " " + t.DisplayName + " - " + t.Description);
                    }
                    return 0;
                }

                if (cmd == "--status" || cmd == "status")
                {
                    Console.WriteLine("Active theme: " + ThemeManager.GetActiveThemeId());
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

                // Allow both `--apply winter` and shorthand `trippy-terminal.exe winter`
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
                    Console.WriteLine("Run `trippy-terminal --list` to see available themes.");
                    return 1;
                }

                string applied = ThemeManager.ApplyTheme(found, true, true, true);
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
            Console.WriteLine("Trippy Terminal - Windows Terminal Theme Switcher");
            Console.WriteLine("Usage:");
            Console.WriteLine("  trippy-terminal                  Open the GUI");
            Console.WriteLine("  trippy-terminal --list           List installed themes");
            Console.WriteLine("  trippy-terminal --apply <name>   Apply a theme (aurora, winter, snow, ...)");
            Console.WriteLine("  trippy-terminal --default        Reset terminal, prompt, and statusline to default");
            Console.WriteLine("  trippy-terminal --status         Show active theme");
        }
    }
}

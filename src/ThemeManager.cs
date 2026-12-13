using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace TrippyTerminal
{
    public class ThemeInfo
    {
        public string Id;
        public string[] Aliases;
        public string DisplayName;
        public string Author;
        public string Description;
        public string ShaderFileName;
        public string ShaderResourceName;
        public string StatuslineFileName;
        public string StatuslineResourceName;
        public string StatuslineArgs;
        public string BackgroundHex;
        public string Padding;
        public string PromptStyle;
        public Color PreviewColor1;
        public Color PreviewColor2;
        public Color PreviewColor3;
        public Color AccentColor;
        public bool DefaultNeedsReadability;
        public bool IsCustom;

        public override string ToString()
        {
            return DisplayName;
        }
    }

    public class UserPreferences
    {
        public bool AutoUpdateOnLaunch;
        public bool StylizedStatusBar;
        public string TextReadabilityMode; // "off" (default), "shadow"
        public int BackgroundIntensity;    // 20..100
        public int BloomStrength;          // 0..100
        public int CrtStrength;            // 0..100
        public int AnimationSpeed;         // 10..200 (100 = 1.0x)
        public string WavyTextMode;        // "auto" (default), "on", "off"
        public bool UseAcrylic;
        public int WindowOpacity;          // 20..100
        public int FontSize;               // 9..18
        public bool HidePowerShellBanner;  // removes Windows PowerShell 5.1 copyright banner (-NoLogo)
        public bool SlimEdgesNoScrollbar;  // 0px padding + hidden scrollbar (no black bars!)
        public bool SyncVsCodeTerminal;    // applies theme colors, Nerd Font, font size & -NoLogo to VS Code terminal
        public bool VsCodeAnimatedVisuals; // experimental: injects animated canvas + CRT/wavy CSS via Custom CSS Loader

        public UserPreferences()
        {
            AutoUpdateOnLaunch = true;
            StylizedStatusBar = true;
            TextReadabilityMode = "off";
            BackgroundIntensity = 85;
            BloomStrength = 70;
            CrtStrength = 45;
            AnimationSpeed = 100;
            WavyTextMode = "auto";
            UseAcrylic = false;
            WindowOpacity = 100;
            FontSize = 11;
            HidePowerShellBanner = true;
            SlimEdgesNoScrollbar = true;
            SyncVsCodeTerminal = true;
            VsCodeAnimatedVisuals = false;
        }
    }

    public class StatusBarWidgets
    {
        public bool Folder;
        public bool Branch;
        public bool ContextBar;
        public bool ContextEmoji;
        public bool Model;
        public bool RateLimit5h;
        public bool Cost;
        public bool Clock;
        public bool Sparkles;

        public StatusBarWidgets()
        {
            Folder = true;
            Branch = true;
            ContextBar = true;
            ContextEmoji = true;
            Model = true;
            RateLimit5h = true;
            Cost = true;
            Clock = false;
            Sparkles = true;
        }
    }

    public class ThemeVisualSettings
    {
        public string TextReadabilityMode; // "off" or "shadow"
        public int BackgroundIntensity;    // 20..100
        public int BloomStrength;          // 0..100
        public int CrtStrength;            // 0..100
        public int AnimationSpeed;         // 10..200
        public string WavyTextMode;        // "auto", "on", "off"
        public int HueShift;               // 0..360 degrees
        public int Saturation;             // 0..200 percent

        public ThemeVisualSettings()
        {
            TextReadabilityMode = "off";
            BackgroundIntensity = 85;
            BloomStrength = 70;
            CrtStrength = 45;
            AnimationSpeed = 100;
            WavyTextMode = "auto";
            HueShift = 0;
            Saturation = 100;
        }

        public static ThemeVisualSettings FromGlobalPrefs(UserPreferences prefs)
        {
            ThemeVisualSettings ts = new ThemeVisualSettings();
            if (prefs != null)
            {
                ts.TextReadabilityMode = (prefs.TextReadabilityMode == "shadow") ? "shadow" : "off";
                ts.BackgroundIntensity = prefs.BackgroundIntensity;
                ts.BloomStrength = prefs.BloomStrength;
                ts.CrtStrength = prefs.CrtStrength;
                ts.AnimationSpeed = prefs.AnimationSpeed;
                ts.WavyTextMode = prefs.WavyTextMode ?? "auto";
            }
            ts.HueShift = 0;
            ts.Saturation = 100;
            return ts;
        }
    }

    public class CommunityThemeEntry
    {
        public string Id;
        public string DisplayName;
        public string Author;
        public string Description;
        public string BackgroundHex;
        public Color AccentColor;
        public Color PreviewColor1;
        public Color PreviewColor2;
        public Color PreviewColor3;
        public string ShaderUrl;
        public string MetaUrl;
        public string TagsText;
    }

    public static class ThemeManager
    {
        public const string AppVersion = "2.18.1";
        public const string AssetsVersion = "2.18.1";
        public const string RepoUrl = "https://github.com/Prod-Toastyy/trippy-terminal";
        public const string SubmitThemeUrl = "https://github.com/Prod-Toastyy/trippy-terminal/issues/new?template=submit-theme.yml";
        public const string CommunityManifestUrl = "https://raw.githubusercontent.com/Prod-Toastyy/trippy-terminal/main/community-themes/manifest.json";

        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
        private static extern int AddFontResourceW(string lpszFilename);

        public static string UserProfileDir
        {
            get { return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); }
        }

        public static string ShadersDir
        {
            get { return Path.Combine(UserProfileDir, ".terminal-shaders"); }
        }

        public static string AgyCliDir
        {
            get { return Path.Combine(UserProfileDir, @".gemini\antigravity-cli"); }
        }

        public static string AgyCliSettingsPath
        {
            get { return Path.Combine(AgyCliDir, "settings.json"); }
        }

        public static string ClaudeDir
        {
            get { return Path.Combine(UserProfileDir, ".claude"); }
        }

        public static string AppStateDir
        {
            get { return Path.Combine(UserProfileDir, ".trippy-terminal"); }
        }

        public static string VsCodeAssetsDir
        {
            get { return Path.Combine(AppStateDir, "vscode"); }
        }

        public static string StateFilePath
        {
            get { return Path.Combine(AppStateDir, "state.json"); }
        }

        public static bool IsNerdFontInstalled()
        {
            try
            {
                string localFonts = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Windows\Fonts");
                if (Directory.Exists(localFonts) && Directory.GetFiles(localFonts, "JetBrainsMono*NerdFont*.ttf").Length > 0)
                {
                    return true;
                }
                string sysFonts = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
                if (Directory.Exists(sysFonts) && Directory.GetFiles(sysFonts, "JetBrainsMono*NerdFont*.ttf").Length > 0)
                {
                    return true;
                }
                using (InstalledFontCollection ifc = new InstalledFontCollection())
                {
                    foreach (FontFamily ff in ifc.Families)
                    {
                        if (ff.Name.IndexOf("JetBrainsMono", StringComparison.OrdinalIgnoreCase) >= 0 &&
                            ff.Name.IndexOf("Nerd", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            return true;
                        }
                    }
                }
            }
            catch { }
            return false;
        }

        public static void InstallJetBrainsMonoNerdFont(Action<string> reportProgress)
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
            string fontDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Windows\Fonts");
            Directory.CreateDirectory(fontDir);

            string tempZip = Path.Combine(Path.GetTempPath(), "JetBrainsMonoNF-" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".zip");
            string tempExtract = Path.Combine(Path.GetTempPath(), "JetBrainsMonoNF-" + Guid.NewGuid().ToString("N").Substring(0, 6));

            try
            {
                if (reportProgress != null) reportProgress("Downloading JetBrainsMono Nerd Font...");
                using (WebClient wc = new WebClient())
                {
                    wc.Headers.Add("User-Agent", "TrippyTerminal/" + AppVersion);
                    wc.DownloadFile("https://github.com/ryanoasis/nerd-fonts/releases/latest/download/JetBrainsMono.zip", tempZip);
                }

                if (reportProgress != null) reportProgress("Extracting font files...");
                ZipFile.ExtractToDirectory(tempZip, tempExtract);

                if (reportProgress != null) reportProgress("Registering JetBrainsMono Nerd Font...");
                string[] ttfs = Directory.GetFiles(tempExtract, "*.ttf", SearchOption.AllDirectories);
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts"))
                {
                    foreach (string ttf in ttfs)
                    {
                        string fileName = Path.GetFileName(ttf);
                        string dest = Path.Combine(fontDir, fileName);
                        File.Copy(ttf, dest, true);
                        string baseName = Path.GetFileNameWithoutExtension(ttf);
                        if (key != null)
                        {
                            key.SetValue(baseName + " (TrueType)", dest, RegistryValueKind.String);
                        }
                        try { AddFontResourceW(dest); } catch { }
                    }
                }
            }
            finally
            {
                try { if (File.Exists(tempZip)) File.Delete(tempZip); } catch { }
                try { if (Directory.Exists(tempExtract)) Directory.Delete(tempExtract, true); } catch { }
            }
        }

        public static string FindWindowsTerminalSettingsPath()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string[] candidates = new string[]
            {
                Path.Combine(localAppData, @"Packages\Microsoft.WindowsTerminal_8wekyb3d8bbwe\LocalState\settings.json"),
                Path.Combine(localAppData, @"Packages\Microsoft.WindowsTerminalPreview_8wekyb3d8bbwe\LocalState\settings.json"),
                Path.Combine(localAppData, @"Microsoft\Windows Terminal\settings.json")
            };
            foreach (string path in candidates)
            {
                if (File.Exists(path)) return path;
            }
            return null;
        }

        public static List<string> GetPowerShellProfilePaths()
        {
            string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            List<string> paths = new List<string>();
            string ps5 = Path.Combine(docs, @"WindowsPowerShell\Microsoft.PowerShell_profile.ps1");
            string ps7 = Path.Combine(docs, @"PowerShell\Microsoft.PowerShell_profile.ps1");
            paths.Add(ps5);
            if (File.Exists(ps7) || Directory.Exists(Path.GetDirectoryName(ps7)))
            {
                paths.Add(ps7);
            }
            return paths;
        }

        private static ThemeInfo MakeTheme(
            string id, string[] aliases, string displayName, string author, string description,
            string shaderFile, string statusFile, string statusArgs,
            string bgHex, string padding, string promptStyle,
            Color c1, Color c2, Color c3, Color accent)
        {
            ThemeInfo t = new ThemeInfo();
            t.Id = id;
            t.Aliases = aliases;
            t.DisplayName = displayName;
            t.Author = author;
            t.Description = description;
            t.ShaderFileName = shaderFile;
            t.ShaderResourceName = shaderFile;
            t.StatuslineFileName = statusFile;
            t.StatuslineResourceName = statusFile;
            t.StatuslineArgs = statusArgs;
            t.BackgroundHex = bgHex;
            t.Padding = padding;
            t.PromptStyle = promptStyle;
            t.PreviewColor1 = c1;
            t.PreviewColor2 = c2;
            t.PreviewColor3 = c3;
            t.AccentColor = accent;
            t.DefaultNeedsReadability = (shaderFile != "crt-chromatic.hlsl" && shaderFile != "pixel-snow.hlsl");
            t.IsCustom = false;
            return t;
        }

        public static List<ThemeInfo> GetThemes()
        {
            List<ThemeInfo> list = new List<ThemeInfo>();

            list.Add(MakeTheme(
                "matrix-aurora",
                new string[] { "matrix", "katakana", "neo", "matrix-aurora" },
                "Matrix Aurora", "toastyy",
                "Mirrored half-width Katakana + digits/symbols/Latin rain + Aurora Borealis",
                "matrix-aurora.hlsl", "trippy-statusline.js", "matrix-aurora",
                "#040C0A", "4", "matrix-aurora",
                Color.FromArgb(4, 24, 18), Color.FromArgb(14, 175, 92), Color.FromArgb(88, 42, 185),
                Color.FromArgb(24, 212, 110)));

            list.Add(MakeTheme(
                "winter-campfire",
                new string[] { "campfire", "fireplace", "hearth", "cozy", "fire", "winter", "winter-campfire" },
                "Cozy Fireplace", "toastyy",
                "Terminal window into a brick hearth fireplace with glowing coals, logs & volumetric flames",
                "winter-campfire.hlsl", "trippy-statusline.js", null,
                "#0D0B12", "6", "winter",
                Color.FromArgb(18, 18, 36), Color.FromArgb(228, 92, 24), Color.FromArgb(255, 198, 72),
                Color.FromArgb(238, 96, 44)));

            list.Add(MakeTheme(
                "pixel-snow",
                new string[] { "snow", "pixel", "pixelsnow", "pixel-snow" },
                "Pixel Snow", "toastyy",
                "Detailed 8-bit crystal snowflake sprites + starlight + glittery snow bar",
                "pixel-snow.hlsl", "trippy-statusline.js", null,
                "#070B18", "4", "pixel-snow",
                Color.FromArgb(10, 18, 48), Color.FromArgb(72, 130, 224), Color.FromArgb(185, 222, 255),
                Color.FromArgb(88, 166, 255)));

            list.Add(MakeTheme(
                "trippy-aurora",
                new string[] { "trippy", "aurora", "crt", "tokyo" },
                "Trippy Aurora", "toastyy",
                "Wavy neon aurora + RGB chromatic split + CRT scanlines + rainbow bar",
                "crt-chromatic.hlsl", "trippy-statusline.js", null,
                "#13141F", "4", "trippy",
                Color.FromArgb(88, 22, 132), Color.FromArgb(14, 118, 138), Color.FromArgb(145, 22, 92),
                Color.FromArgb(182, 86, 255)));

            list.Add(MakeTheme(
                "midnight-fireworks",
                new string[] { "fireworks", "fw", "sparks", "midnight-fireworks" },
                "Midnight Fireworks", "toastyy",
                "Harbor skyline & water reflections under golden willow & dual-ring chrysanthemum shells",
                "midnight-fireworks.hlsl", "trippy-statusline.js", "midnight-fireworks",
                "#080A18", "4", "midnight-fireworks",
                Color.FromArgb(12, 14, 38), Color.FromArgb(255, 78, 132), Color.FromArgb(255, 208, 66),
                Color.FromArgb(255, 92, 138)));

            list.Add(MakeTheme(
                "liquid-gold",
                new string[] { "gold", "24k", "luxury", "liquid-gold" },
                "Liquid Gold", "toastyy",
                "Molten 24k metallic gold caustics over obsidian velvet + floating gold dust",
                "liquid-gold.hlsl", "trippy-statusline.js", "liquid-gold",
                "#0C0A06", "5", "liquid-gold",
                Color.FromArgb(24, 18, 8), Color.FromArgb(215, 162, 34), Color.FromArgb(255, 232, 140),
                Color.FromArgb(228, 174, 38)));

            list.Add(MakeTheme(
                "rgb-hyperdrive",
                new string[] { "rgb", "prism", "rainbow", "hyperdrive", "warp" },
                "RGB Prism", "toastyy",
                "Obsidian glass with holographic liquid-chrome caustics, flowing RGB silk ribbons & motes",
                "rgb-hyperdrive.hlsl", "trippy-statusline.js", "rgb-hyperdrive",
                "#0B0B14", "5", "rgb-hyperdrive",
                Color.FromArgb(230, 38, 92), Color.FromArgb(32, 208, 155), Color.FromArgb(120, 72, 255),
                Color.FromArgb(46, 210, 238)));

            list.Add(MakeTheme(
                "sakura-pink",
                new string[] { "pink", "sakura", "rose", "blossom" },
                "Sakura Twilight", "toastyy",
                "Moonlit Japanese cherry-blossom twilight, swaying sakura bough & fluttering petals",
                "sakura-pink.hlsl", "trippy-statusline.js", "sakura-pink",
                "#180814", "5", "sakura-pink",
                Color.FromArgb(48, 10, 38), Color.FromArgb(238, 64, 156), Color.FromArgb(255, 182, 218),
                Color.FromArgb(245, 88, 174)));

            list.Add(MakeTheme(
                "purple-ocean",
                new string[] { "purple", "ocean", "waves", "violet", "water" },
                "Purple Ocean", "toastyy",
                "3D perspective moonlit violet ocean with undulating swells & silver-lavender shimmer",
                "purple-ocean.hlsl", "trippy-statusline.js", "purple-ocean",
                "#0D061A", "4", "purple-ocean",
                Color.FromArgb(28, 10, 62), Color.FromArgb(128, 52, 218), Color.FromArgb(218, 155, 255),
                Color.FromArgb(164, 88, 255)));

            list.Add(MakeTheme(
                "cyber-synthwave",
                new string[] { "synthwave", "cyber", "outrun", "vapor", "grid" },
                "Cyber Synthwave", "toastyy",
                "Outrun segmented retro sunset + scrolling 3D neon laser grid + scanlines",
                "cyber-synthwave.hlsl", "trippy-statusline.js", "cyber-synthwave",
                "#0E051A", "4", "cyber-synthwave",
                Color.FromArgb(36, 10, 62), Color.FromArgb(255, 42, 148), Color.FromArgb(20, 224, 245),
                Color.FromArgb(255, 58, 165)));

            list.Add(MakeTheme(
                "volcanic-lava",
                new string[] { "lava", "magma", "volcano", "obsidian" },
                "Volcanic Magma", "toastyy",
                "Cracked obsidian basalt crust with glowing molten lava fissures & embers",
                "volcanic-lava.hlsl", "trippy-statusline.js", "volcanic-lava",
                "#110806", "4", "volcanic-lava",
                Color.FromArgb(24, 10, 8), Color.FromArgb(228, 68, 16), Color.FromArgb(255, 195, 52),
                Color.FromArgb(245, 92, 28)));

            list.Add(MakeTheme(
                "cosmic-blackhole",
                new string[] { "blackhole", "space", "cosmic", "gargantua", "nebula" },
                "Cosmic Black Hole", "toastyy",
                "Gargantua swirling relativistic accretion disk + lensed starfield & nebula",
                "cosmic-blackhole.hlsl", "trippy-statusline.js", "cosmic-blackhole",
                "#050610", "4", "cosmic-blackhole",
                Color.FromArgb(8, 10, 26), Color.FromArgb(238, 126, 36), Color.FromArgb(95, 138, 245),
                Color.FromArgb(245, 156, 62)));

            list.Add(MakeTheme(
                "rainy-lofi",
                new string[] { "rain", "rainy", "lofi", "window", "rainy-lofi" },
                "Rainy Window", "toastyy",
                "Late-night wet window glass with sliding gravity raindrops, condensation & neon city bokeh",
                "rainy-lofi.hlsl", "trippy-statusline.js", "rainy-lofi",
                "#0B0D18", "4", "rainy-lofi",
                Color.FromArgb(16, 20, 42), Color.FromArgb(62, 132, 212), Color.FromArgb(232, 92, 152),
                Color.FromArgb(102, 217, 239)));

            list.Add(MakeTheme(
                "biolum-abyss",
                new string[] { "abyss", "jellyfish", "biolum", "deepsea", "biolum-abyss" },
                "Bioluminescent Abyss", "toastyy",
                "Deep midnight ocean with pulsing glowing jellyfish, rising bubbles & surface light shafts",
                "biolum-abyss.hlsl", "trippy-statusline.js", "biolum-abyss",
                "#040A14", "4", "biolum-abyss",
                Color.FromArgb(6, 22, 42), Color.FromArgb(14, 152, 172), Color.FromArgb(124, 78, 255),
                Color.FromArgb(40, 240, 210)));

            list.Add(MakeTheme(
                "storm-clouds",
                new string[] { "storm", "lightning", "thunder", "clouds", "storm-clouds" },
                "Midnight Storm", "toastyy",
                "Volumetric dark thunderclouds with sheet-lightning glow, forked lightning bolts & storm rain",
                "storm-clouds.hlsl", "trippy-statusline.js", "storm-clouds",
                "#090B12", "4", "storm-clouds",
                Color.FromArgb(14, 19, 34), Color.FromArgb(46, 68, 118), Color.FromArgb(168, 204, 255),
                Color.FromArgb(138, 180, 255)));

            // Auto-discover any extra custom .hlsl shaders in ~/.terminal-shaders/
            if (Directory.Exists(ShadersDir))
            {
                HashSet<string> knownShaders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (ThemeInfo t in list)
                {
                    if (!string.IsNullOrEmpty(t.ShaderFileName))
                    {
                        knownShaders.Add(t.ShaderFileName);
                    }
                }

                string[] files = Directory.GetFiles(ShadersDir, "*.hlsl");
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                foreach (string file in files)
                {
                    string fileName = Path.GetFileName(file);
                    if (knownShaders.Contains(fileName)) continue;

                    string baseName = Path.GetFileNameWithoutExtension(file);
                    ThemeInfo custom = new ThemeInfo();
                    custom.Id = baseName.ToLowerInvariant();
                    custom.Aliases = new string[] { baseName.ToLowerInvariant(), fileName.ToLowerInvariant() };
                    custom.DisplayName = FormatNiceName(baseName) + " (Custom)";
                    custom.Author = DetectCustomAuthor(file);
                    custom.Description = "Custom HLSL shader from ~/.terminal-shaders/" + fileName;
                    custom.ShaderFileName = fileName;
                    custom.ShaderResourceName = null;
                    custom.StatuslineFileName = "trippy-statusline.js";
                    custom.StatuslineResourceName = "trippy-statusline.js";
                    custom.StatuslineArgs = null;
                    custom.BackgroundHex = "#10131C";
                    custom.Padding = "4";
                    custom.PromptStyle = "trippy";
                    custom.PreviewColor1 = Color.FromArgb(24, 34, 54);
                    custom.PreviewColor2 = Color.FromArgb(52, 152, 148);
                    custom.PreviewColor3 = Color.FromArgb(118, 92, 212);
                    custom.AccentColor = Color.FromArgb(72, 198, 178);
                    custom.IsCustom = true;

                    // Load optional sidecar <slug>.json metadata (from Community Browser or Theme Studio)
                    string metaPath = Path.Combine(ShadersDir, baseName + ".json");
                    if (File.Exists(metaPath))
                    {
                        ApplyCustomMetaJson(custom, metaPath);
                    }
                    list.Add(custom);
                }
            }

            return list;
        }

        public static Color ParseHexColor(string hex, Color fallback)
        {
            if (string.IsNullOrWhiteSpace(hex)) return fallback;
            string s = hex.Trim().TrimStart('#');
            if (s.Length == 6)
            {
                try
                {
                    int r = Convert.ToInt32(s.Substring(0, 2), 16);
                    int g = Convert.ToInt32(s.Substring(2, 2), 16);
                    int b = Convert.ToInt32(s.Substring(4, 2), 16);
                    return Color.FromArgb(r, g, b);
                }
                catch { }
            }
            return fallback;
        }

        private static void ApplyCustomMetaJson(ThemeInfo custom, string metaPath)
        {
            try
            {
                Dictionary<string, object> d = JsonHelper.ParseObject(File.ReadAllText(metaPath, Utf8NoBom));
                if (d == null) return;
                object v;
                if (d.TryGetValue("displayName", out v) && v != null && v.ToString().Trim().Length > 0)
                    custom.DisplayName = v.ToString().Trim();
                if (d.TryGetValue("author", out v) && v != null && v.ToString().Trim().Length > 0)
                    custom.Author = v.ToString().Trim();
                if (d.TryGetValue("description", out v) && v != null && v.ToString().Trim().Length > 0)
                    custom.Description = v.ToString().Trim();
                if (d.TryGetValue("background", out v) && v != null && v.ToString().Trim().StartsWith("#"))
                    custom.BackgroundHex = v.ToString().Trim();
                if (d.TryGetValue("accent", out v) && v != null)
                    custom.AccentColor = ParseHexColor(v.ToString(), custom.AccentColor);
                if (d.TryGetValue("previewColors", out v))
                {
                    object[] arr = v as object[];
                    if (arr != null && arr.Length >= 3)
                    {
                        custom.PreviewColor1 = ParseHexColor(arr[0] != null ? arr[0].ToString() : null, custom.PreviewColor1);
                        custom.PreviewColor2 = ParseHexColor(arr[1] != null ? arr[1].ToString() : null, custom.PreviewColor2);
                        custom.PreviewColor3 = ParseHexColor(arr[2] != null ? arr[2].ToString() : null, custom.PreviewColor3);
                    }
                }
                if (d.TryGetValue("aliases", out v))
                {
                    object[] arr = v as object[];
                    if (arr != null && arr.Length > 0)
                    {
                        List<string> al = new List<string>();
                        al.Add(custom.Id);
                        foreach (object item in arr)
                        {
                            if (item != null)
                            {
                                string s = item.ToString().Trim().ToLowerInvariant();
                                if (s.Length > 0 && !al.Contains(s)) al.Add(s);
                            }
                        }
                        custom.Aliases = al.ToArray();
                    }
                }
            }
            catch { }
        }

        private static string DetectCustomAuthor(string filePath)
        {
            try
            {
                string[] lines = File.ReadAllLines(filePath);
                int max = Math.Min(lines.Length, 6);
                for (int i = 0; i < max; i++)
                {
                    Match m = Regex.Match(lines[i], @"//\s*(?:author|by)\s*:\s*(.+)$", RegexOptions.IgnoreCase);
                    if (m.Success)
                    {
                        string author = m.Groups[1].Value.Trim();
                        if (author.Length > 0) return author;
                    }
                }
            }
            catch { }
            return "custom";
        }

        private static string FormatNiceName(string slug)
        {
            string[] parts = slug.Replace('_', '-').Split(new char[] { '-' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Length > 0)
                {
                    parts[i] = char.ToUpperInvariant(parts[i][0]) + parts[i].Substring(1);
                }
            }
            return string.Join(" ", parts);
        }

        public static ThemeInfo FindTheme(string query)
        {
            if (string.IsNullOrWhiteSpace(query)) return null;
            string q = query.Trim().ToLowerInvariant();
            List<ThemeInfo> themes = GetThemes();
            foreach (ThemeInfo t in themes)
            {
                if (t.Id.Equals(q, StringComparison.OrdinalIgnoreCase)) return t;
                if (t.DisplayName.Equals(q, StringComparison.OrdinalIgnoreCase)) return t;
                if (t.ShaderFileName != null && t.ShaderFileName.Equals(q, StringComparison.OrdinalIgnoreCase)) return t;
                if (t.Aliases != null)
                {
                    foreach (string a in t.Aliases)
                    {
                        if (a.Equals(q, StringComparison.OrdinalIgnoreCase)) return t;
                    }
                }
            }
            return null;
        }

        private static Dictionary<string, object> ReadState()
        {
            try
            {
                if (File.Exists(StateFilePath))
                {
                    return JsonHelper.ParseObject(File.ReadAllText(StateFilePath, Utf8NoBom));
                }
            }
            catch { }
            return new Dictionary<string, object>();
        }

        public static bool GetStylizedStatusBarEnabled()
        {
            Dictionary<string, object> state = ReadState();
            object val;
            if (state.TryGetValue("stylizedStatusBar", out val) && val is bool)
            {
                return (bool)val;
            }
            return true;
        }

        public static void SetStylizedStatusBarEnabled(bool enabled)
        {
            Directory.CreateDirectory(AppStateDir);
            Dictionary<string, object> state = ReadState();
            state["stylizedStatusBar"] = enabled;
            state["updatedAt"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            File.WriteAllText(StateFilePath, JsonHelper.PrettySerialize(state), Utf8NoBom);
        }

        public static UserPreferences GetPreferences()
        {
            UserPreferences prefs = new UserPreferences();
            Dictionary<string, object> state = ReadState();

            prefs.AutoUpdateOnLaunch = GetBool(state, "autoUpdateOnLaunch", true);
            prefs.StylizedStatusBar = GetBool(state, "stylizedStatusBar", true);
            prefs.UseAcrylic = GetBool(state, "useAcrylic", false);
            prefs.HidePowerShellBanner = GetBool(state, "hidePowerShellBanner", true);
            prefs.SlimEdgesNoScrollbar = GetBool(state, "slimEdgesNoScrollbar", true);
            prefs.SyncVsCodeTerminal = GetBool(state, "syncVsCodeTerminal", true);
            prefs.VsCodeAnimatedVisuals = GetBool(state, "vsCodeAnimatedVisuals", false);
            prefs.BackgroundIntensity = ClampInt(GetInt(state, "backgroundIntensity", 85), 20, 100);
            prefs.BloomStrength = ClampInt(GetInt(state, "bloomStrength", 70), 0, 100);
            prefs.CrtStrength = ClampInt(GetInt(state, "crtStrength", 45), 0, 100);
            prefs.AnimationSpeed = ClampInt(GetInt(state, "animationSpeed", 100), 10, 200);
            prefs.WindowOpacity = ClampInt(GetInt(state, "windowOpacity", 100), 20, 100);
            prefs.FontSize = ClampInt(GetInt(state, "fontSize", 11), 9, 18);

            object modeObj;
            if (state.TryGetValue("textReadabilityMode", out modeObj) && modeObj != null)
            {
                string m = modeObj.ToString().ToLowerInvariant();
                prefs.TextReadabilityMode = (m == "shadow") ? "shadow" : "off";
            }
            else
            {
                prefs.TextReadabilityMode = "off";
            }

            object wavyObj;
            if (state.TryGetValue("wavyTextMode", out wavyObj) && wavyObj != null)
            {
                string wm = wavyObj.ToString().ToLowerInvariant();
                prefs.WavyTextMode = (wm == "on" || wm == "off") ? wm : "auto";
            }

            return prefs;
        }

        public static void SavePreferences(UserPreferences prefs)
        {
            if (prefs == null) return;
            Directory.CreateDirectory(AppStateDir);
            Dictionary<string, object> state = ReadState();
            state["autoUpdateOnLaunch"] = prefs.AutoUpdateOnLaunch;
            state["stylizedStatusBar"] = prefs.StylizedStatusBar;
            state["textReadabilityMode"] = (prefs.TextReadabilityMode == "shadow") ? "shadow" : "off";
            state["backgroundIntensity"] = ClampInt(prefs.BackgroundIntensity, 20, 100);
            state["bloomStrength"] = ClampInt(prefs.BloomStrength, 0, 100);
            state["crtStrength"] = ClampInt(prefs.CrtStrength, 0, 100);
            state["animationSpeed"] = ClampInt(prefs.AnimationSpeed, 10, 200);
            state["wavyTextMode"] = prefs.WavyTextMode ?? "auto";
            state["useAcrylic"] = prefs.UseAcrylic;
            state["windowOpacity"] = ClampInt(prefs.WindowOpacity, 20, 100);
            state["fontSize"] = ClampInt(prefs.FontSize, 9, 18);
            state["hidePowerShellBanner"] = prefs.HidePowerShellBanner;
            state["slimEdgesNoScrollbar"] = prefs.SlimEdgesNoScrollbar;
            state["syncVsCodeTerminal"] = prefs.SyncVsCodeTerminal;
            state["vsCodeAnimatedVisuals"] = prefs.VsCodeAnimatedVisuals;
            state["updatedAt"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            File.WriteAllText(StateFilePath, JsonHelper.PrettySerialize(state), Utf8NoBom);
        }

        public static void ApplyPreferencesLive(UserPreferences prefs)
        {
            SavePreferences(prefs);
            SyncShaderPreferences(prefs);
            PatchWindowsTerminalVisualPrefs(prefs);
            if (prefs.SyncVsCodeTerminal)
            {
                ThemeInfo active = FindTheme(GetActiveThemeId());
                if (active != null) PatchVsCodeTerminals(active, prefs);
            }
        }

        private static bool GetBool(Dictionary<string, object> dict, string key, bool fallback)
        {
            object v;
            if (dict.TryGetValue(key, out v) && v is bool) return (bool)v;
            return fallback;
        }

        private static int GetInt(Dictionary<string, object> dict, string key, int fallback)
        {
            object v;
            if (dict.TryGetValue(key, out v) && v != null)
            {
                int parsed;
                if (int.TryParse(v.ToString(), out parsed)) return parsed;
            }
            return fallback;
        }

        private static int ClampInt(int val, int min, int max)
        {
            if (val < min) return min;
            if (val > max) return max;
            return val;
        }

        public static StatusBarWidgets GetStatusBarWidgets()
        {
            StatusBarWidgets w = new StatusBarWidgets();
            Dictionary<string, object> state = ReadState();
            Dictionary<string, object> dict = GetDict(state, "statusBarWidgets");
            if (dict != null)
            {
                w.Folder = GetBool(dict, "folder", true);
                w.Branch = GetBool(dict, "branch", true);
                w.ContextBar = GetBool(dict, "contextBar", true);
                w.ContextEmoji = GetBool(dict, "contextEmoji", true);
                w.Model = GetBool(dict, "model", true);
                w.RateLimit5h = GetBool(dict, "rateLimit5h", true);
                w.Cost = GetBool(dict, "cost", true);
                w.Clock = GetBool(dict, "clock", false);
                w.Sparkles = GetBool(dict, "sparkles", true);
            }
            return w;
        }

        public static void SaveStatusBarWidgets(StatusBarWidgets w)
        {
            if (w == null) return;
            Directory.CreateDirectory(AppStateDir);
            Dictionary<string, object> state = ReadState();
            Dictionary<string, object> dict = new Dictionary<string, object>();
            dict["folder"] = w.Folder;
            dict["branch"] = w.Branch;
            dict["contextBar"] = w.ContextBar;
            dict["contextEmoji"] = w.ContextEmoji;
            dict["model"] = w.Model;
            dict["rateLimit5h"] = w.RateLimit5h;
            dict["cost"] = w.Cost;
            dict["clock"] = w.Clock;
            dict["sparkles"] = w.Sparkles;
            state["statusBarWidgets"] = dict;
            state["updatedAt"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            File.WriteAllText(StateFilePath, JsonHelper.PrettySerialize(state), Utf8NoBom);
        }

        public static bool GetTextBoxesEnabled()
        {
            string mode = GetPreferences().TextReadabilityMode;
            return mode != "off";
        }

        public static void SetTextBoxesEnabled(bool enabled)
        {
            UserPreferences prefs = GetPreferences();
            prefs.TextReadabilityMode = enabled ? "shadow" : "off";
            ApplyPreferencesLive(prefs);
        }

        private static int ResolveModeNumberForShader(string fileName, string modeStr)
        {
            string m = (modeStr ?? "off").ToLowerInvariant();
            return (m == "shadow") ? 1 : 0;
        }

        private static int ResolveWavyForShader(string fileName, string wavyMode)
        {
            string w = (wavyMode ?? "auto").ToLowerInvariant();
            if (w == "on") return 1;
            if (w == "off") return 0;
            // "auto": Trippy Aurora, Liquid Gold, RGB Hyperdrive, and Purple Ocean Waves get wavy text by default
            if (fileName.Equals("crt-chromatic.hlsl", StringComparison.OrdinalIgnoreCase) ||
                fileName.Equals("liquid-gold.hlsl", StringComparison.OrdinalIgnoreCase) ||
                fileName.Equals("rgb-hyperdrive.hlsl", StringComparison.OrdinalIgnoreCase) ||
                fileName.Equals("purple-ocean.hlsl", StringComparison.OrdinalIgnoreCase))
            {
                return 1;
            }
            return 0;
        }

        public static bool HasThemeOverride(string themeId)
        {
            if (string.IsNullOrWhiteSpace(themeId)) return false;
            Dictionary<string, object> state = ReadState();
            Dictionary<string, object> overrides = GetDict(state, "themeOverrides");
            if (overrides == null) return false;
            return GetDict(overrides, themeId.Trim().ToLowerInvariant()) != null;
        }

        public static ThemeVisualSettings GetThemeSettings(string themeId)
        {
            UserPreferences global = GetPreferences();
            ThemeVisualSettings ts = ThemeVisualSettings.FromGlobalPrefs(global);
            if (string.IsNullOrWhiteSpace(themeId)) return ts;

            Dictionary<string, object> state = ReadState();
            Dictionary<string, object> overrides = GetDict(state, "themeOverrides");
            if (overrides == null) return ts;

            Dictionary<string, object> td = GetDict(overrides, themeId.Trim().ToLowerInvariant());
            if (td == null) return ts;

            ts.BackgroundIntensity = ClampInt(GetInt(td, "backgroundIntensity", ts.BackgroundIntensity), 20, 100);
            ts.BloomStrength = ClampInt(GetInt(td, "bloomStrength", ts.BloomStrength), 0, 100);
            ts.CrtStrength = ClampInt(GetInt(td, "crtStrength", ts.CrtStrength), 0, 100);
            ts.AnimationSpeed = ClampInt(GetInt(td, "animationSpeed", ts.AnimationSpeed), 10, 200);
            ts.HueShift = ClampInt(GetInt(td, "hueShift", 0), 0, 360);
            ts.Saturation = ClampInt(GetInt(td, "saturation", 100), 0, 200);

            object v;
            if (td.TryGetValue("textReadabilityMode", out v) && v != null)
            {
                ts.TextReadabilityMode = v.ToString().ToLowerInvariant() == "shadow" ? "shadow" : "off";
            }
            if (td.TryGetValue("wavyTextMode", out v) && v != null)
            {
                string wm = v.ToString().ToLowerInvariant();
                ts.WavyTextMode = (wm == "on" || wm == "off") ? wm : "auto";
            }
            return ts;
        }

        public static void SaveThemeSettings(string themeId, ThemeVisualSettings ts)
        {
            if (string.IsNullOrWhiteSpace(themeId) || ts == null) return;
            string key = themeId.Trim().ToLowerInvariant();
            Directory.CreateDirectory(AppStateDir);
            Dictionary<string, object> state = ReadState();
            Dictionary<string, object> overrides = EnsureDict(state, "themeOverrides");
            Dictionary<string, object> td = new Dictionary<string, object>();
            td["textReadabilityMode"] = (ts.TextReadabilityMode == "shadow") ? "shadow" : "off";
            td["backgroundIntensity"] = ClampInt(ts.BackgroundIntensity, 20, 100);
            td["bloomStrength"] = ClampInt(ts.BloomStrength, 0, 100);
            td["crtStrength"] = ClampInt(ts.CrtStrength, 0, 100);
            td["animationSpeed"] = ClampInt(ts.AnimationSpeed, 10, 200);
            td["wavyTextMode"] = ts.WavyTextMode ?? "auto";
            td["hueShift"] = ClampInt(ts.HueShift, 0, 360);
            td["saturation"] = ClampInt(ts.Saturation, 0, 200);
            overrides[key] = td;
            state["updatedAt"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            File.WriteAllText(StateFilePath, JsonHelper.PrettySerialize(state), Utf8NoBom);

            ThemeInfo theme = FindTheme(key);
            if (theme != null && !string.IsNullOrEmpty(theme.ShaderFileName))
            {
                string shaderPath = Path.Combine(ShadersDir, theme.ShaderFileName);
                SyncSingleShader(shaderPath, ts);
            }
            UserPreferences prefs = GetPreferences();
            if (prefs.SyncVsCodeTerminal && key.Equals(GetActiveThemeId(), StringComparison.OrdinalIgnoreCase) && theme != null)
            {
                PatchVsCodeTerminals(theme, prefs);
            }
        }

        public static void ClearThemeOverride(string themeId)
        {
            if (string.IsNullOrWhiteSpace(themeId)) return;
            string key = themeId.Trim().ToLowerInvariant();
            Dictionary<string, object> state = ReadState();
            Dictionary<string, object> overrides = GetDict(state, "themeOverrides");
            if (overrides != null && overrides.ContainsKey(key))
            {
                overrides.Remove(key);
                state["updatedAt"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                File.WriteAllText(StateFilePath, JsonHelper.PrettySerialize(state), Utf8NoBom);
            }
            SyncShaderPreferences(GetPreferences());
        }

        public static void SyncSingleShader(string shaderPath, ThemeVisualSettings ts)
        {
            if (string.IsNullOrEmpty(shaderPath) || !File.Exists(shaderPath) || ts == null) return;
            try
            {
                string fileName = Path.GetFileName(shaderPath);
                int modeNum = ResolveModeNumberForShader(fileName, ts.TextReadabilityMode);
                int wavyNum = ResolveWavyForShader(fileName, ts.WavyTextMode);
                string bgVal = (ClampInt(ts.BackgroundIntensity, 20, 100) / 100.0).ToString("0.00", CultureInfo.InvariantCulture);
                string bloomVal = (ClampInt(ts.BloomStrength, 0, 100) / 100.0).ToString("0.00", CultureInfo.InvariantCulture);
                string crtVal = (ClampInt(ts.CrtStrength, 0, 100) / 100.0).ToString("0.00", CultureInfo.InvariantCulture);
                string speedVal = (ClampInt(ts.AnimationSpeed, 10, 200) / 100.0).ToString("0.00", CultureInfo.InvariantCulture);
                string hueVal = ((ClampInt(ts.HueShift, 0, 360) % 360) / 360.0).ToString("0.000", CultureInfo.InvariantCulture);
                string satVal = (ClampInt(ts.Saturation, 0, 200) / 100.0).ToString("0.00", CultureInfo.InvariantCulture);

                string raw = File.ReadAllText(shaderPath, Encoding.ASCII);
                string updated = PatchShaderDefines(raw, modeNum, bgVal, bloomVal, crtVal, wavyNum, speedVal, hueVal, satVal);
                if (updated != raw)
                {
                    File.WriteAllText(shaderPath, updated, Encoding.ASCII);
                }
            }
            catch { }
        }

        public static string PatchShaderDefines(string raw, int modeNum, string bgVal, string bloomVal, string crtVal, int wavyNum, string speedVal, string hueVal, string satVal)
        {
            string updated = raw;
            if (Regex.IsMatch(updated, @"(?m)^#define\s+TRIPPY_TEXT_MODE\s+\d+\s*$"))
                updated = Regex.Replace(updated, @"(?m)^#define\s+TRIPPY_TEXT_MODE\s+\d+\s*$", "#define TRIPPY_TEXT_MODE " + modeNum);
            if (Regex.IsMatch(updated, @"(?m)^#define\s+TRIPPY_BG_INTENSITY\s+[0-9.]+\s*$"))
                updated = Regex.Replace(updated, @"(?m)^#define\s+TRIPPY_BG_INTENSITY\s+[0-9.]+\s*$", "#define TRIPPY_BG_INTENSITY " + bgVal);
            if (Regex.IsMatch(updated, @"(?m)^#define\s+TRIPPY_BLOOM_STRENGTH\s+[0-9.]+\s*$"))
                updated = Regex.Replace(updated, @"(?m)^#define\s+TRIPPY_BLOOM_STRENGTH\s+[0-9.]+\s*$", "#define TRIPPY_BLOOM_STRENGTH " + bloomVal);
            if (Regex.IsMatch(updated, @"(?m)^#define\s+TRIPPY_CRT_STRENGTH\s+[0-9.]+\s*$"))
                updated = Regex.Replace(updated, @"(?m)^#define\s+TRIPPY_CRT_STRENGTH\s+[0-9.]+\s*$", "#define TRIPPY_CRT_STRENGTH " + crtVal);
            if (Regex.IsMatch(updated, @"(?m)^#define\s+TRIPPY_WAVY_TEXT\s+\d+\s*$"))
                updated = Regex.Replace(updated, @"(?m)^#define\s+TRIPPY_WAVY_TEXT\s+\d+\s*$", "#define TRIPPY_WAVY_TEXT " + wavyNum);
            if (Regex.IsMatch(updated, @"(?m)^#define\s+TRIPPY_ANIM_SPEED\s+[0-9.]+\s*$"))
                updated = Regex.Replace(updated, @"(?m)^#define\s+TRIPPY_ANIM_SPEED\s+[0-9.]+\s*$", "#define TRIPPY_ANIM_SPEED " + speedVal);
            if (Regex.IsMatch(updated, @"(?m)^#define\s+TRIPPY_HUE_SHIFT\s+[0-9.-]+\s*$"))
                updated = Regex.Replace(updated, @"(?m)^#define\s+TRIPPY_HUE_SHIFT\s+[0-9.-]+\s*$", "#define TRIPPY_HUE_SHIFT " + hueVal);
            if (Regex.IsMatch(updated, @"(?m)^#define\s+TRIPPY_SAT_SCALE\s+[0-9.]+\s*$"))
                updated = Regex.Replace(updated, @"(?m)^#define\s+TRIPPY_SAT_SCALE\s+[0-9.]+\s*$", "#define TRIPPY_SAT_SCALE " + satVal);
            return updated;
        }

        private static string ResolveThemeIdForShaderFile(string fileName)
        {
            List<ThemeInfo> all = GetThemes();
            foreach (ThemeInfo t in all)
            {
                if (!string.IsNullOrEmpty(t.ShaderFileName) &&
                    t.ShaderFileName.Equals(fileName, StringComparison.OrdinalIgnoreCase))
                {
                    return t.Id;
                }
            }
            return Path.GetFileNameWithoutExtension(fileName).ToLowerInvariant();
        }

        public static void SyncShaderPreferences(UserPreferences prefs)
        {
            if (prefs == null || !Directory.Exists(ShadersDir)) return;
            foreach (string file in Directory.GetFiles(ShadersDir, "*.hlsl"))
            {
                string fileName = Path.GetFileName(file);
                string themeId = ResolveThemeIdForShaderFile(fileName);
                ThemeVisualSettings ts = GetThemeSettings(themeId);
                SyncSingleShader(file, ts);
            }
        }

        public static Color RotateColorHueSat(Color c, double hueDeg, double satPct)
        {
            double r = c.R / 255.0;
            double g = c.G / 255.0;
            double b = c.B / 255.0;

            if (Math.Abs(hueDeg) > 0.1)
            {
                double ang = (hueDeg * Math.PI) / 180.0;
                double cs = Math.Cos(ang);
                double sn = Math.Sin(ang);
                double k = 0.57735027;
                double dot = k * (r + g + b);
                double nr = r * cs + (k * b - k * g) * sn + k * dot * (1.0 - cs);
                double ng = g * cs + (k * r - k * b) * sn + k * dot * (1.0 - cs);
                double nb = b * cs + (k * g - k * r) * sn + k * dot * (1.0 - cs);
                r = nr; g = ng; b = nb;
            }

            double sat = Math.Max(0.0, Math.Min(2.0, satPct / 100.0));
            if (Math.Abs(sat - 1.0) > 0.001)
            {
                double gray = 0.299 * r + 0.587 * g + 0.114 * b;
                r = gray + (r - gray) * sat;
                g = gray + (g - gray) * sat;
                b = gray + (b - gray) * sat;
            }

            int ri = Math.Max(0, Math.Min(255, (int)Math.Round(r * 255.0)));
            int gi = Math.Max(0, Math.Min(255, (int)Math.Round(g * 255.0)));
            int bi = Math.Max(0, Math.Min(255, (int)Math.Round(b * 255.0)));
            return Color.FromArgb(ri, gi, bi);
        }

        public static string SlugifyThemeName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "my-remix";
            string s = name.Trim().ToLowerInvariant();
            s = Regex.Replace(s, @"[^a-z0-9]+", "-").Trim('-');
            if (s.Length == 0) s = "my-remix";
            if (s.Length > 36) s = s.Substring(0, 36).TrimEnd('-');
            return s;
        }

        public static string SaveRemixedTheme(ThemeInfo baseTheme, ThemeVisualSettings ts, string displayName, string author, string description, string exportDir)
        {
            if (baseTheme == null || string.IsNullOrEmpty(baseTheme.ShaderFileName))
                throw new InvalidOperationException("No base shader selected.");

            EnsureBuiltInAssets(false);
            string baseShaderPath = Path.Combine(ShadersDir, baseTheme.ShaderFileName);
            if (!File.Exists(baseShaderPath))
                throw new FileNotFoundException("Base shader file not found: " + baseShaderPath);

            string slug = SlugifyThemeName(displayName);
            string safeAuthor = string.IsNullOrWhiteSpace(author) ? "toastyy" : author.Trim();
            string safeDesc = string.IsNullOrWhiteSpace(description)
                ? ("Custom Theme Studio remix of " + baseTheme.DisplayName)
                : description.Trim();

            string raw = File.ReadAllText(baseShaderPath, Encoding.ASCII);
            int modeNum = ResolveModeNumberForShader(baseTheme.ShaderFileName, ts.TextReadabilityMode);
            int wavyNum = ResolveWavyForShader(baseTheme.ShaderFileName, ts.WavyTextMode);
            string bgVal = (ClampInt(ts.BackgroundIntensity, 20, 100) / 100.0).ToString("0.00", CultureInfo.InvariantCulture);
            string bloomVal = (ClampInt(ts.BloomStrength, 0, 100) / 100.0).ToString("0.00", CultureInfo.InvariantCulture);
            string crtVal = (ClampInt(ts.CrtStrength, 0, 100) / 100.0).ToString("0.00", CultureInfo.InvariantCulture);
            string speedVal = (ClampInt(ts.AnimationSpeed, 10, 200) / 100.0).ToString("0.00", CultureInfo.InvariantCulture);
            string hueVal = ((ClampInt(ts.HueShift, 0, 360) % 360) / 360.0).ToString("0.000", CultureInfo.InvariantCulture);
            string satVal = (ClampInt(ts.Saturation, 0, 200) / 100.0).ToString("0.00", CultureInfo.InvariantCulture);

            string patched = PatchShaderDefines(raw, modeNum, bgVal, bloomVal, crtVal, wavyNum, speedVal, hueVal, satVal);
            string header = "// Author: " + safeAuthor + "\r\n// Remixed with Trippy Terminal Theme Studio\r\n";
            if (!patched.StartsWith("// Author:", StringComparison.OrdinalIgnoreCase))
            {
                // Insert author comment right after #define lines so #defines remain at top
                patched = Regex.Replace(patched, @"(?m)^(#define\s+TRIPPY_SAT_SCALE\s+[0-9.]+\s*\r?\n)", "$1" + header);
            }

            Color c1 = RotateColorHueSat(baseTheme.PreviewColor1, ts.HueShift, ts.Saturation);
            Color c2 = RotateColorHueSat(baseTheme.PreviewColor2, ts.HueShift, ts.Saturation);
            Color c3 = RotateColorHueSat(baseTheme.PreviewColor3, ts.HueShift, ts.Saturation);
            Color acc = RotateColorHueSat(baseTheme.AccentColor, ts.HueShift, ts.Saturation);

            Dictionary<string, object> meta = new Dictionary<string, object>();
            meta["id"] = slug;
            meta["displayName"] = displayName.Trim();
            meta["author"] = safeAuthor;
            meta["description"] = safeDesc;
            meta["background"] = baseTheme.BackgroundHex ?? "#10131C";
            meta["accent"] = ColorToHex(acc);
            meta["previewColors"] = new object[] { ColorToHex(c1), ColorToHex(c2), ColorToHex(c3) };
            meta["aliases"] = new object[] { slug };
            meta["baseTheme"] = baseTheme.Id;
            meta["hueShift"] = ts.HueShift;
            meta["saturation"] = ts.Saturation;
            string metaJson = JsonHelper.PrettySerialize(meta);

            if (!string.IsNullOrEmpty(exportDir))
            {
                Directory.CreateDirectory(exportDir);
                string shaderOut = Path.Combine(exportDir, slug + ".hlsl");
                string jsonOut = Path.Combine(exportDir, "theme.json");
                File.WriteAllText(shaderOut, patched, Encoding.ASCII);
                File.WriteAllText(jsonOut, metaJson, Utf8NoBom);
                return exportDir;
            }
            else
            {
                Directory.CreateDirectory(ShadersDir);
                string shaderOut = Path.Combine(ShadersDir, slug + ".hlsl");
                string jsonOut = Path.Combine(ShadersDir, slug + ".json");
                File.WriteAllText(shaderOut, patched, Encoding.ASCII);
                File.WriteAllText(jsonOut, metaJson, Utf8NoBom);
                SaveThemeSettings(slug, ts);
                return slug;
            }
        }

        public static bool IsCommunityThemeInstalled(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            string p = Path.Combine(ShadersDir, id.Trim().ToLowerInvariant() + ".hlsl");
            return File.Exists(p);
        }

        public static List<CommunityThemeEntry> FetchCommunityThemes(out string error)
        {
            error = "";
            List<CommunityThemeEntry> list = new List<CommunityThemeEntry>();
            try
            {
                if (!System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable())
                {
                    error = "Offline — connect to the internet to browse community themes.";
                    return list;
                }
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
                string json;
                using (WebClient wc = new WebClient())
                {
                    wc.Encoding = Utf8NoBom;
                    wc.Headers.Add("User-Agent", "TrippyTerminal/" + AppVersion);
                    wc.Headers.Add("Cache-Control", "no-cache");
                    json = wc.DownloadString(CommunityManifestUrl + "?t=" + DateTime.UtcNow.Ticks);
                }
                Dictionary<string, object> root = JsonHelper.ParseObject(json);
                object themesObj;
                if (root == null || !root.TryGetValue("themes", out themesObj))
                {
                    error = "Community manifest had no themes array.";
                    return list;
                }
                object[] arr = themesObj as object[];
                if (arr == null) return list;
                foreach (object item in arr)
                {
                    Dictionary<string, object> d = item as Dictionary<string, object>;
                    if (d == null) continue;
                    CommunityThemeEntry e = new CommunityThemeEntry();
                    object v;
                    e.Id = (d.TryGetValue("id", out v) && v != null) ? v.ToString().Trim().ToLowerInvariant() : "";
                    e.DisplayName = (d.TryGetValue("displayName", out v) && v != null) ? v.ToString().Trim() : e.Id;
                    e.Author = (d.TryGetValue("author", out v) && v != null) ? v.ToString().Trim() : "community";
                    e.Description = (d.TryGetValue("description", out v) && v != null) ? v.ToString().Trim() : "";
                    e.BackgroundHex = (d.TryGetValue("background", out v) && v != null) ? v.ToString().Trim() : "#10131C";
                    e.ShaderUrl = (d.TryGetValue("shaderUrl", out v) && v != null) ? v.ToString().Trim() : "";
                    e.MetaUrl = (d.TryGetValue("metaUrl", out v) && v != null) ? v.ToString().Trim() : "";
                    e.AccentColor = ParseHexColor((d.TryGetValue("accent", out v) && v != null) ? v.ToString() : null, Color.FromArgb(130, 220, 200));
                    e.PreviewColor1 = Color.FromArgb(20, 24, 42);
                    e.PreviewColor2 = Color.FromArgb(60, 120, 190);
                    e.PreviewColor3 = Color.FromArgb(180, 90, 210);
                    if (d.TryGetValue("previewColors", out v))
                    {
                        object[] pc = v as object[];
                        if (pc != null && pc.Length >= 3)
                        {
                            e.PreviewColor1 = ParseHexColor(pc[0] != null ? pc[0].ToString() : null, e.PreviewColor1);
                            e.PreviewColor2 = ParseHexColor(pc[1] != null ? pc[1].ToString() : null, e.PreviewColor2);
                            e.PreviewColor3 = ParseHexColor(pc[2] != null ? pc[2].ToString() : null, e.PreviewColor3);
                        }
                    }
                    e.TagsText = "";
                    if (d.TryGetValue("tags", out v))
                    {
                        object[] tags = v as object[];
                        if (tags != null && tags.Length > 0)
                        {
                            List<string> tl = new List<string>();
                            foreach (object t in tags) if (t != null) tl.Add("#" + t.ToString().Trim());
                            e.TagsText = string.Join(" ", tl.ToArray());
                        }
                    }
                    if (!string.IsNullOrEmpty(e.Id) && !string.IsNullOrEmpty(e.ShaderUrl))
                    {
                        list.Add(e);
                    }
                }
            }
            catch (Exception ex)
            {
                error = "Could not fetch community catalog: " + ex.Message;
            }
            return list;
        }

        public static void InstallCommunityTheme(CommunityThemeEntry entry)
        {
            if (entry == null || string.IsNullOrEmpty(entry.Id) || string.IsNullOrEmpty(entry.ShaderUrl))
                throw new ArgumentException("Invalid community theme entry.");

            Directory.CreateDirectory(ShadersDir);
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
            using (WebClient wc = new WebClient())
            {
                wc.Encoding = Utf8NoBom;
                wc.Headers.Add("User-Agent", "TrippyTerminal/" + AppVersion);
                string hlsl = wc.DownloadString(entry.ShaderUrl + "?t=" + DateTime.UtcNow.Ticks);
                string shaderDest = Path.Combine(ShadersDir, entry.Id + ".hlsl");
                File.WriteAllText(shaderDest, hlsl, Encoding.ASCII);

                string metaDest = Path.Combine(ShadersDir, entry.Id + ".json");
                if (!string.IsNullOrEmpty(entry.MetaUrl))
                {
                    try
                    {
                        string meta = wc.DownloadString(entry.MetaUrl + "?t=" + DateTime.UtcNow.Ticks);
                        File.WriteAllText(metaDest, meta, Utf8NoBom);
                    }
                    catch { WriteFallbackMeta(entry, metaDest); }
                }
                else
                {
                    WriteFallbackMeta(entry, metaDest);
                }
                SyncSingleShader(shaderDest, GetThemeSettings(entry.Id));
            }
        }

        private static void WriteFallbackMeta(CommunityThemeEntry entry, string metaDest)
        {
            Dictionary<string, object> meta = new Dictionary<string, object>();
            meta["id"] = entry.Id;
            meta["displayName"] = entry.DisplayName;
            meta["author"] = entry.Author;
            meta["description"] = entry.Description;
            meta["background"] = entry.BackgroundHex ?? "#10131C";
            meta["accent"] = ColorToHex(entry.AccentColor);
            meta["previewColors"] = new object[] { ColorToHex(entry.PreviewColor1), ColorToHex(entry.PreviewColor2), ColorToHex(entry.PreviewColor3) };
            File.WriteAllText(metaDest, JsonHelper.PrettySerialize(meta), Utf8NoBom);
        }

        public static bool UninstallCustomTheme(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            string slug = id.Trim().ToLowerInvariant();
            bool removed = false;
            string hlsl = Path.Combine(ShadersDir, slug + ".hlsl");
            string meta = Path.Combine(ShadersDir, slug + ".json");
            if (File.Exists(hlsl)) { File.Delete(hlsl); removed = true; }
            if (File.Exists(meta)) { try { File.Delete(meta); } catch { } }
            ClearThemeOverride(slug);
            return removed;
        }

        public static List<string> FindVsCodeSettingsPaths()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string[] candidates = new string[]
            {
                Path.Combine(appData, @"Code\User\settings.json"),
                Path.Combine(appData, @"Code - Insiders\User\settings.json")
            };
            List<string> found = new List<string>();
            foreach (string p in candidates)
            {
                if (File.Exists(p)) found.Add(p);
            }
            return found;
        }

        private static string ColorToHex(Color c)
        {
            return string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B);
        }

        public static string LastVsCodeWorkbenchError = "";

        public static List<string> FindVsCodeWorkbenchHtmlPaths()
        {
            List<string> results = new List<string>();
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string progFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string[] roots = new string[]
            {
                Path.Combine(localAppData, @"Programs\Microsoft VS Code"),
                Path.Combine(localAppData, @"Programs\Microsoft VS Code Insiders"),
                Path.Combine(progFiles, "Microsoft VS Code"),
                Path.Combine(progFiles, "Microsoft VS Code Insiders")
            };
            string[] relCandidates = new string[]
            {
                @"resources\app\out\vs\code\electron-browser\workbench\workbench.html",
                @"resources\app\out\vs\code\electron-sandbox\workbench\workbench.html"
            };

            foreach (string root in roots)
            {
                if (!Directory.Exists(root)) continue;
                foreach (string rel in relCandidates)
                {
                    string direct = Path.Combine(root, rel);
                    if (File.Exists(direct) && !results.Contains(direct)) results.Add(direct);
                }
                // VS Code 1.100+ / 1.150+ stores resources inside a commit-hash subfolder
                try
                {
                    foreach (string sub in Directory.GetDirectories(root))
                    {
                        foreach (string rel in relCandidates)
                        {
                            string hashed = Path.Combine(sub, rel);
                            if (File.Exists(hashed) && !results.Contains(hashed)) results.Add(hashed);
                        }
                    }
                }
                catch { }
            }
            return results;
        }

        public static void EnsureVsCodeAssets(ThemeInfo theme, UserPreferences prefs)
        {
            Directory.CreateDirectory(VsCodeAssetsDir);
            ExtractEmbeddedResource("trippy-vscode.css", Path.Combine(VsCodeAssetsDir, "trippy-vscode.css"), Utf8NoBom);
            ExtractEmbeddedResource("trippy-vscode.js", Path.Combine(VsCodeAssetsDir, "trippy-vscode.js"), Utf8NoBom);

            string themeId = (theme != null && !string.IsNullOrEmpty(theme.Id)) ? theme.Id : "matrix-aurora";
            ThemeVisualSettings ts = GetThemeSettings(themeId);
            string shaderFile = (theme != null && !string.IsNullOrEmpty(theme.ShaderFileName)) ? theme.ShaderFileName : "";
            string bgHex = (theme != null && !string.IsNullOrEmpty(theme.BackgroundHex)) ? theme.BackgroundHex : "#0A101D";
            double intensity = ClampInt(ts.BackgroundIntensity, 20, 100) / 100.0;
            double crt = ClampInt(ts.CrtStrength, 0, 100) / 100.0;
            double bloom = ClampInt(ts.BloomStrength, 0, 100) / 100.0;
            double speed = ClampInt(ts.AnimationSpeed, 10, 200) / 100.0;
            bool wavy = (ResolveWavyForShader(shaderFile, ts.WavyTextMode) == 1);

            string cfgJson = "{\n"
                + "  \"theme\": \"" + themeId + "\",\n"
                + "  \"bg\": \"" + bgHex + "\",\n"
                + "  \"intensity\": " + intensity.ToString("0.00", CultureInfo.InvariantCulture) + ",\n"
                + "  \"crt\": " + crt.ToString("0.00", CultureInfo.InvariantCulture) + ",\n"
                + "  \"bloom\": " + bloom.ToString("0.00", CultureInfo.InvariantCulture) + ",\n"
                + "  \"speed\": " + speed.ToString("0.00", CultureInfo.InvariantCulture) + ",\n"
                + "  \"hue\": " + ClampInt(ts.HueShift, 0, 360).ToString(CultureInfo.InvariantCulture) + ",\n"
                + "  \"sat\": " + ClampInt(ts.Saturation, 0, 200).ToString(CultureInfo.InvariantCulture) + ",\n"
                + "  \"wavy\": " + (wavy ? "true" : "false") + "\n"
                + "}\n";

            string cfgJs = "window.__TRIPPY_VSCODE_CONFIG = " + cfgJson.TrimEnd() + ";\n";

            File.WriteAllText(Path.Combine(VsCodeAssetsDir, "trippy-vscode-config.json"), cfgJson, Utf8NoBom);
            File.WriteAllText(Path.Combine(VsCodeAssetsDir, "trippy-vscode-config.js"), cfgJs, Utf8NoBom);
        }

        public static int PatchVsCodeWorkbenchHtml(bool enable)
        {
            LastVsCodeWorkbenchError = "";
            List<string> htmlPaths = FindVsCodeWorkbenchHtmlPaths();
            int patched = 0;
            string[] assetFiles = new string[]
            {
                "trippy-vscode.css",
                "trippy-vscode-config.js",
                "trippy-vscode-config.json",
                "trippy-vscode.js"
            };

            foreach (string htmlPath in htmlPaths)
            {
                try
                {
                    string wbDir = Path.GetDirectoryName(htmlPath);
                    string html = File.ReadAllText(htmlPath, Utf8NoBom);
                    string cleaned = Regex.Replace(
                        html,
                        @"\s*<!-- TRIPPY-TERMINAL-VSCODE-START -->[\s\S]*?<!-- TRIPPY-TERMINAL-VSCODE-END -->\s*",
                        "\r\n");

                    if (enable)
                    {
                        foreach (string f in assetFiles)
                        {
                            string src = Path.Combine(VsCodeAssetsDir, f);
                            if (File.Exists(src))
                            {
                                File.Copy(src, Path.Combine(wbDir, f), true);
                            }
                        }

                        string bakPath = htmlPath + ".trippy.bak";
                        if (!File.Exists(bakPath))
                        {
                            File.WriteAllText(bakPath, cleaned, Utf8NoBom);
                        }

                        string inject = "\r\n\t\t<!-- TRIPPY-TERMINAL-VSCODE-START -->\r\n"
                            + "\t\t<link rel=\"stylesheet\" href=\"./trippy-vscode.css\">\r\n"
                            + "\t\t<script src=\"./trippy-vscode-config.js\" defer></script>\r\n"
                            + "\t\t<script src=\"./trippy-vscode.js\" defer></script>\r\n"
                            + "\t\t<!-- TRIPPY-TERMINAL-VSCODE-END -->\r\n\t</head>";

                        string nextHtml = Regex.Replace(cleaned, @"</head>", inject, RegexOptions.IgnoreCase);
                        File.WriteAllText(htmlPath, nextHtml, Utf8NoBom);
                        patched++;
                    }
                    else
                    {
                        if (cleaned != html)
                        {
                            File.WriteAllText(htmlPath, cleaned, Utf8NoBom);
                            patched++;
                        }
                        foreach (string f in assetFiles)
                        {
                            string dst = Path.Combine(wbDir, f);
                            if (File.Exists(dst))
                            {
                                try { File.Delete(dst); } catch { }
                            }
                        }
                    }
                }
                catch (UnauthorizedAccessException)
                {
                    LastVsCodeWorkbenchError = "VS Code folder requires Administrator permission (run Trippy Terminal as Admin once).";
                }
                catch (Exception ex)
                {
                    LastVsCodeWorkbenchError = ex.Message;
                }
            }
            return patched;
        }

        private static bool IsTrippyVsCodeImport(string uri)
        {
            if (string.IsNullOrEmpty(uri)) return false;
            return uri.IndexOf("trippy-vscode", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static int PatchVsCodeTerminals(ThemeInfo theme, UserPreferences prefs)
        {
            if (theme == null) return 0;
            List<string> paths = FindVsCodeSettingsPaths();
            int updatedCount = 0;
            string accentHex = ColorToHex(theme.AccentColor);
            string bgHex = string.IsNullOrEmpty(theme.BackgroundHex) ? "#13141F" : theme.BackgroundHex;
            int fontSize = (prefs != null) ? ClampInt(prefs.FontSize, 9, 18) : 11;
            bool hideBanner = (prefs == null || prefs.HidePowerShellBanner);
            bool animated = (prefs != null && prefs.VsCodeAnimatedVisuals);

            if (animated)
            {
                EnsureVsCodeAssets(theme, prefs);
            }

            // Direct CSP-safe workbench.html patch (no external extension needed!)
            PatchVsCodeWorkbenchHtml(animated);

            foreach (string path in paths)
            {
                try
                {
                    File.Copy(path, path + ".trippy.bak", true);
                    Dictionary<string, object> root = JsonHelper.ParseObject(File.ReadAllText(path, Utf8NoBom));
                    root["terminal.integrated.fontFamily"] = "JetBrainsMono Nerd Font";
                    root["terminal.integrated.fontSize"] = fontSize;
                    // DOM renderer + transparent bg lets our animated canvas show behind xterm cleanly!
                    root["terminal.integrated.gpuAcceleration"] = animated ? "off" : "on";

                    Dictionary<string, object> colors = EnsureDict(root, "workbench.colorCustomizations");
                    colors["terminal.background"] = animated ? "#00000000" : bgHex;
                    colors["terminal.foreground"] = "#ECE8F8";
                    colors["terminalCursor.foreground"] = accentHex;
                    colors["terminal.border"] = accentHex;
                    colors["terminal.selectionBackground"] = accentHex + "44";

                    if (hideBanner)
                    {
                        Dictionary<string, object> profiles = EnsureDict(root, "terminal.integrated.profiles.windows");
                        Dictionary<string, object> psProf = EnsureDict(profiles, "PowerShell");
                        psProf["source"] = "PowerShell";
                        psProf["args"] = new object[] { "-NoLogo" };
                    }

                    // Clean out any legacy vscode_custom_css.imports from earlier versions
                    object impObj;
                    if (root.TryGetValue("vscode_custom_css.imports", out impObj))
                    {
                        List<object> kept = new List<object>();
                        object[] arr = impObj as object[];
                        if (arr != null)
                        {
                            foreach (object item in arr)
                            {
                                string s = item != null ? item.ToString() : "";
                                if (!IsTrippyVsCodeImport(s) && s.Length > 0) kept.Add(s);
                            }
                        }
                        if (kept.Count > 0) root["vscode_custom_css.imports"] = kept.ToArray();
                        else root.Remove("vscode_custom_css.imports");
                    }

                    File.WriteAllText(path, JsonHelper.PrettySerialize(root), Utf8NoBom);
                    updatedCount++;
                }
                catch { }
            }
            return updatedCount;
        }

        public static void ResetVsCodeTerminals()
        {
            PatchVsCodeWorkbenchHtml(false);
            foreach (string path in FindVsCodeSettingsPaths())
            {
                try
                {
                    Dictionary<string, object> root = JsonHelper.ParseObject(File.ReadAllText(path, Utf8NoBom));
                    root.Remove("terminal.integrated.fontFamily");
                    root.Remove("terminal.integrated.fontSize");
                    root.Remove("terminal.integrated.gpuAcceleration");

                    Dictionary<string, object> colors = GetDict(root, "workbench.colorCustomizations");
                    if (colors != null)
                    {
                        colors.Remove("terminal.background");
                        colors.Remove("terminal.foreground");
                        colors.Remove("terminalCursor.foreground");
                        colors.Remove("terminal.border");
                        colors.Remove("terminal.selectionBackground");
                        if (colors.Count == 0) root.Remove("workbench.colorCustomizations");
                    }

                    Dictionary<string, object> profiles = GetDict(root, "terminal.integrated.profiles.windows");
                    if (profiles != null)
                    {
                        profiles.Remove("PowerShell");
                        if (profiles.Count == 0) root.Remove("terminal.integrated.profiles.windows");
                    }

                    object impObj;
                    if (root.TryGetValue("vscode_custom_css.imports", out impObj))
                    {
                        object[] arr = impObj as object[];
                        List<object> kept = new List<object>();
                        if (arr != null)
                        {
                            foreach (object item in arr)
                            {
                                string s = item != null ? item.ToString() : "";
                                if (!IsTrippyVsCodeImport(s) && s.Length > 0) kept.Add(s);
                            }
                        }
                        if (kept.Count > 0) root["vscode_custom_css.imports"] = kept.ToArray();
                        else root.Remove("vscode_custom_css.imports");
                    }

                    File.WriteAllText(path, JsonHelper.PrettySerialize(root), Utf8NoBom);
                }
                catch { }
            }
        }

        private static void SyncProfileListOverrides(Dictionary<string, object> profiles, UserPreferences prefs, bool isResetToDefault)
        {
            object listObj;
            if (profiles == null || !profiles.TryGetValue("list", out listObj)) return;
            object[] listArr = listObj as object[];
            if (listArr == null) return;

            foreach (object item in listArr)
            {
                Dictionary<string, object> prof = item as Dictionary<string, object>;
                if (prof == null) continue;

                // Remove per-profile overrides so Acrylic, Opacity, Padding & Scrollbar always apply cleanly
                if (!isResetToDefault)
                {
                    prof.Remove("useAcrylic");
                    prof.Remove("opacity");
                    if (prefs != null && prefs.SlimEdgesNoScrollbar)
                    {
                        prof.Remove("padding");
                        prof.Remove("scrollbarState");
                    }
                }

                // Toggle -NoLogo on PowerShell profiles to eliminate the copyright startup banner
                object cmdObj;
                if (prof.TryGetValue("commandline", out cmdObj) && cmdObj != null)
                {
                    string cmd = cmdObj.ToString();
                    bool isPs = cmd.IndexOf("powershell.exe", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                cmd.IndexOf("pwsh.exe", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (isPs)
                    {
                        bool wantNoLogo = !isResetToDefault && prefs != null && prefs.HidePowerShellBanner;
                        bool hasNoLogo = Regex.IsMatch(cmd, @"(?i)(^|\s)-NoLogo(\s|$)");
                        if (wantNoLogo && !hasNoLogo)
                        {
                            prof["commandline"] = cmd.TrimEnd() + " -NoLogo";
                        }
                        else if (!wantNoLogo && hasNoLogo)
                        {
                            prof["commandline"] = Regex.Replace(cmd, @"(?i)\s+-NoLogo\b", "").Trim();
                        }
                    }
                }
            }
        }

        public static void SetWindowOpacityLive(int opacity, bool? useAcrylic)
        {
            UserPreferences prefs = GetPreferences();
            prefs.WindowOpacity = ClampInt(opacity, 20, 100);
            if (useAcrylic.HasValue) prefs.UseAcrylic = useAcrylic.Value;
            SavePreferences(prefs);
            PatchWindowsTerminalVisualPrefs(prefs);
        }

        public static void PatchWindowsTerminalVisualPrefs(UserPreferences prefs)
        {
            string wtPath = FindWindowsTerminalSettingsPath();
            if (wtPath == null) return;
            try
            {
                Dictionary<string, object> root = JsonHelper.ParseObject(File.ReadAllText(wtPath, Utf8NoBom));
                Dictionary<string, object> profiles = EnsureDict(root, "profiles");
                Dictionary<string, object> defaults = EnsureDict(profiles, "defaults");

                defaults["useAcrylic"] = prefs.UseAcrylic;
                defaults["opacity"] = ClampInt(prefs.WindowOpacity, 20, 100);
                defaults["scrollbarState"] = prefs.SlimEdgesNoScrollbar ? "hidden" : "visible";
                defaults["padding"] = prefs.SlimEdgesNoScrollbar ? "0" : "4";
                root["alwaysShowTabs"] = !prefs.SlimEdgesNoScrollbar;

                Dictionary<string, object> font = EnsureDict(defaults, "font");
                font["size"] = ClampInt(prefs.FontSize, 9, 18);

                SyncProfileListOverrides(profiles, prefs, false);

                File.WriteAllText(wtPath, JsonHelper.PrettySerialize(root), Utf8NoBom);
            }
            catch { }
        }

        public static string GetActiveThemeId()
        {
            Dictionary<string, object> state = ReadState();
            object activeObj;
            if (state.TryGetValue("activeTheme", out activeObj) && activeObj != null)
            {
                return activeObj.ToString();
            }

            try
            {
                string wtPath = FindWindowsTerminalSettingsPath();
                if (wtPath != null)
                {
                    Dictionary<string, object> root = JsonHelper.ParseObject(File.ReadAllText(wtPath, Utf8NoBom));
                    Dictionary<string, object> profiles = GetDict(root, "profiles");
                    Dictionary<string, object> defaults = profiles != null ? GetDict(profiles, "defaults") : null;
                    object shaderObj;
                    if (defaults != null && defaults.TryGetValue("experimental.pixelShaderPath", out shaderObj) && shaderObj != null)
                    {
                        string shaderPath = shaderObj.ToString();
                        if (!string.IsNullOrWhiteSpace(shaderPath))
                        {
                            string fileName = Path.GetFileName(shaderPath.Replace('/', '\\'));
                            foreach (ThemeInfo t in GetThemes())
                            {
                                if (t.ShaderFileName != null && t.ShaderFileName.Equals(fileName, StringComparison.OrdinalIgnoreCase))
                                {
                                    return t.Id;
                                }
                            }
                        }
                    }
                }
            }
            catch { }

            return "default";
        }

        private static void SaveState(string themeId, string assetsVer, bool? stylizedBar)
        {
            Directory.CreateDirectory(AppStateDir);
            Dictionary<string, object> state = ReadState();
            state["activeTheme"] = themeId;
            if (!string.IsNullOrEmpty(assetsVer)) state["assetsVersion"] = assetsVer;
            if (stylizedBar.HasValue) state["stylizedStatusBar"] = stylizedBar.Value;
            state["updatedAt"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            File.WriteAllText(StateFilePath, JsonHelper.PrettySerialize(state), Utf8NoBom);
        }

        public static void EnsureBuiltInAssets(bool forceOverwrite)
        {
            Directory.CreateDirectory(ShadersDir);
            Directory.CreateDirectory(ClaudeDir);

            bool shouldOverwrite = forceOverwrite;
            if (!shouldOverwrite)
            {
                Dictionary<string, object> state = ReadState();
                object verObj;
                if (!state.TryGetValue("assetsVersion", out verObj) || verObj == null || verObj.ToString() != AssetsVersion)
                {
                    shouldOverwrite = true;
                }
            }

            HashSet<string> extractedStatus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<ThemeInfo> themes = GetThemes();
            foreach (ThemeInfo t in themes)
            {
                if (!string.IsNullOrEmpty(t.ShaderResourceName) && !string.IsNullOrEmpty(t.ShaderFileName))
                {
                    string dest = Path.Combine(ShadersDir, t.ShaderFileName);
                    if (shouldOverwrite || !File.Exists(dest))
                    {
                        ExtractEmbeddedResource(t.ShaderResourceName, dest, Encoding.ASCII);
                    }
                }
                if (!string.IsNullOrEmpty(t.StatuslineResourceName) && !string.IsNullOrEmpty(t.StatuslineFileName))
                {
                    if (extractedStatus.Add(t.StatuslineFileName))
                    {
                        string dest = Path.Combine(ClaudeDir, t.StatuslineFileName);
                        if (shouldOverwrite || !File.Exists(dest))
                        {
                            ExtractEmbeddedResource(t.StatuslineResourceName, dest, Utf8NoBom);
                        }
                    }
                }
            }

            if (shouldOverwrite)
            {
                SyncShaderPreferences(GetPreferences());
                SaveState(GetActiveThemeId(), AssetsVersion, null);
            }
        }

        private static void ExtractEmbeddedResource(string resourceName, string destPath, Encoding encoding)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream stream = asm.GetManifestResourceStream(resourceName))
            {
                if (stream == null) return;
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                {
                    string content = reader.ReadToEnd();
                    File.WriteAllText(destPath, content, encoding);
                }
            }
        }

        public static string ApplyTheme(ThemeInfo theme, bool applyWt, bool applyPrompt, bool enableStylizedBar)
        {
            if (theme == null) throw new ArgumentNullException("theme");

            EnsureBuiltInAssets(false);
            UserPreferences prefs = GetPreferences();
            SyncShaderPreferences(prefs);
            List<string> notes = new List<string>();

            if (applyWt)
            {
                string wtPath = FindWindowsTerminalSettingsPath();
                if (wtPath != null)
                {
                    string shaderPath = Path.Combine(ShadersDir, theme.ShaderFileName).Replace('\\', '/');
                    PatchWindowsTerminalApply(wtPath, shaderPath, theme.BackgroundHex, theme.Padding);
                    notes.Add("Windows Terminal");
                }
                else
                {
                    notes.Add("Windows Terminal (not found)");
                }
            }

            if (enableStylizedBar)
            {
                string cmd = GetLiveStatuslineCommand();
                PatchClaudeStatusline(cmd);
                PatchAgyCliStatusline(cmd);
                notes.Add("Stylized Bar ON");
            }
            else
            {
                RemoveClaudeStatusline();
                RemoveAgyCliStatusline();
                notes.Add("Stylized Bar OFF");
            }

            if (applyPrompt && !string.IsNullOrEmpty(theme.PromptStyle) && theme.PromptStyle != "none")
            {
                string block = GetPromptBlockForStyle(theme.PromptStyle);
                PatchPowerShellProfiles(block);
                notes.Add("PS Prompt");
            }

            if (prefs.SyncVsCodeTerminal)
            {
                int vsCount = PatchVsCodeTerminals(theme, prefs);
                if (vsCount > 0) notes.Add("VS Code");
            }

            SaveState(theme.Id, AssetsVersion, enableStylizedBar);
            return "Applied \"" + theme.DisplayName + "\" (" + string.Join(", ", notes.ToArray()) + ").";
        }

        public static string ResetToDefault(bool resetWt, bool resetPrompt, bool resetStatusline)
        {
            List<string> notes = new List<string>();

            if (resetWt)
            {
                string wtPath = FindWindowsTerminalSettingsPath();
                if (wtPath != null)
                {
                    PatchWindowsTerminalDefault(wtPath);
                    notes.Add("Windows Terminal");
                }
                if (FindVsCodeSettingsPaths().Count > 0)
                {
                    ResetVsCodeTerminals();
                    notes.Add("VS Code");
                }
            }

            if (resetStatusline)
            {
                RemoveClaudeStatusline();
                RemoveAgyCliStatusline();
                notes.Add("Stylized Bar OFF");
            }

            if (resetPrompt)
            {
                PatchPowerShellProfiles(null);
                notes.Add("PS Prompt");
            }

            if (resetWt)
            {
                UserPreferences resetPrefs = GetPreferences();
                resetPrefs.WindowOpacity = 100;
                resetPrefs.UseAcrylic = false;
                SavePreferences(resetPrefs);
            }
            SaveState("default", AssetsVersion, null);
            return "Reset to Default (" + string.Join(", ", notes.ToArray()) + ").";
        }

        private static Dictionary<string, object> GetDict(Dictionary<string, object> parent, string key)
        {
            object obj;
            if (parent != null && parent.TryGetValue(key, out obj))
            {
                return obj as Dictionary<string, object>;
            }
            return null;
        }

        private static Dictionary<string, object> EnsureDict(Dictionary<string, object> parent, string key)
        {
            Dictionary<string, object> d = GetDict(parent, key);
            if (d == null)
            {
                d = new Dictionary<string, object>();
                parent[key] = d;
            }
            return d;
        }

        private static void PatchWindowsTerminalApply(string wtPath, string shaderForwardPath, string bgHex, string padding)
        {
            Directory.CreateDirectory(AppStateDir);
            string firstBackup = Path.Combine(AppStateDir, "wt-settings-first-backup.json");
            if (!File.Exists(firstBackup))
            {
                File.Copy(wtPath, firstBackup, false);
            }
            File.Copy(wtPath, wtPath + ".trippy.bak", true);

            Dictionary<string, object> root = JsonHelper.ParseObject(File.ReadAllText(wtPath, Utf8NoBom));
            Dictionary<string, object> profiles = EnsureDict(root, "profiles");
            Dictionary<string, object> defaults = EnsureDict(profiles, "defaults");

            UserPreferences prefs = GetPreferences();
            root["alwaysShowTabs"] = !prefs.SlimEdgesNoScrollbar;
            defaults["experimental.retroTerminalEffect"] = false;
            defaults["experimental.pixelShaderPath"] = shaderForwardPath;
            defaults["scrollbarState"] = prefs.SlimEdgesNoScrollbar ? "hidden" : "visible";
            defaults["padding"] = prefs.SlimEdgesNoScrollbar ? "0" : (string.IsNullOrEmpty(padding) ? "4" : padding);
            defaults["background"] = string.IsNullOrEmpty(bgHex) ? "#13141F" : bgHex;

            Dictionary<string, object> font = EnsureDict(defaults, "font");
            font["face"] = "JetBrainsMono Nerd Font";
            font["size"] = ClampInt(prefs.FontSize, 9, 18);
            defaults["useAcrylic"] = prefs.UseAcrylic;
            defaults["opacity"] = ClampInt(prefs.WindowOpacity, 20, 100);

            SyncProfileListOverrides(profiles, prefs, false);

            File.WriteAllText(wtPath, JsonHelper.PrettySerialize(root), Utf8NoBom);
        }

        private static void PatchWindowsTerminalDefault(string wtPath)
        {
            File.Copy(wtPath, wtPath + ".trippy.bak", true);
            Dictionary<string, object> root = JsonHelper.ParseObject(File.ReadAllText(wtPath, Utf8NoBom));
            Dictionary<string, object> profiles = EnsureDict(root, "profiles");
            Dictionary<string, object> defaults = EnsureDict(profiles, "defaults");

            root["alwaysShowTabs"] = true;
            defaults.Remove("experimental.pixelShaderPath");
            defaults.Remove("experimental.retroTerminalEffect");
            defaults.Remove("background");
            defaults.Remove("padding");
            defaults["useAcrylic"] = false;
            defaults["opacity"] = 100;
            defaults["scrollbarState"] = "visible";

            SyncProfileListOverrides(profiles, null, true);

            File.WriteAllText(wtPath, JsonHelper.PrettySerialize(root), Utf8NoBom);
        }

        private static void PatchClaudeStatusline(string command)
        {
            Directory.CreateDirectory(ClaudeDir);
            string settingsPath = Path.Combine(ClaudeDir, "settings.json");
            Dictionary<string, object> root = File.Exists(settingsPath)
                ? JsonHelper.ParseObject(File.ReadAllText(settingsPath, Utf8NoBom))
                : new Dictionary<string, object>();

            Dictionary<string, object> statusLine = new Dictionary<string, object>();
            statusLine["type"] = "command";
            statusLine["command"] = command;
            root["statusLine"] = statusLine;

            File.WriteAllText(settingsPath, JsonHelper.PrettySerialize(root), Utf8NoBom);
        }

        public static string GetLiveStatuslineCommand()
        {
            EnsureBuiltInAssets(false);
            string statusPath = Path.Combine(ClaudeDir, "trippy-statusline.js").Replace('\\', '/');
            return "node " + statusPath;
        }

        public static string GetStatuslineCommandForTheme(ThemeInfo theme)
        {
            // Unified script reads activeTheme live from ~/.trippy-terminal/state.json on every redraw!
            return GetLiveStatuslineCommand();
        }

        public static string GetAgyStatuslineSlashCommand(ThemeInfo theme)
        {
            return "/statusline " + GetLiveStatuslineCommand();
        }

        public static void EnableClaudeStatuslineForTheme(ThemeInfo theme)
        {
            PatchClaudeStatusline(GetLiveStatuslineCommand());
        }

        public static void EnableAgyCliStatuslineForTheme(ThemeInfo theme)
        {
            PatchAgyCliStatusline(GetLiveStatuslineCommand());
        }

        public static bool IsAgyCliStatuslineConfigured()
        {
            try
            {
                if (!File.Exists(AgyCliSettingsPath)) return false;
                Dictionary<string, object> root = JsonHelper.ParseObject(File.ReadAllText(AgyCliSettingsPath, Utf8NoBom));
                return root.ContainsKey("statusLine");
            }
            catch { return false; }
        }

        private static void PatchAgyCliStatusline(string command)
        {
            if (!Directory.Exists(AgyCliDir)) return;
            Dictionary<string, object> root = File.Exists(AgyCliSettingsPath)
                ? JsonHelper.ParseObject(File.ReadAllText(AgyCliSettingsPath, Utf8NoBom))
                : new Dictionary<string, object>();

            Dictionary<string, object> statusLine = new Dictionary<string, object>();
            statusLine["type"] = "command";
            statusLine["command"] = command;
            root["statusLine"] = statusLine;

            File.WriteAllText(AgyCliSettingsPath, JsonHelper.PrettySerialize(root), Utf8NoBom);
        }

        public static void RemoveAgyCliStatusline()
        {
            if (!File.Exists(AgyCliSettingsPath)) return;
            try
            {
                Dictionary<string, object> root = JsonHelper.ParseObject(File.ReadAllText(AgyCliSettingsPath, Utf8NoBom));
                if (root.ContainsKey("statusLine"))
                {
                    root.Remove("statusLine");
                    File.WriteAllText(AgyCliSettingsPath, JsonHelper.PrettySerialize(root), Utf8NoBom);
                }
            }
            catch { }
        }

        public static bool IsClaudeStatuslineConfigured()
        {
            try
            {
                string settingsPath = Path.Combine(ClaudeDir, "settings.json");
                if (!File.Exists(settingsPath)) return false;
                Dictionary<string, object> root = JsonHelper.ParseObject(File.ReadAllText(settingsPath, Utf8NoBom));
                return root.ContainsKey("statusLine");
            }
            catch { return false; }
        }

        public static bool IsCodexStatusBarConfigured()
        {
            try
            {
                string codexCfg = Path.Combine(UserProfileDir, @".codex\config.toml");
                if (!File.Exists(codexCfg)) return false;
                string raw = File.ReadAllText(codexCfg, Utf8NoBom);
                return raw.IndexOf("status_line", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            catch { return false; }
        }

        public static void EnableCodexStatusBar()
        {
            string codexDir = Path.Combine(UserProfileDir, ".codex");
            Directory.CreateDirectory(codexDir);
            string codexCfg = Path.Combine(codexDir, "config.toml");
            string statusLineLine = "status_line = [\"model-with-reasoning\", \"context-remaining\", \"current-dir\", \"git-branch\"]";

            string content = File.Exists(codexCfg) ? File.ReadAllText(codexCfg, Utf8NoBom) : "";
            if (Regex.IsMatch(content, @"(?m)^\s*status_line\s*=.*$"))
            {
                content = Regex.Replace(content, @"(?m)^\s*status_line\s*=.*$", statusLineLine);
            }
            else if (Regex.IsMatch(content, @"(?m)^\s*\[tui\]\s*$"))
            {
                content = Regex.Replace(content, @"(?m)^\s*\[tui\]\s*$", "[tui]\n" + statusLineLine);
            }
            else
            {
                content = content.TrimEnd('\r', '\n');
                if (content.Length > 0) content += "\n\n";
                content += "[tui]\n" + statusLineLine + "\n";
            }
            File.WriteAllText(codexCfg, content, Utf8NoBom);
        }

        public static string GetAiCliSetupPrompt(string cliName, ThemeInfo theme)
        {
            string cmd = GetStatuslineCommandForTheme(theme);
            string themeName = (theme != null) ? theme.DisplayName : "Trippy Terminal";
            return "Set up my " + cliName + " status bar for the \"" + themeName + "\" theme from Trippy Terminal.\n"
                + "1. If " + cliName + " supports an external statusline command (stdin JSON -> single-line ANSI truecolor output), configure it to run:\n"
                + "   " + cmd + "\n"
                + "2. If " + cliName + " does NOT support external statusline scripts, enable and configure its built-in status bar / footer to show my model, context usage, current directory, git branch, and time using colors matching \"" + themeName + "\".\n"
                + "Please apply the config change automatically (or give me the exact slash command to run).";
        }

        public static void RemoveClaudeStatusline()
        {
            string settingsPath = Path.Combine(ClaudeDir, "settings.json");
            if (!File.Exists(settingsPath)) return;
            Dictionary<string, object> root = JsonHelper.ParseObject(File.ReadAllText(settingsPath, Utf8NoBom));
            if (root.ContainsKey("statusLine"))
            {
                root.Remove("statusLine");
                File.WriteAllText(settingsPath, JsonHelper.PrettySerialize(root), Utf8NoBom);
            }
        }

        private static void PatchPowerShellProfiles(string newThemeBlock)
        {
            List<string> profilePaths = GetPowerShellProfilePaths();
            foreach (string profilePath in profilePaths)
            {
                string dir = Path.GetDirectoryName(profilePath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

                string content = File.Exists(profilePath) ? File.ReadAllText(profilePath, Utf8NoBom) : "";

                content = Regex.Replace(content, @"(?s)\r?\n?# --- TRIPPY-TERMINAL-THEME START ---.*?# --- TRIPPY-TERMINAL-THEME END ---\r?\n?", "\n");
                content = Regex.Replace(content, @"(?s)\r?\n?# --- WINTER CAMPFIRE TERMINAL PROMPT ---.*?# --- END WINTER CAMPFIRE TERMINAL PROMPT ---\r?\n?", "\n");
                content = Regex.Replace(content, @"(?s)\r?\n?# --- TRIPPY TERMINAL PROMPT ---.*?\r?\n\}\r?\n?", "\n");

                content = content.TrimEnd('\r', '\n');
                if (!string.IsNullOrEmpty(newThemeBlock))
                {
                    if (content.Length > 0) content += "\n\n";
                    string clearBannerLine = GetPreferences().HidePowerShellBanner
                        ? "if (-not $global:__trippyBannerCleared) { $global:__trippyBannerCleared = $true; Clear-Host }\n"
                        : "";
                    content += "# --- TRIPPY-TERMINAL-THEME START ---\n" + clearBannerLine + newThemeBlock.Trim() + "\n# --- TRIPPY-TERMINAL-THEME END ---\n";
                }
                else if (content.Length > 0)
                {
                    content += "\n";
                }

                File.WriteAllText(profilePath, content, Utf8NoBom);
            }
        }

        private static string BuildGradientBoxPrompt(string stopsLiteral, int iconCode, int promptGlyphCode, bool useKatakanaPrefix)
        {
            string kataPart = useKatakanaPrefix
                ? @"    $kata = @([char]0xFF71,[char]0xFF72,[char]0xFF73,[char]0xFF75,[char]0xFF76,[char]0xFF77,[char]0xFF7B,[char]0xFF7C,[char]0xFF80,'0','1','7','9',':','+','Z','N','R')
    $rain = """"
    for ($m = 0; $m -lt 5; $m++) { $rain += $kata[(Get-Random -Maximum $kata.Count)] }
    Write-Host ""$e[38;2;$($c2[0]);$($c2[1]);$($c2[2])m$rain $rst"" -NoNewline
"
                : "";

            string iconExpr = (iconCode > 0xFFFF)
                ? "[char]::ConvertFromUtf32(" + iconCode + ")"
                : "[char]" + iconCode;
            string promptGlyphExpr = (promptGlyphCode > 0xFFFF)
                ? "[char]::ConvertFromUtf32(" + promptGlyphCode + ")"
                : "[char]" + promptGlyphCode;

            return
@"[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
function Get-TrippyStopColor {
    param([double]$t)
    $stops = @(" + stopsLiteral + @")
    $u = $t - [Math]::Floor($t)
    $scaled = $u * $stops.Count
    $i = [int][Math]::Floor($scaled) % $stops.Count
    $j = ($i + 1) % $stops.Count
    $f = $scaled - [Math]::Floor($scaled)
    return @(
        [int]($stops[$i][0] + ($stops[$j][0] - $stops[$i][0]) * $f),
        [int]($stops[$i][1] + ($stops[$j][1] - $stops[$i][1]) * $f),
        [int]($stops[$i][2] + ($stops[$j][2] - $stops[$i][2]) * $f)
    )
}
function Write-TrippyBox {
    param([string]$Icon, [string]$Text, [double]$Phase)
    $e = [char]27
    $tint = Get-TrippyStopColor $Phase
    $bgR = [int]($tint[0] * 0.20); $bgG = [int]($tint[1] * 0.20); $bgB = [int]($tint[2] * 0.20)
    $bg  = ""$e[48;2;$bgR;$bgG;${bgB}m""
    $cap = ""$e[38;2;$bgR;$bgG;${bgB}m""
    $rst = ""$e[0m""
    $lCap = [char]0xE0B6; $rCap = [char]0xE0B4
    Write-Host ""$cap$lCap$bg$e[38;2;$($tint[0]);$($tint[1]);$($tint[2])m$Icon "" -NoNewline
    for ($k = 0; $k -lt $Text.Length; $k++) {
        $c = Get-TrippyStopColor ($Phase + 0.05 + $k * 0.03)
        Write-Host ""$bg$e[38;2;$($c[0]);$($c[1]);$($c[2])m$($Text[$k])"" -NoNewline
    }
    Write-Host ""$rst$cap$rCap$rst"" -NoNewline
}
function prompt {
    $e     = [char]27; $rst = ""$e[0m""
    $phase = ((Get-Date).TimeOfDay.TotalSeconds / 7.0) % 1.0
    $icon  = " + iconExpr + @"
    $pg    = " + promptGlyphExpr + @"
    $clock = [char]::ConvertFromUtf32(0x1F552)
    $p = $PWD.Path.Replace($env:USERPROFILE, ""~"")
    $now = Get-Date -Format ""hh:mm:ss tt""
    $branch = """"
    $cur = $PWD.Path
    for ($d = 0; $d -lt 5; $d++) {
        $headFile = Join-Path $cur "".git\HEAD""
        if (Test-Path $headFile) {
            $head = (Get-Content $headFile -TotalCount 1).Trim()
            if ($head.StartsWith(""ref: refs/heads/"")) { $branch = $head.Substring(16) } else { $branch = $head.Substring(0, [Math]::Min(7, $head.Length)) }
            break
        }
        $parent = Split-Path $cur -Parent
        if (-not $parent -or $parent -eq $cur) { break }
        $cur = $parent
    }
    $c1 = Get-TrippyStopColor $phase
    $c2 = Get-TrippyStopColor ($phase + 0.45)
    $topL = [char]0x256D; $botL = [char]0x2570; $horz = [char]0x2500; $chev = [char]0x276F
    Write-Host ""$e[38;2;$($c1[0]);$($c1[1]);$($c1[2])m$topL$horz$rst"" -NoNewline
" + kataPart + @"    Write-TrippyBox -Icon $icon -Text $p -Phase $phase
    if ($branch) {
        Write-Host ""$e[38;2;$($c2[0]);$($c2[1]);$($c2[2])m$horz$rst"" -NoNewline
        Write-TrippyBox -Icon ""*"" -Text $branch -Phase ($phase + 0.33)
    }
    Write-Host ""$e[38;2;$($c1[0]);$($c1[1]);$($c1[2])m$horz$rst"" -NoNewline
    Write-TrippyBox -Icon $clock -Text $now -Phase ($phase + 0.66)
    Write-Host """"
    Write-Host ""$e[38;2;$($c2[0]);$($c2[1]);$($c2[2])m$botL$horz$pg $chev $rst"" -NoNewline
    return "" ""
}";
        }

        public static string GetPromptBlockForStyle(string style)
        {
            if (style == "trippy")
            {
                return
@"[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
function prompt {
    $arrow = [char]0x279C
    $bolt  = [char]0x26A1
    $tri   = [char]0x25B6
    $p = $PWD.Path.Replace($env:USERPROFILE, ""~"")
    Write-Host ""$arrow "" -NoNewline -ForegroundColor Magenta
    Write-Host ""$p "" -NoNewline -ForegroundColor Cyan
    Write-Host ""$bolt"" -ForegroundColor Yellow
    Write-Host ""$tri "" -NoNewline -ForegroundColor Green
    return "" ""
}";
            }

            if (style == "winter")
            {
                return BuildGradientBoxPrompt(
                    "@(255,45,72),@(255,98,66),@(255,212,96),@(52,240,128),@(0,198,118),@(255,68,108)",
                    0x1F332, 0x1F525, false);
            }

            if (style == "pixel-snow")
            {
                return BuildGradientBoxPrompt(
                    "@(120,185,255),@(210,236,255),@(85,140,245),@(165,215,255)",
                    0x2744, 0x2744, false);
            }

            if (style == "matrix-aurora")
            {
                return BuildGradientBoxPrompt(
                    "@(20,255,110),@(0,235,195),@(125,105,255),@(0,220,95),@(160,255,205)",
                    0xFF71, 0xFF76, true);
            }

            if (style == "midnight-fireworks")
            {
                return BuildGradientBoxPrompt(
                    "@(255,70,120),@(255,210,65),@(65,230,255),@(190,95,255),@(255,120,50)",
                    0x1F386, 0x2728, false);
            }

            if (style == "liquid-gold")
            {
                return BuildGradientBoxPrompt(
                    "@(255,215,70),@(255,175,30),@(255,245,175),@(218,152,24)",
                    0x1F451, 0x2726, false);
            }

            if (style == "rgb-hyperdrive")
            {
                return BuildGradientBoxPrompt(
                    "@(255,45,75),@(255,175,25),@(60,245,110),@(35,210,255),@(175,75,255),@(255,65,195)",
                    0x1F308, 0x26A1, false);
            }

            if (style == "sakura-pink")
            {
                return BuildGradientBoxPrompt(
                    "@(255,80,165),@(255,150,205),@(255,210,232),@(235,60,150)",
                    0x1F338, 0x273F, false);
            }

            if (style == "purple-ocean")
            {
                return BuildGradientBoxPrompt(
                    "@(180,95,255),@(125,80,255),@(225,145,255),@(140,55,225)",
                    0x1F30A, 0x1F319, false);
            }

            if (style == "cyber-synthwave")
            {
                return BuildGradientBoxPrompt(
                    "@(255,42,165),@(255,165,40),@(30,235,255),@(185,60,255)",
                    0x1F306, 0x26A1, false);
            }

            if (style == "volcanic-lava")
            {
                return BuildGradientBoxPrompt(
                    "@(255,55,20),@(255,135,20),@(255,225,85),@(215,30,15)",
                    0x1F30B, 0x1F525, false);
            }

            if (style == "cosmic-blackhole")
            {
                return BuildGradientBoxPrompt(
                    "@(255,175,70),@(255,105,35),@(135,175,255),@(185,110,255)",
                    0x1F30C, 0x2726, false);
            }

            return null;
        }
    }
}

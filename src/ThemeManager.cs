using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace TrippyTerminal
{
    public class ThemeInfo
    {
        public string Id;
        public string[] Aliases;
        public string DisplayName;
        public string Description;
        public string ShaderFileName;
        public string ShaderResourceName;
        public string StatuslineFileName;
        public string StatuslineResourceName;
        public string BackgroundHex;
        public string Padding;
        public string PromptStyle;
        public Color PreviewColor1;
        public Color PreviewColor2;
        public Color PreviewColor3;
        public Color AccentColor;
        public bool IsCustom;

        public override string ToString()
        {
            return DisplayName;
        }
    }

    public static class ThemeManager
    {
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        public static string UserProfileDir
        {
            get { return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); }
        }

        public static string ShadersDir
        {
            get { return Path.Combine(UserProfileDir, ".terminal-shaders"); }
        }

        public static string ClaudeDir
        {
            get { return Path.Combine(UserProfileDir, ".claude"); }
        }

        public static string AppStateDir
        {
            get { return Path.Combine(UserProfileDir, ".trippy-terminal"); }
        }

        public static string StateFilePath
        {
            get { return Path.Combine(AppStateDir, "state.json"); }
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

        public static List<ThemeInfo> GetThemes()
        {
            List<ThemeInfo> list = new List<ThemeInfo>();

            ThemeInfo aurora = new ThemeInfo();
            aurora.Id = "trippy-aurora";
            aurora.Aliases = new string[] { "trippy", "aurora", "crt", "tokyo" };
            aurora.DisplayName = "Trippy Aurora";
            aurora.Description = "Wavy neon aurora + RGB chromatic split + CRT scanlines + rainbow statusline";
            aurora.ShaderFileName = "crt-chromatic.hlsl";
            aurora.ShaderResourceName = "crt-chromatic.hlsl";
            aurora.StatuslineFileName = "agy-tokyo-trippy.js";
            aurora.StatuslineResourceName = "agy-tokyo-trippy.js";
            aurora.BackgroundHex = "#13141F";
            aurora.Padding = "4";
            aurora.PromptStyle = "trippy";
            aurora.PreviewColor1 = Color.FromArgb(88, 22, 132);
            aurora.PreviewColor2 = Color.FromArgb(14, 118, 138);
            aurora.PreviewColor3 = Color.FromArgb(145, 22, 92);
            aurora.AccentColor = Color.FromArgb(182, 86, 255);
            aurora.IsCustom = false;
            list.Add(aurora);

            ThemeInfo winter = new ThemeInfo();
            winter.Id = "winter-campfire";
            winter.Aliases = new string[] { "winter", "campfire", "fire", "christmas", "holiday" };
            winter.DisplayName = "Winter Campfire";
            winter.Description = "Falling snow + center campfire & sparks + red/green rainbow boxed UI";
            winter.ShaderFileName = "winter-campfire.hlsl";
            winter.ShaderResourceName = "winter-campfire.hlsl";
            winter.StatuslineFileName = "agy-winter-campfire.js";
            winter.StatuslineResourceName = "agy-winter-campfire.js";
            winter.BackgroundHex = "#0A101D";
            winter.Padding = "6";
            winter.PromptStyle = "winter";
            winter.PreviewColor1 = Color.FromArgb(16, 28, 56);
            winter.PreviewColor2 = Color.FromArgb(228, 92, 24);
            winter.PreviewColor3 = Color.FromArgb(22, 168, 86);
            winter.AccentColor = Color.FromArgb(238, 84, 58);
            winter.IsCustom = false;
            list.Add(winter);

            ThemeInfo pixelSnow = new ThemeInfo();
            pixelSnow.Id = "pixel-snow";
            pixelSnow.Aliases = new string[] { "snow", "pixel", "pixelsnow", "pixel-snow" };
            pixelSnow.DisplayName = "Pixel Snow";
            pixelSnow.Description = "Retro chunky 2px pixel snowfall + deep navy tint + glittering snowflake bar";
            pixelSnow.ShaderFileName = "pixel-snow.hlsl";
            pixelSnow.ShaderResourceName = "pixel-snow.hlsl";
            pixelSnow.StatuslineFileName = "tokyo-trippy-statusline.js";
            pixelSnow.StatuslineResourceName = "tokyo-trippy-statusline.js";
            pixelSnow.BackgroundHex = "#070B18";
            pixelSnow.Padding = "4";
            pixelSnow.PromptStyle = "pixel-snow";
            pixelSnow.PreviewColor1 = Color.FromArgb(10, 18, 48);
            pixelSnow.PreviewColor2 = Color.FromArgb(72, 130, 224);
            pixelSnow.PreviewColor3 = Color.FromArgb(185, 222, 255);
            pixelSnow.AccentColor = Color.FromArgb(88, 166, 255);
            pixelSnow.IsCustom = false;
            list.Add(pixelSnow);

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
                    custom.Description = "Custom HLSL shader from ~/.terminal-shaders/" + fileName;
                    custom.ShaderFileName = fileName;
                    custom.ShaderResourceName = null;
                    custom.StatuslineFileName = null;
                    custom.StatuslineResourceName = null;
                    custom.BackgroundHex = "#10131C";
                    custom.Padding = "4";
                    custom.PromptStyle = "none";
                    custom.PreviewColor1 = Color.FromArgb(24, 34, 54);
                    custom.PreviewColor2 = Color.FromArgb(52, 152, 148);
                    custom.PreviewColor3 = Color.FromArgb(118, 92, 212);
                    custom.AccentColor = Color.FromArgb(72, 198, 178);
                    custom.IsCustom = true;
                    list.Add(custom);
                }
            }

            return list;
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

        public static string GetActiveThemeId()
        {
            try
            {
                if (File.Exists(StateFilePath))
                {
                    Dictionary<string, object> state = JsonHelper.ParseObject(File.ReadAllText(StateFilePath, Utf8NoBom));
                    object activeObj;
                    if (state.TryGetValue("activeTheme", out activeObj) && activeObj != null)
                    {
                        return activeObj.ToString();
                    }
                }
            }
            catch { }

            // Fallback: detect from Windows Terminal settings.json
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

        private static void SaveActiveThemeId(string themeId)
        {
            Directory.CreateDirectory(AppStateDir);
            Dictionary<string, object> state = new Dictionary<string, object>();
            state["activeTheme"] = themeId;
            state["updatedAt"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            File.WriteAllText(StateFilePath, JsonHelper.PrettySerialize(state), Utf8NoBom);
        }

        public static void EnsureBuiltInAssets(bool overwrite)
        {
            Directory.CreateDirectory(ShadersDir);
            Directory.CreateDirectory(ClaudeDir);

            List<ThemeInfo> themes = GetThemes();
            foreach (ThemeInfo t in themes)
            {
                if (!string.IsNullOrEmpty(t.ShaderResourceName) && !string.IsNullOrEmpty(t.ShaderFileName))
                {
                    string dest = Path.Combine(ShadersDir, t.ShaderFileName);
                    if (overwrite || !File.Exists(dest))
                    {
                        ExtractEmbeddedResource(t.ShaderResourceName, dest, Encoding.ASCII);
                    }
                }
                if (!string.IsNullOrEmpty(t.StatuslineResourceName) && !string.IsNullOrEmpty(t.StatuslineFileName))
                {
                    string dest = Path.Combine(ClaudeDir, t.StatuslineFileName);
                    if (overwrite || !File.Exists(dest))
                    {
                        ExtractEmbeddedResource(t.StatuslineResourceName, dest, Utf8NoBom);
                    }
                }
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

        public static string ApplyTheme(ThemeInfo theme, bool applyWt, bool applyPrompt, bool applyStatusline)
        {
            if (theme == null) throw new ArgumentNullException("theme");

            EnsureBuiltInAssets(false);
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

            if (applyStatusline && !string.IsNullOrEmpty(theme.StatuslineFileName))
            {
                string statusPath = Path.Combine(ClaudeDir, theme.StatuslineFileName).Replace('\\', '/');
                PatchClaudeStatusline(statusPath);
                notes.Add("Statusline");
            }

            if (applyPrompt && !string.IsNullOrEmpty(theme.PromptStyle) && theme.PromptStyle != "none")
            {
                string block = GetPromptBlockForStyle(theme.PromptStyle);
                PatchPowerShellProfiles(block);
                notes.Add("PS Prompt");
            }

            SaveActiveThemeId(theme.Id);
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
            }

            if (resetStatusline)
            {
                RemoveClaudeStatusline();
                notes.Add("Statusline");
            }

            if (resetPrompt)
            {
                PatchPowerShellProfiles(null);
                notes.Add("PS Prompt");
            }

            SaveActiveThemeId("default");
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

            root["alwaysShowTabs"] = false;
            defaults["experimental.retroTerminalEffect"] = false;
            defaults["experimental.pixelShaderPath"] = shaderForwardPath;
            defaults["scrollbarState"] = "hidden";
            defaults["padding"] = string.IsNullOrEmpty(padding) ? "4" : padding;
            defaults["background"] = string.IsNullOrEmpty(bgHex) ? "#13141F" : bgHex;

            Dictionary<string, object> font = EnsureDict(defaults, "font");
            if (!font.ContainsKey("face")) font["face"] = "JetBrainsMono Nerd Font";
            if (!font.ContainsKey("size")) font["size"] = 11;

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
            defaults["scrollbarState"] = "visible";

            File.WriteAllText(wtPath, JsonHelper.PrettySerialize(root), Utf8NoBom);
        }

        private static void PatchClaudeStatusline(string statusForwardPath)
        {
            Directory.CreateDirectory(ClaudeDir);
            string settingsPath = Path.Combine(ClaudeDir, "settings.json");
            Dictionary<string, object> root = File.Exists(settingsPath)
                ? JsonHelper.ParseObject(File.ReadAllText(settingsPath, Utf8NoBom))
                : new Dictionary<string, object>();

            Dictionary<string, object> statusLine = new Dictionary<string, object>();
            statusLine["type"] = "command";
            statusLine["command"] = "node " + statusForwardPath;
            root["statusLine"] = statusLine;

            File.WriteAllText(settingsPath, JsonHelper.PrettySerialize(root), Utf8NoBom);
        }

        private static void RemoveClaudeStatusline()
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

                // Cleanly strip any managed or legacy theme prompt blocks while preserving user's other lines (e.g. oh-my-posh)
                content = Regex.Replace(content, @"(?s)\r?\n?# --- TRIPPY-TERMINAL-THEME START ---.*?# --- TRIPPY-TERMINAL-THEME END ---\r?\n?", "\n");
                content = Regex.Replace(content, @"(?s)\r?\n?# --- WINTER CAMPFIRE TERMINAL PROMPT ---.*?# --- END WINTER CAMPFIRE TERMINAL PROMPT ---\r?\n?", "\n");
                content = Regex.Replace(content, @"(?s)\r?\n?# --- TRIPPY TERMINAL PROMPT ---.*?\r?\n\}\r?\n?", "\n");

                content = content.TrimEnd('\r', '\n');
                if (!string.IsNullOrEmpty(newThemeBlock))
                {
                    if (content.Length > 0) content += "\n\n";
                    content += "# --- TRIPPY-TERMINAL-THEME START ---\n" + newThemeBlock.Trim() + "\n# --- TRIPPY-TERMINAL-THEME END ---\n";
                }
                else if (content.Length > 0)
                {
                    content += "\n";
                }

                File.WriteAllText(profilePath, content, Utf8NoBom);
            }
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
                return
@"[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
function Get-WinterRainbowColor {
    param([double]$t)
    $stops = @(
        @(255,  45,  72),
        @(255,  98,  66),
        @(255, 212,  96),
        @( 52, 240, 128),
        @(  0, 198, 118),
        @(255,  68, 108)
    )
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
function Write-WinterBox {
    param([string]$Icon, [string]$Text, [double]$Phase)
    $e = [char]27
    $tint = Get-WinterRainbowColor $Phase
    $bgR = [int]($tint[0] * 0.22); $bgG = [int]($tint[1] * 0.22); $bgB = [int]($tint[2] * 0.22)
    $bg  = ""$e[48;2;$bgR;$bgG;${bgB}m""
    $cap = ""$e[38;2;$bgR;$bgG;${bgB}m""
    $rst = ""$e[0m""
    $lCap = [char]0xE0B6; $rCap = [char]0xE0B4
    Write-Host ""$cap$lCap$bg$e[38;2;$($tint[0]);$($tint[1]);$($tint[2])m$Icon "" -NoNewline
    for ($k = 0; $k -lt $Text.Length; $k++) {
        $c = Get-WinterRainbowColor ($Phase + 0.06 + $k * 0.03)
        Write-Host ""$bg$e[38;2;$($c[0]);$($c[1]);$($c[2])m$($Text[$k])"" -NoNewline
    }
    Write-Host ""$rst$cap$rCap$rst"" -NoNewline
}
function prompt {
    $e     = [char]27; $rst = ""$e[0m""
    $phase = ((Get-Date).TimeOfDay.TotalSeconds / 8.0) % 1.0
    $snow  = [char]0x2744
    $fire  = [char]::ConvertFromUtf32(0x1F525)
    $clock = [char]::ConvertFromUtf32(0x1F552)
    $tree  = [char]::ConvertFromUtf32(0x1F332)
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
    $c1 = Get-WinterRainbowColor $phase
    $c2 = Get-WinterRainbowColor ($phase + 0.45)
    $topL = [char]0x256D; $botL = [char]0x2570; $horz = [char]0x2500; $chev = [char]0x276F
    Write-Host ""$e[38;2;$($c1[0]);$($c1[1]);$($c1[2])m$topL$horz$rst"" -NoNewline
    Write-WinterBox -Icon $snow -Text $p -Phase $phase
    if ($branch) {
        Write-Host ""$e[38;2;$($c2[0]);$($c2[1]);$($c2[2])m$horz$rst"" -NoNewline
        Write-WinterBox -Icon $tree -Text $branch -Phase ($phase + 0.33)
    }
    Write-Host ""$e[38;2;$($c1[0]);$($c1[1]);$($c1[2])m$horz$rst"" -NoNewline
    Write-WinterBox -Icon $clock -Text $now -Phase ($phase + 0.66)
    Write-Host """"
    Write-Host ""$e[38;2;$($c2[0]);$($c2[1]);$($c2[2])m$botL$horz$fire $chev $rst"" -NoNewline
    return "" ""
}";
            }

            if (style == "pixel-snow")
            {
                return
@"[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
function prompt {
    $e    = [char]27; $rst = ""$e[0m""
    $snow = [char]0x2744; $chev = [char]0x276F
    $p    = $PWD.Path.Replace($env:USERPROFILE, ""~"")
    $now  = Get-Date -Format ""HH:mm""
    Write-Host ""$e[38;2;130;190;255m$snow $e[38;2;210;235;255m$p $e[38;2;95;125;185m[$now]$rst""
    Write-Host ""$e[38;2;100;175;255m$chev $rst"" -NoNewline
    return "" ""
}";
            }

            return null;
        }
    }
}

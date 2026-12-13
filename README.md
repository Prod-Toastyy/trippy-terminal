# Trippy Terminal

A lightweight standalone Windows `.exe` GUI + CLI switcher for Windows Terminal pixel shaders, PowerShell prompts, and Claude Code / `agy` statuslines.

## Included Themes

- **Trippy Aurora** (`aurora` / `trippy`): Wavy neon aurora + RGB chromatic split + CRT scanlines + rainbow statusline.
- **Winter Campfire** (`winter` / `campfire`): 3-layer falling snow + flickering center campfire & sparks + red/green rainbow boxed UI.
- **Pixel Snow** (`snow` / `pixel-snow`): Chunky 2px retro snowfall + deep blue night tint + glittering snowflake statusline.
- **Custom Shaders**: Drop any `.hlsl` file into `~/.terminal-shaders/` and hit **Refresh List**—it shows up automatically in the dropdown.

## Install from GitHub Releases

Since this repo is currently private, install using [GitHub CLI](https://cli.github.com/) (`gh auth login` first):

```powershell
gh release download --repo Prod-Toastyy/trippy-terminal --pattern "install.ps1" --dir $env:TEMP --clobber
& "$env:TEMP\install.ps1"
```

Or download `trippy-terminal.exe` directly from the [Releases](../../releases) page and double-click it—every built-in shader and statusline is embedded inside the single `.exe`.

## Terminal Commands

After running `install.ps1`, restart PowerShell (or run `. $PROFILE`) and use:

```powershell
trippy              # Open the GUI
trippy list         # List all themes
trippy aurora       # Switch to Trippy Aurora (live!)
trippy winter       # Switch to Winter Campfire (live!)
trippy snow         # Switch to Pixel Snow (live!)
trippy default      # Reset Windows Terminal, prompt, and statusline to default
```

## Build Locally

Zero external SDKs needed—uses the built-in Windows `.NET Framework` C# compiler:

```powershell
.\build.ps1
```

Output: `dist\trippy-terminal.exe`

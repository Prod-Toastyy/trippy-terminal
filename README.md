# Trippy Terminal

A lightweight Windows desktop app & CLI switcher for animated **Windows Terminal** HLSL pixel shaders, themed PowerShell prompts, and an optional **Stylized Status Bar** for Claude Code / `agy`.

## Download & Install (Recommended)

1. Download **`trippy-terminal-setup.exe`** from the **[Latest Release](https://github.com/Prod-Toastyy/trippy-terminal/releases/latest)**.
2. Run the setup wizard:
   - **Choose your install folder** (default: `%LOCALAPPDATA%\Programs\trippy-terminal`, no admin required).
   - **Automatic Prerequisites**: Installs **JetBrainsMono Nerd Font** (required for icons & stylized status bar glyphs) and portable **Node.js LTS** (if Stylized Status Bar is enabled).
   - **Optional Stylized Status Bar**: Choose whether to turn on the stylized status bar during install—or toggle it on/off anytime inside the app!
   - **Customize & Preferences Menu**: Fine-tune **CRT Effect** slider (scanlines + RGB split + vignette), **Wavy Text** (`auto` on Trippy Aurora, Liquid Gold, RGB Hyperdrive & Purple Ocean / `on` / `off`), **Text Readability** (`off` default or clean dark `shadow`), **Shader Brightness**, **Phosphor Bloom**, **Windows Terminal Acrylic Blur**, **Window Opacity**, **Font Size**, **VS Code Terminal Sync + Experimental Animated VS Code Visuals** (live HTML5 canvas backgrounds + CRT/wavy CSS via `Custom CSS and JS Loader` — note: VS Code will show a harmless `"corrupt installation"` toast on startup, just click **"Don't Show Again"**), and **Auto-Update on launch**!
   - **Auto-Updates**: Checks GitHub Releases on open (silently skipped if offline, and toggleable in **Customize & Preferences**).
   - Adds the **`trippy`** terminal command, Start Menu shortcut, and a clean entry in Windows Installed Apps.

*(Prefer a portable executable? Download `trippy-terminal.exe` from Releases—all 12 built-in shaders and statuslines are embedded inside the single `.exe`.)*

## Included Themes (12 Built-In + Custom Shader Auto-Discovery)

| Theme | CLI Command | Description |
|---|---|---|
| **Matrix Aurora** | `trippy matrix` | Mirrored half-width Japanese Katakana + digits/symbols/Latin rain over Aurora Borealis |
| **Cozy Campfire** | `trippy campfire` | Starry pine forest clearing + stone fire ring + dancing flames & rising embers |
| **Pixel Snow** | `trippy snow` | Detailed 8-bit crystal snowflake sprites + starlight + glittery snowflake bar |
| **Trippy Aurora** | `trippy aurora` | Wavy neon aurora + RGB chromatic split + CRT scanlines + rainbow statusline |
| **Midnight Fireworks** | `trippy fireworks` | Launching rockets bursting into radial sparkling fireworks & gravity-drooping glitter trails |
| **Liquid Gold** | `trippy gold` | Molten 24k metallic gold caustics over obsidian velvet + floating gold dust glints |
| **RGB Hyperdrive** | `trippy rgb` | Swirling full-spectrum RGB plasma + hyperspace warp star streaks + prism edge glow |
| **Sakura Pink Neon** | `trippy pink` | Hot-pink & rose twilight glow + tumbling cherry blossom petals + pastel bokeh orbs |
| **Purple Ocean Waves** | `trippy purple` | Royal violet sky & lavender moon over 5 animated rolling purple ocean water waves |
| **Cyber Synthwave** | `trippy synthwave` | Classic Outrun segmented retro sun + scrolling 3D neon laser grid + CRT scanlines |
| **Volcanic Magma** | `trippy lava` | Cracked obsidian basalt crust with pulsing molten lava fissures & rising embers |
| **Cosmic Black Hole** | `trippy blackhole` | Gargantua swirling relativistic accretion disk + lensed starfield & cosmic nebula |

## Terminal Commands

```powershell
trippy              # Open the GUI
trippy list         # List all themes & status
trippy matrix       # Switch to Matrix Aurora (live!)
trippy campfire     # Switch to Cozy Campfire (live!)
trippy purple       # Switch to Purple Ocean Waves (live!)
trippy bar on       # Turn on Stylized Status Bar
trippy bar off      # Turn off Stylized Status Bar
trippy crt 60       # Set CRT scanlines & RGB split strength (0-100%)
trippy wavy on      # Enable side-to-side wavy text (auto | on | off)
trippy shadow on    # Toggle clean dark drop-shadow behind letters (off | shadow)
trippy version      # Show installed version
trippy update       # Check & install latest GitHub Release from CLI
trippy default      # Reset Windows Terminal, prompt, and statusline to default
```

## AI CLI Integration (Claude, Gemini, ChatGPT / Codex, agy)

Your Windows Terminal shader already runs automatically inside every AI CLI. Click **AI CLI Setup...** in the Trippy Terminal app to enable the **Stylized Status Bar**:
- **Claude Code (`claude`)**: 1-click auto-config (`~/.claude/settings.json`).
- **ChatGPT / Codex CLI (`codex`)**: 1-click built-in TUI bar (`~/.codex/config.toml`) or copy tailored setup prompt.
- **Antigravity (`agy`)**: 1-click copy `/statusline` command.
- **Gemini CLI & Any Other AI CLI**: 1-click copy tailored setup prompt you can paste directly into the CLI.

## Submit Your Own Theme (Get Credited!)

Made a sick HLSL shader—or want to use AI to cook up something crazy?

- Start with the **[Theme Starter Kit (`theme-template/`)](theme-template/README.md)** — includes a commented starter [`my-custom-theme.hlsl`](theme-template/my-custom-theme.hlsl), a documented [`theme.json`](theme-template/theme.json), and a copy-paste AI prompt to customize it however you want.
- Test locally by dropping any `.hlsl` file into `%USERPROFILE%\.terminal-shaders\` (with `// Author: YourName` at the top) and clicking **Refresh** in the app—Windows Terminal hot-reloads every save live!
- Click **Submit a Theme (Get Credited)** inside Trippy Terminal or fill out the **[Theme Submission Form](https://github.com/Prod-Toastyy/trippy-terminal/issues/new?template=submit-theme.yml)**. Accepted themes are bundled into Trippy Terminal with your credit (`by: your-name`) shown on the theme card. See [CONTRIBUTING.md](CONTRIBUTING.md) for details.

## Roadmap

- **Trippy Theme Studio**: Built-in visual theme builder / customizer suite with live shader controls, color-stop picker, and one-click `theme.json` export.

## Build From Source

Zero external SDKs required—uses the built-in Windows `.NET Framework` compiler:

```powershell
.\build.ps1
```

Produces both `dist\trippy-terminal.exe` and `dist\trippy-terminal-setup.exe`.

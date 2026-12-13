# Trippy Terminal

A lightweight standalone Windows `.exe` GUI + CLI switcher for Windows Terminal pixel shaders, PowerShell prompts, and Claude Code / `agy` statuslines.

## Included Themes (12 Built-In + Auto-Discovered Custom Shaders)

| Theme | CLI Shorthand | Description |
|---|---|---|
| **Matrix Aurora** | `trippy matrix` | Mirrored half-width Japanese Katakana + numbers/symbols/Latin rain over Aurora Borealis |
| **Winter Campfire** | `trippy winter` | Rotating 6-point crystalline snowflakes + snowy pine clearing + center campfire + red/green UI |
| **Pixel Snow** | `trippy snow` | Detailed 8-bit pixel crystal snowflake sprites + starlight + glittery snowflake bar |
| **Trippy Aurora** | `trippy aurora` | Wavy neon aurora + RGB chromatic split + CRT scanlines + rainbow statusline |
| **Midnight Fireworks** | `trippy fireworks` | Launching rockets bursting into radial sparkling fireworks & gravity-drooping glitter trails |
| **Liquid Gold** | `trippy gold` | Molten 24k metallic gold caustics over obsidian velvet + floating gold dust glints |
| **RGB Hyperdrive** | `trippy rgb` | Swirling full-spectrum RGB plasma + hyperspace warp star streaks + prism edge glow |
| **Sakura Pink Neon** | `trippy pink` | Hot-pink & rose twilight glow + tumbling cherry blossom petals + pastel bokeh orbs |
| **Purple Ocean Waves** | `trippy purple` | Royal violet sky & lavender moon over 5 animated rolling purple ocean water waves |
| **Cyber Synthwave** | `trippy synthwave` | Classic Outrun segmented retro sun + scrolling 3D neon laser grid + CRT scanlines |
| **Volcanic Magma** | `trippy lava` | Cracked obsidian basalt crust with pulsing molten lava fissures & rising embers |
| **Cosmic Black Hole** | `trippy blackhole` | Gargantua swirling relativistic accretion disk + lensed starfield & cosmic nebula |

Drop any extra `.hlsl` file into `~/.terminal-shaders/` and click **Refresh List** to use it in the dropdown automatically.

## Install from GitHub Releases

Since this repo is currently private, install using [GitHub CLI](https://cli.github.com/) (`gh auth login` first):

```powershell
gh release download --repo Prod-Toastyy/trippy-terminal --pattern "install.ps1" --dir $env:TEMP --clobber
& "$env:TEMP\install.ps1"
```

Or download `trippy-terminal.exe` directly from the [Releases](../../releases) page and double-click it—every built-in shader and statusline is embedded inside the single `.exe`.

## Terminal Commands

```powershell
trippy              # Open the GUI
trippy list         # List all themes
trippy matrix       # Switch to Matrix Aurora (live!)
trippy winter       # Switch to Winter Campfire (live!)
trippy snow         # Switch to Pixel Snow (live!)
trippy fireworks    # Switch to Midnight Fireworks (live!)
trippy gold         # Switch to Liquid Gold (live!)
trippy rgb          # Switch to RGB Hyperdrive (live!)
trippy pink         # Switch to Sakura Pink Neon (live!)
trippy purple       # Switch to Purple Ocean Waves (live!)
trippy synthwave    # Switch to Cyber Synthwave (live!)
trippy lava         # Switch to Volcanic Magma (live!)
trippy blackhole    # Switch to Cosmic Black Hole (live!)
trippy default      # Reset Windows Terminal, prompt, and statusline to default
```

## Build Locally

Zero external SDKs needed—uses the built-in Windows `.NET Framework` C# compiler:

```powershell
.\build.ps1
```

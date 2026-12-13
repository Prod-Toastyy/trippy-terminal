# Contributing & Submitting Themes

Want your own Windows Terminal shader featured in **Trippy Terminal**? Anyone can submit a theme, and accepted themes get full credit (`by: your-name`) right on the theme preview card inside the app!

> **New to HLSL shaders?** Grab our **[Theme Starter Kit (`theme-template/`)](theme-template/README.md)**—it includes a ready-to-edit [`my-custom-theme.hlsl`](theme-template/my-custom-theme.hlsl), a documented [`theme.json`](theme-template/theme.json), and a copy-paste prompt so you can use AI (Gemini, Claude, ChatGPT, etc.) to customize it like crazy!

## Option 1: 1-Click Theme Submission Form (Easiest)

1. Click **Submit a Theme (Get Credited)** inside the Trippy Terminal app, or open the [Submit a Terminal Theme](https://github.com/Prod-Toastyy/trippy-terminal/issues/new?template=submit-theme.yml) form on GitHub.
2. Fill in your **Theme Name**, **Creator Credit Name**, **Description**, and paste your `.hlsl` shader code.
3. Optional: attach a screenshot or short GIF so everyone can see it in action!

## Option 2: Pull Request

1. Add your `.hlsl` file to `assets/shaders/<your-theme>.hlsl`.
2. Add your theme entry in `src/ThemeManager.cs` with `Author = "<your-name>"`.
3. Add a matching palette in `assets/statuslines/trippy-statusline.js` (optional) and a live preview in `src/MainForm.cs` (optional).
4. Run `.\build.ps1` to verify both `trippy-terminal.exe` and `trippy-terminal-setup.exe` compile cleanly.

## Shader Guidelines

- Must compile cleanly under DirectX HLSL `ps_4_0` and `ps_5_0`.
- Keep terminal text crisp and readable by masking background effects behind dark pixels (e.g. `bgMask = saturate(1.0 - luma * 3.3)`).
- You can also test local custom shaders anytime by dropping an `.hlsl` file into `%USERPROFILE%\.terminal-shaders\` with a `// Author: YourName` comment at the top and clicking **Refresh** in Trippy Terminal!

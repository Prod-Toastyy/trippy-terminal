# Trippy Terminal — Theme Starter Kit

Want to build your own wild Windows Terminal theme (and get credited as `by: your-name` inside **Trippy Terminal**)? Start right here!

## Files in This Folder

- [`my-custom-theme.hlsl`](my-custom-theme.hlsl) — Working starter HLSL pixel shader with comments explaining every section.
- [`theme.json`](theme.json) — Theme metadata, colors, aliases, and Stylized Status Bar palette spec (also designed for our future **Trippy Theme Studio** visual editor!).

---

## Test Your Theme Live in 30 Seconds

1. Copy `my-custom-theme.hlsl` into `%USERPROFILE%\.terminal-shaders\` (you can click **Open Shaders Folder** inside Trippy Terminal).
2. Put `// Author: YourName` near the top of your `.hlsl` file so the app displays your credit.
3. Click **Refresh** in **Trippy Terminal**, select your shader from the dropdown, and click **Apply Theme**.
4. **Live editing**: Every time you save the `.hlsl` file, Windows Terminal hot-reloads the shader immediately!

---

## Use AI to Customize It Like Crazy

You don't need to be a graphics programmer! Copy [`my-custom-theme.hlsl`](my-custom-theme.hlsl) (and optionally [`theme.json`](theme.json)) into **Gemini, Claude, or ChatGPT** with a prompt like this:

> Here is my starter Windows Terminal HLSL shader (`my-custom-theme.hlsl`) and `theme.json` for Trippy Terminal.
> Transform it into **[describe your craziest idea: e.g. bioluminescent underwater jellyfish, neon Tokyo rain on glass, swirling emerald dragon embers, retro Game Boy pixel clouds, northern lights over mountains, etc.]**.
>
> Rules so it works cleanly in Windows Terminal:
> - Keep the exact `PixelShaderSettings` cbuffer (`Time`, `Scale`, `Resolution`, `Background`).
> - Keep it valid DirectX HLSL `ps_4_0` / `ps_5_0` (use `lerp`/`frac`/`float2`/`float3`, never GLSL `mix`/`fract`/`vec`; never reverse `smoothstep(hi, lo, x)`; wrap `pow` bases in `max(x, 0.0001)`).
> - Blend background effects with `bgMask = saturate(1.0 - luma * 3.3)` so terminal text stays sharp and readable.
> - Update `theme.json` with matching `background`, `previewColors`, and `stylizedStatusBar.colorStops`.

Save the output over your `.hlsl` file in `%USERPROFILE%\.terminal-shaders\` and watch Windows Terminal update live!

---

## Submit Your Theme & Get Credited

When you love how it looks, click **Submit a Theme (Get Credited)** inside Trippy Terminal or open the [Theme Submission Form](https://github.com/Prod-Toastyy/trippy-terminal/issues/new?template=submit-theme.yml) and paste your `.hlsl` + `theme.json`!

// Theme: My Custom Theme
// Author: YourName
// Description: Starter Windows Terminal pixel shader — customize it yourself or hand it to an AI to go wild!
//
// === HOW TO TEST LIVE ===
// 1. Copy this file to: %USERPROFILE%\.terminal-shaders\my-custom-theme.hlsl
// 2. Open Trippy Terminal -> click "Refresh" -> pick "My Custom Theme (Custom)" -> click "Apply Theme".
// 3. Edit and save this file — Windows Terminal reloads your shader LIVE!
//
// === USE AI TO CUSTOMIZE IT LIKE CRAZY ===
// Paste this file into Gemini, Claude, or ChatGPT and say:
//   "Keep the PixelShaderSettings cbuffer and bgMask text-protection logic so terminal text stays readable,
//    make sure it compiles under DirectX HLSL ps_4_0 / ps_5_0 (no GLSL mix/fract/vec, no reversed smoothstep),
//    and transform the background scene into: [YOUR WILD IDEA HERE — e.g. bioluminescent ocean, neon rain,
//    floating islands, lava dragon, retro arcade, starry desert, etc.]"

Texture2D shaderTexture;
SamplerState samplerState;

cbuffer PixelShaderSettings {
    float  Time;        // Elapsed time in seconds (use this to animate!)
    float  Scale;       // Display DPI scale factor
    float2 Resolution;  // Terminal viewport width & height in pixels
    float4 Background;  // Terminal background RGBA color
};

// Simple 2D hash (great for stars, snow, rain, sparks, or noise)
float hash21(float2 p) {
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float4 main(float4 pos : SV_POSITION, float2 tex : TEXCOORD) : SV_TARGET {
    float2 uv = tex; // (0,0) = top-left, (1,1) = bottom-right
    float aspect = Resolution.x / max(Resolution.y, 1.0);
    float2 p = float2((uv.x - 0.5) * aspect, 0.5 - uv.y); // (0,0) = center, +y = up

    // 1. Sample the original terminal pixels
    float4 src = shaderTexture.Sample(samplerState, uv);
    float3 color = src.rgb;

    // 2. Background mask: 1.0 on dark background, 0.0 on bright text (keeps code crisp & readable!)
    float luma = dot(color, float3(0.299, 0.587, 0.114));
    float bgMask = saturate(1.0 - luma * 3.3);

    // 3. === YOUR CUSTOM BACKGROUND EFFECT GOES HERE ===
    // Starter effect: smooth animated dual-color wave gradient + subtle edge glow
    float wave = 0.5 + 0.5 * sin(uv.x * 4.0 + Time * 0.7 + cos(uv.y * 3.0 - Time * 0.5));
    float3 colorA = float3(0.05, 0.03, 0.16); // Deep indigo (change me!)
    float3 colorB = float3(0.02, 0.20, 0.24); // Glowing teal  (change me!)
    float3 scene  = lerp(colorA, colorB, wave);

    // Subtle animated floating sparkles
    float2 grid = uv * float2(aspect * 18.0, 18.0);
    grid.y += Time * 0.12;
    float2 id = floor(grid);
    float2 gv = frac(grid) - 0.5;
    float rnd = hash21(id);
    if (rnd > 0.78) {
        float d = length(gv - (float2(hash21(id + 3.1), hash21(id + 7.7)) - 0.5) * 0.5);
        float glint = (1.0 - smoothstep(0.02, 0.10, d)) * (0.5 + 0.5 * sin(Time * 4.0 + rnd * 30.0));
        scene += float3(0.55, 0.92, 1.0) * glint * 0.65;
    }

    // Subtle border rim glow
    float edgeDist = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y));
    float border = 1.0 - smoothstep(0.0, 0.010, edgeDist);
    scene += float3(0.25, 0.85, 0.95) * border * 0.35;

    // Blend your custom scene behind the terminal text
    color += scene * bgMask;

    // 4. Optional soft phosphor bloom
    float2 px = 1.4 / max(Resolution, float2(1.0, 1.0));
    float3 blur = (
        shaderTexture.Sample(samplerState, uv + float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv + float2(0.0, px.y)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(0.0, px.y)).rgb
    ) * 0.25;
    color += blur * 0.18;

    return float4(saturate(color), src.a);
}

#define TRIPPY_TEXT_MODE 1
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
#define TRIPPY_CRT_STRENGTH 0.45
#define TRIPPY_WAVY_TEXT 1
// RGB Hyperdrive: Full-spectrum neon RGB plasma waves + hyperspace warp star streaks
// + dynamic RGB chromatic split + rainbow prism border.
Texture2D shaderTexture;
SamplerState samplerState;

cbuffer PixelShaderSettings {
    float  Time;
    float  Scale;
    float2 Resolution;
    float4 Background;
};

float hash21(float2 p) {
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float3 rainbow(float h) {
    float3 k = frac(float3(h, h + 2.0 / 3.0, h + 1.0 / 3.0));
    float3 p = abs(k * 6.0 - 3.0);
    return saturate(p - 1.0);
}

float warpStars(float2 p, float t) {
    float r = length(p);
    float a = atan2(p.y, p.x);
    float sectors = 48.0;
    float sectorId = floor((a + 3.14159265) / 6.2831853 * sectors);
    float sectorFrac = frac((a + 3.14159265) / 6.2831853 * sectors) - 0.5;

    float rnd = hash21(float2(sectorId, 17.3));
    float z = frac(rnd - t * (0.45 + rnd * 0.55));
    float radial = (1.0 - z) * 0.95;

    float dRadial = abs(r - radial);
    float streakLen = 0.03 + (1.0 - z) * 0.14;
    float inStreak = (1.0 - smoothstep(0.0, streakLen, dRadial)) * (1.0 - smoothstep(0.0, 0.16, abs(sectorFrac)));
    float fadeCenter = smoothstep(0.05, 0.24, r);
    return inStreak * fadeCenter * (1.0 - z);
}

float2 applyWavyUv(float2 uv) {
#if TRIPPY_WAVY_TEXT
    uv.x += sin(uv.y * 18.0 + Time * 1.6) * 0.00075;
#endif
    return uv;
}

float4 sampleTerminalCrt(float2 uv) {
    float4 base = shaderTexture.Sample(samplerState, uv);
    if (TRIPPY_CRT_STRENGTH <= 0.001) return base;
    float shift = (1.5 + 0.5 * sin(Time * 2.0)) * TRIPPY_CRT_STRENGTH / max(Resolution.x, 1.0);
    float r = shaderTexture.Sample(samplerState, uv + float2(shift, 0.0)).r;
    float b = shaderTexture.Sample(samplerState, uv - float2(shift, 0.0)).b;
    return float4(r, base.g, b, base.a);
}

float3 applyCrtScanlines(float3 color, float2 uv) {
    if (TRIPPY_CRT_STRENGTH <= 0.001) return color;
    float scan = 1.0 - 0.14 * TRIPPY_CRT_STRENGTH * (0.5 - 0.5 * sin(uv.y * Resolution.y * 1.5));
    float2 v = uv * (1.0 - uv);
    float vig = pow(max(v.x * v.y * 16.0, 0.0001), 0.12 * TRIPPY_CRT_STRENGTH);
    return color * scan * vig;
}

// Readability modes: 0 = Off, 1 = Smart text-only drop-shadow (skips CLI dividers, pixel-art & TUI panels)
float3 applyTextBox(float3 baseColor, float3 scene, float bgMask, float2 uv, float3 themeOutline, out float boxInside) {
    scene *= TRIPPY_BG_INTENSITY;
    boxInside = 0.0;
#if TRIPPY_TEXT_MODE == 1
    // Only cast shadow onto actual empty terminal background (never inside TUI panels, banners, or highlights)
    float3 cRaw = shaderTexture.SampleLevel(samplerState, uv, 0).rgb;
    float isOwnBg = 1.0 - smoothstep(0.03, 0.09, length(cRaw - Background.rgb));
    float shadow = 0.0;

    if (isOwnBg > 0.01) {
        float bgL = dot(Background.rgb, float3(0.299, 0.587, 0.114));
        float2 px = max(1.0, Scale) / max(Resolution, float2(1.0, 1.0));
        float2 dirs[5] = {
            float2(-1.0, 0.0), float2(1.0, 0.0), float2(0.0, -1.0),
            float2(0.0, 1.0), float2(-1.0, -1.0)
        };
        float dists[5] = { 1.25, 1.25, 1.25, 1.25, 1.25 };

        [unroll]
        for (int i = 0; i < 5; i++) {
            float2 d = dirs[i];
            float2 p1 = uv + d * dists[i] * px;
            float3 s = shaderTexture.SampleLevel(samplerState, p1, 0).rgb;
            float sl = dot(s, float3(0.299, 0.587, 0.114));
            // Only brighter foreground strokes cast shadow (ignores dark TUI card backgrounds)
            float ink = smoothstep(bgL + 0.12, bgL + 0.28, sl);
            if (ink > 0.01) {
                // Reject solid filled blocks / pixel-art / banners / big emojis:
                // Thin text strokes return to background within 3-6px; solid blocks stay filled in 2D
                float2 dn = normalize(d);
                float2 perp = float2(-dn.y, dn.x);
                float3 bA = shaderTexture.SampleLevel(samplerState, p1 + dn * 3.2 * px, 0).rgb;
                float3 bB = shaderTexture.SampleLevel(samplerState, p1 + dn * 6.2 * px, 0).rgb;
                float3 bC = shaderTexture.SampleLevel(samplerState, p1 + (dn * 3.2 + perp * 3.0) * px, 0).rgb;
                float3 bD = shaderTexture.SampleLevel(samplerState, p1 + (dn * 3.2 - perp * 3.0) * px, 0).rgb;
                float fA = smoothstep(0.04, 0.12, max(length(bA - Background.rgb), dot(bA, float3(0.299, 0.587, 0.114)) - bgL));
                float fB = smoothstep(0.04, 0.12, max(length(bB - Background.rgb), dot(bB, float3(0.299, 0.587, 0.114)) - bgL));
                float fC = smoothstep(0.04, 0.12, max(length(bC - Background.rgb), dot(bC, float3(0.299, 0.587, 0.114)) - bgL));
                float fD = smoothstep(0.04, 0.12, max(length(bD - Background.rgb), dot(bD, float3(0.299, 0.587, 0.114)) - bgL));
                float isSolid = fA * fB * fC * fD;
                shadow = max(shadow, ink * (1.0 - isSolid));
            }
        }

        if (shadow > 0.01) {
            // Reject continuous horizontal CLI divider bars (e.g. input box borders)
            float hRule = 0.0;
            float rOffs[2] = { -1.25, 1.25 };
            [unroll]
            for (int r = 0; r < 2; r++) {
                float2 rp = uv + float2(0.0, rOffs[r] * px.y);
                float3 hl1 = shaderTexture.SampleLevel(samplerState, rp + float2(-8.0 * px.x, 0.0), 0).rgb;
                float3 hl2 = shaderTexture.SampleLevel(samplerState, rp + float2(-16.0 * px.x, 0.0), 0).rgb;
                float3 hl3 = shaderTexture.SampleLevel(samplerState, rp + float2(-24.0 * px.x, 0.0), 0).rgb;
                float3 hr1 = shaderTexture.SampleLevel(samplerState, rp + float2(8.0 * px.x, 0.0), 0).rgb;
                float3 hr2 = shaderTexture.SampleLevel(samplerState, rp + float2(16.0 * px.x, 0.0), 0).rgb;
                float3 hr3 = shaderTexture.SampleLevel(samplerState, rp + float2(24.0 * px.x, 0.0), 0).rgb;
                float ml = min(min(length(hl1 - Background.rgb), length(hl2 - Background.rgb)), length(hl3 - Background.rgb));
                float mr = min(min(length(hr1 - Background.rgb), length(hr2 - Background.rgb)), length(hr3 - Background.rgb));
                float both = smoothstep(0.07, 0.16, min(ml, mr));
                float3 hl4 = shaderTexture.SampleLevel(samplerState, rp + float2(-32.0 * px.x, 0.0), 0).rgb;
                float3 hr4 = shaderTexture.SampleLevel(samplerState, rp + float2(32.0 * px.x, 0.0), 0).rgb;
                float oneSide = smoothstep(0.07, 0.16, max(min(ml, length(hl4 - Background.rgb)), min(mr, length(hr4 - Background.rgb))));
                hRule = max(hRule, max(both, oneSide));
            }

            // Reject continuous vertical CLI box borders
            float vRule = 0.0;
            [unroll]
            for (int c = 0; c < 2; c++) {
                float2 cp = uv + float2(rOffs[c] * px.x, 0.0);
                float3 vu1 = shaderTexture.SampleLevel(samplerState, cp + float2(0.0, -9.0 * px.y), 0).rgb;
                float3 vu2 = shaderTexture.SampleLevel(samplerState, cp + float2(0.0, -18.0 * px.y), 0).rgb;
                float3 vu3 = shaderTexture.SampleLevel(samplerState, cp + float2(0.0, -27.0 * px.y), 0).rgb;
                float3 vd1 = shaderTexture.SampleLevel(samplerState, cp + float2(0.0, 9.0 * px.y), 0).rgb;
                float3 vd2 = shaderTexture.SampleLevel(samplerState, cp + float2(0.0, 18.0 * px.y), 0).rgb;
                float3 vd3 = shaderTexture.SampleLevel(samplerState, cp + float2(0.0, 27.0 * px.y), 0).rgb;
                float mu = min(min(length(vu1 - Background.rgb), length(vu2 - Background.rgb)), length(vu3 - Background.rgb));
                float md = min(min(length(vd1 - Background.rgb), length(vd2 - Background.rgb)), length(vd3 - Background.rgb));
                vRule = max(vRule, smoothstep(0.07, 0.16, max(mu, md)));
            }

            shadow *= isOwnBg * (1.0 - max(hRule, vRule));
        }
    }

    boxInside = shadow * 0.65;
    return lerp(baseColor + scene * bgMask, float3(0.01, 0.01, 0.015), shadow * bgMask * 0.90);
#else
    return baseColor + scene * bgMask;
#endif
}

float4 main(float4 pos : SV_POSITION, float2 tex : TEXCOORD) : SV_TARGET {
    float2 uv = applyWavyUv(tex);
    float aspect = Resolution.x / max(Resolution.y, 1.0);
    float2 p = float2((uv.x - 0.5) * aspect, 0.5 - uv.y);

    float4 src = sampleTerminalCrt(uv);
    float3 color = src.rgb;
    float a = src.a;

    float luma = dot(color, float3(0.299, 0.587, 0.114));
    float bgMask = saturate(1.0 - luma * 3.3);

    // Swirling full-spectrum RGB plasma
    float v1 = sin(p.x * 4.5 + Time * 0.9);
    float v2 = sin(p.y * 5.0 - Time * 0.7);
    float v3 = sin((p.x + p.y) * 3.8 + Time * 0.6);
    float v4 = sin(length(p) * 7.0 - Time * 1.4);
    float plasmaHue = frac((v1 + v2 + v3 + v4) * 0.14 + Time * 0.08);
    float3 plasma = rainbow(plasmaHue) * 0.22;

    // Hyperspace rainbow star streaks (2 layers)
    float s1 = warpStars(p, Time * 0.9);
    float s2 = warpStars(float2(p.x * 1.2, p.y * 1.2), Time * 1.35 + 3.7);
    float3 warpCol = rainbow(frac(atan2(p.y, p.x) / 6.283185 + Time * 0.25)) * (s1 * 0.85 + s2 * 0.55);

    // Animated RGB prism edge glow
    float edgeDist = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y));
    float border = 1.0 - smoothstep(0.0, 0.014, edgeDist);
    float3 borderCol = rainbow(frac((uv.x + uv.y) * 1.2 - Time * 0.35)) * border * 0.58;

    float3 scene = float3(0.02, 0.02, 0.04) + plasma + warpCol + borderCol;
    float3 boxRim = rainbow(frac((uv.x * 0.8 + uv.y * 0.5) - Time * 0.28));
    float _boxIn = 0.0;
    color = applyTextBox(color, scene, bgMask, uv, boxRim, _boxIn);

    // Neon bloom
    float2 px = 1.6 / max(Resolution, float2(1.0, 1.0));
    float3 blur = (
        shaderTexture.Sample(samplerState, uv + float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv + float2(0.0, px.y)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(0.0, px.y)).rgb
    ) * 0.25;
    color += blur * 0.22 * TRIPPY_BLOOM_STRENGTH * (1.0 - _boxIn * 0.85);

    color = applyCrtScanlines(color, uv);

    return float4(saturate(color), a);
}

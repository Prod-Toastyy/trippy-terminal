#define TRIPPY_TEXT_MODE 1
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
#define TRIPPY_CRT_STRENGTH 0.45
#define TRIPPY_WAVY_TEXT 0
// Sakura Pink Neon: Dreamy hot-pink/magenta vapor glow, drifting tumbling cherry
// blossom petals, soft pastel bokeh orbs, and rose-quartz bloom.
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

float2 rot2D(float2 pt, float ang) {
    float c = cos(ang);
    float s = sin(ang);
    return float2(pt.x * c - pt.y * s, pt.x * s + pt.y * c);
}

// Drifting, tumbling cherry blossom petal shape
float petalLayer(float2 uvAspect, float scale, float speedY, float windX, float t, float seed) {
    float2 st = uvAspect * scale;
    st.y -= t * speedY;
    st.x -= t * windX + sin(st.y * 0.7 + t * 1.2 + seed) * 0.45;

    float2 id = floor(st);
    float2 gv = frac(st) - 0.5;
    float rnd = hash21(id + seed);
    if (rnd < 0.56) return 0.0;

    float2 off = (float2(hash21(id + 13.7), hash21(id + 47.2)) - 0.5) * 0.52;
    float spin = t * (1.2 + rnd * 2.0) + rnd * 6.283;
    float2 q = rot2D(gv - off, spin);

    // 3D tumble squash
    float tumble = 0.45 + 0.55 * abs(cos(t * 2.2 + rnd * 15.0));
    q.y /= max(tumble, 0.25);

    // Organic notched sakura petal silhouette
    float sz = lerp(0.11, 0.19, frac(rnd * 11.3));
    float2 pe = float2(q.x / (sz * 1.15), q.y / (sz * 0.68));
    float d = length(pe);
    // Tiny notch at tip
    float notch = length(pe - float2(0.95, 0.0));
    float mask = (1.0 - smoothstep(0.72, 1.0, d)) * smoothstep(0.22, 0.38, notch);
    return mask * lerp(0.6, 1.0, frac(rnd * 23.1));
}

float bokehLayer(float2 uvAspect, float scale, float t, float seed) {
    float2 st = uvAspect * scale;
    st.y += t * 0.04;
    float2 id = floor(st);
    float2 gv = frac(st) - 0.5;
    float rnd = hash21(id + seed * 19.0);
    if (rnd < 0.78) return 0.0;

    float2 off = (float2(hash21(id + 2.3), hash21(id + 8.9)) - 0.5) * 0.45;
    float d = length(gv - off);
    float r = lerp(0.16, 0.34, frac(rnd * 9.7));
    float orb = (1.0 - smoothstep(r * 0.35, r, d)) * (0.55 + 0.45 * sin(t * 1.8 + rnd * 20.0));
    return orb;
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
    float2 uvAspect = float2(uv.x * aspect, uv.y);

    float4 src = sampleTerminalCrt(uv);
    float3 color = src.rgb;
    float luma = dot(color, float3(0.299, 0.587, 0.114));
    float bgMask = saturate(1.0 - luma * 3.3);

    // Dreamy velvet magenta -> hot rose -> dusk plum sky
    float wave = 0.5 + 0.5 * sin(uv.x * 3.2 + Time * 0.4 + sin(uv.y * 2.5 - Time * 0.3));
    float3 plum    = float3(0.11, 0.02, 0.09);
    float3 hotPink = float3(0.32, 0.04, 0.22);
    float3 rose    = float3(0.28, 0.06, 0.18);
    float3 scene   = lerp(plum, lerp(hotPink, rose, wave), 0.45 + 0.55 * uv.y);

    // Soft pastel pink bokeh orbs floating upward
    float b1 = bokehLayer(uvAspect, 4.2, Time, 1.0);
    float b2 = bokehLayer(uvAspect + 1.5, 6.5, Time * 1.3, 4.0);
    scene += float3(1.00, 0.42, 0.78) * b1 * 0.24;
    scene += float3(1.00, 0.68, 0.88) * b2 * 0.18;

    // 3 layers of drifting cherry blossom petals
    float pFar  = petalLayer(uvAspect, 14.0, 0.07, 0.10, Time, 3.1);
    float pMid  = petalLayer(uvAspect + 2.4, 9.0, 0.11, 0.16, Time, 8.7);
    float pNear = petalLayer(uvAspect + 5.1, 5.5, 0.15, 0.22, Time, 15.3);

    scene += float3(1.00, 0.52, 0.76) * pFar  * 0.50;
    scene += float3(1.00, 0.72, 0.86) * pMid  * 0.72;
    scene += float3(1.00, 0.88, 0.94) * pNear * 0.88;

    // Neon pink rim glow
    float edgeDist = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y));
    float border = 1.0 - smoothstep(0.0, 0.011, edgeDist);
    scene += float3(1.0, 0.22, 0.68) * border * 0.40;

    float3 boxRim = lerp(float3(1.0, 0.34, 0.74), float3(1.0, 0.76, 0.90), 0.5 + 0.5 * sin(uv.x * 5.5 + Time * 1.2));
    float _boxIn = 0.0;
    color = applyTextBox(color, scene, bgMask, uv, boxRim, _boxIn);

    // Soft rose bloom
    float2 px = 1.5 / max(Resolution, float2(1.0, 1.0));
    float3 blur = (
        shaderTexture.Sample(samplerState, uv + float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv + float2(0.0, px.y)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(0.0, px.y)).rgb
    ) * 0.25;
    color += blur * float3(1.0, 0.84, 0.94) * 0.22 * TRIPPY_BLOOM_STRENGTH * (1.0 - _boxIn * 0.85);

    color = applyCrtScanlines(color, uv);

    return float4(saturate(color), src.a);
}

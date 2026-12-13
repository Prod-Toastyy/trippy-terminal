#define TRIPPY_TEXT_MODE 0
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
#define TRIPPY_CRT_STRENGTH 0.45
#define TRIPPY_WAVY_TEXT 0
#define TRIPPY_ANIM_SPEED 1.00
#define TRIPPY_HUE_SHIFT 0.00
#define TRIPPY_SAT_SCALE 1.00
// Pixel Snow (Revamped): Detailed 8-bit pixel crystal snowflake sprites over a deep starry
// winter night sky with smooth pinpoint circular stars (zero square stars!) and soft snowy hills.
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

// Smooth pinpoint circular starfield (never draws square blocks!)
float3 smoothStarLayer(float2 uvAspect, float gridScale, float density, float t, float seed) {
    float2 st = uvAspect * gridScale;
    float2 id = floor(st);
    float2 gv = frac(st) - 0.5;
    float rnd = hash21(id + seed);
    if (rnd < density) return float3(0.0, 0.0, 0.0);

    float2 off = (float2(hash21(id + seed + 13.1), hash21(id + seed + 47.7)) - 0.5) * 0.62;
    float d = length(gv - off);
    float size = lerp(0.025, 0.052, frac(rnd * 29.3));
    float core = exp(-d * d / (size * size * 0.25));
    float halo = exp(-d / (size * 1.45)) * 0.26;
    float tw = 0.55 + 0.45 * sin(t * (1.8 + frac(rnd * 7.1) * 2.1) + rnd * 62.8);
    return float3(0.72, 0.86, 1.0) * (core + halo) * tw;
}

// Detailed pixel-art snowflake crystal sprites
float pixelFlakeMask(float2 relPx, float pxSize, float style) {
    float2 g = floor(relPx / pxSize);
    float ax = abs(g.x);
    float ay = abs(g.y);

    if (style < 0.33) {
        if (ax > 2.0 || ay > 2.0) return 0.0;
        if (ax == 0.0 && ay == 0.0) return 1.0;
        if ((ax == 0.0 || ay == 0.0) && (ax + ay <= 2.0)) return 0.92;
        if (ax == 1.0 && ay == 1.0) return 0.85;
        if (ax == 2.0 && ay == 2.0) return 0.72;
        return 0.0;
    } else if (style < 0.66) {
        if (ax > 2.0 || ay > 2.0) return 0.0;
        float manh = ax + ay;
        if (manh == 2.0 || manh == 0.0) return 1.0;
        if (ax == 2.0 && ay == 2.0) return 0.55;
        return 0.0;
    } else {
        if (ax > 1.0 || ay > 1.0) return 0.0;
        if (ax == 0.0 || ay == 0.0) return 1.0;
        return 0.0;
    }
}

float snowSpriteLayer(float2 p, float cell, float pxSize, float speed, float density, float t, float seed, float bigFlake) {
    float2 q = p;
    q.y -= t * speed;
    float row = floor(q.y / cell);
    q.x += sin(t * 0.65 + row * 1.37 + seed) * cell * 0.32 + seed * 97.0;

    float2 id = floor(q / cell);
    float2 f = q - id * cell;
    id += seed;
    float rnd = hash21(id);
    if (rnd > density) return 0.0;

    float margin = pxSize * 3.2;
    float2 center = margin + float2(hash21(id + 1.7), hash21(id + 8.3)) * max(cell - margin * 2.0, 1.0);
    float2 rel = f - center;

    float mask = 0.0;
    if (bigFlake > 0.5) {
        mask = pixelFlakeMask(rel, pxSize, frac(rnd * 17.3));
    } else {
        // Soft tiny circular ice dust glint (no harsh boxy single squares)
        float d = length(rel) / max(pxSize, 1.0);
        mask = exp(-d * d * 1.4);
    }

    float twinkle = 0.65 + 0.35 * sin(t * 2.2 + hash21(id + 3.1) * 6.283);
    return mask * twinkle;
}

float2 applyWavyUv(float2 uv) {
#if TRIPPY_WAVY_TEXT
    uv.x += sin(uv.y * 18.0 + Time * TRIPPY_ANIM_SPEED * 1.6) * 0.00075;
#endif
    return uv;
}

float4 sampleTerminalCrt(float2 uv) {
    float4 base = shaderTexture.Sample(samplerState, uv);
    if (TRIPPY_CRT_STRENGTH <= 0.001) return base;
    float shift = (1.5 + 0.5 * sin(Time * TRIPPY_ANIM_SPEED * 2.0)) * TRIPPY_CRT_STRENGTH / max(Resolution.x, 1.0);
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

float3 shiftThemeColor(float3 c, float hueTurns, float satScale) {
    if (abs(hueTurns) > 0.001) {
        float ang = hueTurns * 6.2831853;
        float cs = cos(ang);
        float sn = sin(ang);
        float3 k = float3(0.57735027, 0.57735027, 0.57735027);
        c = c * cs + cross(k, c) * sn + k * dot(k, c) * (1.0 - cs);
    }
    if (abs(satScale - 1.0) > 0.001) {
        float gray = dot(c, float3(0.299, 0.587, 0.114));
        c = lerp(float3(gray, gray, gray), c, satScale);
    }
    return saturate(c);
}

// Readability modes: 0 = Off, 1 = Smart text-only drop-shadow (skips CLI dividers, pixel-art & TUI panels)
float3 applyTextBox(float3 baseColor, float3 scene, float bgMask, float2 uv, float3 themeOutline, out float boxInside) {
    scene = shiftThemeColor(scene, TRIPPY_HUE_SHIFT, TRIPPY_SAT_SCALE) * TRIPPY_BG_INTENSITY;
    boxInside = 0.0;
#if TRIPPY_TEXT_MODE == 1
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
            float ink = smoothstep(bgL + 0.12, bgL + 0.28, sl);
            if (ink > 0.01) {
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
    float t = Time * TRIPPY_ANIM_SPEED;
    float2 uv = applyWavyUv(tex);
    float aspect = Resolution.x / max(Resolution.y, 1.0);
    float2 uvAspect = float2(uv.x * aspect, uv.y);

    float4 src = sampleTerminalCrt(uv);
    float3 color = src.rgb;
    float a = src.a;

    float luma = dot(color, float3(0.299, 0.587, 0.114));
    float bgMask = saturate(1.0 - luma * 3.5);

    // Deep starry winter night gradient
    float3 skyTop = float3(0.005, 0.010, 0.044);
    float3 skyBot = float3(0.022, 0.048, 0.160);
    float3 scene  = lerp(skyTop, skyBot, uv.y);

    // Smooth pinpoint twinkling stars in upper sky (zero boxy squares!)
    float starFade = 1.0 - smoothstep(0.42, 0.68, uv.y);
    if (starFade > 0.001) {
        scene += (smoothStarLayer(uvAspect, 20.0, 0.84, t, 55.2) * 0.50
                + smoothStarLayer(uvAspect + 2.1, 34.0, 0.89, t * 0.85, 19.8) * 0.32) * starFade;
    }

    // Smooth rolling snowy hills at bottom
    float hillH = 0.048 + 0.020 * sin(uv.x * 8.5) + 0.011 * cos(uv.x * 17.5);
    float hillMask = smoothstep(1.0 - hillH - 0.006, 1.0 - hillH + 0.006, uv.y);
    scene = lerp(scene, float3(0.12, 0.19, 0.34), hillMask * 0.72);

    // 4-depth detailed pixel crystal snowflakes
    float px = max(1.0, Scale) * 2.0;
    float2 p = floor(pos.xy / px) * px;

    float dust = snowSpriteLayer(pos.xy,  26.0, px,       14.0, 0.30, t,  5.0, 0.0);
    float far  = snowSpriteLayer(p,       46.0, px,       24.0, 0.28, t, 11.0, 1.0);
    float mid  = snowSpriteLayer(p,       76.0, px * 1.5, 40.0, 0.24, t, 37.0, 1.0);
    float near = snowSpriteLayer(p,      124.0, px * 2.0, 62.0, 0.20, t, 73.0, 1.0);

    float3 snow = dust * float3(0.48, 0.62, 0.92) * 0.52
                + far  * float3(0.62, 0.74, 1.00) * 0.66
                + mid  * float3(0.84, 0.92, 1.00) * 0.82
                + near * float3(1.00, 1.00, 1.00) * 0.92;

    float3 combined = scene + snow;
    float3 boxRim = lerp(float3(0.45, 0.72, 1.0), float3(0.82, 0.92, 1.0), 0.5 + 0.5 * sin(uv.x * 5.0 + t * 1.1));
    float _boxIn = 0.0;
    color = applyTextBox(color, combined, bgMask, uv, boxRim, _boxIn);

    // Soft phosphor bloom
    float2 bpx = 1.5 / max(Resolution, float2(1.0, 1.0));
    float3 blur = (
        shaderTexture.Sample(samplerState, uv + float2(bpx.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(bpx.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv + float2(0.0, bpx.y)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(0.0, bpx.y)).rgb
    ) * 0.25;
    color += blur * 0.22 * TRIPPY_BLOOM_STRENGTH * (1.0 - _boxIn * 0.85);

    color = applyCrtScanlines(color, uv);

    return float4(saturate(color), a);
}

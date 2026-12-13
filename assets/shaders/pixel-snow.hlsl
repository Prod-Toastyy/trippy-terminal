#define TRIPPY_TEXT_MODE 0
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
#define TRIPPY_CRT_STRENGTH 0.45
#define TRIPPY_WAVY_TEXT 0
// Pixel Snow v2: Detailed 8-bit pixel crystal snowflake sprites (5x5 ornate crystals,
// 3x3 crosses/diamonds, and twinkling ice dust) over a starry night sky with CRT bloom.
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

// Detailed pixel-art snowflake sprite evaluator on integer grid (-half..+half)
float pixelFlakeMask(float2 relPx, float pxSize, float style) {
    float2 g = floor(relPx / pxSize);
    float ax = abs(g.x);
    float ay = abs(g.y);

    if (style < 0.33) {
        // 5x5 ornate 8-bit crystal (* + inner ring)
        if (ax > 2.0 || ay > 2.0) return 0.0;
        if (ax == 0.0 && ay == 0.0) return 1.0;
        if ((ax == 0.0 || ay == 0.0) && (ax + ay <= 2.0)) return 0.92;
        if (ax == 1.0 && ay == 1.0) return 0.85;
        if (ax == 2.0 && ay == 2.0) return 0.72;
        return 0.0;
    } else if (style < 0.66) {
        // 5x5 hollow pixel diamond crystal
        if (ax > 2.0 || ay > 2.0) return 0.0;
        float manh = ax + ay;
        if (manh == 2.0 || manh == 0.0) return 1.0;
        if (ax == 2.0 && ay == 2.0) return 0.55;
        return 0.0;
    } else {
        // 3x3 crisp pixel plus / star
        if (ax > 1.0 || ay > 1.0) return 0.0;
        if (ax == 0.0 || ay == 0.0) return 1.0;
        return 0.0;
    }
}

float snowSpriteLayer(float2 p, float cell, float pxSize, float speed, float density, float seed, float bigFlake) {
    float2 q = p;
    q.y -= Time * speed;
    float row = floor(q.y / cell);
    q.x += sin(Time * 0.75 + row * 1.37 + seed) * cell * 0.35 + seed * 97.0;

    float2 id = floor(q / cell);
    float2 f = q - id * cell;
    id += seed;
    float rnd = hash21(id);
    if (rnd > density) return 0.0;

    float margin = pxSize * 3.0;
    float2 center = margin + float2(hash21(id + 1.7), hash21(id + 8.3)) * max(cell - margin * 2.0, 1.0);
    float2 rel = f - center;

    float mask = 0.0;
    if (bigFlake > 0.5) {
        mask = pixelFlakeMask(rel, pxSize, frac(rnd * 17.3));
    } else {
        // Crisp 1-2px twinkling crystal dot
        float2 g = floor(rel / pxSize);
        if (abs(g.x) <= 0.0 && abs(g.y) <= 0.0) mask = 1.0;
    }

    float twinkle = 0.62 + 0.38 * sin(Time * 2.6 + hash21(id + 3.1) * 6.283);
    return mask * twinkle;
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

    float4 src = sampleTerminalCrt(uv);
    float3 color = src.rgb;
    float a = src.a;

    float luma = dot(color, float3(0.299, 0.587, 0.114));
    float bgMask = saturate(1.0 - luma * 3.5);

    // Deep starry winter night gradient
    float3 skyTop = float3(0.005, 0.010, 0.045);
    float3 skyBot = float3(0.025, 0.055, 0.180);
    float3 scene  = lerp(skyTop, skyBot, uv.y);

    // Snap to 2px retro blocks
    float px = max(1.0, Scale) * 2.0;
    float2 p = floor(pos.xy / px) * px;

    // Distant twinkling pixel stars in upper sky
    float2 starCell = floor(p / 32.0);
    float starRnd = hash21(starCell + 55.2);
    if (starRnd > 0.90 && uv.y < 0.62) {
        float2 sp = p - starCell * 32.0 - float2(hash21(starCell + 1.1), hash21(starCell + 2.2)) * 28.0;
        if (abs(sp.x) < px && abs(sp.y) < px) {
            float tw = 0.4 + 0.6 * sin(Time * 3.0 + starRnd * 30.0);
            scene += float3(0.65, 0.80, 1.0) * tw * 0.55;
        }
    }

    // Subtle pixel-art snowy hills at bottom
    float hillX = floor(uv.x * 80.0) / 80.0;
    float hillH = 0.05 + 0.022 * sin(hillX * 9.0) + 0.012 * cos(hillX * 19.0);
    if (uv.y > 1.0 - hillH) {
        scene = lerp(scene, float3(0.14, 0.22, 0.38), 0.70);
    }

    // 4-depth detailed pixel snowflakes
    float dust = snowSpriteLayer(p,  24.0, px,       16.0, 0.34,  5.0, 0.0);
    float far  = snowSpriteLayer(p,  44.0, px,       28.0, 0.30, 11.0, 1.0);
    float mid  = snowSpriteLayer(p,  72.0, px * 1.5, 46.0, 0.26, 37.0, 1.0);
    float near = snowSpriteLayer(p, 118.0, px * 2.0, 74.0, 0.22, 73.0, 1.0);

    float3 snow = dust * float3(0.45, 0.58, 0.90) * 0.55
                + far  * float3(0.62, 0.74, 1.00) * 0.70
                + mid  * float3(0.84, 0.92, 1.00) * 0.88
                + near * float3(1.00, 1.00, 1.00) * 0.98;

    float3 combined = scene + snow;
    float3 boxRim = lerp(float3(0.45, 0.72, 1.0), float3(0.82, 0.92, 1.0), 0.5 + 0.5 * sin(uv.x * 5.0 + Time * 1.1));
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

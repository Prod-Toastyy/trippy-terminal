#define TRIPPY_TEXT_MODE 0
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
#define TRIPPY_CRT_STRENGTH 0.45
#define TRIPPY_WAVY_TEXT 0
#define TRIPPY_ANIM_SPEED 1.00
#define TRIPPY_HUE_SHIFT 0.00
#define TRIPPY_SAT_SCALE 1.00
// Cyber Synthwave (Revamped): Classic Outrun segmented neon sun, smooth twilight mountains,
// pinpoint circular stars (zero squares!), scrolling 3D perspective laser grid, and CRT bloom.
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

// Smooth pinpoint circular starfield (never draws square cells!)
float3 smoothStarLayer(float2 uvAspect, float gridScale, float density, float t, float seed) {
    float2 st = uvAspect * gridScale;
    float2 id = floor(st);
    float2 gv = frac(st) - 0.5;
    float rnd = hash21(id + seed);
    if (rnd < density) return float3(0.0, 0.0, 0.0);

    float2 off = (float2(hash21(id + seed + 13.1), hash21(id + seed + 47.7)) - 0.5) * 0.62;
    float d = length(gv - off);
    float size = lerp(0.025, 0.054, frac(rnd * 29.3));
    float core = exp(-d * d / (size * size * 0.25));
    float halo = exp(-d / (size * 1.45)) * 0.26;
    float tw = 0.55 + 0.45 * sin(t * (1.8 + frac(rnd * 7.1) * 2.2) + rnd * 62.8);
    float3 starCol = lerp(float3(0.78, 0.86, 1.0), float3(1.0, 0.82, 0.96), frac(rnd * 17.3));
    return starCol * (core + halo) * tw;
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
    float2 p = float2((uv.x - 0.5) * aspect, 0.5 - uv.y);

    float4 src = sampleTerminalCrt(uv);
    float3 color = src.rgb;
    float luma = dot(color, float3(0.299, 0.587, 0.114));
    float bgMask = saturate(1.0 - luma * 3.3);

    float horizonY = 0.56;
    float3 scene = float3(0.0, 0.0, 0.0);

    if (uv.y < horizonY) {
        float tSky = uv.y / horizonY;
        scene = lerp(float3(0.024, 0.008, 0.095), float3(0.24, 0.035, 0.27), pow(max(tSky, 0.0001), 1.65));

        // Smooth pinpoint twinkling stars (zero squares!)
        float starFade = 1.0 - smoothstep(0.45, 0.80, tSky);
        if (starFade > 0.001) {
            scene += (smoothStarLayer(uvAspect, 20.0, 0.84, t, 3.7) * 0.50
                    + smoothStarLayer(uvAspect + 2.9, 34.0, 0.88, t * 0.85, 29.1) * 0.34) * starFade;
        }

        // Segmented retro synthwave sun
        float2 sunPos = float2(0.0, 0.5 - horizonY + 0.14);
        float dSun = length(p - sunPos);
        float sunGlow = exp(-dSun * 4.2);
        scene += float3(1.0, 0.18, 0.55) * sunGlow * 0.36;

        if (dSun < 0.21) {
            float sunGrad = saturate((p.y - (sunPos.y - 0.21)) / 0.42);
            float3 sunCol = lerp(float3(1.0, 0.10, 0.48), float3(1.0, 0.85, 0.22), sunGrad);
            float slice = 1.0;
            if (sunGrad < 0.55) {
                float band = frac(sunGrad * 14.0 - t * 0.14);
                slice = smoothstep(0.18, 0.26, band + sunGrad * 0.35);
            }
            float edge = 1.0 - smoothstep(0.198, 0.21, dSun);
            scene = lerp(scene, sunCol, edge * slice * 0.90);
        }

        // Distant synthwave mountain silhouette hugging the horizon (framing the sun)
        float mtnH = (0.045 + 0.032 * sin(uv.x * 13.0 + 0.7) + 0.022 * sin(uv.x * 27.0) + 0.012 * cos(uv.x * 47.0))
                   * smoothstep(0.05, 0.28, abs(uv.x - 0.5));
        float mtnY = horizonY - mtnH;
        float mtnMask = smoothstep(mtnY - 0.004, mtnY + 0.004, uv.y);
        float mtnRim = exp(-abs(uv.y - mtnY) * 160.0) * smoothstep(0.05, 0.25, abs(uv.x - 0.5));
        scene = lerp(scene, float3(0.04, 0.012, 0.10), mtnMask * 0.92);
        scene += float3(0.88, 0.18, 0.68) * mtnRim * 0.55;
    } else {
        // 3D perspective scrolling neon laser grid (smooth anti-aliased horizon fade)
        float dy = max(uv.y - horizonY, 0.004);
        float z = 0.22 / dy;
        float x = (uv.x - 0.5) * aspect * z * 2.2;
        float zScroll = z + t * 1.45;

        float gx = abs(frac(x * 0.9 + 0.5) - 0.5);
        float gz = abs(frac(zScroll * 0.65) - 0.5);

        float lineW = 0.032 + dy * 0.055;
        float gridX = 1.0 - smoothstep(0.0, lineW, gx);
        float gridZ = 1.0 - smoothstep(0.0, lineW, gz);
        float grid  = saturate(max(gridX, gridZ));

        float3 ground = lerp(float3(0.065, 0.014, 0.13), float3(0.018, 0.007, 0.045), saturate(dy * 2.2));
        float3 gridCol = lerp(float3(1.0, 0.12, 0.68), float3(0.05, 0.88, 1.0), 0.5 + 0.5 * sin(uv.x * 4.0 + t * 0.45));
        float distFade = smoothstep(0.0, 0.14, dy);
        scene = ground + gridCol * grid * distFade * 0.78;
    }

    // Bright neon horizon laser line
    float horGlow = exp(-abs(uv.y - horizonY) * 58.0);
    scene += float3(1.0, 0.24, 0.72) * horGlow * 0.62;

    float3 boxRim = lerp(float3(1.0, 0.18, 0.72), float3(0.08, 0.92, 1.0), 0.5 + 0.5 * sin(uv.x * 5.0 + t * 1.1));
    float _boxIn = 0.0;
    color = applyTextBox(color, scene * 0.88, bgMask, uv, boxRim, _boxIn);

    // Bloom + CRT scanlines
    float2 px = 1.5 / max(Resolution, float2(1.0, 1.0));
    float3 blur = (
        shaderTexture.Sample(samplerState, uv + float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv + float2(0.0, px.y)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(0.0, px.y)).rgb
    ) * 0.25;
    color += blur * 0.22 * TRIPPY_BLOOM_STRENGTH * (1.0 - _boxIn * 0.85);

    color = applyCrtScanlines(color, uv);

    return float4(saturate(color), src.a);
}

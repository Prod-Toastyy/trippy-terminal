#define TRIPPY_TEXT_MODE 0
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
#define TRIPPY_CRT_STRENGTH 0.45
#define TRIPPY_WAVY_TEXT 0
#define TRIPPY_ANIM_SPEED 1.00
// Cozy Campfire (Revamped): Smooth pinpoint starry forest night (zero squares!),
// pine silhouettes warmly rim-lit by firelight, stone ring, crossed logs, silky flames & glowing embers.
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

float noise2D(float2 p) {
    float2 i = floor(p);
    float2 f = frac(p);
    float2 u = f * f * (3.0 - 2.0 * f);
    float a = hash21(i);
    float b = hash21(i + float2(1.0, 0.0));
    float c = hash21(i + float2(0.0, 1.0));
    float d = hash21(i + float2(1.0, 1.0));
    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
}

float fbm(float2 p) {
    float v = 0.0;
    float a = 0.5;
    for (int i = 0; i < 4; i++) {
        v += a * noise2D(p);
        p = p * 2.03 + float2(1.7, 9.2);
        a *= 0.5;
    }
    return v;
}

float sdBox(float2 pt, float2 b) {
    float2 d = abs(pt) - b;
    return length(max(d, 0.0)) + min(max(d.x, d.y), 0.0);
}

float2 rot2D(float2 pt, float ang) {
    float c = cos(ang);
    float s = sin(ang);
    return float2(pt.x * c - pt.y * s, pt.x * s + pt.y * c);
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
    float size = lerp(0.028, 0.062, frac(rnd * 29.3));
    float core = exp(-d * d / (size * size * 0.25));
    float halo = exp(-d / (size * 1.45)) * 0.28;
    float tw = 0.55 + 0.45 * sin(t * (1.5 + frac(rnd * 7.1) * 2.2) + rnd * 62.8);
    float3 starCol = lerp(float3(0.78, 0.86, 1.0), float3(1.0, 0.90, 0.76), frac(rnd * 17.3));
    return starCol * (core + halo) * tw;
}

// Rising silky glowing circular campfire embers
float sparkLayer(float2 fp, float scale, float speed, float t) {
    if (fp.y < -0.02 || fp.y > 0.52 || abs(fp.x) > 0.36) return 0.0;
    float2 st = fp * scale;
    st.y -= t * speed;
    st.x += sin(st.y * 0.80 + t * 1.6) * 0.36;

    float2 id = floor(st);
    float2 gv = frac(st) - 0.5;
    float rnd = hash21(id + 31.7);
    if (rnd < 0.72) return 0.0;

    float2 offset = (float2(hash21(id + 5.1), hash21(id + 91.4)) - 0.5) * 0.48;
    float d = length(gv - offset);
    float dotMask = exp(-d * d * 240.0) + exp(-d * 18.0) * 0.28;
    float fadeH = (1.0 - smoothstep(0.12, 0.50, fp.y)) * (1.0 - smoothstep(0.08, 0.34, abs(fp.x)));
    float twinkle = 0.58 + 0.42 * sin(t * 6.5 + rnd * 28.0);
    return dotMask * fadeH * twinkle;
}

// Gentle warm forest fireflies drifting softly on the sides
float fireflyLayer(float2 uvAspect, float scale, float t, float seed) {
    float2 st = uvAspect * scale;
    st.x += sin(t * 0.28 + seed) * 0.5;
    st.y += cos(t * 0.22 + seed * 1.7) * 0.35;

    float2 id = floor(st);
    float2 gv = frac(st) - 0.5;
    float rnd = hash21(id + seed * 19.3);
    if (rnd < 0.87) return 0.0;

    float2 off = float2(sin(t * 0.7 + rnd * 20.0), cos(t * 0.55 + rnd * 31.0)) * 0.24;
    float d = length(gv - off);
    float pulse = pow(max(0.5 + 0.5 * sin(t * 2.1 + rnd * 40.0), 0.0001), 2.4);
    return (exp(-d * d * 320.0) + exp(-d * 16.0) * 0.32) * pulse;
}

float pineSilhouette(float2 uv, float xPos, float h, float w) {
    float dx = abs(uv.x - xPos);
    float yFromBot = 1.0 - uv.y;
    if (yFromBot < 0.0 || yFromBot > h) return 0.0;
    float t = yFromBot / h;
    float tier = frac(t * 5.0);
    float tierW = w * (1.0 - t * 0.86) * (0.52 + 0.48 * (1.0 - tier));
    return 1.0 - smoothstep(tierW * 0.82, tierW, dx);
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

// Readability modes: 0 = Off, 1 = Smart text-only drop-shadow (skips CLI dividers, pixel-art & TUI panels)
float3 applyTextBox(float3 baseColor, float3 scene, float bgMask, float2 uv, float3 themeOutline, out float boxInside) {
    scene *= TRIPPY_BG_INTENSITY;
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
    float luma = dot(color, float3(0.299, 0.587, 0.114));
    float bgMask = saturate(1.0 - luma * 3.2);

    float2 p = float2((uv.x - 0.5) * aspect, 0.5 - uv.y);

    // Rich starry night forest sky
    float3 skyTop = float3(0.016, 0.022, 0.058);
    float3 skyMid = float3(0.024, 0.026, 0.052);
    float3 skyBot = float3(0.032, 0.020, 0.020);
    float3 scene  = lerp(skyTop, skyMid, smoothstep(0.0, 0.45, uv.y));
    scene = lerp(scene, skyBot, smoothstep(0.42, 0.90, uv.y));

    // Smooth pinpoint twinkling stars in upper sky (zero squares!)
    float skyFade = 1.0 - smoothstep(0.38, 0.66, uv.y);
    if (skyFade > 0.001) {
        float3 stars = smoothStarLayer(uvAspect, 20.0, 0.84, t, 11.7) * 0.55
                     + smoothStarLayer(uvAspect + 3.4, 34.0, 0.88, t * 0.8, 43.2) * 0.38;
        scene += stars * skyFade;
    }

    // Campfire flicker & warm radial firelight pool
    float2 fp = p - float2(0.0, -0.06);
    float flicker = 0.90 + 0.10 * sin(t * 5.8) * cos(t * 3.6 + 0.6);
    float fireDist = length(fp - float2(0.0, 0.05));

    // Pine forest silhouettes framing the clearing (warmly rim-lit on fire-facing edges)
    float trees = 0.0;
    trees = max(trees, pineSilhouette(uv, 0.05, 0.42, 0.068));
    trees = max(trees, pineSilhouette(uv, 0.12, 0.30, 0.052));
    trees = max(trees, pineSilhouette(uv, 0.19, 0.22, 0.040));
    trees = max(trees, pineSilhouette(uv, 0.81, 0.23, 0.042));
    trees = max(trees, pineSilhouette(uv, 0.88, 0.32, 0.054));
    trees = max(trees, pineSilhouette(uv, 0.95, 0.44, 0.070));
    float3 treeCol = float3(0.015, 0.028, 0.024) + float3(0.18, 0.07, 0.018) * exp(-fireDist * 2.1) * flicker;
    scene = lerp(scene, treeCol, trees * 0.94);

    // Forest clearing ground warmly illuminated by the campfire
    float groundMask = smoothstep(0.68, 0.85, uv.y);
    float3 groundCol = float3(0.024, 0.019, 0.016) + float3(0.36, 0.13, 0.025) * exp(-length(float2(fp.x * 1.0, (fp.y + 0.10) * 2.2)) * 2.5) * flicker;
    scene = lerp(scene, groundCol, groundMask * 0.86);

    // Rich radial campfire glow across the night air
    float glow = exp(-fireDist * 3.2) * flicker;
    scene += float3(0.68, 0.24, 0.045) * glow * 0.62;
    scene += float3(0.40, 0.13, 0.025) * exp(-fireDist * 1.45) * flicker * 0.28;

    // Cozy ring of rounded campfire stones around the base
    for (int s = 0; s < 7; s++) {
        float fs = (float)s;
        float stoneAng = -2.9 + (fs / 6.0) * 2.65;
        float2 stonePos = float2(cos(stoneAng) * 0.135, -0.078 + sin(stoneAng) * 0.032);
        float sd = length((fp - stonePos) * float2(1.0, 1.55));
        float sm = 1.0 - smoothstep(0.015, 0.024, sd);
        float stoneLight = saturate(1.0 - length(fp - stonePos) * 9.5) * flicker;
        float3 stoneCol = float3(0.085, 0.078, 0.078) + float3(0.40, 0.15, 0.035) * (0.45 + 0.55 * stoneLight);
        scene = lerp(scene, stoneCol, sm * 0.94);
    }

    // Pulsing glowing ember coal bed
    float coalDist = length(float2(fp.x * 1.12, (fp.y + 0.068) * 3.2));
    float coalMask = 1.0 - smoothstep(0.052, 0.155, coalDist);
    float coalPulse = 0.76 + 0.24 * noise2D(fp * 26.0 + float2(t * 1.2, 0.0));
    scene = lerp(scene, float3(1.00, 0.32, 0.045) * coalPulse, coalMask * 0.86);

    // Crossed wooden logs with wood grain & glowing underside
    float2 logPos = fp - float2(0.0, -0.060);
    float dLog1 = sdBox(rot2D(logPos,  0.30), float2(0.108, 0.015));
    float dLog2 = sdBox(rot2D(logPos, -0.30), float2(0.108, 0.015));
    float dLogs = min(dLog1, dLog2);
    float logMask = 1.0 - smoothstep(0.0, 0.007, dLogs);
    float woodGrain = noise2D(logPos * float2(35.0, 90.0));
    float3 logCol = lerp(float3(0.14, 0.065, 0.03), float3(0.26, 0.12, 0.05), woodGrain);
    float underGlow = (1.0 - smoothstep(0.0, 0.10, length(logPos))) * flicker;
    logCol += float3(0.66, 0.20, 0.025) * underGlow * 0.70;
    scene = lerp(scene, logCol, logMask * 0.94);

    // Silky multi-layered dancing flames
    float flameHeight = 0.27;
    float fy = saturate((fp.y + 0.048) / flameHeight);
    float sway = (fbm(float2(fp.x * 5.2 + t * 0.30, fp.y * 4.6 - t * 2.4)) - 0.5) * (0.035 + 0.13 * fy);
    float fx = fp.x + sway;
    float width = 0.104 * pow(max(1.0 - fy, 0.0001), 0.72) * smoothstep(0.0, 0.18, fy + 0.04);
    float turb = fbm(float2(fx * 10.0, fp.y * 8.2 - t * 3.6));
    float shape = 1.0 - abs(fx) / max(width, 0.0001);

    float flameOuter = smoothstep(0.04, 0.62, shape + (turb - 0.48) * 0.82)
                     * smoothstep(-0.058, 0.0, fp.y)
                     * (1.0 - smoothstep(flameHeight - 0.09, flameHeight, fp.y));

    float flameMid = smoothstep(0.24, 0.76, shape + (turb - 0.50) * 0.62)
                   * smoothstep(-0.048, 0.01, fp.y)
                   * (1.0 - smoothstep(flameHeight * 0.52, flameHeight * 0.82, fp.y));

    float coreDist = length(float2(fx * 2.4, (fp.y - 0.018) * 1.48));
    float flameCore = (1.0 - smoothstep(0.03, 0.13, coreDist)) * flameOuter;

    float3 flameCol = float3(0.96, 0.24, 0.03) * flameOuter;
    flameCol = lerp(flameCol, float3(1.00, 0.62, 0.10), flameMid);
    flameCol = lerp(flameCol, float3(1.00, 0.96, 0.74), flameCore);
    scene += flameCol * 0.90 * flicker;

    // Rising silky glowing sparks & embers (smooth circular bokeh)
    float sparks = sparkLayer(fp, 20.0, 0.17, t)
                 + sparkLayer(fp + float2(0.05, 0.0), 30.0, 0.23, t + 4.2)
                 + sparkLayer(fp - float2(0.04, 0.0), 15.0, 0.13, t + 8.9) * 0.75;
    scene += float3(1.0, 0.68, 0.20) * saturate(sparks) * 0.88;

    // Subtle warm fireflies drifting in the forest air
    float flies = fireflyLayer(uvAspect, 7.0, t, 1.3) + fireflyLayer(uvAspect + 2.1, 10.0, t * 0.85, 5.7) * 0.68;
    scene += float3(1.0, 0.86, 0.42) * saturate(flies) * 0.52;

    float3 boxRim = lerp(float3(1.0, 0.48, 0.12), float3(1.0, 0.78, 0.30), 0.5 + 0.5 * sin(uv.x * 6.0 + t * 1.4));
    float _boxIn = 0.0;
    color = applyTextBox(color, scene, bgMask, uv, boxRim, _boxIn);

    // Soft warm hearth bloom
    float2 px = 1.4 / max(Resolution, float2(1.0, 1.0));
    float3 blur = (
        shaderTexture.Sample(samplerState, uv + float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv + float2(0.0, px.y)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(0.0, px.y)).rgb
    ) * 0.25;
    color += blur * float3(1.0, 0.90, 0.78) * 0.20 * TRIPPY_BLOOM_STRENGTH * (1.0 - _boxIn * 0.85);

    color = applyCrtScanlines(color, uv);

    return float4(saturate(color), src.a);
}

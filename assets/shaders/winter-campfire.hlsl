#define TRIPPY_TEXT_MODE 0
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
#define TRIPPY_CRT_STRENGTH 0.45
#define TRIPPY_WAVY_TEXT 0
// Cozy Campfire: Starry night forest clearing, pine silhouettes warmly rim-lit by
// firelight, stone fire ring, crossed wooden logs, dancing flames, and rising embers.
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

// Rising glowing campfire embers & sparks
float sparkLayer(float2 fp, float scale, float speed, float t) {
    if (fp.y < -0.02 || fp.y > 0.48 || abs(fp.x) > 0.34) return 0.0;
    float2 st = fp * scale;
    st.y -= t * speed;
    st.x += sin(st.y * 0.85 + t * 2.1) * 0.42;

    float2 id = floor(st);
    float2 gv = frac(st) - 0.5;
    float rnd = hash21(id + 31.7);
    if (rnd < 0.72) return 0.0;

    float2 offset = (float2(hash21(id + 5.1), hash21(id + 91.4)) - 0.5) * 0.62;
    float d = length(gv - offset);
    float dotMask = 1.0 - smoothstep(0.02, 0.12, d);
    float fadeH = (1.0 - smoothstep(0.10, 0.46, fp.y)) * (1.0 - smoothstep(0.08, 0.32, abs(fp.x)));
    float twinkle = 0.52 + 0.48 * sin(t * 8.5 + rnd * 28.0);
    return dotMask * fadeH * twinkle;
}

// Gentle warm forest fireflies drifting on the sides
float fireflyLayer(float2 uvAspect, float scale, float t, float seed) {
    float2 st = uvAspect * scale;
    st.x += sin(t * 0.35 + seed) * 0.6;
    st.y += cos(t * 0.28 + seed * 1.7) * 0.4;

    float2 id = floor(st);
    float2 gv = frac(st) - 0.5;
    float rnd = hash21(id + seed * 19.3);
    if (rnd < 0.86) return 0.0;

    float2 off = float2(sin(t * 0.9 + rnd * 20.0), cos(t * 0.7 + rnd * 31.0)) * 0.28;
    float d = length(gv - off);
    float pulse = pow(max(0.5 + 0.5 * sin(t * 2.6 + rnd * 40.0), 0.0001), 2.5);
    return (1.0 - smoothstep(0.015, 0.085, d)) * pulse;
}

float pineSilhouette(float2 uv, float xPos, float h, float w) {
    float dx = abs(uv.x - xPos);
    float yFromBot = 1.0 - uv.y;
    if (yFromBot < 0.0 || yFromBot > h) return 0.0;
    float t = yFromBot / h;
    float tier = frac(t * 5.0);
    float tierW = w * (1.0 - t * 0.86) * (0.52 + 0.48 * (1.0 - tier));
    return 1.0 - smoothstep(tierW * 0.84, tierW, dx);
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
    float bgMask = saturate(1.0 - luma * 3.2);

    float2 p = float2((uv.x - 0.5) * aspect, 0.5 - uv.y);

    // Warm starry night forest sky
    float3 skyTop = float3(0.022, 0.028, 0.068);
    float3 skyBot = float3(0.032, 0.022, 0.024);
    float3 scene  = lerp(skyTop, skyBot, uv.y);

    // Subtle twinkling stars in upper sky
    if (uv.y < 0.65) {
        float2 sc = floor(uv * float2(105.0, 60.0));
        float sr = hash21(sc + 11.7);
        if (sr > 0.968) {
            float tw = 0.40 + 0.60 * sin(Time * 2.5 + sr * 48.0);
            float3 starCol = lerp(float3(0.85, 0.90, 1.0), float3(1.0, 0.92, 0.78), frac(sr * 13.0));
            scene += starCol * tw * 0.50 * (1.0 - smoothstep(0.45, 0.65, uv.y));
        }
    }

    // Campfire flicker & warm radial firelight pool
    float2 fp = p - float2(0.0, -0.06);
    float flicker = 0.88 + 0.12 * sin(Time * 7.1) * cos(Time * 4.3 + 0.6);
    float fireDist = length(fp - float2(0.0, 0.05));

    // Pine forest silhouettes framing the clearing (warmly lit on fire-facing edges)
    float trees = 0.0;
    trees = max(trees, pineSilhouette(uv, 0.05, 0.42, 0.068));
    trees = max(trees, pineSilhouette(uv, 0.12, 0.30, 0.052));
    trees = max(trees, pineSilhouette(uv, 0.19, 0.22, 0.040));
    trees = max(trees, pineSilhouette(uv, 0.81, 0.23, 0.042));
    trees = max(trees, pineSilhouette(uv, 0.88, 0.32, 0.054));
    trees = max(trees, pineSilhouette(uv, 0.95, 0.44, 0.070));
    float3 treeCol = float3(0.018, 0.032, 0.026) + float3(0.16, 0.06, 0.015) * exp(-fireDist * 2.2) * flicker;
    scene = lerp(scene, treeCol, trees * 0.92);

    // Forest clearing ground warmly illuminated by the campfire
    float groundMask = smoothstep(0.68, 0.84, uv.y);
    float3 groundCol = float3(0.026, 0.022, 0.018) + float3(0.32, 0.11, 0.02) * exp(-length(float2(fp.x * 1.0, (fp.y + 0.10) * 2.2)) * 2.6) * flicker;
    scene = lerp(scene, groundCol, groundMask * 0.85);

    // Rich radial campfire glow across the night air
    float glow = exp(-fireDist * 3.4) * flicker;
    scene += float3(0.66, 0.23, 0.04) * glow * 0.62;
    scene += float3(0.38, 0.12, 0.02) * exp(-fireDist * 1.45) * flicker * 0.28;

    // Cozy ring of campfire stones around the base
    for (int s = 0; s < 7; s++) {
        float fs = (float)s;
        float stoneAng = -2.9 + (fs / 6.0) * 2.65; // front semicircle
        float2 stonePos = float2(cos(stoneAng) * 0.135, -0.078 + sin(stoneAng) * 0.032);
        float sd = length((fp - stonePos) * float2(1.0, 1.55));
        float sm = 1.0 - smoothstep(0.016, 0.024, sd);
        float stoneLight = saturate(1.0 - length(fp - stonePos) * 10.0) * flicker;
        float3 stoneCol = float3(0.09, 0.08, 0.08) + float3(0.36, 0.13, 0.03) * (0.45 + 0.55 * stoneLight);
        scene = lerp(scene, stoneCol, sm * 0.92);
    }

    // Pulsing glowing ember coal bed
    float coalDist = length(float2(fp.x * 1.12, (fp.y + 0.068) * 3.2));
    float coalMask = 1.0 - smoothstep(0.055, 0.155, coalDist);
    float coalPulse = 0.74 + 0.26 * noise2D(fp * 28.0 + float2(Time * 1.5, 0.0));
    scene = lerp(scene, float3(0.98, 0.30, 0.04) * coalPulse, coalMask * 0.85);

    // Crossed wooden logs with wood grain & glowing underside
    float2 logPos = fp - float2(0.0, -0.060);
    float dLog1 = sdBox(rot2D(logPos,  0.30), float2(0.108, 0.015));
    float dLog2 = sdBox(rot2D(logPos, -0.30), float2(0.108, 0.015));
    float dLogs = min(dLog1, dLog2);
    float logMask = 1.0 - smoothstep(0.0, 0.007, dLogs);
    float woodGrain = noise2D(logPos * float2(35.0, 90.0));
    float3 logCol = lerp(float3(0.14, 0.065, 0.03), float3(0.26, 0.12, 0.05), woodGrain);
    float underGlow = (1.0 - smoothstep(0.0, 0.10, length(logPos))) * flicker;
    logCol += float3(0.62, 0.18, 0.02) * underGlow * 0.68;
    scene = lerp(scene, logCol, logMask * 0.94);

    // Rich multi-layered flickering flames
    float flameHeight = 0.27;
    float fy = saturate((fp.y + 0.048) / flameHeight);
    float sway = (fbm(float2(fp.x * 5.8 + Time * 0.35, fp.y * 5.0 - Time * 2.9)) - 0.5) * (0.038 + 0.14 * fy);
    float fx = fp.x + sway;
    float width = 0.102 * pow(max(1.0 - fy, 0.0001), 0.72) * smoothstep(0.0, 0.18, fy + 0.04);
    float turb = fbm(float2(fx * 11.0, fp.y * 8.8 - Time * 4.2));
    float shape = 1.0 - abs(fx) / max(width, 0.0001);

    float flameOuter = smoothstep(0.04, 0.60, shape + (turb - 0.48) * 0.85)
                     * smoothstep(-0.058, 0.0, fp.y)
                     * (1.0 - smoothstep(flameHeight - 0.09, flameHeight, fp.y));

    float flameMid = smoothstep(0.25, 0.76, shape + (turb - 0.50) * 0.65)
                   * smoothstep(-0.048, 0.01, fp.y)
                   * (1.0 - smoothstep(flameHeight * 0.52, flameHeight * 0.82, fp.y));

    float coreDist = length(float2(fx * 2.5, (fp.y - 0.018) * 1.50));
    float flameCore = (1.0 - smoothstep(0.03, 0.13, coreDist)) * flameOuter;

    float3 flameCol = float3(0.96, 0.22, 0.03) * flameOuter;
    flameCol = lerp(flameCol, float3(1.00, 0.60, 0.09), flameMid);
    flameCol = lerp(flameCol, float3(1.00, 0.95, 0.70), flameCore);
    scene += flameCol * 0.88 * flicker;

    // Rising glowing sparks & embers
    float sparks = sparkLayer(fp, 22.0, 0.20, Time)
                 + sparkLayer(fp + float2(0.05, 0.0), 32.0, 0.27, Time + 4.2)
                 + sparkLayer(fp - float2(0.04, 0.0), 16.0, 0.15, Time + 8.9) * 0.8;
    scene += float3(1.0, 0.70, 0.22) * saturate(sparks) * 0.92;

    // Subtle warm fireflies drifting in the forest air
    float flies = fireflyLayer(uvAspect, 7.5, Time, 1.3) + fireflyLayer(uvAspect + 2.1, 10.5, Time * 0.85, 5.7) * 0.7;
    scene += float3(1.0, 0.86, 0.40) * saturate(flies) * 0.55;

    float3 boxRim = lerp(float3(1.0, 0.48, 0.12), float3(1.0, 0.78, 0.30), 0.5 + 0.5 * sin(uv.x * 6.0 + Time * 1.4));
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

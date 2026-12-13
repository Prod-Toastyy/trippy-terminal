#define TRIPPY_TEXT_MODE 0
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
#define TRIPPY_CRT_STRENGTH 0.45
#define TRIPPY_WAVY_TEXT 0
#define TRIPPY_ANIM_SPEED 1.00
#define TRIPPY_HUE_SHIFT 0.00
#define TRIPPY_SAT_SCALE 1.00
// Sakura Twilight: Moonlit Japanese cherry-blossom night ??? velvety dusk-indigo & rose sky,
// glowing ivory-rose moon, drifting twilight clouds, swaying sakura tree bough, and delicate fluttering petals.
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
        p = p * 2.03 + float2(2.4, 5.7);
        a *= 0.5;
    }
    return v;
}

float2 rot2D(float2 pt, float ang) {
    float c = cos(ang);
    float s = sin(ang);
    return float2(pt.x * c - pt.y * s, pt.x * s + pt.y * c);
}

float sdSegment(float2 p, float2 a, float2 b) {
    float2 pa = p - a;
    float2 ba = b - a;
    float h = saturate(dot(pa, ba) / max(dot(ba, ba), 0.00001));
    return length(pa - ba * h);
}

// Smooth pinpoint circular starfield (zero squares!)
float3 smoothStarLayer(float2 uvAspect, float gridScale, float density, float t, float seed) {
    float2 st = uvAspect * gridScale;
    float2 id = floor(st);
    float2 gv = frac(st) - 0.5;
    float rnd = hash21(id + seed);
    if (rnd < density) return float3(0.0, 0.0, 0.0);

    float2 off = (float2(hash21(id + seed + 13.1), hash21(id + seed + 47.7)) - 0.5) * 0.60;
    float d = length(gv - off);
    float size = lerp(0.024, 0.050, frac(rnd * 29.3));
    float core = exp(-d * d / (size * size * 0.25));
    float halo = exp(-d / (size * 1.45)) * 0.25;
    float tw = 0.55 + 0.45 * sin(t * (1.6 + frac(rnd * 7.1) * 2.0) + rnd * 62.8);
    float3 starCol = lerp(float3(0.95, 0.84, 1.0), float3(1.0, 0.92, 0.96), frac(rnd * 17.3));
    return starCol * (core + halo) * tw;
}

// Delicate shaded fluttering sakura petal (returns float2(alpha, sheen))
float2 petalLayer(float2 uvAspect, float scale, float speedY, float windX, float t, float seed) {
    // Organic swirling wind field
    float2 st = uvAspect * scale;
    st.y -= t * speedY;
    st.x -= t * windX + sin(uvAspect.y * 2.8 + t * 0.7 + seed) * 0.55 + cos(st.y * 0.55 + t * 0.9) * 0.28;

    float2 id = floor(st);
    float2 gv = frac(st) - 0.5;
    float rnd = hash21(id + seed);
    if (rnd < 0.70) return float2(0.0, 0.0);

    float2 off = (float2(hash21(id + 13.7), hash21(id + 47.2)) - 0.5) * 0.46;
    float spin = t * (0.9 + rnd * 1.4) + rnd * 6.283 + sin(t * 1.5 + rnd * 10.0) * 0.6;
    float2 q = rot2D(gv - off, spin);

    // Gentle 3D flutter foreshortening
    float flutter = cos(t * (1.6 + frac(rnd * 5.3) * 1.2) + rnd * 19.0);
    float squash = 0.38 + 0.62 * abs(flutter);
    q.y /= max(squash, 0.28);

    // Graceful tapered sakura petal silhouette (pointed base, soft bilobed tip)
    float sz = lerp(0.085, 0.145, frac(rnd * 11.3));
    float2 p = q / sz;
    // Slight inward taper toward base (p.x < 0) and gentle notch at tip (p.x > 0)
    float width = 0.56 * smoothstep(-1.05, 0.15, p.x) * (1.0 - 0.22 * smoothstep(0.3, 1.0, p.x));
    float dBody = length(float2(p.x * 0.85, p.y / max(width, 0.08))) - 0.82;
    float dNotch = 0.26 - length(p - float2(0.95, 0.0));
    float sdf = max(dBody, dNotch);

    float alpha = 1.0 - smoothstep(-0.10, 0.12, sdf);
    float sheen = saturate(0.45 + 0.55 * (p.x * 0.5 + 0.5) * (0.5 + 0.5 * flutter));
    return float2(alpha * lerp(0.65, 1.0, frac(rnd * 23.1)), sheen);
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

    // 1. Atmospheric Japanese twilight sky: deep indigo -> dusky violet -> warm sakura-rose mist
    float3 skyTop = float3(0.022, 0.018, 0.062);
    float3 skyMid = float3(0.085, 0.028, 0.115);
    float3 skyBot = float3(0.195, 0.052, 0.138);
    float3 scene = lerp(skyTop, skyMid, smoothstep(0.0, 0.52, uv.y));
    scene = lerp(scene, skyBot, smoothstep(0.45, 1.0, uv.y));

    // Pinpoint twinkling twilight stars in upper sky
    float starFade = 1.0 - smoothstep(0.35, 0.68, uv.y);
    if (starFade > 0.001) {
        scene += (smoothStarLayer(uvAspect, 20.0, 0.85, t, 9.4) * 0.42
                + smoothStarLayer(uvAspect + 3.1, 35.0, 0.89, t * 0.8, 41.2) * 0.28) * starFade;
    }

    // 2. Soft drifting moonlit twilight clouds
    float c1 = fbm(float2(uvAspect.x * 1.4 - t * 0.028, uvAspect.y * 2.2 + 0.5));
    float c2 = fbm(float2(uvAspect.x * 2.4 - t * 0.045 + 3.2, uvAspect.y * 3.1));
    float cloud = smoothstep(0.46, 0.78, c1 * 0.65 + c2 * 0.35);

    // 3. Luminous pale rose-ivory full moon tucked softly in upper-right sky
    float2 moonPos = float2(0.38 * aspect, 0.23);
    float dMoon = length(p - moonPos);
    float moonHalo = exp(-dMoon * 3.4);
    float moonSoft = exp(-dMoon * 1.4) * 0.25;
    float moonDisk = 1.0 - smoothstep(0.072, 0.080, dMoon);
    float moonDetail = fbm((p - moonPos) * 26.0 + 4.1);
    float3 moonCol = lerp(float3(0.96, 0.84, 0.90), float3(1.00, 0.94, 0.96), 0.55 + 0.45 * moonDetail);

    // Moonlit clouds catch warm rose-silver light near the moon
    float3 cloudCol = lerp(float3(0.14, 0.045, 0.14), float3(0.55, 0.24, 0.38), exp(-dMoon * 1.8));
    scene += cloudCol * cloud * 0.30 * (1.0 - smoothstep(0.65, 1.0, uv.y));
    scene += float3(0.68, 0.26, 0.46) * moonHalo * 0.42 + float3(0.36, 0.12, 0.26) * moonSoft;
    scene = lerp(scene, moonCol, moonDisk * 0.88);

    // 4. Graceful swaying sakura tree bough sweeping in from upper-left with moonlit blossom clusters
    float breeze = sin(t * 0.85) * 0.012;
    float2 b0 = float2(-0.52 * aspect, 0.48);
    float2 b1 = float2(-0.34 * aspect, 0.35 + breeze * 0.4);
    float2 b2 = float2(-0.18 * aspect, 0.28 + breeze * 0.8);
    float2 b3 = float2(-0.04 * aspect, 0.26 + breeze * 1.2);
    float2 b4 = float2(-0.24 * aspect, 0.41 + breeze * 0.6);

    float dBr = min(
        min(sdSegment(p, b0, b1) - 0.014, sdSegment(p, b1, b2) - 0.009),
        min(sdSegment(p, b2, b3) - 0.005, sdSegment(p, b1, b4) - 0.006)
    );
    float branchMask = 1.0 - smoothstep(-0.002, 0.005, dBr);

    // Soft glowing blossom clusters tucked along the bough tips
    float bl = 0.0;
    float2 cPts[5] = {
        b1 + float2(0.02, -0.02),
        b2 + float2(0.01, -0.03),
        b3 + float2(0.02, -0.01),
        b4 + float2(0.03, 0.01),
        lerp(b2, b3, 0.5) + float2(-0.01, 0.035)
    };
    float cRad[5] = { 0.072, 0.068, 0.056, 0.062, 0.052 };
    [unroll]
    for (int i = 0; i < 5; i++) {
        float n = fbm((p - cPts[i]) * 24.0 + float((float)i * 3.1));
        float d = length(p - cPts[i]) - cRad[i] * (0.72 + 0.50 * n);
        bl = max(bl, (1.0 - smoothstep(-0.012, 0.022, d)) * (0.65 + 0.35 * n));
    }
    scene = lerp(scene, float3(0.045, 0.020, 0.050), branchMask * 0.90);
    float3 blossomCol = lerp(float3(0.55, 0.16, 0.36), float3(1.00, 0.72, 0.86), saturate(bl * 1.25));
    scene = lerp(scene, blossomCol, bl * 0.76);

    // 5. Delicate fluttering sakura petals drifting diagonally in the moonlit breeze (3 depth layers)
    float2 pFar  = petalLayer(uvAspect,       15.0, 0.055, 0.085, t,  3.1);
    float2 pMid  = petalLayer(uvAspect + 2.4,  9.5, 0.085, 0.130, t,  8.7);
    float2 pNear = petalLayer(uvAspect + 5.1,  6.2, 0.115, 0.175, t, 15.3);

    float3 colFar  = lerp(float3(0.75, 0.30, 0.55), float3(0.98, 0.68, 0.84), pFar.y);
    float3 colMid  = lerp(float3(0.88, 0.42, 0.66), float3(1.00, 0.80, 0.91), pMid.y);
    float3 colNear = lerp(float3(0.94, 0.54, 0.76), float3(1.00, 0.92, 0.96), pNear.y);

    scene = lerp(scene, colFar,  pFar.x  * 0.50);
    scene = lerp(scene, colMid,  pMid.x  * 0.72);
    scene = lerp(scene, colNear, pNear.x * 0.88);

    // Subtle soft rose mist along the very bottom horizon
    scene += float3(0.28, 0.07, 0.18) * smoothstep(0.72, 1.0, uv.y) * 0.38;

    float3 boxRim = lerp(float3(1.0, 0.46, 0.76), float3(1.0, 0.82, 0.92), 0.5 + 0.5 * sin(uv.x * 5.0 + t * 1.1));
    float _boxIn = 0.0;
    color = applyTextBox(color, scene, bgMask, uv, boxRim, _boxIn);

    // Soft rose-silver bloom
    float2 px = 1.5 / max(Resolution, float2(1.0, 1.0));
    float3 blur = (
        shaderTexture.Sample(samplerState, uv + float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv + float2(0.0, px.y)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(0.0, px.y)).rgb
    ) * 0.25;
    color += blur * float3(1.0, 0.86, 0.94) * 0.20 * TRIPPY_BLOOM_STRENGTH * (1.0 - _boxIn * 0.85);

    color = applyCrtScanlines(color, uv);

    return float4(saturate(color), src.a);
}

#define TRIPPY_TEXT_MODE 0
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
#define TRIPPY_CRT_STRENGTH 0.45
#define TRIPPY_WAVY_TEXT 0
#define TRIPPY_ANIM_SPEED 1.00
#define TRIPPY_HUE_SHIFT 0.00
#define TRIPPY_SAT_SCALE 1.00
// Midnight Harbor Fireworks (Rebuilt): Staggered chrysanthemum & weeping-willow fireworks
// with illuminated smoke puffs, glowing city skyline silhouettes, pinpoint stars,
// and shimmering harbor water reflections along the bottom.
Texture2D shaderTexture;
SamplerState samplerState;

cbuffer PixelShaderSettings {
    float  Time;
    float  Scale;
    float2 Resolution;
    float4 Background;
};

float hash11(float p) {
    p = frac(p * 0.1031);
    p *= p + 33.33;
    p *= p + p;
    return frac(p);
}

float hash21(float2 p) {
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float2 hash12(float p) {
    float3 p3 = frac(float3(p, p, p) * float3(0.1031, 0.1030, 0.0973));
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.xx + p3.yz) * p3.zy);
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

float3 hsv2rgb(float h, float s, float v) {
    float3 k = frac(float3(h, h + 2.0 / 3.0, h + 1.0 / 3.0));
    float3 p = abs(k * 6.0 - 3.0);
    return v * lerp(float3(1.0, 1.0, 1.0), saturate(p - 1.0), s);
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
    float halo = exp(-d / (size * 1.45)) * 0.24;
    float tw = 0.55 + 0.45 * sin(t * (1.7 + frac(rnd * 7.1) * 2.0) + rnd * 62.8);
    float3 starCol = lerp(float3(0.76, 0.85, 1.0), float3(1.0, 0.90, 0.78), frac(rnd * 17.3));
    return starCol * (core + halo) * tw;
}

// Rich realistic firework shell (alternates dual-ring Chrysanthemum & weeping Golden Willow)
float3 fireworkShell(float2 p, float t, float seed) {
    float cycle = 4.4 + hash11(seed * 7.1) * 1.4;
    float shiftT = t + seed * 2.31;
    float localT = fmod(shiftT, cycle);
    float burstId = floor(shiftT / cycle) + seed * 19.7;

    float2 rnd = hash12(burstId);
    float2 center = float2((rnd.x - 0.5) * 1.25, 0.08 + rnd.y * 0.28);
    float launchX = center.x + (hash11(burstId + 5.1) - 0.5) * 0.14;

    float launchDur = 0.85;
    float3 col = float3(0.0, 0.0, 0.0);

    // Pick shell archetype: ~38% luxury Golden Willow, ~62% dual-color Chrysanthemum
    float shellType = hash11(burstId * 1.91);
    bool isWillow = (shellType < 0.38);

    float hue = frac(hash11(burstId * 3.17) + seed * 0.29);
    float3 baseCol   = isWillow ? float3(1.00, 0.76, 0.30) : hsv2rgb(hue, 0.82, 1.0);
    float3 accentCol = isWillow ? float3(1.00, 0.92, 0.68) : hsv2rgb(frac(hue + 0.18), 0.72, 1.0);

    if (localT < launchDur) {
        float lt = localT / launchDur;
        float ease = 1.0 - pow(max(1.0 - lt, 0.0001), 2.2);
        float2 rocketPos = float2(lerp(launchX, center.x, ease), lerp(-0.26, center.y, ease));
        float2 prevPos   = float2(lerp(launchX, center.x, max(ease - 0.12, 0.0)), lerp(-0.26, center.y, max(ease - 0.12, 0.0)));

        float2 pa = p - prevPos;
        float2 ba = rocketPos - prevPos;
        float h = saturate(dot(pa, ba) / max(dot(ba, ba), 0.00001));
        float dSeg = length(pa - ba * h);
        float dHead = length(p - rocketPos);

        float tailFlick = 0.65 + 0.35 * sin(t * 32.0 + h * 14.0);
        float streak = exp(-dSeg * 195.0) * h * tailFlick * 0.65;
        float head = exp(-dHead * 115.0) * 0.95;
        col += float3(1.00, 0.84, 0.52) * (head + streak);
    } else {
        float bt = (localT - launchDur) / (cycle - launchDur);
        float fade = pow(max(1.0 - bt, 0.0001), isWillow ? 1.35 : 1.75);

        // Quick bright burst flash + soft illuminated smoke cloud lingering behind sparks
        float dC = length(p - center);
        float flash = exp(-bt * 12.0) * exp(-dC * 8.0);
        float smokeN = noise2D((p - center) * 14.0 + float2(burstId, -bt * 1.4));
        float smoke = exp(-dC * 5.2) * smoothstep(0.02, 0.25, bt) * pow(max(1.0 - bt, 0.0001), 1.2) * (0.5 + 0.5 * smokeN);
        col += lerp(float3(1.0, 0.96, 0.88), baseCol, 0.5) * flash * 0.72;
        col += baseCol * smoke * 0.16;

        // Air drag exponential deceleration + natural gravity droop
        float drag = 1.0 - exp(-bt * (isWillow ? 3.4 : 4.6));
        float maxRad = isWillow ? 0.34 : 0.29;
        float grav = (isWillow ? 0.28 : 0.17) * bt * bt;
        float tailLag = isWillow ? 0.66 : 0.80;

        // 34 sparks with organic spherical 3D depth projection (looks truly 3D, not a flat ring!)
        for (int i = 0; i < 34; i++) {
            float fi = (float)i;
            float r1 = hash11(burstId * 1.3 + fi * 2.17);
            float r2 = hash11(burstId * 2.7 + fi * 4.31);
            float ang = (fi / 34.0) * 6.283185 + (r1 - 0.5) * 0.24;

            // 3D sphere projection creates realistic inner & outer depth layers
            float shellLayer = (i < 12) ? (0.42 + 0.24 * r2) : (0.72 + 0.34 * r2);
            float2 dir = float2(cos(ang), sin(ang)) * shellLayer;

            float2 sparkPos = center + dir * (maxRad * drag) - float2(0.0, grav);
            float2 prevPos  = center + dir * (maxRad * drag * tailLag) - float2(0.0, grav * (tailLag * tailLag));

            float2 pa = p - prevPos;
            float2 ba = sparkPos - prevPos;
            float h = saturate(dot(pa, ba) / max(dot(ba, ba), 0.00001));
            float dSeg = length(pa - ba * h);
            float dHead = length(p - sparkPos);

            // Organic late-stage crackling glitter strobe
            float strobe = smoothstep(0.30, 0.85, bt) * pow(max(0.5 + 0.5 * sin(t * 22.0 + fi * 13.7 + burstId * 7.0), 0.0001), 3.0);
            float sparkle = (0.58 + 0.42 * sin(t * 14.0 + fi * 7.3 + burstId * 3.0)) + strobe * 0.85;

            float streak = exp(-dSeg * (isWillow ? 165.0 : 190.0)) * (0.20 + 0.80 * h);
            float headGlow = exp(-dHead * 115.0);

            float3 sCol = (i < 12) ? accentCol : baseCol;
            sCol = lerp(sCol, float3(1.0, 0.97, 0.90), saturate(headGlow * 0.65 + strobe * 0.55));
            col += sCol * (streak * (isWillow ? 0.52 : 0.38) + headGlow * 0.78) * fade * sparkle;
        }
    }
    return col;
}

// Distant harbor city skyline height along horizon
float skylineHeight(float x) {
    float bx = floor(x * 38.0);
    float h1 = hash11(bx * 3.7 + 1.2);
    float h2 = hash11(floor(x * 19.0) * 5.3 + 9.1);
    float bldg = (h1 > 0.32 ? (0.025 + h1 * 0.075) : 0.015) * (0.55 + 0.45 * h2);
    // Cluster tallest towers gently toward left/right flanks so center stays open
    float flank = 0.55 + 0.45 * smoothstep(0.08, 0.42, abs(x - 0.5));
    return bldg * flank;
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
    float luma = dot(color, float3(0.299, 0.587, 0.114));
    float bgMask = saturate(1.0 - luma * 3.3);

    float waterLine = 0.76;
    float3 scene = float3(0.0, 0.0, 0.0);

    if (uv.y < waterLine) {
        float2 p = float2((uv.x - 0.5) * aspect, 0.5 - uv.y);
        float ty = uv.y / waterLine;
        scene = lerp(float3(0.008, 0.012, 0.036), float3(0.030, 0.022, 0.068), pow(max(ty, 0.0001), 1.4));

        // Pinpoint starry midnight sky
        float starFade = 1.0 - smoothstep(0.58, 0.94, ty);
        if (starFade > 0.001) {
            scene += (smoothStarLayer(uvAspect, 20.0, 0.85, t, 19.1) * 0.42
                    + smoothStarLayer(uvAspect + 2.7, 34.0, 0.89, t * 0.85, 73.7) * 0.28) * starFade;
        }

        // 4 staggered realistic firework shells (Golden Willows + dual-ring Chrysanthemums)
        float3 fw = fireworkShell(p, t, 1.0)
                  + fireworkShell(p, t, 2.9)
                  + fireworkShell(p, t, 5.1)
                  + fireworkShell(p, t, 7.6);
        scene += fw * 0.78;

        // Distant city skyline silhouette along the harbor edge with tiny warm window lights
        float sh = skylineHeight(uv.x);
        float cityTop = waterLine - sh;
        float cityMask = smoothstep(cityTop - 0.003, cityTop + 0.003, uv.y);
        if (cityMask > 0.001) {
            float3 cityCol = float3(0.010, 0.012, 0.024);
            // Tiny warm lit city windows
            float2 wGrid = float2(uv.x * 220.0, (waterLine - uv.y) * 140.0);
            float2 wId = floor(wGrid);
            float2 wF = frac(wGrid) - 0.5;
            float wOn = step(0.76, hash21(wId + 4.3)) * step(abs(wF.x), 0.24) * step(abs(wF.y), 0.22);
            float margin = step(0.006, waterLine - uv.y) * step(0.005, uv.y - cityTop);
            cityCol += float3(1.0, 0.80, 0.44) * wOn * margin * 0.45;
            scene = lerp(scene, cityCol, cityMask * 0.95);
        }
    } else {
        // Calm midnight harbor water reflecting the fireworks & skyline in liquid ripples!
        float dy = max(uv.y - waterLine, 0.002);
        float rip = sin(uv.y * 120.0 - t * 3.2 + noise2D(float2(uv.x * 16.0, dy * 35.0)) * 5.0) * (0.004 + dy * 0.025);
        float reflY = waterLine - dy * 1.85;
        float2 pRefl = float2((uv.x + rip - 0.5) * aspect, 0.5 - reflY);

        float3 waterBase = lerp(float3(0.024, 0.020, 0.056), float3(0.008, 0.010, 0.024), saturate(dy * 4.0));
        float3 fwRefl = (fireworkShell(pRefl, t, 1.0)
                       + fireworkShell(pRefl, t, 2.9)
                       + fireworkShell(pRefl, t, 5.1)
                       + fireworkShell(pRefl, t, 7.6)) * 0.48;

        // Subtle warm harbor city reflection shimmer near the shoreline
        float shoreGlow = exp(-dy * 18.0) * (0.65 + 0.35 * sin(uv.x * 60.0 + t * 2.0));
        scene = waterBase + fwRefl * (0.65 + 0.35 * sin(dy * 180.0 - t * 4.0)) + float3(0.28, 0.19, 0.12) * shoreGlow * 0.30;
    }

    // Subtle shoreline mist line
    scene += float3(0.18, 0.14, 0.28) * exp(-abs(uv.y - waterLine) * 85.0) * 0.30;

    float3 boxRim = hsv2rgb(frac(uv.x * 0.45 + t * 0.12), 0.75, 1.0);
    float _boxIn = 0.0;
    color = applyTextBox(color, scene, bgMask, uv, boxRim, _boxIn);

    // Soft bloom
    float2 px = 1.5 / max(Resolution, float2(1.0, 1.0));
    float3 blur = (
        shaderTexture.Sample(samplerState, uv + float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv + float2(0.0, px.y)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(0.0, px.y)).rgb
    ) * 0.25;
    color += blur * 0.20 * TRIPPY_BLOOM_STRENGTH * (1.0 - _boxIn * 0.85);

    color = applyCrtScanlines(color, uv);

    return float4(saturate(color), src.a);
}

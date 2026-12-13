#define TRIPPY_TEXT_MODE 0
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
#define TRIPPY_CRT_STRENGTH 0.45
#define TRIPPY_WAVY_TEXT 0
#define TRIPPY_ANIM_SPEED 1.00
// Midnight Fireworks (Revamped): Smooth pinpoint starry midnight sky (zero squares!)
// with graceful multi-color launching rockets, glowing spark trails, and twilight glow.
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

float3 hsv2rgb(float h, float s, float v) {
    float3 k = frac(float3(h, h + 2.0 / 3.0, h + 1.0 / 3.0));
    float3 p = abs(k * 6.0 - 3.0);
    return v * lerp(float3(1.0, 1.0, 1.0), saturate(p - 1.0), s);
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
    float size = lerp(0.026, 0.056, frac(rnd * 29.3));
    float core = exp(-d * d / (size * size * 0.25));
    float halo = exp(-d / (size * 1.45)) * 0.28;
    float tw = 0.55 + 0.45 * sin(t * (1.8 + frac(rnd * 7.1) * 2.2) + rnd * 62.8);
    float3 starCol = lerp(float3(0.76, 0.85, 1.0), float3(1.0, 0.90, 0.78), frac(rnd * 17.3));
    return starCol * (core + halo) * tw;
}

float3 fireworkBurst(float2 p, float t, float seed) {
    float cycle = 3.8 + hash11(seed * 7.1) * 1.3;
    float localT = fmod(t + seed * 1.93, cycle);
    float burstId = floor((t + seed * 1.93) / cycle) + seed * 13.7;

    float2 rnd = hash12(burstId);
    float2 center = float2((rnd.x - 0.5) * 1.15, 0.02 + rnd.y * 0.34);

    float launchDur = 0.78;
    float3 col = float3(0.0, 0.0, 0.0);
    float hue = frac(hash11(burstId * 3.17) + seed * 0.27);
    float3 baseCol = hsv2rgb(hue, 0.86, 1.0);
    float3 accentCol = hsv2rgb(frac(hue + 0.14), 0.74, 1.0);

    if (localT < launchDur) {
        float lt = localT / launchDur;
        float2 rocketPos = lerp(float2(center.x * 0.9, -0.52), center, 1.0 - (1.0 - lt) * (1.0 - lt));
        float d = length(p - rocketPos);
        float head = exp(-d * 78.0);
        float trail = 0.0;
        if (p.y < rocketPos.y && p.y > rocketPos.y - 0.16) {
            float dx = abs(p.x - rocketPos.x);
            float ty = (rocketPos.y - p.y) / 0.16;
            trail = exp(-dx * 125.0) * (1.0 - ty) * 0.65;
        }
        col += float3(1.0, 0.86, 0.58) * (head + trail);
    } else {
        float bt = (localT - launchDur) / (cycle - launchDur);
        float fade = pow(max(1.0 - bt, 0.0001), 1.65);

        float flash = exp(-bt * 10.5) * exp(-length(p - center) * 6.8);
        col += lerp(float3(1.0, 0.95, 0.84), baseCol, 0.55) * flash * 0.85;

        float gravity = 0.21 * bt * bt;
        float expand = 0.31 * (1.0 - exp(-bt * 3.9));

        for (int i = 0; i < 28; i++) {
            float fi = (float)i;
            float ang = (fi / 28.0) * 6.283185 + hash11(burstId + fi * 1.31) * 0.22;
            float spd = 0.45 + 0.55 * hash11(burstId * 2.1 + fi * 3.7);
            float2 dir = float2(cos(ang), sin(ang));
            float2 sparkPos = center + dir * expand * spd - float2(0.0, gravity);
            float2 prevPos  = center + dir * expand * spd * 0.84 - float2(0.0, gravity * 0.78);

            float2 pa = p - prevPos;
            float2 ba = sparkPos - prevPos;
            float h = saturate(dot(pa, ba) / max(dot(ba, ba), 0.00001));
            float dSeg = length(pa - ba * h);
            float dHead = length(p - sparkPos);

            float sparkle = 0.60 + 0.40 * sin(t * 18.0 + fi * 9.3 + burstId * 5.0);
            float streak = exp(-dSeg * 145.0) * (0.35 + 0.65 * h);
            float dotGlow = exp(-dHead * 95.0);

            float3 sCol = lerp(baseCol, accentCol, frac(fi * 0.37));
            sCol = lerp(sCol, float3(1.0, 0.97, 0.88), dotGlow * 0.55);
            col += sCol * (streak * 0.42 + dotGlow * 0.80) * fade * sparkle;
        }
    }

    return col;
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
    float2 p = float2((uv.x - 0.5) * aspect, 0.5 - uv.y);

    float4 src = sampleTerminalCrt(uv);
    float3 color = src.rgb;
    float luma = dot(color, float3(0.299, 0.587, 0.114));
    float bgMask = saturate(1.0 - luma * 3.3);

    // Midnight sky with soft horizon glow
    float3 scene = lerp(float3(0.010, 0.014, 0.042), float3(0.036, 0.022, 0.072), uv.y);

    // Smooth pinpoint twinkling stars (zero squares!)
    float starFade = 1.0 - smoothstep(0.55, 0.85, uv.y);
    if (starFade > 0.001) {
        scene += (smoothStarLayer(uvAspect, 18.0, 0.84, t, 19.1) * 0.45
                + smoothStarLayer(uvAspect + 2.7, 32.0, 0.88, t * 0.85, 73.7) * 0.32) * starFade;
    }

    // 4 staggered graceful fireworks bursts
    scene += fireworkBurst(p, t, 1.0) * 0.78;
    scene += fireworkBurst(p, t, 2.7) * 0.78;
    scene += fireworkBurst(p, t, 4.9) * 0.78;
    scene += fireworkBurst(p, t, 7.3) * 0.74;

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

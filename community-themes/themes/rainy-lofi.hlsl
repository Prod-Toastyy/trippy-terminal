#define TRIPPY_TEXT_MODE 0
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
#define TRIPPY_CRT_STRENGTH 0.45
#define TRIPPY_WAVY_TEXT 0
#define TRIPPY_ANIM_SPEED 1.00
#define TRIPPY_HUE_SHIFT 0.00
#define TRIPPY_SAT_SCALE 1.00
// Rainy Lofi Window: Late-night window glass with sliding raindrops, beaded micro-droplets,
// and warm blurred neon city bokeh lights glowing outside in the rain.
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

// Soft circular city bokeh light layer
float3 cityBokeh(float2 uvAspect, float scale, float t, float seed) {
    float2 st = uvAspect * scale;
    float2 id = floor(st);
    float2 gv = frac(st) - 0.5;
    float rnd = hash21(id + seed);
    if (rnd < 0.72) return float3(0.0, 0.0, 0.0);

    float r = lerp(0.14, 0.28, frac(rnd * 13.7));
    float maxOff = max(0.04, 0.46 - r);
    float2 off = (float2(hash21(id + seed + 3.1), hash21(id + seed + 9.7)) - 0.5) * 2.0 * maxOff;
    float d = length(gv - off);
    float disc = (1.0 - smoothstep(r * 0.65, r, d)) * 0.75 + exp(-d * d / max(r * r * 0.5, 0.001)) * 0.35;
    float flick = 0.72 + 0.28 * sin(t * (1.2 + frac(rnd * 5.1) * 1.8) + rnd * 40.0);

    float pick = frac(rnd * 7.3);
    float3 col = float3(1.00, 0.42, 0.68); // warm neon pink
    if (pick < 0.33) col = float3(0.28, 0.76, 1.00); // rain cyan
    else if (pick < 0.66) col = float3(1.00, 0.74, 0.38); // warm amber streetlamp
    return col * disc * flick;
}

// Sliding window raindrop + trailing micro-beads (returns float2(refractHighlight, trailGlow))
float2 rainDropLayer(float2 uvAspect, float2 grid, float t, float seed) {
    float2 st = uvAspect * grid;
    float colRnd = hash21(float2(floor(st.x), seed));
    st.y -= t * (0.28 + colRnd * 0.24) + colRnd * 12.0;

    float2 id = floor(st);
    float2 gv = frac(st) - 0.5;
    float rnd = hash21(id + seed * 17.3);
    if (rnd < 0.55) return float2(0.0, 0.0);

    float wiggle = sin(st.y * 2.8 + rnd * 20.0) * 0.14 * (0.5 - abs(gv.y));
    float dropX = (hash21(id + 4.1) - 0.5) * 0.44 + wiggle;
    float dropY = -sin(t * 1.4 + rnd * 6.28) * 0.22;

    // Main sliding droplet
    float2 dp = gv - float2(dropX, dropY);
    dp.y *= 0.62; // teardrop stretch
    float dMain = length(dp);
    float mainMask = 1.0 - smoothstep(0.04, 0.095, dMain);
    float spec = exp(-length(dp - float2(-0.02, -0.025)) * 42.0) * mainMask;

    // Tiny beaded trail left behind above the sliding drop
    float trailMask = 0.0;
    if (gv.y < dropY) {
        float2 tp = float2(gv.x - dropX, frac(gv.y * 5.0) - 0.5);
        tp.y *= 0.22;
        float td = length(tp);
        float fade = smoothstep(-0.5, dropY, gv.y);
        trailMask = (1.0 - smoothstep(0.02, 0.055, td)) * fade * 0.45;
    }

    return float2(mainMask * 0.55 + spec * 0.95, trailMask);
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
        float2 dirs[5] = { float2(-1.0, 0.0), float2(1.0, 0.0), float2(0.0, -1.0), float2(0.0, 1.0), float2(-1.0, -1.0) };
        [unroll]
        for (int i = 0; i < 5; i++) {
            float3 s = shaderTexture.SampleLevel(samplerState, uv + dirs[i] * 1.25 * px, 0).rgb;
            shadow = max(shadow, smoothstep(bgL + 0.12, bgL + 0.28, dot(s, float3(0.299, 0.587, 0.114))));
        }
        shadow *= isOwnBg;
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

    // Moody lofi midnight rain sky outside glass
    float3 scene = lerp(float3(0.016, 0.020, 0.048), float3(0.042, 0.028, 0.068), uv.y);

    // Out-of-focus neon city bokeh lights glowing softly behind wet glass
    float cityMask = smoothstep(0.18, 0.72, uv.y);
    scene += cityBokeh(uvAspect, 4.2, t, 3.1) * cityMask * 0.24;
    scene += cityBokeh(uvAspect + 1.7, 6.8, t * 0.8, 17.4) * cityMask * 0.16;

    // 2 layers of sliding raindrops & beaded trails on the window glass
    float2 d1 = rainDropLayer(uvAspect, float2(7.5, 2.2), t, 1.0);
    float2 d2 = rainDropLayer(uvAspect + 3.1, float2(13.0, 3.6), t * 1.25, 7.0);
    float3 dropTint = lerp(float3(0.55, 0.78, 1.00), float3(0.95, 0.68, 0.88), uv.x);
    scene += dropTint * (d1.x * 0.44 + d1.y * 0.24 + d2.x * 0.30 + d2.y * 0.16);

    // Subtle rain streaks falling outside
    float2 ruv = float2(uvAspect.x * 26.0 + uvAspect.y * 3.0, uvAspect.y * 3.5 - t * 2.4);
    float2 rid = floor(ruv);
    float2 rgv = frac(ruv) - 0.5;
    float rRnd = hash21(rid + 88.1);
    float streak = (rRnd > 0.78) ? exp(-abs(rgv.x) * 34.0) * (1.0 - abs(rgv.y) * 1.8) * 0.14 : 0.0;
    scene += float3(0.52, 0.70, 0.94) * max(streak, 0.0);

    // Subtle window frame vignette
    float2 v = uv * (1.0 - uv);
    scene *= lerp(0.45, 1.0, pow(max(v.x * v.y * 16.0, 0.0001), 0.18));

    float _boxIn = 0.0;
    color = applyTextBox(color, scene, bgMask, uv, float3(0.40, 0.85, 0.95), _boxIn);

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

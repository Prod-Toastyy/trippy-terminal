#define TRIPPY_TEXT_MODE 0
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
#define TRIPPY_CRT_STRENGTH 0.45
#define TRIPPY_WAVY_TEXT 0
#define TRIPPY_ANIM_SPEED 1.00
#define TRIPPY_HUE_SHIFT 0.00
#define TRIPPY_SAT_SCALE 1.00
// Rainy Window (Rebuilt): Late-night rain-streaked glass looking out over soft blurred
// neon city bokeh lights, sticky-gravity sliding raindrops with glistening micro-bead trails,
// static window condensation, and misty diagonal rainfall outside.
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

// Realistic sticky-gravity raindrop sliding DOWN glass with curved wet micro-droplet trail
// Returns float3(dropMask, specHighlight, trailMask)
float3 glassRainLayer(float2 uvAspect, float2 grid, float t, float seed) {
    float2 st = uvAspect * grid;
    float colId = floor(st.x);
    float colRnd = hash11(colId * 17.3 + seed * 41.7);

    // Steady downward slide with organic sticky stop-and-go pauses (never moves upward!)
    float rate = (0.16 + colRnd * 0.14);
    float rawY = t * rate + colRnd * 19.0;
    float stickyY = rawY + sin(rawY * 6.283185) * 0.11;
    st.y -= stickyY;

    float2 id = floor(st);
    float2 gv = frac(st) - 0.5; // -0.5..+0.5 inside tall vertical cell
    float rnd = hash21(id + float2(seed * 13.1, seed * 7.7));
    if (rnd < 0.45) return float3(0.0, 0.0, 0.0);

    // Organic meandering horizontal wiggle path as the drop crawls down the glass
    float wiggleX = sin((uvAspect.y * grid.y) * 1.45 + rnd * 25.0) * 0.18
                  + sin((uvAspect.y * grid.y) * 3.1 + rnd * 11.0) * 0.07;
    float dropX = (hash21(id + 3.7) - 0.5) * 0.36 + wiggleX;

    // Position the main teardrop near the lower portion of its cell
    float dropY = 0.22 + (hash21(id + 9.3) - 0.5) * 0.26;
    float2 dp = gv - float2(dropX, dropY);
    // Aspect-correct teardrop (taller than wide due to gravity)
    float2 dpShape = float2(dp.x, dp.y * 0.68);
    float dropRad = lerp(0.065, 0.105, frac(rnd * 13.7));
    float dMain = length(dpShape);
    float mainMask = 1.0 - smoothstep(dropRad * 0.65, dropRad, dMain);

    // Crisp glass-bead crescent rim reflection on lower edge of droplet
    float spec = exp(-length(dpShape - float2(-dropRad * 0.26, dropRad * 0.28)) / max(dropRad * 0.22, 0.005)) * mainMask;
    float rim  = exp(-abs(dMain - dropRad * 0.78) / max(dropRad * 0.16, 0.004)) * mainMask * 0.65;

    // Curved trail of tiny glistening micro-beads clinging to glass ABOVE the falling drop
    float trailMask = 0.0;
    if (gv.y < dropY) {
        float distAbove = dropY - gv.y;
        float trailFade = saturate(1.0 - distAbove * 1.55);
        float beadGridY = frac(gv.y * 7.5 + rnd * 4.0) - 0.5;
        float beadRnd = hash21(float2(id.x + floor(gv.y * 7.5), id.y + seed));
        float beadX = dropX + (beadRnd - 0.5) * 0.04;
        float2 bp = float2(gv.x - beadX, beadGridY * 0.18);
        float bd = length(bp);
        float bSize = lerp(0.014, 0.032, beadRnd) * (0.45 + 0.55 * trailFade);
        trailMask = (1.0 - smoothstep(bSize * 0.5, bSize, bd)) * trailFade * step(0.32, beadRnd);
    }

    return float3(mainMask, saturate(spec + rim), trailMask);
}

// Fine static condensation micro-beads resting across the damp glass
float condensationLayer(float2 uvAspect, float scale, float seed) {
    float2 st = uvAspect * scale;
    float2 id = floor(st);
    float2 gv = frac(st) - 0.5;
    float rnd = hash21(id + seed);
    if (rnd < 0.72) return 0.0;
    float2 off = (float2(hash21(id + 4.1), hash21(id + 12.7)) - 0.5) * 0.56;
    float d = length(gv - off);
    float r = lerp(0.04, 0.095, frac(rnd * 19.3));
    float bead = 1.0 - smoothstep(r * 0.45, r, d);
    float glint = exp(-length((gv - off) - float2(-r * 0.3, r * 0.3)) / max(r * 0.35, 0.005));
    return bead * (0.30 + 0.70 * glint);
}

// Soft distant blurred neon city lights & streetlamps outside the rainy window
float3 distantCityBokeh(float2 uvAspect, float scale, float t, float seed) {
    float2 st = uvAspect * scale;
    float2 id = floor(st);
    float2 gv = frac(st) - 0.5;
    float rnd = hash21(id + seed);
    if (rnd < 0.68) return float3(0.0, 0.0, 0.0);

    float r = lerp(0.16, 0.30, frac(rnd * 11.7));
    float maxOff = max(0.04, 0.46 - r);
    float2 off = (float2(hash21(id + seed + 2.1), hash21(id + seed + 8.3)) - 0.5) * 2.0 * maxOff;
    float d = length(gv - off);
    // Creamy Gaussian lens blur bokeh (never hard-edged discs)
    float bokeh = exp(-d * d / max(r * r * 0.42, 0.001));
    float breathe = 0.78 + 0.22 * sin(t * (0.9 + frac(rnd * 5.7) * 1.4) + rnd * 50.0);

    float pick = frac(rnd * 9.3);
    float3 col = float3(1.00, 0.66, 0.28); // warm amber streetlamp
    if (pick < 0.30) col = float3(0.24, 0.76, 1.00); // cool rain cyan neon
    else if (pick < 0.56) col = float3(0.98, 0.34, 0.58); // warm city magenta/taillight
    else if (pick < 0.76) col = float3(0.68, 0.46, 1.00); // soft lofi lavender
    return col * bokeh * breathe;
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

    // 1. Deep cozy midnight sky & distant blurred neon city glow outside the wet glass
    float3 scene = lerp(float3(0.012, 0.016, 0.038), float3(0.036, 0.024, 0.056), smoothstep(0.0, 0.85, uv.y));
    float mist = noise2D(uvAspect * 2.2 + float2(t * 0.04, 0.0));
    scene += float3(0.04, 0.05, 0.09) * mist * 0.35;

    float cityZone = smoothstep(0.22, 0.78, uv.y);
    float3 bokeh = distantCityBokeh(uvAspect, 3.6, t, 3.1) * 0.22
                 + distantCityBokeh(uvAspect + 1.8, 6.2, t * 0.85, 17.4) * 0.15;
    scene += bokeh * cityZone;

    // Subtle rain-soaked street reflection shimmer near very bottom edge
    scene += float3(0.10, 0.06, 0.14) * smoothstep(0.80, 1.0, uv.y) * (0.6 + 0.4 * sin(uv.x * 14.0 + t * 0.8));

    // 2. Soft diagonal falling rain outside the glass
    float2 ruv1 = float2(uvAspect.x * 32.0 + uvAspect.y * 4.5, uvAspect.y * 3.2 - t * 2.2);
    float2 rid1 = floor(ruv1);
    float2 rgv1 = frac(ruv1) - 0.5;
    float rRnd1 = hash21(rid1 + 88.1);
    float streak1 = (rRnd1 > 0.76) ? exp(-abs(rgv1.x) * 42.0) * saturate(1.0 - abs(rgv1.y) * 2.1) : 0.0;
    scene += float3(0.46, 0.64, 0.88) * streak1 * 0.16;

    // 3. Static damp condensation micro-beads resting across the glass
    float cond = condensationLayer(uvAspect, 28.0, 5.2) * 0.20 + condensationLayer(uvAspect + 1.4, 46.0, 19.8) * 0.12;
    float3 glassRefl = lerp(float3(0.48, 0.68, 0.92), float3(0.92, 0.66, 0.84), uv.y) + bokeh * 0.65;
    scene += glassRefl * cond;

    // 4. Two layered scales of sticky-gravity sliding raindrops + beaded trails on the window
    float3 gNear = glassRainLayer(uvAspect, float2(7.0, 1.6), t, 1.0);
    float3 gMid  = glassRainLayer(uvAspect + 2.7, float2(12.5, 2.6), t * 0.82, 7.3);

    // Droplets subtly brighten & refract the city bokeh behind them + show crisp glass specular rim
    float dropBody = saturate(gNear.x * 0.55 + gMid.x * 0.35);
    float dropSpec = saturate(gNear.y * 0.62 + gMid.y * 0.38);
    float dropTrail = saturate(gNear.z * 0.32 + gMid.z * 0.22);

    scene += (bokeh * 0.85 + float3(0.14, 0.20, 0.32)) * dropBody * 0.45;
    scene += lerp(float3(0.76, 0.88, 1.00), float3(1.00, 0.84, 0.92), uv.y) * (dropSpec * 0.52 + dropTrail * 0.42);

    // Subtle dark window-pane vignette around edges
    float2 v = uv * (1.0 - uv);
    scene *= lerp(0.42, 1.0, pow(max(v.x * v.y * 16.0, 0.0001), 0.20));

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

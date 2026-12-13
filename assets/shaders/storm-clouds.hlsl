#define TRIPPY_TEXT_MODE 0
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
#define TRIPPY_CRT_STRENGTH 0.45
#define TRIPPY_WAVY_TEXT 0
#define TRIPPY_ANIM_SPEED 1.00
#define TRIPPY_HUE_SHIFT 0.00
#define TRIPPY_SAT_SCALE 1.00
// Midnight Storm (Rebuilt): Volumetric dark rolling thunderclouds, silent distant sheet-lightning
// illuminating cloud billows from within, jagged multi-branch forked lightning strikes with
// double-flicker restrike, diagonal storm rain, and dark silhouetted ridge along the horizon.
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

float fbm(float2 p) {
    float v = 0.0;
    float a = 0.5;
    for (int i = 0; i < 4; i++) {
        v += a * noise2D(p);
        p = p * 2.04 + float2(3.1, 7.3);
        a *= 0.5;
    }
    return v;
}

float sdSegment(float2 p, float2 a, float2 b) {
    float2 pa = p - a;
    float2 ba = b - a;
    float h = saturate(dot(pa, ba) / max(dot(ba, ba), 0.00001));
    return length(pa - ba * h);
}

// Piecewise jagged lightning bolt + 3 angled fork branches (returns float2(core, glow))
float2 forkedBolt(float2 uv, float startX, float seed) {
    float2 pts[7];
    pts[0] = float2(startX, 0.08);
    float cx = startX;
    [unroll]
    for (int i = 1; i < 7; i++) {
        float fi = (float)i;
        float kink = (hash11(seed * 13.7 + fi * 5.3) - 0.5) * 0.11;
        cx = clamp(cx + kink, 0.08, 0.92);
        pts[i] = float2(cx, 0.08 + fi * 0.132);
    }

    // Fine high-frequency micro-crackle warp on sampling coordinate
    float micro = (noise2D(float2(uv.y * 55.0 + seed * 9.0, seed * 3.1)) - 0.5) * 0.014;
    float2 q = uv + float2(micro, 0.0);

    float minMain = 10.0;
    [unroll]
    for (int j = 0; j < 6; j++) {
        minMain = min(minMain, sdSegment(q, pts[j], pts[j + 1]));
    }

    // 3 angled secondary fork branches splitting off trunk nodes 1, 2, 4
    float minFork = 10.0;
    float dir1 = (hash11(seed + 1.1) > 0.5) ? 1.0 : -1.0;
    float2 f1a = pts[1] + float2(dir1 * 0.065, 0.10);
    float2 f1b = f1a    + float2(dir1 * 0.055, 0.11);
    minFork = min(minFork, min(sdSegment(q, pts[1], f1a), sdSegment(q, f1a, f1b)));

    float dir2 = -dir1;
    float2 f2a = pts[2] + float2(dir2 * 0.075, 0.11);
    float2 f2b = f2a    + float2(dir2 * 0.045, 0.12);
    minFork = min(minFork, min(sdSegment(q, pts[2], f2a), sdSegment(q, f2a, f2b)));

    float dir3 = (hash11(seed + 7.9) > 0.5) ? 1.0 : -1.0;
    float2 f3a = pts[4] + float2(dir3 * 0.055, 0.09);
    minFork = min(minFork, sdSegment(q, pts[4], f3a));

    float mainCore = exp(-minMain * 280.0);
    float mainGlow = exp(-minMain * 26.0) * 0.55;
    float forkCore = exp(-minFork * 360.0) * 0.65;
    float forkGlow = exp(-minFork * 42.0) * 0.28;

    return float2(saturate(mainCore + forkCore), saturate(mainGlow + forkGlow));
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

    // 1. Deep volumetric rolling thundercloud deck (2 parallax layers with lit edges)
    float cBack  = fbm(float2(uvAspect.x * 1.45 + t * 0.025, uvAspect.y * 2.1));
    float cFront = fbm(float2(uvAspect.x * 2.65 + t * 0.055, uvAspect.y * 3.1 + 3.7));
    float cShift = fbm(float2(uvAspect.x * 2.65 + t * 0.055, uvAspect.y * 3.1 + 3.55));
    float cloudDensity = smoothstep(0.22, 0.84, cBack * 0.58 + cFront * 0.42);
    float cloudRim = saturate((cShift - cFront) * 3.5);

    float3 skyBase = lerp(float3(0.012, 0.016, 0.036), float3(0.028, 0.034, 0.062), uv.y);
    float3 cloudDark = float3(0.016, 0.020, 0.038);
    float3 cloudLit  = float3(0.068, 0.088, 0.145);
    float cloudHeight = 1.0 - smoothstep(0.42, 0.92, uv.y);
    float3 scene = lerp(skyBase, lerp(cloudDark, cloudLit, cloudRim * 0.6 + cBack * 0.4), cloudDensity * cloudHeight);

    // 2. Distant silent sheet-lightning illuminating random cloud banks from inside!
    float sheetCycle = 3.4;
    float sheetId = floor((t + 1.7) / sheetCycle);
    float sheetT = fmod(t + 1.7, sheetCycle);
    float sheetEnv = exp(-sheetT * 6.5) * 0.65 * step(0.35, hash11(sheetId * 5.9));
    if (sheetEnv > 0.01) {
        float2 sheetPos = float2(0.15 + hash11(sheetId * 3.1) * 0.70, 0.14 + hash11(sheetId * 8.7) * 0.24);
        float sGlow = exp(-length((uv - sheetPos) * float2(1.1, 2.2)) * 3.2) * (0.35 + 0.65 * cloudDensity);
        scene += float3(0.36, 0.48, 0.88) * sGlow * sheetEnv * 0.72;
    }

    // 3. Real multi-branch forked lightning strike (with natural double-flicker restrike!)
    float strikeCycle = 6.2;
    float strikeId = floor(t / strikeCycle);
    float lt = fmod(t, strikeCycle);
    float boltEnv = exp(-lt * 10.5) * 0.95 + exp(-abs(lt - 0.14) * 36.0) * 0.75;
    float boltX = 0.20 + hash11(strikeId * 7.3 + 2.1) * 0.60;

    if (boltEnv > 0.01) {
        float2 bolt = forkedBolt(uv, boltX, strikeId);
        // Illuminated storm cloud ceiling around strike origin
        float originGlow = exp(-length((uv - float2(boltX, 0.12)) * float2(1.2, 2.5)) * 2.6) * (0.4 + 0.6 * cloudDensity);
        scene += float3(0.40, 0.60, 0.98) * (originGlow * 0.65 + bolt.y * 0.75) * boltEnv;
        scene += float3(0.94, 0.97, 1.00) * bolt.x * boltEnv * 1.45;
    }

    // 4. Fine slanted storm rainfall (catches lightning flashes!)
    float2 ruv = float2(uvAspect.x * 38.0 + uvAspect.y * 7.5, uvAspect.y * 3.8 - t * 3.4);
    float2 rid = floor(ruv);
    float2 rgv = frac(ruv) - 0.5;
    float rRnd = hash21(rid + 29.3);
    float rain = (rRnd > 0.74) ? exp(-abs(rgv.x) * 44.0) * saturate(1.0 - abs(rgv.y) * 2.0) : 0.0;
    scene += float3(0.54, 0.70, 0.96) * rain * (0.10 + boltEnv * 0.30 + sheetEnv * 0.14);

    // 5. Distant dark mountain ridge silhouette along bottom horizon catching storm rimlight
    float mtnH = 0.075 + 0.042 * sin(uv.x * 6.5 + 1.1) + 0.025 * sin(uv.x * 15.0) + 0.012 * cos(uv.x * 31.0);
    float mtnY = 1.0 - mtnH;
    float mtnMask = smoothstep(mtnY - 0.004, mtnY + 0.004, uv.y);
    float mtnRim  = exp(-abs(uv.y - mtnY) * 140.0) * (0.18 + boltEnv * 0.75 + sheetEnv * 0.30);
    scene = lerp(scene, float3(0.008, 0.010, 0.020), mtnMask * 0.96);
    scene += float3(0.55, 0.74, 1.00) * mtnRim * 0.45;

    float _boxIn = 0.0;
    color = applyTextBox(color, scene, bgMask, uv, float3(0.54, 0.72, 1.00), _boxIn);

    float2 px = 1.5 / max(Resolution, float2(1.0, 1.0));
    float3 blur = (
        shaderTexture.Sample(samplerState, uv + float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv + float2(0.0, px.y)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(0.0, px.y)).rgb
    ) * 0.25;
    color += blur * float3(0.84, 0.92, 1.0) * 0.20 * TRIPPY_BLOOM_STRENGTH * (1.0 - _boxIn * 0.85);
    color = applyCrtScanlines(color, uv);
    return float4(saturate(color), src.a);
}

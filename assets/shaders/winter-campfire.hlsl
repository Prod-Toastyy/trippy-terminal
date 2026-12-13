#define TRIPPY_TEXT_MODE 0
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
#define TRIPPY_CRT_STRENGTH 0.45
#define TRIPPY_WAVY_TEXT 0
#define TRIPPY_ANIM_SPEED 1.00
#define TRIPPY_HUE_SHIFT 0.00
#define TRIPPY_SAT_SCALE 1.00
// Cozy Fireplace: The terminal IS the window into a warm stone-brick fireplace ???
// dark firelit masonry backwall, glowing bed of pulsing coals, charred logs on an iron grate,
// organic volumetric flames rising along the hearth, and drifting circular embers.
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
        p = p * 2.05 + float2(1.7, 9.2);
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

// Organic volumetric fireplace tongue (domain-warped rising fire plume)
float firePlume(float2 p, float cx, float baseW, float height, float t, float seed) {
    float dy = p.y; // 0 at hearth bed, positive upward
    if (dy < -0.05 || dy > height * 1.35) return 0.0;
    float hNorm = saturate(dy / max(height, 0.01));

    // Domain warp: upward rising turbulent curls
    float2 q = float2(
        fbm(float2(p.x * 5.0 + seed, dy * 4.2 - t * 2.1)),
        fbm(float2(p.x * 5.0 + seed + 4.3, dy * 4.8 - t * 2.7))
    );
    float sway = (q.x - 0.5) * (0.04 + 0.24 * pow(max(hNorm, 0.0001), 0.85))
               + sin(dy * 9.0 - t * 3.4 + seed) * 0.022 * hNorm;

    float dx = (p.x - cx) + sway;
    // Taper naturally toward flame tips with organic licks
    float w = baseW * pow(max(1.0 - hNorm * 0.92, 0.0001), 0.78) * (0.78 + 0.44 * q.y);
    float core = 1.0 - abs(dx) / max(w, 0.001);

    // Rising fine flame turbulence splits the tip into natural curling tongues
    float detail = fbm(float2(dx * 11.0 + seed * 2.1, dy * 9.5 - t * 4.1 + q.y * 1.6));
    float field = core + (detail - 0.47) * (0.55 + 0.65 * hNorm) - hNorm * 0.48;

    float baseFade = smoothstep(-0.04, 0.035, dy);
    float topFade  = 1.0 - smoothstep(height * 0.72, height * 1.18, dy);
    return saturate(field * 1.45) * baseFade * topFade;
}

// Smooth circular rising fireplace embers drifting up through warm air
float hearthEmbers(float2 uvAspect, float scale, float speed, float t, float seed) {
    float2 st = uvAspect * scale;
    st.y += t * speed;
    st.x += sin(st.y * 0.65 + t * 1.4 + seed) * 0.35;

    float2 id = floor(st);
    float2 gv = frac(st) - 0.5;
    float rnd = hash21(id + seed);
    if (rnd < 0.78) return 0.0;

    float2 off = (float2(hash21(id + seed + 7.1), hash21(id + seed + 29.4)) - 0.5) * 0.46;
    float d = length(gv - off);
    float ember = exp(-d * d * 280.0) + exp(-d * 19.0) * 0.25;
    float flicker = 0.52 + 0.48 * sin(t * 5.8 + rnd * 40.0);
    return ember * flicker;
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
    float bgMask = saturate(1.0 - luma * 3.2);

    // Hearth coordinates: x centered in aspect units, y = 0 at hearth bed, positive going up
    float2 hp = float2((uv.x - 0.5) * aspect, (0.90 - uv.y));

    // Organic flickering hearth light
    float flick = 0.88 + 0.07 * sin(t * 4.7) + 0.05 * cos(t * 7.3 + sin(t * 2.9));
    float flickShift = sin(t * 2.3) * 0.06;

    // 1. Dark soot-seasoned brick firebox backwall (subtle, cozy, super dark behind code!)
    float2 brickUv = float2(uv.x * 11.5 * (aspect / 1.77), uv.y * 14.5);
    float brickRow = floor(brickUv.y);
    brickUv.x += fmod(brickRow, 2.0) * 0.5;
    float2 bCell = floor(brickUv);
    float2 bF = frac(brickUv);
    float mortar = smoothstep(0.055, 0.095, min(bF.x, 1.0 - bF.x))
                 * smoothstep(0.085, 0.145, min(bF.y, 1.0 - bF.y));
    float bRnd = hash21(bCell + 17.3);
    float brickTex = noise2D(uvAspect * 28.0) * 0.35 + bRnd * 0.65;

    // Warm firelight pooling softly across the dark masonry backwall
    float2 lightOrigin = float2(flickShift, 0.14);
    float lightDist = length((hp - lightOrigin) * float2(0.72, 1.05));
    float wallLight = exp(-lightDist * 2.45) * flick;
    float upperGlow = exp(-lightDist * 1.15) * flick * 0.32;

    // Soot darkening near the top of the firebox chimney
    float soot = smoothstep(0.05, 0.62, uv.y);
    float3 mortarCol = float3(0.014, 0.011, 0.010);
    float3 brickCol  = lerp(float3(0.032, 0.020, 0.016), float3(0.058, 0.032, 0.022), brickTex);
    float3 wallBase  = lerp(mortarCol, brickCol, mortar) * (0.45 + 0.55 * soot);
    // Firelight bounce off the brick texture (warmer on mortar edges & lower bricks)
    float3 scene = wallBase
                 + (float3(0.36, 0.12, 0.025) * (0.45 + 0.55 * mortar * (0.7 + 0.3 * brickTex))) * wallLight
                 + float3(0.22, 0.075, 0.018) * upperGlow;

    // 2. Hearth floor & glowing pulsing ember coal bed along the bottom of the fireplace
    float hearthFloor = smoothstep(0.84, 0.93, uv.y);
    float coalWidth = exp(-hp.x * hp.x * 2.6);
    float coalNoise = fbm(float2(hp.x * 16.0, uv.y * 24.0 - t * 0.35));
    float coalHeat = coalWidth * smoothstep(0.82, 0.96, uv.y) * (0.55 + 0.65 * coalNoise) * flick;
    float3 floorCol = float3(0.022, 0.016, 0.014) + float3(0.28, 0.09, 0.018) * coalWidth * flick;
    scene = lerp(scene, floorCol, hearthFloor * 0.92);
    float3 coalCol = lerp(float3(0.62, 0.09, 0.01), float3(1.00, 0.44, 0.06), smoothstep(0.35, 0.85, coalNoise));
    coalCol = lerp(coalCol, float3(1.00, 0.84, 0.36), smoothstep(0.75, 0.96, coalNoise));
    scene += coalCol * coalHeat * 0.95;

    // 3. Stacked charred firewood logs resting across the hearth (3 natural overlapping logs)
    float dL1 = sdSegment(hp, float2(-0.44, -0.02), float2(0.06, 0.045)) - 0.034;
    float dL2 = sdSegment(hp, float2(0.42, -0.025), float2(-0.08, 0.052)) - 0.032;
    float dL3 = sdSegment(hp, float2(-0.24, -0.055), float2(0.26, -0.045)) - 0.036;
    float dLogs = min(min(dL1, dL2), dL3);
    float logMask = 1.0 - smoothstep(-0.004, 0.008, dLogs);
    if (logMask > 0.001) {
        float bark = fbm(float2(hp.x * 26.0, hp.y * 42.0));
        float3 charredWood = lerp(float3(0.045, 0.024, 0.016), float3(0.11, 0.052, 0.026), bark);
        // Glowing orange ember cracks along the burning underside of the logs
        float burnCrack = smoothstep(0.56, 0.82, bark) * exp(-abs(hp.x) * 2.6) * smoothstep(0.07, -0.04, hp.y);
        float3 logFinal = charredWood + float3(0.95, 0.30, 0.03) * burnCrack * flick * 0.95
                        + float3(0.45, 0.14, 0.02) * exp(-abs(hp.x) * 2.2) * (1.0 - smoothstep(-0.02, 0.04, dLogs)) * 0.45;
        scene = lerp(scene, logFinal, logMask * 0.96);
    }

    // 4. Volumetric multi-plume fireplace flames rising naturally from behind & between the logs
    float fMain  = firePlume(hp,  0.00, 0.25, 0.42, t * 0.95, 1.7);
    float fLeft  = firePlume(hp, -0.21, 0.18, 0.31, t * 1.05, 8.3);
    float fRight = firePlume(hp,  0.22, 0.19, 0.33, t * 0.90, 14.9);
    float fBackL = firePlume(hp, -0.10, 0.16, 0.36, t * 1.12, 23.1) * 0.78;
    float fBackR = firePlume(hp,  0.11, 0.16, 0.35, t * 1.02, 31.4) * 0.78;

    float fireField = saturate(max(max(fMain, max(fLeft, fRight)), max(fBackL, fBackR)) + (fMain * 0.25 + (fLeft + fRight) * 0.15));

    // Physically inspired blackbody fire color ramp: crimson -> amber -> gold -> warm cream core
    float3 fireCol = float3(0.0, 0.0, 0.0);
    fireCol = lerp(fireCol, float3(0.76, 0.11, 0.012), smoothstep(0.05, 0.32, fireField));
    fireCol = lerp(fireCol, float3(0.98, 0.42, 0.045), smoothstep(0.28, 0.62, fireField));
    fireCol = lerp(fireCol, float3(1.00, 0.78, 0.22),  smoothstep(0.58, 0.85, fireField));
    fireCol = lerp(fireCol, float3(1.00, 0.96, 0.76),  smoothstep(0.84, 1.00, fireField));

    // Soft additive firelight halo right around the flames
    float flameGlow = exp(-length((hp - float2(0.0, 0.12)) * float2(1.15, 1.7)) * 2.8) * flick;
    scene += float3(0.72, 0.22, 0.03) * flameGlow * 0.36;
    scene += fireCol * smoothstep(0.04, 0.45, fireField) * 0.86 * flick;

    // 5. Subtle wrought-iron fireplace grate bars in the lower foreground
    float barY = smoothstep(0.865, 0.875, uv.y) * (1.0 - smoothstep(0.892, 0.902, uv.y));
    float barX = smoothstep(0.24, 0.26, uv.x) * (1.0 - smoothstep(0.74, 0.76, uv.x));
    float grate = barY * barX;
    float vertBar = (1.0 - smoothstep(0.004, 0.008, abs(frac(uv.x * 10.0) - 0.5)))
                  * smoothstep(0.85, 0.86, uv.y) * (1.0 - smoothstep(0.95, 0.96, uv.y)) * barX;
    float ironMask = saturate(max(grate, vertBar));
    float3 ironCol = float3(0.025, 0.020, 0.020) + float3(0.24, 0.08, 0.015) * flameGlow;
    scene = lerp(scene, ironCol, ironMask * 0.82);

    // 6. Gentle glowing round embers floating upward into the dark chimney space
    float emberZone = smoothstep(0.05, 0.85, uv.y) * (1.0 - smoothstep(0.28, 0.72, abs(hp.x)));
    float embers = hearthEmbers(uvAspect, 11.0, 0.13, t, 5.1) * 0.85
                 + hearthEmbers(uvAspect + 2.7, 18.0, 0.18, t + 3.4, 21.8) * 0.65;
    scene += float3(1.00, 0.56, 0.14) * saturate(embers) * emberZone * 0.85;

    // 7. Cozy fireplace glass-window inner shadow vignette framing the edges
    float2 edge = uv * (1.0 - uv);
    float frameVig = pow(max(edge.x * edge.y * 16.0, 0.0001), 0.24);
    scene *= lerp(0.32, 1.0, frameVig);

    float3 boxRim = lerp(float3(1.0, 0.44, 0.10), float3(1.0, 0.76, 0.28), 0.5 + 0.5 * sin(uv.x * 5.0 + t * 1.2));
    float _boxIn = 0.0;
    color = applyTextBox(color, scene, bgMask, uv, boxRim, _boxIn);

    // Soft warm fireside bloom
    float2 px = 1.4 / max(Resolution, float2(1.0, 1.0));
    float3 blur = (
        shaderTexture.Sample(samplerState, uv + float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv + float2(0.0, px.y)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(0.0, px.y)).rgb
    ) * 0.25;
    color += blur * float3(1.0, 0.88, 0.74) * 0.20 * TRIPPY_BLOOM_STRENGTH * (1.0 - _boxIn * 0.85);

    color = applyCrtScanlines(color, uv);

    return float4(saturate(color), src.a);
}

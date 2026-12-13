#define TRIPPY_TEXT_MODE 0
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
#define TRIPPY_CRT_STRENGTH 0.45
#define TRIPPY_WAVY_TEXT 0
#define TRIPPY_ANIM_SPEED 1.00
#define TRIPPY_HUE_SHIFT 0.00
#define TRIPPY_SAT_SCALE 1.00
// Matrix Aurora (Revamped): Calm, silky-smooth mirrored half-width Japanese Katakana,
// digits, symbols, and Latin glyphs gliding over velvety Northern Lights curtains.
Texture2D shaderTexture;
SamplerState samplerState;

cbuffer PixelShaderSettings {
    float  Time;
    float  Scale;
    float2 Resolution;
    float4 Background;
};

#define G(a,b,c,d,e,f) (((uint)(a)<<25)|((uint)(b)<<20)|((uint)(c)<<15)|((uint)(d)<<10)|((uint)(e)<<5)|(uint)(f))

// 36 crisp 5x6 glyphs: [0..19] Katakana (mirrored), [20..27] Digits, [28..31] Symbols, [32..35] Latin
static const uint GLYPHS[36] = {
    G(31,  1,  6,  4,  8, 16),
    G( 2,  4, 12, 20,  4,  4),
    G( 4, 31, 17,  2,  4,  8),
    G(31,  4,  4,  4,  4, 31),
    G( 2, 31,  6, 10, 18,  6),
    G( 4, 31,  5,  9, 17,  2),
    G( 4, 30,  4, 31,  2,  2),
    G( 4, 15, 17,  2,  4,  8),
    G( 8, 31, 18,  2,  4,  8),
    G(31,  1,  1,  1,  1, 31),
    G(10, 31, 10,  2,  4,  8),
    G(16,  9, 17,  2,  4, 24),
    G(31,  2,  4, 10, 17,  1),
    G( 8, 31,  9, 10,  8, 15),
    G( 4, 15, 21,  2,  4,  8),
    G( 7,  4, 31,  4,  4,  8),
    G(21, 21,  1,  2,  4,  8),
    G(14,  0, 31,  4,  4,  8),
    G( 4, 31,  4,  4,  8, 16),
    G( 0, 14,  0,  0, 31,  0),
    // Digits: 0, 1, 2, 3, 5, 7, 8, 9
    G(14, 19, 21, 25, 17, 14),
    G( 4, 12,  4,  4,  4, 14),
    G(14, 17,  2,  4,  8, 31),
    G(30,  1, 14,  1, 17, 14),
    G(31, 16, 30,  1, 17, 14),
    G(31,  1,  2,  4,  8,  8),
    G(14, 17, 14, 17, 17, 14),
    G(14, 17, 15,  1,  2, 12),
    // Symbols: :, +, =, *
    G( 0,  4,  0,  0,  4,  0),
    G( 0,  4, 14,  4,  0,  0),
    G( 0, 31,  0, 31,  0,  0),
    G( 4, 21, 14, 21,  4,  0),
    // Latin: Z, N, R, X
    G(31,  2,  4,  8, 16, 31),
    G(17, 25, 21, 19, 17, 17),
    G(30, 17, 30, 20, 18, 17),
    G(17, 10,  4, 10, 17, 17)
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
        p = p * 2.02 + float2(3.1, 7.4);
        a *= 0.5;
    }
    return v;
}

float glyphBit(uint mask, int glyphId, int gx, int gy) {
    if (gx < 0 || gx > 4 || gy < 0 || gy > 5) return 0.0;
    int bitCol = (glyphId < 20) ? gx : (4 - gx);
    int bitIdx = (5 - gy) * 5 + bitCol;
    return ((mask >> bitIdx) & 1u) != 0u ? 1.0 : 0.0;
}

// Smoothly rounded, softly glowing glyph sampler (no harsh jagged blocks)
float sampleGlyphSmooth(int glyphId, float2 cellUv) {
    if (cellUv.x < 0.16 || cellUv.x > 0.84 || cellUv.y < 0.12 || cellUv.y > 0.88) return 0.0;
    float2 guv = float2((cellUv.x - 0.16) / 0.68, (cellUv.y - 0.12) / 0.76);
    float2 gp = guv * float2(5.0, 6.0);
    int gx = clamp((int)floor(gp.x), 0, 4);
    int gy = clamp((int)floor(gp.y), 0, 5);
    float2 sub = frac(gp) - 0.5;
    uint mask = GLYPHS[clamp(glyphId, 0, 35)];

    float center = glyphBit(mask, glyphId, gx, gy);
    // Soft rounded dot edge for each lit stroke cell + tiny phosphor bleed from neighbors
    float d = length(sub);
    float core = center * (1.0 - smoothstep(0.32, 0.58, d));
    float nb = (
        glyphBit(mask, glyphId, gx - 1, gy) +
        glyphBit(mask, glyphId, gx + 1, gy) +
        glyphBit(mask, glyphId, gx, gy - 1) +
        glyphBit(mask, glyphId, gx, gy + 1)
    ) * 0.25;
    return saturate(core + nb * 0.22);
}

// Calm, well-spaced Matrix rain layer returning float2(trailGlow, headGlow)
float2 matrixLayer(float2 pixelPos, float2 cellSize, float speedMul, float density, float t, float seed) {
    float2 cell = floor(pixelPos / cellSize);
    float2 localUv = frac(pixelPos / cellSize);

    float colGate = hash11(cell.x * 1.31 + seed * 41.7);
    if (colGate > density) return float2(0.0, 0.0);

    float colRnd = hash11(cell.x + seed * 73.1);
    float speed = (1.8 + colRnd * 3.1) * speedMul;
    float streamLen = 8.0 + floor(hash11(cell.x * 1.7 + seed * 19.3) * 12.0);
    float period = streamLen + 22.0 + floor(hash11(cell.x * 2.9 + seed) * 26.0);

    float headY = t * speed + colRnd * 90.0;
    float distBehind = fmod(headY - cell.y + period * 1000.0, period);
    if (distBehind > streamLen) return float2(0.0, 0.0);

    float u = distBehind / streamLen;
    float trail = pow(max(1.0 - u, 0.0001), 2.15);
    float isHead = 1.0 - smoothstep(0.0, 1.35, distBehind);

    // Gentle, calm glyph drift (no frantic strobing!)
    float mutRate = (isHead > 0.4) ? 2.4 : (0.35 + hash21(cell + seed) * 0.65);
    float mutTick = floor(t * mutRate + hash21(cell * 1.3 + seed) * 17.0);
    float gRnd = hash21(cell + float2(mutTick * 0.37, seed * 11.1));

    int glyphId;
    if (gRnd < 0.62) {
        glyphId = (int)floor((gRnd / 0.62) * 20.0);
    } else if (gRnd < 0.82) {
        glyphId = 20 + (int)floor(((gRnd - 0.62) / 0.20) * 8.0);
    } else if (gRnd < 0.92) {
        glyphId = 28 + (int)floor(((gRnd - 0.82) / 0.10) * 4.0);
    } else {
        glyphId = 32 + (int)floor(((gRnd - 0.92) / 0.08) * 4.0);
    }

    float g = sampleGlyphSmooth(glyphId, localUv);
    float breathe = 0.86 + 0.14 * sin(t * 2.2 + hash21(cell) * 18.0);
    return float2(g * trail * breathe, g * isHead);
}

// Velvety Northern Lights aurora curtains (smooth flowing ribbons, no noisy stripes)
float3 auroraBorealis(float2 uv, float t) {
    float3 col = float3(0.0, 0.0, 0.0);

    float n1 = fbm(float2(uv.x * 2.6 + t * 0.08, uv.y * 1.6 - t * 0.10));
    float wave1 = 0.25 + 0.08 * sin(uv.x * 3.2 + t * 0.28) + 0.04 * cos(uv.x * 5.8 - t * 0.18);
    float band1 = exp(-abs(uv.y - (wave1 + (n1 - 0.5) * 0.15)) * 6.5);
    float shimmer1 = 0.68 + 0.32 * sin(uv.x * 10.0 + n1 * 4.5 + t * 0.45);
    float3 c1 = lerp(float3(0.02, 0.62, 0.34), float3(0.04, 0.48, 0.64), 0.5 + 0.5 * sin(uv.x * 2.4 - t * 0.20));
    col += c1 * band1 * shimmer1 * 0.34;

    float n2 = fbm(float2(uv.x * 3.4 - t * 0.06, uv.y * 1.9 + t * 0.09));
    float wave2 = 0.17 + 0.07 * cos(uv.x * 2.5 - t * 0.22) + 0.03 * sin(uv.x * 4.8 + t * 0.16);
    float band2 = exp(-abs(uv.y - (wave2 + (n2 - 0.5) * 0.12)) * 7.8);
    float shimmer2 = 0.68 + 0.32 * cos(uv.x * 12.0 - n2 * 4.0 - t * 0.35);
    float3 c2 = lerp(float3(0.30, 0.08, 0.56), float3(0.06, 0.58, 0.48), 0.5 + 0.5 * cos(uv.x * 3.2 + t * 0.18));
    col += c2 * band2 * shimmer2 * 0.26;

    float heightFade = 1.0 - smoothstep(0.45, 0.94, uv.y);
    return col * heightFade;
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
    float4 src = sampleTerminalCrt(uv);
    float3 color = src.rgb;

    float luma = dot(color, float3(0.299, 0.587, 0.114));
    float bgMask = saturate(1.0 - luma * 3.4);

    // Calm deep obsidian-emerald northern night + velvety Aurora Borealis
    float3 sky = lerp(float3(0.008, 0.022, 0.036), float3(0.004, 0.012, 0.016), uv.y);
    float3 aurora = auroraBorealis(uv, t);

    // 2 calm, well-spaced depth layers of Matrix rain (comfortable to read code over!)
    float sc = max(1.0, Scale);
    float2 farRain  = matrixLayer(pos.xy + float2(9.0, 0.0), float2(14.0, 19.0) * sc, 0.55, 0.52, t, 1.0);
    float2 nearRain = matrixLayer(pos.xy,                    float2(20.0, 26.0) * sc, 0.90, 0.60, t, 7.0);

    float3 farCol  = float3(0.03, 0.38, 0.20) * farRain.x * 0.28;
    float3 nearCol = lerp(float3(0.03, 0.72, 0.30), float3(0.10, 0.82, 0.58), saturate(aurora.g * 1.6)) * nearRain.x * 0.50;
    float3 headCol = float3(0.68, 0.96, 0.82) * (nearRain.y * 0.58 + farRain.y * 0.18);

    float3 scene = sky + aurora + farCol + nearCol + headCol;
    float3 boxRim = lerp(float3(0.08, 0.85, 0.44), float3(0.10, 0.78, 0.76), 0.5 + 0.5 * sin(uv.x * 5.0 - t * 1.2));
    float _boxIn = 0.0;
    color = applyTextBox(color, scene, bgMask, uv, boxRim, _boxIn);

    // Soft phosphor green bloom
    float2 px = 1.5 / max(Resolution, float2(1.0, 1.0));
    float3 blur = (
        shaderTexture.Sample(samplerState, uv + float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv + float2(0.0, px.y)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(0.0, px.y)).rgb
    ) * 0.25;
    color += blur * 0.18 * TRIPPY_BLOOM_STRENGTH * (1.0 - _boxIn * 0.85);

    color = applyCrtScanlines(color, uv);

    return float4(saturate(color), src.a);
}

#define TRIPPY_TEXT_MODE 3
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
// Matrix Aurora: Mirrored half-width Japanese Katakana mixed with digits,
// symbols, and Latin letters cascading in 2 depth layers over rippling Aurora Borealis curtains.
Texture2D shaderTexture;
SamplerState samplerState;

cbuffer PixelShaderSettings {
    float  Time;
    float  Scale;
    float2 Resolution;
    float4 Background;
};

#define G(a,b,c,d,e,f) (((uint)(a)<<25)|((uint)(b)<<20)|((uint)(c)<<15)|((uint)(d)<<10)|((uint)(e)<<5)|(uint)(f))

// 36 crisp 5x6 glyphs:
// [0..19]  Half-width Japanese Katakana (rendered horizontally mirrored!)
// [20..27] Numbers (0, 1, 2, 3, 5, 7, 8, 9)
// [28..31] Symbols (:, +, =, *)
// [32..35] Latin letters (Z, N, R, X)
static const uint GLYPHS[36] = {
    // 0..19: Katakana (Ã¯Â½Â± Ã¯Â½Â² Ã¯Â½Â³ Ã¯Â½Â´ Ã¯Â½Âµ Ã¯Â½Â¶ Ã¯Â½Â· Ã¯Â½Â¸ Ã¯Â½Â¹ Ã¯Â½Âº Ã¯Â½Â» Ã¯Â½Â¼ Ã¯Â½Â½ Ã¯Â½Â¾ Ã¯Â¾â‚¬ Ã¯Â¾Â Ã¯Â¾â€š Ã¯Â¾Æ’ Ã¯Â¾â€¦ Ã¯Â¾â€ )
    G(31,  1,  6,  4,  8, 16), // Ã¯Â½Â±
    G( 2,  4, 12, 20,  4,  4), // Ã¯Â½Â²
    G( 4, 31, 17,  2,  4,  8), // Ã¯Â½Â³
    G(31,  4,  4,  4,  4, 31), // Ã¯Â½Â´
    G( 2, 31,  6, 10, 18,  6), // Ã¯Â½Âµ
    G( 4, 31,  5,  9, 17,  2), // Ã¯Â½Â¶
    G( 4, 30,  4, 31,  2,  2), // Ã¯Â½Â·
    G( 4, 15, 17,  2,  4,  8), // Ã¯Â½Â¸
    G( 8, 31, 18,  2,  4,  8), // Ã¯Â½Â¹
    G(31,  1,  1,  1,  1, 31), // Ã¯Â½Âº
    G(10, 31, 10,  2,  4,  8), // Ã¯Â½Â»
    G(16,  9, 17,  2,  4, 24), // Ã¯Â½Â¼
    G(31,  2,  4, 10, 17,  1), // Ã¯Â½Â½
    G( 8, 31,  9, 10,  8, 15), // Ã¯Â½Â¾
    G( 4, 15, 21,  2,  4,  8), // Ã¯Â¾â‚¬
    G( 7,  4, 31,  4,  4,  8), // Ã¯Â¾Â
    G(21, 21,  1,  2,  4,  8), // Ã¯Â¾â€š
    G(14,  0, 31,  4,  4,  8), // Ã¯Â¾Æ’
    G( 4, 31,  4,  4,  8, 16), // Ã¯Â¾â€¦
    G( 0, 14,  0,  0, 31,  0), // Ã¯Â¾â€ 
    // 20..27: Numbers (0, 1, 2, 3, 5, 7, 8, 9)
    G(14, 19, 21, 25, 17, 14), // 0
    G( 4, 12,  4,  4,  4, 14), // 1
    G(14, 17,  2,  4,  8, 31), // 2
    G(30,  1, 14,  1, 17, 14), // 3
    G(31, 16, 30,  1, 17, 14), // 5
    G(31,  1,  2,  4,  8,  8), // 7
    G(14, 17, 14, 17, 17, 14), // 8
    G(14, 17, 15,  1,  2, 12), // 9
    // 28..31: Symbols (:, +, =, *)
    G( 0,  4,  0,  0,  4,  0), // :
    G( 0,  4, 14,  4,  0,  0), // +
    G( 0, 31,  0, 31,  0,  0), // =
    G( 4, 21, 14, 21,  4,  0), // *
    // 32..35: Latin (Z, N, R, X)
    G(31,  2,  4,  8, 16, 31), // Z
    G(17, 25, 21, 19, 17, 17), // N
    G(30, 17, 30, 20, 18, 17), // R
    G(17, 10,  4, 10, 17, 17)  // X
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

float sampleGlyph(int glyphId, float2 cellUv) {
    // Margins around each glyph so columns stay clean and legible
    if (cellUv.x < 0.14 || cellUv.x > 0.86 || cellUv.y < 0.10 || cellUv.y > 0.90) return 0.0;
    float2 guv = float2((cellUv.x - 0.14) / 0.72, (cellUv.y - 0.10) / 0.80);
    int gx = clamp((int)floor(guv.x * 5.0), 0, 4);
    int gy = clamp((int)floor(guv.y * 6.0), 0, 5);

    // Horizontally mirror Japanese Katakana (glyphs 0..19) like The Matrix!
    int bitCol = (glyphId < 20) ? gx : (4 - gx);
    int bitIdx = (5 - gy) * 5 + bitCol;
    uint mask = GLYPHS[clamp(glyphId, 0, 35)];
    return ((mask >> bitIdx) & 1u) != 0u ? 1.0 : 0.0;
}

// Returns float2(glyphIntensity, headFlash)
float2 matrixLayer(float2 pixelPos, float2 cellSize, float speedMul, float seed) {
    float2 cell = floor(pixelPos / cellSize);
    float2 localUv = frac(pixelPos / cellSize);

    float colRnd = hash11(cell.x + seed * 73.1);
    float speed = (3.5 + colRnd * 6.5) * speedMul;
    float streamLen = 9.0 + floor(hash11(cell.x * 1.7 + seed * 19.3) * 18.0);
    float period = streamLen + 14.0 + floor(hash11(cell.x * 2.9 + seed) * 18.0);

    float headY = Time * speed + colRnd * 90.0;
    float distBehind = fmod(headY - cell.y + period * 1000.0, period);
    if (distBehind > streamLen) return float2(0.0, 0.0);

    float trail = pow(max(1.0 - distBehind / streamLen, 0.0001), 1.65);
    float isHead = (distBehind < 1.15) ? 1.0 : 0.0;

    // Flickering glyph mutation rate per cell
    float mutRate = (isHead > 0.5) ? 9.0 : (1.5 + hash21(cell + seed) * 3.0);
    float mutTick = floor(Time * mutRate + hash21(cell * 1.3 + seed) * 17.0);
    float gRnd = hash21(cell + float2(mutTick * 0.37, seed * 11.1));

    // Weighted mix: ~62% mirrored Katakana, ~20% digits, ~10% symbols, ~8% Latin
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

    float g = sampleGlyph(glyphId, localUv);
    float shimmer = 0.82 + 0.18 * sin(Time * 6.0 + hash21(cell) * 20.0);
    return float2(g * trail * shimmer, g * isHead);
}

float3 auroraBorealis(float2 uv, float t) {
    float3 col = float3(0.0, 0.0, 0.0);

    // Curtain 1: Electric emerald -> arctic cyan
    float wave1 = 0.24 + 0.09 * sin(uv.x * 4.2 + t * 0.45) + 0.05 * cos(uv.x * 8.5 - t * 0.30);
    float n1 = fbm(float2(uv.x * 5.0 + t * 0.12, uv.y * 2.2 - t * 0.18));
    float band1 = exp(-abs(uv.y - (wave1 + (n1 - 0.5) * 0.14)) * 7.5);
    float rays1 = 0.55 + 0.45 * sin(uv.x * 36.0 + n1 * 7.0 + t * 0.8);
    float3 c1 = lerp(float3(0.02, 0.78, 0.38), float3(0.04, 0.62, 0.76), 0.5 + 0.5 * sin(uv.x * 3.0 - t * 0.3));
    col += c1 * band1 * rays1 * 0.42;

    // Curtain 2: Upper violet -> teal shimmer
    float wave2 = 0.16 + 0.08 * cos(uv.x * 3.1 - t * 0.35) + 0.04 * sin(uv.x * 6.8 + t * 0.25);
    float n2 = fbm(float2(uv.x * 6.5 - t * 0.10, uv.y * 2.6 + t * 0.14));
    float band2 = exp(-abs(uv.y - (wave2 + (n2 - 0.5) * 0.12)) * 9.0);
    float rays2 = 0.55 + 0.45 * cos(uv.x * 42.0 - n2 * 6.0 - t * 0.6);
    float3 c2 = lerp(float3(0.42, 0.08, 0.72), float3(0.08, 0.75, 0.58), 0.5 + 0.5 * cos(uv.x * 4.0 + t * 0.25));
    col += c2 * band2 * rays2 * 0.34;

    // Fade gently toward bottom
    float heightFade = 1.0 - smoothstep(0.45, 0.92, uv.y);
    return col * heightFade;
}

// Returns float3 final composited color:
//   Mode 0: Off (pure shader)
//   Mode 1: Crisp dark drop-shadow behind each letter (no boxes)
//   Mode 2: Solid black rounded rectangles (no outline)
//   Mode 3: Solid black rounded rectangles + crisp theme-matched outline
//   Mode 4: Solid black rounded rectangles + crisp pure white outline
float3 applyTextBox(float3 baseColor, float3 scene, float bgMask, float2 uv, float3 themeOutline, out float boxInside) {
    scene *= TRIPPY_BG_INTENSITY;
    boxInside = 0.0;

#if TRIPPY_TEXT_MODE == 0
    return baseColor + scene * bgMask;
#elif TRIPPY_TEXT_MODE == 1
    float2 px = max(1.0, Scale) / max(Resolution, float2(1.0, 1.0));
    float shadow = 0.0;
    float2 offs[5] = {
        float2(-1.4, 0.0), float2(1.4, 0.0), float2(0.0, -1.4),
        float2(0.0, 1.4), float2(-1.8, -1.8)
    };
    [unroll]
    for (int i = 0; i < 5; i++) {
        float3 s = shaderTexture.Sample(samplerState, uv + offs[i] * px).rgb;
        float dBg = length(s - Background.rgb);
        float sl = dot(s, float3(0.299, 0.587, 0.114));
        shadow = max(shadow, smoothstep(0.07, 0.19, max(dBg * 0.85, sl - 0.11)));
    }
    float3 darkBg = lerp(baseColor + scene * bgMask, float3(0.01, 0.01, 0.015), shadow * bgMask * 0.94);
    boxInside = shadow * 0.7;
    return darkBg;
#else
    // Smooth rounded-rectangle coverage around text rows & chat blocks
    float2 stepPx = float2(3.2, 3.2) * max(1.0, Scale) / max(Resolution, float2(1.0, 1.0));
    float cover = 0.0;
    [unroll]
    for (int iy = -2; iy <= 2; iy++) {
        [unroll]
        for (int ix = -4; ix <= 4; ix++) {
            // Rounded corners: skip outermost diagonal corners
            if (!((abs(ix) == 4 && abs(iy) == 2) || (abs(ix) == 3 && abs(iy) == 2))) {
                float2 off = float2((float)ix, (float)iy);
                float3 s = shaderTexture.Sample(samplerState, uv + off * stepPx).rgb;
                float dBg = length(s - Background.rgb);
                float sl = dot(s, float3(0.299, 0.587, 0.114));
                float hit = smoothstep(0.07, 0.19, max(dBg * 0.85, sl - 0.11));
                // Flat rectangular interior with crisp rounded corners
                float2 q = max(abs(off) - float2(2.6, 1.0), 0.0);
                float d = length(q) / 1.45;
                float w = saturate(1.0 - smoothstep(0.35, 1.05, d));
                cover = max(cover, hit * w);
            }
        }
    }

    float fill = smoothstep(0.34, 0.52, cover);
    float rim  = smoothstep(0.14, 0.28, cover) * (1.0 - smoothstep(0.36, 0.50, cover));
    boxInside  = fill;

    // Outside box: full vibrant shader; inside box: pure crisp black behind text!
    float3 outsideCol = baseColor + scene * bgMask;
    float3 blackCard  = float3(0.018, 0.018, 0.025);
    float3 col = lerp(outsideCol, blackCard, fill * bgMask * 0.96);

#if TRIPPY_TEXT_MODE == 3
    // Crisp theme-tinted outline (blended slightly toward white for clean definition)
    float3 crispRim = lerp(themeOutline, float3(0.95, 0.96, 1.0), 0.35);
    col = lerp(col, crispRim, rim * bgMask * 0.90);
#elif TRIPPY_TEXT_MODE == 4
    // Pure crisp white outline
    col = lerp(col, float3(0.92, 0.94, 0.98), rim * bgMask * 0.90);
#endif

    return col;
#endif
}

float4 main(float4 pos : SV_POSITION, float2 tex : TEXCOORD) : SV_TARGET {
    float2 uv = tex;
    float4 src = shaderTexture.Sample(samplerState, uv);
    float3 color = src.rgb;

    float luma = dot(color, float3(0.299, 0.587, 0.114));
    float bgMask = saturate(1.0 - luma * 3.4);

    // Deep northern night + Aurora Borealis sky
    float3 sky = lerp(float3(0.01, 0.03, 0.05), float3(0.005, 0.018, 0.022), uv.y);
    float3 aurora = auroraBorealis(uv, Time);

    // 2 depth layers of Matrix rain
    float sc = max(1.0, Scale);
    float2 farRain  = matrixLayer(pos.xy + float2(7.0, 0.0), float2(10.0, 14.0) * sc, 0.62, 1.0);
    float2 nearRain = matrixLayer(pos.xy,                    float2(15.0, 20.0) * sc, 1.00, 7.0);

    float3 farCol  = float3(0.04, 0.42, 0.22) * farRain.x * 0.42;
    float3 nearCol = lerp(float3(0.03, 0.85, 0.32), float3(0.15, 0.96, 0.68), saturate(aurora.g * 1.4)) * nearRain.x * 0.78;
    float3 headCol = float3(0.84, 1.00, 0.90) * (nearRain.y * 0.95 + farRain.y * 0.30);

    float3 scene = sky + aurora + farCol + nearCol + headCol;
    float3 boxRim = lerp(float3(0.08, 0.95, 0.44), float3(0.10, 0.85, 0.82), 0.5 + 0.5 * sin(uv.x * 5.0 - Time * 1.2));
    float _boxIn = 0.0;
    color = applyTextBox(color, scene, bgMask, uv, boxRim, _boxIn);

    // Phosphor green bloom
    float2 px = 1.5 / max(Resolution, float2(1.0, 1.0));
    float3 blur = (
        shaderTexture.Sample(samplerState, uv + float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv + float2(0.0, px.y)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(0.0, px.y)).rgb
    ) * 0.25;
    color += blur * 0.20 * TRIPPY_BLOOM_STRENGTH * (1.0 - _boxIn * 0.85);

    // Subtle CRT scanlines
    float scanline = 0.95 + 0.05 * sin(uv.y * Resolution.y * 1.5);
    color *= scanline;

    return float4(saturate(color), src.a);
}

#define TRIPPY_TEXT_MODE 0
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
// Pixel Snow v2: Detailed 8-bit pixel crystal snowflake sprites (5x5 ornate crystals,
// 3x3 crosses/diamonds, and twinkling ice dust) over a starry night sky with CRT bloom.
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

// Detailed pixel-art snowflake sprite evaluator on integer grid (-half..+half)
float pixelFlakeMask(float2 relPx, float pxSize, float style) {
    float2 g = floor(relPx / pxSize);
    float ax = abs(g.x);
    float ay = abs(g.y);

    if (style < 0.33) {
        // 5x5 ornate 8-bit crystal (* + inner ring)
        if (ax > 2.0 || ay > 2.0) return 0.0;
        if (ax == 0.0 && ay == 0.0) return 1.0;
        if ((ax == 0.0 || ay == 0.0) && (ax + ay <= 2.0)) return 0.92;
        if (ax == 1.0 && ay == 1.0) return 0.85;
        if (ax == 2.0 && ay == 2.0) return 0.72;
        return 0.0;
    } else if (style < 0.66) {
        // 5x5 hollow pixel diamond crystal
        if (ax > 2.0 || ay > 2.0) return 0.0;
        float manh = ax + ay;
        if (manh == 2.0 || manh == 0.0) return 1.0;
        if (ax == 2.0 && ay == 2.0) return 0.55;
        return 0.0;
    } else {
        // 3x3 crisp pixel plus / star
        if (ax > 1.0 || ay > 1.0) return 0.0;
        if (ax == 0.0 || ay == 0.0) return 1.0;
        return 0.0;
    }
}

float snowSpriteLayer(float2 p, float cell, float pxSize, float speed, float density, float seed, float bigFlake) {
    float2 q = p;
    q.y -= Time * speed;
    float row = floor(q.y / cell);
    q.x += sin(Time * 0.75 + row * 1.37 + seed) * cell * 0.35 + seed * 97.0;

    float2 id = floor(q / cell);
    float2 f = q - id * cell;
    id += seed;
    float rnd = hash21(id);
    if (rnd > density) return 0.0;

    float margin = pxSize * 3.0;
    float2 center = margin + float2(hash21(id + 1.7), hash21(id + 8.3)) * max(cell - margin * 2.0, 1.0);
    float2 rel = f - center;

    float mask = 0.0;
    if (bigFlake > 0.5) {
        mask = pixelFlakeMask(rel, pxSize, frac(rnd * 17.3));
    } else {
        // Crisp 1-2px twinkling crystal dot
        float2 g = floor(rel / pxSize);
        if (abs(g.x) <= 0.0 && abs(g.y) <= 0.0) mask = 1.0;
    }

    float twinkle = 0.62 + 0.38 * sin(Time * 2.6 + hash21(id + 3.1) * 6.283);
    return mask * twinkle;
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

    // Chromatic aberration (RGB split)
    float shift = (1.1 + 0.45 * sin(Time * 2.0)) / max(Resolution.x, 1.0);
    float r = shaderTexture.Sample(samplerState, uv + float2(shift, 0.0)).r;
    float g = shaderTexture.Sample(samplerState, uv).g;
    float b = shaderTexture.Sample(samplerState, uv - float2(shift, 0.0)).b;
    float a = shaderTexture.Sample(samplerState, uv).a;
    float3 color = float3(r, g, b);

    float luma = dot(color, float3(0.299, 0.587, 0.114));
    float bgMask = saturate(1.0 - luma * 3.5);

    // Deep starry winter night gradient
    float3 skyTop = float3(0.005, 0.010, 0.045);
    float3 skyBot = float3(0.025, 0.055, 0.180);
    float3 scene  = lerp(skyTop, skyBot, uv.y);

    // Snap to 2px retro blocks
    float px = max(1.0, Scale) * 2.0;
    float2 p = floor(pos.xy / px) * px;

    // Distant twinkling pixel stars in upper sky
    float2 starCell = floor(p / 32.0);
    float starRnd = hash21(starCell + 55.2);
    if (starRnd > 0.90 && uv.y < 0.62) {
        float2 sp = p - starCell * 32.0 - float2(hash21(starCell + 1.1), hash21(starCell + 2.2)) * 28.0;
        if (abs(sp.x) < px && abs(sp.y) < px) {
            float tw = 0.4 + 0.6 * sin(Time * 3.0 + starRnd * 30.0);
            scene += float3(0.65, 0.80, 1.0) * tw * 0.55;
        }
    }

    // Subtle pixel-art snowy hills at bottom
    float hillX = floor(uv.x * 80.0) / 80.0;
    float hillH = 0.05 + 0.022 * sin(hillX * 9.0) + 0.012 * cos(hillX * 19.0);
    if (uv.y > 1.0 - hillH) {
        scene = lerp(scene, float3(0.14, 0.22, 0.38), 0.70);
    }

    // 4-depth detailed pixel snowflakes
    float dust = snowSpriteLayer(p,  24.0, px,       16.0, 0.34,  5.0, 0.0);
    float far  = snowSpriteLayer(p,  44.0, px,       28.0, 0.30, 11.0, 1.0);
    float mid  = snowSpriteLayer(p,  72.0, px * 1.5, 46.0, 0.26, 37.0, 1.0);
    float near = snowSpriteLayer(p, 118.0, px * 2.0, 74.0, 0.22, 73.0, 1.0);

    float3 snow = dust * float3(0.45, 0.58, 0.90) * 0.55
                + far  * float3(0.62, 0.74, 1.00) * 0.70
                + mid  * float3(0.84, 0.92, 1.00) * 0.88
                + near * float3(1.00, 1.00, 1.00) * 0.98;

    float3 combined = scene + snow;
    float3 boxRim = lerp(float3(0.45, 0.72, 1.0), float3(0.82, 0.92, 1.0), 0.5 + 0.5 * sin(uv.x * 5.0 + Time * 1.1));
    float _boxIn = 0.0;
    color = applyTextBox(color, combined, bgMask, uv, boxRim, _boxIn);

    // Soft phosphor bloom
    float2 bpx = 1.5 / max(Resolution, float2(1.0, 1.0));
    float3 blur = (
        shaderTexture.Sample(samplerState, uv + float2(bpx.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(bpx.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv + float2(0.0, bpx.y)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(0.0, bpx.y)).rgb
    ) * 0.25;
    color += blur * 0.22 * TRIPPY_BLOOM_STRENGTH * (1.0 - _boxIn * 0.85);

    // Subtle CRT scanlines
    float scanline = 0.94 + 0.06 * sin(uv.y * Resolution.y * 1.5);
    color *= scanline;

    return float4(saturate(color), a);
}

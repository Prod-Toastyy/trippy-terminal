#define TRIPPY_TEXT_MODE 3
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
// Sakura Pink Neon: Dreamy hot-pink/magenta vapor glow, drifting tumbling cherry
// blossom petals, soft pastel bokeh orbs, and rose-quartz bloom.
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

float2 rot2D(float2 pt, float ang) {
    float c = cos(ang);
    float s = sin(ang);
    return float2(pt.x * c - pt.y * s, pt.x * s + pt.y * c);
}

// Drifting, tumbling cherry blossom petal shape
float petalLayer(float2 uvAspect, float scale, float speedY, float windX, float t, float seed) {
    float2 st = uvAspect * scale;
    st.y -= t * speedY;
    st.x -= t * windX + sin(st.y * 0.7 + t * 1.2 + seed) * 0.45;

    float2 id = floor(st);
    float2 gv = frac(st) - 0.5;
    float rnd = hash21(id + seed);
    if (rnd < 0.56) return 0.0;

    float2 off = (float2(hash21(id + 13.7), hash21(id + 47.2)) - 0.5) * 0.52;
    float spin = t * (1.2 + rnd * 2.0) + rnd * 6.283;
    float2 q = rot2D(gv - off, spin);

    // 3D tumble squash
    float tumble = 0.45 + 0.55 * abs(cos(t * 2.2 + rnd * 15.0));
    q.y /= max(tumble, 0.25);

    // Organic notched sakura petal silhouette
    float sz = lerp(0.11, 0.19, frac(rnd * 11.3));
    float2 pe = float2(q.x / (sz * 1.15), q.y / (sz * 0.68));
    float d = length(pe);
    // Tiny notch at tip
    float notch = length(pe - float2(0.95, 0.0));
    float mask = (1.0 - smoothstep(0.72, 1.0, d)) * smoothstep(0.22, 0.38, notch);
    return mask * lerp(0.6, 1.0, frac(rnd * 23.1));
}

float bokehLayer(float2 uvAspect, float scale, float t, float seed) {
    float2 st = uvAspect * scale;
    st.y += t * 0.04;
    float2 id = floor(st);
    float2 gv = frac(st) - 0.5;
    float rnd = hash21(id + seed * 19.0);
    if (rnd < 0.78) return 0.0;

    float2 off = (float2(hash21(id + 2.3), hash21(id + 8.9)) - 0.5) * 0.45;
    float d = length(gv - off);
    float r = lerp(0.16, 0.34, frac(rnd * 9.7));
    float orb = (1.0 - smoothstep(r * 0.35, r, d)) * (0.55 + 0.45 * sin(t * 1.8 + rnd * 20.0));
    return orb;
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
    float aspect = Resolution.x / max(Resolution.y, 1.0);
    float2 uvAspect = float2(uv.x * aspect, uv.y);

    float4 src = shaderTexture.Sample(samplerState, uv);
    float3 color = src.rgb;
    float luma = dot(color, float3(0.299, 0.587, 0.114));
    float bgMask = saturate(1.0 - luma * 3.3);

    // Dreamy velvet magenta -> hot rose -> dusk plum sky
    float wave = 0.5 + 0.5 * sin(uv.x * 3.2 + Time * 0.4 + sin(uv.y * 2.5 - Time * 0.3));
    float3 plum    = float3(0.11, 0.02, 0.09);
    float3 hotPink = float3(0.32, 0.04, 0.22);
    float3 rose    = float3(0.28, 0.06, 0.18);
    float3 scene   = lerp(plum, lerp(hotPink, rose, wave), 0.45 + 0.55 * uv.y);

    // Soft pastel pink bokeh orbs floating upward
    float b1 = bokehLayer(uvAspect, 4.2, Time, 1.0);
    float b2 = bokehLayer(uvAspect + 1.5, 6.5, Time * 1.3, 4.0);
    scene += float3(1.00, 0.42, 0.78) * b1 * 0.24;
    scene += float3(1.00, 0.68, 0.88) * b2 * 0.18;

    // 3 layers of drifting cherry blossom petals
    float pFar  = petalLayer(uvAspect, 14.0, 0.07, 0.10, Time, 3.1);
    float pMid  = petalLayer(uvAspect + 2.4, 9.0, 0.11, 0.16, Time, 8.7);
    float pNear = petalLayer(uvAspect + 5.1, 5.5, 0.15, 0.22, Time, 15.3);

    scene += float3(1.00, 0.52, 0.76) * pFar  * 0.50;
    scene += float3(1.00, 0.72, 0.86) * pMid  * 0.72;
    scene += float3(1.00, 0.88, 0.94) * pNear * 0.88;

    // Neon pink rim glow
    float edgeDist = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y));
    float border = 1.0 - smoothstep(0.0, 0.011, edgeDist);
    scene += float3(1.0, 0.22, 0.68) * border * 0.40;

    float3 boxRim = lerp(float3(1.0, 0.34, 0.74), float3(1.0, 0.76, 0.90), 0.5 + 0.5 * sin(uv.x * 5.5 + Time * 1.2));
    float _boxIn = 0.0;
    color = applyTextBox(color, scene, bgMask, uv, boxRim, _boxIn);

    // Soft rose bloom
    float2 px = 1.5 / max(Resolution, float2(1.0, 1.0));
    float3 blur = (
        shaderTexture.Sample(samplerState, uv + float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv + float2(0.0, px.y)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(0.0, px.y)).rgb
    ) * 0.25;
    color += blur * float3(1.0, 0.84, 0.94) * 0.22 * TRIPPY_BLOOM_STRENGTH * (1.0 - _boxIn * 0.85);

    return float4(saturate(color), src.a);
}

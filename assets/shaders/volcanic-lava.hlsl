#define TRIPPY_TEXT_MODE 3
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
// Volcanic Magma: Cracked dark obsidian basalt crust with pulsing molten lava fissures,
// rising glowing embers, and subtle heat shimmer.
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

float2 hash22(float2 p) {
    float3 p3 = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.xx + p3.yz) * p3.zy);
}

// Voronoi crack distance: returns distance to cell edge (small near fissures!)
float voronoiEdge(float2 x, float t) {
    float2 n = floor(x);
    float2 f = frac(x);
    float md1 = 8.0;
    float md2 = 8.0;

    for (int j = -1; j <= 1; j++) {
        for (int i = -1; i <= 1; i++) {
            float2 g = float2((float)i, (float)j);
            float2 o = hash22(n + g);
            o = 0.5 + 0.36 * sin(t * 0.35 + 6.2831 * o);
            float2 r = g + o - f;
            float d = dot(r, r);
            if (d < md1) {
                md2 = md1;
                md1 = d;
            } else if (d < md2) {
                md2 = d;
            }
        }
    }
    return sqrt(md2) - sqrt(md1);
}

float emberLayer(float2 uvAspect, float scale, float speed, float t) {
    float2 st = uvAspect * scale;
    st.y += t * speed;
    st.x += sin(st.y * 0.8 + t * 1.6) * 0.32;
    float2 id = floor(st);
    float2 gv = frac(st) - 0.5;
    float rnd = hash21(id + 41.3);
    if (rnd < 0.72) return 0.0;
    float2 off = (float2(hash21(id + 7.1), hash21(id + 23.8)) - 0.5) * 0.6;
    float d = length(gv - off);
    float glow = 1.0 - smoothstep(0.02, 0.11, d);
    float flicker = 0.55 + 0.45 * sin(t * 7.5 + rnd * 30.0);
    return glow * flicker;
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

    // Subtle rising heat-haze micro-ripple
    float2 heatUv = uv;
    heatUv.x += sin(uv.y * 24.0 + Time * 2.4) * 0.00045;

    float4 src = shaderTexture.Sample(samplerState, heatUv);
    float3 color = src.rgb;
    float luma = dot(color, float3(0.299, 0.587, 0.114));
    float bgMask = saturate(1.0 - luma * 3.3);

    // Volcanic cracked basalt plates with glowing magma underneath
    float edge1 = voronoiEdge(uvAspect * 4.5 + float2(0.0, Time * 0.05), Time);
    float edge2 = voronoiEdge(uvAspect * 9.5 + float2(Time * 0.04, -Time * 0.06), Time * 1.2);

    float pulse = 0.78 + 0.22 * sin(Time * 1.9 + uv.x * 4.0 + uv.y * 3.0);
    float crackMain = 1.0 - smoothstep(0.0, 0.11, edge1);
    float crackGlow = exp(-edge1 * 5.5) * 0.65;
    float crackFine = (1.0 - smoothstep(0.0, 0.06, edge2)) * 0.55;

    float heat = saturate(crackMain * 1.05 + crackFine * 0.65) * pulse;

    float3 obsidian = float3(0.045, 0.028, 0.026);
    float3 redLava  = float3(0.88, 0.12, 0.02);
    float3 orgLava  = float3(1.00, 0.46, 0.05);
    float3 hotCore  = float3(1.00, 0.90, 0.45);

    float3 scene = obsidian + redLava * crackGlow * pulse * 0.55;
    scene = lerp(scene, redLava, smoothstep(0.15, 0.55, heat));
    scene = lerp(scene, orgLava, smoothstep(0.45, 0.80, heat));
    scene = lerp(scene, hotCore, smoothstep(0.75, 0.98, heat));

    // Bottom molten glow
    scene += float3(0.45, 0.09, 0.02) * smoothstep(0.65, 1.0, uv.y) * pulse * 0.45;

    // Rising ash sparks
    float embers = emberLayer(uvAspect, 16.0, 0.11, Time) + emberLayer(uvAspect + 3.4, 26.0, 0.17, Time + 6.0) * 0.7;
    scene += float3(1.0, 0.58, 0.14) * saturate(embers) * 0.85;

    float3 boxRim = lerp(float3(1.0, 0.26, 0.06), float3(1.0, 0.68, 0.16), 0.5 + 0.5 * sin(uv.x * 5.0 + Time * 1.5));
    float _boxIn = 0.0;
    color = applyTextBox(color, scene * 0.82, bgMask, uv, boxRim, _boxIn);

    // Warm magma bloom
    float2 px = 1.5 / max(Resolution, float2(1.0, 1.0));
    float3 blur = (
        shaderTexture.Sample(samplerState, uv + float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv + float2(0.0, px.y)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(0.0, px.y)).rgb
    ) * 0.25;
    color += blur * float3(1.0, 0.78, 0.62) * 0.20 * TRIPPY_BLOOM_STRENGTH * (1.0 - _boxIn * 0.85);

    return float4(saturate(color), src.a);
}

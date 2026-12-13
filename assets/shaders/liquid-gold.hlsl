#define TRIPPY_TEXT_MODE 3
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
// Liquid Gold: 24k molten metallic gold ripples & caustics over obsidian velvet,
// drifting gold-dust sparkles, and warm luxury specular sheen.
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
        p = p * 2.04 + float2(2.3, 6.1);
        a *= 0.5;
    }
    return v;
}

float goldDust(float2 uvAspect, float scale, float speed, float t) {
    float2 st = uvAspect * scale;
    st.y += t * speed;
    st.x += sin(st.y * 0.6 + t * 0.7) * 0.35;
    float2 id = floor(st);
    float2 gv = frac(st) - 0.5;
    float r = hash21(id + 9.2);
    if (r < 0.68) return 0.0;
    float2 off = (float2(hash21(id + 3.1), hash21(id + 7.7)) - 0.5) * 0.6;
    float d = length(gv - off);
    float glint = pow(max(0.5 + 0.5 * sin(t * 5.5 + r * 40.0), 0.0001), 4.0);
    return (1.0 - smoothstep(0.02, 0.11, d)) * (0.35 + 0.65 * glint);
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

    // Domain-warped molten liquid gold ripples
    float2 q = float2(
        fbm(uvAspect * 2.2 + float2(Time * 0.16, -Time * 0.11)),
        fbm(uvAspect * 2.2 + float2(-Time * 0.13, Time * 0.18) + float2(5.2, 1.3))
    );
    float f = fbm(uvAspect * 2.6 + q * 2.2 + float2(Time * 0.08, Time * 0.05));

    // Metallic specular ridge & caustic veins
    float ridge = 1.0 - abs(f * 2.0 - 1.0);
    float spec = pow(max(ridge, 0.0001), 5.0);
    float sheen = pow(max(0.5 + 0.5 * sin((uv.x * 2.5 + uv.y * 1.8 + q.x * 3.0) * 3.14 - Time * 0.9), 0.0001), 6.0);

    float3 obsidian = float3(0.035, 0.028, 0.018);
    float3 bronze   = float3(0.32, 0.20, 0.04);
    float3 gold24k  = float3(0.95, 0.72, 0.18);
    float3 whiteGld = float3(1.00, 0.95, 0.72);

    float3 scene = lerp(obsidian, bronze, smoothstep(0.25, 0.75, f));
    scene = lerp(scene, gold24k, spec * 0.65);
    scene += whiteGld * spec * sheen * 0.42;

    // Floating 24k gold dust glints
    float dust = goldDust(uvAspect, 14.0, 0.07, Time) + goldDust(uvAspect + 2.3, 24.0, 0.04, Time + 5.0) * 0.65;
    scene += float3(1.0, 0.86, 0.42) * saturate(dust) * 0.78;

    // Subtle luxury gold trim along edges
    float edgeDist = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y));
    float border = 1.0 - smoothstep(0.0, 0.009, edgeDist);
    scene += lerp(gold24k, whiteGld, 0.5 + 0.5 * sin(uv.x * 8.0 + Time * 2.0)) * border * 0.42;

    float3 boxRim = lerp(gold24k, whiteGld, 0.5 + 0.5 * sin(uv.x * 6.0 - Time * 1.4));
    float _boxIn = 0.0;
    color = applyTextBox(color, scene * 0.86, bgMask, uv, boxRim, _boxIn);

    // Warm golden bloom
    float2 px = 1.5 / max(Resolution, float2(1.0, 1.0));
    float3 blur = (
        shaderTexture.Sample(samplerState, uv + float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv + float2(0.0, px.y)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(0.0, px.y)).rgb
    ) * 0.25;
    color += blur * float3(1.0, 0.92, 0.72) * 0.20 * TRIPPY_BLOOM_STRENGTH * (1.0 - _boxIn * 0.85);

    return float4(saturate(color), src.a);
}

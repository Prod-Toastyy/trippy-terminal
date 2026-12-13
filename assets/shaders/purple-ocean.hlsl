#define TRIPPY_TEXT_MODE 3
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
// Purple Ocean Waves: Deep royal violet twilight sky with glowing lavender moon,
// twinkling stars, and 5 layered animated purple water waves with shimmering seafoam crests.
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
    float2 p = float2((uv.x - 0.5) * aspect, 0.5 - uv.y);

    float4 src = shaderTexture.Sample(samplerState, uv);
    float3 color = src.rgb;
    float luma = dot(color, float3(0.299, 0.587, 0.114));
    float bgMask = saturate(1.0 - luma * 3.3);

    // Royal violet -> twilight amethyst -> ultraviolet horizon sky
    float3 skyTop = float3(0.04, 0.015, 0.12);
    float3 skyMid = float3(0.14, 0.04, 0.28);
    float3 skyHor = float3(0.30, 0.09, 0.44);
    float3 scene = lerp(skyTop, skyMid, smoothstep(0.0, 0.42, uv.y));
    scene = lerp(scene, skyHor, smoothstep(0.32, 0.54, uv.y));

    // Twinkling twilight stars in the upper sky
    if (uv.y < 0.52) {
        float2 sc = floor(uv * float2(95.0, 50.0));
        float sr = hash21(sc + 14.3);
        if (sr > 0.965) {
            float tw = 0.45 + 0.55 * sin(Time * 2.8 + sr * 45.0);
            scene += float3(0.86, 0.78, 1.0) * tw * 0.48 * (1.0 - smoothstep(0.35, 0.52, uv.y));
        }
    }

    // Glowing lavender full moon reflected over the horizon
    float2 moonPos = float2(0.0, 0.14);
    float mDist = length(p - moonPos);
    float moonDisk = 1.0 - smoothstep(0.085, 0.092, mDist);
    float moonGlow = exp(-mDist * 4.5);
    scene += float3(0.58, 0.28, 0.85) * moonGlow * 0.48;
    scene = lerp(scene, float3(0.95, 0.86, 1.00), moonDisk * 0.85);

    // 5 layered animated ocean water waves (back to front)
    for (int i = 0; i < 5; i++) {
        float fi = (float)i;
        float depth = fi / 4.0; // 0 = horizon, 1 = foreground
        float baseY = 0.52 + depth * 0.34;
        float speed = (0.45 + depth * 0.75) * ((i % 2 == 0) ? 1.0 : -0.85);
        float freq  = 5.5 + fi * 2.4;
        float amp   = 0.018 + depth * 0.022;

        float waveY = baseY
            + sin(uv.x * freq + Time * speed + fi * 1.9) * amp
            + cos(uv.x * (freq * 1.75) - Time * speed * 1.3 + fi) * (amp * 0.42);

        if (uv.y >= waveY) {
            float below = saturate((uv.y - waveY) / 0.16);
            // Rich layered violet / indigo / electric plum ocean water
            float3 crestCol = lerp(float3(0.54, 0.24, 0.82), float3(0.76, 0.42, 0.98), depth);
            float3 bodyCol  = lerp(float3(0.11, 0.03, 0.24), float3(0.06, 0.015, 0.16), depth);
            float3 waterCol = lerp(crestCol * 0.55, bodyCol, smoothstep(0.0, 0.65, below));

            // Shimmering seafoam highlight along the top crest of each wave
            float foam = 1.0 - smoothstep(0.0, 0.011 + depth * 0.005, uv.y - waveY);
            waterCol += float3(0.90, 0.74, 1.00) * foam * (0.42 + 0.35 * depth);

            // Moonlight shimmer path dancing across the water surface
            float moonPath = exp(-abs(p.x) * (4.2 - depth * 1.4));
            float rippleGlint = pow(max(0.5 + 0.5 * sin(uv.x * 38.0 + Time * 2.6 + fi * 3.1 + uv.y * 22.0), 0.0001), 5.0);
            waterCol += float3(0.94, 0.78, 1.00) * moonPath * rippleGlint * 0.52;

            scene = waterCol;
        }
    }

    float3 boxRim = lerp(float3(0.68, 0.34, 1.0), float3(0.92, 0.72, 1.0), 0.5 + 0.5 * sin(uv.x * 5.0 - Time * 1.1));
    float _boxIn = 0.0;
    color = applyTextBox(color, scene * 0.90, bgMask, uv, boxRim, _boxIn);

    // Soft violet bloom
    float2 px = 1.5 / max(Resolution, float2(1.0, 1.0));
    float3 blur = (
        shaderTexture.Sample(samplerState, uv + float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv + float2(0.0, px.y)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(0.0, px.y)).rgb
    ) * 0.25;
    color += blur * float3(0.92, 0.82, 1.0) * 0.20 * TRIPPY_BLOOM_STRENGTH * (1.0 - _boxIn * 0.85);

    return float4(saturate(color), src.a);
}

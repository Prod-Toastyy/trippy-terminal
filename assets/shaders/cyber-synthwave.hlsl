#define TRIPPY_TEXT_MODE 3
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
// Cyber Synthwave: Classic Outrun segmented neon sun, scrolling 3D perspective laser grid,
// starry twilight sky, horizon glow, and CRT scanlines.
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

    float horizonY = 0.56;
    float3 scene = float3(0.0, 0.0, 0.0);

    if (uv.y < horizonY) {
        // Outrun night sky gradient
        float tSky = uv.y / horizonY;
        scene = lerp(float3(0.03, 0.01, 0.11), float3(0.28, 0.04, 0.30), pow(max(tSky, 0.0001), 1.6));

        // Twinkling stars
        float2 sc = floor(uv * float2(100.0, 55.0));
        float sr = hash21(sc + 3.7);
        if (sr > 0.965 && tSky < 0.72) {
            float tw = 0.4 + 0.6 * sin(Time * 3.2 + sr * 40.0);
            scene += float3(0.85, 0.90, 1.0) * tw * 0.45;
        }

        // Segmented retro synthwave sun
        float2 sunPos = float2(0.0, 0.5 - horizonY + 0.14);
        float dSun = length(p - sunPos);
        float sunGlow = exp(-dSun * 4.0);
        scene += float3(1.0, 0.18, 0.55) * sunGlow * 0.38;

        if (dSun < 0.21) {
            float sunGrad = saturate((p.y - (sunPos.y - 0.21)) / 0.42);
            float3 sunCol = lerp(float3(1.0, 0.10, 0.48), float3(1.0, 0.85, 0.22), sunGrad);
            // Retro horizontal slice bars on lower half of sun
            float slice = 1.0;
            if (sunGrad < 0.55) {
                float band = frac(sunGrad * 14.0 - Time * 0.15);
                slice = smoothstep(0.18, 0.26, band + sunGrad * 0.35);
            }
            float edge = 1.0 - smoothstep(0.20, 0.21, dSun);
            scene = lerp(scene, sunCol, edge * slice * 0.92);
        }
    } else {
        // 3D perspective scrolling neon laser grid
        float dy = max(uv.y - horizonY, 0.004);
        float z = 0.22 / dy;
        float x = (uv.x - 0.5) * aspect * z * 2.2;
        float zScroll = z + Time * 1.8;

        float gx = abs(frac(x * 0.9 + 0.5) - 0.5);
        float gz = abs(frac(zScroll * 0.65) - 0.5);

        float lineW = 0.035 + dy * 0.06;
        float gridX = 1.0 - smoothstep(0.0, lineW, gx);
        float gridZ = 1.0 - smoothstep(0.0, lineW, gz);
        float grid  = saturate(max(gridX, gridZ));

        float3 ground = lerp(float3(0.07, 0.015, 0.14), float3(0.02, 0.008, 0.05), saturate(dy * 2.2));
        float3 gridCol = lerp(float3(1.0, 0.12, 0.68), float3(0.05, 0.88, 1.0), 0.5 + 0.5 * sin(uv.x * 4.0 + Time * 0.5));
        float distFade = smoothstep(0.0, 0.12, dy);
        scene = ground + gridCol * grid * distFade * 0.82;
    }

    // Bright neon horizon laser line
    float horGlow = exp(-abs(uv.y - horizonY) * 55.0);
    scene += float3(1.0, 0.24, 0.72) * horGlow * 0.68;

    float3 boxRim = lerp(float3(1.0, 0.18, 0.72), float3(0.08, 0.92, 1.0), 0.5 + 0.5 * sin(uv.x * 5.0 + Time * 1.1));
    float _boxIn = 0.0;
    color = applyTextBox(color, scene * 0.88, bgMask, uv, boxRim, _boxIn);

    // Bloom + CRT scanlines
    float2 px = 1.5 / max(Resolution, float2(1.0, 1.0));
    float3 blur = (
        shaderTexture.Sample(samplerState, uv + float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv + float2(0.0, px.y)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(0.0, px.y)).rgb
    ) * 0.25;
    color += blur * 0.22 * TRIPPY_BLOOM_STRENGTH * (1.0 - _boxIn * 0.85);
    color *= 0.94 + 0.06 * sin(uv.y * Resolution.y * 1.5);

    return float4(saturate(color), src.a);
}

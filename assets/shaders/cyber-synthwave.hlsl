#define TRIPPY_TEXT_MODE 0
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
#define TRIPPY_CRT_STRENGTH 0.45
#define TRIPPY_WAVY_TEXT 0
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

float2 applyWavyUv(float2 uv) {
#if TRIPPY_WAVY_TEXT
    uv.x += sin(uv.y * 18.0 + Time * 1.6) * 0.00075;
#endif
    return uv;
}

float4 sampleTerminalCrt(float2 uv) {
    float4 base = shaderTexture.Sample(samplerState, uv);
    if (TRIPPY_CRT_STRENGTH <= 0.001) return base;
    float shift = (1.5 + 0.5 * sin(Time * 2.0)) * TRIPPY_CRT_STRENGTH / max(Resolution.x, 1.0);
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

// Readability modes: 0 = Off (default), 1 = Clean crisp dark drop-shadow behind each letter
float3 applyTextBox(float3 baseColor, float3 scene, float bgMask, float2 uv, float3 themeOutline, out float boxInside) {
    scene *= TRIPPY_BG_INTENSITY;
    boxInside = 0.0;
#if TRIPPY_TEXT_MODE == 1
    float2 px = max(1.0, Scale) / max(Resolution, float2(1.0, 1.0));
    float shadow = 0.0;
    float2 offs[5] = {
        float2(-1.3, 0.0), float2(1.3, 0.0), float2(0.0, -1.3),
        float2(0.0, 1.3), float2(-1.6, -1.6)
    };
    [unroll]
    for (int i = 0; i < 5; i++) {
        float3 s = shaderTexture.Sample(samplerState, uv + offs[i] * px).rgb;
        float dBg = length(s - Background.rgb);
        float sl = dot(s, float3(0.299, 0.587, 0.114));
        shadow = max(shadow, smoothstep(0.07, 0.19, max(dBg * 0.85, sl - 0.11)));
    }
    boxInside = shadow * 0.65;
    return lerp(baseColor + scene * bgMask, float3(0.01, 0.01, 0.015), shadow * bgMask * 0.92);
#else
    return baseColor + scene * bgMask;
#endif
}

float4 main(float4 pos : SV_POSITION, float2 tex : TEXCOORD) : SV_TARGET {
    float2 uv = applyWavyUv(tex);
    float aspect = Resolution.x / max(Resolution.y, 1.0);
    float2 p = float2((uv.x - 0.5) * aspect, 0.5 - uv.y);

    float4 src = sampleTerminalCrt(uv);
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

    color = applyCrtScanlines(color, uv);

    return float4(saturate(color), src.a);
}

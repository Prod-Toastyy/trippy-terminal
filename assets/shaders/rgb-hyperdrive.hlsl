#define TRIPPY_TEXT_MODE 0
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
#define TRIPPY_CRT_STRENGTH 0.45
#define TRIPPY_WAVY_TEXT 1
// RGB Hyperdrive: Full-spectrum neon RGB plasma waves + hyperspace warp star streaks
// + dynamic RGB chromatic split + rainbow prism border.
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

float3 rainbow(float h) {
    float3 k = frac(float3(h, h + 2.0 / 3.0, h + 1.0 / 3.0));
    float3 p = abs(k * 6.0 - 3.0);
    return saturate(p - 1.0);
}

float warpStars(float2 p, float t) {
    float r = length(p);
    float a = atan2(p.y, p.x);
    float sectors = 48.0;
    float sectorId = floor((a + 3.14159265) / 6.2831853 * sectors);
    float sectorFrac = frac((a + 3.14159265) / 6.2831853 * sectors) - 0.5;

    float rnd = hash21(float2(sectorId, 17.3));
    float z = frac(rnd - t * (0.45 + rnd * 0.55));
    float radial = (1.0 - z) * 0.95;

    float dRadial = abs(r - radial);
    float streakLen = 0.03 + (1.0 - z) * 0.14;
    float inStreak = (1.0 - smoothstep(0.0, streakLen, dRadial)) * (1.0 - smoothstep(0.0, 0.16, abs(sectorFrac)));
    float fadeCenter = smoothstep(0.05, 0.24, r);
    return inStreak * fadeCenter * (1.0 - z);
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
    float a = src.a;

    float luma = dot(color, float3(0.299, 0.587, 0.114));
    float bgMask = saturate(1.0 - luma * 3.3);

    // Swirling full-spectrum RGB plasma
    float v1 = sin(p.x * 4.5 + Time * 0.9);
    float v2 = sin(p.y * 5.0 - Time * 0.7);
    float v3 = sin((p.x + p.y) * 3.8 + Time * 0.6);
    float v4 = sin(length(p) * 7.0 - Time * 1.4);
    float plasmaHue = frac((v1 + v2 + v3 + v4) * 0.14 + Time * 0.08);
    float3 plasma = rainbow(plasmaHue) * 0.22;

    // Hyperspace rainbow star streaks (2 layers)
    float s1 = warpStars(p, Time * 0.9);
    float s2 = warpStars(float2(p.x * 1.2, p.y * 1.2), Time * 1.35 + 3.7);
    float3 warpCol = rainbow(frac(atan2(p.y, p.x) / 6.283185 + Time * 0.25)) * (s1 * 0.85 + s2 * 0.55);

    // Animated RGB prism edge glow
    float edgeDist = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y));
    float border = 1.0 - smoothstep(0.0, 0.014, edgeDist);
    float3 borderCol = rainbow(frac((uv.x + uv.y) * 1.2 - Time * 0.35)) * border * 0.58;

    float3 scene = float3(0.02, 0.02, 0.04) + plasma + warpCol + borderCol;
    float3 boxRim = rainbow(frac((uv.x * 0.8 + uv.y * 0.5) - Time * 0.28));
    float _boxIn = 0.0;
    color = applyTextBox(color, scene, bgMask, uv, boxRim, _boxIn);

    // Neon bloom
    float2 px = 1.6 / max(Resolution, float2(1.0, 1.0));
    float3 blur = (
        shaderTexture.Sample(samplerState, uv + float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv + float2(0.0, px.y)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(0.0, px.y)).rgb
    ) * 0.25;
    color += blur * 0.22 * TRIPPY_BLOOM_STRENGTH * (1.0 - _boxIn * 0.85);

    color = applyCrtScanlines(color, uv);

    return float4(saturate(color), a);
}

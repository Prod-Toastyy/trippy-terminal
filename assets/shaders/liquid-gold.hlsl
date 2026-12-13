#define TRIPPY_TEXT_MODE 0
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
#define TRIPPY_CRT_STRENGTH 0.45
#define TRIPPY_WAVY_TEXT 1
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
    float2 uvAspect = float2(uv.x * aspect, uv.y);

    float4 src = sampleTerminalCrt(uv);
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

    color = applyCrtScanlines(color, uv);

    return float4(saturate(color), src.a);
}

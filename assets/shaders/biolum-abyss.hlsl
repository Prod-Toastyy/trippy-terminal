#define TRIPPY_TEXT_MODE 0
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
#define TRIPPY_CRT_STRENGTH 0.45
#define TRIPPY_WAVY_TEXT 1
#define TRIPPY_ANIM_SPEED 1.00
#define TRIPPY_HUE_SHIFT 0.00
#define TRIPPY_SAT_SCALE 1.00
// Bioluminescent Abyss: Deep midnight ocean with soft surface god-rays,
// glowing pulsing cyan/violet jellyfish silhouettes, and rising circular micro-bubbles.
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

// Pulsing bioluminescent jellyfish (smooth dome + trailing undulating tentacles)
float3 jellyfish(float2 p, float2 center, float size, float t, float phase, float3 colA, float3 colB) {
    float pulse = sin(t * 1.6 + phase);
    float2 q = (p - center) / max(size, 0.01);
    q.y -= pulse * 0.14;
    q.x /= (1.0 + pulse * 0.12);

    // Translucent glowing bell dome (q.y >= 0)
    float domeDist = length(float2(q.x * 0.95, max(q.y, 0.0) * 1.15));
    float dome = (q.y >= -0.08) ? exp(-abs(domeDist - 0.55) * 8.0) * 0.9 + (1.0 - smoothstep(0.0, 0.60, domeDist)) * 0.35 : 0.0;
    dome *= smoothstep(-0.14, 0.05, q.y);

    // Undulating glowing tentacles trailing below (q.y < 0)
    float tent = 0.0;
    if (q.y < 0.02 && q.y > -1.75) {
        float ty = -q.y;
        [unroll]
        for (int i = -2; i <= 2; i++) {
            float tx = (float)i * 0.18 + sin(ty * 4.5 - t * 2.2 + phase + (float)i) * (0.06 + ty * 0.08);
            float d = abs(q.x - tx);
            tent += exp(-d * 28.0) * (1.0 - smoothstep(0.3, 1.7, ty)) * 0.36;
        }
    }

    float halo = exp(-length(q) * 1.8) * 0.25;
    float3 col = lerp(colA, colB, 0.5 + 0.5 * sin(t * 0.9 + phase + q.y * 2.0));
    return col * (dome + tent + halo);
}

// Rising smooth circular micro-bubbles & bioluminescent plankton
float bubbleLayer(float2 uvAspect, float scale, float speed, float t, float seed) {
    float2 st = uvAspect * scale;
    st.y += t * speed;
    st.x += sin(st.y * 0.7 + t * 1.1 + seed) * 0.28;
    float2 id = floor(st);
    float2 gv = frac(st) - 0.5;
    float rnd = hash21(id + seed);
    if (rnd < 0.78) return 0.0;
    float2 off = (float2(hash21(id + seed + 3.7), hash21(id + seed + 11.3)) - 0.5) * 0.48;
    float d = length(gv - off);
    float tw = 0.55 + 0.45 * sin(t * 2.6 + rnd * 40.0);
    return (exp(-d * d * 260.0) + exp(-d * 18.0) * 0.26) * tw;
}

float2 applyWavyUv(float2 uv) {
#if TRIPPY_WAVY_TEXT
    uv.x += sin(uv.y * 18.0 + Time * TRIPPY_ANIM_SPEED * 1.6) * 0.00075;
#endif
    return uv;
}

float4 sampleTerminalCrt(float2 uv) {
    float4 base = shaderTexture.Sample(samplerState, uv);
    if (TRIPPY_CRT_STRENGTH <= 0.001) return base;
    float shift = (1.5 + 0.5 * sin(Time * TRIPPY_ANIM_SPEED * 2.0)) * TRIPPY_CRT_STRENGTH / max(Resolution.x, 1.0);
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

float3 shiftThemeColor(float3 c, float hueTurns, float satScale) {
    if (abs(hueTurns) > 0.001) {
        float ang = hueTurns * 6.2831853;
        float cs = cos(ang);
        float sn = sin(ang);
        float3 k = float3(0.57735027, 0.57735027, 0.57735027);
        c = c * cs + cross(k, c) * sn + k * dot(k, c) * (1.0 - cs);
    }
    if (abs(satScale - 1.0) > 0.001) {
        float gray = dot(c, float3(0.299, 0.587, 0.114));
        c = lerp(float3(gray, gray, gray), c, satScale);
    }
    return saturate(c);
}

float3 applyTextBox(float3 baseColor, float3 scene, float bgMask, float2 uv, float3 themeOutline, out float boxInside) {
    scene = shiftThemeColor(scene, TRIPPY_HUE_SHIFT, TRIPPY_SAT_SCALE) * TRIPPY_BG_INTENSITY;
    boxInside = 0.0;
#if TRIPPY_TEXT_MODE == 1
    float3 cRaw = shaderTexture.SampleLevel(samplerState, uv, 0).rgb;
    float isOwnBg = 1.0 - smoothstep(0.03, 0.09, length(cRaw - Background.rgb));
    float shadow = 0.0;
    if (isOwnBg > 0.01) {
        float bgL = dot(Background.rgb, float3(0.299, 0.587, 0.114));
        float2 px = max(1.0, Scale) / max(Resolution, float2(1.0, 1.0));
        float2 dirs[5] = { float2(-1.0, 0.0), float2(1.0, 0.0), float2(0.0, -1.0), float2(0.0, 1.0), float2(-1.0, -1.0) };
        [unroll]
        for (int i = 0; i < 5; i++) {
            float3 s = shaderTexture.SampleLevel(samplerState, uv + dirs[i] * 1.25 * px, 0).rgb;
            shadow = max(shadow, smoothstep(bgL + 0.12, bgL + 0.28, dot(s, float3(0.299, 0.587, 0.114))));
        }
        shadow *= isOwnBg;
    }
    boxInside = shadow * 0.65;
    return lerp(baseColor + scene * bgMask, float3(0.01, 0.01, 0.015), shadow * bgMask * 0.90);
#else
    return baseColor + scene * bgMask;
#endif
}

float4 main(float4 pos : SV_POSITION, float2 tex : TEXCOORD) : SV_TARGET {
    float t = Time * TRIPPY_ANIM_SPEED;
    float2 uv = applyWavyUv(tex);
    float aspect = Resolution.x / max(Resolution.y, 1.0);
    float2 uvAspect = float2(uv.x * aspect, uv.y);
    float2 p = float2((uv.x - 0.5) * aspect, 0.5 - uv.y);

    float4 src = sampleTerminalCrt(uv);
    float3 color = src.rgb;
    float luma = dot(color, float3(0.299, 0.587, 0.114));
    float bgMask = saturate(1.0 - luma * 3.3);

    // Deep abyss gradient
    float3 scene = lerp(float3(0.012, 0.052, 0.095), float3(0.005, 0.012, 0.032), pow(max(uv.y, 0.0001), 0.85));

    // Faint shimmering surface god-rays descending from above
    float rayAngle = uv.x * 7.5 + uv.y * 2.2;
    float rays = pow(max(0.5 + 0.5 * sin(rayAngle + sin(t * 0.35 + uv.x * 3.0) * 1.2), 0.0001), 4.0)
               * (0.6 + 0.4 * noise2D(float2(uv.x * 5.0 + t * 0.12, uv.y * 2.0)));
    scene += float3(0.04, 0.34, 0.48) * rays * (1.0 - smoothstep(0.0, 0.72, uv.y)) * 0.36;

    // 3 gracefully drifting bioluminescent jellyfish
    float2 j1 = float2(-0.32 * aspect + sin(t * 0.18) * 0.08, 0.06 + sin(t * 0.26) * 0.08);
    float2 j2 = float2( 0.28 * aspect + cos(t * 0.15) * 0.09, 0.14 + cos(t * 0.22) * 0.07);
    float2 j3 = float2( 0.04 * aspect + sin(t * 0.12 + 2.0) * 0.10, -0.14 + sin(t * 0.20 + 1.1) * 0.06);

    scene += jellyfish(p, j1, 0.14, t, 0.0, float3(0.08, 0.92, 0.88), float3(0.48, 0.24, 1.00)) * 0.58;
    scene += jellyfish(p, j2, 0.11, t, 2.2, float3(0.34, 0.62, 1.00), float3(0.82, 0.28, 0.96)) * 0.48;
    scene += jellyfish(p, j3, 0.085, t, 4.4, float3(0.10, 0.96, 0.72), float3(0.12, 0.52, 0.96)) * 0.40;

    // Rising bioluminescent plankton & bubbles
    float bub = bubbleLayer(uvAspect, 11.0, 0.055, t, 4.1) * 0.62
              + bubbleLayer(uvAspect + 2.3, 18.0, 0.085, t + 4.0, 19.7) * 0.44;
    scene += float3(0.32, 0.94, 0.96) * saturate(bub) * 0.65;

    float _boxIn = 0.0;
    color = applyTextBox(color, scene, bgMask, uv, float3(0.16, 0.94, 0.82), _boxIn);

    float2 px = 1.5 / max(Resolution, float2(1.0, 1.0));
    float3 blur = (
        shaderTexture.Sample(samplerState, uv + float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv + float2(0.0, px.y)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(0.0, px.y)).rgb
    ) * 0.25;
    color += blur * float3(0.80, 0.96, 1.0) * 0.20 * TRIPPY_BLOOM_STRENGTH * (1.0 - _boxIn * 0.85);
    color = applyCrtScanlines(color, uv);
    return float4(saturate(color), src.a);
}

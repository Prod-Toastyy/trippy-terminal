#define TRIPPY_TEXT_MODE 0
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
#define TRIPPY_CRT_STRENGTH 0.45
#define TRIPPY_WAVY_TEXT 0
#define TRIPPY_ANIM_SPEED 1.00
#define TRIPPY_HUE_SHIFT 0.00
#define TRIPPY_SAT_SCALE 1.00
// Midnight Lightning Storm: Rolling dark thunderclouds over a misty twilight horizon
// with occasional realistic jagged lightning bolts & illuminated storm-cloud glow.
Texture2D shaderTexture;
SamplerState samplerState;

cbuffer PixelShaderSettings {
    float  Time;
    float  Scale;
    float2 Resolution;
    float4 Background;
};

float hash11(float p) {
    p = frac(p * 0.1031);
    p *= p + 33.33;
    p *= p + p;
    return frac(p);
}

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
        p = p * 2.04 + float2(3.1, 7.3);
        a *= 0.5;
    }
    return v;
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

    float4 src = sampleTerminalCrt(uv);
    float3 color = src.rgb;
    float luma = dot(color, float3(0.299, 0.587, 0.114));
    float bgMask = saturate(1.0 - luma * 3.3);

    // Rolling storm clouds
    float c1 = fbm(float2(uvAspect.x * 1.8 + t * 0.045, uvAspect.y * 2.4));
    float c2 = fbm(float2(uvAspect.x * 3.4 + t * 0.085, uvAspect.y * 3.8 + 4.1));
    float clouds = smoothstep(0.25, 0.85, c1 * 0.62 + c2 * 0.38);

    float3 scene = lerp(float3(0.018, 0.024, 0.044), float3(0.055, 0.072, 0.118), clouds * (1.0 - uv.y * 0.45));

    // Periodic lightning strike event (every ~5.5s, quick double-flash decay)
    float cycle = 5.5;
    float strikeId = floor(t / cycle);
    float lt = fmod(t, cycle);
    float flashEnv = exp(-lt * 8.5) * 0.85 + exp(-abs(lt - 0.16) * 28.0) * 0.65;
    float boltX = 0.18 + hash11(strikeId * 7.3 + 2.1) * 0.64;

    if (flashEnv > 0.01) {
        // Jagged vertical lightning bolt path
        float jag = (fbm(float2(uv.y * 12.0 + strikeId * 5.7, strikeId * 1.3)) - 0.5) * 0.14
                  + (noise2D(float2(uv.y * 34.0, strikeId * 9.1)) - 0.5) * 0.035;
        float distBolt = abs(uv.x - (boltX + jag));
        float bolt = exp(-distBolt * 170.0) * smoothstep(0.02, 0.14, uv.y) * (1.0 - smoothstep(0.75, 0.92, uv.y));
        float boltGlow = exp(-distBolt * 18.0) * 0.35;

        // Cloud sheet-lightning illumination centered near strike origin
        float sheet = exp(-length((uv - float2(boltX, 0.25)) * float2(1.4, 2.2)) * 2.8) * clouds;
        scene += float3(0.55, 0.76, 1.00) * (sheet * 0.65 + boltGlow * 0.55) * flashEnv;
        scene += float3(0.92, 0.96, 1.00) * bolt * flashEnv * 1.35;
    }

    // Subtle rain mist near bottom horizon
    float mist = smoothstep(0.70, 1.0, uv.y);
    scene = lerp(scene, float3(0.028, 0.038, 0.068), mist * 0.45);

    float _boxIn = 0.0;
    color = applyTextBox(color, scene, bgMask, uv, float3(0.54, 0.72, 1.00), _boxIn);

    float2 px = 1.5 / max(Resolution, float2(1.0, 1.0));
    float3 blur = (
        shaderTexture.Sample(samplerState, uv + float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv + float2(0.0, px.y)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(0.0, px.y)).rgb
    ) * 0.25;
    color += blur * float3(0.84, 0.92, 1.0) * 0.20 * TRIPPY_BLOOM_STRENGTH * (1.0 - _boxIn * 0.85);
    color = applyCrtScanlines(color, uv);
    return float4(saturate(color), src.a);
}

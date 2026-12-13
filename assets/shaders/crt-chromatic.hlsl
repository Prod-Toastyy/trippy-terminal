#define TRIPPY_TEXT_BOXES 1
Texture2D shaderTexture;
SamplerState samplerState;

cbuffer PixelShaderSettings {
    float  Time;
    float  Scale;
    float2 Resolution;
    float4 Background;
};

#if TRIPPY_TEXT_BOXES
float3 applyTextBox(float3 scene, float2 uv, float3 borderCol) {
    float2 stepPx = float2(7.5, 6.0) * max(1.0, Scale) / max(Resolution, float2(1.0, 1.0));
    float m = 0.0;
    [unroll]
    for (int iy = -2; iy <= 2; iy++) {
        [unroll]
        for (int ix = -2; ix <= 2; ix++) {
            if (!(abs(ix) == 2 && abs(iy) == 2)) {
                float2 off = float2((float)ix, (float)iy);
                float3 s = shaderTexture.Sample(samplerState, uv + off * stepPx).rgb;
                float dBg = length(s - Background.rgb);
                float sl = dot(s, float3(0.299, 0.587, 0.114));
                float hit = smoothstep(0.07, 0.20, max(dBg * 0.85, sl - 0.11));
                float w = saturate(1.0 - length(off * 0.48) * 0.92);
                m = max(m, hit * w);
            }
        }
    }
    float boxFill = smoothstep(0.16, 0.46, m);
    float boxBorder = smoothstep(0.05, 0.20, m) * (1.0 - smoothstep(0.26, 0.50, m));
    return scene * lerp(1.0, 0.16, boxFill) + borderCol * boxBorder * 0.50;
}
#endif

float4 main(float4 pos : SV_POSITION, float2 tex : TEXCOORD) : SV_TARGET {
    float2 uv = tex;
    uv.x += sin(uv.y * 18.0 + Time * 1.6) * 0.0006;

    // Chromatic aberration (RGB split)
    float shift = (1.2 + 0.5 * sin(Time * 2.0)) / Resolution.x;
    float r = shaderTexture.Sample(samplerState, uv + float2(shift, 0.0)).r;
    float g = shaderTexture.Sample(samplerState, uv).g;
    float b = shaderTexture.Sample(samplerState, uv - float2(shift, 0.0)).b;
    float a = shaderTexture.Sample(samplerState, uv).a;

    float3 color = float3(r, g, b);

    // Live animated neon aurora waves behind dark background pixels
    float w1 = sin(uv.x * 3.5 + Time * 0.55 + sin(uv.y * 2.5 - Time * 0.35));
    float w2 = cos(uv.y * 4.0 - Time * 0.45 + cos(uv.x * 3.0 + Time * 0.25));
    float wave = 0.5 + 0.5 * sin((w1 + w2) * 1.8);

    float3 colPurple = float3(0.22, 0.02, 0.34);
    float3 colCyan   = float3(0.00, 0.26, 0.32);
    float3 colPink   = float3(0.32, 0.02, 0.22);

    float3 aurora = lerp(colPurple, colCyan, wave);
    aurora = lerp(aurora, colPink, 0.5 + 0.5 * sin(uv.x * 2.2 - Time * 0.4));

    float luma = dot(color, float3(0.299, 0.587, 0.114));
    float bgMask = saturate(1.0 - luma * 3.5);
    float3 bgScene = aurora * 0.65;
#if TRIPPY_TEXT_BOXES
    float3 boxRim = lerp(float3(0.76, 0.28, 1.0), float3(0.08, 0.92, 1.0), 0.5 + 0.5 * sin(uv.x * 5.0 + Time * 1.2));
    bgScene = applyTextBox(bgScene, uv, boxRim);
#endif
    color += bgScene * bgMask;

    // Soft phosphor bloom
    float2 px = 1.5 / Resolution;
    float3 blur = (
        shaderTexture.Sample(samplerState, uv + float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv + float2(0.0, px.y)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(0.0, px.y)).rgb
    ) * 0.25;
    color += blur * 0.22;

    // Subtle CRT scanlines
    float scanline = 0.94 + 0.06 * sin(uv.y * Resolution.y * 1.5);
    color *= scanline;

    return float4(color, a);
}

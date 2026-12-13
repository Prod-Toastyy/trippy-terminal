Texture2D shaderTexture;
SamplerState samplerState;

cbuffer PixelShaderSettings {
    float  Time;
    float  Scale;
    float2 Resolution;
    float4 Background;
};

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
    color += aurora * bgMask * 0.65;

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

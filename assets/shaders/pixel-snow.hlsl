// Pixel snow: chunky square flakes in three depths falling behind the text,
// over a deep blue night tint. Keeps the RGB split, bloom and scanlines.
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

// One layer of falling flakes. Returns brightness 0..1 at pixel p.
// cell: grid cell size in px, flake: flake size in px, speed: px/sec,
// density: fraction of cells holding a flake, seed: offsets the layer.
float snowLayer(float2 p, float cell, float flake, float speed, float density, float seed) {
    float2 q = p;
    q.y -= Time * speed;
    float row = floor(q.y / cell);
    // Each row sways sideways on its own phase.
    q.x += sin(Time * 0.7 + row * 1.37 + seed) * cell * 0.35 + seed * 97.0;
    float2 id = floor(q / cell);
    float2 f = q - id * cell;
    id += seed;
    if (hash21(id) > density) return 0.0;
    float2 off = float2(hash21(id + 1.7), hash21(id + 8.3)) * (cell - flake);
    float2 d = f - off;
    if (d.x < 0.0 || d.y < 0.0 || d.x >= flake || d.y >= flake) return 0.0;
    // Gentle twinkle per flake.
    return 0.65 + 0.35 * sin(Time * 2.0 + hash21(id + 3.1) * 6.283);
}

float4 main(float4 pos : SV_POSITION, float2 tex : TEXCOORD) : SV_TARGET {
    float2 uv = tex;

    // Chromatic aberration (RGB split)
    float shift = (1.2 + 0.5 * sin(Time * 2.0)) / Resolution.x;
    float r = shaderTexture.Sample(samplerState, uv + float2(shift, 0.0)).r;
    float g = shaderTexture.Sample(samplerState, uv).g;
    float b = shaderTexture.Sample(samplerState, uv - float2(shift, 0.0)).b;
    float a = shaderTexture.Sample(samplerState, uv).a;
    float3 color = float3(r, g, b);

    // Only paint behind dark (background) pixels so text stays readable.
    float luma = dot(color, float3(0.299, 0.587, 0.114));
    float bgMask = saturate(1.0 - luma * 3.5);

    // Night sky tint: near-black navy at the top, deeper blue at the bottom.
    float3 skyTop = float3(0.00, 0.00, 0.03);
    float3 skyBot = float3(0.02, 0.04, 0.16);
    color += lerp(skyTop, skyBot, uv.y) * bgMask * 0.8;

    // Snap to 2px blocks for a retro pixel look.
    float px = max(1.0, Scale) * 2.0;
    float2 p = floor(pos.xy / px) * px;

    float far  = snowLayer(p, 26.0, 2.0,  22.0, 0.30, 11.0);
    float mid  = snowLayer(p, 48.0, 4.0,  40.0, 0.22, 37.0);
    float near = snowLayer(p, 90.0, 6.0,  70.0, 0.16, 73.0);
    float3 snow = far * float3(0.45, 0.52, 0.85) * 0.6
                + mid * float3(0.75, 0.80, 1.00) * 0.8
                + near * float3(1.00, 1.00, 1.00);
    color += snow * bgMask;

    // Soft phosphor bloom
    float2 bpx = 1.5 / Resolution;
    float3 blur = (
        shaderTexture.Sample(samplerState, uv + float2(bpx.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(bpx.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv + float2(0.0, bpx.y)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(0.0, bpx.y)).rgb
    ) * 0.25;
    color += blur * 0.22;

    // Subtle CRT scanlines
    float scanline = 0.94 + 0.06 * sin(uv.y * Resolution.y * 1.5);
    color *= scanline;

    return float4(color, a);
}

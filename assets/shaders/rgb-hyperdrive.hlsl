#define TRIPPY_TEXT_BOXES 1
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
    return scene * lerp(1.0, 0.14, boxFill) + borderCol * boxBorder * 0.55;
}
#endif

float4 main(float4 pos : SV_POSITION, float2 tex : TEXCOORD) : SV_TARGET {
    float2 uv = tex;
    float aspect = Resolution.x / max(Resolution.y, 1.0);
    float2 p = float2((uv.x - 0.5) * aspect, 0.5 - uv.y);

    // Chromatic RGB split
    float shift = (1.6 + 0.7 * sin(Time * 2.6)) / max(Resolution.x, 1.0);
    float r = shaderTexture.Sample(samplerState, uv + float2(shift, 0.0)).r;
    float g = shaderTexture.Sample(samplerState, uv).g;
    float b = shaderTexture.Sample(samplerState, uv - float2(shift, 0.0)).b;
    float a = shaderTexture.Sample(samplerState, uv).a;
    float3 color = float3(r, g, b);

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
#if TRIPPY_TEXT_BOXES
    float3 boxRim = rainbow(frac((uv.x * 0.8 + uv.y * 0.5) - Time * 0.28));
    scene = applyTextBox(scene, uv, boxRim);
#endif
    color += scene * bgMask;

    // Neon bloom
    float2 px = 1.6 / max(Resolution, float2(1.0, 1.0));
    float3 blur = (
        shaderTexture.Sample(samplerState, uv + float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv + float2(0.0, px.y)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(0.0, px.y)).rgb
    ) * 0.25;
    color += blur * 0.22;

    return float4(saturate(color), a);
}

#define TRIPPY_TEXT_MODE 3
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
// Cosmic Black Hole: Gargantua-style swirling relativistic accretion disk,
// photon ring around a dark event horizon, deep-space starfield, and cosmic nebula.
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
        p = p * 2.04 + float2(4.1, 2.7);
        a *= 0.5;
    }
    return v;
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

    float r = length(p);
    float ang = atan2(p.y, p.x);

    // Gravitational light-bending warp for background stars & nebula
    float bend = 0.025 / max(r * r + 0.015, 0.015);
    float2 warpedUv = uv + normalize(p + 0.0001) * bend * 0.04;

    // Deep cosmic nebula
    float neb1 = fbm(warpedUv * 3.2 + float2(Time * 0.03, -Time * 0.02));
    float neb2 = fbm(warpedUv * 5.8 - float2(Time * 0.02, Time * 0.04));
    float3 scene = float3(0.01, 0.012, 0.03)
                 + float3(0.14, 0.04, 0.26) * pow(max(neb1, 0.0001), 2.2) * 0.65
                 + float3(0.03, 0.12, 0.28) * pow(max(neb2, 0.0001), 2.5) * 0.55;

    // Twinkling gravitationally-lensed stars
    float2 starCell = floor(warpedUv * float2(110.0, 68.0));
    float sr = hash21(starCell + 8.1);
    if (sr > 0.968 && r > 0.14) {
        float tw = 0.45 + 0.55 * sin(Time * 3.0 + sr * 50.0);
        float3 sCol = lerp(float3(0.72, 0.85, 1.0), float3(1.0, 0.86, 0.72), frac(sr * 17.0));
        scene += sCol * tw * 0.70;
    }

    // Tilted swirling accretion disk (Gargantua style)
    float2 diskP = float2(p.x, p.y * 3.2);
    float dr = length(diskP);
    float dAng = atan2(diskP.y, diskP.x);
    float swirl = fbm(float2(dr * 11.0 - Time * 0.5, dAng * 2.5 + Time * 1.4 + 1.8 / max(dr, 0.12)));

    float diskBand = exp(-abs(dr - 0.26) * 9.5) * smoothstep(0.11, 0.16, dr);
    float doppler = 0.72 + 0.42 * cos(dAng + 0.6); // relativistic Doppler beaming (one side brighter!)
    float3 diskCol = lerp(float3(0.95, 0.28, 0.06), float3(1.00, 0.82, 0.42), saturate(swirl * 1.35));
    diskCol = lerp(diskCol, float3(0.65, 0.78, 1.00), saturate((doppler - 0.95) * 1.5));
    scene += diskCol * diskBand * (0.55 + 0.75 * swirl) * doppler * 0.95;

    // Gravitationally lensed upper/lower Einstein ring & bright photon sphere
    float photonRing = exp(-abs(r - 0.138) * 58.0);
    float outerHalo  = exp(-abs(r - 0.145) * 14.0);
    float ringSwirl  = 0.75 + 0.25 * sin(ang * 5.0 - Time * 2.2);
    scene += float3(1.00, 0.76, 0.40) * photonRing * ringSwirl * 1.15;
    scene += float3(0.92, 0.38, 0.12) * outerHalo * 0.45;

    // Event horizon black shadow (only masked where disk isn't crossing in front!)
    float horizon = 1.0 - smoothstep(0.118, 0.134, r);
    float frontDisk = smoothstep(-0.02, 0.03, -p.y) * diskBand * 0.85;
    scene = lerp(scene, float3(0.0, 0.0, 0.0), horizon * (1.0 - frontDisk));

    float3 boxRim = lerp(float3(1.0, 0.72, 0.34), float3(0.55, 0.72, 1.0), 0.5 + 0.5 * sin(uv.x * 5.0 - Time * 1.1));
    float _boxIn = 0.0;
    color = applyTextBox(color, scene * 0.92, bgMask, uv, boxRim, _boxIn);

    // Cosmic bloom
    float2 px = 1.5 / max(Resolution, float2(1.0, 1.0));
    float3 blur = (
        shaderTexture.Sample(samplerState, uv + float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv + float2(0.0, px.y)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(0.0, px.y)).rgb
    ) * 0.25;
    color += blur * 0.22 * TRIPPY_BLOOM_STRENGTH * (1.0 - _boxIn * 0.85);

    return float4(saturate(color), src.a);
}

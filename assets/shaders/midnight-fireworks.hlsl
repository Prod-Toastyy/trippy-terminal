#define TRIPPY_TEXT_MODE 3
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
// Midnight Fireworks: Staggered launching rockets bursting into radial sparkling
// multi-color fireworks with gravity droop, twinkling glitter, and twilight glow.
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

float2 hash12(float p) {
    float3 p3 = frac(float3(p, p, p) * float3(0.1031, 0.1030, 0.0973));
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.xx + p3.yz) * p3.zy);
}

float3 hsv2rgb(float h, float s, float v) {
    float3 k = frac(float3(h, h + 2.0 / 3.0, h + 1.0 / 3.0));
    float3 p = abs(k * 6.0 - 3.0);
    return v * lerp(float3(1.0, 1.0, 1.0), saturate(p - 1.0), s);
}

float3 fireworkBurst(float2 p, float t, float seed) {
    float cycle = 3.2 + hash11(seed * 7.1) * 1.1;
    float localT = fmod(t + seed * 1.73, cycle);
    float burstId = floor((t + seed * 1.73) / cycle) + seed * 13.7;

    float2 rnd = hash12(burstId);
    float2 center = float2((rnd.x - 0.5) * 1.15, 0.02 + rnd.y * 0.34);

    float launchDur = 0.65;
    float3 col = float3(0.0, 0.0, 0.0);
    float hue = frac(hash11(burstId * 3.17) + seed * 0.27);
    float3 baseCol = hsv2rgb(hue, 0.88, 1.0);
    float3 accentCol = hsv2rgb(frac(hue + 0.14), 0.75, 1.0);

    if (localT < launchDur) {
        // Rising rocket trail
        float lt = localT / launchDur;
        float2 rocketPos = lerp(float2(center.x * 0.9, -0.52), center, 1.0 - (1.0 - lt) * (1.0 - lt));
        float d = length(p - rocketPos);
        float head = exp(-d * 75.0);
        float trail = 0.0;
        if (p.y < rocketPos.y && p.y > rocketPos.y - 0.16) {
            float dx = abs(p.x - rocketPos.x);
            float ty = (rocketPos.y - p.y) / 0.16;
            trail = exp(-dx * 120.0) * (1.0 - ty) * 0.7;
        }
        col += float3(1.0, 0.86, 0.55) * (head + trail);
    } else {
        // Radial explosion with gravity droop & glittering sparks
        float bt = (localT - launchDur) / (cycle - launchDur);
        float fade = pow(max(1.0 - bt, 0.0001), 1.65);

        // Initial flash halo
        float flash = exp(-bt * 11.0) * exp(-length(p - center) * 6.5);
        col += lerp(float3(1.0, 0.95, 0.82), baseCol, 0.45) * flash * 1.1;

        float gravity = 0.22 * bt * bt;
        float expand = 0.32 * (1.0 - exp(-bt * 4.2));

        for (int i = 0; i < 28; i++) {
            float fi = (float)i;
            float ang = (fi / 28.0) * 6.283185 + hash11(burstId + fi * 1.31) * 0.22;
            float spd = 0.45 + 0.55 * hash11(burstId * 2.1 + fi * 3.7);
            float2 dir = float2(cos(ang), sin(ang));
            float2 sparkPos = center + dir * expand * spd - float2(0.0, gravity);
            float2 prevPos  = center + dir * expand * spd * 0.84 - float2(0.0, gravity * 0.78);

            // Spark dot + short streak tail
            float2 pa = p - prevPos;
            float2 ba = sparkPos - prevPos;
            float h = saturate(dot(pa, ba) / max(dot(ba, ba), 0.00001));
            float dSeg = length(pa - ba * h);
            float dHead = length(p - sparkPos);

            float sparkle = 0.55 + 0.45 * sin(t * 24.0 + fi * 9.3 + burstId * 5.0);
            float streak = exp(-dSeg * 145.0) * (0.35 + 0.65 * h);
            float dotGlow = exp(-dHead * 95.0);

            float3 sCol = lerp(baseCol, accentCol, frac(fi * 0.37));
            sCol = lerp(sCol, float3(1.0, 0.97, 0.88), dotGlow * 0.6);
            col += sCol * (streak * 0.45 + dotGlow * 0.85) * fade * sparkle;
        }
    }

    return col;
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

    // Midnight sky with soft horizon glow
    float3 scene = lerp(float3(0.012, 0.016, 0.045), float3(0.04, 0.025, 0.08), uv.y);

    // Subtle twinkling background stars
    float2 starCell = floor(uv * float2(90.0, 55.0));
    float sr = hash11(starCell.x * 19.1 + starCell.y * 73.7);
    if (sr > 0.975 && uv.y < 0.75) {
        float tw = 0.4 + 0.6 * sin(Time * 3.5 + sr * 50.0);
        scene += float3(0.75, 0.84, 1.0) * tw * 0.35;
    }

    // 4 staggered fireworks bursts
    scene += fireworkBurst(p, Time, 1.0) * 0.82;
    scene += fireworkBurst(p, Time, 2.7) * 0.82;
    scene += fireworkBurst(p, Time, 4.9) * 0.82;
    scene += fireworkBurst(p, Time, 7.3) * 0.78;

    float3 boxRim = hsv2rgb(frac(uv.x * 0.45 + Time * 0.12), 0.75, 1.0);
    float _boxIn = 0.0;
    color = applyTextBox(color, scene, bgMask, uv, boxRim, _boxIn);

    // Soft bloom
    float2 px = 1.5 / max(Resolution, float2(1.0, 1.0));
    float3 blur = (
        shaderTexture.Sample(samplerState, uv + float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv + float2(0.0, px.y)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(0.0, px.y)).rgb
    ) * 0.25;
    color += blur * 0.20 * TRIPPY_BLOOM_STRENGTH * (1.0 - _boxIn * 0.85);

    return float4(saturate(color), src.a);
}

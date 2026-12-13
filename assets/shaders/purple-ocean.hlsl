#define TRIPPY_TEXT_MODE 0
#define TRIPPY_BG_INTENSITY 0.85
#define TRIPPY_BLOOM_STRENGTH 0.70
#define TRIPPY_CRT_STRENGTH 0.45
#define TRIPPY_WAVY_TEXT 1
#define TRIPPY_ANIM_SPEED 1.00
#define TRIPPY_HUE_SHIFT 0.00
#define TRIPPY_SAT_SCALE 1.00
// Purple Ocean Waves (Rebuilt 3D): True 3D perspective moonlit violet ocean with undulating
// directional swells, Fresnel twilight reflections, liquid silver-lavender moonlight shimmer,
// drifting clouds, glowing lavender moon, and pinpoint circular stars.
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
        p = p * 2.04 + float2(3.3, 6.1);
        a *= 0.5;
    }
    return v;
}

// Smooth pinpoint circular starfield (zero squares!)
float3 smoothStarLayer(float2 uvAspect, float gridScale, float density, float t, float seed) {
    float2 st = uvAspect * gridScale;
    float2 id = floor(st);
    float2 gv = frac(st) - 0.5;
    float rnd = hash21(id + seed);
    if (rnd < density) return float3(0.0, 0.0, 0.0);

    float2 off = (float2(hash21(id + seed + 13.1), hash21(id + seed + 47.7)) - 0.5) * 0.62;
    float d = length(gv - off);
    float size = lerp(0.024, 0.052, frac(rnd * 29.3));
    float core = exp(-d * d / (size * size * 0.25));
    float halo = exp(-d / (size * 1.45)) * 0.26;
    float tw = 0.55 + 0.45 * sin(t * (1.7 + frac(rnd * 7.1) * 2.1) + rnd * 62.8);
    float3 starCol = lerp(float3(0.84, 0.78, 1.0), float3(1.0, 0.90, 0.98), frac(rnd * 17.3));
    return starCol * (core + halo) * tw;
}

// 3D ocean surface heightfield (layered directional swells + fine organic ripples)
float oceanHeight(float2 wp, float t) {
    float h = 0.0;
    h += sin(wp.x * 1.35 + wp.y * 0.95 + t * 1.10) * 0.34;
    h += sin(wp.x * -1.85 + wp.y * 1.55 + t * 1.45) * 0.24;
    h += sin(wp.x * 2.90 + wp.y * 2.40 - t * 1.85) * 0.15;
    h += (noise2D(wp * 1.8 + float2(t * 0.45, -t * 0.65)) - 0.5) * 0.38;
    h += (noise2D(wp * 4.2 + float2(-t * 0.70, t * 0.90)) - 0.5) * 0.18;
    return h;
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

// Readability modes: 0 = Off, 1 = Smart text-only drop-shadow (skips CLI dividers, pixel-art & TUI panels)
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
        float2 dirs[5] = {
            float2(-1.0, 0.0), float2(1.0, 0.0), float2(0.0, -1.0),
            float2(0.0, 1.0), float2(-1.0, -1.0)
        };
        float dists[5] = { 1.25, 1.25, 1.25, 1.25, 1.25 };

        [unroll]
        for (int i = 0; i < 5; i++) {
            float2 d = dirs[i];
            float2 p1 = uv + d * dists[i] * px;
            float3 s = shaderTexture.SampleLevel(samplerState, p1, 0).rgb;
            float sl = dot(s, float3(0.299, 0.587, 0.114));
            float ink = smoothstep(bgL + 0.12, bgL + 0.28, sl);
            if (ink > 0.01) {
                float2 dn = normalize(d);
                float2 perp = float2(-dn.y, dn.x);
                float3 bA = shaderTexture.SampleLevel(samplerState, p1 + dn * 3.2 * px, 0).rgb;
                float3 bB = shaderTexture.SampleLevel(samplerState, p1 + dn * 6.2 * px, 0).rgb;
                float3 bC = shaderTexture.SampleLevel(samplerState, p1 + (dn * 3.2 + perp * 3.0) * px, 0).rgb;
                float3 bD = shaderTexture.SampleLevel(samplerState, p1 + (dn * 3.2 - perp * 3.0) * px, 0).rgb;
                float fA = smoothstep(0.04, 0.12, max(length(bA - Background.rgb), dot(bA, float3(0.299, 0.587, 0.114)) - bgL));
                float fB = smoothstep(0.04, 0.12, max(length(bB - Background.rgb), dot(bB, float3(0.299, 0.587, 0.114)) - bgL));
                float fC = smoothstep(0.04, 0.12, max(length(bC - Background.rgb), dot(bC, float3(0.299, 0.587, 0.114)) - bgL));
                float fD = smoothstep(0.04, 0.12, max(length(bD - Background.rgb), dot(bD, float3(0.299, 0.587, 0.114)) - bgL));
                float isSolid = fA * fB * fC * fD;
                shadow = max(shadow, ink * (1.0 - isSolid));
            }
        }

        if (shadow > 0.01) {
            float hRule = 0.0;
            float rOffs[2] = { -1.25, 1.25 };
            [unroll]
            for (int r = 0; r < 2; r++) {
                float2 rp = uv + float2(0.0, rOffs[r] * px.y);
                float3 hl1 = shaderTexture.SampleLevel(samplerState, rp + float2(-8.0 * px.x, 0.0), 0).rgb;
                float3 hl2 = shaderTexture.SampleLevel(samplerState, rp + float2(-16.0 * px.x, 0.0), 0).rgb;
                float3 hl3 = shaderTexture.SampleLevel(samplerState, rp + float2(-24.0 * px.x, 0.0), 0).rgb;
                float3 hr1 = shaderTexture.SampleLevel(samplerState, rp + float2(8.0 * px.x, 0.0), 0).rgb;
                float3 hr2 = shaderTexture.SampleLevel(samplerState, rp + float2(16.0 * px.x, 0.0), 0).rgb;
                float3 hr3 = shaderTexture.SampleLevel(samplerState, rp + float2(24.0 * px.x, 0.0), 0).rgb;
                float ml = min(min(length(hl1 - Background.rgb), length(hl2 - Background.rgb)), length(hl3 - Background.rgb));
                float mr = min(min(length(hr1 - Background.rgb), length(hr2 - Background.rgb)), length(hr3 - Background.rgb));
                float both = smoothstep(0.07, 0.16, min(ml, mr));
                float3 hl4 = shaderTexture.SampleLevel(samplerState, rp + float2(-32.0 * px.x, 0.0), 0).rgb;
                float3 hr4 = shaderTexture.SampleLevel(samplerState, rp + float2(32.0 * px.x, 0.0), 0).rgb;
                float oneSide = smoothstep(0.07, 0.16, max(min(ml, length(hl4 - Background.rgb)), min(mr, length(hr4 - Background.rgb))));
                hRule = max(hRule, max(both, oneSide));
            }

            float vRule = 0.0;
            [unroll]
            for (int c = 0; c < 2; c++) {
                float2 cp = uv + float2(rOffs[c] * px.x, 0.0);
                float3 vu1 = shaderTexture.SampleLevel(samplerState, cp + float2(0.0, -9.0 * px.y), 0).rgb;
                float3 vu2 = shaderTexture.SampleLevel(samplerState, cp + float2(0.0, -18.0 * px.y), 0).rgb;
                float3 vu3 = shaderTexture.SampleLevel(samplerState, cp + float2(0.0, -27.0 * px.y), 0).rgb;
                float3 vd1 = shaderTexture.SampleLevel(samplerState, cp + float2(0.0, 9.0 * px.y), 0).rgb;
                float3 vd2 = shaderTexture.SampleLevel(samplerState, cp + float2(0.0, 18.0 * px.y), 0).rgb;
                float3 vd3 = shaderTexture.SampleLevel(samplerState, cp + float2(0.0, 27.0 * px.y), 0).rgb;
                float mu = min(min(length(vu1 - Background.rgb), length(vu2 - Background.rgb)), length(vu3 - Background.rgb));
                float md = min(min(length(vd1 - Background.rgb), length(vd2 - Background.rgb)), length(vd3 - Background.rgb));
                vRule = max(vRule, smoothstep(0.07, 0.16, max(mu, md)));
            }

            shadow *= isOwnBg * (1.0 - max(hRule, vRule));
        }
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

    float horizonY = 0.50;
    float3 skyTop = float3(0.024, 0.012, 0.088);
    float3 skyMid = float3(0.095, 0.030, 0.215);
    float3 skyHor = float3(0.265, 0.088, 0.390);
    float3 scene = float3(0.0, 0.0, 0.0);

    float2 moonPos = float2(0.0, 0.17);
    float3 moonLightDir = normalize(float3(0.0, 0.24, 1.0));

    if (uv.y < horizonY) {
        // 1. Deep velvet twilight sky
        float ty = uv.y / horizonY;
        scene = lerp(skyTop, skyMid, smoothstep(0.0, 0.68, ty));
        scene = lerp(scene, skyHor, smoothstep(0.58, 1.0, ty));

        // Pinpoint circular twinkling stars
        float starFade = 1.0 - smoothstep(0.55, 0.92, ty);
        if (starFade > 0.001) {
            scene += (smoothStarLayer(uvAspect, 20.0, 0.84, t, 14.3) * 0.48
                    + smoothStarLayer(uvAspect + 2.3, 34.0, 0.88, t * 0.85, 51.9) * 0.32) * starFade;
        }

        // Soft drifting twilight clouds catching lavender moonlight
        float cl = fbm(float2(uvAspect.x * 1.6 + t * 0.03, uvAspect.y * 3.2));
        float cloudMask = smoothstep(0.45, 0.78, cl) * smoothstep(0.12, 0.65, ty) * (1.0 - smoothstep(0.84, 1.0, ty));
        float mDist = length(p - moonPos);
        float3 cloudCol = lerp(float3(0.14, 0.05, 0.28), float3(0.52, 0.26, 0.72), exp(-mDist * 2.2));
        scene += cloudCol * cloudMask * 0.32;

        // Luminous full lavender moon + atmospheric halo
        float moonDisk = 1.0 - smoothstep(0.072, 0.080, mDist);
        float moonGlow = exp(-mDist * 4.2);
        float moonCrater = fbm((p - moonPos) * 26.0 + 2.1);
        float3 moonFace = lerp(float3(0.86, 0.76, 0.98), float3(0.98, 0.94, 1.00), 0.5 + 0.5 * moonCrater);
        scene += float3(0.56, 0.26, 0.86) * moonGlow * 0.50;
        scene = lerp(scene, moonFace, moonDisk * 0.90);
    } else {
        // 2. TRUE 3D PERSPECTIVE ANIMATED OCEAN SURFACE
        float dy = max(uv.y - horizonY, 0.0025);
        float z = 0.34 / dy;
        float x = (uv.x - 0.5) * aspect * z * 1.45;
        float2 wp = float2(x, z);

        // Compute 3D surface normal via central finite differences on the animated heightfield
        float eps = 0.06 + z * 0.008;
        float hC = oceanHeight(wp, t);
        float hX = oceanHeight(wp + float2(eps, 0.0), t);
        float hZ = oceanHeight(wp + float2(0.0, eps), t);

        // Soften normal amplitude smoothly with distance so far horizon stays glassy & anti-aliased
        float distAtten = 1.0 / (1.0 + z * 0.14);
        float3 N = normalize(float3((hC - hX) * 0.55 * distAtten, 1.0, (hC - hZ) * 0.75 * distAtten));
        float3 V = normalize(float3(-p.x * 0.65, dy * 1.65 + 0.12, -1.0));

        // Fresnel sky reflection + deep royal violet water body
        float ndotv = saturate(dot(N, -V));
        float fresnel = pow(max(1.0 - ndotv, 0.0001), 3.2);

        float3 deepWater = lerp(float3(0.055, 0.016, 0.155), float3(0.025, 0.008, 0.075), saturate(dy * 2.0));
        float3 skyRefl   = lerp(float3(0.24, 0.08, 0.42), float3(0.56, 0.24, 0.82), saturate(N.z * 1.8 + 0.5));
        float3 water = lerp(deepWater, skyRefl, saturate(0.18 + fresnel * 0.72));

        // Subtle crest highlight on swells
        float swellTip = smoothstep(0.25, 0.68, hC) * distAtten;
        water += float3(0.32, 0.14, 0.56) * swellTip * 0.22;

        // Sparkling liquid silver-lavender moonlight specular path dancing over 3D wave faces!
        float3 R = reflect(V, N);
        float specAlign = saturate(dot(normalize(float3(R.x, abs(R.y), R.z)), moonLightDir));
        float specTight = pow(max(specAlign, 0.0001), 54.0);
        float specBroad = pow(max(specAlign, 0.0001), 9.0);
        float pathMask  = exp(-abs(p.x) * (3.2 - dy * 1.2));

        water += float3(0.76, 0.46, 0.98) * specBroad * pathMask * 0.42;
        water += float3(0.98, 0.90, 1.00) * specTight * (0.45 + 0.85 * pathMask) * 1.25;

        // Seamless twilight mist blending water softly into the horizon
        float mist = exp(-dy * 18.0);
        scene = lerp(water, skyHor * 0.92, mist * 0.88);
    }

    // Soft atmospheric violet glow hugging the horizon line
    float horGlow = exp(-abs(uv.y - horizonY) * 28.0);
    scene += float3(0.42, 0.16, 0.64) * horGlow * 0.26;

    float3 boxRim = lerp(float3(0.68, 0.34, 1.0), float3(0.92, 0.72, 1.0), 0.5 + 0.5 * sin(uv.x * 5.0 - t * 1.1));
    float _boxIn = 0.0;
    color = applyTextBox(color, scene * 0.90, bgMask, uv, boxRim, _boxIn);

    // Soft violet bloom
    float2 px = 1.5 / max(Resolution, float2(1.0, 1.0));
    float3 blur = (
        shaderTexture.Sample(samplerState, uv + float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv + float2(0.0, px.y)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(0.0, px.y)).rgb
    ) * 0.25;
    color += blur * float3(0.92, 0.82, 1.0) * 0.20 * TRIPPY_BLOOM_STRENGTH * (1.0 - _boxIn * 0.85);

    color = applyCrtScanlines(color, uv);

    return float4(saturate(color), src.a);
}

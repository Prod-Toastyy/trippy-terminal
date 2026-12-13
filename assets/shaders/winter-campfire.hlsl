// Winter Campfire v2: Detailed rotating 6-point crystalline snowflakes,
// snowy pine clearing, flickering center campfire with sparks, and festive red/green glow.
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
        p = p * 2.03 + float2(1.7, 9.2);
        a *= 0.5;
    }
    return v;
}

float sdBox(float2 pt, float2 b) {
    float2 d = abs(pt) - b;
    return length(max(d, 0.0)) + min(max(d.x, d.y), 0.0);
}

float sdSegment(float2 p, float2 a, float2 b) {
    float2 pa = p - a;
    float2 ba = b - a;
    float h = saturate(dot(pa, ba) / max(dot(ba, ba), 0.00001));
    return length(pa - ba * h);
}

float2 rot2D(float2 pt, float ang) {
    float c = cos(ang);
    float s = sin(ang);
    return float2(pt.x * c - pt.y * s, pt.x * s + pt.y * c);
}

// 6-pointed crystalline snowflake with dendritic side branches
float crystalFlake(float2 q, float size, float detail) {
    float r = length(q);
    if (r > size * 1.15) return 0.0;

    float a = atan2(q.y, q.x) + 3.14159265;
    float sector = 1.04719755; // PI / 3
    float fa = abs(fmod(a, sector) - sector * 0.5);
    float2 p = float2(cos(fa), sin(fa)) * r;

    float thick = size * 0.075;
    // Main crystal spine
    float d = sdSegment(p, float2(0.0, 0.0), float2(size, 0.0));
    // Hexagonal inner core
    float hexCore = max(p.x - size * 0.22, p.y - size * 0.13);
    d = min(d, max(hexCore, 0.0));

    if (detail > 0.5) {
        // Inner dendritic branch pair (60 degrees)
        d = min(d, sdSegment(p, float2(size * 0.42, 0.0), float2(size * 0.62, size * 0.22)));
        // Outer dendritic branch pair
        d = min(d, sdSegment(p, float2(size * 0.68, 0.0), float2(size * 0.85, size * 0.17)));
        // Tiny crystalline diamond tip
        float tip = length(p - float2(size * 0.96, 0.0)) - size * 0.06;
        d = min(d, max(tip, 0.0));
    }

    float sharp = 1.0 - smoothstep(thick * 0.45, thick * 1.35, d);
    float halo  = (1.0 - smoothstep(size * 0.15, size * 1.05, r)) * 0.28;
    return saturate(sharp + halo);
}

float snowLayer(float2 uvAspect, float scale, float speed, float wind, float t, float detail, float density) {
    float2 st = uvAspect * scale;
    st.y -= t * speed;
    st.x += sin(st.y * 0.42 + t * 0.8) * wind + t * wind * 0.22;

    float2 id = floor(st);
    float2 gv = frac(st) - 0.5;
    float rnd = hash21(id);
    if (rnd > density) return 0.0;

    float2 offset = (float2(hash21(id + 17.3), hash21(id + 83.1)) - 0.5) * 0.52;
    float spin = (rnd - 0.5) * 2.4;
    float2 q = rot2D(gv - offset, t * spin + rnd * 6.283);

    float size = lerp(0.14, 0.24, frac(rnd * 13.7));
    float flake = crystalFlake(q, size, detail);
    float sparkle = 0.72 + 0.28 * sin(t * 4.5 + rnd * 40.0);
    return flake * sparkle * lerp(0.55, 1.0, frac(rnd * 29.1));
}

float sparkLayer(float2 fp, float scale, float speed, float t) {
    if (fp.y < -0.02 || fp.y > 0.38 || abs(fp.x) > 0.24) return 0.0;
    float2 st = fp * scale;
    st.y -= t * speed;
    st.x += sin(st.y * 0.9 + t * 2.2) * 0.35;

    float2 id = floor(st);
    float2 gv = frac(st) - 0.5;
    float rnd = hash21(id + 31.7);
    if (rnd < 0.76) return 0.0;

    float2 offset = (float2(hash21(id + 5.1), hash21(id + 91.4)) - 0.5) * 0.6;
    float d = length(gv - offset);
    float dotMask = 1.0 - smoothstep(0.02, 0.11, d);
    float fadeH = (1.0 - smoothstep(0.08, 0.36, fp.y)) * (1.0 - smoothstep(0.06, 0.22, abs(fp.x)));
    float twinkle = 0.55 + 0.45 * sin(t * 9.0 + rnd * 25.0);
    return dotMask * fadeH * twinkle;
}

float pineSilhouette(float2 uv, float xPos, float h, float w) {
    float dx = abs(uv.x - xPos);
    float yFromBot = 1.0 - uv.y;
    if (yFromBot < 0.0 || yFromBot > h) return 0.0;
    float t = yFromBot / h;
    float tier = frac(t * 4.5);
    float tierW = w * (1.0 - t * 0.85) * (0.55 + 0.45 * (1.0 - tier));
    return 1.0 - smoothstep(tierW * 0.85, tierW, dx);
}

float3 festiveRedGreen(float phase) {
    float w = 0.5 + 0.5 * sin(phase);
    float g = 0.5 + 0.5 * sin(phase * 2.0 + 1.2);
    float3 red   = float3(0.95, 0.12, 0.24);
    float3 green = float3(0.06, 0.85, 0.38);
    float3 gold  = float3(1.00, 0.78, 0.28);
    float3 col   = lerp(red, green, w);
    col = lerp(col, gold, g * 0.22);
    return col;
}

float4 main(float4 pos : SV_POSITION, float2 tex : TEXCOORD) : SV_TARGET {
    float2 uv = tex;
    float aspect = Resolution.x / max(Resolution.y, 1.0);
    float2 uvAspect = float2(uv.x * aspect, uv.y);

    float4 src = shaderTexture.Sample(samplerState, uv);
    float3 color = src.rgb;
    float luma = dot(color, float3(0.299, 0.587, 0.114));
    float bgMask = saturate(1.0 - luma * 3.2);

    float2 p = float2((uv.x - 0.5) * aspect, 0.5 - uv.y);

    // Deep starry winter night sky
    float3 skyTop = float3(0.025, 0.055, 0.13);
    float3 skyBot = float3(0.018, 0.038, 0.078);
    float3 scene  = lerp(skyTop, skyBot, uv.y);

    // Subtle snowy pine trees framing the clearing
    float trees = 0.0;
    trees = max(trees, pineSilhouette(uv, 0.07, 0.28, 0.055));
    trees = max(trees, pineSilhouette(uv, 0.14, 0.21, 0.042));
    trees = max(trees, pineSilhouette(uv, 0.86, 0.22, 0.044));
    trees = max(trees, pineSilhouette(uv, 0.93, 0.30, 0.058));
    scene = lerp(scene, float3(0.03, 0.08, 0.09), trees * 0.85);

    // Subtle snowdrift along the bottom edge
    float driftH = 0.06 + 0.015 * sin(uv.x * 7.0) + 0.01 * cos(uv.x * 13.0);
    float driftMask = smoothstep(1.0 - driftH - 0.025, 1.0 - driftH + 0.01, uv.y);
    scene = lerp(scene, float3(0.16, 0.22, 0.33), driftMask * 0.72);

    // === CAMPFIRE IN THE MIDDLE ===
    float2 fp = p - float2(0.0, -0.05);
    float flicker = 0.88 + 0.12 * sin(Time * 7.3) * cos(Time * 4.1 + 0.6);

    float fireDist = length(fp - float2(0.0, 0.05));
    float glow = exp(-fireDist * 3.6) * flicker;
    scene += float3(0.60, 0.21, 0.04) * glow * 0.58;
    scene += float3(0.36, 0.11, 0.02) * exp(-fireDist * 1.55) * flicker * 0.24;

    // Warm coal bed under logs
    float coalDist = length(float2(fp.x * 1.15, (fp.y + 0.065) * 3.4));
    float coalMask = 1.0 - smoothstep(0.05, 0.145, coalDist);
    float coalPulse = 0.75 + 0.25 * noise2D(fp * 28.0 + float2(Time * 1.5, 0.0));
    scene = lerp(scene, float3(0.96, 0.29, 0.04) * coalPulse, coalMask * 0.82);

    // Crossed wooden logs
    float2 logPos = fp - float2(0.0, -0.058);
    float dLog1 = sdBox(rot2D(logPos,  0.32), float2(0.098, 0.014));
    float dLog2 = sdBox(rot2D(logPos, -0.32), float2(0.098, 0.014));
    float dLogs = min(dLog1, dLog2);
    float logMask = 1.0 - smoothstep(0.0, 0.007, dLogs);
    float woodGrain = noise2D(logPos * float2(35.0, 90.0));
    float3 logCol = lerp(float3(0.13, 0.06, 0.03), float3(0.24, 0.11, 0.05), woodGrain);
    float underGlow = (1.0 - smoothstep(0.0, 0.095, length(logPos))) * flicker;
    logCol += float3(0.58, 0.17, 0.02) * underGlow * 0.65;
    scene = lerp(scene, logCol, logMask * 0.92);

    // Layered flickering flames
    float flameHeight = 0.24;
    float fy = saturate((fp.y + 0.045) / flameHeight);
    float sway = (fbm(float2(fp.x * 6.0 + Time * 0.35, fp.y * 5.2 - Time * 2.9)) - 0.5) * (0.035 + 0.13 * fy);
    float fx = fp.x + sway;
    float width = 0.090 * pow(max(1.0 - fy, 0.0001), 0.72) * smoothstep(0.0, 0.18, fy + 0.04);
    float turb = fbm(float2(fx * 11.5, fp.y * 9.0 - Time * 4.2));
    float shape = 1.0 - abs(fx) / max(width, 0.0001);

    float flameOuter = smoothstep(0.04, 0.62, shape + (turb - 0.48) * 0.85)
                     * smoothstep(-0.055, 0.0, fp.y)
                     * (1.0 - smoothstep(flameHeight - 0.08, flameHeight, fp.y));

    float flameMid = smoothstep(0.26, 0.78, shape + (turb - 0.50) * 0.65)
                   * smoothstep(-0.045, 0.01, fp.y)
                   * (1.0 - smoothstep(flameHeight * 0.52, flameHeight * 0.82, fp.y));

    float coreDist = length(float2(fx * 2.6, (fp.y - 0.015) * 1.55));
    float flameCore = (1.0 - smoothstep(0.03, 0.12, coreDist)) * flameOuter;

    float3 flameCol = float3(0.96, 0.22, 0.03) * flameOuter;
    flameCol = lerp(flameCol, float3(1.00, 0.60, 0.09), flameMid);
    flameCol = lerp(flameCol, float3(1.00, 0.94, 0.68), flameCore);
    scene += flameCol * 0.84 * flicker;

    // Rising embers / sparks
    float sparks = sparkLayer(fp, 24.0, 0.20, Time) + sparkLayer(fp + float2(0.05, 0.0), 34.0, 0.28, Time + 4.2);
    scene += float3(1.0, 0.68, 0.22) * saturate(sparks) * 0.88;

    // === 4-LAYER DETAILED CRYSTALLINE SNOW ===
    float sDust = snowLayer(uvAspect + float2(1.2, 0.4), 34.0, 0.045, 0.16, Time, 0.0, 0.48);
    float sFar  = snowLayer(uvAspect,                    20.0, 0.075, 0.24, Time, 0.0, 0.44);
    float sMid  = snowLayer(uvAspect + float2(3.1, 1.7), 11.5, 0.115, 0.34, Time, 1.0, 0.38);
    float sNear = snowLayer(uvAspect + float2(7.4, 5.2),  6.8, 0.165, 0.46, Time, 1.0, 0.30);
    float snow  = saturate(sDust * 0.30 + sFar * 0.48 + sMid * 0.72 + sNear * 0.92);

    float warmTint = exp(-fireDist * 2.9) * flicker;
    float3 snowCol = lerp(float3(0.82, 0.92, 1.00), float3(1.00, 0.84, 0.62), warmTint * 0.75);
    scene += snowCol * snow * 0.76;

    // Subtle flowing red-and-green festive rainbow border glow
    float edgeDist = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y));
    float borderMask = 1.0 - smoothstep(0.0, 0.012, edgeDist);
    float3 festive = festiveRedGreen((uv.x + uv.y) * 9.0 - Time * 1.8);
    scene += festive * borderMask * 0.45;

    color += scene * bgMask;

    float2 px = 1.4 / max(Resolution, float2(1.0, 1.0));
    float3 blur = (
        shaderTexture.Sample(samplerState, uv + float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(px.x, 0.0)).rgb +
        shaderTexture.Sample(samplerState, uv + float2(0.0, px.y)).rgb +
        shaderTexture.Sample(samplerState, uv - float2(0.0, px.y)).rgb
    ) * 0.25;
    color += blur * 0.18;

    return float4(saturate(color), src.a);
}

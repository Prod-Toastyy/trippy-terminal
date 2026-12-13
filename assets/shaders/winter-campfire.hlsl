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

float2 rot2D(float2 pt, float ang) {
    float c = cos(ang);
    float s = sin(ang);
    return float2(pt.x * c - pt.y * s, pt.x * s + pt.y * c);
}

float snowLayer(float2 uvAspect, float scale, float speed, float wind, float t) {
    float2 st = uvAspect * scale;
    st.y -= t * speed;
    st.x += sin(st.y * 0.45 + t * 0.85) * wind + t * wind * 0.25;

    float2 id = floor(st);
    float2 gv = frac(st) - 0.5;
    float rnd = hash21(id);
    if (rnd < 0.48) return 0.0;

    float2 offset = (float2(hash21(id + 17.3), hash21(id + 83.1)) - 0.5) * 0.65;
    float d = length(gv - offset);
    float radius = lerp(0.055, 0.135, frac(rnd * 13.7));
    float flake = 1.0 - smoothstep(radius * 0.25, radius, d);
    return flake * lerp(0.45, 1.0, frac(rnd * 29.1));
}

float sparkLayer(float2 fp, float scale, float speed, float t) {
    if (fp.y < -0.02 || fp.y > 0.36 || abs(fp.x) > 0.22) return 0.0;
    float2 st = fp * scale;
    st.y -= t * speed;
    st.x += sin(st.y * 0.9 + t * 2.2) * 0.35;

    float2 id = floor(st);
    float2 gv = frac(st) - 0.5;
    float rnd = hash21(id + 31.7);
    if (rnd < 0.78) return 0.0;

    float2 offset = (float2(hash21(id + 5.1), hash21(id + 91.4)) - 0.5) * 0.6;
    float d = length(gv - offset);
    float dotMask = 1.0 - smoothstep(0.02, 0.11, d);
    float fadeH = (1.0 - smoothstep(0.08, 0.35, fp.y)) * (1.0 - smoothstep(0.06, 0.21, abs(fp.x)));
    float twinkle = 0.55 + 0.45 * sin(t * 9.0 + rnd * 25.0);
    return dotMask * fadeH * twinkle;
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

    // Sample original terminal content
    float4 src = shaderTexture.Sample(samplerState, uv);
    float3 color = src.rgb;
    float luma = dot(color, float3(0.299, 0.587, 0.114));
    float bgMask = saturate(1.0 - luma * 3.2);

    // Centered coordinates: (0,0) = middle of terminal, +y = up
    float2 p = float2((uv.x - 0.5) * aspect, 0.5 - uv.y);

    // Deep winter night sky gradient
    float3 skyTop = float3(0.03, 0.06, 0.13);
    float3 skyBot = float3(0.02, 0.04, 0.08);
    float3 scene  = lerp(skyTop, skyBot, uv.y);

    // Subtle snowdrift along the bottom edge
    float driftH = 0.055 + 0.015 * sin(uv.x * 7.0) + 0.01 * cos(uv.x * 13.0);
    float driftMask = smoothstep(1.0 - driftH - 0.025, 1.0 - driftH + 0.01, uv.y);
    scene = lerp(scene, float3(0.14, 0.19, 0.28), driftMask * 0.65);

    // === CAMPFIRE IN THE MIDDLE ===
    float2 fp = p - float2(0.0, -0.05);
    float flicker = 0.88 + 0.12 * sin(Time * 7.3) * cos(Time * 4.1 + 0.6);

    // Warm radial firelight glow across the winter night
    float fireDist = length(fp - float2(0.0, 0.05));
    float glow = exp(-fireDist * 3.8) * flicker;
    scene += float3(0.58, 0.20, 0.04) * glow * 0.55;
    scene += float3(0.35, 0.11, 0.02) * exp(-fireDist * 1.6) * flicker * 0.22;

    // Warm coal bed under logs
    float coalDist = length(float2(fp.x * 1.15, (fp.y + 0.065) * 3.4));
    float coalMask = 1.0 - smoothstep(0.05, 0.14, coalDist);
    float coalPulse = 0.75 + 0.25 * noise2D(fp * 28.0 + float2(Time * 1.5, 0.0));
    scene = lerp(scene, float3(0.95, 0.28, 0.04) * coalPulse, coalMask * 0.78);

    // Crossed wooden logs
    float2 logPos = fp - float2(0.0, -0.058);
    float dLog1 = sdBox(rot2D(logPos,  0.32), float2(0.095, 0.014));
    float dLog2 = sdBox(rot2D(logPos, -0.32), float2(0.095, 0.014));
    float dLogs = min(dLog1, dLog2);
    float logMask = 1.0 - smoothstep(0.0, 0.007, dLogs);
    float woodGrain = noise2D(logPos * float2(35.0, 90.0));
    float3 logCol = lerp(float3(0.13, 0.06, 0.03), float3(0.24, 0.11, 0.05), woodGrain);
    float underGlow = (1.0 - smoothstep(0.0, 0.09, length(logPos))) * flicker;
    logCol += float3(0.55, 0.16, 0.02) * underGlow * 0.6;
    scene = lerp(scene, logCol, logMask * 0.92);

    // Layered flickering flames
    float flameHeight = 0.23;
    float fy = saturate((fp.y + 0.045) / flameHeight);
    float sway = (fbm(float2(fp.x * 6.0 + Time * 0.35, fp.y * 5.2 - Time * 2.9)) - 0.5) * (0.035 + 0.13 * fy);
    float fx = fp.x + sway;
    float width = 0.088 * pow(max(1.0 - fy, 0.0001), 0.72) * smoothstep(0.0, 0.18, fy + 0.04);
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
    scene += flameCol * 0.82 * flicker;

    // Rising embers / sparks
    float sparks = sparkLayer(fp, 24.0, 0.20, Time) + sparkLayer(fp + float2(0.05, 0.0), 34.0, 0.28, Time + 4.2);
    scene += float3(1.0, 0.68, 0.22) * saturate(sparks) * 0.85;

    // === 3-LAYER FALLING SNOW ===
    float sFar  = snowLayer(uvAspect, 26.0, 0.06, 0.22, Time);
    float sMid  = snowLayer(uvAspect + float2(3.1, 1.7), 16.0, 0.10, 0.35, Time);
    float sNear = snowLayer(uvAspect + float2(7.4, 5.2), 10.0, 0.15, 0.45, Time);
    float snow = saturate(sFar * 0.38 + sMid * 0.58 + sNear * 0.75);

    // Snowflakes pick up warm firelight near the center campfire
    float warmTint = exp(-fireDist * 3.0) * flicker;
    float3 snowCol = lerp(float3(0.80, 0.90, 1.00), float3(1.00, 0.84, 0.62), warmTint * 0.75);
    scene += snowCol * snow * 0.72;

    // Subtle flowing red-and-green festive rainbow border glow
    float edgeDist = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y));
    float borderMask = 1.0 - smoothstep(0.0, 0.012, edgeDist);
    float3 festive = festiveRedGreen((uv.x + uv.y) * 9.0 - Time * 1.8);
    scene += festive * borderMask * 0.45;

    // Blend winter scene cleanly behind terminal text
    color += scene * bgMask;

    // Soft cozy bloom on bright text & rainbow boxes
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

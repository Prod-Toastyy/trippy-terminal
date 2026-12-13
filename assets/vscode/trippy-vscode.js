/* Trippy Terminal — VS Code Animated Terminal Canvas Engine (All 12 Themes)
 * Loaded via Custom CSS and JS Loader (be5invis.vscode-custom-css)
 */
(function () {
  if (window.__TRIPPY_VSCODE_INIT) return;
  window.__TRIPPY_VSCODE_INIT = true;
  const canvases = new Set();

  const KATA = [
    '\uFF71','\uFF72','\uFF73','\uFF74','\uFF75','\uFF76','\uFF77','\uFF78','\uFF79','\uFF7A',
    '\uFF7B','\uFF7C','\uFF7D','\uFF7E','\uFF7F','\uFF80','\uFF81','\uFF82','\uFF83','\uFF84',
    '0','1','2','3','5','7','8','9',':','+','=','*','Z','N','R','X'
  ];

  function getCfg() {
    const c = window.__TRIPPY_VSCODE_CONFIG || {};
    return {
      theme: (c.theme || 'matrix-aurora').toLowerCase(),
      intensity: typeof c.intensity === 'number' ? c.intensity : 0.85,
      crt: typeof c.crt === 'number' ? c.crt : 0.45,
      bloom: typeof c.bloom === 'number' ? c.bloom : 0.70,
      speed: typeof c.speed === 'number' ? c.speed : 1.0,
      hue: typeof c.hue === 'number' ? c.hue : 0,
      sat: typeof c.sat === 'number' ? c.sat : 100,
      wavy: !!c.wavy,
      shadow: !!c.shadow,
      bg: c.bg || '#0A101D',
    };
  }

  function applyCssVars() {
    const cfg = getCfg();
    const root = document.documentElement;
    root.style.setProperty('--trippy-crt-opacity', String((cfg.crt * 0.65).toFixed(2)));
    root.style.setProperty('--trippy-bloom-alpha', String((cfg.bloom * 0.42).toFixed(2)));
    root.classList.toggle('trippy-wavy-on', cfg.wavy);
    root.classList.toggle('trippy-bloom-on', cfg.bloom > 0.05);
    const fStr = (cfg.hue !== 0 || cfg.sat !== 100) ? `hue-rotate(${cfg.hue}deg) saturate(${cfg.sat}%)` : 'none';
    canvases.forEach((cv) => { cv.style.filter = fStr; });
  }

  function hsv(h, s, v, a) {
    h = ((h % 1) + 1) % 1;
    const i = Math.floor(h * 6);
    const f = h * 6 - i;
    const p = v * (1 - s), q = v * (1 - f * s), t = v * (1 - (1 - f) * s);
    let r = 0, g = 0, b = 0;
    const m = i % 6;
    if (m === 0) { r = v; g = t; b = p; }
    else if (m === 1) { r = q; g = v; b = p; }
    else if (m === 2) { r = p; g = v; b = t; }
    else if (m === 3) { r = p; g = q; b = v; }
    else if (m === 4) { r = t; g = p; b = v; }
    else { r = v; g = p; b = q; }
    return `rgba(${Math.round(r * 255)},${Math.round(g * 255)},${Math.round(b * 255)},${a})`;
  }

  function renderTheme(ctx, w, h, t, cfg) {
    const theme = cfg.theme;
    ctx.globalAlpha = 1;
    ctx.fillStyle = cfg.bg;
    ctx.fillRect(0, 0, w, h);

    ctx.save();
    ctx.globalAlpha = Math.max(0.15, Math.min(1, cfg.intensity));

    if (theme === 'matrix-aurora') {
      // Aurora curtains
      for (let i = 0; i < 3; i++) {
        const y0 = h * (0.18 + i * 0.14) + Math.sin(t * 0.7 + i) * 16;
        const grad = ctx.createLinearGradient(0, y0 - 45, 0, y0 + 55);
        grad.addColorStop(0, 'rgba(0,0,0,0)');
        grad.addColorStop(0.5, i === 1 ? 'rgba(110,45,215,0.22)' : 'rgba(12,215,135,0.24)');
        grad.addColorStop(1, 'rgba(0,0,0,0)');
        ctx.fillStyle = grad;
        ctx.fillRect(0, y0 - 45, w, 100);
      }
      // Mirrored Katakana + digits/symbols/Latin rain
      const colW = 16;
      const cols = Math.ceil(w / colW);
      ctx.font = 'bold 13px "JetBrainsMono Nerd Font", Consolas, monospace';
      for (let c = 0; c < cols; c++) {
        const seed = (c * 137.5) % 100;
        const speed = 34 + (c % 7) * 13;
        const len = 8 + (c % 9);
        const period = h + len * 18 + 80;
        const headY = ((t * speed + seed * 9) % period) - 30;
        const x = c * colW + 8;
        for (let k = 0; k < len; k++) {
          const gy = headY - k * 16;
          if (gy < -16 || gy > h + 16) continue;
          const idx = Math.abs(Math.floor(c * 11 + k * 7 + Math.floor(t * (k === 0 ? 8 : 2)))) % KATA.length;
          const ch = KATA[idx];
          const isKata = idx < 20;
          const alpha = k === 0 ? 0.95 : Math.max(0.05, (1 - k / len) * 0.68);
          ctx.fillStyle = k === 0 ? `rgba(215,255,232,${alpha})` : `rgba(22,235,115,${alpha})`;
          if (isKata) {
            ctx.save();
            ctx.translate(x, gy);
            ctx.scale(-1, 1);
            ctx.fillText(ch, 0, 0);
            ctx.restore();
          } else {
            ctx.fillText(ch, x - 4, gy);
          }
        }
      }
    } else if (theme === 'winter-campfire') {
      // Cozy Fireplace Window: dark firelit brick hearth, glowing coal bed, charred logs, volumetric flames & embers
      ctx.fillStyle = '#0c0807';
      ctx.fillRect(0, 0, w, h);
      const flick = 0.88 + 0.08 * Math.sin(t * 4.8) + 0.04 * Math.cos(t * 7.2);
      const cx = w * 0.5, hy = h * 0.90;
      // Subtle brick firebox wall lit by flickering hearth glow
      const bw = 44, bh = 22;
      for (let row = 0; row * bh < h; row++) {
        const y = row * bh;
        const offX = (row % 2) * (bw * 0.5);
        for (let col = -1; col * bw < w + bw; col++) {
          const x = col * bw + offX;
          const dist = Math.hypot((x + bw * 0.5 - cx) * 0.8, (y + bh * 0.5 - (hy - 40)));
          const glow = Math.exp(-dist / (Math.min(w, h) * 0.55)) * flick;
          ctx.fillStyle = `rgba(${Math.round(28 + glow * 95)},${Math.round(16 + glow * 34)},${Math.round(13 + glow * 10)},0.65)`;
          ctx.fillRect(x + 2, y + 2, bw - 4, bh - 4);
        }
      }
      // Warm radial hearth light + glowing coal bed
      const rg = ctx.createRadialGradient(cx, hy - 26, 12, cx, hy - 26, Math.max(w, h) * 0.58);
      rg.addColorStop(0, `rgba(255,142,34,${0.48 * flick})`);
      rg.addColorStop(0.42, `rgba(205,64,14,${0.20 * flick})`);
      rg.addColorStop(1, 'rgba(0,0,0,0)');
      ctx.fillStyle = rg;
      ctx.fillRect(0, 0, w, h);
      const cg = ctx.createRadialGradient(cx, hy + 4, 8, cx, hy + 4, w * 0.32);
      cg.addColorStop(0, `rgba(255,175,48,${0.85 * flick})`);
      cg.addColorStop(0.5, `rgba(215,52,12,${0.55 * flick})`);
      cg.addColorStop(1, 'rgba(0,0,0,0)');
      ctx.fillStyle = cg;
      ctx.fillRect(0, hy - 34, w, h - (hy - 34));
      // Charred firewood logs
      ctx.strokeStyle = '#2d160c';
      ctx.lineWidth = 11;
      ctx.lineCap = 'round';
      ctx.beginPath();
      ctx.moveTo(cx - w * 0.20, hy + 4); ctx.lineTo(cx + w * 0.04, hy - 14);
      ctx.moveTo(cx + w * 0.20, hy + 5); ctx.lineTo(cx - w * 0.05, hy - 16);
      ctx.moveTo(cx - w * 0.14, hy + 10); ctx.lineTo(cx + w * 0.14, hy + 8);
      ctx.stroke();
      // Multi-plume organic rising fireplace flames
      const plumes = [
        { ox: -w * 0.10, rx: 32, ry: h * 0.22, ph: 1.1 },
        { ox: 0,         rx: 46, ry: h * 0.30, ph: 0.0 },
        { ox:  w * 0.10, rx: 34, ry: h * 0.24, ph: 2.4 },
      ];
      plumes.forEach(pl => {
        const px = cx + pl.ox;
        const sway = Math.sin(t * 3.8 + pl.ph) * 10 + Math.cos(t * 6.1 + pl.ph) * 5;
        const drawLick = (rx, ry, col) => {
          ctx.fillStyle = col;
          ctx.beginPath();
          ctx.moveTo(px - rx, hy);
          ctx.quadraticCurveTo(px - rx * 0.7, hy - ry * 0.55, px + sway, hy - ry);
          ctx.quadraticCurveTo(px + rx * 0.7, hy - ry * 0.55, px + rx, hy);
          ctx.closePath();
          ctx.fill();
        };
        drawLick(pl.rx, pl.ry * flick, 'rgba(225,52,12,0.58)');
        drawLick(pl.rx * 0.68, pl.ry * 0.72 * flick, 'rgba(255,142,24,0.72)');
        drawLick(pl.rx * 0.36, pl.ry * 0.42 * flick, 'rgba(255,236,156,0.85)');
      });
      // Rising glowing round embers
      for (let i = 0; i < 24; i++) {
        const p = ((t * (0.14 + (i % 4) * 0.04) + i * 0.19) % 1);
        const sx = cx + Math.sin(t * 1.5 + i * 2.3) * (28 + p * 85) + ((i % 2 === 0 ? 1 : -1) * (i % 6) * 14);
        const sy = hy - p * (h * 0.82);
        ctx.fillStyle = `rgba(255,176,58,${(1 - p) * 0.80})`;
        ctx.beginPath();
        ctx.arc(sx, sy, 1.8, 0, Math.PI * 2);
        ctx.fill();
      }
    } else if (theme === 'pixel-snow') {
      const sky = ctx.createLinearGradient(0, 0, 0, h);
      sky.addColorStop(0, '#040818');
      sky.addColorStop(1, '#0b183d');
      ctx.fillStyle = sky;
      ctx.fillRect(0, 0, w, h);
      for (let i = 0; i < 46; i++) {
        const layer = i % 3;
        const speed = layer === 0 ? 18 : (layer === 1 ? 34 : 58);
        const px = layer === 0 ? 2 : (layer === 1 ? 3 : 4);
        const sx = Math.floor((((i * 83 + Math.sin(t * 0.8 + i) * 24) % w + w) % w) / px) * px;
        const sy = Math.floor(((i * 59 + t * speed) % h) / px) * px;
        ctx.fillStyle = layer === 2 ? 'rgba(255,255,255,0.85)' : (layer === 1 ? 'rgba(195,220,255,0.68)' : 'rgba(130,165,235,0.48)');
        ctx.fillRect(sx, sy, px, px);
        if (layer >= 1) {
          ctx.fillRect(sx - px, sy, px, px); ctx.fillRect(sx + px, sy, px, px);
          ctx.fillRect(sx, sy - px, px, px); ctx.fillRect(sx, sy + px, px, px);
        }
      }
    } else if (theme === 'trippy-aurora') {
      for (let i = 0; i < 5; i++) {
        const y = h * (0.15 + i * 0.17) + Math.sin(t * 0.65 + i * 1.3) * 24;
        ctx.strokeStyle = i % 2 === 0 ? 'rgba(185,42,240,0.22)' : 'rgba(12,215,235,0.22)';
        ctx.lineWidth = 44;
        ctx.beginPath();
        ctx.moveTo(-20, y);
        ctx.bezierCurveTo(w * 0.33, y - Math.sin(t * 0.7 + i) * 55, w * 0.66, y + Math.cos(t * 0.6 + i) * 55, w + 20, y);
        ctx.stroke();
      }
    } else if (theme === 'midnight-fireworks') {
      // Midnight Harbor Fireworks: skyline + starry sky + willow/chrysanthemum shells + harbor water reflection
      const wl = h * 0.76;
      const sky = ctx.createLinearGradient(0, 0, 0, wl);
      sky.addColorStop(0, '#050716');
      sky.addColorStop(1, '#120d26');
      ctx.fillStyle = sky;
      ctx.fillRect(0, 0, w, wl);
      const water = ctx.createLinearGradient(0, wl, 0, h);
      water.addColorStop(0, '#0f0c24');
      water.addColorStop(1, '#040611');
      ctx.fillStyle = water;
      ctx.fillRect(0, wl, w, h - wl);
      for (let b = 0; b < 4; b++) {
        const cycle = 4.2 + b * 0.4;
        const lt = (t + b * 1.4) % cycle;
        const bid = Math.floor((t + b * 1.4) / cycle) + b * 13;
        const bx = (((bid * 97) % 72) + 14) * 0.01 * w;
        const by = (((bid * 53) % 42) + 14) * 0.01 * wl;
        const prog = lt / cycle;
        const isWillow = (bid % 3) === 0;
        const hue = (bid * 0.27) % 1;
        const rad = Math.min(w, wl) * (isWillow ? 0.30 : 0.24) * (1 - Math.exp(-prog * 4.2));
        const alpha = Math.max(0, Math.pow(1 - prog, isWillow ? 1.35 : 1.7));
        const strokeCol = isWillow ? `rgba(255,204,96,${alpha * 0.85})` : hsv(hue, 0.82, 1, alpha * 0.85);
        ctx.strokeStyle = strokeCol;
        ctx.lineWidth = 1.8;
        for (let s = 0; s < 22; s++) {
          const a = (s / 22) * Math.PI * 2 + (s % 3) * 0.08;
          const layer = (s % 3 === 0) ? 0.58 : 1.0;
          const grav = prog * prog * (isWillow ? 58 : 34);
          const x1 = bx + Math.cos(a) * rad * layer * (isWillow ? 0.55 : 0.72);
          const y1 = by + Math.sin(a) * rad * layer * (isWillow ? 0.55 : 0.72) + grav * 0.58;
          const x2 = bx + Math.cos(a) * rad * layer;
          const y2 = by + Math.sin(a) * rad * layer + grav;
          ctx.beginPath(); ctx.moveTo(x1, y1); ctx.lineTo(x2, y2); ctx.stroke();
        }
        // Harbor water shimmer reflection
        const ry = wl + (wl - by) * 0.32;
        const rg = ctx.createRadialGradient(bx, ry, 2, bx, ry, rad * 0.9);
        rg.addColorStop(0, isWillow ? `rgba(255,190,82,${alpha * 0.36})` : hsv(hue, 0.82, 1, alpha * 0.34));
        rg.addColorStop(1, 'rgba(0,0,0,0)');
        ctx.fillStyle = rg;
        ctx.fillRect(bx - rad, wl, rad * 2, h - wl);
      }
      // Subtle city skyline silhouette along harbor edge
      ctx.fillStyle = '#070914';
      const bw = Math.max(12, Math.floor(w / 36));
      for (let i = 0; i * bw < w + bw; i++) {
        const bh = 8 + ((i * 37) % 28);
        ctx.fillRect(i * bw, wl - bh, bw - 1, bh);
      }
    } else if (theme === 'liquid-gold') {
      const g = ctx.createLinearGradient(0, 0, w, h);
      g.addColorStop(0, '#0d0a05');
      g.addColorStop(1, '#261a06');
      ctx.fillStyle = g;
      ctx.fillRect(0, 0, w, h);
      for (let i = 0; i < 7; i++) {
        const y = h * (0.10 + i * 0.14) + Math.sin(t * 0.7 + i) * 18;
        ctx.strokeStyle = i % 2 === 0 ? 'rgba(245,192,48,0.22)' : 'rgba(255,236,148,0.14)';
        ctx.lineWidth = 26;
        ctx.beginPath();
        ctx.moveTo(-20, y);
        ctx.bezierCurveTo(w * 0.35, y + Math.sin(t + i) * 45, w * 0.65, y - Math.cos(t + i) * 45, w + 20, y);
        ctx.stroke();
      }
      for (let i = 0; i < 26; i++) {
        const sx = (i * 89 + Math.sin(t + i) * 18) % w;
        const sy = h - ((i * 47 + t * 24) % h);
        const tw = 0.35 + 0.65 * Math.sin(t * 4.2 + i * 5);
        ctx.fillStyle = `rgba(255,232,140,${tw * 0.75})`;
        ctx.beginPath(); ctx.arc((sx + w) % w, sy, 2, 0, Math.PI * 2); ctx.fill();
      }
    } else if (theme === 'rgb-hyperdrive') {
      // RGB Prism: sleek obsidian glass + 3 glowing holographic iridescent silk ribbons
      ctx.fillStyle = '#090912';
      ctx.fillRect(0, 0, w, h);
      for (let i = 0; i < 3; i++) {
        const baseY = h * (0.24 + i * 0.26);
        const grad = ctx.createLinearGradient(0, 0, w, 0);
        grad.addColorStop(0.0, hsv((t * 0.10 + i * 0.31) % 1, 0.85, 1, 0.38));
        grad.addColorStop(0.5, hsv((t * 0.10 + i * 0.31 + 0.33) % 1, 0.85, 1, 0.44));
        grad.addColorStop(1.0, hsv((t * 0.10 + i * 0.31 + 0.66) % 1, 0.85, 1, 0.38));
        ctx.strokeStyle = grad;
        ctx.lineWidth = 26;
        ctx.beginPath();
        ctx.moveTo(-20, baseY);
        ctx.bezierCurveTo(
          w * 0.33, baseY + Math.sin(t * (0.65 + i * 0.15) + i * 2) * 58,
          w * 0.66, baseY - Math.cos(t * (0.55 + i * 0.12) + i) * 58,
          w + 20, baseY
        );
        ctx.stroke();
        ctx.strokeStyle = 'rgba(255,255,255,0.16)';
        ctx.lineWidth = 3;
        ctx.stroke();
      }
    } else if (theme === 'sakura-pink') {
      // Sakura Twilight: deep indigo -> rose mist, ivory-rose moon, swaying sakura bough & fluttering petals
      const g = ctx.createLinearGradient(0, 0, 0, h);
      g.addColorStop(0, '#070615');
      g.addColorStop(0.55, '#190a22');
      g.addColorStop(1, '#360f28');
      ctx.fillStyle = g;
      ctx.fillRect(0, 0, w, h);
      // Glowing rose-ivory full moon in upper-right
      const mx = w * 0.82, my = h * 0.26;
      const mg = ctx.createRadialGradient(mx, my, 4, mx, my, 85);
      mg.addColorStop(0, 'rgba(255,238,245,0.85)');
      mg.addColorStop(0.28, 'rgba(235,125,180,0.34)');
      mg.addColorStop(1, 'rgba(0,0,0,0)');
      ctx.fillStyle = mg;
      ctx.fillRect(0, 0, w, h);
      // Swaying cherry bough upper-left
      const br = Math.sin(t * 0.8) * 5;
      ctx.strokeStyle = 'rgba(22,10,24,0.85)';
      ctx.lineWidth = 6;
      ctx.beginPath();
      ctx.moveTo(-10, h * 0.04);
      ctx.quadraticCurveTo(w * 0.16, h * 0.16 + br * 0.4, w * 0.34, h * 0.22 + br);
      ctx.stroke();
      // Fluttering sakura petals
      for (let i = 0; i < 24; i++) {
        const px = ((w - ((i * 83 + t * (22 + (i % 4) * 8) + Math.sin(t + i) * 18) % w)) + w) % w;
        const py = (i * 53 + t * (16 + (i % 3) * 9)) % h;
        const fl = 0.45 + 0.55 * Math.abs(Math.cos(t * 1.7 + i * 2.1));
        ctx.save();
        ctx.translate(px, py);
        ctx.rotate(t * 1.1 + i);
        ctx.scale(1, fl);
        ctx.fillStyle = `rgba(255,${172 + (i % 4) * 18},224,0.72)`;
        ctx.beginPath();
        ctx.ellipse(0, 0, 5.5, 2.8, 0, 0, Math.PI * 2);
        ctx.fill();
        ctx.restore();
      }
    } else if (theme === 'purple-ocean') {
      // 3D Moonlit Purple Ocean: velvety twilight sky, lavender moon & shimmering perspective moonlight reflections
      const horY = h * 0.50;
      const g = ctx.createLinearGradient(0, 0, 0, horY);
      g.addColorStop(0, '#08041a');
      g.addColorStop(0.65, '#1d0a3c');
      g.addColorStop(1, '#441768');
      ctx.fillStyle = g;
      ctx.fillRect(0, 0, w, horY);
      // Lavender moon
      const mg = ctx.createRadialGradient(w * 0.5, horY * 0.48, 5, w * 0.5, horY * 0.48, 72);
      mg.addColorStop(0, 'rgba(246,232,255,0.88)');
      mg.addColorStop(0.28, 'rgba(182,110,255,0.36)');
      mg.addColorStop(1, 'rgba(0,0,0,0)');
      ctx.fillStyle = mg;
      ctx.fillRect(0, 0, w, horY);
      // Deep 3D ocean base
      const wg = ctx.createLinearGradient(0, horY, 0, h);
      wg.addColorStop(0, '#3a145c');
      wg.addColorStop(0.25, '#19083a');
      wg.addColorStop(1, '#09031c');
      ctx.fillStyle = wg;
      ctx.fillRect(0, horY, w, h - horY);
      // Perspective animated moonlight shimmer streaks across 3D water surface
      for (let i = 0; i < 34; i++) {
        const f = i / 34;
        const y = horY + Math.pow(f, 1.55) * (h - horY);
        const span = 18 + f * w * 0.24;
        const shift = Math.sin(t * (1.2 + f * 1.4) + i * 1.7) * (8 + f * 24);
        const alpha = (0.14 + 0.34 * (0.5 + 0.5 * Math.sin(t * 2.2 + i * 2.9))) * (0.4 + 0.6 * f);
        ctx.strokeStyle = `rgba(232,192,255,${alpha})`;
        ctx.lineWidth = 1.0 + f * 2.2;
        ctx.beginPath();
        ctx.moveTo(w * 0.5 - span * 0.5 + shift, y);
        ctx.lineTo(w * 0.5 + span * 0.5 + shift, y);
        ctx.stroke();
      }
    } else if (theme === 'cyber-synthwave') {
      const horY = h * 0.54;
      const sky = ctx.createLinearGradient(0, 0, 0, horY);
      sky.addColorStop(0, '#0b0422');
      sky.addColorStop(1, '#480a4e');
      ctx.fillStyle = sky;
      ctx.fillRect(0, 0, w, horY);
      // Retro sun
      const sr = Math.min(w, h) * 0.22;
      const sg = ctx.createLinearGradient(0, horY - sr * 1.4, 0, horY);
      sg.addColorStop(0, '#ffe042');
      sg.addColorStop(1, '#ff1e7a');
      ctx.fillStyle = sg;
      ctx.beginPath();
      ctx.arc(w * 0.5, horY - sr * 0.35, sr, 0, Math.PI * 2);
      ctx.fill();
      // Perspective neon grid
      ctx.fillStyle = '#0e041f';
      ctx.fillRect(0, horY, w, h - horY);
      ctx.strokeStyle = 'rgba(255,48,185,0.55)';
      ctx.lineWidth = 1.2;
      ctx.beginPath();
      ctx.moveTo(0, horY); ctx.lineTo(w, horY);
      for (let i = -8; i <= 8; i++) {
        ctx.moveTo(w * 0.5 + i * 34, horY);
        ctx.lineTo(w * 0.5 + i * 140, h);
      }
      for (let r = 0; r < 6; r++) {
        const p = (r / 6 + t * 0.25) % 1;
        const gy = horY + p * p * (h - horY);
        ctx.moveTo(0, gy); ctx.lineTo(w, gy);
      }
      ctx.stroke();
    } else if (theme === 'volcanic-lava') {
      const pulse = 0.78 + 0.22 * Math.sin(t * 2.1);
      ctx.strokeStyle = `rgba(255,78,18,${0.55 * pulse})`;
      ctx.lineWidth = 8;
      ctx.beginPath();
      ctx.moveTo(0, h * 0.85); ctx.lineTo(w * 0.22, h * 0.52); ctx.lineTo(w * 0.45, h * 0.70); ctx.lineTo(w * 0.68, h * 0.32); ctx.lineTo(w, h * 0.58);
      ctx.moveTo(w * 0.14, h * 0.15); ctx.lineTo(w * 0.36, h * 0.44); ctx.lineTo(w * 0.58, h * 0.26); ctx.lineTo(w * 0.82, h * 0.78);
      ctx.stroke();
      ctx.strokeStyle = `rgba(255,212,72,${0.65 * pulse})`;
      ctx.lineWidth = 2;
      ctx.stroke();
      for (let i = 0; i < 24; i++) {
        const sx = (i * 83 + Math.sin(t * 1.4 + i) * 20) % w;
        const sy = h - ((i * 53 + t * 32) % h);
        ctx.fillStyle = 'rgba(255,165,45,0.75)';
        ctx.fillRect((sx + w) % w, sy, 2.5, 2.5);
      }
    } else if (theme === 'cosmic-blackhole') {
      const cx = w * 0.5, cy = h * 0.48;
      for (let i = 0; i < 42; i++) {
        const sx = (i * 113 + 17) % w, sy = (i * 67 + 23) % h;
        const tw = 0.35 + 0.65 * Math.sin(t * 2.5 + i * 4);
        ctx.fillStyle = `rgba(205,222,255,${tw * 0.65})`;
        ctx.fillRect(sx, sy, 2, 2);
      }
      const rx = Math.min(w, h) * 0.42, ry = rx * 0.18, hr = Math.min(w, h) * 0.15;
      ctx.strokeStyle = 'rgba(255,142,42,0.72)';
      ctx.lineWidth = 10;
      ctx.beginPath(); ctx.ellipse(cx, cy, rx, ry, 0, 0, Math.PI * 2); ctx.stroke();
      ctx.strokeStyle = 'rgba(255,210,112,0.85)';
      ctx.lineWidth = 3;
      ctx.beginPath(); ctx.arc(cx, cy, hr + 4, 0, Math.PI * 2); ctx.stroke();
      ctx.fillStyle = '#000000';
      ctx.beginPath(); ctx.arc(cx, cy, hr, 0, Math.PI * 2); ctx.fill();
      ctx.strokeStyle = 'rgba(255,224,148,0.88)';
      ctx.lineWidth = 4;
      ctx.beginPath(); ctx.ellipse(cx, cy, rx, ry, 0, 0.08, Math.PI - 0.08); ctx.stroke();
    } else if (theme === 'rainy-lofi') {
      const g = ctx.createLinearGradient(0, 0, 0, h);
      g.addColorStop(0, '#070a18');
      g.addColorStop(1, '#191228');
      ctx.fillStyle = g;
      ctx.fillRect(0, 0, w, h);
      // Soft blurred city bokeh
      const cols = ['rgba(255,176,78,0.18)', 'rgba(68,195,255,0.18)', 'rgba(248,96,158,0.18)', 'rgba(170,120,255,0.16)'];
      for (let i = 0; i < 16; i++) {
        const bx = ((i * 113 + 37) % w);
        const by = h * 0.35 + ((i * 59) % (h * 0.60));
        const br = 18 + (i % 4) * 12;
        const rg = ctx.createRadialGradient(bx, by, 1, bx, by, br);
        rg.addColorStop(0, cols[i % cols.length]);
        rg.addColorStop(1, 'rgba(0,0,0,0)');
        ctx.fillStyle = rg;
        ctx.fillRect(bx - br, by - br, br * 2, br * 2);
      }
      // Sticky sliding raindrops downward with trails
      for (let i = 0; i < 24; i++) {
        const raw = t * (0.14 + (i % 5) * 0.03) + i * 0.37;
        const sticky = raw + Math.sin(raw * Math.PI * 2) * 0.08;
        const dy = ((sticky % 1) + 1) % 1 * (h + 40) - 20;
        const dx = ((i * 89 + 23) % w) + Math.sin(dy * 0.03 + i) * 5;
        ctx.strokeStyle = 'rgba(180,215,255,0.14)';
        ctx.lineWidth = 1.2;
        ctx.beginPath(); ctx.moveTo(dx, Math.max(0, dy - 38)); ctx.lineTo(dx, dy); ctx.stroke();
        ctx.fillStyle = 'rgba(205,230,255,0.45)';
        ctx.beginPath(); ctx.ellipse(dx, dy, 2.2, 3.2, 0, 0, Math.PI * 2); ctx.fill();
      }
    } else if (theme === 'biolum-abyss') {
      const g = ctx.createLinearGradient(0, 0, 0, h);
      g.addColorStop(0, '#061a2c');
      g.addColorStop(1, '#020612');
      ctx.fillStyle = g;
      ctx.fillRect(0, 0, w, h);
      for (let j = 0; j < 3; j++) {
        const jx = w * (0.24 + j * 0.28) + Math.sin(t * 0.3 + j * 2) * 24;
        const jy = h * (0.38 + (j % 2) * 0.20) + Math.cos(t * 0.4 + j) * 14;
        const pulse = Math.sin(t * 1.8 + j * 2.1);
        const rx = 20 + pulse * 3;
        ctx.strokeStyle = j === 1 ? 'rgba(130,115,255,0.65)' : 'rgba(38,240,215,0.65)';
        ctx.lineWidth = 2.2;
        ctx.beginPath(); ctx.arc(jx, jy, rx, Math.PI, 0); ctx.stroke();
        for (let k = -2; k <= 2; k++) {
          ctx.beginPath();
          ctx.moveTo(jx + k * 6, jy);
          ctx.quadraticCurveTo(jx + k * 6 + Math.sin(t * 2 + k) * 8, jy + 22, jx + k * 5, jy + 44);
          ctx.stroke();
        }
      }
    } else if (theme === 'storm-clouds') {
      ctx.fillStyle = '#090d1a';
      ctx.fillRect(0, 0, w, h);
      const cyc = 5.6;
      const sid = Math.floor(t / cyc);
      const lt = t % cyc;
      const flash = Math.exp(-lt * 9.5) + Math.exp(-Math.abs(lt - 0.14) * 30) * 0.7;
      if (flash > 0.04) {
        const bx = w * (0.20 + ((sid * 37) % 60) * 0.01);
        const rg = ctx.createRadialGradient(bx, h * 0.14, 4, bx, h * 0.14, w * 0.45);
        rg.addColorStop(0, `rgba(145,190,255,${Math.min(0.45, flash * 0.38)})`);
        rg.addColorStop(1, 'rgba(0,0,0,0)');
        ctx.fillStyle = rg;
        ctx.fillRect(0, 0, w, h);
        ctx.strokeStyle = `rgba(235,246,255,${Math.min(1, flash)})`;
        ctx.lineWidth = 2;
        ctx.beginPath();
        let px = bx, py = h * 0.06;
        ctx.moveTo(px, py);
        for (let s = 1; s <= 6; s++) {
          px += (((sid * 17 + s * 29) % 40) - 20);
          py = h * (0.06 + s * 0.14);
          ctx.lineTo(px, py);
        }
        ctx.stroke();
      }
    }

    ctx.restore();
  }

  function attachToTerminals() {
    const containers = document.querySelectorAll('.terminal-outer-container');
    const cfg = getCfg();
    const fStr = (cfg.hue !== 0 || cfg.sat !== 100) ? `hue-rotate(${cfg.hue}deg) saturate(${cfg.sat}%)` : 'none';
    containers.forEach((el) => {
      if (el.querySelector(':scope > canvas.trippy-vscode-canvas')) return;
      const cv = document.createElement('canvas');
      cv.className = 'trippy-vscode-canvas';
      cv.style.filter = fStr;
      el.insertBefore(cv, el.firstChild);
      canvases.add(cv);
    });
  }

  const obs = new MutationObserver(() => attachToTerminals());
  if (document.body) obs.observe(document.body, { childList: true, subtree: true });
  else window.addEventListener('DOMContentLoaded', () => { attachToTerminals(); obs.observe(document.body, { childList: true, subtree: true }); });

  applyCssVars();
  attachToTerminals();

  // Live-reload theme & slider changes from trippy-vscode-config.json (connect-src 'self')
  function pollConfig() {
    try {
      fetch('./trippy-vscode-config.json?t=' + Date.now(), { cache: 'no-store' })
        .then(function (r) { return r.ok ? r.json() : null; })
        .then(function (json) {
          if (json && typeof json === 'object') {
            window.__TRIPPY_VSCODE_CONFIG = json;
            applyCssVars();
          }
        })
        .catch(function () {});
    } catch (e) {}
  }
  setInterval(pollConfig, 1800);

  let lastFrame = 0;
  let animTime = 0;
  function tick(now) {
    requestAnimationFrame(tick);
    if (document.hidden) return;
    if (now - lastFrame < 33) return; // smooth ~30fps cap for ultra-low CPU
    const dt = lastFrame > 0 ? Math.min(0.1, (now - lastFrame) * 0.001) : 0.033;
    lastFrame = now;
    const cfg = getCfg();
    animTime += dt * Math.max(0.1, Math.min(2.0, cfg.speed));
    const t = animTime;
    canvases.forEach((cv) => {
      if (!cv.isConnected) { canvases.delete(cv); return; }
      const rect = cv.getBoundingClientRect();
      const w = Math.max(1, Math.floor(rect.width));
      const h = Math.max(1, Math.floor(rect.height));
      if (cv.width !== w || cv.height !== h) { cv.width = w; cv.height = h; }
      const ctx = cv.getContext('2d');
      if (ctx) renderTheme(ctx, w, h, t, cfg);
    });
  }
  requestAnimationFrame(tick);
})();

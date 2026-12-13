/* Trippy Terminal — VS Code Animated Terminal Canvas Engine (All 12 Themes)
 * Loaded via Custom CSS and JS Loader (be5invis.vscode-custom-css)
 */
(function () {
  if (window.__TRIPPY_VSCODE_INIT) return;
  window.__TRIPPY_VSCODE_INIT = true;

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
      // Cozy Campfire (no snow!)
      const sky = ctx.createLinearGradient(0, 0, 0, h);
      sky.addColorStop(0, '#070918');
      sky.addColorStop(1, '#140c0e');
      ctx.fillStyle = sky;
      ctx.fillRect(0, 0, w, h);
      // Stars
      for (let i = 0; i < 36; i++) {
        const sx = ((i * 97 + 19) % w);
        const sy = ((i * 53 + 11) % (h * 0.55));
        const tw = 0.35 + 0.65 * Math.sin(t * 2.3 + i * 3.1);
        ctx.fillStyle = `rgba(230,238,255,${tw * 0.55})`;
        ctx.fillRect(sx, sy, 2, 2);
      }
      const cx = w * 0.5, cy = h * 0.72;
      const flick = 0.88 + 0.12 * Math.sin(t * 6.8) * Math.cos(t * 4.1);
      // Radial hearth glow
      const rg = ctx.createRadialGradient(cx, cy - 10, 8, cx, cy - 10, Math.min(w, h) * 0.58);
      rg.addColorStop(0, `rgba(255,140,36,${0.48 * flick})`);
      rg.addColorStop(0.45, `rgba(210,72,18,${0.20 * flick})`);
      rg.addColorStop(1, 'rgba(0,0,0,0)');
      ctx.fillStyle = rg;
      ctx.fillRect(0, 0, w, h);
      // Stone ring + logs
      ctx.fillStyle = 'rgba(72,48,38,0.85)';
      for (let s = 0; s < 7; s++) {
        const a = -0.2 + (s / 6) * (Math.PI + 0.4);
        ctx.beginPath();
        ctx.ellipse(cx + Math.cos(a) * 46, cy + 16 + Math.sin(a) * 10, 9, 5, 0, 0, Math.PI * 2);
        ctx.fill();
      }
      ctx.strokeStyle = '#5c2e16';
      ctx.lineWidth = 7;
      ctx.lineCap = 'round';
      ctx.beginPath();
      ctx.moveTo(cx - 34, cy + 16); ctx.lineTo(cx + 34, cy + 6);
      ctx.moveTo(cx - 34, cy + 6);  ctx.lineTo(cx + 34, cy + 16);
      ctx.stroke();
      // Dancing multi-layer flames
      const sway = Math.sin(t * 5.2) * 6;
      const drawFlame = (rx, ry, col) => {
        ctx.fillStyle = col;
        ctx.beginPath();
        ctx.moveTo(cx - rx, cy + 8);
        ctx.quadraticCurveTo(cx - rx * 0.8, cy - ry * 0.6, cx + sway * (ry / 60), cy - ry);
        ctx.quadraticCurveTo(cx + rx * 0.8, cy - ry * 0.6, cx + rx, cy + 8);
        ctx.closePath();
        ctx.fill();
      };
      drawFlame(28, 68 * flick, 'rgba(245,62,14,0.78)');
      drawFlame(18, 48 * flick, 'rgba(255,152,24,0.85)');
      drawFlame(9,  28 * flick, 'rgba(255,238,162,0.92)');
      // Rising sparks & fireflies
      for (let i = 0; i < 24; i++) {
        const p = ((t * (0.18 + (i % 4) * 0.05) + i * 0.19) % 1);
        const sx = cx + Math.sin(t * 1.8 + i * 2.3) * (20 + p * 65) + ((i % 2 === 0 ? 1 : -1) * (i % 5) * 6);
        const sy = cy - p * (h * 0.65);
        ctx.fillStyle = `rgba(255,196,72,${(1 - p) * 0.85})`;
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
      for (let b = 0; b < 4; b++) {
        const cycle = 3.2 + b * 0.35;
        const lt = (t + b * 1.1) % cycle;
        const bid = Math.floor((t + b * 1.1) / cycle) + b * 13;
        const bx = (((bid * 97) % 72) + 14) * 0.01 * w;
        const by = (((bid * 53) % 45) + 15) * 0.01 * h;
        const prog = lt / cycle;
        const hue = (bid * 0.27) % 1;
        const rad = Math.min(w, h) * 0.22 * (1 - Math.exp(-prog * 4.5));
        const alpha = Math.max(0, Math.pow(1 - prog, 1.5));
        ctx.strokeStyle = hsv(hue, 0.85, 1, alpha * 0.85);
        ctx.lineWidth = 2;
        for (let s = 0; s < 18; s++) {
          const a = (s / 18) * Math.PI * 2;
          const grav = prog * prog * 42;
          ctx.beginPath();
          ctx.moveTo(bx + Math.cos(a) * rad * 0.65, by + Math.sin(a) * rad * 0.65 + grav * 0.7);
          ctx.lineTo(bx + Math.cos(a) * rad, by + Math.sin(a) * rad + grav);
          ctx.stroke();
        }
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
      const cx = w * 0.5, cy = h * 0.5;
      const maxR = Math.hypot(cx, cy);
      for (let i = 0; i < 42; i++) {
        const a = (i / 42) * Math.PI * 2;
        const p = (t * (0.45 + (i % 5) * 0.08) + i * 0.17) % 1;
        const r1 = p * maxR * 0.85;
        const r2 = r1 + 14 + p * 48;
        ctx.strokeStyle = hsv((i / 42) + t * 0.15, 0.9, 1, p * 0.78);
        ctx.lineWidth = 2;
        ctx.beginPath();
        ctx.moveTo(cx + Math.cos(a) * r1, cy + Math.sin(a) * r1);
        ctx.lineTo(cx + Math.cos(a) * r2, cy + Math.sin(a) * r2);
        ctx.stroke();
      }
    } else if (theme === 'sakura-pink') {
      const g = ctx.createLinearGradient(0, 0, 0, h);
      g.addColorStop(0, '#180715');
      g.addColorStop(1, '#3b0c2d');
      ctx.fillStyle = g;
      ctx.fillRect(0, 0, w, h);
      for (let i = 0; i < 28; i++) {
        const px = ((w - ((i * 73 + t * (28 + (i % 4) * 10)) % w)) + w) % w;
        const py = (i * 47 + t * (20 + (i % 3) * 12)) % h;
        ctx.save();
        ctx.translate(px, py);
        ctx.rotate(t * 1.4 + i);
        ctx.fillStyle = `rgba(255,${155 + (i % 4) * 20},215,0.68)`;
        ctx.beginPath();
        ctx.ellipse(0, 0, 6, 3.2, 0, 0, Math.PI * 2);
        ctx.fill();
        ctx.restore();
      }
    } else if (theme === 'purple-ocean') {
      const g = ctx.createLinearGradient(0, 0, 0, h);
      g.addColorStop(0, '#0d0522');
      g.addColorStop(0.5, '#2b0d4e');
      g.addColorStop(1, '#120528');
      ctx.fillStyle = g;
      ctx.fillRect(0, 0, w, h);
      // Lavender moon
      const mg = ctx.createRadialGradient(w * 0.5, h * 0.24, 6, w * 0.5, h * 0.24, 72);
      mg.addColorStop(0, 'rgba(242,226,255,0.75)');
      mg.addColorStop(0.3, 'rgba(182,110,255,0.35)');
      mg.addColorStop(1, 'rgba(0,0,0,0)');
      ctx.fillStyle = mg;
      ctx.fillRect(0, 0, w, h);
      // 5 rolling purple water waves
      for (let wi = 0; wi < 5; wi++) {
        const baseY = h * (0.48 + wi * 0.11);
        const dir = wi % 2 === 0 ? 1 : -1;
        ctx.beginPath();
        ctx.moveTo(0, h);
        for (let x = 0; x <= w + 16; x += 16) {
          const wy = baseY + Math.sin(x * (0.012 + wi * 0.003) + t * (0.9 + wi * 0.35) * dir + wi * 2) * (8 + wi * 3);
          ctx.lineTo(x, wy);
        }
        ctx.lineTo(w, h);
        ctx.closePath();
        ctx.fillStyle = `rgba(${42 + wi * 16},${14 + wi * 8},${92 + wi * 24},0.72)`;
        ctx.fill();
        ctx.strokeStyle = `rgba(225,185,255,${0.25 + wi * 0.08})`;
        ctx.lineWidth = 1.6;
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
    }

    ctx.restore();
  }

  const canvases = new Set();

  function attachToTerminals() {
    const containers = document.querySelectorAll('.terminal-outer-container');
    containers.forEach((el) => {
      if (el.querySelector(':scope > canvas.trippy-vscode-canvas')) return;
      const cv = document.createElement('canvas');
      cv.className = 'trippy-vscode-canvas';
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

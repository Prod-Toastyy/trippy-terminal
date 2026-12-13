// Trippy Terminal Unified Live Statusline (Claude Code + Antigravity / Gemini CLI)
// Reads activeTheme & statusBarWidgets live from ~/.trippy-terminal/state.json on every redraw!
// Default output format:
//   ⟦📁 dark_tides 🌿 branch⟧ ✧ ⟦🧊 ●●○○○○○○○○ 20%⟧ ⋆ ⟦🤖 Opus 5.5⟧ ˚ ⟦⏳ 5h 89%⟧ ❀ ⟦💸 ~$4.01⟧
const fs = require('fs');
const path = require('path');

const home = process.env.USERPROFILE || process.env.HOME || '';

function readTrippyState() {
  try {
    const statePath = path.join(home, '.trippy-terminal', 'state.json');
    if (fs.existsSync(statePath)) {
      return JSON.parse(fs.readFileSync(statePath, 'utf8')) || {};
    }
  } catch {}
  return {};
}

function resolveActiveTheme(state) {
  const arg = (process.argv[2] || '').trim().toLowerCase();
  if (arg && arg !== 'auto') return arg;
  if (state && typeof state.activeTheme === 'string' && state.activeTheme && state.activeTheme !== 'default') {
    return state.activeTheme.toLowerCase();
  }
  return 'trippy-aurora';
}

function resolveWidgets(state) {
  const w = (state && state.statusBarWidgets && typeof state.statusBarWidgets === 'object')
    ? state.statusBarWidgets
    : {};
  const flag = (k, def) => (typeof w[k] === 'boolean' ? w[k] : def);
  return {
    folder: flag('folder', true),
    branch: flag('branch', true),
    contextBar: flag('contextBar', true),
    contextEmoji: flag('contextEmoji', true),
    model: flag('model', true),
    rateLimit5h: flag('rateLimit5h', true),
    cost: flag('cost', true),
    clock: flag('clock', false),
    sparkles: flag('sparkles', true),
  };
}

const THEMES = {
  'trippy-aurora': {
    stops: [[210, 95, 255], [45, 225, 245], [255, 85, 195], [115, 245, 200]],
    seps: ['\u2727', '\u22C6', '\u02DA', '\u2740'],
    stages: [
      ['\u{1F9CD}', '\u{1F636}', '\u{1FAE5}', '\u{1F610}', '\u{1F642}'],
      ['\u{1F9CA}', '\u2744\uFE0F', '\u2603\uFE0F', '\u{1F976}'],
      ['\u{1F525}', '\u{1F336}\uFE0F', '\u{1F975}', '\u{1F4A5}'],
      ['\u{1F914}', '\u{1F9E0}', '\u{1F92F}', '\u{1F9D0}'],
    ],
  },
  'pixel-snow': {
    stops: [[255, 52, 78], [255, 208, 92], [52, 242, 132], [115, 195, 255]],
    seps: ['\u2744', '\u2745', '\u2746', '\u273B'],
    stages: [
      ['\u{1FAE5}', '\u{1F636}', '\u{1F642}'],
      ['\u2744\uFE0F', '\u{1F9CA}', '\u2603\uFE0F', '\u26C4', '\u{1F427}', '\u{1F328}\uFE0F'],
      ['\u{1F525}', '\u{1F336}\uFE0F', '\u{1F975}', '\u2668\uFE0F'],
      ['\u{1F914}', '\u{1F9E0}', '\u{1F92F}', '\u{1F9D0}'],
    ],
  },
  'matrix-aurora': {
    stops: [[20, 255, 110], [0, 235, 190], [125, 110, 255], [0, 220, 95], [165, 255, 205]],
    seps: ['\uFF71', '\uFF76', '\uFF80', '\uFF7C'],
    stages: [
      ['\u{1F4A4}', '\u{1F48A}'],
      ['\u{1F50B}', '\u{1F576}\uFE0F', '\u{1F4DF}', '\u{1F49A}'],
      ['\u26A1', '\u{1F9EC}', '\u{1F513}', '\u{1F47E}'],
      ['\u{1F9E0}', '\u{1F92F}', '\u{1F441}\uFE0F', '\u{1F300}'],
    ],
  },
  'winter-campfire': {
    stops: [[255, 58, 52], [255, 138, 42], [255, 218, 96], [52, 232, 124]],
    seps: ['\u2727', '\u2738', '\u02DA', '\u2734'],
    stages: [
      ['\u{1FAB5}', '\u{1FAA8}'],
      ['\u{1F56F}\uFE0F', '\u2728', '\u{1F525}'],
      ['\u{1F525}', '\u{1F3D5}\uFE0F', '\u{1F387}', '\u2604\uFE0F'],
      ['\u{1F30B}', '\u{1F4A5}', '\u2600\uFE0F', '\u{1F92F}'],
    ],
  },
  'midnight-fireworks': {
    stops: [[255, 70, 120], [255, 210, 65], [65, 230, 255], [190, 95, 255], [255, 120, 50]],
    seps: ['\u2726', '\u2734', '\u2738', '\u2727'],
    stages: [
      ['\u{1F9E8}', '\u{1F56F}\uFE0F'],
      ['\u{1F680}', '\u2728', '\u{1F320}'],
      ['\u{1F386}', '\u{1F387}', '\u{1F4A5}'],
      ['\u{1F30C}', '\u{1F387}', '\u{1F386}', '\u{1F92F}'],
    ],
  },
  'liquid-gold': {
    stops: [[255, 215, 70], [255, 175, 30], [255, 245, 175], [218, 152, 24]],
    seps: ['\u25C6', '\u2726', '\u25C7', '\u2727'],
    stages: [
      ['\u{1FAA8}', '\u{1FA99}'],
      ['\u{1FA99}', '\u{1F3C5}', '\u2728'],
      ['\u{1F3C6}', '\u{1F451}', '\u{1F49B}'],
      ['\u{1F48E}', '\u{1F451}', '\u{1F31F}', '\u2600\uFE0F'],
    ],
  },
  'rgb-hyperdrive': {
    stops: [[255, 45, 75], [255, 175, 25], [60, 245, 110], [35, 210, 255], [175, 75, 255], [255, 65, 195]],
    seps: ['\u2727', '\u22C6', '\u02DA', '\u2740'],
    stages: [
      ['\u{1F642}', '\u{1F60E}', '\u{1F929}'],
      ['\u{1F6F8}', '\u26A1', '\u{1F308}', '\u{1F4AB}'],
      ['\u{1F680}', '\u{1F525}', '\u{1F4A5}', '\u{1F975}'],
      ['\u{1F9E0}', '\u{1F92F}', '\u{1F30C}', '\u{1F441}\uFE0F'],
    ],
  },
  'sakura-pink': {
    stops: [[255, 80, 165], [255, 150, 205], [255, 212, 234], [235, 60, 150]],
    seps: ['\u273F', '\u2727', '\u02DA', '\u2740'],
    stages: [
      ['\u{1F331}', '\u{1F33F}'],
      ['\u{1F337}', '\u{1FAB7}', '\u{1F380}'],
      ['\u{1F338}', '\u{1F33A}', '\u{1F496}'],
      ['\u{1F338}', '\u{1F490}', '\u2728', '\u{1F98B}'],
    ],
  },
  'purple-ocean': {
    stops: [[180, 95, 255], [125, 80, 255], [225, 145, 255], [140, 55, 225]],
    seps: ['\u2248', '\u2727', '\u223C', '\u02DA'],
    stages: [
      ['\u{1F4A7}', '\u{1FAE7}'],
      ['\u{1F30A}', '\u{1F41A}', '\u{1F319}'],
      ['\u{1F30A}', '\u{1F300}', '\u26A1'],
      ['\u{1F32A}\uFE0F', '\u{1F30A}', '\u{1F315}', '\u{1F52E}'],
    ],
  },
  'cyber-synthwave': {
    stops: [[255, 42, 165], [255, 165, 40], [30, 235, 255], [185, 60, 255]],
    seps: ['\u25B2', '\u2727', '\u25B3', '\u02DA'],
    stages: [
      ['\u{1F4FC}', '\u{1F4BE}'],
      ['\u{1F579}\uFE0F', '\u{1F576}\uFE0F', '\u{1F306}'],
      ['\u{1F3CE}\uFE0F', '\u26A1', '\u{1F307}'],
      ['\u{1F680}', '\u{1F4A5}', '\u{1F92F}', '\u{1F30C}'],
    ],
  },
  'volcanic-lava': {
    stops: [[255, 55, 20], [255, 135, 20], [255, 225, 85], [215, 30, 15]],
    seps: ['\u25C8', '\u2739', '\u02DA', '\u2727'],
    stages: [
      ['\u{1FAA8}', '\u26F0\uFE0F'],
      ['\u{1F4A8}', '\u2668\uFE0F', '\u{1F525}'],
      ['\u{1F30B}', '\u{1F525}', '\u2604\uFE0F'],
      ['\u{1F30B}', '\u{1F4A5}', '\u2600\uFE0F', '\u{1F92F}'],
    ],
  },
  'cosmic-blackhole': {
    stops: [[255, 175, 70], [255, 105, 35], [135, 175, 255], [185, 110, 255]],
    seps: ['\u2726', '\u22C6', '\u2727', '\u02DA'],
    stages: [
      ['\u{1F311}', '\u2728'],
      ['\u{1F319}', '\u{1FA90}', '\u{1F320}'],
      ['\u2600\uFE0F', '\u{1F4AB}', '\u{1F30C}'],
      ['\u{1F573}\uFE0F', '\u{1F300}', '\u{1F30C}', '\u{1F92F}'],
    ],
  },
  'rainy-lofi': {
    stops: [[102, 217, 239], [168, 132, 255], [238, 108, 168], [255, 188, 102]],
    seps: ['\u2727', '\u02DA', '\u22C6', '\u2740'],
    stages: [
      ['\u2601\uFE0F', '\u{1F327}\uFE0F'],
      ['\u{1F4A7}', '\u2614', '\u{1F303}'],
      ['\u26C8\uFE0F', '\u{1F30A}', '\u26A1'],
      ['\u{1F32A}\uFE0F', '\u26A1', '\u{1F9E0}', '\u{1F92F}'],
    ],
  },
  'biolum-abyss': {
    stops: [[40, 240, 210], [48, 168, 255], [138, 92, 255], [16, 215, 175]],
    seps: ['\u2248', '\u2727', '\u02DA', '\u223C'],
    stages: [
      ['\u{1FAE7}', '\u{1F4A7}'],
      ['\u{1FABC}', '\u{1F30A}', '\u{1F41F}'],
      ['\u{1FABC}', '\u{1F991}', '\u2728'],
      ['\u{1F419}', '\u{1F300}', '\u{1F9E0}', '\u{1F92F}'],
    ],
  },
  'storm-clouds': {
    stops: [[138, 180, 255], [186, 212, 255], [122, 136, 220], [235, 242, 255]],
    seps: ['\u26A1', '\u2727', '\u02DA', '\u22C6'],
    stages: [
      ['\u2601\uFE0F', '\u{1F32B}\uFE0F'],
      ['\u{1F327}\uFE0F', '\u26C8\uFE0F', '\u{1F329}\uFE0F'],
      ['\u26A1', '\u{1F329}\uFE0F', '\u{1F32A}\uFE0F'],
      ['\u26A1', '\u{1F4A5}', '\u{1F9E0}', '\u{1F92F}'],
    ],
  },
};

function prettyModel(rawName) {
  if (!rawName) return 'AI';
  const m = /(fable|opus|sonnet|haiku)-(\d+)-(\d+)/i.exec(rawName);
  if (m) return m[1].charAt(0).toUpperCase() + m[1].slice(1) + ' ' + m[2] + '.' + m[3];
  return rawName;
}

function getGitBranch(dir) {
  try {
    let cur = dir;
    for (let i = 0; i < 6; i++) {
      const headPath = path.join(cur, '.git', 'HEAD');
      if (fs.existsSync(headPath)) {
        const head = fs.readFileSync(headPath, 'utf8').trim();
        return head.startsWith('ref: refs/heads/') ? head.slice(16) : head.slice(0, 7);
      }
      const parent = path.dirname(cur);
      if (parent === cur) break;
      cur = parent;
    }
  } catch {}
  return '';
}

function keyShape(obj, depth = 0) {
  if (depth > 3 || obj === null || obj === undefined) return typeof obj;
  if (Array.isArray(obj)) return obj.length > 0 ? [keyShape(obj[0], depth + 1)] : [];
  if (typeof obj === 'object') {
    const out = {};
    for (const k of Object.keys(obj)) out[k] = keyShape(obj[k], depth + 1);
    return out;
  }
  return typeof obj;
}

function recordKeyShape(data) {
  try {
    if (!data || typeof data !== 'object' || Object.keys(data).length === 0) return;
    const p = path.join(home, '.trippy-terminal', 'last-cli-keys.json');
    fs.writeFileSync(p, JSON.stringify(keyShape(data), null, 2), 'utf8');
  } catch {}
}

function parsePctObj(obj) {
  if (!obj || typeof obj !== 'object') return null;
  // Prefer remaining % (hourglass ⏳ drains from 100% -> 0%, matching Antigravity CLI & quota bars)
  const remFracKeys = ['remaining_fraction', 'remainingFraction'];
  for (const k of remFracKeys) {
    if (obj[k] !== undefined && obj[k] !== null) {
      const n = Number(obj[k]);
      if (Number.isFinite(n)) return Math.max(0, Math.min(100, Math.round((n <= 1 ? n : n / 100) * 100)));
    }
  }
  const remPctKeys = ['remaining_percentage', 'percentRemaining', 'remainingPercent'];
  for (const k of remPctKeys) {
    if (obj[k] !== undefined && obj[k] !== null) {
      const n = Number(obj[k]);
      if (Number.isFinite(n)) return Math.max(0, Math.min(100, Math.round(n)));
    }
  }
  // Convert used % / utilization (e.g. Claude Code rate_limits.five_hour.used_percentage) to remaining %
  const usedKeys = ['used_percentage', 'percentUsed', 'percent_used', 'usedPercent', 'percentage', 'percent'];
  for (const k of usedKeys) {
    if (obj[k] !== undefined && obj[k] !== null) {
      const n = Number(obj[k]);
      if (Number.isFinite(n)) return Math.max(0, Math.min(100, Math.round(100 - n)));
    }
  }
  const fracKeys = ['utilization', 'used_fraction', 'usedFraction'];
  for (const k of fracKeys) {
    if (obj[k] !== undefined && obj[k] !== null) {
      const n = Number(obj[k]);
      if (Number.isFinite(n)) return Math.max(0, Math.min(100, Math.round((1 - (n <= 1 ? n : n / 100)) * 100)));
    }
  }
  return null;
}

function parseResetSec(val) {
  if (val === undefined || val === null || val === '') return null;
  if (typeof val === 'string' && isNaN(Number(val))) {
    const ms = Date.parse(val);
    return Number.isFinite(ms) ? Math.floor(ms / 1000) : null;
  }
  const n = Number(val);
  if (!Number.isFinite(n) || n <= 0) return null;
  return n > 1e12 ? Math.floor(n / 1000) : Math.floor(n);
}

function extractRateLimit(data) {
  // 1. Antigravity / Gemini CLI quota buckets:
  //    quota["gemini-5h"], quota["3p-5h"], quota["gemini-weekly"], quota["3p-weekly"]
  if (data.quota && typeof data.quota === 'object') {
    const modelStr = String((data.model && (data.model.id || data.model.display_name)) || data.model || '').toLowerCase();
    const isGemini = modelStr.includes('gemini');
    const bucketOrder = isGemini
      ? [['gemini-5h', '5h'], ['3p-5h', '5h'], ['gemini-weekly', '7d'], ['3p-weekly', '7d']]
      : [['3p-5h', '5h'], ['gemini-5h', '5h'], ['3p-weekly', '7d'], ['gemini-weekly', '7d']];
    for (const [key, label] of bucketOrder) {
      const bucket = data.quota[key];
      if (!bucket || typeof bucket !== 'object' || bucket.disabled === true) continue;
      const p = parsePctObj(bucket);
      if (p !== null) {
        let resetsAt = parseResetSec(bucket.reset_time ?? bucket.resets_at ?? bucket.resetsAt);
        if (!resetsAt && Number.isFinite(Number(bucket.reset_in_seconds)) && Number(bucket.reset_in_seconds) > 0) {
          resetsAt = Math.floor(Date.now() / 1000) + Math.round(Number(bucket.reset_in_seconds));
        }
        return { label, pct: p, resetsAt };
      }
    }
  }

  // 2. Claude Code & other CLI rate_limits objects/arrays
  const sources = [
    data.rate_limits, data.rateLimits,
    data.usage?.rate_limits, data.usage?.rateLimits,
    data.limits, data.session?.rate_limits
  ].filter(Boolean);

  for (const rl of sources) {
    if (Array.isArray(rl)) {
      const fh = rl.find(r => r && /^(five_hour|5h|fiveHour)$/i.test(String(r.kind || r.window || r.name || '')));
      const p = parsePctObj(fh);
      if (p !== null) return { label: '5h', pct: p, resetsAt: parseResetSec(fh.resets_at ?? fh.resetsAt ?? fh.reset_time) };
      const sd = rl.find(r => r && /^(seven_day|7d|sevenDay)$/i.test(String(r.kind || r.window || r.name || '')));
      const ps = parsePctObj(sd);
      if (ps !== null) return { label: '7d', pct: ps, resetsAt: parseResetSec(sd.resets_at ?? sd.resetsAt ?? sd.reset_time) };
    } else if (typeof rl === 'object') {
      const fh = rl.five_hour || rl['5h'] || rl.fiveHour;
      const p = parsePctObj(fh);
      if (p !== null) return { label: '5h', pct: p, resetsAt: parseResetSec(fh.resets_at ?? fh.resetsAt ?? fh.reset_time) };
      const sd = rl.seven_day || rl['7d'] || rl.sevenDay;
      const ps = parsePctObj(sd);
      if (ps !== null) return { label: '7d', pct: ps, resetsAt: parseResetSec(sd.resets_at ?? sd.resetsAt ?? sd.reset_time) };
    }
  }

  // 3. Direct quota / five_hour objects
  const directFh = parsePctObj(data.five_hour || data.quota?.five_hour);
  if (directFh !== null) return { label: '5h', pct: directFh, resetsAt: null };
  const directQuota = parsePctObj(data.quota);
  if (directQuota !== null) return { label: '5h', pct: directQuota, resetsAt: null };

  const directNum = data.quota?.five_hour_used_percentage ?? data.five_hour_used_percentage;
  if (directNum !== undefined && directNum !== null && Number.isFinite(Number(directNum))) {
    return { label: '5h', pct: Math.max(0, Math.min(100, Math.round(100 - Number(directNum)))), resetsAt: null };
  }
  return null;
}

function resolveRateLimitWithCache(data) {
  const dir = path.join(home, '.trippy-terminal');
  const cachePath = path.join(dir, 'rate-limit-cache.json');
  const live = extractRateLimit(data);
  const nowSec = Math.floor(Date.now() / 1000);
  if (live !== null) {
    try {
      if (!fs.existsSync(dir)) fs.mkdirSync(dir, { recursive: true });
      fs.writeFileSync(cachePath, JSON.stringify({ ...live, savedAt: nowSec }), 'utf8');
    } catch {}
    return live;
  }
  try {
    if (fs.existsSync(cachePath)) {
      const c = JSON.parse(fs.readFileSync(cachePath, 'utf8'));
      const resetSec = parseResetSec(c.resetsAt);
      const validByReset = resetSec ? (nowSec < resetSec) : (nowSec - Number(c.savedAt || 0) < 14400);
      if (validByReset && Number.isFinite(Number(c.pct))) {
        return { label: c.label || '5h', pct: Math.round(Number(c.pct)), resetsAt: resetSec };
      }
    }
  } catch {}
  return null;
}

function extractUsd(data) {
  const raw = data.cost?.total_cost_usd ?? data.cost?.usd ?? data.usage?.cost?.usd ?? data.total_cost_usd;
  const n = Number(raw);
  if (!Number.isFinite(n)) return null;
  return n < 0.01 && n > 0 ? `~$${n.toFixed(3)}` : `~$${n.toFixed(2)}`;
}

let raw = '';
process.stdin.setEncoding('utf8');
process.stdin.on('data', chunk => (raw += chunk));
process.stdin.on('end', () => {
  let data = {};
  try { data = raw.trim() ? JSON.parse(raw) : {}; } catch {}

  const state = readTrippyState();
  recordKeyShape(data);
  const themeId = resolveActiveTheme(state);
  const widgets = resolveWidgets(state);
  const cfg = THEMES[themeId] || THEMES['trippy-aurora'];

  const cwdFull = data.cwd || data.workspace?.current_dir || process.cwd();
  const folder = path.basename(cwdFull) || cwdFull;
  const branch = widgets.branch ? getGitBranch(cwdFull) : '';

  const ctx = data.context_window || data.usage?.context || {};
  let pct = Number(ctx.used_percentage ?? ctx.percent);
  if (!Number.isFinite(pct)) pct = 0;
  pct = Math.max(0, Math.min(100, Math.round(pct)));

  const modelRaw = (data.model && (data.model.display_name || data.model.id)) || (typeof data.model === 'string' ? data.model : 'AI');
  const model = prettyModel(modelRaw);

  const rateLimit = resolveRateLimitWithCache(data);
  const usdStr = extractUsd(data);

  const sampleRgb = (t) => {
    const stops = cfg.stops;
    const u = ((t % 1) + 1) % 1;
    const scaled = u * stops.length;
    const i = Math.floor(scaled) % stops.length;
    const j = (i + 1) % stops.length;
    const f = scaled - Math.floor(scaled);
    return [
      Math.round(stops[i][0] + (stops[j][0] - stops[i][0]) * f),
      Math.round(stops[i][1] + (stops[j][1] - stops[i][1]) * f),
      Math.round(stops[i][2] + (stops[j][2] - stops[i][2]) * f),
    ];
  };

  const fg = (t) => {
    const [r, g, b] = sampleRgb(t);
    return `\x1b[38;2;${r};${g};${b}m`;
  };
  const reset = '\x1b[0m';
  const dim = '\x1b[38;2;96;104;128m';
  const base = (Date.now() / 5500) % 1;

  const box = (content, phase) => `${fg(phase)}\u27E6${content}${fg(phase + 0.14)}\u27E7${reset}`;
  const boxes = [];

  // 1. Folder & Git Branch
  if (widgets.folder || branch) {
    const pieces = [];
    if (widgets.folder) pieces.push(`\u{1F4C1} ${fg(base + 0.04)}${folder}`);
    if (branch) pieces.push(`\u{1F33F} ${fg(base + 0.14)}${branch}`);
    boxes.push(box(pieces.join(' '), base));
  }

  // 2. Context Bar + Progressing Emoji
  if (widgets.contextBar) {
    const stageIdx = pct < 5 ? 0 : pct < 50 ? 1 : pct < 90 ? 2 : 3;
    const pool = cfg.stages[stageIdx];
    const step = pct < 5 ? Math.floor(Date.now() / 60000) : Math.floor(pct / 5);
    const ctxEmoji = pool[step % pool.length];

    const totalDots = 10;
    const filled = Math.round((pct / 100) * totalDots);
    let dots = '';
    for (let i = 0; i < totalDots; i++) {
      dots += i < filled ? `${fg(base + 0.25 + i * 0.045)}\u25CF` : `${dim}\u25CB`;
    }
    const prefix = widgets.contextEmoji ? `${ctxEmoji} ` : '';
    boxes.push(box(`${prefix}${dots} ${fg(base + 0.42)}${pct}%`, base + 0.24));
  }

  // 3. Model
  if (widgets.model) {
    boxes.push(box(`\u{1F916} ${fg(base + 0.56)}${model}`, base + 0.50));
  }

  // 4. 5h Rate Limit (default ON — cached across session boots until resets_at)
  if (widgets.rateLimit5h) {
    const rlText = rateLimit !== null ? `${rateLimit.label} ${rateLimit.pct}%` : '5h --%';
    boxes.push(box(`\u23F3 ${fg(base + 0.72)}${rlText}`, base + 0.68));
  }

  // 5. Session Cost
  if (widgets.cost && usdStr !== null) {
    boxes.push(box(`\u{1F4B8} ${fg(base + 0.88)}${usdStr}`, base + 0.84));
  }

  // 6. Optional Clock (default OFF)
  if (widgets.clock) {
    const now = new Date();
    const hhmm = `${String(now.getHours()).padStart(2, '0')}:${String(now.getMinutes()).padStart(2, '0')}`;
    boxes.push(box(`\u{1F552} ${fg(base + 0.94)}${hhmm}`, base + 0.90));
  }

  if (boxes.length === 0) {
    process.stdout.write('');
    return;
  }

  let out = boxes[0];
  for (let i = 1; i < boxes.length; i++) {
    if (widgets.sparkles) {
      const sep = cfg.seps[(i - 1) % cfg.seps.length];
      out += ` ${fg(base + i * 0.21)}${sep}${reset} ${boxes[i]}`;
    } else {
      out += ` ${boxes[i]}`;
    }
  }

  process.stdout.write(out + reset);
});

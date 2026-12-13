// Unified themed statusline for Trippy Terminal (Claude Code / agy)
// Usage: node trippy-statusline.js <theme-id>
const fs = require('fs');
const path = require('path');

const themeId = (process.argv[2] || 'matrix-aurora').toLowerCase();

const THEMES = {
  'matrix-aurora': {
    stops: [[20, 255, 110], [0, 235, 190], [120, 110, 255], [0, 220, 95], [160, 255, 200]],
    icons: { dir: '\uFF71', ctx: '\uFF76', model: '\uFF80', time: '\u{1F552}' },
    bookendChars: ['\uFF71','\uFF72','\uFF73','\uFF74','\uFF75','\uFF76','\uFF77','\uFF78','\uFF79','\uFF7A','\uFF7B','\uFF7C','\uFF7D','\uFF7E','\uFF7F','\uFF80','\uFF81','\uFF82','\uFF83','\uFF84','0','1','2','3','5','7','8','9',':','+','=','*','Z','N','R','X'],
    bookendLen: 6,
  },
  'midnight-fireworks': {
    stops: [[255, 70, 120], [255, 210, 65], [65, 230, 255], [190, 95, 255], [255, 120, 50]],
    icons: { dir: '\u{1F386}', ctx: '\u{1F387}', model: '\u2728', time: '\u{1F552}' },
    bookendChars: ['\u2728', '\u2734', '\u2738', '\u2726', '\u00B7', '\u2217'],
    bookendLen: 4,
  },
  'liquid-gold': {
    stops: [[255, 215, 70], [255, 175, 30], [255, 245, 175], [218, 152, 24], [255, 200, 60]],
    icons: { dir: '\u{1F451}', ctx: '\u2728', model: '\u{1F3C6}', time: '\u{1F552}' },
    bookendChars: ['\u25C6', '\u2726', '\u25C7', '\u00B7'],
    bookendLen: 3,
  },
  'rgb-hyperdrive': {
    stops: [[255, 45, 75], [255, 175, 25], [60, 245, 110], [35, 210, 255], [175, 75, 255], [255, 65, 195]],
    icons: { dir: '\u{1F308}', ctx: '\u26A1', model: '\u{1F680}', time: '\u{1F552}' },
    bookendChars: ['\u25B8', '\u25B9', '\u26A1', '\u2726'],
    bookendLen: 3,
  },
  'sakura-pink': {
    stops: [[255, 80, 165], [255, 150, 205], [255, 210, 232], [235, 60, 150], [255, 120, 190]],
    icons: { dir: '\u{1F338}', ctx: '\u{1F497}', model: '\u{1F33A}', time: '\u{1F552}' },
    bookendChars: ['\u{1F338}', '\u273F', '\u2740', '\u00B7'],
    bookendLen: 3,
  },
  'purple-ocean': {
    stops: [[180, 95, 255], [125, 80, 255], [225, 145, 255], [140, 55, 225], [200, 115, 255]],
    icons: { dir: '\u{1F30A}', ctx: '\u{1F319}', model: '\u{1F52E}', time: '\u{1F552}' },
    bookendChars: ['\u2248', '\u223C', '\u2727', '\u00B7'],
    bookendLen: 4,
  },
  'cyber-synthwave': {
    stops: [[255, 42, 165], [255, 165, 40], [30, 235, 255], [185, 60, 255]],
    icons: { dir: '\u{1F306}', ctx: '\u{1F576}', model: '\u26A1', time: '\u{1F552}' },
    bookendChars: ['\u25B2', '\u25B3', '\u2581', '\u2582'],
    bookendLen: 3,
  },
  'volcanic-lava': {
    stops: [[255, 55, 20], [255, 135, 20], [255, 225, 85], [215, 30, 15]],
    icons: { dir: '\u{1F30B}', ctx: '\u{1F525}', model: '\u2604', time: '\u{1F552}' },
    bookendChars: ['\u25C8', '\u25AA', '\u00B7', '\u2739'],
    bookendLen: 3,
  },
  'cosmic-blackhole': {
    stops: [[255, 175, 70], [255, 105, 35], [135, 175, 255], [185, 110, 255]],
    icons: { dir: '\u{1F30C}', ctx: '\u{1FA90}', model: '\u2728', time: '\u{1F552}' },
    bookendChars: ['\u2726', '\u2727', '\u22C6', '\u00B7'],
    bookendLen: 4,
  },
};

const cfg = THEMES[themeId] || THEMES['matrix-aurora'];

let raw = '';
process.stdin.on('data', chunk => (raw += chunk));
process.stdin.on('end', () => {
  let data = {};
  try { data = JSON.parse(raw || '{}'); } catch {}

  const cwdFull = data.cwd || data.workspace?.current_dir || process.cwd();
  const home = process.env.USERPROFILE || process.env.HOME || '';
  const cwd = home && cwdFull.startsWith(home) ? '~' + cwdFull.slice(home.length) : cwdFull;

  const getGitBranch = (dir) => {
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
  };

  const branch = getGitBranch(cwdFull);
  const pct = Math.min(100, Math.max(0, Math.round(data.context_window?.used_percentage ?? 0)));
  const model = data.model?.display_name || data.model?.id || 'Antigravity';

  const durMs = data.cost?.total_duration_ms;
  let durStr = '';
  if (typeof durMs === 'number' && durMs >= 0) {
    const mins = Math.floor(durMs / 60000);
    const secs = Math.floor((durMs % 60000) / 1000);
    durStr = mins >= 60 ? `${Math.floor(mins / 60)}h${mins % 60}m` : `${mins}m${String(secs).padStart(2, '0')}s`;
  }

  const now = new Date();
  const timeStr = now.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit', second: '2-digit' });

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

  const fgRgb = ([r, g, b]) => `\x1b[38;2;${r};${g};${b}m`;
  const bgRgb = ([r, g, b]) => `\x1b[48;2;${r};${g};${b}m`;
  const reset = '\x1b[0m';
  const dim = '\x1b[38;2;92;104;122m';
  const basePhase = (Date.now() / 5500) % 1;

  const gradText = (str, phaseOffset, bg) => {
    let out = '';
    const chars = [...str];
    for (let i = 0; i < chars.length; i++) {
      out += `${bg}${fgRgb(sampleRgb(basePhase + phaseOffset + i * 0.032))}${chars[i]}`;
    }
    return out;
  };

  const pill = (icon, content, phaseOffset, rawContent = false) => {
    const tint = sampleRgb(basePhase + phaseOffset);
    const bgCol = [Math.round(tint[0] * 0.18), Math.round(tint[1] * 0.18), Math.round(tint[2] * 0.18)];
    const bg = bgRgb(bgCol);
    const capFg = fgRgb(bgCol);
    const body = rawContent ? content : gradText(content, phaseOffset + 0.06, bg);
    return `${capFg}\uE0B6${bg}${fgRgb(tint)}${icon} ${body}${reset}${capFg}\uE0B4${reset}`;
  };

  const bookend = (seed) => {
    let out = '';
    for (let i = 0; i < cfg.bookendLen; i++) {
      const ch = cfg.bookendChars[(Math.random() * cfg.bookendChars.length) | 0];
      out += `${fgRgb(sampleRgb(basePhase + seed + i * 0.13))}${ch}`;
    }
    return out + reset;
  };

  const ctxTint = sampleRgb(basePhase + 0.30);
  const ctxBg = bgRgb([Math.round(ctxTint[0] * 0.18), Math.round(ctxTint[1] * 0.18), Math.round(ctxTint[2] * 0.18)]);
  const totalDots = 12;
  const filled = Math.round((pct / 100) * totalDots);
  let bar = '';
  for (let i = 0; i < totalDots; i++) {
    bar += i < filled
      ? `${ctxBg}${fgRgb(sampleRgb(basePhase + 0.30 + i * 0.055))}\u25CF`
      : `${ctxBg}${dim}\u25CB`;
  }
  const pctStr = `${ctxBg}${fgRgb(sampleRgb(basePhase + 0.50))} ${pct}%`;

  const parts = [
    bookend(0.0),
    pill(cfg.icons.dir, branch ? `${cwd} (${branch})` : cwd, 0.00),
    pill(cfg.icons.ctx, `${bar}${pctStr}`, 0.30, true),
    pill(cfg.icons.model, model, 0.58),
    pill(cfg.icons.time, durStr ? `${timeStr} \u00B7 ${durStr}` : timeStr, 0.80),
    bookend(0.5),
  ];

  process.stdout.write(parts.join(' '));
});

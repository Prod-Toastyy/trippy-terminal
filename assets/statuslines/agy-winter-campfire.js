const fs = require('fs');
const path = require('path');

let raw = '';
process.stdin.on('data', chunk => (raw += chunk));
process.stdin.on('end', () => {
  let data = {};
  try { data = JSON.parse(raw || '{}'); } catch {}

  const cwdFull = data.cwd || data.workspace?.current_dir || process.cwd();
  const home = process.env.USERPROFILE || process.env.HOME || '';
  const cwd = home && cwdFull.startsWith(home) ? '~' + cwdFull.slice(home.length) : cwdFull;

  // Fast git branch lookup (no subprocess)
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

  // Optional session duration if provided by CLI
  const durMs = data.cost?.total_duration_ms;
  let durStr = '';
  if (typeof durMs === 'number' && durMs >= 0) {
    const mins = Math.floor(durMs / 60000);
    const secs = Math.floor((durMs % 60000) / 1000);
    durStr = mins >= 60 ? `${Math.floor(mins / 60)}h${mins % 60}m` : `${mins}m${String(secs).padStart(2, '0')}s`;
  }

  // Live local time & date
  const now = new Date();
  const timeStr = now.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit', second: '2-digit' });
  const dateStr = now.toLocaleDateString([], { month: 'short', day: 'numeric' });

  // Smooth festive red <-> gold <-> emerald-green rainbow palette (no muddy brown)
  const stops = [
    [255,  45,  72], // Candy red
    [255,  98,  66], // Campfire scarlet
    [255, 212,  96], // Warm ribbon gold
    [ 52, 240, 128], // Bright emerald green
    [  0, 198, 118], // Pine mint
    [255,  68, 108], // Holly berry red
  ];

  const festiveRgb = (t) => {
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
  const dim   = '\x1b[38;2;95;110;125m';

  const basePhase = (Date.now() / 6000) % 1;

  // Colorize a string character-by-character across the red-green rainbow
  const rainbowText = (str, phaseOffset, bg) => {
    let out = '';
    const chars = [...str];
    for (let i = 0; i < chars.length; i++) {
      const col = festiveRgb(basePhase + phaseOffset + i * 0.035);
      out += `${bg}${fgRgb(col)}${chars[i]}`;
    }
    return out;
  };

  // Rounded Nerd Font pill "text box" with dark red/green tinted fill + bright rainbow border/content
  const pillBox = (icon, content, phaseOffset, rawContent = false) => {
    const tint = festiveRgb(basePhase + phaseOffset);
    const bgCol = [Math.round(tint[0] * 0.20), Math.round(tint[1] * 0.20), Math.round(tint[2] * 0.20)];
    const bg = bgRgb(bgCol);
    const capFg = fgRgb(bgCol);
    const edgeFg = fgRgb(tint);
    const body = rawContent ? content : rainbowText(content, phaseOffset + 0.08, bg);
    return `${capFg}\uE0B6${bg}${edgeFg}${icon} ${body}${reset}${capFg}\uE0B4${reset}`;
  };

  // Context progress bar inside its own box
  const ctxTint = festiveRgb(basePhase + 0.34);
  const ctxBg = bgRgb([Math.round(ctxTint[0] * 0.20), Math.round(ctxTint[1] * 0.20), Math.round(ctxTint[2] * 0.20)]);
  const totalDots = 12;
  const filled = Math.round((pct / 100) * totalDots);
  let bar = '';
  for (let i = 0; i < totalDots; i++) {
    if (i < filled) {
      bar += `${ctxBg}${fgRgb(festiveRgb(basePhase + 0.34 + i * 0.055))}\u25CF`;
    } else {
      bar += `${ctxBg}${dim}\u25CB`;
    }
  }
  const pctStr = `${ctxBg}${fgRgb(festiveRgb(basePhase + 0.52))} ${pct}%`;

  const boxes = [];
  boxes.push(pillBox('\u{1F332}', branch ? `${cwd} (${branch})` : cwd, 0.00));
  boxes.push(pillBox('\u{1F525}', `${bar}${pctStr}`, 0.34, true));
  boxes.push(pillBox('\u{1F3D5}', model, 0.58));
  boxes.push(pillBox('\u{1F552}', durStr ? `${dateStr} ${timeStr} \u00B7 ${durStr}` : `${dateStr} ${timeStr}`, 0.80));

  process.stdout.write(boxes.join(' '));
});

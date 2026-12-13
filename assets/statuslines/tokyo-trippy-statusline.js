// Tokyo-trippy neon statusline for Claude Code: hue-shifting 24-bit ANSI truecolor.
// Reads the statusline JSON from stdin, prints one line:
//   ❄❅❆✻ 🧊 ●●●○○○○○○○ NN% │ 💸 $y │ 🕒 HH:MM │ Claude <model> ✻❆❅❄

function hslToRgb(h, s, l) {
  h = ((h % 360) + 360) % 360;
  s /= 100;
  l /= 100;
  const c = (1 - Math.abs(2 * l - 1)) * s;
  const x = c * (1 - Math.abs(((h / 60) % 2) - 1));
  const m = l - c / 2;
  let r = 0, g = 0, b = 0;
  if (h < 60) [r, g, b] = [c, x, 0];
  else if (h < 120) [r, g, b] = [x, c, 0];
  else if (h < 180) [r, g, b] = [0, c, x];
  else if (h < 240) [r, g, b] = [0, x, c];
  else if (h < 300) [r, g, b] = [x, 0, c];
  else [r, g, b] = [c, 0, x];
  return [Math.round((r + m) * 255), Math.round((g + m) * 255), Math.round((b + m) * 255)];
}

// Red/green morph: like an RGB rainbow cycle, but the hue only sweeps between red and
// green (through a brief warm gold), so every element glows and melts red <-> green.
const fg = (h, light = 62) => {
  const n = ((h % 360) + 360) % 360;
  let t = (1 - Math.cos((n * Math.PI) / 180)) / 2; // 0 red .. 1 green .. back
  t = t * t * (3 - 2 * t); // linger on pure red and pure green
  const hue = 354 + t * 151; // 354 (red) -> 505 = 145 (green)
  const [r, g, b] = hslToRgb(hue, 100, light);
  return `\x1b[38;2;${r};${g};${b}m`;
};
const DIM = "\x1b[38;2;90;95;125m";
const RESET = "\x1b[0m";

// Glittering red/green snowflakes: every redraw each flake picks a new glyph and a spot on
// the red<->green morph, some glint bright and some melt away, so redraws sparkle.
const FLAKES = ["❄", "❅", "❆", "✻", "✼", "❉", "✽", "✲"];
const SOFT = ["·", "˚", "°", "∗", "⁺", "｡"];
const pick = (a) => a[(Math.random() * a.length) | 0];
function stars(baseHue, n, seed) {
  let s = "";
  for (let i = 0; i < n; i++) {
    const r = Math.random();
    if (r < 0.15) s += `\x1b[1m${fg(baseHue + i * 45 + seed * 180, 80)}${pick(FLAKES)}\x1b[22m`; // bright glint
    else if (r < 0.65) s += `${fg(baseHue + i * 45 + seed * 180 + Math.random() * 40)}${pick(FLAKES)}`;
    else if (r < 0.88) s += `${fg(baseHue + i * 45 + seed * 180)}${pick(SOFT)}`;
    else s += " ";
  }
  return s;
}

const money = (v) => (v < 0.01 ? `$${v.toFixed(3)}` : `$${v.toFixed(2)}`);

function render(data) {
  const baseHue = (Date.now() / 45) % 360;

  // Context bar (10 dots)
  const ctx = data.context_window || {};
  let pct = Number(ctx.used_percentage);
  if (!Number.isFinite(pct)) pct = 0;
  pct = Math.max(0, Math.min(100, pct));
  const filled = Math.round((pct / 100) * 10);
  let bar = "";
  for (let i = 0; i < 10; i++) {
    bar += i < filled ? `${fg(baseHue + i * 24)}●` : `${DIM}○`;
  }
  // Mood emoji by context use; changes only when usage crosses a 5% step.
  //   <5% thoughtless · 5-49% cold · 50-89% hot · 90%+ thinking deeply
  const BLANK = ["🧍", "😶", "🫥", "😐", "🙂"];
  const COLD = ["🧊", "❄️", "☃️", "🥶", "🌨️", "🐧", "⛄", "🏔️"];
  const HOT = ["🔥", "🌶️", "🥵", "☄️", "🌋", "💥", "☀️", "♨️"];
  const DEEP = ["🤔", "🧠", "🤯", "🧐"];
  const pool = pct < 5 ? BLANK : pct < 50 ? COLD : pct < 90 ? HOT : DEEP;
  const step = Math.floor(pct / 5);
  const temp = pool[(pct < 5 ? Math.floor(Date.now() / 60000) : step) % pool.length];
  const middle = `${fg(baseHue + 60)}${temp} ${bar} ${fg(baseHue + 60)}${Math.round(pct)}%`;

  // Session cost
  const total = Number((data.cost || {}).total_cost_usd);
  const costSeg = Number.isFinite(total) ? `${fg(baseHue + 120)}💸 ${fg(baseHue + 150)}${money(total)}` : "";

  // Clock
  const now = new Date();
  const clock = `${fg(baseHue + 270)}🕒 ${String(now.getHours()).padStart(2, "0")}:${String(now.getMinutes()).padStart(2, "0")}`;

  // Claude + model
  const model = (data.model && (data.model.display_name || data.model.id)) || "";
  const right = `${fg(baseHue + 300)}Claude ${fg(baseHue + 330)}${model}`;

  const div = ` ${DIM}│ `;
  const segs = [middle, costSeg, clock, right].filter(Boolean);
  return `${stars(baseHue, 8, 0)} ${segs.join(div)} ${stars(baseHue, 8, 1)}${RESET}`;
}

let input = "";
process.stdin.setEncoding("utf8");
process.stdin.on("data", (chunk) => (input += chunk));
process.stdin.on("end", () => {
  let data = {};
  try {
    data = input.trim() ? JSON.parse(input) : {};
  } catch (_) {
    data = {};
  }
  process.stdout.write(render(data));
});

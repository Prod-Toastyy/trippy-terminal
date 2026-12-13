let raw = '';
process.stdin.on('data', chunk => (raw += chunk));
process.stdin.on('end', () => {
  let data = {};
  try { data = JSON.parse(raw || '{}'); } catch {}

  const cwd = (data.cwd || process.cwd()).replace(process.env.USERPROFILE || '', '~');
  const pct = Math.min(100, Math.max(0, Math.round(data.context_window?.used_percentage ?? 0)));
  const model = data.model?.display_name || data.model?.id || 'Antigravity';

  const hslToRgb = (h, s, l) => {
    h = ((h % 360) + 360) % 360;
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
  };

  const fg = (h, s = 0.9, l = 0.68) => {
    const [r, g, b] = hslToRgb(h, s, l);
    return `\x1b[38;2;${r};${g};${b}m`;
  };
  const reset = '\x1b[0m';
  const dim = '\x1b[38;2;90;95;125m';

  // Smoothly drift neon hues on every refresh
  const baseHue = (Date.now() / 45) % 360;

  const totalDots = 20;
  const filled = Math.round((pct / 100) * totalDots);
  let bar = '';
  for (let i = 0; i < totalDots; i++) {
    bar += i < filled ? `${fg(baseHue + i * 12)}●` : `${dim}○`;
  }

  const left  = `${fg(baseHue + 180)}(Windows 11) ${fg(baseHue + 210)}${cwd}`;
  const mid   = `🧊 ${bar}${reset} ${fg(baseHue + 60)}${pct}%`;
  const right = `${fg(baseHue + 300)}agy${reset}, ${fg(baseHue + 330)}${model}`;

  process.stdout.write(`${left}  ${dim}│${reset}  ${mid}  ${dim}│${reset}  ${right}${reset}`);
});

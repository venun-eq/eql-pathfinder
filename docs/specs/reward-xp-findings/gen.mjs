import fs from 'node:fs';
const { rows: all } = JSON.parse(fs.readFileSync('rows.json', 'utf8')); const { b } = JSON.parse(fs.readFileSync('bars.json', 'utf8'));
const rows = all.filter(r => !r.flag && !r.dth && !r.bonus && !r.noPct && r.levelOk && r.kill >= 0.05);
const sh = r => { let n = 0, d = 0; for (const l in r.rs) n += r.rs[l] * b[l]; for (const l in r.kp) d += r.kp[l] * b[l]; return n / d; };
const H = new Set(['30', '35', '40', '45']);
const hell = r => [...Object.keys(r.kp), ...Object.keys(r.rs)].some(l => H.has(l));
const med = a => { const s = [...a].sort((x, y) => x - y); return s[s.length >> 1]; }; const q = (a, p) => { const s = [...a].sort((x, y) => x - y); return s[Math.floor(p * s.length)]; };
const st = (g, f) => { const e = g.map(r => Math.abs(0.2 / f(r) - 1)); return `${g.length} crawls, share ${med(g.map(f)).toFixed(3)} (middle half ${q(g.map(f), .25).toFixed(3)}-${q(g.map(f), .75).toFixed(3)}), 20% misses by ${(100 * med(e)).toFixed(1)}% typically, 9 in 10 within ${(100 * q(e, .9)).toFixed(1)}%`; };
const groups = [['touches 30/35/40/45', rows.filter(hell)], ['clear of them', rows.filter(r => !hell(r))], ['clear of them, from L10', rows.filter(r => !hell(r) && r.l0 >= 10)], ['below L10', rows.filter(r => r.l0 < 10)], ['all', rows]];
for (const [n, g] of groups) { console.log(`${n}: smooth bars ${st(g, r => r.rawRatio)}`); console.log(`${n}: fitted bars ${st(g, sh)}`); console.log(`${n}: levels, no conversion ${st(g, r => r.ratio)}`); }
const t = ['| Crawl | Trio | Rank | Place | D | Levels | Min | Kills | Kill XP (lv) | Reward (lv) | Share, levels | Share, smooth bars | Share, fitted bars |', '|---|---|---|---|---|---|---|---|---|---|---|---|---|'];
for (const r of rows) t.push('| ' + [r.when, r.trio, r.rankC, r.zone, r.D, r.l0 + '-' + r.Lapp + (hell(r) ? ' h' : ''), r.min, r.kills, r.kill.toFixed(2), r.rew.toFixed(2), r.ratio.toFixed(3), r.rawRatio.toFixed(3), sh(r).toFixed(3)].join(' | ') + ' |');
fs.writeFileSync('table.md', t.join('\n') + '\n');
const bt = ['| L | ' + Array.from({ length: 10 }, (_, i) => i).join(' | ') + ' |', '|---|' + '---|'.repeat(10)];
for (let d = 0; d < 5; d++) bt.push(`| ${d * 10}+ | ` + Array.from({ length: 10 }, (_, i) => d * 10 + i).map(L => L < 2 || L > 50 ? '' : (b[L] / b[L - 1]).toFixed(2)).join(' | ') + ' |');
fs.writeFileSync('bartable.md', bt.join('\n') + '\n');

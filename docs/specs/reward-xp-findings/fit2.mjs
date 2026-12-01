// Fit each level's bar (relative) so that reward/crawl XP is as constant as it can be; compare with same-mob growth.
import fs from 'node:fs';
const S = process.argv[2];
const { rows: all, growth } = JSON.parse(fs.readFileSync(`${S}/rows.json`, 'utf8'));
const rows = all.filter(r => !r.flag && !r.dth && !r.bonus && !r.noPct && r.levelOk && r.kill >= 0.05);
const med = a => { const s = [...a].sort((x, y) => x - y); const n = s.length; return n % 2 ? s[n >> 1] : (s[n / 2 - 1] + s[n / 2]) / 2; };
const q = (a, p) => { const s = [...a].sort((x, y) => x - y); return s[Math.min(s.length - 1, Math.floor(p * s.length))]; };
const share = (r, b) => { let n = 0, d = 0; for (const l in r.rs) n += r.rs[l] * b[l]; for (const l in r.kp) d += r.kp[l] * b[l]; return n / d; };
const loss = b => { const sh = rows.map(r => Math.log(share(r, b))); const m = med(sh); return sh.reduce((a, x) => a + Math.abs(x - m), 0); };
// start: same-mob table
let b = { 1: 1 }; for (let L = 1; L <= 50; L++) b[L + 1] = b[L] * growth[L];
const b0 = { ...b };
for (let it = 0; it < 6; it++) for (let L = 2; L <= 50; L++) {
  let best = b[L], bl = loss(b);
  for (let f = 0.6; f <= 1.65; f += 0.025) { const t = { ...b, [L]: b0[L] * f }; const x = loss(t); if (x < bl - 1e-9) { bl = x; best = b0[L] * f; } }
  b[L] = best;
}
const sh0 = rows.map(r => share(r, b0)), sh1 = rows.map(r => share(r, b));
const s1 = med(sh1), s0 = med(sh0);
const e = (sh, s) => { const x = sh.map(v => Math.abs(s / v - 1)); return `median miss ${(100 * med(x)).toFixed(1)}%, 9 in 10 within ${(100 * q(x, .9)).toFixed(1)}%`; };
console.log(`crawls ${rows.length}`);
console.log(`same-mob bars: share ${s0.toFixed(3)} (middle half ${q(sh0, .25).toFixed(3)}-${q(sh0, .75).toFixed(3)}), ${e(sh0, s0)}`);
console.log(`fitted bars:   share ${s1.toFixed(3)} (middle half ${q(sh1, .25).toFixed(3)}-${q(sh1, .75).toFixed(3)}), ${e(sh1, s1)}; 0.2 flat: ${e(sh1, 0.2)}`);
console.log('L: bar(L)/bar(L-1) same-mob -> fitted');
console.log(Array.from({ length: 48 }, (_, i) => i + 2).map(L => `${L}:${(b0[L] / b0[L - 1]).toFixed(2)}>${(b[L] / b[L - 1]).toFixed(2)}`).join(' '));
for (const D of ['0', '1', '2', '4']) { const r = rows.map((x, i) => [x, sh1[i]]).filter(([x]) => x.D === D).map(([, v]) => v); console.log(`D${D}: ${r.length} crawls, fitted-bar share ${med(r).toFixed(3)} (${q(r, .25).toFixed(3)}-${q(r, .75).toFixed(3)})`); }
for (const k of [0, 1, 2, 3]) { const r = rows.map((x, i) => [x, sh1[i]]).filter(([x]) => x.rankC === k).map(([, v]) => v); if (r.length) console.log(`class rank ${k}: ${r.length} crawls, share ${med(r).toFixed(3)}`); }
const bad = rows.map((x, i) => [x, sh1[i]]).filter(([, v]) => Math.abs(v / s1 - 1) > 0.25);
console.log(`still >25% off: ${bad.length}`); for (const [x, v] of bad) console.log(`  ${x.when} ${x.trio} ${x.zone} D${x.D} L${x.l0}-${x.Lend} ${x.min}min kills ${x.kills} share ${v.toFixed(3)}`);
fs.writeFileSync(`${S}/bars.json`, JSON.stringify({ b0, b, sh1 }));

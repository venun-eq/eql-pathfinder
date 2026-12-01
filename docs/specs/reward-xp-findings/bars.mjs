// Bar growth counted in kills: bar(L+1) / bar(L) from a trio's whole level L and whole level L+1 of one relevel.
// Each kill at L+1 is matched to the same mob, place (zone line with its difficulty) and solo/party at L, and given
// that key's mean percent at L. ratio = sum(percent the kills of L+1 would have given at L) / sum(percent they gave)
// = bar(L+1) / bar(L), if a kill's raw XP is the same at L and L+1. For L+1 = 50 the window is the cap's fill: from
// the ding to the trio's first kill at 50 with no percent (the bar full), or its reincarnation.
// Input: a grep of the logs (the findings, "Level 50's bar, counted in kills"). Usage: node bars.mjs <f50.txt> [minKillsPerKey] [wholeStay]
import fs from 'node:fs';
const [, , FILE, MINK = '2', WIDE = '1'] = process.argv;
const MON = { Jan: 0, Feb: 1, Mar: 2, Apr: 3, May: 4, Jun: 5, Jul: 6, Aug: 7, Sep: 8, Oct: 9, Nov: 10, Dec: 11 };
const ts = l => { const m = l.match(/^\[\w{3} (\w{3}) (\d\d) (\d\d):(\d\d):(\d\d) (\d{4})\]/); return m ? Date.UTC(+m[6], MON[m[1]], +m[2], +m[3], +m[4], +m[5]) / 1000 : null; };
const day = t => new Date(t * 1000).toISOString().slice(5, 16).replace('T', ' ');

// The trio is the last /who's (unknown from a reincarnation to the next /who); the level, the last ding or /who.
let level = null, trio = null, zone = null, created = null, lastXp = null;
const kills = [], dings = [], reincs = [];
for (const l of fs.readFileSync(FILE, 'utf8').split(/\r?\n/)) {
  const t = ts(l); if (t == null) continue;
  const b = l.slice(27); let m;
  if (/^You have (?:gained the ability|improved) "?(?:Race|Class) Reincarnation/.test(b)) {
    if (level !== 1 && trio) reincs.push({ t, trio });
    level = 1; trio = null; continue;
  }
  if ((m = b.match(/^\[(\d+) ([A-Z]{3}\/[A-Z]{3}\/[A-Z]{3})\] Venun /))) { level = +m[1]; trio = m[2]; continue; }
  if ((m = b.match(/^Player Venun creating instance (.+) \d+\.$/))) { created = { t, name: m[1] }; continue; }
  if ((m = b.match(/^You have entered (.+)\.$/))) {
    zone = m[1];
    if (!/ \d \(\w+\)$/.test(zone) && created && created.name === zone && t - created.t < 120) zone += ' 0';
    continue;
  }
  if ((m = b.match(/^You gain (party )?experience( \(with a bonus\))?!(?: \(([\d.]+)%\))?/))) {
    lastXp = { t, party: !!m[1], bonus: !!m[2], pct: m[3] == null ? null : +m[3] }; continue;
  }
  if ((m = b.match(/^You have slain (.+)!$/)) || (m = b.match(/^(.+) has been slain by /))) {
    if (lastXp && t - lastXp.t <= 1 && trio && level)
      kills.push({ t, lvl: level, trio, zone, key: `${zone}|${m[1].toLowerCase()}|${lastXp.party ? 'P' : 'S'}`, ...lastXp });
    lastXp = null; continue;
  }
  if ((m = b.match(/Welcome to level (\d+)/))) { dings.push({ t, to: +m[1], from: level, trio }); level = +m[1]; continue; }
}

const med = a => { const s = [...a].sort((x, y) => x - y); const n = s.length; return n ? (n % 2 ? s[n >> 1] : (s[n / 2 - 1] + s[n / 2]) / 2) : null; };
const q = (a, p) => { const s = [...a].sort((x, y) => x - y); return s.length ? s[Math.min(s.length - 1, Math.floor(p * s.length))] : null; };
const pairs = [];
for (const d of dings) {
  const T = d.trio, L = d.to - 1;
  if (!T || d.from !== L) continue;
  // Level L: from this trio's ding to L (the last ding of T before d, and no reincarnation of T between).
  const prev = dings.filter(e => e.trio === T && e.t < d.t).pop();
  if (!prev || prev.to !== L || reincs.some(r => r.trio === T && r.t > prev.t && r.t < d.t)) continue;
  // Level L+1: to T's next ding or reincarnation; at 50, to the first kill with no percent (the bar full).
  // At 50 the bar keeps its size until the trio reincarnates, so the whole stay at 50 counts (WIDE=1, the default);
  // the fill (ding to the bar full) is reported beside it.
  const ends = [dings.find(e => e.trio === T && e.t > d.t && e.to !== 50), reincs.find(r => r.trio === T && r.t > d.t)].filter(Boolean).map(e => e.t);
  const end = ends.length ? Math.min(...ends) : Infinity; let full = null;
  if (d.to === 50) { const f = kills.find(k => k.trio === T && k.lvl === 50 && k.t > d.t && k.t < end && k.pct == null); if (f) full = f.t; }
  const inL = (k, lv, a, z) => k.trio === T && k.lvl === lv && k.t >= a && k.t < z && k.pct != null && !k.bonus;
  const A = kills.filter(k => inL(k, L, prev.t, d.t));
  const mean = {}; for (const k of A) (mean[k.key] ??= []).push(k.pct);
  for (const key in mean) mean[key] = mean[key].length >= +MINK ? mean[key].reduce((a, x) => a + x, 0) / mean[key].length : null;
  const score = B => {
    let atL = 0, atL1 = 0, n = 0, tot = 0; const per = [];
    for (const k of B) { tot += k.pct; if (mean[k.key] != null) { atL += mean[k.key]; atL1 += k.pct; n++; per.push(mean[k.key] / k.pct); } }
    return { ratio: n ? atL / atL1 : null, perKillMed: med(per), n, cover: tot ? atL1 / tot : 0, totPct: tot, kL1: B.length };
  };
  const fill = score(kills.filter(k => inL(k, d.to, d.t, d.to === 50 ? (full ?? end) : end)));
  const stay = score(kills.filter(k => inL(k, d.to, d.t, end)));
  pairs.push({ L, to: d.to, when: day(d.t), trio: T, ...(d.to === 50 && +WIDE ? stay : fill), fill, stay, kL: A.length, full: full ? day(full) : '',
    places: [...new Set(kills.filter(k => inL(k, d.to, d.t, end)).map(k => k.zone))].slice(0, 3) });
}

const ok = p => p.n >= 10;
console.log('kills', kills.length, 'dings', dings.length, 'pairs', pairs.length, 'usable (10+ matched kills)', pairs.filter(ok).length);
console.log('\nEvery ding to 50 (49 -> 50):');
const fmt = s => `${String(s.kL1).padStart(5)} ${String(s.n).padStart(7)} ${(s.cover * 100).toFixed(0).padStart(4)}% ${s.totPct.toFixed(0).padStart(5)}% ${s.ratio ? s.ratio.toFixed(3) : '  -  '} (${s.perKillMed ? s.perKillMed.toFixed(3) : '  -  '})`;
console.log('                                  | fill: ding to the bar full                 | whole stay at 50');
console.log('when        trio         kills@49 | kills matched cover   sum% 50/49 (median) | kills matched cover   sum% 50/49 (median) | full at     | where');
for (const p of pairs.filter(p => p.to === 50))
  console.log(`${p.when} ${p.trio.padEnd(12)} ${String(p.kL).padStart(8)} | ${fmt(p.fill)} | ${fmt(p.stay)} | ${p.full.padEnd(11)} | ${p.places.join('; ')}`);
console.log('\nPer level: bar(L+1)/bar(L), median over relevels [quartiles] (relevels with 10+ matched kills)');
for (let L = 1; L < 50; L++) {
  const r = pairs.filter(p => p.L === L && ok(p)).map(p => p.ratio); if (!r.length) continue;
  console.log(`${String(L).padStart(2)}->${String(L + 1).padStart(2)}  ${med(r).toFixed(3)}  [${q(r, 0.25).toFixed(3)} ${q(r, 0.75).toFixed(3)}]  (${r.length})`);
}
fs.writeFileSync(FILE.replace(/[^/\\]+$/, 'pairs.json'), JSON.stringify({ pairs }, null, 1));

// Check, pooled: before the first reincarnation every trio was at rank 0, so every loadout's bar at a level was the
// same size (if class and race don't change it). Same mob and place at L and L+1, any trio, 3+ kills each.
const first = Math.min(...reincs.map(r => r.t));
const pool = {};
for (const k of kills) if (k.t < first && k.pct != null && !k.bonus) ((pool[k.lvl] ??= {})[k.key] ??= []).push(k.pct);
console.log(`\nPooled, every trio before the first reincarnation (${day(first)}): bar(L+1)/bar(L), XP-weighted [per-key quartiles] (keys, kills at L+1)`);
for (const L of [28, 29, 30, 31, 33, 34, 35, 36, 38, 39, 40, 41, 43, 44, 45, 46, 47, 48, 49]) {
  const a = pool[L] || {}, b = pool[L + 1] || {}; let num = 0, den = 0, keys = 0, nk = 0; const r = [];
  for (const key in b) if (a[key]?.length >= 3 && b[key].length >= 3) {
    const ma = a[key].reduce((x, y) => x + y, 0) / a[key].length, mb = b[key].reduce((x, y) => x + y, 0) / b[key].length;
    num += ma * b[key].length; den += mb * b[key].length; keys++; nk += b[key].length; r.push(ma / mb);
  }
  if (keys) console.log(`${L}->${L + 1}  ${(num / den).toFixed(3)}  [${q(r, 0.25).toFixed(3)} ${q(r, 0.75).toFixed(3)}]  (${keys}, ${nk})`);
}

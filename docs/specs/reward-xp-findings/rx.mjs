// Reward XP per crawl: the app's crawl table (crawls.txt) joined with the log (f.txt) for rank, per-level kill XP,
// bar position at completion and an empirical bar-growth estimate (same mob's % just before and after a ding).
import fs from 'node:fs';
const S = process.argv[2];
const MON = { Jan:0,Feb:1,Mar:2,Apr:3,May:4,Jun:5,Jul:6,Aug:7,Sep:8,Oct:9,Nov:10,Dec:11 };
const CLS = { Warrior:'WAR',Cleric:'CLR',Paladin:'PAL',Ranger:'RNG','Shadow Knight':'SHD',Druid:'DRU',Monk:'MNK',Bard:'BRD',Rogue:'ROG',Shaman:'SHM',Necromancer:'NEC',Wizard:'WIZ',Magician:'MAG',Enchanter:'ENC',Beastlord:'BST',Berserker:'BER' };
const ts = l => { const m = l.match(/^\[\w{3} (\w{3}) (\d\d) (\d\d):(\d\d):(\d\d) (\d{4})\]/); return m ? Date.UTC(+m[6], MON[m[1]], +m[2], +m[3], +m[4], +m[5]) / 1000 : null; };

// 1. The app's crawls
const crawls = [];
for (const raw of fs.readFileSync(`${S}/crawls.txt`, 'utf8').replace(/^\uFEFF/, '').split(/\r?\n/).slice(1)) {
  if (!/^\d\d-\d\d \d\d:\d\d/.test(raw)) continue;
  const lv = raw.substr(53, 5).trim().split('-').map(Number);
  const tok = raw.substr(75).trim().split(/\s+/);
  const done = tok.includes('Y');
  const m = tok[0].match(/^([\d.]+)\+([\d.]+)(.*)$/);
  if (!m) continue;
  const [mo, d] = raw.substr(0, 5).split('-').map(Number), [h, mi] = raw.substr(6, 5).split(':').map(Number);
  crawls.push({ start: Date.UTC(2026, mo - 1, d, h, mi, 0) / 1000, when: raw.substr(0, 11), trio: raw.substr(12, 11).trim(), zone: raw.substr(24, 26).trim(),
    D: raw.substr(51, 1), l0: lv[0], l1: lv[1], min: +raw.substr(59, 5), kill: +m[1], rew: +m[2], flag: m[3], kills: +tok[6], done, dth: +tok[tok.length - 1] });
}

// 2. The log
const lines = fs.readFileSync(`${S}/f.txt`, 'utf8').split(/\r?\n/);
const rank = {}, race = {};              // current ranks
const reincEvents = [];                  // {t, classes:[..], race}
let level = null, pos = 0, known = false, trio = null, whoRace = null;
let lastXp = null;                       // {t, pct, lvl} awaiting its slain line
const kills = [];                        // {t, lvl, pct, mob, trio}
const dings = [];                        // {t, from, to, trio}
const comps = [];                        // {t, lvl, pos, known, rankC, raceRank..}
const xpEv = [];                         // {t, lvl, pct}
let bonusT = []; const nopct = [];
for (const l of lines) {
  const t = ts(l); if (t == null) continue;
  const b = l.slice(27);
  let m;
  if ((m = b.match(/^You have (?:gained the ability "|improved )(Race|Class) Reincarnation: ([A-Za-z ]+?)(?: (\d))?"? at a cost/))) {
    const name = m[2].trim(), r = m[3] ? +m[3] : 1;
    if (m[1] === 'Class') rank[CLS[name]] = r; else race[name] = r;
    let e = reincEvents.find(e => e.t === t); if (!e) reincEvents.push(e = { t, classes: [], race: null });
    if (m[1] === 'Class') e.classes.push(CLS[name]); else e.race = name;
    level = 1; pos = 0; known = true;
    continue;
  }
  if ((m = b.match(/^You gain (?:party )?experience( \(with a bonus\))?! \(([\d.]+)%\)/))) {
    if (m[1]) bonusT.push(t);
    const pct = +m[2]; pos += pct; lastXp = { t, pct, lvl: level }; xpEv.push({ t, lvl: level, pct }); continue;
  }
  if (/^You gain (?:party )?experience[^(]*!$/.test(b)) { nopct.push(t); continue; }
  if ((m = b.match(/^You have slain (.+)!$/)) || (m = b.match(/^(.+) has been slain by /))) {
    if (lastXp && t - lastXp.t <= 1) { kills.push({ t, lvl: lastXp.lvl, pct: lastXp.pct, mob: m[1].toLowerCase(), trio }); lastXp = null; }
    continue;
  }
  if ((m = b.match(/Welcome to level (\d+)/))) {
    const n = +m[1];
    dings.push({ t, from: level, to: n, trio });
    known = level != null && n === level + 1; level = n; pos = 0; continue;
  }
  if ((m = b.match(/^\[(\d+) ([A-Z]{3}\/[A-Z]{3}\/[A-Z]{3})\] Venun \(([^)]+)\)/))) {
    const L = +m[1]; if (L !== level) { level = L; known = false; pos = 0; }
    trio = m[2]; whoRace = m[3]; continue;
  }
  if (/completed the Dungeon Crawl/.test(b)) {
    const cr = trio ? Math.max(...trio.split('/').map(c => rank[c] || 0)) : null;
    comps.push({ t, lvl: level, pos: pos / 100, known, rankC: cr, trio, whoRace, ranks: { ...rank }, races: { ...race } });
  }
}

// 3. Bar growth: same mob's % in the 20 min before and after each ding L->L+1
const g = {};
for (const d of dings) {
  if (d.from == null || d.to !== d.from + 1 || d.to > 50) continue;
  const bef = kills.filter(k => k.t < d.t && k.t > d.t - 1200 && k.lvl === d.from && k.trio === d.trio);
  const aft = kills.filter(k => k.t >= d.t && k.t < d.t + 1200 && k.lvl === d.to && k.trio === d.trio);
  const by = (arr) => arr.reduce((o, k) => ((o[k.mob] ??= []).push(k.pct), o), {});
  const B = by(bef), A = by(aft); const rs = [];
  for (const mob in B) if (A[mob]) { const n = Math.min(B[mob].length, A[mob].length); const mb = B[mob].reduce((a, x) => a + x, 0) / B[mob].length, ma = A[mob].reduce((a, x) => a + x, 0) / A[mob].length; for (let i = 0; i < n; i++) rs.push(mb / ma); }
  if (rs.length >= 3) { rs.sort((a, b) => a - b); (g[d.from] ??= []).push(rs[rs.length >> 1]); }
}
const med = a => { const s = [...a].sort((x, y) => x - y); return s.length ? (s.length % 2 ? s[s.length >> 1] : (s[s.length / 2 - 1] + s[s.length / 2]) / 2) : null; };
const growth = {}; const bar = { 1: 1 };
for (let L = 1; L < 50; L++) { growth[L] = g[L] ? med(g[L]) : null; }
// smooth: fill gaps with neighbours' median
for (let L = 1; L < 50; L++) { if (growth[L] == null) { const nb = [growth[L - 1], growth[L + 1]].filter(x => x); growth[L] = nb.length ? med(nb) : 1.1; } bar[L + 1] = bar[L] * growth[L]; }

// 4. Join: each completed crawl below 50 to its completion line
const rows = [];
for (const c of crawls) {
  if (!c.done || c.l0 >= 50) continue;
  const end = comps.find(k => k.t >= c.start + c.min * 60 - 30 && k.t <= c.start + c.min * 60 + 90);
  if (!end) { c.nojoin = true; continue; }
  const ev = xpEv.filter(e => e.t >= c.start && e.t <= end.t);
  const raw = ev.reduce((a, e) => a + (e.pct / 100) * (bar[e.lvl] || NaN), 0);
  const rem = 1 - end.pos;
  let rewRaw; const kp = {}; for (const e of ev) kp[e.lvl] = (kp[e.lvl] || 0) + e.pct / 100; const rs = {};
  if (end.known && c.rew > rem + 0.005) { rs[end.lvl] = rem; rs[end.lvl + 1] = c.rew - rem; } else rs[end.lvl] = c.rew;
  if (end.known && c.rew > rem + 0.005) rewRaw = rem * bar[end.lvl] + (c.rew - rem) * bar[end.lvl + 1];
  else rewRaw = c.rew * bar[end.lvl];
  const nextReinc = reincEvents.find(e => e.t > end.t && c.trio.split('/').every(x => e.classes.includes(x)));
  const raceName = nextReinc ? nextReinc.race : end.whoRace;
  const raceRank = end.races[raceName] || 0;
  const ce = ev.slice(-10); const endPerKill = ce.reduce((a, e) => a + (e.pct / 100) * bar[e.lvl], 0) / Math.max(1, ce.length);
  const noPct = nopct.filter(x => x >= c.start && x <= end.t).length;
  const bonus = bonusT.some(x => x >= c.start && x <= end.t);
  rows.push({ ...c, Lend: end.lvl, rankC: end.rankC, raceName, raceRank, rankAll: Math.max(end.rankC, raceRank), ratio: c.rew / c.kill, rawRatio: rewRaw / raw, rewRaw, raw, inLevel: c.l0 === c.l1 && !(c.rew > rem + 0.005), bonus, xpN: ev.length, endPerKill, noPct, kp, rs, levelOk: c.l1 - end.lvl >= 0 && c.l1 - end.lvl <= 1, Lapp: c.l1 });
}
fs.writeFileSync(`${S}/rows.json`, JSON.stringify({ rows, growth, bar, nojoin: crawls.filter(c => c.nojoin).map(c => c.when + ' ' + c.zone) }, null, 1));
console.log('rows', rows.length, 'nojoin', crawls.filter(c => c.nojoin).length, 'comps', comps.length, 'dings', dings.length, 'kills', kills.length);
console.log('growth', Object.entries(growth).map(([L, x]) => `${L}:${x.toFixed(3)}(${(g[L] || []).length})`).join(' '));

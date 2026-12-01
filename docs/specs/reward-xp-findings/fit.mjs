import fs from 'node:fs';
const S = process.argv[2];
const { rows: all, growth } = JSON.parse(fs.readFileSync(`${S}/rows.json`, 'utf8'));
const med = a => { const s = [...a].sort((x, y) => x - y); const n = s.length; return n ? (n % 2 ? s[n >> 1] : (s[n / 2 - 1] + s[n / 2]) / 2) : NaN; };
const q = (a, p) => { const s = [...a].sort((x, y) => x - y); return s.length ? s[Math.min(s.length - 1, Math.floor(p * s.length))] : NaN; };
const f3 = x => (isFinite(x) ? x.toFixed(3) : '-');
const pc = x => (isFinite(x) ? (100 * x).toFixed(1) + '%' : '-');
// Clean: completed, sized exactly (no flag), no death, no bonus event, some kill XP
const drop = {};
const rows = all.filter(r => {
  const why = !r.levelOk ? 'level not known at completion' : r.noPct ? 'XP lines without a percent' : r.flag ? 'reward estimated (~ / ?)' : r.dth ? 'died in the crawl' : r.bonus ? 'bonus XP event' : r.kill < 0.05 ? 'under 5% of a level of kill XP' : r.D === '-' ? 'no difficulty' : null;
  if (why) drop[why] = (drop[why] || 0) + 1; return !why;
});
const out = [];
const P = s => out.push(s);
P(`Crawls read: ${all.length} completed below 50 joined to their completion line; kept ${rows.length}. Left out: ${Object.entries(drop).map(([k, v]) => `${v} ${k}`).join(', ')}.`);
P(`Span: ${rows[0]?.when} to ${rows.at(-1)?.when}. In one level (no ding during the crawl or from its reward): ${rows.filter(r => r.inLevel).length}.`);
P('');
// Table by difficulty
P('| D | Crawls | In one level | Share, levels (median, middle half) | Share, raw XP (median, middle half) | Share in one level (median) | 0.2/(1+0.1D) |');
P('|---|---|---|---|---|---|---|');
for (const D of ['0', '1', '2', '3', '4']) {
  const r = rows.filter(x => x.D === D); if (!r.length) continue;
  const il = r.filter(x => x.inLevel);
  P(`| ${D} | ${r.length} | ${il.length} | ${f3(med(r.map(x => x.ratio)))} (${f3(q(r.map(x => x.ratio), .25))}-${f3(q(r.map(x => x.ratio), .75))}) | ${f3(med(r.map(x => x.rawRatio)))} (${f3(q(r.map(x => x.rawRatio), .25))}-${f3(q(r.map(x => x.rawRatio), .75))}) | ${f3(med(il.map(x => x.ratio)))} | ${f3(0.2 / (1 + 0.1 * +D))} |`);
}
P('');
// By rank (classes) at D4, raw
P('| Class rank (penalty) | D4 crawls | Share, raw (median) | Class+race rank: crawls, share |');
P('|---|---|---|---|');
for (const k of [0, 1, 2, 3]) {
  const r = rows.filter(x => x.D === '4' && x.rankC === k), r2 = rows.filter(x => x.D === '4' && x.rankAll === k);
  P(`| ${k} (+${k * 10}%) | ${r.length} | ${f3(med(r.map(x => x.rawRatio)))} | ${r2.length}, ${f3(med(r2.map(x => x.rawRatio)))} |`);
}
P('');
// By level band at D4, raw
P('| Level band | D4 crawls | Share, raw (median) | Share, levels (median) | Kill XP, levels (median) |');
P('|---|---|---|---|---|');
for (const [a, b] of [[1, 10], [11, 19], [20, 25], [26, 33], [34, 39], [40, 45], [46, 49]]) {
  const r = rows.filter(x => x.D === '4' && x.Lend >= a && x.Lend <= b);
  P(`| ${a}-${b} | ${r.length} | ${f3(med(r.map(x => x.rawRatio)))} | ${f3(med(r.map(x => x.ratio)))} | ${f3(med(r.map(x => x.kill)))} |`);
}
P('');
// Models: predict reward (in levels at completion), error = |pred/actual - 1|
// Predictions work in raw: pred share s -> predicted rewRaw = s * raw; error on reward = s*raw/rewRaw - 1 = s/rawRatio - 1
const err = (preds) => { const e = preds.map(Math.abs); return { med: med(e), p90: q(e, .9), bias: med(preds) }; };
const loo = (fitFn, keyFn) => rows.map((r, i) => { const rest = rows.filter((_, j) => j !== i && (!keyFn || keyFn(rows[j]) === keyFn(r))); const p = rest.length >= 3 ? fitFn(rest, r) : NaN; return p / r.rewRaw - 1; }).filter(isFinite);
const models = [];
const shareFit = (rest) => med(rest.map(x => x.rawRatio));
models.push(['20% of the crawl\'s XP (the belief)', rows.map(r => 0.2 * r.raw / r.rewRaw - 1)]);
models.push(['One share of the crawl\'s XP, fitted', loo((rest, r) => shareFit(rest) * r.raw)]);
models.push(['A share per difficulty, fitted', loo((rest, r) => shareFit(rest) * r.raw, x => x.D)]);
models.push(['20% of base XP: 0.2/(1+0.1D) of the crawl\'s XP', rows.map(r => (0.2 / (1 + 0.1 * +r.D)) * r.raw / r.rewRaw - 1)]);
models.push(['s/(1+0.1D) of the crawl\'s XP, s fitted', loo((rest, r) => med(rest.map(x => x.rawRatio * (1 + 0.1 * +x.D))) / (1 + 0.1 * +r.D) * r.raw)]);
models.push(['s/(1+0.1 x class rank), s fitted', loo((rest, r) => med(rest.map(x => x.rawRatio * (1 + 0.1 * x.rankC))) / (1 + 0.1 * r.rankC) * r.raw)]);
models.push(['s x kills x XP of its last 10 kills, s fitted', loo((rest, r) => med(rest.map(x => x.rewRaw / (x.xpN * x.endPerKill))) * r.xpN * r.endPerKill)]);
models.push(['Share in levels, no raw conversion (one share)', loo((rest, r) => med(rest.map(x => x.ratio)) * r.kill / r.rew * r.rewRaw)]);
// Fixed amount per level x difficulty: reward raw from same D crawls within +-2 levels (unpenalized: x (1+0.1 rank))
models.push(['A fixed amount per level and difficulty (same D, +-2 levels)', rows.map((r, i) => {
  const nb = rows.filter((x, j) => j !== i && x.D === r.D && Math.abs(x.Lend - r.Lend) <= 2);
  if (nb.length < 2) return NaN;
  return med(nb.map(x => x.rewRaw)) / r.rewRaw - 1;
}).filter(isFinite)]);
models.push(['A fixed amount per level, difficulty and rank (reward in levels x (1+0.1 rank))', rows.map((r, i) => {
  const nb = rows.filter((x, j) => j !== i && x.D === r.D && Math.abs(x.Lend - r.Lend) <= 2);
  if (nb.length < 2) return NaN;
  return med(nb.map(x => x.rewRaw * (1 + 0.1 * x.rankC))) / (1 + 0.1 * r.rankC) / r.rewRaw - 1;
}).filter(isFinite)]);
P('| Model | Crawls | Typical miss (median) | 9 in 10 within | Bias (median) |');
P('|---|---|---|---|---|');
for (const [n, e] of models) { const x = err(e); P(`| ${n} | ${e.length} | ${pc(x.med)} | ${pc(x.p90)} | ${x.bias >= 0 ? '+' : ''}${pc(x.bias)} |`); }
P('');
// Outliers
const outl = rows.filter(r => Math.abs(r.rawRatio / med(rows.map(x => x.rawRatio)) - 1) > 0.35);
P(`Outliers (raw share more than 35% off the median): ${outl.length}`);
for (const r of outl) P(`- ${r.when} ${r.trio} ${r.zone} D${r.D} L${r.l0}-${r.l1} ${r.min} min, ${r.kills} kills, kill ${r.kill} lv + reward ${r.rew} lv, raw share ${f3(r.rawRatio)}`);
fs.writeFileSync(`${S}/fit.md`, out.join('\n'));
// Per-crawl table
const t = ['| Crawl | Trio | Rank | Place | D | Levels | Min | Kills | Kill XP (lv) | Reward (lv) | Share lv | Share raw |', '|---|---|---|---|---|---|---|---|---|---|---|---|'];
for (const r of rows) t.push(`| ${r.when} | ${r.trio} | ${r.rankC} | ${r.zone} | ${r.D} | ${r.l0}-${r.Lend} | ${r.min} | ${r.kills} | ${r.kill.toFixed(2)} | ${r.rew.toFixed(2)} | ${f3(r.ratio)} | ${f3(r.rawRatio)} |`);
fs.writeFileSync(`${S}/table.md`, t.join('\n'));
console.log(out.join('\n'));

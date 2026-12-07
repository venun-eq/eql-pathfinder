// Backtest for docs/specs/routes-count-crawls.md, "The proof": would a range of runs, worked out from the crawls played
// before, have held the count each past stretch took? Reads a copy of pathfinder.db read only (visits, kills, levels).
// Prints places, difficulties, levels, class abbreviations and counts: no names and no clock times.
//
// node tools/crawl-ranges.mjs <copy of pathfinder.db> [options]
//   --window 2              earlier crawls within this many levels of the stretch's start
//   --rule min-max          the rule the table, the misses and --detail use (see RULES)
//   --pos ding|own|floor    where in its level the stretch starts: the trio's last ding and every kill and chest since
//                           (default), the first crawl's own lines, or the bottom of the level
//   --chest kept|none|flat  the Reward Chest in a crawl's XP: as measured, else 20% of the kills' (default); left out;
//                           always 20% of the kills'
//   --matrix                each run reads the cell at the level it starts from, not the stretch's start
//   --fallback              stretches with no range: a window of 5, then the nearest other difficulty
//   --since <ISO time>      history and stretches from this time on
//   --grouped solo|all|only crawls played with other players (over half the kills in a party): left out (default),
//                           kept with the solo ones, or alone
//   --trio any|same         earlier crawls by every trio (default), or by the stretch's own trio only
//   --before                the first run's slip, to compare: the penalty taken off twice (raw / m, then / m again)
//   --character <character> only this character's visits, kills and levels (a copy that holds several); the name is never printed
//   --detail                one line per stretch;  --show <n> one stretch's runs and earlier crawls;  --json <file>
//
// Where this script differs from the engine's CrawlFacts.Of by design (docs/specs/crawl-matrix.md, "Match"):
//   - a crawl is grouped when over half its kills were in a party; the engine says half or more;
//   - a visit whose trio the log filled from the next /who is left out here; the engine keeps it;
//   - a chest that dinged the cap keeps only its measured part here; the engine adds the rest of its fifth in the cap's bar;
//   - the script prices a crawl's kills at its starting rank; the engine at each level's rank.
//
// Units: a crawl's raw XP is in level-1 bars (the fitted table below), the same whatever the XP penalty: the penalty
// is a bigger bar (docs/pace.md), so a run moves a trio raw / (bar(L) x its multiplier) of level L.

import { writeFileSync } from "node:fs";
import { DatabaseSync } from "node:sqlite";

const args = process.argv.slice(2);
const opt = (k, d) => {
  const i = args.indexOf(k);
  return i >= 0 ? args[i + 1] : d;
};
const DB = args[0];
if (!DB || DB.startsWith("--")) {
  console.error("usage: node tools/crawl-ranges.mjs <copy of pathfinder.db> [options]");
  process.exit(1);
}
const WINDOW = +opt("--window", 2),
  SINCE = opt("--since", ""),
  POS = opt("--pos", "ding"),
  CHEST = opt("--chest", "kept");
const RULE = opt("--rule", "min-max"),
  JSON_OUT = opt("--json", ""),
  SHOW = opt("--show", "");
const GROUPED = opt("--grouped", "solo"),
  TRIO = opt("--trio", "any");
const CHARACTER = opt("--character", "");
const BEFORE = args.includes("--before"),
  DETAIL = args.includes("--detail"),
  MATRIX = args.includes("--matrix"),
  FALLBACK = args.includes("--fallback");

// The fitted bar table (docs/specs/at-cap-levels.md, reward-xp-findings): bar(L)/bar(L-1), 2..49; 50 is 1.12.
const G = [
  0, 0, 0.81, 1.46, 1.76, 2.03, 0.79, 1.39, 1.34, 1.25, 1.24, 1.33, 1.35, 0.76, 1.52, 1.15, 1.07, 1.19, 1.13, 1.09,
  1.14, 1.14, 1.08, 1.15, 1.16, 1.13, 1.02, 1.04, 1.14, 1.05, 1.96, 0.62, 1.08, 1.12, 1.07, 2.12, 0.63, 1.1, 1.08, 1.07,
  2.26, 0.58, 1.12, 1.32, 1.08, 2.02, 0.72, 1.06, 1.01, 1.1,
];
const BAR = [1, 1];
for (let l = 2; l <= 50; l++) BAR[l] = BAR[l - 1] * (l < G.length ? G[l] : 1.12);
const bar = l => BAR[l];

// The XP penalty: 1 + 0.1 x the trio's most-reincarnated class (classes only), at most 4x (docs/pace.md).
const FULL = {
  WAR: "Warrior",
  CLR: "Cleric",
  PAL: "Paladin",
  RNG: "Ranger",
  SHD: "Shadow Knight",
  DRU: "Druid",
  MNK: "Monk",
  BRD: "Bard",
  ROG: "Rogue",
  SHM: "Shaman",
  NEC: "Necromancer",
  WIZ: "Wizard",
  MAG: "Magician",
  ENC: "Enchanter",
  BST: "Beastlord",
  BER: "Berserker",
};
const db = new DatabaseSync(DB, { readOnly: true });
// One character's rows when --character names it (the copy's tables hold every character's).
const who = (where, col = "character") => (CHARACTER ? `${where ? `${where} and` : "where"} ${col} = ?` : where);
const mine = CHARACTER ? [CHARACTER] : [];
const reincs = db.prepare(`select time, detail from levels ${who("where kind = 'reincarnate-class'")}`).all(...mine);
const rank = (trio, t) =>
  Math.max(0, ...trio.split("/").map(c => reincs.filter(r => r.detail === FULL[c] && r.time <= t).length));
const mult = (trio, t) => 1 + Math.min(3, 0.1 * rank(trio, t));

const partyShare = new Map(
  db
    .prepare(`select visit_id v, avg(party) p from kills ${who("")} group by visit_id`)
    .all(...mine)
    .map(r => [r.v, r.p]),
);
const all = db
  .prepare(`select json from visits ${who("")} order by start`)
  .all(...mine)
  .map(r => JSON.parse(r.json))
  .filter(v => !SINCE || v.Start >= SINCE);

// A crawl's raw XP: kills by level, plus the chest (measured when sized, else 20% of the kills'). `played` is the same in
// levels of the trio's own bars, which needs no table: the check on the stretch's start below uses it.
function crawlXp(v, m) {
  let kill = 0,
    killLv = 0,
    chest = 0,
    chestLv = 0,
    measured = (v.Rewards ?? []).length > 0;
  for (const [l, p] of Object.entries(v.KillPercentByLevel ?? {})) {
    kill += (p / 100) * bar(+l) * m;
    killLv += p / 100;
  }
  for (const r of v.Rewards ?? []) {
    if (v.RewardSizing || r.Sizing || r.Estimated || !(r.Share > 0)) {
      measured = false;
      continue;
    }
    const fill = Math.min(r.Share, Math.max(0, 100 - r.BarStart)); // the part that fills the landing level
    chest += (fill / 100) * bar(r.Level) * m + (Math.max(0, r.Share - fill) / 100) * bar(Math.min(50, r.Level + 1)) * m;
    chestLv += r.Share / 100;
  }
  if (CHEST === "none") chest = 0;
  else if (CHEST === "flat" || !measured) {
    chest = v.Completed ? 0.2 * kill : 0;
    chestLv = v.Completed ? 0.2 * killLv : 0;
  }
  return { kill, chest, raw: (kill + chest) / (BEFORE ? m : 1), measured, played: killLv + chestLv };
}

// Where in the bar the crawl started: the trio's last ding to its level, then every kill and chest since.
const dings = db.prepare(`select time, level, detail from levels ${who("where kind = 'ding'")}`).all(...mine);
const killRows = db
  .prepare(
    `select k.time, k.level, k.pct, v.trio from kills k join visits v on v.id = k.visit_id and v.character = k.character
     ${who("where k.xp_unknown = 0", "k.character")}`,
  )
  .all(...mine);
const rewardRows = all.flatMap(v => (v.Rewards ?? []).map(r => ({ ...r, trio: v.Trio })));
function startPosFromDing(v) {
  const L = v.LevelStart;
  const d = dings
    .filter(x => x.detail === v.Trio && x.level === L && x.time <= v.Start)
    .map(x => x.time)
    .sort()
    .pop();
  if (!d) return null;
  let f = killRows
    .filter(k => k.trio === v.Trio && k.level === L && k.time >= d && k.time < v.Start)
    .reduce((a, k) => a + k.pct, 0);
  for (const r of rewardRows) {
    if (r.trio !== v.Trio || r.Time < d || r.Time >= v.Start || r.Sizing || !(r.Share > 0)) continue;
    if (r.Level === L) f += Math.min(r.Share, 100 - r.BarStart);
    else if (r.Level === L - 1) f += Math.max(0, r.Share - (100 - r.BarStart));
  }
  return f < 100 ? L + f / 100 : null;
}
function startPosOwn(v) {
  const k = v.KillPercentByLevel ?? {},
    r = (v.Rewards ?? [])[0];
  if (r && r.Level === v.LevelStart && !r.Sizing)
    return v.LevelStart + Math.max(0, r.BarStart - (r.KillPercentByLevel?.[r.Level] ?? 0)) / 100;
  if (v.LevelEnd > v.LevelStart) return v.LevelStart + Math.max(0, 100 - (k[v.LevelStart] ?? 0)) / 100;
  return null;
}
const startPos = v =>
  POS === "floor" ? v.LevelStart : POS === "own" ? startPosOwn(v) : (startPosFromDing(v) ?? startPosOwn(v));

const playable = v =>
  !v.OpenWorld &&
  v.Difficulty != null &&
  v.Trio &&
  v.LevelStart < 50 &&
  (GROUPED === "all" || (GROUPED === "only") === isGrouped(v));
const isGrouped = v => (partyShare.get(v.Id) ?? 0) > 0.5;
const crawls = all.filter(playable).map(v => ({
  v,
  place: v.BaseZone,
  d: v.Difficulty,
  trio: v.Trio,
  fin: v.Completed,
  lv: v.LevelStart,
  end: v.LevelEnd,
  min: v.ActiveSeconds / 60,
  m: mult(v.Trio, v.Start),
  t: v.Start,
}));
for (const c of crawls) Object.assign(c, crawlXp(c.v, c.m));
const grouped = all.filter(v => !v.OpenWorld && v.Difficulty != null && isGrouped(v)).length;

// Stretches: one trio's consecutive crawls at one place and difficulty; any other visit with play breaks it.
const stretches = [];
let cur = null;
for (const v of all) {
  const c = crawls.find(x => x.v === v);
  if (!c) {
    if ((v.Kills ?? 0) > 0 || v.ActiveSeconds >= 180) cur = null;
    continue;
  }
  if (!cur || cur.place !== c.place || cur.d !== c.d || cur.trio !== c.trio) {
    cur = { place: c.place, d: c.d, trio: c.trio, runs: [] };
    stretches.push(cur);
  }
  cur.runs.push(c);
}

// One run of `raw` XP from `pos` at the multiplier m; and how many runs reach level `to`.
function advance(pos, raw, m, to) {
  let L = Math.floor(pos + 1e-9),
    f = Math.max(0, pos - L),
    left = raw / m;
  while (left > 0 && L < to) {
    const need = (1 - f) * bar(L);
    if (left >= need) {
      left -= need;
      L++;
      f = 0;
    } else {
      f += left / bar(L);
      left = 0;
    }
  }
  return L + f;
}
function runsNeeded(pos, to, raw, m) {
  let n = 0;
  if (!(raw > 0)) return Infinity;
  while (Math.floor(pos + 1e-9) < to && n < 200) {
    pos = advance(pos, raw, m, to);
    n++;
  }
  return n;
}
const q = (a, p) => {
  const s = [...a].sort((x, y) => x - y);
  const i = (s.length - 1) * p,
    lo = Math.floor(i);
  return s[lo] + (s[Math.min(lo + 1, s.length - 1)] - s[lo]) * (i - lo);
};
const sd = a => {
  const m = a.reduce((s, x) => s + x, 0) / a.length;
  return Math.sqrt(a.reduce((s, x) => s + (x - m) ** 2, 0) / Math.max(1, a.length - 1));
};
// Each rule turns earlier crawls' values (raw XP, or minutes) into [low, high]; null when too few.
const RULES = {
  "min-max": a => (a.length >= 2 ? [Math.min(...a), Math.max(...a)] : null),
  "last 5 min-max": a => (a.length >= 2 ? [Math.min(...a.slice(-5)), Math.max(...a.slice(-5))] : null),
  "middle half": a => (a.length >= 3 ? [q(a, 0.25), q(a, 0.75)] : null),
  "median +/- sd": a => (a.length >= 3 ? [q(a, 0.5) - sd(a), q(a, 0.5) + sd(a)] : null),
  "one crawl": a => (a.length === 1 ? [a[0], a[0]] : null),
};
const pool = (first, place, d, w, lv = first.lv) =>
  crawls.filter(
    r =>
      r.fin &&
      r.t < first.t &&
      r.place === place &&
      r.d === d &&
      Math.abs(r.lv - lv) <= w &&
      (TRIO !== "same" || r.trio === first.trio),
  );

// The range a rule gives from a pool of earlier crawls: runs [lo, hi] and minutes [minLo, minHi], and a middle guess.
function range(f, s, pos, target, place, d, w) {
  const first = s.runs[0],
    before = pool(first, place, d, w);
  const rx = f(before.map(r => r.raw)),
    rm = f(before.map(r => r.min));
  if (!rx) return null;
  let lo = runsNeeded(pos, target, rx[1], first.m),
    hi = runsNeeded(pos, target, Math.max(rx[0], 1e-9), first.m);
  let minLo = Math.round(lo * Math.max(0, rm[0])),
    minHi = Math.round(hi * rm[1]);
  if (MATRIX) {
    const sim = side => {
      // side 1: each run at its cell's high end (fewest runs); 0: the low end
      let p = pos,
        n = 0,
        mins = 0;
      while (Math.floor(p + 1e-9) < target && n < 200) {
        const cell = pool(first, place, d, w, Math.floor(p + 1e-9));
        const rr = f(cell.map(r => r.raw)),
          rmm = f(cell.map(r => r.min));
        if (!rr || !(rr[side] > 0)) return null;
        p = advance(p, rr[side], first.m, target);
        n++;
        mins += Math.max(0, rmm[side]);
      }
      return { n, mins };
    };
    const a = sim(1),
      b = sim(0);
    if (!a || !b) return null;
    lo = a.n;
    hi = b.n;
    minLo = Math.round(Math.min(a.mins, b.mins));
    minHi = Math.round(Math.max(a.mins, b.mins));
  }
  return {
    lo,
    hi,
    minLo,
    minHi,
    minMid:
      ((lo + hi) / 2) *
      q(
        before.map(r => r.min),
        0.5,
      ),
    earlier: before.length,
    below: before.reduce((a, r) => a + first.lv - r.lv, 0) / before.length,
    best: Math.max(...before.map(r => r.raw)),
  };
}

const out = [];
const skipped = { noLevel: 0, noStart: 0, noFinished: 0 };
for (const s of stretches) {
  if (!s.runs.some(r => r.fin)) {
    skipped.noFinished++;
    continue;
  }
  const first = s.runs[0],
    target = s.runs[s.runs.length - 1].end;
  if (target <= first.lv) {
    skipped.noLevel++;
    continue;
  }
  const pos = startPos(first.v);
  if (pos == null) {
    skipped.noStart++;
    continue;
  }
  const k = s.runs.findIndex(r => r.end >= target); // the run that reached it
  const upTo = s.runs.slice(0, k + 1);
  const took = upTo.filter(r => r.fin).length,
    minutes = upTo.reduce((a, r) => a + r.min, 0);
  const played = upTo.reduce((a, r) => a + r.played, 0),
    playedBeforeLast = played - upTo[k].played;
  const res = {
    place: s.place,
    d: s.d,
    trio: s.trio,
    rank: rank(s.trio, first.t),
    from: +pos.toFixed(2),
    to: target,
    took,
    unfinished: upTo.length - took,
    lastUnfinished: !upTo[k].fin,
    minutes: Math.round(minutes),
    played: +played.toFixed(2),
    playedBeforeLast: +playedBeforeLast.toFixed(2),
    rules: {},
    fallback: {},
  };
  Object.defineProperty(res, "s", { value: s });
  const judge = r =>
    r &&
    Object.assign(r, {
      hit: took >= r.lo && took <= r.hi,
      hitAll: upTo.length >= r.lo && upTo.length <= r.hi,
      minHit: minutes >= r.minLo && minutes <= r.minHi,
      minRatio: minutes / r.minMid,
    });
  for (const [name, f] of Object.entries(RULES))
    res.rules[name] = judge(range(f, s, pos, target, s.place, s.d, WINDOW));
  if (FALLBACK && !res.rules[RULE]) {
    res.fallback["window 5"] = judge(range(RULES[RULE], s, pos, target, s.place, s.d, 5));
    const others = [...new Set(crawls.filter(r => r.place === s.place && r.d !== s.d).map(r => r.d))].sort(
      (a, b) => Math.abs(a - s.d) - Math.abs(b - s.d) || a - b,
    );
    for (const d of others) {
      const r = range(RULES[RULE], s, pos, target, s.place, d, WINDOW);
      if (r) {
        res.fallback["other difficulty"] = judge(Object.assign(r, { from: d }));
        break;
      }
    }
    if (!res.fallback["other difficulty"]) res.fallback["other difficulty"] = null;
  }
  out.push(res);
}

// Report
const pct = (a, b) => (b ? `${a}/${b} (${Math.round((100 * a) / b)}%)` : "0/0");
const summary = (name, list, get) => {
  const r = list.filter(o => get(o)),
    hits = r.filter(o => get(o).hit).length,
    w = r.map(o => get(o).hi - get(o).lo + 1);
  const fewer = r.filter(o => !get(o).hit && o.took < get(o).lo).length,
    more = r.filter(o => !get(o).hit && o.took > get(o).hi).length;
  const mr = r.map(o => get(o).minRatio).filter(x => Number.isFinite(x));
  return (
    `${name.padEnd(17)} ranged ${String(r.length).padStart(3)}/${list.length}  hit ${pct(hits, r.length)}, counting unfinished ${r.filter(o => get(o).hitAll).length}; ` +
    `missed by fewer ${fewer}, more ${more}  width median ${r.length ? q(w, 0.5) : "-"}, max ${r.length ? Math.max(...w) : "-"}, one count ${w.filter(x => x === 1).length}  ` +
    `minutes in range ${r.filter(o => get(o).minHit).length}, within 25% of the middle ${mr.filter(x => Math.abs(x - 1) <= 0.25).length}`
  );
};
console.log(
  `window +/-${WINDOW} levels, start from ${POS}, chest ${CHEST}${MATRIX ? ", matrix" : ""}${SINCE ? `, since ${SINCE.slice(0, 10)}` : ""}`,
);
console.log(
  `crawls below 50 (${GROUPED === "solo" ? "solo" : GROUPED === "only" ? "grouped only" : "solo and grouped"}${TRIO === "same" ? ", earlier crawls by the same trio" : ""}): ${crawls.filter(c => c.fin).length} finished, ${crawls.filter(c => !c.fin).length} unfinished; grouped in the log: ${grouped}`,
);
console.log(
  `stretches: ${out.length} reached a level; ${skipped.noLevel} reached none; ${skipped.noFinished} had no finished crawl; ${skipped.noStart} start unknown`,
);
for (const name of Object.keys(RULES)) console.log(summary(name, out, o => o.rules[name]));
const ok = out.filter(o => o.from + o.played >= o.to - 0.05 && o.from + o.playedBeforeLast < o.to + 0.05).length;
console.log(
  `start check (the runs' own levels, no table): ${ok}/${out.length} reach the level at the run that reached it`,
);

const by = {};
for (const o of out) {
  const key = `${o.place} D${o.d}`;
  by[key] ??= [];
  by[key].push(o);
}
console.log(
  `\nBy place, rule "${RULE}": stretches | ranged | hit | median width | runs taken, median (min-max) | misses (took vs range)`,
);
for (const [k, a] of Object.entries(by).sort((x, y) => y[1].length - x[1].length)) {
  const r = a.filter(o => o.rules[RULE]),
    miss = r.filter(o => !o.rules[RULE].hit).map(o => `${o.took} vs ${o.rules[RULE].lo}-${o.rules[RULE].hi}`);
  console.log(
    `${k.padEnd(36)} ${String(a.length).padStart(2)} | ${String(r.length).padStart(2)} | ${String(r.filter(o => o.rules[RULE].hit).length).padStart(2)} | ` +
      `${
        r.length
          ? q(
              r.map(o => o.rules[RULE].hi - o.rules[RULE].lo + 1),
              0.5,
            )
          : "-"
      } | ${q(
        a.map(o => o.took),
        0.5,
      )} (${Math.min(...a.map(o => o.took))}-${Math.max(...a.map(o => o.took))}) | ${miss.join(", ")}`,
  );
}
const line = (i, o, r) =>
  `${i} ${o.place} D${o.d} ${o.trio} rank ${o.rank} ${o.from}->${o.to} took ${o.took}${o.unfinished ? `+${o.unfinished} unfinished` : ""} ${o.minutes} min` +
  (r
    ? ` | earlier ${r.earlier}: ${r.lo}-${r.hi} runs${r.hit ? "" : " MISS"}, ${r.minLo}-${r.minHi} min`
    : " | no range");
console.log(`\nMisses, rule "${RULE}":`);
const own = o =>
  q(
    o.s.runs.filter(r => r.fin && r.end <= o.to).map(r => r.raw),
    0.5,
  );
out.forEach((o, i) => {
  const r = o.rules[RULE];
  if (r && !r.hit)
    console.log(
      `${line(i, o, r)} | earlier crawls ${r.below.toFixed(1)} levels below the start; own median ${(own(o) / r.best).toFixed(2)} x the earlier best`,
    );
});
for (const hit of [true, false]) {
  const a = out.filter(o => o.rules[RULE] && o.rules[RULE].hit === hit);
  if (a.length)
    console.log(
      `${hit ? "hits  " : "misses"} ${a.length}: earlier crawls a median ${q(
        a.map(o => o.rules[RULE].below),
        0.5,
      ).toFixed(1)} levels below the start; own median a median ${q(
        a.map(o => own(o) / o.rules[RULE].best),
        0.5,
      ).toFixed(2)} x the earlier best; levels to go a median ${q(
        a.map(o => o.to - o.from),
        0.5,
      ).toFixed(1)}`,
    );
}
const mr = out.filter(o => o.rules[RULE]).map(o => Math.abs(o.rules[RULE].minRatio - 1));
if (mr.length)
  console.log(
    `minutes: the stretch's total against runs-middle x median crawl minutes, off by a median ${Math.round(100 * q(mr, 0.5))}%, within 25% ${mr.filter(x => x <= 0.25).length}/${mr.length}, 50% ${mr.filter(x => x <= 0.5).length}/${mr.length}`,
  );
if (FALLBACK) {
  const none = out.filter(o => !o.rules[RULE]);
  console.log(
    `\nNo range by "${RULE}": ${none.length}; earlier crawls there within ${WINDOW}: none ${none.filter(o => !o.rules["one crawl"]).length}, one ${none.filter(o => o.rules["one crawl"]).length}`,
  );
  console.log(summary("one crawl", none, o => o.rules["one crawl"]));
  for (const name of ["window 5", "other difficulty"]) console.log(summary(name, none, o => o.fallback[name]));
  console.log(summary("5, then other", none, o => o.fallback["window 5"] ?? o.fallback["other difficulty"]));
  console.log(
    summary(
      "5, other, one",
      none,
      o => o.fallback["window 5"] ?? o.fallback["other difficulty"] ?? o.rules["one crawl"],
    ),
  );
}
if (DETAIL)
  out.forEach((o, i) => {
    console.log(line(i, o, o.rules[RULE]));
  });
if (SHOW !== "") {
  const o = out[+SHOW],
    s = o.s,
    first = s.runs[0],
    f = (x, n = 3) => x.toFixed(n);
  console.log(
    `\nStretch ${SHOW}: ${o.place} D${o.d}, rank ${o.rank} (x${f(first.m, 1)}), from ${o.from} to ${o.to}; bars (level-1 units) ${[...Array(o.to - Math.floor(o.from)).keys()].map(i => `${Math.floor(o.from) + i}: ${f(bar(Math.floor(o.from) + i), 2)}`).join(", ")}`,
  );
  for (const r of s.runs)
    console.log(
      `  run ${r.fin ? "finished  " : "unfinished"} ${r.lv}->${r.end}  kills ${f(r.kill)} + chest ${f(r.chest)}${r.measured ? "" : " (20%)"} = raw ${f(r.raw)}  as played ${f(r.played, 2)} levels  ${Math.round(r.min)} min`,
    );
  for (const r of pool(first, s.place, s.d, WINDOW))
    console.log(
      `  earlier at ${r.lv}, rank ${Math.round((r.m - 1) * 10)}: kills ${f(r.kill)} + chest ${f(r.chest)}${r.measured ? "" : " (20%)"} = raw ${f(r.raw)}  ${Math.round(r.min)} min`,
    );
  for (const [n, r] of Object.entries(o.rules))
    if (r) console.log(`  ${n}: ${r.lo}-${r.hi} runs, ${r.minLo}-${r.minHi} min`);
}
if (JSON_OUT) writeFileSync(JSON_OUT, JSON.stringify({ out, crawls: crawls.map(({ v, t, ...c }) => c) }, null, 1));

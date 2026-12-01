"use strict";
// ---------------------------------------------------------------- crawls
let sortKey = "start", sortDir = -1;
// How each visit's trio is known (the log never says when a loadout changes, so spells check the carried one).
const trioHow = {
  who: "Shown by /who during this visit.",
  spells: "Checked against the spells you cast here.",
  partial: "* Worked out from the spells you cast here; other trios would fit them too.",
  slot: v => `Loadout ${v.slot}: Pathfinder saw you swap to it, and knows its trio from your last /who or reincarnation there.`,
  unmet: "Played on a loadout Pathfinder hadn't met; no /who named it.",
  carried: "Carried over from your last /who or reincarnation; nothing cast here to check it by.",
};
/** Where a visit's minutes went, from the engine's whole and four parts (the page works out none of them). */
function clockTip(v) {
  const zin = v.unknownZone ? "From your log's first line" : "Zoned in";
  const head = v.zonedOut == null ? `${zin} ${hm(v.start)}, still inside: ${fmt(v.wholeMinutes)} min so far`
    : v.state === "paused" ? `${zin} ${hm(v.start)}, out ${hm(v.zonedOut)}, not back yet: ${fmt(v.wholeMinutes)} min so far`
    : `${zin} ${hm(v.start)}, out ${hm(v.zonedOut)}: ${fmt(v.wholeMinutes)} min`;
  return [head, `Active ${fmt(v.activeMinutes)}`, `Idle ${fmt(v.idleMinutes)}`,
    ...(v.kind === "raid" ? [] : [`After it completed (looting, walking out) ${fmt(v.afterMinutes)}`]),
    `Outside the instance (a death, an errand) ${fmt(v.outsideMinutes)}`].join("\n");
}
/**
 * What the row's Gained and Lv/h say, from the engine's one state word (VisitStats.Gain): "levels", "estimate", "unsized", "ding" (levels, then the
 * cap's bar), "bar" (at the cap, kept), "carried" (the cap has since risen) and "lost" (a reincarnation took the bar). The page words them, works out none.
 */
const approx = '<span class="dim">≈</span>';
const barPct = v => v.capBar > 0 && v.capBar < 0.5 ? "<1" : String(Math.round(v.capBar));
const barText = v => `${v.rewardEstimated ? approx : ""}+${barPct(v)}% bar`;
/** The cap this visit's bar belongs to: its own day's, since the page's cap may have risen since. */
const barCap = v => v.gain === "ding" ? v.levelEnd : v.levelStart;
const lostWords = v => `lost to the reincarnation on ${dt(v.lostAt)}: ${v.trio ?? "this trio"} reincarnated before the cap rose and started again at 1`;
const keptFor = v => `kept for ${barCap(v) + 1} ${data.reinc?.capNotOwned ? `if you buy ${data.reinc.capNotOwned}` : "when the cap rises"}, unless ${v.trio ?? "this trio"} reincarnates first`;
function gainTip(v) {
  const est = v.rewardEstimated ? ", with the completion XP estimated" : "";
  switch (v.gain) {
    case "estimate": return `${fmt(v.killLevels, 2)} levels from kills and ≈${fmt(v.rewardLevels, 2)} from the completion XP, a fifth of the XP the kills gave. Your next ding measures it.`;
    case "unsized": return "Plus the completion XP, measured at your next ding.";
    case "ding": return `${fmt(v.killLevels + v.rewardLevels, 2)} levels up to the ding to ${barCap(v)}, then ${barPct(v)}% of ${barCap(v)}'s bar${est}. The bar gives no level now and is ${v.lostAt ? lostWords(v) : v.capRose ? `carried into ${barCap(v) + 1} when the cap rose` : keptFor(v)}.`;
    case "bar": return `${barPct(v)}% of level ${barCap(v)}'s bar${est}. It gives no level now and is ${keptFor(v)}.`;
    case "carried": return `${barPct(v)}% of level ${barCap(v)}'s bar${est}, carried into ${barCap(v) + 1} when the cap rose.`;
    case "lost": return `Lost to the reincarnation on ${dt(v.lostAt)}: ${v.trio ?? "this trio"} reincarnated before the cap rose and started again at 1.`;
    default: return "";
  }
}
function gainCell(v) {
  const levels = fmt(v.killLevels + v.rewardLevels, 2);
  let html;
  switch (v.gain) {
    case "estimate": html = approx + levels; break;
    case "unsized": html = `${levels} <span class="dim">+?</span>`; break;
    case "ding": html = `${levels} ${v.lostAt ? `<span class="dim">${barText(v)}, lost</span>` : barText(v)}`; break;
    case "bar": case "carried": html = v.capBar > 0 ? barText(v) : ""; break;
    case "lost": html = v.capBar > 0 ? `<span class="dim">${barText(v)}, lost</span>` : ""; break;
    default: html = levels;
  }
  const tip = gainTip(v);
  return html && tip ? `<span title="${esc(tip)}">${html}</span>` : html;
}
function levelsPerHourCell(v) {
  if (v.gain === "bar" || v.gain === "carried" || v.gain === "lost") return "";
  if (v.gain === "ding") return v.levelsPerHour == null ? rateCell(null)
    : `<span title="${esc(`Levels an active hour up to the ding to ${barCap(v)}: ${fmt(v.killLevels + v.rewardLevels, 2)} levels in ${fmt(v.dingMinutes, 0)} active minutes. After the ding it filled ${barPct(v)}% of ${barCap(v)}'s bar.`)}">${fmt(v.levelsPerHour)} <span class="dim">to ding</span></span>`;
  const cell = rateCell(v.levelsPerHour);
  return v.gain === "estimate" && v.levelsPerHour != null ? `<span title="${esc(gainTip(v))}">${approx}${cell}</span>` : cell;
}

/** The kinds of visit the engine judges by (VisitKinds), and what each holds. A visit with no kind is in no pace or rate. */
const KINDS = [
  ["all", "All", () => `Every visit your search and "Hide visits too short to judge" let through.`],
  ["leveling", "Leveling", () => levelsToo() ? `Crawls below ${cap()} at difficulties you don't farm, and the open world: judged by levels per hour.` : `Judged by levels per hour, for crawls below ${cap()} at difficulties you don't farm, and the open world.`],
  ["farming", "Farming", () => levelsToo() ? `Your farmed difficulties (${farmWords()}; Settings → How you play), instances you left before they completed, and everything at ${cap()}: judged by T5-eq per hour, and below ${cap()} by levels per hour too.` : `Judged by T5-eq per hour, for your farmed difficulties (${farmWords()}; Settings → How you play), instances you left before they completed, and everything at ${cap()}.`],
  ["grouped", "Grouped", () => levelsToo() ? `Played in a group: judged by T5-eq per hour against your other grouped visits, and below ${cap()} by levels per hour too.` : "Played in a group: judged by T5-eq per hour, against your other grouped visits."],
  ["raid", "Raids", () => "Raid instances (- Solo, - Group): judged by their boss."],
  ["none", "Not judged", () => "In no pace or rate."],
];
let visitKind = store.get("visitKind", "all");
if (!KINDS.some(k => k[0] === visitKind)) visitKind = "all";
const visitKindOf = v => v.kind ?? "none";
const COLS = [
  { k: "start", t: "Start", l: true, f: v => dt(v.start) },
  { k: "wholeMinutes", t: "Time", tip: "From zoning in to zoning out. Hover a visit for where its minutes went.", f: v => `<span title="${esc(clockTip(v))}">${timeWords(v.wholeMinutes)}</span>` },
  { k: "trio", t: "Trio", l: true, f: v => `<span title="${esc(typeof trioHow[v.trioSource] === "function" ? trioHow[v.trioSource](v) : trioHow[v.trioSource] ?? "")}">${esc(v.trio || "?")}${v.trioSource === "partial" ? '<span class="dim">*</span>' : ""}</span>`
      + (v.race ? ` <span class="dim">${esc(v.race)}</span>` : "") },
  { k: "baseZone", t: "Zone", l: true, f: v => !v.openWorld ? esc(zoneShort(v.baseZone, v.difficulty))
    : !v.unknownZone ? `${esc(zoneShort(v.baseZone))} <span class="dim">(open world)</span>`
    : `<span class="dim" title="Before your log's first zone line: /log on came mid-hunt, so the log can't say where. It counts toward your relevel and is compared with nothing.">Unknown zone</span>` },
  { k: "levelStart", t: "Levels", f: v => v.levelStart != null ? `${v.levelStart}→${v.levelEnd ?? ""}` : "" },
  { k: "levelsGained", t: "Gained", get tip() { return `Levels this visit gave: kill XP and the crawl's reward XP. At ${cap()}, the share of ${cap()}'s bar filled: no level now, kept for ${cap() + 1}. ≈: the completion XP is estimated until your next ding.`; }, f: v => gainCell(v) },
  { k: "levelsPerHour", t: "Lv/h", get tip() { return `Levels an active hour (time inside, idle taken out). The rate: ${rateRule()}`; }, f: v => levelsPerHourCell(v) },
  { k: "pace", t: "Verdict", l: true, get tip() { return levelsToo() ? `Judged by what you played. Below ${cap()}, every visit by levels per hour, as kill speed against your usual at the same place and difficulty (on pace is within one run's normal swing), and another place at the same difficulty that levels faster, by your crawls before that one. At ${farmWords()} (your farmed difficulties), in grouped play and in instances you did not finish, by T5-eq per active hour too, against your usual of the same kind there. At ${cap()}, by T5-eq per hour alone. Raids: the boss. The open world: against your own open-world visits to that zone.` : `Judged by what you played. ${farmWords()} (your farmed difficulties), grouped play, instances you did not finish and play at ${cap()}: T5-eq per active hour against your usual of the same kind there. The rest is leveling: kill speed against your usual (on pace is within one run's normal swing), and another place at the same difficulty that levels faster, by your crawls before that one. Raids: the boss. The open world: against your own open-world visits to that zone.`; },
    f: v => `<span class="${farmWaiting ? "stale" : ""}">${paceChips(v)}</span>` },
  { k: "t5", t: "T5", f: v => fmt(v.t5) },
  { k: "t5PerHour", t: "T5/h", get tip() { return `T5-eq an active hour. The rate: ${rateRule()}`; }, f: v => rateCell(v.t5PerHour, 0, "gold") },
  { k: "highTierT5", t: "Above T5", f: v => v.highTierT5 > 0 ? fmt(v.highTierT5) : "" },
  { k: "chestT5", t: "Chest", f: v => v.chestT5 > 0 ? fmt(v.chestT5) : "" },
  { k: "kills", t: "Kills", f: v => v.kills },
  { k: "killsPerMinute", t: "K/min", get tip() { return `Kills a minute of active time. The rate: ${rateRule()}`; }, f: v => rateCell(v.killsPerMinute) },
  { k: "killSpeed", t: "Kill speed", get tip() { return `Kills a minute against your usual at the same place and level, solo or group the same, from ${usualRuns()} or more runs.`; },
    // A small bar against a tick for your usual (the tick sits at two thirds, so up to 1.5× fits).
    f: v => v.killSpeed != null ? `<span class="ksbar"><i style="width: ${Math.min(100, v.killSpeed / 1.5 * 100).toFixed(0)}%; background: ${v.pace === "slow" ? "var(--warn)" : "var(--good)"}"></i><b></b></span>`
      + `<span class="${v.pace === "slow" ? "warn" : "good"}">${fmt(v.killSpeed * 100, 0)}%</span>` : "" },
  { k: "dps", t: "DPS", get tip() { return `Damage a second of active time, idle taken out. The fight meter counts only seconds in a fight, so its DPS is higher. The rate: ${rateRule()}`; }, f: v => rateCell(v.dps, 0) },
  { k: "medianKillSeconds", t: "Kill s", f: v => fmt(v.medianKillSeconds, 0) },
  { k: "activeMinutes", t: "Active", f: v => fmt(v.activeMinutes) },
  { k: "idleMinutes", t: "Idle", f: v => v.idleMinutes >= 0.5 ? fmt(v.idleMinutes) : "" },
  { k: "resetMinutes", t: "Reset", f: v => fmt(v.resetMinutes) },
  { k: "deaths", t: "Deaths", f: v => v.deaths ? `<span class="warn">${v.deaths}</span>` : "" },
  { k: "completed", t: "Done", tip: "The instance said it was completed. A raid never says so: it's done when its boss dies.",
    f: v => v.kind === "raid" ? (v.boss ? `<span class="good" title="Its boss died: ${esc(v.boss)}">✓</span>` : "") : v.completed ? '<span class="good">✓</span>' : "" },
];
// A leveling crawl like for like (docs/pace.md): kill speed against your usual there, a low XP per kill for that level, and
// another place clearly faster at that level. The run's own numbers stay as they happened.
// A visit with no rate is "too short", at any level (a raid never gets here: its verdict is its boss).
function noRateChip(v, pre = "") {
  return `<span class="dim" title="${esc(noRateWhy())}">${pre}too short</span>`;
}
/** A farming or grouped visit's T5-eq/h word. */
function farmWord(v, pre = v.kind === "grouped" ? "Grouped · " : "", named = false) {
  const pct = fmt(Math.abs(v.farmPct ?? 0) * 100, 0);
  const tip = `T5-eq per active hour against your usual at ${zoneShort(v.baseZone, v.difficulty)}: ${v.farmBasis ?? "visits like this one"}`;
  if (v.farmVerdict === "more") return `<span class="good" title="${esc(tip)}">${pre}${pct}% more T5-eq/h</span>`;
  if (v.farmVerdict === "less") return `<span class="warn" title="${esc(tip)}">${pre}${pct}% less T5-eq/h</span>`;
  if (v.farmVerdict === "usual") return `<span class="good" title="${esc(tip)}">${pre}Usual T5-eq/h</span>`;
  return v.t5PerHour == null ? noRateChip(v, pre)
    : `<span class="dim" title="Under ${usualRuns()} visits like this one here, or too little of it yet">${pre}${named ? "no usual T5-eq/h yet" : "no usual yet"}</span>`;
}
/** A visit's leveling words (kill speed, XP per kill, the better place) from the verdict `p` (a leveling visit's own, or the one a farmed visit carries). */
function levelWords(v, p, named = false) {
  const out = [];
  if (p.pace === "pace") out.push('<span class="good">On pace</span>');
  else if (p.pace === "slow") out.push(`<span class="warn">${fmt((1 - p.killSpeed) * 100, 0)}% slow</span>`);
  else if (p.pace === "fast") out.push(`<span class="good">${fmt((p.killSpeed - 1) * 100, 0)}% fast</span>`);
  else if (p.pace === "none") out.push(v.levelsPerHour == null ? noRateChip(v)
    : `<span class="dim" title="Under ${usualRuns()} runs here near that level, solo or group the same">${named ? "no usual levels/h yet" : "no usual yet"}</span>`);
  if (p.xp === "low") out.push('<span class="warn" title="Less XP per kill than this place gives at that level">low XP per kill</span>');
  if (p.place) out.push(`<span class="gold" title="${esc(p.better ?? "")} levels faster than this place at the same difficulty, at that level, by your crawls before this one">${p.place === "fading" ? "Fading · " : ""}${esc(p.better ?? "Another place")} levels faster</span>`);
  return out;
}
function paceChips(v) {
  // A raid is judged by its boss; farming and grouped play by motes/h (below the cap in the beta, by levels/h too); leveling by levels/h.
  if (v.kind === "raid") return v.boss ? `<span class="good">${esc(v.boss)} killed</span>` : '<span class="dim">No boss kill</span>';
  if (v.farmVerdict) {
    const lv = levelsToo() ? v.leveled : null;
    if (!lv) return farmWord(v);
    const farmNone = !["more", "less", "usual"].includes(v.farmVerdict), levelNone = lv.pace === "none" && !lv.place;
    // Nothing to say for either: one word, not two.
    if (farmNone && levelNone) return farmWord(v, "");
    return [...levelWords(v, { pace: lv.pace, killSpeed: lv.killSpeed, xp: lv.xp, place: lv.place, better: lv.better }, true), farmWord(v, undefined, true)].join(" · ");
  }
  return levelWords(v, { pace: v.pace, killSpeed: v.killSpeed, xp: v.xpVerdict, place: v.placeVerdict, better: v.betterPlace }).join(" · ");
}
/**
 * Header rows for rows in time order: one where each relevel's crawls start ("Relevel 6 · SHD/ROG/BER · +20% XP" and how
 * it went), and one over play outside a relevel. A map from the first row of each stretch to its header. The numbers are the whole
 * relevel's; <paramref name="counts"/> (stretch → visits the boxes let through, and how many of them the search shows) says when it hides some.
 */
function relevelGroups(rows, counts) {
  const js = (data.reinc?.journeys ?? []).slice().sort((a, b) => new Date(a.start) - new Date(b.start));
  // The engine says which stretch each visit is in (a relevel, at the cap, leveling outside one) and works out its numbers.
  const stretches = data.reinc?.stretches ?? [];
  const heads = new Map();
  let last = null;
  for (const v of rows) {
    if (v.stretch === last) continue;
    last = v.stretch;
    const st = stretches[v.stretch];
    if (!st) continue;
    const span = COLS.length;
    if (st.relevel == null) { heads.set(v, `<tr class="grp"><td colspan="${span}"><b>${st.kind === "cap" ? `At ${cap()}` : "Leveling outside a relevel"}</b></td></tr>`); continue; }
    const j = js[st.relevel];
    const parts = [`<b>${esc(st.title ?? j.trio)}</b>${st.rank > 0 ? ` · ${xpWords(xpOf(st.rank))}` : ""}${st.done ? "" : " · now"}`];
    // What the relevel was: read from where it was played. Its motes an hour, against your other relevels of the same kind.
    if (data.settings?.routes) {
      // How it went (docs/specs/relevels-how-it-went.md): the engine's stretches, as given; no word for the whole relevel.
      if (j.activeHours > 0) parts[0] += `${j.stretchWords ? ` · ${esc(j.stretchWords)}` : ""} · ${fmt(j.t5PerHour, 0)} T5-eq/h`;
    } else if (j.mostly && j.activeHours > 0) {
      // Off routes: the word Home's comparison stands on (release-1-0 removes it). The engine gives the T5-eq/h and the typical of its kind.
      parts[0] += ` · ${j.mostly === "mixed" ? "mixed" : `mostly ${esc(j.mostly)}`} · ${fmt(j.t5PerHour, 0)} T5-eq/h`
        + (j.typicalOfKind != null ? ` (your ${j.mostly === "mixed" ? "mixed" : esc(j.mostly)} relevels: ${fmt(j.typicalOfKind, 0)} T5-eq/h typical)` : "");
    }
    if (st.oldLevelsPerHour != null)
      parts.push(`levels/h ${st.fell ? "fell" : "rose"} from ${fmt(st.oldLevelsPerHour)} to ${fmt(st.newLevelsPerHour)}`
        + (st.perLevelPercent != null ? `, about ${st.perLevelPercent}% a level (every place falls 4–7%)` : ""));
    const kp = st.killPace;
    parts.push(kp.speed == null ? "no usual yet to judge kill speed" : `kill speed ${fmt(kp.speed * 100, 0)}% of your usual over ${plural(kp.runs, "run")}: <span class="${kp.tone}">${kp.word.toLowerCase()}</span>`);
    const c = counts?.get(v.stretch);
    const cue = c && c.shown < c.all ? ` <span class="dim">· numbers for the whole relevel; your search shows ${c.shown} of its ${plural(c.all, "visit")}</span>` : "";
    heads.set(v, `<tr class="grp"><td colspan="${span}"><div class="grpline">${parts.join(" · ")}${cue}</div></td></tr>`);
  }
  return { heads };
}
["q", "hideShort"].forEach(id => $("#" + id).addEventListener("input", renderCrawls));
$("#visitKindSeg").addEventListener("click", e => {
  const b = e.target.closest("button");
  if (!b) return;
  visitKind = b.dataset.v; store.set("visitKind", visitKind);
  renderCrawls();
});
$("#crawlTable thead").addEventListener("click", e => {
  const th = e.target.closest("th[data-k]");
  if (!th) return;
  if (sortKey === th.dataset.k) sortDir = -sortDir; else { sortKey = th.dataset.k; sortDir = -1; }
  renderCrawls();
});

/** The engine's tiles over the visits shown (null until it answers); the number of the question last posted and of the answer last applied. */
let crawlTiles = null, crawlTilesN = 0, crawlAppliedN = 0, shownCrawlIds = [];
function renderCrawlTiles() {
  const t = crawlTiles, el = $("#crawlTiles");
  el.classList.toggle("stale", !t || crawlTilesN > crawlAppliedN);   // the answer for the filter shown is still on its way
  if (!t) {
    el.innerHTML = ["visits shown", "active time", "levels gained", "T5-eq per active hour", "T5-eq looted in these", "of it above T5"]
      .map(k => `<div class="stat"><div class="v num"><span class="dim">—</span></div><div class="k">${k}</div></div>`).join("");
    return;
  }
  el.innerHTML = [
    [t.visits, "visits shown"],
    [timeWords(t.activeHours * 60), "active time"],
    [fmt(t.levels, 1), "levels gained"],
    [t.t5PerHour == null ? `<span class="dim">—</span>` : `<span class="gold">${fmt(t.t5PerHour, 0)}</span>`, t.t5PerHour == null ? `T5-eq per active hour. The rate: ${rateRule()}` : "T5-eq per active hour"],
    [fmt(t.t5, 0), "T5-eq looted in these"],
    [fmt(t.highTierT5, 0), "of it above T5"],
  ].map(([v, k]) => `<div class="stat"><div class="v num">${v}</div><div class="k">${k}</div></div>`).join("");
}

/** Posts the visits shown for their tiles (only while Visits is open: each answer reads the whole history); the tiles fade until it arrives. */
function askCrawlTiles() {
  post("crawlTiles", { ids: shownCrawlIds, n: ++crawlTilesN });
  renderCrawlTiles();
}

function renderCrawls() {
  if (!data) return;
  const q = $("#q").value.trim().toLowerCase();
  const short = v => !$("#hideShort").checked || !v.tooShort;   // the engine says which visits are too short to judge (no rate, not a raid)
  const kindOk = v => visitKind === "all" || visitKindOf(v) === visitKind;   // the engine's kind: the rule Verdict uses
  const boxes = v => short(v) && kindOk(v);
  const matches = v => !q || `${v.baseZone} d${v.difficulty} ${v.trio} ${v.race}${v.openWorld ? " open world" : ""}${v.unknownZone ? " unknown zone" : ""}`.toLowerCase().includes(q);
  const rows = (data.history ?? []).filter(v => boxes(v) && matches(v));
  // One button a kind, its count the visits of that kind the search and the box let through; a kind with none is left out unless chosen.
  const byKind = {}, counted = (data.history ?? []).filter(v => short(v) && matches(v));
  for (const v of counted) byKind[visitKindOf(v)] = (byKind[visitKindOf(v)] ?? 0) + 1;
  const seg = $("#visitKindSeg");
  seg.classList.toggle("stale", farmWaiting);
  seg.innerHTML = KINDS.filter(([k]) => k === "all" || k === visitKind || byKind[k]).map(([k, name, tip]) =>
    `<button data-v="${k}" class="${k === visitKind ? "on" : ""}" aria-pressed="${k === visitKind}" title="${esc(tip())}">${name} <span class="dim">${k === "all" ? counted.length : byKind[k] ?? 0}</span></button>`).join("");
  // A relevel header's numbers are the whole relevel's: with a search typed, how many of its visits the search shows.
  const counts = new Map();
  if (q) for (const v of data.history ?? []) if (boxes(v)) { const c = counts.get(v.stretch) ?? { all: 0, shown: 0 }; c.all++; if (matches(v)) c.shown++; counts.set(v.stretch, c); }
  // Visits the box hides, so an empty list can say why (the engine's tooShort).
  const hiddenShort = $("#hideShort").checked ? (data.history ?? []).filter(v => v.tooShort && kindOk(v) && matches(v)).length : 0;
  // The tiles are the engine's sums over the visits shown: the page posts which ones, and draws the answer when it comes (CrawlTiles.Of).
  shownCrawlIds = rows.map(v => v.id);
  if (page === "crawls") askCrawlTiles();
  else if (crawlTiles == null) renderCrawlTiles();
  rows.sort((a, b) => { const x = a[sortKey], y = b[sortKey]; return (x == null) - (y == null) || (x < y ? -1 : x > y ? 1 : 0) * sortDir; });
  $("#crawlTable thead").innerHTML = `<tr>${COLS.map(c => `<th data-k="${c.k}"${c.tip ? ` title="${esc(c.tip)}"` : ""} class="sortable ${c.l ? "l " : ""}${c.k === sortKey ? "sorted" + (sortDir > 0 ? " asc" : "") : ""}">${c.t}</th>`).join("")}</tr>`;
  // In time order, each relevel's crawls sit under a line saying how it went, like for like (docs/pace.md).
  const shown = rows.slice(0, 2000), groups = sortKey === "start" ? relevelGroups(shown, counts) : null;
  $("#crawlTable tbody").innerHTML = shown.length
    ? shown.map(v => `${groups?.heads.get(v) ?? ""}<tr>${COLS.map(c => `<td class="${c.l ? "l" : ""}">${c.f(v)}</td>`).join("")}</tr>`).join("")
    : `<tr><td class="empty" colspan="${COLS.length}">${hiddenShort ? `${plural(hiddenShort, "visit")} too short to judge ${hiddenShort === 1 ? "is" : "are"} hidden: ${esc(rateRule())}` : "No visits match."}</td></tr>`;
  $("#crawlCount").textContent = `${rows.length} of ${(data.history ?? []).length}`;
}


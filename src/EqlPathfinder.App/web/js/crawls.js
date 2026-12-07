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
  return [head, `Active ${fmt(v.activeMinutes)}${v.fightMinutes != null ? `, of it fighting ${v.fightOldCount ? "≈" : ""}${fmt(v.fightMinutes)}` : ""}`, `Idle ${fmt(v.idleMinutes)}`,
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

/** How a zone was played, from what each visit already says (a raid, the open world, the instance's "completed"); how it was judged is the Verdict cell's lead word. */
const WAYS = [
  ["all", "All", () => `Every visit your search and "Hide visits too short to judge" let through.`],
  ["crawl", "Crawls", () => "Instances that said completed."],
  ["instance", "Instances", () => "A respawning instance, or a crawl left before it completed: the log doesn't say which."],
  ["open", "Open world", () => "Time outside the instances, by the zone you were in."],
  ["raid", "Raids", () => "Raid instances (- Solo, - Group): judged by their boss."],
];
let visitWay = store.get("visitWay", "all");
if (!WAYS.some(k => k[0] === visitWay)) visitWay = "all";
const wayCell = v => v.way === "raid" ? (v.boss ? `<span title="Its boss died: ${esc(v.boss)}">Raid ✓</span>` : "Raid")
  : v.way === "open" ? "Open world" : v.way === "crawl" ? "Crawl ✓" : "Instance";
const LEAD = { leveling: "Leveling", farming: "Farming", grouped: "Grouped" };
/** What each lead word means: the rule that put the row there. */
const leadTip = {
  leveling: () => levelsToo() ? `Crawls below ${cap()} at difficulties you don't farm, and the open world: judged by levels per hour.` : `Judged by levels per hour, for crawls below ${cap()} at difficulties you don't farm, and the open world.`,
  farming: () => levelsToo() ? `Your farmed difficulties (${farmWords()}; Settings → How you play), instances you left before they completed, and everything at ${cap()}: judged by Major-eq per hour, and below ${cap()} by levels per hour too.` : `Judged by Major-eq per hour, for your farmed difficulties (${farmWords()}; Settings → How you play), instances you left before they completed, and everything at ${cap()}.`,
  grouped: () => levelsToo() ? `Played in a group: judged by Major-eq per hour against your other grouped visits, and below ${cap()} by levels per hour too.` : "Played in a group: judged by Major-eq per hour, against your other grouped visits.",
};
/** The Verdict cell: how the row was judged, then the verdict. A row in no pace or rate says so, dimly. */
function verdictCell(v) {
  if (v.kind === "raid") return paceChips(v);
  if (!LEAD[v.kind]) return `<span class="dim" title="In no pace or rate.">not judged</span>`;
  const chips = paceChips(v);
  return `<span title="${esc(leadTip[v.kind]())}">${LEAD[v.kind]}</span>${chips ? ` · ${chips}` : ""}`;
}
/** The three groups of columns the Columns row switches: the words on its buttons, and what each lists. */
const COLGROUPS = [
  ["Levels", "Levels, Gained, Lv/h"],
  ["Major-eq", "Major-eq, Major-eq/h, Above Major, Chest, Reset"],
  ["Fighting", "Fight DPS, Active DPS, Taken/s, Between s, Fighting, Idle"],
];
/** Below the cap while the newest visit ended below its own day's cap (or there is none): Levels and Fighting start on; at the cap, Major-eq and Fighting. */
function belowCap() {
  return data?.reinc?.historyBelowCap ?? true;
}
const colSide = () => belowCap() ? "below" : "cap";
/** The groups shown: what the player last chose on this side of the cap, else the side's default. */
function colsOn() {
  const saved = store.get("visitCols:" + colSide(), null);
  if (saved != null) return new Set(saved.split(",").filter(Boolean));
  return new Set([belowCap() ? "Levels" : "Major-eq", "Fighting"]);
}
const oldWhy = "The logs for this visit are gone, so its fighting time was counted the older way, joining hits up to 10 s apart even across fights. It reads higher than the fight meter would: Fight DPS and Taken/s lower, Between s shorter.";
const oldTip = (v, text) => (v.fightOldCount ? oldWhy + "\n" : "") + text;
const oldMark = v => v.fightOldCount ? approx : "";
const ABILITY_WORDS = { melee: "Melee", "pet melee": "Pet" };
const abilityWords = k => ABILITY_WORDS[k] ?? k;
/** What did the damage: the top four's shares, and the rest as "other", as the engine worked them out. */
function abilitiesLine(v) {
  const top = v.abilityPercents ?? [];
  if (!top.length) return "";
  const parts = top.map(a => `${esc(abilityWords(a.key))} ${a.value}%`);
  if (v.otherAbilityPercent > 0) parts.push(`other ${v.otherAbilityPercent}%`);
  return parts.join(" · ");
}
function fightDpsTip(v) {
  const lines = [`${fmt(v.fightDps, 0)} a second over ${fmt(v.fightMinutes)} min of Fighting`];
  const where = zoneShort(v.baseZone, v.difficulty);
  if (!v.fightOldCount) {
    if (v.fightUsual != null) lines.push(`Your usual here ${fmt(v.fightUsual, 0)} (${v.fightUsualPercent}%), from your ${v.fightUsualRuns} earlier visits to ${where} at ${v.fightUsualLevels}`);
    else if (!v.openWorld) lines.push(`No usual here yet: it starts at ${usualRuns()} earlier visits to ${where} within 2 levels`);
  }
  const ab = abilitiesLine(v);
  if (ab) lines.push(ab);
  return oldTip(v, lines.join("\n"));
}
function fightDpsCell(v) {
  if (v.fightMinutes == null) return "";
  if (v.fightDps == null) return rateCell(null);
  // The same bar and tick as Kill speed, on your usual: grey, since no verdict judges Fight DPS. None without a usual, or for an older count.
  const bar = !v.fightOldCount && v.fightUsual > 0
    ? `<span class="ksbar"><i style="width: ${Math.min(100, v.fightDps / v.fightUsual / 1.5 * 100).toFixed(0)}%; background: var(--gray)"></i><b></b></span>` : "";
  return `<span title="${esc(fightDpsTip(v))}">${bar}${oldMark(v)}${fmt(v.fightDps, 0)}</span>`;
}
/** A cell of the fighting group that divides by Fighting: blank with none, "—" with no rate, "≈" on the older count. */
function fightingCell(v, value, tip) {
  if (v.fightMinutes == null) return "";
  if (value == null) return rateCell(null);
  const text = `${oldMark(v)}${fmt(value, 0)}`;
  return v.fightOldCount ? `<span title="${esc(oldTip(v, tip))}">${text}</span>` : text;
}
/** Every column: `g` the group that shows or hides it ("Levels", "Major-eq", "Fighting"), none for the always-shown twelve. */
const COLS = [
  { k: "start", t: "Start", l: true, tip: "When you zoned in.", f: v => dt(v.start) },
  { k: "wholeMinutes", t: "Time", tip: "From zoning in to zoning out. Hover a visit for where its minutes went.", f: v => `<span title="${esc(clockTip(v))}">${timeWords(v.wholeMinutes)}</span>` },
  { k: "trio", t: "Trio", l: true, tip: "The classes you were on, and your race. Hover a trio for how Pathfinder knows it.", f: v => `<span title="${esc(typeof trioHow[v.trioSource] === "function" ? trioHow[v.trioSource](v) : trioHow[v.trioSource] ?? "")}">${esc(v.trio || "?")}${v.trioSource === "partial" ? '<span class="dim">*</span>' : ""}</span>`
      + (v.race ? ` <span class="dim">${esc(v.race)}</span>` : "") },
  { k: "baseZone", t: "Zone", l: true, tip: "Where, with an instance's difficulty (D0 to D4). The open world has none.", f: v => !v.openWorld ? esc(zoneShort(v.baseZone, v.difficulty))
    : !v.unknownZone ? esc(zoneShort(v.baseZone))
    : `<span class="dim" title="Before your log's first zone line: /log on came mid-hunt, so the log can't say where. It counts toward your relevel and is compared with nothing.">Unknown zone</span>` },
  { k: "way", t: "Way", l: true, tip: "Instance: a respawning instance, or a crawl left before it completed. The log doesn't say which. Crawl ✓: the instance said it was completed. Raid ✓: its boss died.", f: wayCell },
  { g: "Levels", k: "levelStart", t: "Levels", tip: "Your level zoning in → zoning out.", f: v => v.levelStart != null ? `${v.levelStart}→${v.levelEnd ?? ""}` : "" },
  { g: "Levels", k: "levelsGained", t: "Gained", get tip() { return `Levels this visit gave: kill XP and the crawl's reward XP. At ${cap()}, the share of ${cap()}'s bar filled: no level now, kept for ${cap() + 1}. ≈: the completion XP is estimated until your next ding.`; }, f: v => gainCell(v) },
  { g: "Levels", k: "levelsPerHour", t: "Lv/h", get tip() { return `Levels an active hour (time inside, idle taken out). The rate: ${rateRule()}`; }, f: v => levelsPerHourCell(v) },
  { k: "pace", t: "Verdict", l: true, get tip() { return levelsToo() ? `Judged by what you played. Below ${cap()}, every visit by levels per hour, as kill speed against your usual at the same place and difficulty (on pace is within one run's normal swing), and another place at the same difficulty that levels faster, by your crawls before that one. At ${farmWords()} (your farmed difficulties), in grouped play and in instances you did not finish, by Major-eq per active hour too, against your usual of the same kind there. At ${cap()}, by Major-eq per hour alone. Raids: the boss. The open world: against your own open-world visits to that zone.` : `Judged by what you played. ${farmWords()} (your farmed difficulties), grouped play, instances you did not finish and play at ${cap()}: Major-eq per active hour against your usual of the same kind there. The rest is leveling: kill speed against your usual (on pace is within one run's normal swing), and another place at the same difficulty that levels faster, by your crawls before that one. Raids: the boss. The open world: against your own open-world visits to that zone.`; },
    f: v => `<span class="${farmWaiting ? "stale" : ""}">${verdictCell(v)}</span>` },
  { g: "Major-eq", k: "t5", t: "Major-eq", tip: "Motes and fragments looted here, counted in Major motes (a Major is 1, a Greater 2, an Infinite 32), the Reward Chest's included.", f: v => fmt(v.t5) },
  { g: "Major-eq", k: "t5PerHour", t: "Major-eq/h", get tip() { return `Major-eq an active hour. The rate: ${rateRule()}`; }, f: v => rateCell(v.t5PerHour, 0, "gold") },
  { g: "Major-eq", k: "highTierT5", t: "Above Major", tip: "The part of Major-eq from Greater motes and up.", f: v => v.highTierT5 > 0 ? fmt(v.highTierT5) : "" },
  { g: "Major-eq", k: "chestT5", t: "Chest", tip: "The part of Major-eq from the Reward Chest.", f: v => v.chestT5 > 0 ? fmt(v.chestT5) : "" },
  { k: "kills", t: "Kills", tip: "Kills while you were inside.", f: v => v.kills },
  { k: "killsPerMinute", t: "K/min", get tip() { return `Kills a minute of active time. The rate: ${rateRule()}`; }, f: v => rateCell(v.killsPerMinute) },
  { k: "killSpeed", t: "Kill speed", get tip() { return `Kills a minute against your usual at the same place and level, solo or group the same, from ${usualRuns()} or more runs.`; },
    // A small bar against a tick for your usual (the tick sits at two thirds, so up to 1.5× fits).
    f: v => v.killSpeed != null ? `<span class="ksbar"><i style="width: ${Math.min(100, v.killSpeed / 1.5 * 100).toFixed(0)}%; background: ${v.pace === "slow" ? "var(--warn)" : "var(--good)"}"></i><b></b></span>`
      + `<span class="${v.pace === "slow" ? "warn" : "good"}">${fmt(v.killSpeed * 100, 0)}%</span>` : "" },
  { g: "Fighting", k: "fightDps", t: "Fight DPS", get tip() { return `Damage a second of Fighting, yours and your pet's: the fight meter's DPS on its Fighting time clock. The bar's tick is your usual here. Hover a visit for what did the damage. The rate: ${rateRule()}`; }, f: fightDpsCell },
  { g: "Fighting", k: "dps", t: "Active DPS", get tip() { return `Damage a second of Active: the pulls and waits between fights count too, so it reads lower than Fight DPS. The rate: ${rateRule()}`; }, f: v => v.dps == null && v.fightMinutes == null ? "" : rateCell(v.dps, 0) },
  { g: "Fighting", k: "takenPerSecond", t: "Taken/s", tip: "Damage that hit you, a second of Fighting: how hard the place hit back. Your pet's isn't counted. Blank when Fighting is.", f: v => fightingCell(v, v.takenPerSecond, "Damage that hit you, a second of Fighting.") },
  { k: "medianKillSeconds", t: "Kill s", tip: "Seconds a kill took, the middle of your kills here. Between s is the rest of the time a kill.", f: v => fmt(v.medianKillSeconds, 0) },
  { g: "Fighting", k: "betweenSeconds", t: "Between s", tip: "Seconds between kills: Active time outside fights, a kill (pulls, buffs, meds, the walk). Beside Kill s it says whether a slow run was slow hitting or slow pulling. Blank when Fighting is.", f: v => fightingCell(v, v.betweenSeconds, "Active time outside fights, a kill.") },
  { k: "activeMinutes", t: "Active", tip: "Time inside, idle taken out: the minutes you were playing, with pulls, buffs and short waits. A gap with no kill past 3 minutes is idle. Every rate here divides by it, except Fight DPS, Taken/s and Between s.", f: v => fmt(v.activeMinutes) },
  { g: "Fighting", k: "fightMinutes", t: "Fighting", tip: "Time you or your pet were in a fight, counted as the fight meter counts: from a fight's first swing to its end, fights at once counted once, the walk to the next pull left out. Blank when you dealt no damage (healing in a group, say). The meter can read a little different: it counts your group's hits too, and ends a fight after your \"A fight ends\" setting, where History always uses 8 s.",
    f: v => v.fightMinutes == null ? "" : `<span title="${esc(oldTip(v, `${fmt(v.fightMinutes)} of ${fmt(v.activeMinutes)} active min fighting (${v.fightingPercent}%)`))}">${oldMark(v)}${fmt(v.fightMinutes)}</span>` },
  { g: "Fighting", k: "idleMinutes", t: "Idle", tip: "Gaps past 3 minutes with no kill (away, a long med). Left out of Active and every rate.", f: v => v.idleMinutes >= 0.5 ? fmt(v.idleMinutes) : "" },
  { g: "Major-eq", k: "resetMinutes", t: "Reset", tip: "Minutes from leaving the instance before to entering this one.", f: v => fmt(v.resetMinutes) },
  { k: "deaths", t: "Deaths", tip: "Times you died here.", f: v => v.deaths ? `<span class="warn">${v.deaths}</span>` : "" },
];
/** The columns the Columns row lets through. */
const shownCols = () => { const on = colsOn(); return COLS.filter(c => !c.g || on.has(c.g)); };
// A leveling crawl like for like (docs/pace.md): kill speed against your usual there, a low XP per kill for that level, and
// another place clearly faster at that level. The run's own numbers stay as they happened.
// A visit with no rate is "too short", at any level (a raid never gets here: its verdict is its boss).
function noRateChip(v, pre = "") {
  return `<span class="dim" title="${esc(noRateWhy())}">${pre}too short</span>`;
}
/** A farming or grouped visit's Major-eq/h word. */
function farmWord(v, pre = "", named = false) {
  const pct = fmt(Math.abs(v.farmPct ?? 0) * 100, 0);
  const tip = `Major-eq per active hour against your usual at ${zoneShort(v.baseZone, v.difficulty)}: ${v.farmBasis ?? "visits like this one"}`;
  if (v.farmVerdict === "more") return `<span class="good" title="${esc(tip)}">${pre}${pct}% more Major-eq/h</span>`;
  if (v.farmVerdict === "less") return `<span class="warn" title="${esc(tip)}">${pre}${pct}% less Major-eq/h</span>`;
  if (v.farmVerdict === "usual") return `<span class="good" title="${esc(tip)}">${pre}Usual Major-eq/h</span>`;
  return v.t5PerHour == null ? noRateChip(v, pre)
    : `<span class="dim" title="Under ${usualRuns()} visits like this one here, or too little of it yet">${pre}${named ? "no usual Major-eq/h yet" : "no usual yet"}</span>`;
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
    const span = shownCols().length;
    if (st.relevel == null) { heads.set(v, `<tr class="grp"><td colspan="${span}"><b>${st.kind === "cap" ? `At ${cap()}` : "Leveling outside a relevel"}</b></td></tr>`); continue; }
    const j = js[st.relevel];
    const parts = [`<b>${esc(classHeader(j) ?? st.title ?? j.trio)}</b>${st.rank > 0 ? ` · ${xpWords(xpOf(st.rank))}` : ""}${st.done ? "" : " · now"}`];
    // What the relevel was: read from where it was played. Its motes an hour, against your other relevels of the same kind.
    if (data.settings?.routes) {
      // How it went (docs/specs/relevels-how-it-went.md): the engine's stretches, as given; no word for the whole relevel.
      if (j.activeHours > 0) parts[0] += `${j.stretchWords ? ` · ${esc(j.stretchWords)}` : ""} · ${fmt(j.t5PerHour, 0)} Major-eq/h`;
    } else if (j.mostly && j.activeHours > 0) {
      // Off routes: the word Home's comparison stands on (release-1-0 removes it). The engine gives the Major-eq/h and the typical of its kind.
      parts[0] += ` · ${j.mostly === "mixed" ? "mixed" : `mostly ${esc(j.mostly)}`} · ${fmt(j.t5PerHour, 0)} Major-eq/h`
        + (j.typicalOfKind != null ? ` (your ${j.mostly === "mixed" ? "mixed" : esc(j.mostly)} relevels: ${fmt(j.typicalOfKind, 0)} Major-eq/h typical)` : "");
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
  return { heads, tails: reincarnationLines(rows, stretches, js) };
}

/** The beta's header for a relevel (docs/specs/relevel-history.md): the trio, who climbed how far in it, the race; null off the beta or when no row holds it. */
function classHeader(j) {
  const at = new Date(j.start).getTime(), end = j.end ? new Date(j.end).getTime() + 5 * 60000 : Infinity;
  for (const r of data.reinc?.classHistory?.rows ?? [])
    for (const t of r.lines)
      if (t.trioKey === j.trioKey && new Date(t.start).getTime() - 60000 <= at && at <= new Date(t.end).getTime() + 5 * 60000 && at <= end) return t.header;
  return null;
}

/** A reincarnation is a line of its own (Start's order only): above its first visit going back in time's order, below its last when the newest is on top. Map: row → the line. */
function reincarnationLines(rows, stretches, js) {
  const events = (data.reinc?.classHistory?.newest ?? []).filter(e => e.event), out = new Map();
  for (const e of events) {
    const at = new Date(e.event.at).getTime();
    const mine = rows.filter(v => { const k = stretches[v.stretch]?.relevel; return k != null && js[k]?.reincarnated && Math.abs(new Date(js[k].reincarnated).getTime() - at) < 5 * 60000; });
    if (!mine.length) continue;
    const line = `<tr class="grp"><td colspan="${shownCols().length}"><span class="dim">◆</span> <b>Reincarnated</b> ${esc(e.event.race)}, ${esc(e.event.classes)} to 1 · ${esc(dt(e.event.at).split(",")[0])}</td></tr>`;
    const row = sortDir < 0 ? mine[mine.length - 1] : mine[0];   // newest first: after the stretch's last (oldest) row; oldest first: before its first
    out.set(row, { line, after: sortDir < 0 });
  }
  return out;
}
["q", "hideShort"].forEach(id => $("#" + id).addEventListener("input", renderCrawls));
$("#visitKindSeg").addEventListener("click", e => {
  const b = e.target.closest("button");
  if (!b) return;
  visitWay = b.dataset.v; store.set("visitWay", visitWay);
  renderCrawls();
});
/** The Columns row: a toggle per group, remembered for this side of the cap. */
$("#colsSeg").addEventListener("click", e => {
  const b = e.target.closest("button");
  if (!b) return;
  const on = colsOn();
  on.has(b.dataset.g) ? on.delete(b.dataset.g) : on.add(b.dataset.g);
  store.set("visitCols:" + colSide(), [...on].join(","));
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
    el.innerHTML = ["visits shown", "active time", "levels gained", "Major-eq per active hour", "Major-eq looted in these", "of it above Major"]
      .map(k => `<div class="stat"><div class="v num"><span class="dim">—</span></div><div class="k">${k}</div></div>`).join("");
    return;
  }
  el.innerHTML = [
    [t.visits, "visits shown"],
    [timeWords(t.activeHours * 60), "active time"],
    [fmt(t.levels, 1), "levels gained"],
    [t.t5PerHour == null ? `<span class="dim">—</span>` : `<span class="gold">${fmt(t.t5PerHour, 0)}</span>`, t.t5PerHour == null ? `Major-eq per active hour. The rate: ${rateRule()}` : "Major-eq per active hour"],
    [fmt(t.t5, 0), "Major-eq looted in these"],
    [fmt(t.highTierT5, 0), "of it above Major"],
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
  const kindOk = v => visitWay === "all" || v.way === visitWay;   // the engine's way
  const boxes = v => short(v) && kindOk(v);
  const matches = v => !q || `${v.baseZone} d${v.difficulty} ${v.trio} ${v.race}${v.openWorld ? " open world" : ""}${v.unknownZone ? " unknown zone" : ""}`.toLowerCase().includes(q);
  const rows = (data.history ?? []).filter(v => boxes(v) && matches(v));
  // One button a kind, its count the visits of that kind the search and the box let through; a kind with none is left out unless chosen.
  const byKind = {}, counted = (data.history ?? []).filter(v => short(v) && matches(v));
  for (const v of counted) byKind[v.way] = (byKind[v.way] ?? 0) + 1;
  const seg = $("#visitKindSeg");
  seg.classList.toggle("stale", farmWaiting);
  seg.innerHTML = WAYS.filter(([k]) => k === "all" || k === visitWay || byKind[k]).map(([k, name, tip]) =>
    `<button data-v="${k}" class="${k === visitWay ? "on" : ""}" aria-pressed="${k === visitWay}" title="${esc(tip())}">${name} <span class="dim">${k === "all" ? counted.length : byKind[k] ?? 0}</span></button>`).join("");
  // A relevel header's numbers are the whole relevel's: with a search typed, how many of its visits the search shows.
  const counts = new Map();
  if (q) for (const v of data.history ?? []) if (boxes(v)) { const c = counts.get(v.stretch) ?? { all: 0, shown: 0 }; c.all++; if (matches(v)) c.shown++; counts.set(v.stretch, c); }
  // Visits the box hides, so an empty list can say why (the engine's tooShort).
  const hiddenShort = $("#hideShort").checked ? (data.history ?? []).filter(v => v.tooShort && kindOk(v) && matches(v)).length : 0;
  // The tiles are the engine's sums over the visits shown: the page posts which ones, and draws the answer when it comes (CrawlTiles.Of).
  shownCrawlIds = rows.map(v => v.id);
  if (page === "crawls") askCrawlTiles();
  else if (crawlTiles == null) renderCrawlTiles();
  const cols = shownCols(), on = colsOn();
  $("#colsSeg").innerHTML = COLGROUPS.map(([g, tip]) => `<button class="btn sm${on.has(g) ? " on" : ""}" data-g="${g}" aria-pressed="${on.has(g)}" title="${esc(tip)}">${g}</button>`).join("");
  if (!cols.some(c => c.k === sortKey)) { sortKey = "start"; sortDir = -1; }   // the column sorted by is hidden
  $("#crawlOldNote").hidden = !rows.some(v => v.fightOldCount);
  rows.sort((a, b) => { const x = a[sortKey], y = b[sortKey]; return (x == null) - (y == null) || (x < y ? -1 : x > y ? 1 : 0) * sortDir; });
  $("#crawlTable thead").innerHTML = `<tr>${cols.map(c => `<th data-k="${c.k}"${c.tip ? ` title="${esc(c.tip)}"` : ""} class="sortable ${c.l ? "l " : ""}${c.k === sortKey ? "sorted" + (sortDir > 0 ? " asc" : "") : ""}">${c.t}</th>`).join("")}</tr>`;
  // In time order, each relevel's crawls sit under a line saying how it went, like for like (docs/pace.md).
  const shown = rows.slice(0, 2000), groups = sortKey === "start" ? relevelGroups(shown, counts) : null;
  $("#crawlTable tbody").innerHTML = shown.length
    ? shown.map(v => { const ev = groups?.tails.get(v); return `${ev && !ev.after ? ev.line : ""}${groups?.heads.get(v) ?? ""}<tr>${cols.map(c => `<td class="${c.l ? "l" : ""}">${c.f(v)}</td>`).join("")}</tr>${ev?.after ? ev.line : ""}`; }).join("")
    : `<tr><td class="empty" colspan="${cols.length}">${hiddenShort ? `${plural(hiddenShort, "visit")} too short to judge ${hiddenShort === 1 ? "is" : "are"} hidden: ${esc(rateRule())}` : "No visits match."}</td></tr>`;
  $("#crawlCount").textContent = `${rows.length} of ${(data.history ?? []).length}`;
}


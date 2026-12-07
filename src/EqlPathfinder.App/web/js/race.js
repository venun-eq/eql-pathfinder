"use strict";
// ---------------------------------------------------------------- relevels, shared by Home and History → Relevels
// A relevel's route as stops on a bar, its splits, and the ghost race: your best, the middle half of your relevels and
// the typical one, which reads the same at 5 relevels or 40.

const PLACE_SHORT = { "Estate of Unrest": "Unrest", "Castle of Mistmoore": "Mistmoore", "Kedge Keep": "Kedge", "Plane of Hate": "Hate",
  "Plane of Fear": "Fear", "Plane of Sky": "Sky", "Ruins of Old Guk": "Old Guk", "Nagafen's Lair": "Nagafen", "Lair of the Splitpaw": "Splitpaw",
  "Nektropos Castle": "Nektropos", "Ruins of Old Paineel": "Old Paineel" };
// One colour per place everywhere (Home, Relevels, Ask's route), so the same place reads the same down a column.
const PLACE_HUE = { "Befallen": "#6ea6f2", "Estate of Unrest": "#8fd18f", "Castle of Mistmoore": "#c3a0f0", "Kedge Keep": "#5fc4b8",
  "Plane of Hate": "#ec9a86", "Ruins of Old Guk": "#d9b46a", "Nagafen's Lair": "#f2a65a", "Lair of the Splitpaw": "#b2d17a", "Plane of Fear": "#e88ac0" };
const EXTRA_HUES = ["#7fb3d5", "#d4a5a5", "#a3d9a5", "#e0c27a", "#9fa8da", "#f0a6ca", "#80cbc4", "#c5b358"];
const OPEN_HUE = "#4a5563";

/** "The Plane of Hate - Solo" → "Plane of Hate": the place a colour belongs to. */
const placeName = z => (z || "").replace(/^The /, "").replace(/ - (Solo|Group)$/, "");
function placeHue(z) {
  const p = placeName(z);
  if (PLACE_HUE[p]) return PLACE_HUE[p];
  let h = 0;
  for (const ch of p) h = (h * 31 + ch.charCodeAt(0)) >>> 0;
  return EXTRA_HUES[h % EXTRA_HUES.length];
}
const shortPlace = z => { const s = (z || "").replace(/^The /, ""), p = placeName(s); return (PLACE_SHORT[p] ?? p) + s.slice(p.length); };

/** The XP a relevel needed, from the engine's list for each reincarnation rank of its trio (Planner.XpByRank). */
const xpOf = rank => { const t = data?.reinc?.xpByRank ?? []; return t.length ? t[Math.min(Math.max(rank ?? 0, 0), t.length - 1)] : 1; };
/**
 * An XP requirement as players say it: 1.2 → "+20% XP to level" (docs/pace.md: never "1.2×" or "multiplier" on screen).
 * The penalty is a bigger bar, never less XP from a kill: mobs give the same, so a kill fills a smaller share of the bar.
 */
const xpWords = x => `+${fmt((x - 1) * 100, 0)}% XP to level`;
/** The same under an "XP to level" heading: "+20%". */
const xpPct = x => `+${fmt((x - 1) * 100, 0)}%`;
/** What the penalty means, for a tooltip beside it. */
const xpTip = x => x > 1.0001
  ? `Each level needs ${fmt((x - 1) * 100, 0)}% more XP than before reincarnating. Mobs give the same XP: a kill fills a smaller share of the bar only because the bar is bigger.`
  : "No reincarnation penalty: each level needs its usual XP.";
/** The levels the newest expansion added that nobody has numbers for yet (reinc.newLevels: expansion, day, from, to, rank), or null. */
const newLv = () => data?.reinc?.newLevels ?? null;
/** "12-08" from the expansion's day. */
const newDay = n => n.day?.slice(5);
/** Why Ask has no route there, in the page's words; `shared` is whether other players' numbers are in the answer. */
const routeTop = legs => Math.max(newLv().from, ...(legs ?? []).map(l => l.to ?? 0));
const noRouteHead = top => `No route past ${top ?? newLv().from} yet`;
// Without the shared numbers: they haven't arrived (Home, or Ask before the first download), or Ask's gap says what they leave out.
const noRouteSub = (shared, top, gap) => { const n = newLv(), there = top > n.from ? `past ${top}` : "there"; return `${n.expansion} opened levels ${n.from + 1} to ${n.to} on ${newDay(n)}. A route ${there} needs a few crawls at a place${shared ? `, yours or from players who share.` : ` in your logs. ${gap ? `Players who share don't cover ${gap} yet.` : "Other players' numbers haven't arrived yet."}`}`; };
/** The XP chip for a level at or past the old cap: usual XP, or the penalty the trio has there. `rank` is the trio's count to the old cap. */
function xpPastChip(trioKey, rank) {
  const n = newLv();
  if (n.rank > 0) return `<span class="chip xp" title="${esc(xpTip(xpOf(n.rank)))}">${xpWords(xpOf(n.rank))}</span>`;
  if (!(rank > 0)) return "";
  const tip = `Levels ${n.from + 1} to ${n.to} came with ${n.expansion}: none of ${(trioKey ?? "").split("/").join(", ")} has reincarnated since reaching them, so each needs its usual XP. Levels 1 to ${n.from} need ${xpPct(xpOf(rank))}.`;
  return `<span class="chip xp" title="${esc(tip)}">No extra XP to level past ${n.from}</span>`;
}
/** What a title adds below the old cap: the new levels need their usual XP. */
const xpNewTip = () => { const n = newLv(); return n ? ` Levels ${n.from + 1} to ${n.to} need their usual XP: +0%, new levels.` : ""; };
/** "to go", or "to 25" when the hours stop below the cap, at the level they reach (a journey's or a campaign run's etaTo). */
const etaWords = j => j?.etaTo != null && j.etaTo < cap() ? `to ${j.etaTo}` : "to go";
/** A trio's like-for-like pace in words (1.08 → "8% faster than your usual"), never "×1.08". */
function paceVs(p, short) {
  if (p == null) return "—";
  const d = Math.round(Math.abs(p - 1) * 100);
  return d === 0 ? (short ? "usual" : "at your usual pace") : `${d}% ${p > 1 ? "faster" : "slower"}${short ? "" : " than your usual"}`;
}

// ---------------------------------------------------------------- pace, like for like (docs/pace.md)
/** The crawls a relevel played, newest first, from History: each carries its kill speed against your usual and a verdict. */
function journeyVisits(j) {
  const ids = new Set(j.visitIds ?? []);   // the engine's: the crawls of this relevel (Stretches.VisitsOf)
  return (data.history ?? []).filter(v => ids.has(v.id));
}
// Kill speed over a relevel or a stop, its word and tone come from the engine (journey.killPace, row.stopPace): the page draws them.
/**
 * A race the engine worked out (reinc.journeyRaces, Analysis/JourneyRace.cs: hours and curves re-figured to one XP, the band,
 * splits, best of each) as rows with their relevels; the first row is the best and carries its curve.
 */
const raceRows = race => (race?.rows ?? []).map((r, i) => ({ ...r, j: data.reinc.journeys[r.journey], curve: i === 0 ? race.bestCurve : null }));

/**
 * A relevel's route as stops: stops under half a level fold into the one before (or the next, at the start), back-to-back
 * stops at one place and difficulty join, and the stops are scaled to span the levels the relevel covered.
 */
function relevelStops(j, to) {
  const out = [];
  let carry = null;
  const add = (a, b) => { a.lv += b.lv; a.min += b.min; a.n += b.n; a.t5 += b.t5; };
  for (const l of j.route ?? []) {
    if (l.levelFrom == null) continue;
    const open = l.kind === "open world";
    const name = open ? "open world" : (l.baseZone || "").replace(/^The /, "");
    const x = { key: open ? "open" : name + "|" + (l.difficulty ?? ""), name, open, d: open ? null : l.difficulty,
      lv: l.levels || 0, min: l.activeMinutes || 0, n: l.crawls || 0, t5: l.t5 || 0 };
    const last = out[out.length - 1];
    if (x.lv < 0.5) { if (last) add(last, x); else if (carry) add(carry, x); else carry = x; continue; }
    if (last && last.key === x.key) { add(last, x); continue; }
    if (carry) { add(x, carry); carry = null; }
    out.push(x);
  }
  if (carry) out.push(carry);
  const from = j.route?.find(l => l.levelFrom != null)?.levelFrom ?? j.levelFrom;
  const span = Math.max(0, (to ?? j.level) - from), total = out.reduce((s, x) => s + x.lv, 0);
  let at = from, m = 0;
  out.forEach(x => { x.lv = total > 0 ? x.lv * span / total : 0; x.a = at; at += x.lv; x.b = at; x.m0 = m; m += x.min; });
  return out;
}

/** One stop as a bar segment: placed by level (1 to the cap) or by active minutes (out of maxMin). */
function stopSeg(x, o) {
  const top = o.cap ?? cap();
  const base = o.base ?? 1;   // the level the bar starts at (the old cap, on Kunark day one)
  const left = o.mode === "time" ? x.m0 / o.maxMin * 100 : (x.a - base) / (top - base) * 100;
  const width = o.mode === "time" ? x.min / o.maxMin * 100 : (x.b - x.a) / (top - base) * 100;
  const c = x.open ? OPEN_HUE : placeHue(x.name);
  const bg = !x.open && x.d != null && x.d < 4 ? `repeating-linear-gradient(135deg, ${c} 0 6px, ${c}b0 6px 9px)` : c;
  const label = x.open ? "open world" : shortPlace(x.name) + (x.d != null && x.d !== 4 ? " D" + x.d : "");
  const units = x.open ? (x.n === 1 ? "1 stretch" : `${x.n} stretches`) : plural(x.n, "visit");
  const title = `${x.open ? "Open world" : x.name + (x.d != null ? " D" + x.d : "")} · levels ${Math.floor(x.a)}–${Math.round(x.b)} · ${fmt(x.min, 0)} min · ${units} · ${fmt(x.t5, 0)} Major-eq`;
  return `<div class="rseg${x.open ? " open" : ""}" style="left: calc(${left.toFixed(2)}% + 1px); width: calc(${width.toFixed(2)}% - 2px); background: ${bg}" title="${esc(title)}">${width >= 4 && !o.bare ? esc(label) : ""}</div>`;
}
/** Ask's route legs ("Befallen D1", "… · open world") as dashed or solid segments by level; o.minutes: the legs' minutes re-figured by the engine. */
function askSegs(legs, o = {}) {
  const top = cap(), base = o.base ?? 1;
  return legs.map((l, i) => {
    const open = / · open world$/.test(l.place), m = /^(.*?)(?: D(\d+))?(?: · open world)?$/.exec(l.place);
    const name = m[1], d = m[2] ? +m[2] : null, c = open ? OPEN_HUE : placeHue(name);
    const left = (l.from - base) / (top - base) * 100, width = (l.to - l.from) / (top - base) * 100;
    const label = open ? "open world" : shortPlace(name) + (d != null && d !== 4 ? " D" + d : "") + (l.token ? " ◆" : "") + (l.try ? " · try" : "");   // ◆: the token's place, as Ask's strip marks it
    const mins = l.minutes != null ? ` · about ${fmt(o.minutes ? o.minutes[i] : l.minutes, 0)} min at your pace` : "";
    const bg = o.dashed ? "transparent" : (d != null && d < 4 ? `repeating-linear-gradient(135deg, ${c} 0 6px, ${c}b0 6px 9px)` : c);
    return `<div class="rseg${o.dashed ? " next" : ""}${l.try ? " try" : ""}" style="left: calc(${left.toFixed(2)}% + 1px); width: calc(${width.toFixed(2)}% - 2px); background: ${bg};${o.dashed ? ` border-color: ${c}; color: ${c}` : ""}"
      title="${esc(`${o.dashed ? "Ask's route: " : ""}${l.place}${l.token ? " ◆" : ""}, levels ${l.from}–${l.to}${mins}`)}">${width >= 4 ? esc(label) : l.token ? "◆" : ""}${!l.hunt ? runTicks(l.runsLow, l.runsHigh) : ""}</div>`;
  }).join("");
}
/** Ask's route.gaps (level L: nobody has numbers from L to L + 1) as runs: [1, 2, … 8] → [[1, 9]]. */
function gapRuns(gaps) {
  const runs = [];
  for (const L of [...(gaps ?? [])].sort((a, b) => a - b)) {
    const last = runs[runs.length - 1];
    if (last && last[1] === L) last[1] = L + 1; else runs.push([L, L + 1]);
  }
  return runs;
}
/** "from level 1 to 9", "from level 1 to 9 and 23 to 24". */
const gapWords = gaps => "from level " + gapRuns(gaps).map(([a, b]) => `${a} to ${b}`).join(", ").replace(/, ([^,]*)$/, " and $1");
/** The levels a route has no numbers for, as labelled blanks on a level bar (a route's hours leave them out). */
function gapSegs(gaps) {
  const top = cap();
  return gapRuns(gaps).map(([a, b]) => {
    const left = (a - 1) / (top - 1) * 100, width = (b - a) / (top - 1) * 100;
    const label = width >= 12 ? `no numbers for ${a}–${b}` : width >= 7 ? "no numbers" : "";
    return `<div class="rseg gapseg" style="left: calc(${left.toFixed(2)}% + 1px); width: calc(${width.toFixed(2)}% - 2px)"
      title="${esc(`No numbers from level ${a} to ${b}: no crawls there in your logs or from the players who share. The route's hours leave them out.`)}">${label}</div>`;
  }).join("");
}
/** Level ticks under a level bar: 1, 10, 20 … the cap. */
function levelTicks(first = "") {
  const top = cap(), ls = [1]; for (let l = 10; l < top; l += 10) ls.push(l); ls.push(top);
  return `<div class="rticks">${ls.map((l, i) => `<span class="num" style="${i === 0 ? "left: 0" : i === ls.length - 1 ? "right: 0" : `left: ${((l - 1) / (top - 1) * 100).toFixed(2)}%; transform: translateX(-50%)`}">${i === 0 ? first : ""}${l}</span>`).join("")}</div>`;
}

/**
 * The ghost race: your best (blue), the middle half of your relevels (band) and the typical one (dashed), with a relevel in
 * progress on top in gold and its projection dashed. cfg: { race (from the engine, reinc.journeyRaces), you, proj, height }, and on the beta
 * (the race by levels) `from` (the chart's lowest level), `best` ({ curve, hours, j: { trio } }, overriding the race's) and `dotted` (the best in grey dots, beside Home's usual).
 */
function drawGhost(host, cfg) {
  const w = host.clientWidth;
  if (w < 120) return;
  const lowL = cfg.from ?? 1, top = cfg.to > lowL ? cfg.to : cap(), race = cfg.race ?? { rows: [], now: null, maxHours: 0, band: { lo: [], hi: [], med: [] } }, best = cfg.best ?? raceRows(race)[0];   // a real database may have no race made for the relevel on now
  if (!best && !cfg.you) { host.innerHTML = `<div class="empty">The race starts with your first relevel after a reincarnation.</div>`; return; }
  const band = race.band;
  const maxH = Math.max(race.maxHours, ...[cfg.you, cfg.proj, cfg.usual, cfg.best?.curve].filter(c => c?.length).flatMap(c => c.map(p => p.hours))); // layout
  // A short race (under 1.5 h: a relevel of a few levels) runs in minutes.
  const mins = maxH < 1.5, U = mins ? 60 : 1, mh = maxH * U; // layout
  const step = mins ? (mh > 90 ? 30 : mh > 40 ? 15 : 10) : maxH > 14 ? 4 : maxH > 6 ? 2 : 1, xMax = Math.ceil(mh / step) * step; // layout
  const tw = h => mins ? `${fmt(h * 60, 0)} min` : `${fmt(h)} h`;
  const H = cfg.height ?? 300, L = 40, R = 24, T = 26, B = 28, pw = w - L - R, ph = H - T - B;
  const X = h => L + h * U / xMax * pw, Y = l => T + (top - l) / (top - lowL) * ph;
  const path = pts => pts.map((p, i) => (i ? "L" : "M") + X(p.hours).toFixed(1) + " " + Y(p.level).toFixed(1)).join(" ");
  let s = `<svg width="${w}" height="${H}" viewBox="0 0 ${w} ${H}" role="img" aria-label="Level against active hours: ${cfg.you ? "this relevel, " : ""}your best and the middle half of your relevels. History → Relevels has the numbers.">`;
  for (let l = 10; l <= top; l += 10) if (l > lowL) s += `<line x1="${L}" x2="${w - R}" y1="${Y(l)}" y2="${Y(l)}" stroke="#262f3a"/><text x="${L - 8}" y="${Y(l) + 4}" fill="#8d959e" font-size="11" text-anchor="end">${l}</text>`;
  s += `<line x1="${L}" x2="${w - R}" y1="${T + ph}" y2="${T + ph}" stroke="#3a4552"/>`;
  if (lowL > 1) s += `<text x="${L - 8}" y="${T + ph + 4}" fill="#8d959e" font-size="11" text-anchor="end">${lowL}</text>`;
  for (let u = 0; u <= xMax; u += step) s += `<text x="${X(u / U)}" y="${H - 8}" fill="#8d959e" font-size="11" text-anchor="middle">${u}${u === 0 || u === xMax ? (mins ? " min" : " h") : ""}</text>`;
  const bands = cfg.bandSegs ?? [band];   // a typical that breaks is drawn in pieces, never over the levels it left out
  for (const g of bands) {
    if (g.lo.length) s += `<path d="${path(g.lo)} ${g.hi.slice().reverse().map(p => "L" + X(p.hours).toFixed(1) + " " + Y(p.level).toFixed(1)).join(" ")} Z" fill="#3b4552" fill-opacity=".75"/>`;
    if (g.med.length) s += `<path d="${path(g.med)}" fill="none" stroke="#a9b1ba" stroke-width="1.5" stroke-dasharray="5 4"/>`;
  }
  for (const p of cfg.pieces ?? []) s += `<path d="${path(p.pts)}" fill="none" stroke="var(--blue)" stroke-width="2.2" stroke-linejoin="round"${p.faint ? ' opacity=".4"' : ""}/>`;
  for (const k of cfg.kinds ?? []) {   // where each kind's stretch of the blue line starts; after a break, above-left of the restart so it clears the bracket and your line
    const restart = (cfg.breaks ?? []).some(b => b.to === k.level);
    let ky = restart ? Y(k.level) - 7 : Y(k.level) + (k.level <= (cfg.from ?? 1) ? -22 : 16);
    if (!restart) {   // layout: a line rising into the label's right end lifts it until its bottom is 4 px above that line
      const hr = (X(k.hours) + 6 + k.text.length * 7.2 - L) / pw * xMax / U;
      for (const c of [best?.curve, cfg.you, cfg.proj, cfg.usual, ...(cfg.pieces ?? []).map(p => p.pts)]) {
        const lv = levelAt(c, hr), yl = lv == null ? null : Y(Math.min(top, lv));
        if (yl != null && yl > ky - 10) ky = Math.min(ky, yl - 7);
      }
    }
    s += `<text x="${restart ? X(k.hours) - 6 : X(k.hours) + 6}" y="${ky}" text-anchor="${restart ? "end" : "start"}" fill="#8fb8f5" font-size="11" font-weight="700" stroke="var(--panel)" stroke-width="3" paint-order="stroke" stroke-linejoin="round">${esc(k.text)}</text>`; // layout
  }
  if ((!best || cfg.dotted) && cfg.usual?.length > 1) s += `<path d="${path(cfg.usual)}" fill="none" stroke="var(--blue)" stroke-width="2.2" stroke-linejoin="round"/>`;
  if (best) s += cfg.dotted ? `<path d="${path(best.curve)}" fill="none" stroke="#a9b1ba" stroke-width="2" stroke-dasharray="2 4" stroke-linecap="round"/>`
    : `<path d="${path(best.curve)}" fill="none" stroke="var(--blue)" stroke-width="2.2" stroke-linejoin="round"/>`;
  const boxes = [];   // layout: the break labels' boxes, which the dot's label keeps clear of
  for (const b of cfg.breaks ?? []) {   // a thin grey bracket beside your line over the levels with no usual, and why
    const at = hoursAtLevel(cfg.you, b.to) ?? cfg.you[cfg.you.length - 1]?.hours ?? 0, mine = X(at), x = mine + 16, words = `No usual at ${b.from}–${b.to}: ${b.why}`;   // layout: clear of your line and its end label
    const top1 = Y(Math.min(b.to, top)), bot1 = Y(b.from), y1 = Math.min(top1 + 6, (top1 + bot1) / 2), y2 = Math.max(bot1 - 6, (top1 + bot1) / 2);
    const room = Math.floor((w - R - (x + 8)) / 5.8), left = room < 30; // layout: too narrow on the right, so the label sits left of the bracket, above your line
    const per = left ? Math.max(14, Math.floor((mine - 6 - L) / 5.8)) : Math.max(14, room);
    const lines = []; let cur = "";
    for (const word of words.split(" ")) { if (cur && (cur + " " + word).length > per) { lines.push(cur); cur = word; } else cur = cur ? cur + " " + word : word; }
    lines.push(cur);
    s += `<path d="M${x - 4} ${y1} H${x} V${y2} H${x - 4}" fill="none" stroke="#6f7883" stroke-width="1.5"/>`;
    const tx = left ? mine - 6 : x + 8, ty = left ? Math.max(T + 10, top1 - 28 - (lines.length - 1) * 14) : (y1 + y2) / 2 - (lines.length - 1) * 7 + 4;
    const bw = Math.max(...lines.map(l => l.length)) * 5.8;   // layout
    boxes.push({ x0: left ? tx - bw : tx, x1: left ? tx : tx + bw, y0: ty - 11, y1: ty + (lines.length - 1) * 14 + 4 });
    s += `<text x="${tx}" y="${ty}" fill="#a9b1ba" font-size="11" text-anchor="${left ? "end" : "start"}">${lines.map((l, i) => `<tspan x="${tx}" dy="${i ? 14 : 0}">${esc(l)}</tspan>`).join("")}</text>`;
  }
  if (cfg.proj?.length > 1) s += `<path d="${path(cfg.proj)}" fill="none" stroke="var(--gold)" stroke-width="2" stroke-dasharray="5 5" opacity=".85"/>`;
  if (cfg.you?.length > 1) {
    const p = cfg.you[cfg.you.length - 1];
    s += `<path d="${path(cfg.you)}" fill="none" stroke="var(--gold)" stroke-width="2.8" stroke-linejoin="round" stroke-linecap="round"/>`;
    s += `<circle cx="${X(p.hours)}" cy="${Y(p.level)}" r="5" fill="var(--gold)" stroke="var(--panel)" stroke-width="2.5"/>`;
    // How far ahead of (or behind) your best you are at this level, drawn as the gap itself (docs/pace.md).
    const now = race.now, bestAt = now?.curveBestAt;
    let gap = null;
    if (bestAt != null && now.gapWay && now.gapWay !== "even") {
      const ahead = now.gapWay === "ahead", color = ahead ? "var(--good)" : "var(--warn)";
      const x1 = X(Math.min(p.hours, bestAt)) + 6, x2 = X(Math.max(p.hours, bestAt)), y = Y(p.level);
      gap = [[x1, y], [x2, y]];
      // The words go in the legend (gapWords): on the line they'd sit on your projection.
      s += `<line x1="${x1}" x2="${x2}" y1="${y}" y2="${y}" stroke="${color}" stroke-width="1.5" stroke-dasharray="3 3"><title>${timeWords(now.gap * 60)} ${ahead ? "ahead of" : "behind"} your best at ${Math.floor(p.level)}</title></line>`;
    }
    // "38 at 2.2 h" goes where no line crosses it: beside the dot, below, or left of it, whichever the lines leave clearest.
    const text = `${Math.floor(p.level)} at ${tw(p.hours)}`, tx = X(p.hours), ty = Y(p.level), tl = text.length * 6.9 + 4;
    const lines = [...bands.flatMap(g => [g.lo, g.hi, g.med]), ...(cfg.pieces ?? []).map(p => p.pts), cfg.usual, best?.curve, cfg.proj, cfg.you].filter(c => c?.length > 1).map(c => c.map(q => [X(q.hours), Y(q.level)])).concat(gap ? [gap] : []);
    const crossings = (x0, x1, y0, y1) => lines.reduce((n, c) => { // layout: sampled points of every segment inside the label's box
      for (let i = 1; i < c.length; i++) {
        const [ax, ay] = c[i - 1], [bx, by] = c[i], k = Math.max(1, Math.ceil(Math.hypot(bx - ax, by - ay) / 3));
        for (let j = 0; j <= k; j++) { const x = ax + (bx - ax) * j / k, y = ay + (by - ay) * j / k; if (x >= x0 && x <= x1 && y >= y0 && y <= y1) n++; }
      }
      return n;
    }, 0);
    const tries = [[10, 4, "start"], [10, 19, "start"], [-10, 19, "end"], [-10, 4, "end"], [10, -9, "start"], [-10, -9, "end"], [-14, -3, "end"]].map(([dx, dy, a]) => ({ x: tx + dx, y: ty + dy, a, x0: a === "start" ? tx + dx : tx + dx - tl }))
      .filter(c => c.x0 >= L && c.x0 + tl <= w - 4 && c.y - 10 >= T - 6 && c.y + 3 <= T + ph + 2); // layout
    let spot = null, least = Infinity;
    for (const c of tries) { const n = crossings(c.x0 - 4, c.x0 + tl + 4, c.y - 14, c.y + 7) + 1000 * boxes.filter(q => c.x0 < q.x1 && c.x0 + tl > q.x0 && c.y - 10 < q.y1 && c.y + 3 > q.y0).length; if (n < least) { least = n; spot = c; } } // layout
    spot ??= { x: tx + 10, y: ty + 19, a: "start" };
    s += `<text x="${spot.x}" y="${spot.y}" text-anchor="${spot.a}" fill="#ece7da" font-size="12" font-weight="600" stroke="var(--panel)" stroke-width="3.5" paint-order="stroke" stroke-linejoin="round">${text}</text>`;
  }
  // Finish labels above the top line: the earlier on its left, the later on its right.
  const ends = [];
  if (best) ends.push({ h: best.hours, text: `best ${tw(best.hours)}`, color: cfg.dotted ? "#a9b1ba" : "#8fb8f5" });
  if (cfg.proj?.length) { const e = cfg.proj[cfg.proj.length - 1]; ends.push({ h: e.hours, text: `you ≈ ${tw(e.hours)}${e.level < top ? ` to ${Math.round(e.level)}` : ""}`, color: "var(--gold)", ring: true, level: Math.min(top, e.level) }); }
  else if (band.hi.length) ends.push({ h: band.hi[band.hi.length - 1].hours, text: `middle half ${mins ? `${fmt(band.lo[band.lo.length - 1].hours * 60, 0)}–${fmt(band.hi[band.hi.length - 1].hours * 60, 0)} min` : `${fmt(band.lo[band.lo.length - 1].hours)}–${fmt(band.hi[band.hi.length - 1].hours)} h`}`, color: "#a9b1ba" });
  if (cfg.usualEnd) ends.push({ h: cfg.usualEnd.hours, text: `usual ${tw(cfg.usualEnd.hours)}`, color: "#8fb8f5" });
  ends.sort((a, b) => a.h - b.h);
  let nextX0 = Infinity;   // layout: placed from the right; the last label sits right of its line (or inward at the edge), each earlier one left of its line and clear of the next
  for (let i = ends.length - 1; i >= 0; i--) {
    const e = ends[i], len = e.text.length * 6.9;
    if (e.ring) s += `<circle cx="${X(e.h)}" cy="${Y(e.level ?? top)}" r="4.5" fill="var(--panel)" stroke="var(--gold)" stroke-width="2"/>`;
    const last = i === ends.length - 1, over = last && X(e.h) + 8 + len > w - 6, endAt = last ? (over ? w - 6 : null) : Math.min(X(e.h) - 8, nextX0 - 8), x = endAt ?? X(e.h) + 8;
    s += `<text x="${x}" y="${T - 9}" fill="${e.color}" font-size="12" text-anchor="${endAt != null ? "end" : "start"}">${esc(e.text)}</text>`;
    nextX0 = endAt != null ? endAt - len : x;
  }
  s += `<line class="cursor" x1="0" x2="0" y1="${T}" y2="${T + ph}" stroke="#ece7da" stroke-opacity=".35" visibility="hidden"/>`;
  s += `<rect class="hit" x="${L}" y="${T}" width="${pw}" height="${ph}" fill="transparent"/></svg>`;
  host.innerHTML = s;

  const tip = $("#tip"), cursor = host.querySelector(".cursor"), hit = host.querySelector(".hit");
  const lv = (c, h) => { const v = levelAt(c, h); return v == null ? null : Math.min(top, v); };
  const at = k => bands.map(g => lv(g[k], h0)).find(v => v != null) ?? null;   // the level a band line has at the hours under the cursor (null in a break)
  let h0 = 0;
  hit.addEventListener("mousemove", e => {
    const box = hit.getBoundingClientRect(), h = (e.clientX - box.left) / box.width * xMax / U;
    h0 = h;
    cursor.setAttribute("x1", X(h)); cursor.setAttribute("x2", X(h)); cursor.setAttribute("visibility", "visible");
    const row = (color, name, v, dashed) => v == null ? "" : `<div class="r"><i style="background: ${color}"></i>${esc(name)}<span style="margin-left: auto; padding-left: 12px" class="num">${dashed ? "≈ " : ""}${fmt(v, 1)}</span></div>`;
    const youNow = cfg.you ? lv(cfg.you, h) : null;
    const lines = [
      youNow != null && h <= cfg.you[cfg.you.length - 1].hours ? row("var(--gold)", "You", youNow) : cfg.proj ? row("var(--gold)", "You, projected", lv(cfg.proj, h), true) : "",
      best ? row(cfg.dotted ? "#a9b1ba" : "var(--blue)", `Best: ${best.j.trio}`, lv(best.curve, h)) : "",
      bands.some(g => g.med.length) ? row("#a9b1ba", "Typical", at("med")) : "",
      bands.some(g => g.lo.length) && at("hi") != null ? `<div class="r dim">Middle half<span style="margin-left: auto; padding-left: 12px" class="num">${fmt(at("hi"), 1)}–${fmt(at("lo") ?? top, 1)}</span></div>` : "",
    ].join("");
    tip.innerHTML = `<div style="font-weight: 600; margin-bottom: 4px">${mins ? `${fmt(h * 60, 0)} active minutes` : `${fmt(h, 1)} active hours`}</div>${lines}`;
    tip.hidden = false;
    tip.style.left = Math.min(e.clientX + 14, window.innerWidth - tip.offsetWidth - 8) + "px";
    tip.style.top = Math.max(8, e.clientY - tip.offsetHeight - 10) + "px";
  });
  hit.addEventListener("mouseleave", () => { tip.hidden = true; cursor.setAttribute("visibility", "hidden"); });
}

/** The race legend's line for the gap drawn on the chart: "2.1 h ahead of your best at 46", or "". */
function gapLegend(race, who = "your best") {
  const now = race?.now;
  if (now?.gap == null || now.gapWay === "even") return "";
  const ahead = now.gapWay === "ahead", color = ahead ? "var(--good)" : "var(--warn)";
  return `<span style="color: ${color}"><i style="border-top: 2px dashed ${color}; height: 0; background: none"></i>${timeWords(now.gap * 60)} ${ahead ? "ahead of" : "behind"} ${who} at ${Math.floor(now.curveLevel)}</span>`;
}

/** The hours a line has at a level, linear between points (null outside it). */
function hoursAtLevel(pts, level) {
  if (!pts?.length) return null;
  for (let i = 1; i < pts.length; i++)
    if (level <= pts[i].level && level >= pts[i - 1].level) {
      const a = pts[i - 1], b = pts[i];
      return b.level === a.level ? b.hours : a.hours + (level - a.level) / (b.level - a.level) * (b.hours - a.hours);
    }
  return null;
}

/** Level against hours, linear between points (null before the first point or past the last). */
function levelAt(pts, h) {
  if (!pts?.length || h < pts[0].hours) return null;
  for (let i = 1; i < pts.length; i++)
    if (h <= pts[i].hours) {
      const a = pts[i - 1], b = pts[i];
      return b.hours === a.hours ? b.level : a.level + (h - a.hours) / (b.hours - a.hours) * (b.level - a.level);
    }
  return null;
}

// ---------------------------------------------------------------- History → Relevels
let relView = store.get("relView", "routes"), relAxis = store.get("relAxis", "level"), relSort = store.get("relSort", "fast");
// The beta's rows (reinc.classHistory): the row opened, and the trio picked in each opened row (by row key; the latest when none).
let relOpen = null; const relPick = {};
const classRowsOn = () => !!data?.reinc?.classHistory;

// ---------------------------------------------------------------- the race by levels (beta; docs/specs/relevel-race-by-levels.md)
/** The beta's race by levels for the relevel on now, else the latest (the engine's reinc.levelRace); null off the beta or with nothing to race. */
const levelRaceOf = () => data.settings?.routes ? data.reinc?.levelRace ?? null : null;

/** The engine's race by levels in the shape drawGhost reads: the typical and its middle half, the best's curve and the gap to it. */
function levelRaceChart(lr, extra = {}) {
  const b = lr.best, hs = [lr.you, lr.typical, lr.hi, b?.curve ?? []].flatMap(c => c.map(p => p.hours));
  return {
    race: { band: { lo: lr.lo, hi: lr.hi, med: lr.typical }, maxHours: Math.max(0.05, ...hs), now: b ? { curveBestAt: b.hoursAtNow, gap: lr.gap, gapWay: lr.gapWay, curveLevel: lr.level } : null }, // layout
    best: b ? { curve: b.curve, hours: b.curve[b.curve.length - 1].hours, j: { trio: b.trio } } : null, from: lr.from, to: lr.done ? lr.to : null, you: lr.you,
    bandSegs: lr.usualPieces.map(p => ({ lo: sliceLevels(lr.lo, p), hi: sliceLevels(lr.hi, p), med: sliceLevels(lr.typical, p) })),   // never drawn over a break
    breaks: lr.chartBreaks, ...extra,
  };
}

/** The points of a line from level p.from to p.to. */
const sliceLevels = (pts, p) => pts.filter(q => q.level >= p.from && q.level <= p.to);

/** The levels a verdict left out, "12–25, 30–32". */
const spanWords = spans => spans.map(x => `${x.from}–${x.to}`).join(", ");

/** The verdict against your usual (the engine's lr.verdict) in words with the levels it left out: "8 min ahead of your usual at 41 · 12–25 not counted"; "" with none. */
function usualVerdictWords(lr) {
  const v = lr.verdict;
  if (!v) return "";
  const out = v.notCounted.length ? ` · ${spanWords(v.notCounted)} not counted` : "";
  return (v.way === "even" ? `Even with your usual at ${v.atLevel}` : `${timeWords(Math.abs(v.aheadMinutes))} ${v.aheadMinutes > 0 ? "ahead of" : "behind"} your usual at ${v.atLevel}`) + out;
}

/** The sentence when no level played has a usual (the engine's usualMissing), for under the chart; "" when something has one. */
function usualMissingWords(lr) {
  const m = lr.usualMissing;
  if (!m) return "";
  const start = `Your usual starts once ${lr.usualMin} of your relevels`, same = "have played these levels the same way";
  return m.kind === "prepatch" ? `No relevel since the ${lr.patchWords} patch has played these levels yet.`
    : m.kind === "few" ? `${start} since the ${lr.patchWords} patch ${same} (you have ${m.have}).`
    : m.kind === "kind" ? `${start} since the ${lr.patchWords} patch ${same}.` : `${start} ${same}.`;
}

/** "10→50", "WAR 1→10": the classes that climbed (when not all three), the levels it covered. */
const levelRaceSpan = lr => `${lr.climbers ? lr.climbers + " " : ""}${lr.from}→${lr.end}`;

function levelRaceTable(lr) {
  if (!lr.rows.length) return "";
  const hasBest = !!lr.best, G = `grid-template-columns: minmax(0, .8fr) minmax(0, .9fr) repeat(${hasBest ? 3 : 2}, minmax(0, 1fr)) minmax(0, 1.1fr)`, t = h => h == null ? "·" : timeWords(h * 60);
  const row = (a, way, you, typ, best, from, o = {}) => `<div class="splitmini" style="${G}${o.total ? "; border-top: 1px solid var(--line2); font-weight: 650" : ""}">
      <span style="color: var(--soft)">${a}</span><span>${esc(way)}</span>
      <span class="num" style="text-align: right; color: var(--gold); font-weight: 600">${t(you)}</span>
      <span class="num" style="text-align: right; color: #a9b1ba">${t(typ)}</span>
      ${hasBest ? `<span class="num" style="text-align: right; color: #8fb8f5">${t(best)}</span>` : ""}
      <span class="num dim" style="text-align: right">${from != null ? plural(from, "relevel") : ""}</span></div>`;
  return `<div style="margin-top: 12px"><div class="splitmini head" style="${G}"><span>Levels</span><span>Played at</span><span style="text-align: right">This relevel</span><span style="text-align: right">Typical</span>${hasBest ? `<span style="text-align: right">Your best this way</span>` : ""}<span style="text-align: right">Typical from</span></div>
    ${lr.rows.map(r => row(`<span style="white-space: nowrap">${r.from}–${r.to}</span>`, r.way, r.you, r.typical, r.best, r.typicalFrom)).join("")}
    ${row(`<span style="white-space: nowrap">${lr.from}→${lr.end}</span>`, "", lr.hours, lr.usualTotal, lr.bestHours, null, { total: true })}</div>`;
}

/** History's race card for a relevel raced by its levels: from its first level, against the typical and your best played this way. */
function levelRaceCard(lr) {
  const parts = [lr.from !== 1 ? `Raced from ${lr.from}` : "", lr.refigured ? `${lr.from !== 1 ? "all at" : "All at"} its ${xpWords(lr.xp)}` : ""].filter(Boolean).join(", ");
  const sub = [parts, lr.done ? timeWords(lr.hours * 60) : `${timeWords(lr.hours * 60)} so far`, lr.usualTotal != null ? `typical ${timeWords(lr.usualTotal * 60)}` : "",
    lr.best ? `best played this way ${timeWords(lr.bestHours * 60)}` : ""].filter(Boolean).join(" · ");
  // The engine's verdict for this relevel (the one Home and History's row say), in words with no swatch; the dashed line on the chart is the gap to your best and has its own legend entry.
  const v = usualVerdictWords(lr), usual = v && lr.verdict.way !== "even" || lr.verdict?.notCounted.length ? `<span style="color: var(--${lr.verdict.way === "ahead" ? "good" : lr.verdict.way === "behind" ? "warn" : "soft"})">${esc(v)}</span>` : "";
  const gap = usual + gapLegend({ now: { gap: lr.gap, gapWay: lr.gapWay, curveLevel: lr.level } });
  const none = lr.others === 0;
  const b = lr.best, span = `${lr.from}–${lr.end}`;
  const foot = none ? `No other relevel of yours has played ${span} yet. Each one counts for the levels it covers.`
    : [usualMissingWords(lr), ...(lr.usualMissing ? [] : lr.breaks.map(k => `No usual at ${k.from}–${k.to}: ${k.why}.`)),
      !lr.rows.length && lr.typicalFrom ? `Typical ${lr.from}→${lr.to} at ${esc(lr.way)}: from ${plural(lr.typicalFrom, "relevel")}.` : ""].filter(Boolean).join(" ");
  return `<section class="card${staleIf(goalWaiting())}" style="padding: 16px 20px 12px" aria-label="Relevel race">
      <div><div class="h">The race · ${esc(lr.trio)} · ${esc(levelRaceSpan(lr))}</div>
        <div class="sub" style="margin-top: 2px">${esc(sub)}</div></div>
      <div class="legend" style="margin-top: 10px">
        <span><i style="background: var(--gold)"></i>${esc(lr.trio)}${lr.done ? "" : " now"}</span>
        ${b ? `<span><i style="background: var(--blue)"></i>Your best played this way: ${esc(b.trio)}, ${b.climbers ? `its ${esc(b.climbers)} ${b.from}→${lr.end}` : `from its ${b.from}`}</span>` : ""}
        ${lr.typical.length > 1 ? `<span><i style="background: #3b4552; height: 10px"></i>Middle half of your relevels at these levels</span><span><i style="border-top: 2px dashed #a9b1ba; height: 0; background: none"></i>Typical</span>` : ""}
        ${gap}
      </div>
      <div class="chart" id="relevelChart"></div>
      ${levelRaceTable(lr)}
      <div class="dim" style="font-size: 11.5px; margin-top: 8px; line-height: 1.5">Every relevel counts for the levels it covered${infoTip("raceByLevels")}${foot ? ` · ${foot}` : ""}
        ${lr.typical.length > 1 || b ? `<br>${lr.typical.length > 1 ? `Typical: the middle of your last ${lr.usualWindow} relevels since the ${lr.patchWords} patch that played each level the same way, solo or grouped, at the same difficulty (D0, D1 and D2 count as one).` : ""}${b ? ` Your best: ${esc(b.trio)}${b.ways ? `, ${esc(b.ways)}` : ""}, as played ${timeWords(b.hoursAsPlayed * 60)} at ${xpWords(xpOf(b.rank))}.` : ""}` : ""}</div>
    </section>`;
}

function renderRelevels() {
  const el = $("#relevelsBody");
  if (!el || !data?.reinc) return;
  const lr = levelRaceOf();
  const rows = data.reinc.classHistory;
  const act = activeJourney(), race = data.reinc.journeyRaces.all, cmp = raceRows(race), fin = cmp.map(c => c.j);
  const best = cmp[0], typical = race.typicalHours;
  const last = fin.slice().sort((a, b) => new Date(b.end) - new Date(a.end))[0];
  const xpNote = race.mixedRanks || (act && fin.some(j => j.rank !== act.rank))
    ? `Hours are re-figured for ${xpWords(act ? xpOf(act.rank) : xpOf(last?.rank))} (${act ? "this relevel's" : "your latest relevel's"}); under each is its hours as played. Kill speed needs no re-figuring.`
    : fin.length ? `All needed ${xpWords(xpOf(fin[0].rank))}, so their hours compare as they are.` : "";
  const segBtn = (key, cur, items) => `<div class="seggroup" role="group">${items.map(([v, label]) =>
    `<button data-rel="${key}" data-v="${v}" class="${v === cur ? "on" : ""}" aria-pressed="${v === cur}">${label}</button>`).join("")}</div>`;
  el.innerHTML = `
    ${lr ? levelRaceCard(lr) : `<section class="card" style="padding: 16px 20px 12px" aria-label="Relevel race">
      <div class="between" style="align-items: flex-start">
        <div><div class="h">The race</div>
          <div class="sub" style="margin-top: 2px">${fin.length ? `${plural(fin.length, "relevel")} · best ${fmt(best.hours)} h · typical ${fmt(typical)} h${last ? ` · last ${fmt(cmp.find(c => c.j === last).hours)} h` : ""}` : "No finished relevels yet"}${act ? ` · ${esc(act.trio)} in progress` : ""}</div></div>
      </div>
      <div class="legend" style="margin-top: 10px">
        ${act ? `<span><i style="background: var(--gold)"></i>${esc(act.trio)} now · dashed = projected</span>` : ""}
        ${best ? `<span><i style="background: var(--blue)"></i>Your best: ${esc(best.j.trio)} ${esc(best.j.race ?? "")}${data.settings?.routes && best.j.stretchWords ? ` · ${esc(best.j.stretchWords)}` : ""}</span>` : ""}
        ${fin.length > 1 ? `<span><i style="background: #3b4552; height: 10px"></i>Middle half of your relevels</span><span><i style="border-top: 2px dashed #a9b1ba; height: 0; background: none"></i>Typical</span>` : ""}
        ${act && !routesOn() ? gapLegend(race) : ""}${"" /* a verdict against your best: not with routes on */}
      </div>
      <div class="chart" id="relevelChart"></div>
    </section>`}
    <section class="card" style="padding: 16px 20px 14px; margin-top: 16px" aria-label="Every relevel">
      <div class="between" style="flex-wrap: wrap; gap: 10px">
        <div><div class="h">Every relevel</div><div class="sub" style="margin-top: 2px">${rows ? "A row per group of classes that leveled together · each class's own hours · +≈ is hours still to go" : `${esc(xpNote)} · +≈ is hours still to go`}${infoTip("estimate")}</div></div>
        <div class="row" style="gap: 8px; flex-wrap: wrap">
          ${segBtn("view", relView, [["routes", "Routes"], ["splits", "Splits"]])}
          ${relView === "routes" && !rows ? segBtn("axis", relAxis, [["level", "By level"], ["time", "By hours"]]) : ""}
          ${segBtn("sort", relSort, [["fast", "Fastest"], ["new", "Newest"]])}
        </div>
      </div>
      ${relView === "splits" ? relevelSplits(race, cmp, act) : rows ? classRows(rows) : relevelRoutes(race, cmp, act)}
    </section>
    ${relevelPaces(data.reinc)}`;
  drawRelevels();
}

/**
 * The relevels you played against each other in the same places, and the stretches that cost the most hours. Facts about
 * what happened, never a forecast for a trio (docs/pace.md).
 */
function relevelPaces(r) {
  const paces = (r.paces?.paces ?? []).slice().reverse(), detours = r.paces?.detours ?? [];
  // The beta names a line as History's trio lines are (`WAR/DRU/BRD · HUM, BRD 1→25`): the engine says it, the page puts the trio first and the climbers after in the lighter words.
  const who = p => (p.name ?? "").includes(" · ") ? "· " + p.name.split(" · ").slice(1).join(" · ") : "";
  const rows = paces.length ? paces.map(p => {
    const c = p.pace == null ? "var(--faint)" : p.pace < 0.97 ? "var(--warn)" : p.pace > 1.02 ? "var(--good)" : "var(--text)";
    // The beta: "leveling now" is the relevel the trio on now is playing and no other (queue row 14); one set down says its hours to the level it reached.
    const first = p.done ? `${fmt(p.activeHours)} h to ${cap()}` : !classRowsOn() || p.now ? "leveling now" : `${fmt(p.activeHours)} h to ${p.level}`;
    const bits = [first, p.sharedHours > 0 ? `${fmt(p.sharedHours)} h to compare` : "too little to compare",
      plural(p.deaths, "death"), p.groupedShare >= 0.3 ? `${fmt(p.groupedShare * 100, 0)}% grouped` : ""].filter(Boolean).join(" · ");
    return `<div class="between" style="padding: 7px 0; border-bottom: 1px solid var(--line2); align-items: center">
      <div style="min-width: 0"><div style="font-weight: 600">${esc(p.trio)} <span class="dim" style="font-weight: 400; font-size: 11.5px">${classRowsOn() ? esc(who(p)) : `relevel ${p.number}`}</span></div>
        <div class="dim" style="font-size: 11.5px">${esc(bits)}</div></div>
      <div class="num" style="font-weight: 650; color: ${c}">${paceVs(p.pace, true)}</div></div>`;
  }).join("") : `<div class="dim">No relevel yet.</div>`;
  const maxL = Math.max(1, ...detours.map(l => l.hours));
  const went = detours.length ? detours.map(l => `
    <div class="lever">
      <div class="between"><span style="font-weight: 600">${esc(l.name)}</span><span class="num" style="font-weight: 650">+${fmt(l.hours)} h</span></div>
      <div class="bar"><i style="width: ${Math.min(100, l.hours / maxL * 100)}%"></i></div>
      <div class="dim" style="font-size: 11.5px; margin-top: 3px; line-height: 1.4">${esc(classRowsOn() && l.line ? l.line : l.source)}</div>
    </div>`).join("") : `<div class="dim">Finish two relevels to see where the hours went.</div>`;
  return `<div class="plan" style="margin-top: 16px">
    <section class="card" style="padding: 16px 20px 12px" aria-label="Your relevels, like-for-like">
      <div class="h">Your relevels, like-for-like</div>
      <div class="sub" style="margin-top: 2px; line-height: 1.4">How fast each relevel went against your other relevels in the same zones, difficulties and levels: solo crawls, with the reincarnation penalty taken out. It says what happened, not what another trio would do.</div>
      <div style="margin-top: 8px">${rows}</div>
    </section>
    <section class="card" style="padding: 16px 18px 12px" aria-label="Where the hours went">
      <div class="h">Where the hours went</div>
      <div class="sub" style="margin-top: 2px">Stretches that took longer than your usual for those levels</div>
      <div style="margin-top: 12px">${went}</div>
      <button class="link" data-go="route" style="margin-top: 10px">See every place →</button>
    </section>
  </div>`;
}

/** Every relevel as a row (the engine's, best first, or newest first), the one on now on top with its level and splits. */
function relevelRows(race, cmp, act) {
  const rows = cmp.map(c => ({ j: c.j, hours: c.hours, f: c.f, splitMinutes: c.splitMinutes }));
  if (relSort === "new") rows.sort((a, b) => new Date(b.j.end) - new Date(a.j.end));
  if (act) rows.unshift({ j: act, hours: act.activeHours, f: 1, splitMinutes: race.now?.splitMinutes ?? [], level: race.now?.level ?? act.level, now: true });
  return rows;
}
function relevelName(r, best) {
  return `<div style="font-weight: 600${r.now ? "; color: var(--gold)" : r.j === best?.j ? "; color: var(--gold)" : ""}">${r.j === best?.j ? "★ " : ""}${esc(r.j.trio)}</div>
    <div class="dim" style="font-size: 11.5px; margin-top: 2px">${r.j.number != null ? `relevel ${r.j.number} · ` : ""}${esc(r.j.race ?? "?")} · ${r.now ? `now, level ${r.j.level}` : dt(r.j.start).split(",")[0]}</div>`;
}

function relevelRoutes(race, cmp, act) {
  const rows = relevelRows(race, cmp, act);
  if (!rows.length) return `<div class="empty">Your relevels show here once a reincarnated trio reaches the cap.</div>`;
  const maxMin = Math.max(...rows.map(r => r.j.activeHours * 60), 1);
  const seen = new Set();
  const body = rows.map(r => {
    const stops = relevelStops(r.j, r.now ? r.level : undefined);
    stops.forEach(x => seen.add(x.open ? "open world" : placeName(x.name)));
    const own = ` title="${esc(`${fmt(r.j.activeHours)} h as played, at ${xpWords(xpOf(r.j.rank))} · ${fmt(r.j.wallHours, 0)} h wall`)}"`;
    const kp = r.j.killPace;
    return `<div class="relrow">
      <div>${relevelName(r, cmp[0])}</div>
      <div style="text-align: right"${own}><div class="num" style="font-weight: 600">${fmt(r.hours)} h${r.now && r.j.etaHours != null ? ` <span class="dim">+≈${fmt(r.j.etaHours)}</span>` : ""}</div><div class="dim num" style="font-size: 11.5px; margin-top: 2px">${r.f !== 1 ? `${fmt(r.j.activeHours)} h played` : `${fmt(r.j.wallHours, 0)} h wall`}</div></div>
      <div class="num" style="text-align: right" title="${kp?.speed == null ? `No run in it had ${usualRuns()} earlier runs near its level to compare with` : `Kill speed against your usual at each place and level: ${kp.word.toLowerCase()}`}">${kp?.speed == null ? '<span class="dim">·</span>' : `<span class="${kp.tone}">${fmt(kp.speed * 100, 0)}%</span>`}</div>
      <div style="min-width: 0"><div class="rstrip">${stops.map(x => stopSeg(x, { mode: relAxis, maxMin })).join("")}</div>${data.settings?.routes && r.j.stretchWords ? `<div class="rwords" title="${esc(r.j.stretchWords)}">${esc(r.j.stretchWords)}</div>` : ""}</div>
      <span class="num" style="text-align: right">${fmt(r.j.t5, 0)}</span>
      <span class="num" style="text-align: right">${r.j.deaths || ""}</span>
    </div>`;
  }).join("");
  const ticks = relAxis === "time"
    ? `<div class="rticks">${Array.from({ length: Math.floor(maxMin / 120) + 1 }, (_, i) => i * 2).map(h => `<span class="num" style="${h === 0 ? "left: 0" : `left: ${(h * 60 / maxMin * 100).toFixed(2)}%; transform: translateX(-50%)`}">${h}${h === 0 ? " h" : ""}</span>`).join("")}</div>`
    : levelTicks("level ");
  const legend = [...seen].sort((a, b) => (a === "open world") - (b === "open world")).map(p =>
    `<span><i style="background: ${p === "open world" ? OPEN_HUE : placeHue(p)}; width: 10px; height: 10px"></i>${esc(p === "open world" ? "Open world" : p)}</span>`).join("");
  return `
    <div class="relrow head"><span>Trio</span><span style="text-align: right">Active</span><span style="text-align: right" title="Kills a minute against your usual at the same place and level, over the runs that had ${usualRuns()} earlier ones to compare with">Kill speed</span>${ticks}<span style="text-align: right">Major-eq</span><span style="text-align: right">Deaths</span></div>
    ${body}
    <div class="legend" style="margin-top: 12px">${legend}<span><i style="width: 18px; height: 10px; background: repeating-linear-gradient(135deg, #8d959e 0 6px, #8d959eb0 6px 9px)"></i>striped = D0 to D3</span></div>
    <p class="note">${relAxis === "time" ? "Each bar is as long as the relevel's active hours, so the race reads straight down." : "Each bar runs from level 1 to the cap, so the same levels line up down the column."}
      Stops under half a level fold into the one before; back-to-back stops at one place join. Hover a stop for its minutes, visits and motes.</p>`;
}

function relevelSplits(race, cmp, act) {
  const rows = relevelRows(race, cmp, act);
  if (!rows.length) return `<div class="empty">Your relevels show here once a reincarnated trio reaches the cap.</div>`;
  const marks = race.splitLevels, mins = rows.map(r => r.splitMinutes), bestCol = race.bestOfEach;
  const where = (j, lo, hi) => [...new Set(relevelStops(j).filter(x => x.b > lo + 0.2 && x.a < hi - 0.2).map(x => x.open ? "open world" : shortPlace(x.name) + (x.d != null ? " D" + x.d : "")))].join(", ");
  const head = marks.map((L, k) => `<span class="num" style="text-align: right">${k ? marks[k - 1] : 1} → ${L}</span>`).join("");
  const body = rows.map((r, i) => `<div class="splitrow">
      <div>${relevelName(r, cmp[0])}</div>
      ${mins[i].map((v, k) => v == null ? `<span class="dim" style="text-align: right">·</span>`
        : `<span class="num" style="text-align: right${!r.now && Math.abs(v - bestCol[k]) < 0.01 ? "; color: var(--gold); font-weight: 700" : ""}" title="${esc(where(r.j, k ? marks[k - 1] : 1, marks[k]))}">${fmt(v, 0)}</span>`).join("")}
      <span class="num" style="text-align: right; font-weight: 600">${r.now ? `${fmt(r.hours)} h <span class="dim">so far</span>` : `${fmt(r.hours)} h`}</span>
    </div>`).join("");
  const sum = race.bestOfEachHours;
  return `
    <div class="splitrow head"><span>Trio</span>${head}<span style="text-align: right">Total</span></div>
    ${body}
    ${sum != null && cmp.length > 1 ? `<div class="splitrow" style="border-bottom: 0"><div style="font-weight: 650; color: var(--gold)">Best of each</div>
      ${bestCol.map(v => `<span class="num" style="text-align: right; color: var(--gold); font-weight: 700">${fmt(v, 0)}</span>`).join("")}
      <span class="num" style="text-align: right; color: var(--gold); font-weight: 700">${fmt(sum)} h</span></div>` : ""}
    <p class="note">Active minutes for each stretch of levels. Gold is your fastest at that stretch.${sum != null && cmp.length > 1 ? ` Your best stretches add up to ${fmt(sum)} h: the relevel you'd have if one run did them all, ${fmt(race.bestOfEachUnderBest)} h under your best.` : ""} Hover a number for where you were.</p>`;
}

// ---------------------------------------------------------------- History → Relevels, the beta's rows (docs/specs/relevel-history.md)
// Classes relevel and trios are how: a row is the classes that leveled together, with a lane for each class until they did and one block after.
// The engine says every word (reinc.classHistory, Analysis/ClassHistoryPage.cs); this draws the lanes, the block and the opened row.
const LANE_H = 16, LANE_GAP = 3;
const levelPct = l => (l - 1) / (cap() - 1) * 100;

/** A stretch of a lane or block as zone segments (today's stops), or one plain segment where the legs say nothing. */
function laneSegs(st, named = true) {
  const stops = relevelStops({ route: st.route, levelFrom: st.from, level: st.to }, st.to);
  if (stops.length) return stops.map(x => stopSeg(x, { bare: !named })).join("");
  const left = levelPct(st.from), width = levelPct(st.to) - left;
  return `<div class="rseg open" style="left: calc(${left.toFixed(2)}% + 1px); width: calc(${width.toFixed(2)}% - 2px); background: var(--track)"></div>`;
}

/** The strip of a row: a 16 px lane for each class that went its own way, then one block the height of them all where they leveled together. */
function classStrip(r) {
  const lanesIn = p => p.together ? 1 : p.lanes.length;
  const n = Math.max(1, ...r.strip.map(lanesIn)), H = n * LANE_H + (n - 1) * LANE_GAP; // layout
  if (r.strip.length === 1 && r.strip[0].together)   // together from the start: one lane, no block
    return `<div class="rstrip">${r.strip[0].lanes[0].stretches.map(laneSegs).join("")}</div>`;
  let h = "", below = false;
  for (const p of r.strip) {
    p.lanes.forEach((lane, i) => {
      const top = p.together ? 0 : i * (LANE_H + LANE_GAP), tall = p.together ? H : LANE_H;
      h += `<div class="lanebox" style="top: ${top}px; height: ${tall}px; --lh: ${tall}px">${lane.stretches.map(st => laneSegs(st, false)).join("")}</div>`;
      const laneEnd = lane.stretches.length ? lane.stretches[lane.stretches.length - 1].to : null, last = p === r.strip[r.strip.length - 1];
      if (lane.parkedAt != null) {   // a lane set down: it ends where it stopped, its words after the end
        h += `<div class="tick" style="top: ${top}px; height: ${LANE_H}px; left: calc(${levelPct(lane.parkedAt).toFixed(2)}% - 1px)"></div>`;
        lane.labels.forEach(lb => h += `<div class="lab after" style="top: ${top + 1}px; left: calc(${levelPct(lb.at).toFixed(2)}% + 6px)" title="${esc(lb.text)}">${esc(lb.text)}</div>`);
        return;
      }
      lane.labels.forEach((lb, j) => {
        below ||= p.together;
        if (p.together) { h += `<div class="lab" style="top: ${H + 2}px; left: calc(${levelPct(lb.at).toFixed(2)}% + 1px)">${esc(lb.text)}</div>`; return; }
        // A lane's label stays inside its lane: it ends where the next label or the lane does, and gives up its trio for its classes when it doesn't fit; a lane that ends the row and is
        // still too short for its classes has them after its end (fitLabels).
        const end = lane.labels[j + 1]?.at ?? laneEnd, room = end == null ? "" : `max-width: calc(${(levelPct(end) - levelPct(lb.at)).toFixed(2)}% - 6px); `;
        const after = last && j === lane.labels.length - 1 && laneEnd != null ? ` data-after="${levelPct(laneEnd).toFixed(2)}"` : "";
        h += `<div class="lab in" data-full="${esc(lb.text)}"${after} style="top: ${top + 1}px; ${room}left: calc(${levelPct(lb.at).toFixed(2)}% + 3px)" title="${esc(lb.text)}">${esc(lb.text)}</div>`;
      });
      for (const w of lane.waits) h += `<div class="wait" style="top: ${top - 3}px; height: ${LANE_H + 6}px; left: calc(${levelPct(w).toFixed(2)}% - 1px)"></div>`;
    });
  }
  return `<div class="braid" style="height: ${H + (below ? 18 : 0)}px">${h}</div>`;
}

/** One row: the classes and span, the day and state, each class's own hours, kill speed, the strip with its words, Major-eq and deaths. */
function classRow(r) {
  const open = relOpen === r.key;
  const line2 = [r.race, dt(r.first).split(",")[0], r.state, plural(r.trios, "trio"), r.beforeLog ? "started before your log" : ""].filter(Boolean).join(" · ");
  const kp = r.killPace;
  // A line with classes in front keeps its hours to go on a line of its own: `ENC, MNK 1.5 h +≈3.0` does not fit the column.
  const amt = r.active.map(a => `<div title="${esc(a.title)}">${a.who ? `<span class="who">${esc(a.who)}</span>` : ""}<b class="num">${a.hours}</b>${a.toGo && !a.who ? ` <span class="dim num">+≈${a.toGo}</span>` : ""}</div>${a.toGo && a.who ? `<div class="dim num" title="${esc(a.title)}">+≈${a.toGo}</div>` : ""}`).join("");
  return `<div class="relrow cls${open ? " open" : ""}" data-relrow="${esc(r.key)}" tabindex="0" role="button" aria-expanded="${open}">
      <div><div style="font-weight: 600${r.now || r.best ? "; color: var(--gold)" : ""}">${r.best ? "★ " : ""}${esc(r.classes)} <span class="span">· ${esc(r.span)}</span></div>
        <div class="dim" style="font-size: 11.5px; margin-top: 2px">${esc(line2)}</div>${r.thenWay ? `<div class="dim" style="font-size: 11.5px; margin-top: 2px">Against your usual then: <span class="${wayClass(r.thenWay)}">${r.thenWay === "even" ? "even" : `${timeWords(Math.abs(r.thenMinutes))} ${r.thenWay}`}</span></div>` : ""}</div>
      <div class="amt">${amt}</div>
      <div class="num" style="text-align: right" title="${kp?.speed == null ? `No run in it had ${usualRuns()} earlier runs near its level to compare with` : `Kill speed against your usual at each place and level: ${esc((kp.word ?? "").toLowerCase())}`}">${kp?.speed == null ? '<span class="dim">·</span>' : `<span class="${kp.tone}">${fmt(kp.speed * 100, 0)}%</span>`}</div>
      <div style="min-width: 0">${classStrip(r)}<div class="rwords" title="${esc(r.words)}">${esc(r.words)}</div>${r.help ? `<div class="rwords" title="${esc(r.helpTitle)}"><span class="wait-key"></span>${esc(r.help)}</div>` : ""}</div>
      <span class="num" style="text-align: right">${fmt(r.t5, 0)}</span>
      <span class="num" style="text-align: right">${r.deaths || ""}</span>
    </div>${open ? classPanel(r) : ""}`;
}

/** An opened row: each trio's own line (the one picked is gold), and the race of that trio on the right. */
function classPanel(r) {
  const pick = relPick[r.key] ?? r.selected, t = r.lines[pick];
  const [lead, ...rest] = r.heading.split(": ");
  const way = (x) => x.tooShort ? `<span class="dim">too short to race</span>` : x.way == null ? "·"
    : `<span class="${wayClass(x.way)}">${x.way === "even" ? "even" : `${timeWords(x.aheadMinutes)} ${x.way}`}</span>`;
  const table = r.lines.map((x, i) => `<tr class="${i === pick ? "sel" : ""}${x.tooShort ? "" : " pick"}" data-trio="${i}">
      <td class="l">${esc(x.trio)}</td><td class="l">${esc(x.leveled)}</td><td class="num">${x.from}→${x.to}</td><td class="num">${fmt(x.hours)} h</td>
      <td class="num">${x.levelsPerHour == null ? "·" : fmt(x.levelsPerHour, 1)}</td><td class="l">${way(x)}</td><td class="num">${xpPct(xpOf(x.rank))}</td></tr>`).join("");
  const race = !t ? "" : t.tooShort
    ? `<div class="h2">${esc(t.trio)}'s race</div><div class="verdict dim">too short to race</div>`
    : `<div class="h2">${esc(t.trio)}'s race from ${t.from} to ${t.to}, at your ${xpWords(xpOf(t.rank))}</div>
      <div class="verdict ${t.way == null ? "dim" : wayClass(t.way)}">${t.way == null ? "no usual at these levels yet" : t.way === "even" ? "even with your usual" : `${timeWords(t.aheadMinutes)} ${t.way} of your usual`}</div>
      <div style="font-size: 12.5px; color: var(--soft); margin: 4px 0 6px">${fmt(t.raceHours ?? t.hours)} h from ${t.from} to ${t.to}.${t.usualHours != null ? ` Your usual at these levels and difficulties: ${fmt(t.usualHours)} h.` : ""}</div>
      <div class="chart" id="relRowChart"></div>
      <div class="legend" style="margin-top: 4px"><span><i style="background: var(--gold)"></i>You</span>${t.usual.length > 1 ? `<span><i style="background: var(--blue)"></i>Your usual at the same difficulties</span>` : ""}</div>`;
  return `<div class="panel" id="relPanel" data-for="${esc(r.key)}"><div class="words"><b>${esc(lead)}</b>: ${esc(rest.join(": "))}${r.inPlan ? ` <button class="link" data-go="campaign">In your plan →</button>` : ""}
      <table class="st"><thead><tr><th class="l">Trio</th><th class="l">Leveled</th><th>Levels</th><th>Active</th><th>Levels/h</th><th class="l">Against your usual</th><th>XP to level</th></tr></thead><tbody>${table}</tbody></table>
      <div class="dim" style="margin-top: 6px">Each trio is raced on its own, from the level it started. Click one to race it.</div></div>
    <div>${race}</div></div>`;
}

/** A reincarnation between rows: an event, not a row. */
const classEvent = e => `<div class="evt"><span class="dia">◆</span><b>Reincarnated</b> ${esc(e.race)}, ${esc(e.classes)} to 1 · ${esc(dt(e.at).split(",")[0])}</div>`;

/** Every row as the engine ordered it: Newest with the reincarnations between, or Fastest with the part-way rows under their own heading. */
function classRows(h) {
  if (!h.rows.length) return `<div class="empty">Your relevels show here once a class gains a level with /log on.</div>`;
  const byKey = Object.fromEntries(h.rows.map(r => [r.key, r]));
  let body = "", parted = false;
  if (relSort === "new") {
    let before = false;   // the first relevel from before the patch brings its divider: each below it raced the relevels before it
    body = h.newest.map(e => {
      const head = e.row && byKey[e.row].beforePatch && !before ? (before = true, `<div class="divh">Before the ${esc(h.patchWords)} patch: each relevel below raced the relevels before it</div>`) : "";
      return head + (e.row ? classRow(byKey[e.row]) : classEvent(e.event));
    }).join("");
  }
  else body = h.fastest.map(k => { const r = byKey[k], head = r.group === 2 && !parted ? (parted = true, `<div class="divh">Part-way</div>`) : ""; return head + classRow(r); }).join("");
  const seen = new Set();
  h.rows.forEach(r => r.strip.forEach(p => p.lanes.forEach(l => l.stretches.forEach(s => relevelStops({ route: s.route, levelFrom: s.from, level: s.to }, s.to).forEach(x => seen.add(x.open ? "open world" : placeName(x.name)))))));
  const legend = [...seen].sort((a, b) => (a === "open world") - (b === "open world")).map(p =>
    `<span><i style="background: ${p === "open world" ? OPEN_HUE : placeHue(p)}; width: 10px; height: 10px"></i>${esc(p === "open world" ? "Open world" : p)}</span>`).join("");
  return `<div id="relRows">
    <div class="relrow cls head"><span>Classes</span><span style="text-align: right">Active</span><span style="text-align: right" title="Kills a minute against your usual at the same place and level, over the runs that had ${usualRuns()} earlier ones to compare with">Kill speed</span>${levelTicks("level ")}<span style="text-align: right">Major-eq</span><span style="text-align: right">Deaths</span></div>
    ${body}
    <div class="legend" style="margin-top: 12px">${legend}<span><i style="width: 18px; height: 10px; background: repeating-linear-gradient(135deg, #8d959e 0 6px, #8d959eb0 6px 9px)"></i>striped = D0 to D3</span></div>
    <p class="note">Each bar runs from level 1 to the cap, so the same levels line up down the column. Classes that leveled together share a row; each class has its own bar until the level where they leveled in one trio. Click a row to open its trios.</p></div>`;
}

/** Opens a row in Newest, scrolled into view (Home's "In History →"). */
function openRelevelRow(key) {
  relOpen = key; relSort = "new"; store.set("relSort", relSort);
  show("relevels"); renderRelevels();
  document.querySelector(`[data-relrow="${CSS.escape(key)}"]`)?.scrollIntoView({ block: "center" });
}

/**
 * A lane's label that doesn't fit its lane gives up its trio and keeps its classes (the label before " · "). A lane that ends the row and is still too short has its classes
 * after its end, where the bar isn't, and the full words in its title.
 */
function fitLabels() {
  document.querySelectorAll("#relevelsBody .lab.in").forEach(el => {
    if (el.scrollWidth <= el.clientWidth + 1) return;
    el.textContent = el.dataset.full.split(" · ")[0];
    if (el.scrollWidth <= el.clientWidth + 1 || el.dataset.after == null) return;
    const strip = el.parentElement.getBoundingClientRect().width, left = strip * parseFloat(el.dataset.after) / 100 + 6;
    el.style.maxWidth = ""; el.classList.replace("in", "after"); el.style.left = `${left}px`;
  });
}

function drawRelevels() {
  const host = $("#relevelChart");
  if (!host || page !== "relevels" || !data?.reinc) return;
  const act = activeJourney(), lr = levelRaceOf();
  if (lr) drawGhost(host, { ...levelRaceChart(lr), height: 320 });
  else drawGhost(host, { race: data.reinc.journeyRaces.all, you: act?.curve, proj: act?.projection, height: 320 });
  fitLabels();
  // The opened row's race: the picked trio's own leveling from where it started, beside your usual at those levels (today's chart until the race by levels).
  const rowHost = $("#relRowChart"), h = data.reinc.classHistory, r = h?.rows.find(x => x.key === relOpen);
  const t = r?.lines[relPick[relOpen] ?? r.selected];
  if (rowHost && t && !t.tooShort) {
    const maxHours = Math.max(0, ...t.curve.map(p => p.hours), ...t.usual.map(p => p.hours)); // layout
    drawGhost(rowHost, { race: { rows: [], band: { lo: [], hi: [], med: [] }, maxHours }, you: t.curve, usual: t.usual, height: 230 });
  }
}

function toggleClassRow(key) {
  relOpen = relOpen === key ? null : key;
  renderRelevels();
}

$("#relevelsBody")?.addEventListener("click", e => {
  const pick = e.target.closest("tr[data-trio]");
  if (pick) {   // a trio's line: race it, unless it is too short to race
    const key = pick.closest("[data-for]")?.dataset.for, i = +pick.dataset.trio, t = data.reinc.classHistory?.rows.find(x => x.key === key)?.lines[i];
    if (t && !t.tooShort) { relPick[key] = i; renderRelevels(); }
    return;
  }
  const row = e.target.closest("[data-relrow]");
  if (row && !e.target.closest("button, a")) { toggleClassRow(row.dataset.relrow); return; }
  const b = e.target.closest("[data-rel]");
  if (!b) return;
  const v = b.dataset.v;
  if (b.dataset.rel === "view") store.set("relView", relView = v);
  if (b.dataset.rel === "axis") store.set("relAxis", relAxis = v);
  if (b.dataset.rel === "sort") store.set("relSort", relSort = v);
  renderRelevels();
});
$("#relevelsBody")?.addEventListener("keydown", e => {
  const row = e.target.closest?.("[data-relrow]");
  if (row && e.target === row && (e.key === "Enter" || e.key === " ")) { e.preventDefault(); toggleClassRow(row.dataset.relrow); }
});

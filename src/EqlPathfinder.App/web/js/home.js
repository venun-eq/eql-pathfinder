"use strict";
// ---------------------------------------------------------------- home
// Home answers the one question for what you're doing. Releveling: am I on pace? (the race, as a ghost against your best).
// At the cap and crawling: is this a good farm? At the cap otherwise: what's next? Auto picks from the log and says so; at
// the cap you can flip it, and the pick holds until auto changes its mind.

let homeModeNow = "between";
// Label for an open relevel that is not currently active.
const PARKED = "Parked";
/** The player's pick at the cap ("between" = Next relevel). Kept while the app runs and Home stays at the cap: every start opens on Farming. */
let homePick = null;
/** What Home shows ("relevel", "leveling", "swapped", "farming" or "between") and what auto picked. The engine picks (reinc.homeNow). */
function homeMode(r) {
  const auto = r.homeNow?.mode ?? "leveling";
  if (auto === "farming") return { mode: homePick === "between" ? "between" : "farming", auto };
  return { mode: auto === "nolevel" ? "swapped" : auto === "newloadout" || auto === "classes" ? "loadout" : auto, auto };
}
const modeSwitch = (mode, auto) => `<div style="text-align: right; flex: none">
    <div class="seggroup" role="group" aria-label="Home shows">${[["between", relWords() ? "Next reincarnation" : "Next relevel"], ["farming", "Farming"]].map(([v, label]) =>
      `<button data-home-mode="${v}" class="${mode === v ? "on" : ""}" aria-pressed="${mode === v}">${label}</button>`).join("")}</div>
    <div class="dim" style="font-size: 11.5px; margin-top: 6px">${mode !== auto ? "Your pick · auto says farming" : `Auto: you're at ${cap()}`}</div>
  </div>`;
// ---------------------------------------------------------------- what a relevel is, and what it is compared with
// Inferred from where the relevel was played: `reinc.homeKind` names the relevel's dominant difficulty
// (current relevel once it has crawl hours, else latest finished) and whether it counts motes.
// Home compares only with relevels of the same kind; Ask handles explicit goal selection.
const homeKind = () => data?.reinc?.homeKind ?? null;
/** The farmed difficulties were just changed in Settings and the new verdicts haven't come: the pages show theirs faded. */
const goalWaiting = () => farmWaiting;
const staleIf = on => on ? " stale" : "";
/** What Home compares a relevel with: the relevel's own kind. */
const kindOf = act => homeKind()?.mostly ?? act?.mostly ?? null;
const mostlyWord = k => k === "mixed" ? "mixed" : `mostly ${k}`;
/** "at D4", "on a mixed relevel": for "your best at D4". */
const atWord = k => k === "mixed" ? "on a mixed relevel" : `at ${k}`;
/** Why nothing compares: no finished relevel is of this kind. */
const noneLike = (k, n) => `none of your ${plural(n, "relevel")} was ${mostlyWord(k)}`;
/** The one dim line that says what Home counts and why: Ask's route counts motes when the relevel is farmed, else it is fastest. */
function kindLine() {
  if (data?.route) return fromHereLine(null) ?? `<div class="dim" style="font-size: 11.5px; margin-top: 4px">Your route: ${esc(data.route.name)} · <button class="link" data-go="ask" data-ask-q="level">Change →</button></div>`;   // the beta: the route in force, whatever the last relevel was
  if (routesOn()) return "";   // no route to name: Home draws no "Counting motes: mostly D4"
  const k = homeKind();
  if (!k) return `<div class="dim" style="font-size: 11.5px; margin-top: 4px">Ask's route is the fastest: no relevel of yours to go by yet.</div>`;
  const w = mostlyWord(k.mostly), what = k.source === "now" ? `this relevel is ${w}` : `your last relevel, ${esc(k.trio)}, was ${w}`;
  return `<div class="dim${staleIf(farmWaiting)}" style="font-size: 11.5px; margin-top: 4px">${k.farmed
    ? `Counting motes: ${what}${k.mostly === "mixed" ? ", most of it at a difficulty you farm" : ", a difficulty you farm"}. <button class="link" data-go="ask" data-ask-q="level" data-ask-pick="fast">Ask it another way →</button>`
    : `Fastest: ${what}. <button class="link" data-go="ask" data-ask-q="level" data-ask-pick="motes">Ask it another way →</button>`}</div>`;
}
$("#homeHero").addEventListener("click", e => {
  const b = e.target.closest("[data-home-mode]");
  if (!b || !data?.reinc) return;
  homePick = b.dataset.homeMode === "between" ? "between" : null;
  renderHome();
});

/** The journey of a relevel row the engine lists (Home's now or a parked row); none for one not played yet. */
const journeyOf = (r, p) => p.journeyIndex != null ? r.journeys[p.journeyIndex] ?? null : null;
/** The level a relevel is at, whole: a curve's level has a fraction in it. */
const levelOf = (r, p) => { const j = journeyOf(r, p); return j ? j.level : p.level; };
/** The open relevels that aren't on now, under the trio: trio and race, level, and the hours to go. */
function parkedBlock(r, label) {
  if (relWords()) return parkedByClass(r);
  const js = r.homeNow?.parked ?? [];
  if (!js.length) return "";
  const shown = js.slice(0, 3), more = js.length - shown.length;
  return `<div style="margin-top: 12px"><div class="lbl">${label ?? PARKED + " relevel" + (js.length > 1 ? "s" : "")}</div>
    <div class="parked">${shown.map(p => { const j = journeyOf(r, p); return `<span><b style="font-weight: 600">${esc(p.trio)}</b> <span class="muted">${esc(p.race ?? "")}</span></span>
      <span class="num muted">${levelOf(r, p)} / ${cap()}</span>
      ${j?.etaHours != null ? `<span class="num gold" style="white-space: nowrap">≈ ${timeWords(j.etaHours * 60)} ${etaWords(j)}${infoTip("estimate")}</span>` : !j || j.crawls === 0 ? `<span class="dim">not played yet</span>` : "<span></span>"}`; }).join("")}</div>
    ${more > 0 ? `<button class="link" data-go="relevels" style="margin-top: 4px">+ ${more} more in History → Relevels</button>` : ""}</div>`;
}

/** The classes below the cap that aren't on the loadout, each with where it last leveled: no hours to go, a trio that swapped away won't resume (relevel-words). */
function parkedByClass(r) {
  const w = r.relevelWords, js = w?.below ?? [];
  if (!js.length) return "";
  const known = !["swapped", "nolevel", "newloadout", "classes"].includes(r.homeNow.mode) && !!w?.trioKnown;   // a farming card that says "Classes not known yet" is unknown too
  const when = b => !b.lastTrio ? "not leveled since it reincarnated" : `last leveled on ${esc(b.lastTrio)}${b.daysAgo != null ? `, ${agoWords(b.daysAgo)}` : ""}`;
  return `<div style="margin-top: 12px"><div class="lbl">${known ? PARKED : `Below ${cap()}`}</div>
    <div class="parked">${js.map(b => `<span><b style="font-weight: 600">${esc(b.class)}</b></span><span class="num muted">${b.level} / ${cap()}</span><span class="dim">${when(b)}</span>`).join("")}</div></div>`;
}
/** "today", "yesterday", "3 days ago": the engine's whole days since a class last leveled. */
function agoWords(days) {
  return days === 0 ? "today" : days === 1 ? "yesterday" : `${days} days ago`;
}
/** The page data an answer to "Is it at 3/3?" was given on: the chip fades until the next one comes (rule 9). */
let homeAsked = null;
/** The trio on now's helping line and, under the penalty it settles, the one question (docs/specs/relevel-words.md). */
function homeRankLines(w) {
  const a = w.ask, help = w.now?.helping;
  return `${help ? `<div class="dim" style="margin-top: 6px; font-size: 12.5px">${esc(help)}</div>` : ""}${a ? `<div class="inset" style="margin-top: 10px; max-width: 540px; padding: 8px 10px">
    <div>Is ${esc(a.class)} at 3/3? ${a.counted > 0 ? `Your log says ${esc(a.class)} is at ${a.counted}/3` : `Your log saw no reincarnation of ${esc(a.class)}`}, and it started after ${esc(a.class)} was first played.</div>
    <div class="row" style="gap: 8px; margin-top: 6px"><button class="btn sm" data-rank-answer="yes">Yes, 3/3</button><button class="btn sm" data-rank-answer="no">No, ${a.no}/3</button></div></div>` : ""}`;
}
$("#page-home").addEventListener("click", e => {
  const b = e.target.closest("[data-rank-answer]"), w = data?.reinc?.relevelWords;
  if (!b || !w?.ask) return;
  const a = w.ask;
  post("counts", { value: { [`class:${a.class}`]: b.dataset.rankAnswer === "yes" ? a.yes : a.no } });   // the engine's counts (Roster.Answer): the page works out none
  w.ask = null; w.approx = false; homeAsked = data;   // the "≈" goes at once; the engine's next answer settles the number
  renderHome();
});

/** What Where to level drew this time (whereCard sets it, renderHome clears it): the 1.0 card waits for a place. */
let homeWhere = null;

function renderHome() {
  renderHomeNotice();
  homeWhere = null;
  renderHomeShare();
  const r = data.reinc;
  if (!r) return;
  let { mode, auto } = homeMode(r);
  const act = activeJourney();
  if (auto !== "farming") homePick = null;
  // On a relevel not played yet there is no journey to draw: Leveling's card, headed with the relevel the engine lists.
  const unplayed = mode === "relevel" && !act ? r.homeNow.now : null;
  if (unplayed) mode = "leveling";
  homeModeNow = mode;
  $("#homeHero").innerHTML = mode === "relevel" ? relevelHero(r, act) : mode === "farming" ? farmingHero(r, auto)
    : mode === "between" ? betweenHero(r, auto) : mode === "swapped" ? swappedHero(r) : mode === "loadout" ? loadoutHero(r) : levelingHero(r, unplayed);
  $("#homeMain").innerHTML = mode === "relevel" ? raceCard(act) : mode === "farming" ? dropsCard() : relevelsCard();
  $("#homeSide").innerHTML = mode === "relevel" ? splitsCard(act) + placesCard(act) : mode === "farming" ? farmList(r, `Where to farm at ${cap()}`) + doneCard(r)
    : mode === "between" ? farmList(r, `Or farm at ${cap()}`) : "";
  // Farming is about this session: Up next and the roster wait for when you're done.
  const usual = mode !== "farming";
  $("#homeUpNextCard").hidden = $("#homeRosterCard").hidden = !usual;
  if (usual) { renderUpNext(r, act, mode !== "between" && mode !== "swapped" && mode !== "loadout"); renderHomeRoster(r, act); }
  drawRace();
  renderHomeRelease();   // after the hero: it shows only when the hero drew a place
}

// ---------------------------------------------------------------- releveling

function relevelHero(r, act) {
  const band = bandOn(r) ? r.bandHome : null, ahead0 = band ? bandRoute(band) : null;
  const fin = finishedJourneys(), legs = band ? ahead0.strip : r.home?.route?.legs ?? [], next = band ? legs.map(l => ({ zone: l.place + (l.token ? " ◆" : "") + stopTag(l), to: l.to })) : suggestedRoute();
  const kind = kindOf(act), wait = goalWaiting(), nFin = fin.length, rw = relWords() ? r.relevelWords : null;
  // The race is the engine's (reinc.journeyRaces.now): your best and typical at your level, and how far ahead you are.
  const race = data.reinc.journeyRaces.now, nw = race?.now, cmp = raceRows(race), lv = nw?.level ?? act.level;
  const bestAt = nw?.bestAt ?? null, typAt = nw?.typicalAt ?? null;
  const extra = [act.instanceHours > 0 ? `${timeWords(act.instanceHours * 60)} in other instances` : "", act.fieldHours > 0 ? `${timeWords(act.fieldHours * 60)} open world` : ""].filter(Boolean);
  // Am I on pace (docs/pace.md)? Kill speed is yours; hours against your best are re-figured for this trio's XP penalty.
  const kp = act.killPace, word = kp?.word, best = cmp[0];
  const top = (act.trio ?? "").split("/").map(k => r.classes?.find(c => c.key === k)).filter(Boolean).sort((a, b) => b.rank - a.rank)[0];
  const pastOld = newLv() && lv >= newLv().from;
  const xpChip = pastOld ? xpPastChip(act.trio, act.rank) : act.rank > 0 ? `<span class="chip xp" title="${xpTip(xpOf(act.rank))}${xpNewTip()} The most-reincarnated class of your trio sets it.${rw?.ask ? ` ${esc(rw.ask.class)}'s rank isn't known: your log started after ${esc(rw.ask.class)} was first played. Home asks.` : ""}">${rw ? xpApprox(xpOf(act.rank), rw.approx) : xpWords(xpOf(act.rank))}${top?.rank ? ` · ${esc(top.name)} ×${top.rank}` : ""}</span>` : "";
  const ahead = nw?.ahead ?? null, aheadWay = nw?.way ?? null;
  const aheadText = routesOn() || aheadWay == null ? "" : aheadWay === "even" ? "Even with your best"
    : `${timeWords(ahead * 60)} ${aheadWay === "ahead" ? "ahead of" : "behind"} your best ${atWord(kind)}`;
  const bestOwn = nw?.bestOwn ?? null;
  const sentence = routesOn() ? "" : best && bestOwn != null ? `Your best ${atWord(kind)}, ${esc(best.j.trio)}, reached ${Math.floor(lv)} after ${fmt(bestOwn)} h${best.f !== 1
    ? ` needing ${xpWords(xpOf(best.j.rank))}: about ${fmt(bestAt)} h at your ${xpWords(xpOf(act.rank))}` : ""}.${cmp.length > 1 && typAt != null ? ` Typical ${atWord(kind)}: ${fmt(typAt)} h.` : ""}`
    : nFin && kind ? `Nothing to race ${atWord(kind)} yet: ${noneLike(kind, nFin)}.` : "";
  const striped = relevelStops(act, lv).some(x => !x.open && x.d != null && x.d < 4);   // layout: the strip draws D0 to D3 striped
  if (band) {
    const facts = `${timeWords(act.activeHours * 60)} so far · ${plural(act.crawls, "crawl").replace(" ", "\u00a0")}${extra.length ? " + " + extra.map(x => x.replace(/(d) /g, "$1\u00a0")).join(" + ") : ""} · ${fmt(act.t5, 0)}\u00a0Major-eq${infoTip("t5eq")} · ${plural(act.deaths, "death").replace(" ", "\u00a0")}`;
    return whereCard({ played: true, pastOld, stops: relevelStops(act, lv), striped, lv, est: nw?.levelEstimated, chest: nw?.chestPercent, legs, first: ahead0.first, more: ahead0.more, hours: bandToGoCard(band, act), cap: band.toGo.noHoursFrom, wait, routeHtml: routeLine(act, band) + offRouteOffer(r, act),
      head: `${rw?.now?.helping ? `<div class="dim" style="margin-top: 6px; font-size: 12.5px">${esc(rw.now.helping)}</div>` : ""}${rw?.ask ? homeRankLines({ ask: rw.ask }) : ""}${parkedBlock(r)}`,
      label: rw ? esc(rw.now?.trio ?? act.trio) : trioSpaced(act.trio), chip: xpChip ? `<span class="${staleIf(homeAsked === data).trim()}">${xpChip}${infoTip("xp")}</span>` : "",
      thenHours: capFillThen(r.homeNow?.capFill) ? `<div class="dim nw" style="font-size: 12px; margin-top: 2px" title="${esc(capFillThenTip(r.homeNow.capFill, (act.trio ?? "").split("/")) + capThenTip(r.homeNow.capFill))}">${capFillThen(r.homeNow.capFill)}${capThenHours(r.homeNow.capFill)}</div>` : "" })
      + `<div class="wl-how"><div class="between" style="gap: 4px 12px; flex-wrap: wrap"><div class="lbl">How it's going</div><span class="sub num">${facts}</span></div>
      ${bandVerdict(band, act, wait)}</div>
      ${paceTiles(act, lv)}`;
  }
  return `
    <div class="between" style="align-items: flex-start">
      <div><div class="lbl">${rw ? `Leveling now · on ${esc(rw.now?.trio ?? act.trio)}` : `Leveling now · relevel ${r.homeNow?.now?.number ?? fin.length + 1}`}</div>
        <div class="trio">${rw?.now ? esc(rw.now.name) : `${trioSpaced(act.trio)} <span class="race">${esc(act.race ?? "")}</span>`}</div>
        ${rw?.now?.helping ? `<div class="dim" style="margin-top: 6px; font-size: 12.5px">${esc(rw.now.helping)}</div>` : ""}
        ${xpChip ? `<div class="${staleIf(homeAsked === data).trim()}" style="margin-top: 8px">${xpChip}${infoTip("xp")}</div>` : ""}
        ${rw?.ask ? homeRankLines({ ask: rw.ask }) : ""}
        ${parkedBlock(r)}
        ${band ? bandVerdict(band, act, wait) : bestAt != null || sentence ? `<div class="${staleIf(wait).trim()}"><div class="row" style="gap: 10px; margin-top: 12px; align-items: center; flex-wrap: wrap">
          ${word ? `<span class="chip ${kp.tone}" style="font-size: 13px" title="Kill speed this relevel against your usual at the same places and levels">${word}</span>` : ""}
          ${aheadText ? `<span class="delta ${wayClass(aheadWay)}">${aheadText}</span>` : ""}</div>
          ${sentence ? `<div class="dim" style="font-size: 12px; margin-top: 4px; max-width: 620px; line-height: 1.45">${sentence}</div>` : ""}</div>` : ""}</div>
      <div style="text-align: right">
        <div class="big num">${act.level}<span style="font-size: 18px; color: var(--faint); font-weight: 500"> / ${cap()}</span></div>
        <div class="num muted" style="margin-top: 6px">${timeWords(act.activeHours * 60)} so far${band ? ` · ${bandToGo(band, act)}` : act.etaHours != null ? ` · <span style="white-space: nowrap"><b class="gold">≈ ${timeWords(act.etaHours * 60)} ${etaWords(act)}</b>${infoTip("estimate")}</span>` : ""}</div>
        ${!band && act.etaHours != null && act.etaTo != null && act.etaTo < cap() ? `<div class="dim" style="font-size: 12px; margin-top: 2px; white-space: nowrap">no hours yet for ${act.etaTo}–${cap()}</div>` : ""}
        ${capFillThen(r.homeNow?.capFill) ? `<div class="dim nw" style="font-size: 12px; margin-top: 2px" title="${esc(capFillThenTip(r.homeNow.capFill, (act.trio ?? "").split("/")) + capThenTip(r.homeNow.capFill))}">${capFillThen(r.homeNow.capFill)}${capThenHours(r.homeNow.capFill)}</div>` : ""}
      </div>
    </div>
    <div class="rstrip${staleIf(wait)}" style="margin-top: 16px">${relevelStops(act, lv).map(x => stopSeg(x, { mode: "level" })).join("")}${askSegs(legs, { dashed: true })}${band ? "" : gapSegs(r.home?.route?.gaps)}
      <div class="rhere" style="left: calc(${pct(lv)}% - 1px)" title="level ${fmt(lv, 1)}"></div></div>
    ${levelTicks()}
    <div class="between" style="margin-top: 8px; gap: 8px 12px; align-items: flex-start; flex-wrap: wrap">
      <span class="sub num" style="flex: 1 1 100%">${next.length ? `Next: ${esc(next[0].zone)}${next[0].to < cap() ? " until " + next[0].to : ""}${next[1] ? ", then " + esc(next[1].zone) : ""} · ` : ""}${plural(act.crawls, "crawl").replace(" ", "\u00a0")}${extra.length ? " + " + extra.map(x => x.replace(/(d) /g, "$1\u00a0")).join(" + ") : ""} · ${fmt(act.t5, 0)}\u00a0Major-eq${infoTip("t5eq")} · ${plural(act.deaths, "death").replace(" ", "\u00a0")}${act.etaNote && !band ? " · " + esc(act.etaNote) : ""}</span>
      <div style="text-align: right; flex: none; margin-left: auto">
        ${next.length ? `<div class="dim${staleIf(wait)}" style="font-size: 12px">${band ? routeLegend(legs, striped) : `dashed = Ask's route from here${striped ? " · striped = D0 to D3" : ""}${infoTip("likeforlike")}`}</div>` : ""}</div>
    </div>
    ${band ? routeLine(act, band) : kindLine()}
    ${paceTiles(act, lv)}`;
}

/** You and the place, like for like (docs/pace.md): this relevel's kill speed, and what the place you're in gives a kill. */
function paceTiles(act, lv) {
  const kp = act.killPace, ks = kp?.speed, counted = kp?.runs ?? 0;
  const others = finishedJourneys().map(j => j.killPace?.speed).filter(x => x != null);
  const range = others.length > 1 ? ` Your other ${others.length} relevels: ${fmt(Math.min(...others) * 100, 0)}% to ${fmt(Math.max(...others) * 100, 0)}%.`
    : others.length ? ` Your other relevel: ${fmt(others[0] * 100, 0)}%.` : "";
  const speed = ks == null
    ? `<div class="pbig dim">${bandOn(data.reinc) ? "Not enough runs yet" : "No usual yet"}</div><div class="psub">None of this relevel's runs has ${usualRuns()} earlier ones near its level, at its place, to compare with.</div>`
    : `<div class="pbig num ${kp.tone}">${fmt(ks * 100, 0)}% <span class="pk">of your usual</span></div>
       <div class="psub">Over the ${plural(counted, "run")} with ${usualRuns()}+ earlier ones near their level to compare with.${range}</div>`;
  // The place: the crawl going now, else the latest one this relevel.
  const s = data.snapshot, live = s?.current && s.current.state !== "finished" && s.pace?.run ? s : null, last = journeyVisits(act)[0];
  const xp = live ? live.pace.run.xp : last?.xpVerdict;
  const place = live ? live.pace.place : last?.placeVerdict ? { kind: last.placeVerdict, better: last.betterPlace } : null;
  const zone = live ? zoneWords(live.current.baseZone, live.current.difficulty, live.current.openWorld) : last ? zoneWords(last.baseZone, last.difficulty, last.openWorld) : "";
  // A finished crawl was judged at the level it started at, not at today's (you may have dinged since).
  const at = `at ${Math.floor(live || last?.levelStart == null ? lv : last.levelStart)}`;
  // Farming and grouped visits are judged in Major-eq/h against the player's usual there.
  const fv = live ? (live.pace.farm && ["farming", "grouped"].includes(live.pace.kind) ? { ...live.pace.farm, kind: live.pace.kind } : null)
    : last && ["farming", "grouped"].includes(last.kind) && last.farmVerdict ? { verdict: last.farmVerdict, pct: last.farmPct, usual: last.farmUsual, t5PerHour: last.t5PerHour, basis: last.farmBasis, levels: last.farmLevels, kind: last.kind } : null;
  const [head, text] = fv
    ? [`${farmChip(fv, fv.kind === "grouped")} ${esc(zone)}`,
       fv.t5PerHour == null ? `Too short for a rate yet: the rate starts at ${rateFromKills()} kills, or when the crawl is finished.`
         : fv.usual ? `${fmt(fv.t5PerHour, 0)} Major-eq/h here, your usual ${fmt(fv.usual, 0)} at ${esc(zone)} (${esc(fv.basis ?? "visits like this one")}).`
         : `${fmt(fv.t5PerHour, 0)} Major-eq/h here. Under ${usualRuns()} visits like this one at ${esc(zone)}${fv.levels ? ", " + fv.levels : ""} to say what is usual.`]
    : place
    ? [`<span class="chip amber">${place.kind === "fading" ? "Fading · " : ""}${esc(place.better)} levels faster</span> ${esc(zone)}`,
       `${esc(place.better)} ${live ? "is" : "was"} clearly faster at the same difficulty ${at}${place.betterLevelsPerHour ? `: ${fmt(place.betterLevelsPerHour)} levels/h against ${fmt(place.levelsPerHour)} here` : ""}${live ? "" : ", by your crawls before it"}.`]
    : xp === "low" ? [`<span class="chip warn">Low</span> ${esc(zone)} ${at}`, "Less XP per kill than this place gives at your level: mobs may be conning low, or a group is splitting it."]
    : xp ? [`<span class="chip good">Normal</span> ${esc(zone)} ${at}`, `What this place gives a kill at your level${act.rank > 0 ? `, as a share of your bigger bar (${xpWords(xpOf(act.rank))}: mobs give the same XP)` : ""}. Every place gives about 8% less a level, so a falling number alone is no problem.`]
    : [`<span class="chip">No usual yet</span> ${esc(zone)}`, `Under ${usualRuns()} runs here to say what it gives at your level.`];
  return `<div class="ptiles${staleIf(goalWaiting())}">
      <div class="ptile"><div class="lbl">Kill speed · you${infoTip("killSpeed")}</div>${speed}</div>
      <div class="ptile"><div class="lbl">${fv ? "Major-eq/h · the place" : `XP per kill · the place${infoTip("xpPerKill")}`}</div><div style="font-size: 15px; font-weight: 650; margin-top: 8px">${head}</div>
        <div class="psub">${text} <button class="link" data-go="ask" data-ask-q="level">${bandOn(data.reinc) ? "Your route" : "Ask's route"} →</button></div></div>
    </div>`;
}

/** A farming or grouped verdict as a chip: Major-eq an hour against your usual (a visit's, or a whole stop's). `levels` comes from the engine (FarmPace.Levels), below the cap only. */
function farmChip(f, grouped, named = false) {
  const pre = grouped ? "Grouped · " : "", pct = fmt(Math.abs(f.pct ?? 0) * 100, 0);
  return f.verdict === "more" ? `<span class="chip good">${pre}${pct}% more Major-eq/h</span>` : f.verdict === "less" ? `<span class="chip warn">${pre}${pct}% less Major-eq/h</span>`
    : f.verdict === "usual" ? `<span class="chip good">${pre}Usual Major-eq/h</span>`
    : f.verdict === "early" ? `<span class="chip" title="No rate yet: a finished crawl, or ${rateFromKills()} kills">${pre}Too short to judge yet</span>`
    : `<span class="chip" title="Under ${usualRuns()} visits like this one here${f.levels ? " at " + f.levels : ""}">${pre}${named ? "No usual Major-eq/h yet" : "No usual yet"}</span>`;
}

/** This relevel place by place: whether a stop's slower levels were you (kill speed) or the place (docs/pace.md). */
function placesCard(act) {
  const vis = journeyVisits(act).slice().reverse(), legs = [];
  for (const v of vis) {
    const last = legs[legs.length - 1];
    if (last && last.zone === v.baseZone && last.diff === v.difficulty) last.runs.push(v); else legs.push({ zone: v.baseZone, diff: v.difficulty, runs: [v] });
  }
  if (!legs.length) return "";
  const rows = legs.map(l => {
    const name = zoneShort(l.zone, null) + ` D${l.diff}`;
    const first = l.runs[0], end = l.runs[l.runs.length - 1];
    const kp = l.runs.find(v => v.stopPace)?.stopPace, ks = kp?.speed, pl = l.runs.find(v => v.placeVerdict), slow = l.runs.filter(v => v.pace === "slow").length;
    // Judge by play type: farming/grouped in Major-eq/h, raids by boss kill, everything else as leveling.
    // The engine judges the whole stop (its Major-eq over its active hours) against the same usual, not its first visit.
    const farm = l.runs.find(v => v.stopFarm)?.stopFarm, raid = l.runs.every(v => v.kind === "raid");
    const motes = farm?.t5PerHour;   // the engine's one rate over the stop; null under the rule
    const boss = l.runs.find(v => v.boss)?.boss;
    // Below the cap in the beta, a farmed or grouped row is judged by levels/h too (rule 19): the leveling chip above its Major-eq/h one.
    const lv = !raid && farm && levelsToo() && l.runs.some(v => v.leveled);
    const lvKp = lv ? l.runs.find(v => v.stopLevelPace)?.stopLevelPace : null, lvPl = lv ? l.runs.find(v => v.leveled?.place)?.leveled : null;
    const lvSlow = lv ? l.runs.find(v => v.stopLevelPace)?.stopLevelSlow ?? 0 : 0;   // the engine's count of slow runs, 0 when the stop's pace is under 15% slow
    const lvChip = !lv ? "" : lvPl ? `<span class="chip amber" title="${esc(lvPl.better ?? "")} levels faster than this place at the same difficulty, by your crawls before this one">${lvPl.place === "fading" ? "Fading · " : ""}${esc(lvPl.better ?? "Another place")} levels faster</span>`
      : lvKp?.speed != null ? `<span class="chip ${lvKp.tone}">${lvKp.word}</span>` : `<span class="chip" title="Under ${usualRuns()} earlier runs near these levels, at this place and difficulty">No usual levels/h yet</span>`;
    // With no usual or rate for either, one chip: the Major-eq/h one says which.
    const bothNone = lv && !lvPl && lvKp?.speed == null && !["more", "less", "usual"].includes(farm.verdict);
    const grouped = l.runs.some(v => v.kind === "grouped"), farmPart = farm ? farmChip(farm, grouped, lv && !bothNone) : "";
    const chip = lv ? (bothNone ? farmChip(farm, false) : `<div class="chipcol">${lvChip}${farmPart}</div>`) : raid ? (boss ? `<span class="chip good">${esc(boss)} killed</span>` : `<span class="chip dim">No boss kill</span>`)
      : farm ? farmPart
      : pl ? `<span class="chip amber" title="${esc(pl.betterPlace ?? "")} levels faster than this place at the same difficulty, by your crawls before this one">${pl.placeVerdict === "fading" ? "Fading · " : ""}${esc(pl.betterPlace ?? "Another place")} levels faster</span>`
      : ks != null ? `<span class="chip ${kp.tone}">${kp.word}</span>` : `<span class="chip" title="Under ${usualRuns()} earlier runs near these levels, at this place and difficulty">No usual yet</span>`;
    const lvhNum = [first.levelsPerHour, ...(l.runs.length > 1 ? [end.levelsPerHour] : [])];
    const lvh = (lvhNum.every(x => x == null) && (!farm || motes == null)) ? `Too short for a rate yet`
      : [lvhNum.some(x => x != null) ? `${lvhNum.map(x => x == null ? "—" : fmt(x)).join(" → ")} levels/h` : null, farm && motes != null ? `${fmt(motes, 0)} Major-eq/h` : null].filter(Boolean).join(" · ");
    const note = pl && !farm ? `${lvh}. ${esc(pl.betterPlace)} levels faster at this difficulty.` : slow && ks != null && ks >= 0.85 ? `${lvh}. ${plural(slow, "run")} slow on kills.` : lvh;
    const noteLv = lvPl ? `${lvh}. ${esc(lvPl.better)} levels faster at this difficulty.` : lvSlow ? `${lvh}. ${plural(lvSlow, "run")} slow on kills.` : lvh;
    return `<div class="legrow"><div style="min-width: 0"><div>${esc(name)} <span class="dim num">${first.levelStart ?? ""}–${end.levelEnd ?? end.levelStart ?? ""}</span></div>
      <div class="dim num" style="font-size: 11.5px; margin-top: 2px">${lv ? noteLv : note}</div></div>${chip}</div>`;
  }).join("");
  return `<section class="card${staleIf(goalWaiting())}" style="padding: 16px 18px" aria-label="This relevel, place by place">
    <div class="h">This relevel, place by place</div>
    <div class="dim" style="font-size: 11.5px; margin-top: 2px; line-height: 1.45">Levels/h falls about 4–7% a level everywhere. ${levelsToo() ? "Each row says if it was you or the place; at difficulties you farm, it judges Major-eq/h too." : "Farmed difficulties are judged in Major-eq an hour; the rest say when it was you, or the place."}</div>
    ${rows}
  </section>`;
}

function raceCard(act) {
  if (bandOn(data.reinc)) return bandRaceCard(act);
  const kind = kindOf(act), race = data.reinc.journeyRaces.now, cmp = raceRows(race), best = cmp[0], nFin = finishedJourneys().length;
  const refigured = race?.refigured;
  return `<section class="card${staleIf(goalWaiting())}" style="padding: 16px 20px 12px" aria-label="The race">
    <div class="between"><div class="h">The race${kind ? " " + atWord(kind) : ""}${act.rank > 0 && refigured ? `, all at your ${xpWords(xpOf(act.rank))}` : ""}</div><button class="link" data-go="relevels">All relevels →</button></div>
    <div class="legend" style="margin-top: 10px">
      <span><i style="background: var(--gold)"></i>You · dashed = projected</span>
      ${best ? `<span><i style="background: var(--blue)"></i>Your best${routesOn() ? "" : " " + atWord(kind)}: ${esc(best.j.trio)} ${fmt(best.hours)} h</span>` : nFin && kind && !routesOn() ? `<span class="dim">No ${kind === "mixed" ? "mixed relevel" : "relevel"} of yours ${kind === "mixed" ? "" : "mostly "}${kind === "mixed" ? "" : atWord(kind) + " "}to race yet</span>` : ""}
      ${cmp.length > 1 ? `<span><i style="background: #3b4552; height: 10px"></i>Middle half of your ${plural(cmp.length, "relevel")}${routesOn() ? "" : " " + atWord(kind)}</span>` : ""}
      ${routesOn() ? "" : gapLegend(race, kind === "mixed" ? "your mixed best" : `your ${kind} best`)}
    </div>
    <div class="chart" id="raceChart"></div>
    ${refigured ? `<div class="dim" style="font-size: 11.5px; margin-top: 4px">Your ${routesOn() ? "" : (kind === "mixed" ? "mixed" : kind) + " "}relevels are re-figured for this trio's ${xpWords(xpOf(act.rank))}. History → Relevels has their hours as played.</div>` : ""}
  </section>`;
}

/** Splits against your best: reached levels from your curve, later ones from the projection (≈). */
function splitsCard(act) {
  if (bandOn(data.reinc)) return bandSplits(act);
  const kind = kindOf(act), race = data.reinc.journeyRaces.now, best = raceRows(race)[0], nw = race?.now;
  if (!best || !nw || routesOn()) return "";   // a verdict against your best: with routes on, the band's splits are the verdict
  const lv = nw.level, rows = [];
  const row = (label, you, b, delta, way, opts = {}) => `<div class="splitmini${opts.now ? " now" : ""}">
      <span style="${opts.now ? "color: var(--gold); font-weight: 650" : "color: var(--soft)"}">${label}</span>
      <span class="num" style="text-align: right; ${opts.projected ? "color: var(--muted)" : "color: var(--gold); font-weight: 600"}">${you == null ? "·" : (opts.projected ? "≈ " : "") + fmt(you)}</span>
      <span class="num" style="text-align: right; color: #8fb8f5">${b == null ? "·" : fmt(b)}</span>
      <span class="num ${delta != null ? wayClass(way) : ""}" style="text-align: right${opts.projected ? "; opacity: .75" : ""}">${delta != null ? wayWords(way, delta * 60) : ""}</span>
    </div>`;
  let nowDone = false;
  for (const s of nw.splits) {
    if (!nowDone && s.level > lv) { rows.push(row(`now ${Math.floor(lv)}`, act.activeHours, nw.bestAt, nw.ahead == null ? null : -nw.ahead, nw.way, { now: true })); nowDone = true; }
    rows.push(row(String(s.level), s.you, s.best, s.delta, s.way, { projected: s.projected }));
  }
  return `<section class="card${staleIf(goalWaiting())}" style="padding: 16px 18px" aria-label="Splits against your best">
    <div class="h">Splits against your best ${atWord(kind)}</div>
    <div class="dim" style="font-size: 11.5px; margin-top: 2px">Active hours to reach each level · best ${atWord(kind)} is ${esc(best.j.trio)} (${fmt(best.j.activeHours)}\u00a0h as played · ${fmt(best.j.t5, 0)}\u00a0Major-eq)</div>
    <div class="splitmini head"><span>Level</span><span style="text-align: right">You</span><span style="text-align: right">Best</span><span style="text-align: right">+/−</span></div>
    ${rows.join("")}
    <div class="dim" style="font-size: 11.5px; margin-top: 8px; line-height: 1.45">Past your level, "You" is the projection: the dashed line on the race.</div>
  </section>`;
}

// ---------------------------------------------------------------- at the cap, between relevels
function betweenHero(r, auto) {
  // The next relevel is your campaign's next run. No hours for it: how long a trio takes isn't knowable before you play it.
  const top = campNext();
  // The next run's XP, Ask's route at it and the relevel to beat at it are the engine's (reinc.journeyRaces.next).
  const next = r.journeyRaces.next, nextXp = next.xp;
  const beta = data.settings?.routes && data.route, route = beta ? data.route : r.home?.route, legs = (beta ? route.strip : route?.legs) ?? [];   // the beta: the route answer (docs/specs/route-one-answer.md)
  const kind = homeKind()?.mostly ?? null, wait = staleIf(goalWaiting()), nFin = finishedJourneys().length;
  const pb = raceRows(next.race)[0];
  const lb = data.settings?.routes ? r.levelRaceBetween : null, bb = lb?.best;   // the beta's: the engine's best relevel and typical by levels (relevel-race-by-levels)
  const nothing = !legs.length || !nFin || !kind ? "" : `Nothing to beat ${atWord(kind)} yet: ${noneLike(kind, nFin)}.`;
  const bestBeat = beta && bb && legs.length ? `To beat: <b style="color: var(--text)">${timeWords(bb.hoursAsPlayed * 60)}</b> (${esc(bb.trio)}, its 1→${cap()} the way your route goes)${bb.refigured ? `, which is <b style="color: var(--text)">≈ ${timeWords(bb.hours * 60)}</b> at this trio's ${xpWords(nextXp)}` : ""}${infoTip("raceByLevels")}` : "";
  const typicalBeat = beta && lb?.hours != null && legs.length ? `Typical 1→${cap()} the way your route goes: <b style="color: var(--text)">≈ ${timeWords(lb.hours * 60)}</b>, from ${plural(lb.relevels, "relevel")} at the levels each covered${infoTip("raceByLevels")}` : "";
  const toBeat = routesOn() ? bestBeat || typicalBeat : lb ? bestBeat || typicalBeat || nothing : !legs.length || !nFin || !kind ? "" : pb
    ? `To beat: <b style="color: var(--text)">${fmt(pb.j.activeHours)} h · ${fmt(pb.j.t5, 0)} Major-eq</b> (${esc(pb.j.trio)}, ${mostlyWord(pb.j.mostly)})${Math.abs(pb.f - 1) > 0.001 ? `, which is <b style="color: var(--text)">≈ ${fmt(pb.hours)} h</b> at this trio's ${xpWords(nextXp)}` : ""}`
    : nothing;
  const gapNote = route?.gaps?.length ? ` for ${route.to - route.from - route.gaps.length} of ${route.to - route.from} levels` : "";
  const firsts = top ? r.classes.filter(c => c.rank === 0 && top.classes.includes(c.key)) : [];
  const never = r.classes.filter(c => c.rank === 0);
  // With no reincarnation in the log and no counts set, the ranks are a guess: say so, and offer Roster's counts.
  const guess = ranksUnconfirmed(r), names = firsts.map(c => esc(c.name)).join(" and ");
  const why = !firsts.length ? "" : guess ? `First for ${names} if you haven't reincarnated before. `
    : never.length === 1 ? `${esc(firsts[0].name)} is your last class for Completionist. ` : `First reincarnation for ${names}. `;
  return `
    <div class="between" style="align-items: flex-start">
      <div><div class="lbl">At ${cap()} · between relevels</div>
        <div class="trio">${r.currentTrio ? trioSpaced(r.currentTrio) + ` <span class="race">${esc(data.snapshot?.race ?? "")}</span>` : "Loadout not known yet"}</div>
        ${capFillLine(r.homeNow?.capFill)}
        ${parkedBlock(r)}</div>
      ${modeSwitch("between", auto)}
    </div>
    <div class="divider"></div>
    ${top ? `
    <div class="between" style="align-items: flex-end; gap: 20px">
      <div style="min-width: 0">
        <div class="lbl gold">${relWords() ? `Up next · reincarnation ${r.relevelWords.plan.made + 1} of ${r.relevelWords.plan.of} in your plan` : `Up next · ${guess ? `run ${top.n}` : `relevel ${r.homeNow.nextNumber}`} of ${top.of} in your campaign`}</div>
        <div style="font-size: 22px; font-weight: 700; margin-top: 4px">${esc(top.classes.join(" / "))} <span class="race">${esc(top.race)}</span></div>
        <div class="muted" style="margin-top: 5px; line-height: 1.45">${why}From your ${relWords() ? "plan" : "campaign"}.</div>
      </div>
      <div style="text-align: right; flex: none">
        <div class="big num gold" title="${xpTip(nextXp)}${xpNewTip()}">+${relWords() && r.relevelWords.nextUnsure ? "≈" : ""}${fmt((nextXp - 1) * 100, 0)}%</div>
        <div class="dim num" style="margin-top: 6px; font-size: 12px">XP to level, ${guess ? "if it's your first" : `rank ${top.rankAfter}${relWords() && r.relevelWords.nextUnsure && r.relevelWords.nextAltRank ? `, or ${r.relevelWords.nextAltRank} if ${esc(r.relevelWords.nextUnsure)} is 3/3` : ""}`}${infoTip("xp")}</div>
      </div>
    </div>` : `<div class="muted">Pick the passive ranks you're after and ${relWords() ? "your plan" : "Campaign"} lays out every reincarnation toward them. <button class="link" data-go="campaign">Plan it →</button></div>`}
    ${guess ? countsNudge(r, "", "margin: 16px 0 0") : ""}
    <div style="margin-top: 16px">
      <div class="between" style="margin-bottom: 6px; gap: 6px 14px; flex-wrap: wrap; align-items: center">
        <span class="row" style="gap: 10px; flex-wrap: wrap; align-items: center"><span class="lbl">Ask's route</span>
          ${legs.length ? `<span class="num${wait}">≈ <b>${timeWords(next.routeMinutes)}</b>${gapNote} · ${fmt(next.routeT5, 0)} Major-eq${infoTip("t5eq")}${kind && !routesOn() ? ` · ${mostlyWord(kind)}${infoTip("likeforlike")}` : ""}</span>`
            : `<span class="muted">Ask has no route to ${cap()} yet.</span>`}</span>
        ${legs.length ? `<span class="dim" style="font-size: 11.5px">hover a stop for its time</span>` : ""}</div>
      ${legs.length ? `<div class="rstrip${wait}">${askSegs(legs, { minutes: next.legMinutes })}${gapSegs(route.gaps)}</div>${levelTicks()}` : ""}${kindLine()}</div>
    <div class="row" style="gap: 14px; margin-top: 10px; flex-wrap: wrap">
      ${toBeat ? `<span class="muted${wait}">${toBeat}</span>` : ""}
      <span style="flex: 1"></span>
      ${top ? `<button class="link" data-go="campaign">Your ${relWords() ? "plan" : "campaign"} →</button>` : ""}
    </div>`;
}

/**
 * Your relevels, one bar each as long as its active hours, coloured by where they went: the comparable best and the latest
 * few. Comparable = mostly the same difficulty as Ask's route; non-comparable runs render faded, in hours as played.
 */
function relevelsCard() {
  const fin = finishedJourneys();
  if (!fin.length) return "";
  const past0 = homeModeNow === "leveling" && data.reinc.homeNow?.now?.pastCap != null;
  const kind = past0 || routesOn() ? null : homeKind()?.mostly ?? null, own = data.reinc.journeyRaces.own, cmp = past0 ? [] : raceRows(own), best = cmp[0];
  const typical = own.typicalPlayedHours;
  const byEnd = fin.slice().sort((a, b) => new Date(b.end) - new Date(a.end));
  const shown = [...(best ? [best.j] : []), ...byEnd.filter(j => j !== best?.j).slice(0, 5)];
  const maxMin = Math.max(...shown.map(j => j.activeHours * 60), 1);
  const rbb = routesOn() ? data.reinc.levelRaceBetween?.best : null;   // the engine's best 1→50 the way your route goes
  const head = past0 ?`<span class="muted">Levels 1–${data.reinc.homeNow.now.pastCap}</span>` : routesOn() ? (rbb ? `<span class="muted num">Best 1→${cap()} the way your route goes: <b style="color: var(--text)">≈ ${fmt(rbb.hours)} h</b> (${esc(rbb.trio)})</span>` : "") : !kind ? `<span class="muted">Ask has no route to compare with yet</span>`
    : best ? `<span class="muted num">${kind === "mixed" ? "Mixed" : "Mostly " + kind}, like Ask's route: best <b style="color: var(--text)">${fmt(best.j.activeHours)} h</b>${cmp.length >= 2 ? ` · typical <b style="color: var(--text)">${fmt(typical)} h</b>` : ""}</span>`
    : `<span class="muted">None ${mostlyWord(kind)} like Ask's route yet</span>`;
  return `<section class="card${staleIf(goalWaiting())}" style="padding: 16px 20px 14px" aria-label="Your relevels">
    <div class="between" style="gap: 14px; flex-wrap: wrap">
      <div class="row" style="gap: 16px; align-items: baseline; flex-wrap: wrap"><div class="h">Your relevels</div>${head}</div>
      <button class="link" data-go="relevels">All ${fin.length > shown.length ? plural(fin.length, "relevel") : "relevels"} →</button>
    </div>
    <div class="dim" style="font-size: 11.5px; margin-top: 3px">One bar per relevel, as long as its active hours, coloured by where the hours went.${kind ? ` Faded: ${kind === "mixed" ? "mostly at one difficulty" : "mostly at another difficulty"}, so not compared.` : ""}${fin.length > shown.length ? (best ? " Your best and the latest five." : " Your latest five.") : ""}</div>
    <div style="margin-top: 12px; display: flex; flex-direction: column; gap: 7px">
      ${shown.map(j => `<div class="timebar${kind && j.mostly !== kind ? " other" : ""}">
        <span style="font-weight: 600; font-size: 12.5px; color: ${j === best?.j ? "var(--gold)" : "var(--text2)"}">${j === best?.j ? "★ " : ""}${esc(j.trio)}</span>
        <div class="rstrip">${relevelStops(j).map(x => stopSeg(x, { mode: "time", maxMin })).join("")}</div>
        <span class="dim" style="font-size: 11.5px">${routesOn() ? "" : mostlyWord(j.mostly ?? "mixed")}</span>
        <span class="num muted" style="text-align: right; font-size: 11.5px">${fmt(j.t5, 0)} Major-eq</span>
        <span class="num" style="text-align: right">${fmt(j.activeHours)} h</span></div>`).join("")}
    </div>
  </section>`;
}

/** Farms at the cap: yours since the patch, then the players who share (since the patch, else all time). */
function farmList(r, title) {
  const a = r.home?.farm, mine = (a?.rows ?? []).slice(0, 3);
  const since = !!a?.community?.length, pool = (since ? a.community : a?.communityAllTime ?? []).slice(0, mine.length ? 3 : 5);
  const max = Math.max(...[...mine, ...pool].map(x => x.t5PerHour || 0), 1);
  const patch = farmPatch();
  const item = (x, first) => `<div>
      <div class="between" style="gap: 8px"><span>${esc(x.place)}</span><span class="num"><b>${fmt(x.t5PerHour)}</b> <span class="dim" style="font-size: 11.5px">${plural(x.crawls, "crawl")}</span></span></div>
      <div class="bar" style="margin-top: 4px"><i style="width: ${(x.t5PerHour / max * 100).toFixed(1)}%; background: ${first ? "var(--gold)" : "var(--gray)"}"></i></div></div>`;
  const players = pool.length ? Math.max(...pool.map(x => x.players || 0)) : 0;
  return `<section class="card" style="padding: 16px 18px" aria-label="${esc(title)}">
    <div class="between"><div class="h">${esc(title)}</div><button class="link" data-go="ask" data-ask-q="farm">Every farm at ${cap()} →</button></div>
    ${mine.length ? `<div class="dim" style="font-size: 11.5px; margin-top: 10px">Yours, since the ${esc(patch)} patch</div>
      <div style="margin-top: 6px; display: flex; flex-direction: column; gap: 9px">${mine.map((x, i) => item(x, i === 0)).join("")}</div>`
      : `<div class="muted" style="margin-top: 6px; line-height: 1.45">${a?.crawls
        ? `Too little at ${cap()} since the ${esc(patch)} patch to rank a place yet. A place ranks at ${plural(a.minCrawls, "crawl")} and ${fmt(a.minHours * 60, 0)} min.`
        : `You haven't farmed at ${cap()} since the ${esc(patch)} patch.`}</div>`}
    ${pool.length ? `<div class="dim" style="font-size: 11.5px; margin-top: 12px">Players who share, ${since ? "since the patch" : "all time"} (${plural(players, "player")})</div>
      <div style="margin-top: 6px; display: flex; flex-direction: column; gap: 9px">${pool.map((x, i) => item(x, !mine.length && i === 0)).join("")}</div>` : ""}
    <div class="dim" style="font-size: 11.5px; margin-top: 9px">Major-eq an hour in crawls${infoTip("t5eq")}</div>
  </section>`;
}

// ---------------------------------------------------------------- at the cap, farming
function farmingHero(r, auto) {
  const s = data.snapshot?.session ?? {}, a = r.home?.farm, top = cap();
  const unknown = trioUnknown();   // the engine's trioNow, not the loadout's state, says there is no trio
  const classesChanged = unknown && (trioNow().classChanged || r.homeNow?.loadout?.state === "classes");
  const loadoutNew = unknown && !classesChanged && r.homeNow?.loadout?.state === "new";
  const place = s.zone ? zoneShort(s.zone, s.difficulty) : null, openHere = !!data.snapshot?.current?.openWorld && data.snapshot.current.state !== "finished";
  const here = place && !openHere ? [...(a?.community ?? []), ...(a?.communityAllTime ?? [])].find(x => x.place === place) : null;
  const usual = r.farm?.crawls ? r.farm.usual : null;
  // The engine says when the session has no rate (a finished crawl, or rateFromKills kills): until then it shows what's in so far.
  const early = !!s.early, rate = s.visits && !early ? s.t5PerHourCrawl : null;
    const max = Math.max(rate ?? 0, here?.t5PerHour ?? 0, usual ?? 0, 1);
  const cmpRow = (what, v, note, color, attrs = "") => `<div${attrs}>
      <div class="between" style="gap: 10px"><span>${what}</span><span class="num"><b>${v == null ? "—" : fmt(v)}</b> <span class="dim" style="font-size: 11.5px">${note}</span></span></div>
      <div class="bar" style="margin-top: 4px"><i style="width: ${v == null ? 0 : (v / max * 100).toFixed(1)}%; background: ${color}"></i></div></div>`;
  return `
    <div class="between" style="align-items: flex-start">
      <div><div class="lbl">Farming at ${top}${place ? " · " + esc(place) + (openHere ? " (open world)" : "") : ""}</div>
        <div class="trio">${!unknown && (data.snapshot?.trio || r.currentTrio) ? trioSpaced(data.snapshot?.trio || r.currentTrio) + ` <span class="race">${esc(data.snapshot?.race ?? "")}</span>`
          : classesChanged ? `Classes not known yet${data.snapshot?.race ? ` <span class="race">${esc(data.snapshot.race)}</span>` : ""}` : "Loadout not known yet"}</div>
        ${classesChanged ? `<div class="muted" style="font-size: 12.5px; margin-top: 4px">You changed a class on loadout ${slotNo(r)}. Type /who in game and Home follows the new trio.</div>` : ""}
        ${loadoutNew ? `<div class="muted" style="font-size: 12.5px; margin-top: 4px">Pathfinder hasn't met loadout ${slotNo(r)}. Type /who in game and Home follows it.</div>` : ""}
        ${unknown && !classesChanged && !loadoutNew ? `<div class="muted" style="font-size: 12.5px; margin-top: 4px">Type /who in game and Home follows your trio.</div>` : ""}
        ${heldLine()}
        ${capFillLine(r.homeNow?.capFill)}
        ${parkedBlock(r)}</div>
      ${modeSwitch("farming", auto)}
    </div>
    ${capStrip(r.homeNow?.capFill)}
    <div class="divider"></div>
    ${s.visits ? `
    <div style="display: grid; grid-template-columns: 200px minmax(0, 1fr); gap: 28px; align-items: center">
      ${early ? `<div><div class="num gold" style="font-size: 42px; font-weight: 700; line-height: 1">${fmt(s.t5, 0)}</div>
        <div class="muted" style="margin-top: 6px">Major-eq so far this session${infoTip("t5eq")}</div>
        <div class="dim" style="font-size: 11.5px; margin-top: 2px">${timeWords(s.crawlMinutes)} in crawls. The rate starts at ${s.rateFromKills} kills, or when a crawl is finished.</div></div>`
      : `<div><div class="num gold" style="font-size: 42px; font-weight: 700; line-height: 1">${fmt(rate)}</div>
        <div class="muted" style="margin-top: 6px">Major-eq an hour this session, in crawls${infoTip("t5eq")}</div>
        <div class="dim" style="font-size: 11.5px; margin-top: 2px">${fmt(s.t5PerHourWall)} counting time between crawls</div></div>`}
      <div style="display: flex; flex-direction: column; gap: 10px">
        ${cmpRow("This session", rate, early ? `${plural(s.visits, "crawl")}, too soon to say` : plural(s.visits, "crawl"), "var(--gold)")}
        ${cmpRow("Players who share, here", here?.t5PerHour ?? null, here ? `${plural(here.crawls, "crawl")}, ${plural(here.players, "player")}` : "not enough shared yet", "var(--gray)")}
        ${cmpRow(`Your typical farm at ${top} since the patch`, usual, usual == null ? (!farmCounted().length ? "no difficulty farmed" : r.farm?.unrated > 0 ? `${plural(r.farm.unrated, "crawl")} at ${farmWords(farmCounted())}, no rate yet` : `no ${farmWords(farmCounted(), "or")} crawls yet`) : `${plural(r.farm.crawls, "crawl")}, ${farmWords(farmCounted())}`, "var(--gray)", ` id="homeTypicalFarm" class="${staleIf(farmWaiting).trim()}"`)}
      </div>
    </div>
    <div class="chips" style="margin-top: 16px">
      <span class="chip num">${plural(s.visits, "crawl")}</span><span class="chip num">${timeWords(s.crawlMinutes)} in crawls · ${timeWords(s.wallMinutes)} in all</span>
      <span class="chip num">${fmt(s.t5, 0)} Major-eq · ${fmt(s.moteT5, 0)} from motes</span><span class="chip num">${plural(s.kills, "kill")}</span>
      <span class="chip num${s.highTierDrops ? " gold" : ""}">${plural(s.highTierDrops, "drop")} above Major</span>
      ${s.capBar > 0 ? `<span class="chip num" title="Kept for ${top + 1} ${r.capNotOwned ? `if you buy ${r.capNotOwned}` : "when the cap rises"}, unless this trio reincarnates first.">${s.capEstimated || trioBest() ? "≈ " : ""}+${s.capBar < 0.5 ? "<1" : fmt(s.capBar, 0)}% of ${top}'s bar</span>` : ""}
    </div>` : `<div class="muted">No crawl yet this session. Where to farm is on the right.</div>`}`;
}

function dropsCard() {
  const d = (data.snapshot?.sessionHighTier ?? []).slice().sort((a, b) => new Date(b.time) - new Date(a.time));
  const big = new Set(["Superior", "Grand", "Ascendant", "Infinite"]);
  return `<section class="card" style="padding: 16px 20px" aria-label="Drops above Major this session">
    <div class="between"><div class="h">Drops above Major this session</div><button class="link" data-go="loot">All loot →</button></div>
    ${d.length ? `<div style="margin-top: 8px">${d.slice(0, 12).map(x => `<div class="droprow">
        <span class="dim num">${hm(x.time)}</span>
        <span style="font-weight: 600${big.has(String(x.tier)) ? "; color: var(--gold)" : ""}">${esc(x.tier)} ${esc(String(x.kind).toLowerCase())}${x.count > 1 ? " ×" + x.count : ""}</span>
        <span class="muted">${esc(x.source ?? "")}</span></div>`).join("")}</div>`
      : `<div class="empty" style="padding: 20px">None yet this session.</div>`}
  </section>`;
}

function doneCard(r) {
  const s = data.snapshot?.session ?? {}, cn = campNext(), nFin = finishedJourneys().length, kind = homeKind()?.mostly ?? null;
  const cmp = raceRows(data.reinc.journeyRaces.own);
  const line = (text, go, label) => `<div class="between" style="gap: 10px; margin-top: 8px"><span class="muted">${text}</span><button class="link" data-go="${go}">${label} →</button></div>`;
  return `<section class="card" style="padding: 16px 18px 14px" aria-label="When you're done">
    <div class="h">When you're done</div>
    ${line(`${fmt(s.t5 ?? 0, 0)} Major-eq this session`, "upgrade", "Upgrades")}
    ${cn ? line(`Next ${relWords() ? "reincarnation" : "relevel"}: ${esc(cn.classes.join(" / "))} ${esc(cn.race)}`, "campaign", relWords() ? "Your plan" : "Campaign") : line(relWords() ? "No plan yet" : "No campaign yet", "campaign", "Plan it")}
    ${nFin ? line(!kind || routesOn() ? `Relevels: ${nFin} done` : cmp.length ? `Relevels: best ${atWord(kind)} ${fmt(cmp[0].j.activeHours)} h, ${nFin} done` : `Relevels: ${nFin} done, none ${mostlyWord(kind)} like Ask's route`, "relevels", "History") : ""}
  </section>`;
}

// ---------------------------------------------------------------- below the cap, no relevel going
// First time leveling, or levels the log can't tie to a reincarnation: where to go from here.
/** Below the cap with the loadout not known and a relevel open, or no level seen at all: Home says so and asks for a /who. */
function swappedHero(r) {
  const none = r.homeNow.mode === "nolevel", lvl = r.homeNow.level, jumped = !!r.currentTrio;   // a trio the engine can't name (log start) is not a level that jumped
  return `<div class="between" style="align-items: flex-start; gap: 20px">
      <div style="min-width: 0"><div class="lbl">${none || !jumped ? "Your character" : "Swapped loadouts"}</div>
        <div class="trio">Type /who in game</div>
        <div class="muted" style="margin-top: 8px; max-width: 620px; line-height: 1.45">${none ? "Pathfinder hasn't seen your level in this log yet. /who shows your level, classes and race, and Home follows it from there."
          : !jumped ? "Pathfinder can't tell which trio you're on. Type /who in game and Home follows your trio."
          : `Your level changed to ${lvl} without a ding, so you're on another loadout. The log names it at your next /who, and Home follows it from there.`}</div>${heldLine()}</div>
      ${none ? "" : `<div style="text-align: right; flex: none"><div class="big num">${lvl}<span style="font-size: 18px; color: var(--faint); font-weight: 500"> / ${cap()}</span></div>
        <div class="num muted" style="margin-top: 6px">loadout not known yet</div></div>`}
    </div>
    ${parkedBlock(r, "Open relevels")}`;
}

/** The slot the player sees in the game's loadout window (the engine's number, 1 to 9). */
const slotNo = r => r.homeNow?.loadout?.slot ?? "";
/** Below the cap on a loadout the app hasn't met (or whose classes changed): the same card as Swapped, asking for one /who. */
function loadoutHero(r) {
  const classes = r.homeNow.mode === "classes", lvl = r.homeNow.level, race = data.snapshot?.race, slot = slotNo(r);
  return `<div class="between" style="align-items: flex-start; gap: 20px">
      <div style="min-width: 0"><div class="lbl">${classes ? "Classes changed" : "New loadout"}</div>
        <div class="trio">Type /who in game${classes ? "" : " once"}</div>
        <div class="muted" style="margin-top: 8px; max-width: 620px; line-height: 1.45">${classes
          ? `You changed a class on loadout ${slot}. One /who names the new trio, and Pathfinder remembers it from then on.`
          : `Pathfinder hasn't met loadout ${slot}, the one you're on, yet. One /who names its classes, race and level, and Pathfinder remembers them from then on, even after you swap loadouts.`}</div>${heldLine()}</div>
      ${lvl != null ? `<div style="text-align: right; flex: none"><div class="big num">${lvl}<span style="font-size: 18px; color: var(--faint); font-weight: 500"> / ${cap()}</span></div>
        <div class="num muted" style="margin-top: 6px">${classes ? `${race ? esc(race) + " · " : ""}classes not known yet` : "loadout not known yet"}</div></div>` : ""}
    </div>
    ${parkedBlock(r, "Open relevels")}`;
}

/**
 * Kunark day one (docs/specs/kunark-day-one-pace.md): the 50 → 55 card's words and strip, all the engine's (homeNow.leveling): the hours and
 * levels an hour since the old cap, the levels with no usual, and the places played on a strip from the old cap to the cap.
 */
function pastCapPace(r, relevel, lvl, nw) {
  const lv = r.homeNow?.leveling, old = relevel.pastCap, top = cap(), togo = relevel.toGo, since = lv?.from ?? old;
  const none = lv?.noUsualFrom != null ? { a: lv.noUsualFrom, b: lv.noUsualTo } : null;
  const arriving = lv && nw?.hours != null && none && none.a > lvl;
  const nowrap = html => `<span style="white-space: nowrap">${html}</span>`;
  const covered = nw?.hours != null && !none;   // the route's hours reach the cap: nothing is missing, so no (i)
  const toGo = `<div class="num muted" style="margin-top: 6px">${lv ? nowrap(`${timeWords(lv.activeHours * 60)} since ${since}`) + " · " : ""}${nowrap(arriving
    ? `<b class="gold">≈ ${timeWords(nw.hours * 60)} to ${none.a}</b> · no hours yet for ${none.a}–${none.b}${infoTip("pastCapToGo")}`
    : `<b class="gold">${togo} level${togo === 1 ? "" : "s"} to go</b>${covered ? "" : infoTip("pastCapToGo")}`)}</div>`;
  if (!lv) return { toGo, lines: "", strip: null, arriving };   // nothing played past the old cap: today's strip and hours line
  const rate = lv.levelsPerHour;
  const lines = `<div class="num" style="font-size: 22px; font-weight: 700; color: var(--gray); margin-top: 12px">${rate != null ? `${fmt(rate)} levels/h since ${since}`
    : `<span class="dim" style="font-size: 14px; font-weight: 500">Levels/h once a crawl past ${since} is done or ${rateFromKills() ?? "enough"} kills in</span>`}</div>
    ${none ? `<div class="dim" style="font-size: 12px; margin-top: 4px">No usual at ${none.a}–${none.b} yet: your play and players who share fill it in.</div>` : ""}`;
  const at = l => ((l - old) / (top - old) * 100).toFixed(2);
  const stops = relevelStops({ route: lv.legs, levelFrom: lv.from, level: lvl }, lvl);
  const gapAt = none ? at(Math.max(none.a, lvl)) : null;
  const gap = none ? `<div class="rseg gapseg" style="left: calc(${gapAt}% + 1px); width: calc(${(100 - gapAt).toFixed(2)}% - 2px)" title="No numbers at ${none.a}–${none.b} yet.">${none.a}–${none.b}: no numbers yet</div>` : "";
  const ticks = Array.from({ length: top - old + 1 }, (_, i) => old + i);
  const ahead = arriving && nw.strip?.length ? askSegs(nw.strip, { dashed: true, base: old }) : "";
  const strip = `<div class="rstrip" style="margin-top: 16px">${stops.map(x => stopSeg(x, { mode: "level", base: old })).join("")}${ahead}${gap}
      <div class="rhere" style="left: calc(${at(lvl)}% - 1px)" title="level ${lvl}"></div></div>
    <div class="rticks">${ticks.map((l, i) => `<span class="num" style="${i === 0 ? "left: 0" : i === ticks.length - 1 ? "right: 0" : `left: ${at(l)}%; transform: translateX(-50%)`}">${l}</span>`).join("")}</div>`;
  return { toGo, lines, strip, arriving };
}

/** `relevel`: the open relevel on now that has no crawl yet (the engine's row), so the card says which one it is. */
function levelingHero(r, relevel = null) {
  const nw = r.now, lvl = nw?.level ?? (relevel ? relevel.level : r.currentLevel ?? 1), route = r.home?.route, legs = nw ? [] : route?.legs ?? [], next = suggestedRoute(), nl = newLv();   // the beta reads the route answer (reinc.now): no Ask ribbon
  const noRoute = nl && lvl >= nl.from && !next.length;
  const pc = relevel?.pastCap != null ? pastCapPace(r, relevel, lvl, nw) : null;   // Kunark day one: the play past the old cap (the engine's leveling)
  // A relevel not played yet has no journey to take the penalty from: the trio's top class sets it, at every level.
  const top = relevel ? (relevel.trio ?? "").split("/").map(k => r.classes?.find(c => c.key === k)).filter(Boolean).sort((a, b) => b.rank - a.rank)[0] : null;
  const chip = nl && lvl >= nl.from ? xpPastChip(r.currentTrio, r.trioRank)
    : relevel && top?.rank > 0 ? `<span class="chip xp" title="${xpTip(xpOf(top.rank))}${xpNewTip()} The most-reincarnated class of your trio sets it.">${xpWords(xpOf(top.rank))} · ${esc(top.name)} ×${top.rank}</span>` : "";
  if (relevel && !pc && nw && data.settings?.routes && lvl < cap() && !noRoute) {   // the beta's card from the route answer, with no "How it's going": nothing is played (rule 2)
    const legs = nw.strip ?? [], has = legs.length > 0;
    return whereCard({ lv: nw.place?.level ?? lvl, est: nw.place?.estimated, chest: nw.place?.chestPercent, legs, first: nw.first, more: nw.more, hours: has && nw.hours != null ? `<span style="white-space: nowrap"><b class="gold">≈ ${timeWords(nw.hours * 60)} to ${nw.reachesTo ?? cap()}</b>${infoTip("bandToGo")}</span>` : "", cap: nw.reachesTo < cap() ? nw.reachesTo : null, wait: goalWaiting(),
      routeHtml: has ? nowRouteLine() : "", head: parkedBlock(r), label: r.currentTrio ? trioSpaced(r.currentTrio) : "Your character",
      chip: chip ? `<span>${chip}${infoTip("xp")}</span>` : "", thenHours: "" });
  }
  return `
    <div class="between" style="align-items: flex-start">
      <div><div class="lbl">${relevel?.pastCap != null ? `Leveling now · ${relevel.pastCap} → ${cap()}` : relevel ? (relWords() ? `Reincarnated · ${data.reinc.relevelWords.plan.made} of ${data.reinc.relevelWords.plan.of} in your plan` : `Leveling now · relevel ${relevel.number}`) : "Leveling"}</div>
        <div class="trio">${r.currentTrio ? trioSpaced(r.currentTrio) : "Your character"}${relevel?.race ? ` <span class="race">${esc(relevel.race)}</span>` : ""}</div>
        ${chip ? `<div style="margin-top: 8px">${chip}${infoTip("xp")}</div>` : ""}
        ${pc?.lines ?? ""}
        ${parkedBlock(r)}</div>
      <div style="text-align: right">
        <div class="big num">${lvl}<span style="font-size: 18px; color: var(--faint); font-weight: 500"> / ${cap()}</span></div>
        ${pc ? pc.toGo : relevel ? `<div class="num muted" style="margin-top: 6px">${relWords() ? "no XP yet" : "not played yet"}</div>` : ""}
        ${nw?.hours != null && !pc?.arriving ? `<div class="num muted" style="margin-top: 6px"><b class="gold">≈ ${timeWords(nw.hours * 60)} to ${nw.reachesTo ?? cap()}</b> on your route${nw.reachesTo < cap() ? `<div class="dim" style="font-size: 12px; margin-top: 2px; white-space: nowrap">no hours yet for ${nw.reachesTo}–${cap()}</div>` : ""}</div>` : ""}
        ${!pc && legs.length ? `<div class="num muted${staleIf(goalWaiting())}" style="margin-top: 6px"><b class="gold">≈ ${timeWords(route.minutes)} to ${cap()}</b> by Ask's route${route.gaps?.length ? `, for ${route.to - route.from - route.gaps.length} of ${route.to - route.from} levels` : ""}</div>` : ""}
      </div>
    </div>
    ${pc?.strip || (nw?.strip.length ? `<div class="rstrip" style="margin-top: 16px">${askSegs(nw.strip, { dashed: true })}<div class="rhere" style="left: calc(${pct(lvl)}% - 1px)" title="level ${lvl}"></div></div>${levelTicks()}`
      : legs.length ? `<div class="rstrip${staleIf(goalWaiting())}" style="margin-top: 16px">${askSegs(legs, { dashed: true })}${gapSegs(route.gaps)}<div class="rhere" style="left: calc(${pct(lvl)}% - 1px)" title="level ${lvl}"></div></div>${levelTicks()}` : "")}
    <div class="between" style="margin-top: 8px">
      <span class="sub">${next.length ? `Next: ${esc(next[0].zone)}${next[0].to < cap() ? " until " + next[0].to : ""}${next[1] ? ", then " + esc(next[1].zone) : ""}.` : noRoute ? `${esc(noRouteHead())}: ${esc(noRouteSub(!!r.home?.community))}` : "Ask fills in a route once you've played a few places at these levels."}</span>
      <div style="text-align: right; flex: none; margin-left: auto">${nw?.strip.length ? `<div class="dim" style="font-size: 12px">${routeLegend(nw.strip)}</div>` : ""}<button class="link" data-go="ask" data-ask-q="level">Ask: where to level →</button></div>
    </div>
    ${noRoute ? "" : nw?.strip.length ? nowRouteLine() : kindLine()}`;
}

// ---------------------------------------------------------------- Where to level (beta; docs/specs/tonight-card.md)
/** A leg's place as the strip names it: the ◆ of a token place, and a try or a stranger says so. */
const legName = l => esc(l.place) + (l.token ? " ◆" : "") + (l.try ? " · a try" : l.know ? ` · ${esc(l.know)}` : "");
/**
 * Home's hero on the beta below the cap: the first place the route names, its "to" and hours, the hours to the cap, then the strip and the route line.
 * Every number is the engine's (the leg's hours and minutesPerLevel, the route's hours): this draws them and works none out.
 */
function whereCard(o) {
  const first = o.first ?? o.legs.slice(0, 2), l = first[0], second = first[1], more = o.more ?? Math.max(0, o.legs.length - 2), wait = staleIf(o.wait);
  const runs = l?.sourceLine != null;   // the beta's words in runs (docs/specs/stops-read-in-runs.md): the engine's counts, source line and minutes
  const left = runs ? l.runsLeft : null, mins = left ? left.minutes : l?.hours != null ? l.hours * 60 : null;   // the engine's runs left: its count, minutes and guess; no runs left (a hunt, per-level numbers) is the stop's own time
  const to = l ? (runs ? [runsWords(left?.low, left?.high, left?.guess), `to ${l.to}`].filter(Boolean).join(" · ") : l.run ? `one run at ${l.from}` : `to ${l.to}`) : "";
  const perLevel = !runs && l?.minutesPerLevel != null ? `About ${l.minutesPerLevel} min a level` : "";
  const thenCount = second?.sourceLine != null ? runsWords(second.runsLow, second.runsHigh, second.guess) : null;
  const then = second ? `then ${legName(second)}${second.sourceLine != null ? ` · ${[thenCount, `to ${second.to}`].filter(Boolean).join(" · ")}` : second.run ? `, one run at ${second.from}` : ` to ${second.to}`}${!runs && second.why?.short ? ` (${esc(second.why.short)})` : ""}${more ? `, and ${more} more ${more === 1 ? "place" : "places"}` : ""}` : "";
  const cap1 = t => t[0].toUpperCase() + t.slice(1), sub = t => t ? `<div class="sub${wait}" style="margin-top: 2px">${cap1(t)}</div>` : "";   // the engine's words start in lower case: a line capitalises its own start
  const reason = runs ? esc(l.sourceLine) : [perLevel, l?.why?.long ? esc(l.why.long) : ""].filter(Boolean).join(" · ");
  const nb = l?.nextBest?.line ? `<div class="sub${wait}" style="margin-top: 2px"><span style="color: var(--text)">Next best:</span> ${esc(l.nextBest.line)}</div>` : "";
  if (l && !o.pastOld) homeWhere = { played: !!o.played };   // past 50 the 1.0 card is not drawn
  const body = l ? `
    <div class="wl-row${wait}">
      <div class="wl-place"><span class="ellip">${legName(l)}</span> <span class="muted num">${runs && to ? " · " : ""}${to}${mins != null ? ` · ≈ ${timeWords(mins)}` : ""}</span></div>
      <div class="wl-hours num">${o.hours}${o.cap != null ? `<div class="dim" style="font-size: 12px; margin-top: 2px">no hours yet for ${o.cap}–${cap()}</div>` : ""}${o.thenHours}</div>
    </div>
    ${sub(reason)}${nb}${sub(then)}
    <div class="rstrip${wait}" style="margin-top: 14px">${(o.stops ?? []).map(x => stopSeg(x, { mode: "level" })).join("")}${askSegs(o.legs, { dashed: true })}<div class="rhere" style="left: calc(${pct(o.lv)}% - 1px)" title="${o.est || trioBest() ? "≈ " : ""}level ${fmt(Math.floor(o.lv * 10) / 10, 1)}"></div></div>
    ${levelTicks()}`
    : `<div class="wl-row"><div class="wl-place">No route yet at these levels</div></div>
    <div class="sub" style="margin-top: 4px">${data.settings?.routes && data.route?.noCrawls ? "Finish one crawl and the route counts from it." : "Ask fills one in once you or players who share have played a few places here."}</div>`;
  return `<div class="between" style="align-items: flex-start; gap: 4px 12px">
      <div class="lbl">Where to level · ${o.label} ${o.chip}</div>
      <div class="num"><span class="big"${o.est ? ` title="Counts ${o.chest > 0 ? `≈ ${o.chest}%` : "under 1%"} of level ${Math.floor(o.lv)} from the Reward Chest. The next ding gives its real size."` : ""}>${o.est || trioBest() ? `<span style="font-size: 16px; color: var(--faint); font-weight: 500">≈ </span>` : ""}${Number.isInteger(o.lv) ? o.lv : fmt(Math.floor(o.lv * 100) / 100, 2)}</span><span style="font-size: 16px; color: var(--faint); font-weight: 500"> / ${cap()}</span>
        ${trioBest() ? `<div class="dim" style="font-size: 12px; margin-top: 2px; text-align: right">${trioExact(false)}${trioInfo()}</div>` : ""}</div>
    </div>${o.head}${body}
    <div class="between" style="margin-top: 6px; gap: 4px 12px; flex-wrap: wrap; align-items: flex-start">
      <div>${o.legs.length ? `<div class="dim${wait}" style="font-size: 12px">${routeLegend(o.legs, o.striped)}</div>` : ""}${o.routeHtml}</div>
      <button class="link" data-go="ask" data-ask-q="level">Ask: where to level →</button></div>`;
}
/** The off-route offer, in the card under the route line (the banner above Home is gone): what was played off the route, and the engine's offer. */
function offRouteOffer(r, act) {
  const o = bandOn(r) && act ? r.bandHome.offRoute : null, key = act ? `offRoute:${act.trio}:${act.start}` : "";
  if (!o || store.get(key, "") === String(o.sinceLevel)) return "";
  const offer = o.offer === "mostMotes" ? "mostMotes" : "fastest";
  return `<div class="wl-off" data-key="${esc(key)}" data-level="${o.sinceLevel}"><span>You've played D${o.difficulty} since ${o.sinceLevel} (${timeWords(o.minutes)}, ${o.crawls} crawls).</span>
    <button class="btn sm primary" data-offroute="${offer}">${offer === "mostMotes" ? "Most motes from here" : "Fastest from here"}</button> <button class="btn sm" data-offroute="keep">Keep my route</button></div>`;
}
$("#homeHero").addEventListener("click", e => {
  const b = e.target.closest("[data-offroute]"), el = b?.closest(".wl-off");
  if (!b || !el) return;
  store.set(el.dataset.key, el.dataset.level);
  if (b.dataset.offroute !== "keep") post("setting", { key: "routeFromHere", value: b.dataset.offroute });   // saved by the engine for this relevel: Ask, Home and the overlay all follow it
  renderHome();
});

// ---------------------------------------------------------------- Up next and the roster
/** A stop's count in parentheses on Up next: runs left for the first stop, the stop's own count after it; a hunt or a place with no runs reads its minutes. */
function stopRunsWords(l, first) {
  const left = first ? l.runsLeft : null;
  return (first ? runsWords(left?.low, left?.high, left?.guess) : runsWords(l.runsLow, l.runsHigh, l.guess)) ?? `≈ ${timeWords(l.hours * 60)}`;
}
function renderUpNext(r, act, showIdea) {
  const steps = [], guess = ranksUnconfirmed(r);
  // One step for each open relevel, the one on now first: its route sentence; a parked one says so, once the loadout on now is known.
  const known = !["swapped", "nolevel", "newloadout", "classes"].includes(r.homeNow.mode);
  $("#homeUpNextCard [data-go=campaign]").textContent = relWords() ? "Your plan →" : "Campaign →";
  // The beta words the parked ones by class (Home's Parked list); here only the relevel on now is a step to finish.
  for (const p of [...(r.homeNow.now ? [r.homeNow.now] : []), ...(relWords() ? [] : r.homeNow.parked)]) {
    const j = journeyOf(r, p), isNow = p === r.homeNow.now;
    const band = isNow && bandOn(r) ? r.bandHome : null, route = band ? bandRoute(band) : null;
    const nx = band ? (route.first ?? route.strip).map((l, k) => ({ zone: l.place + (l.token ? " ◆" : "") + stopTag(l), to: l.to, inRuns: l.sourceLine != null ? stopRunsWords(l, k === 0) : null })) : isNow ? suggestedRoute() : [];
    const where = nx[0]?.inRuns != null ? ` Next: ${esc(nx[0].zone)} to ${nx[0].to} (${esc(nx[0].inRuns)})${nx[1] ? `, then ${esc(nx[1].zone)} to ${nx[1].to} (${esc(nx[1].inRuns)})` : ""}.` : nx.length ? ` Next: ${esc(nx[0].zone)}${nx[0].to < cap() ? " until " + nx[0].to : ""}${nx[1] ? ", then " + esc(nx[1].zone) : ""}.` : "";
    steps.push({ title: `Finish ${esc(p.trio)}${p.race ? " " + esc(p.race) : ""}`,
      text: `${levelOf(r, p)} → ${(band ? route.reachesTo : isNow && !j && r.now?.hours != null ? r.now.reachesTo : j?.etaHours != null && j.etaTo != null && j.etaTo < cap() ? j.etaTo : null) ?? cap()}${p.pastCap != null && !band && !(isNow && !j && r.now?.hours != null) ? `, ${p.toGo} level${p.toGo === 1 ? "" : "s"} to go` : ""}${band ? ` in ≈ ${activeWords(route.hours)} on your route` : isNow && !j && r.now?.hours != null ? ` in ≈ ${activeWords(r.now.hours)} on your route` : j?.etaHours != null ? ` in about ${activeWords(j.etaHours)}` : (!j || j.crawls === 0) && p.pastCap == null ? ", not played yet" : ""}.${where}${isNow || !known ? "" : " " + PARKED + "."}` });
  }
  const below = relWords() ? r.relevelWords.below : [];
  if (below.length) steps.push({ title: `${below.length} ${below.length === 1 ? "class" : "classes"} below ${cap()}`, text: `${below.map(b => `${esc(b.class)} ${b.level}`).join(" · ")}. Log in a trio with them and Home follows it.` });
  const never = r.classes.filter(c => c.rank === 0);
  const top = campNext();
  if (guess) {
    steps.push({
      title: `${never.length} classes left for Completionist if you haven't reincarnated before`,
      text: `Your log hasn't seen a reincarnation. <button class="link" data-set-counts>Set your counts</button> if you have.`,
      idea: showIdea ? top : null,
    });
  } else if (never.length) {
    steps.push({
      title: never.length === 1 ? `Reincarnate ${esc(never[0].name)}` : `${never.length} classes left for Completionist`,
      text: never.length === 1
        ? `The last class for Completionist. ${never[0].key} ${never[0].level != null ? `is at ${never[0].level} and ` : ""}has never reincarnated.`
        : `Completionist needs ${never.map(c => c.key).join(", ")}.`,
      idea: showIdea ? top : null,
    });
  } else if (r.classes.length) {
    const minRank = Math.min(...r.classes.map(c => c.rank));
    const behind = r.classes.filter(c => c.rank === minRank).map(c => c.key);
    steps.push({ title: `Every class has reincarnated ${minRank}×`, text: `Next Completionist rank: ${behind.join(", ")} ${behind.length === 1 ? "is" : "are"} at rank ${minRank}.`, idea: showIdea ? top : null });
  }
  const racesDone = r.races.filter(x => x.rank > 0).length;
  const ready = r.races.filter(x => x.rank === 0 && x.level >= cap()).map(x => x.name);
  steps.push(guess ? {
    title: "Races: none in your log yet",
    text: ready.length ? `At ${cap()} with none in your log: ${ready.join(", ")}.` : "A race needs max faction with its three city factions first.",
  } : {
    title: `Races: ${racesDone} of ${r.races.length}`,
    text: ready.length ? `At ${cap()} but never reincarnated: ${ready.join(", ")}.` : `${r.races.length - racesDone} not reincarnated yet. A race needs max faction with its three city factions first.`,
  });
  // Releveling or leveling, the hero has no room for it: the counts nudge leads this card instead.
  $("#upNext").innerHTML = (guess && showIdea ? countsNudge(r, "", "margin: 0 0 12px") : "") + steps.map((s, i) => `
    <div class="step"><span class="badge">${i + 1}</span><div>
      <div style="font-weight: 600">${s.title}</div>
      <div class="muted" style="margin-top: 3px">${s.text}</div>
      ${s.idea ? `<div class="row" style="margin-top: 9px; flex-wrap: wrap; gap: 8px"><span class="dim" style="font-size: 12px">Next in your ${relWords() ? "plan" : "campaign"}</span>
        <button class="chip gold" data-go="campaign">${esc(s.idea.classes.join(" / "))} ${esc(s.idea.race)}</button></div>` : ""}
    </div></div>`).join("");
}

function renderHomeRoster(r, act) {
  const busy = new Set(trioUnknown() ? [] : act ? act.trioKey.split("/") : (r.currentTrio ?? "").split("/"));   // no trio is named: no class is on
  const done = r.classes.filter(c => c.rank > 0).length;
  const racesDone = r.races.filter(x => x.rank > 0).length;
  const racesList = r.races.filter(x => x.rank > 0);
  const count = (n, of) => ranksUnconfirmed(r) ? "none in your log yet" : `<b style="color: var(--text)">${n}</b> / ${of} reincarnated`;
  $("#homeRoster").innerHTML = `
    <div class="between" style="margin-top: 12px"><span class="sub">Classes</span><span class="sub num">${count(done, r.classes.length)}</span></div>
    <div class="cells" style="margin-top: 8px">${r.classes.map(c => `<div class="cell${busy.has(c.key) ? " now" : ""}${c.rank === 0 ? " never" : ""}" title="${esc(c.name)} · ${c.rank ? `rank ${c.rank}` : "not reincarnated yet"}${c.level != null ? " · level " + c.level : ""}">${c.key}<span class="dots">${c.rank ? "●".repeat(Math.min(3, c.rank)) : "–"}</span></div>`).join("")}</div>
    <div class="between" style="margin-top: 16px"><span class="sub">Races</span><span class="sub num">${count(racesDone, r.races.length)}</span></div>
    <div class="bar" style="margin-top: 8px"><i style="width: ${racesDone / Math.max(1, r.races.length) * 100}%"></i></div>
    <div class="chips" style="margin-top: 10px">${racesList.map(x => `<span class="chip${act && act.race === x.key ? " gold" : ""}">${esc(x.name)}${act && act.race === x.key ? " · now" : ""}</span>`).join("")}</div>`;
}

// Offered once to copies that haven't chosen yet: sharing and the beta. While sharing is invite-only (the server says so in
// the sharing status) it takes the code a guildmate made, and stays up with the reason when a code doesn't work.
let homeShareAsked = false, homeShareNote = "";
function renderHomeShare() {
  const s = data.settings, el = $("#homeShare"), st = shareStatus || {};
  const needCode = !!st.requireEnrollment;
  const show = !!s && !s.shareEnabled && !st.enabled && (!s.shareIntroSeen || (needCode && !!st.error));
  el.hidden = !show;
  if (!show) return;
  if (!shareStatus && !homeShareAsked) { homeShareAsked = true; post("share", { action: "status" }); }
  if (document.activeElement?.id === "homeShareCode") return;   // don't redraw under someone typing their code
  const kept = document.getElementById("homeShareCode")?.value ?? "";
  el.innerHTML = `
    <div class="between"><div class="h">New: better together</div><button class="link" data-home-share="later">Not now</button></div>
    <div class="muted" style="margin-top: 8px; line-height: 1.5">Share your play and Ask shows how fast other players level and farm where you haven't been.
      Only numbers go (levels, times, kills, motes, damage): no character names, no chat, no clock times. See exactly what's sent, pause it or delete it all in Settings → Sharing.</div>
    ${needCode ? `<div style="margin-top: 10px; line-height: 1.5">Invite-only for now: ask a guildmate who shares for a code (they make one in Settings → Sharing → Code for a friend).</div>
      <div class="row" style="gap: 8px; margin-top: 8px"><input id="homeShareCode" type="search" spellcheck="false" autocomplete="off" placeholder="XXXX-XXXX" maxlength="9"
        value="${esc(kept)}" aria-label="Invite code" style="width: 130px; text-transform: uppercase; letter-spacing: 1px"></div>` : ""}
    ${homeShareNote || (needCode && st.error) ? `<div class="warn" style="margin-top: 8px; font-size: 12.5px">${esc(homeShareNote || st.error)}</div>` : ""}
    <div class="row" style="gap: 10px; margin-top: 12px; flex-wrap: wrap">
      <button class="btn primary" data-home-share="share"${st.busy ? " disabled" : ""}>${st.busy ? "Turning on…" : "Share my play"}</button>
      ${s.beta ? "" : `<button class="btn" data-home-share="beta">Join the beta</button>`}
      <button class="link" data-go="help">Send feedback or vote on what's next →</button>
    </div>`;
}
$("#homeShare").addEventListener("click", e => {
  const b = e.target.closest("[data-home-share]");
  if (!b) return;
  const what = b.dataset.homeShare, needCode = !!shareStatus?.requireEnrollment;
  homeShareNote = "";
  if (what === "share" && needCode) {
    // Stays up until the server says yes: the sharing status re-renders this card with the result.
    const code = ($("#homeShareCode")?.value || "").trim();
    if (!code) { homeShareNote = "Type the invite code first."; return renderHomeShare(); }
    post("share", { action: "on", history: "all", enroll: code });
    return;
  }
  if (what === "share") { post("share", { action: "on", history: "all" }); data.settings.shareEnabled = true; }
  if (what === "beta") { post("setting", { key: "beta", value: true }); data.settings.beta = true; return renderHomeShare(); }
  post("setting", { key: "shareIntroSeen", value: true });
  data.settings.shareIntroSeen = true;
  renderHomeShare();
});

/** Home's race chart, while releveling: you against your best and the middle half of your relevels. */
function drawRace() {
  const host = $("#raceChart");
  if (!host || !data?.reinc || page !== "home" || homeModeNow !== "relevel") return;
  const act = activeJourney();
  if (!act) return;
  const band = bandOn(data.reinc) ? data.reinc.bandHome : null, race = data.reinc.journeyRaces.now;
  const lr = band ? homeLevelRace() : null, lb = lr?.best;
  const last = lr?.typical[lr.typical.length - 1];
  drawGhost(host, { race: band ? { ...race, rows: [], now: null, band: { lo: [], hi: [], med: [] }, ...(lr ? { maxHours: 0.05 } : {}) } : race, you: act.curve, proj: band ? band.toGo.projection : act.projection, usual: lr ? null : band?.usualCurve, height: 300,
    ...(lr ? {
      from: lr.from, best: lb ? { curve: lb.curve, hours: lb.curve[lb.curve.length - 1].hours, j: { trio: lb.trio } } : null, dotted: !!lb,
      // your usual: a line in pieces (none over a break), the kind where each stretch starts, faint on past you to the cap
      pieces: lr.usualPieces.map(p => ({ pts: sliceLevels(lr.typical, p), faint: p.faint })), kinds: lr.kindMarks, breaks: lr.chartBreaks, usualEnd: last ? { hours: last.hours, level: last.level } : null,
    } : {}) });
}

// ---------------------------------------------------------------- compare by band (beta; docs/specs/compare-by-band.md)
/** In the beta, with a relevel open, Home judges each stretch of levels against your usual there (the engine's reinc.bandHome). */
const bandOn = r => !!(r?.bandHome && data.settings?.routes);
/** Levels the engine lists as steps (37 = 37 to 38) as "37–43". */
function lvRange(steps) {
  const out = [];
  for (const l of steps) { const e = out[out.length - 1]; if (e && l === e[1]) e[1] = l + 1; else out.push([l, l + 1]); }
  return out.map(([a, b]) => `${a}–${b}`).join(", ");
}

/** The race by levels for the relevel open on Home on the routes beta: the engine's (reinc.levelRaceHome), sent only when it spans what Home draws. */
const homeLevelRace = () => data.settings?.routes ? data.reinc?.levelRaceHome ?? null : null;

function bandVerdict(b, act, wait) {
  const lr = homeLevelRace(), lb = lr?.best;
  // With the race by levels the one verdict is the engine's (lr.verdict, the legend's and History's too): your relevels alone, no players who share.
  const v = lr ? { ...(lr.verdict ?? {}), aheadMinutes: lr.verdict?.aheadMinutes ?? null, noUsual: [], stretches: [], usualHours: lr.verdict?.usualHours } : b.verdict;
  const a = v.aheadMinutes, shared = v.stretches.filter(s => s.shared);
  const part = lr ? (lr.verdict?.notCounted.length ? ` · ${spanWords(lr.verdict.notCounted)} not counted` : "") : a != null && v.noUsual.length ? ` · none yet at ${lvRange(v.noUsual)}` : "";
  const words = a == null ? "No usual at these levels yet" : v.way === "even" ? "Even with your usual" : `${timeWords(Math.abs(a))} ${a > 0 ? "ahead of" : "behind"} your usual`;
  const played = lr && !part ? `${timeWords(v.hours * 60)} from ${lr.from} to ${lr.end}.` : `${timeWords(v.hours * 60)} played at the levels that have a usual.`;
  const line = a == null ? (lr ? usualMissingWords(lr) || "Nobody has numbers for these levels and difficulties yet." : "Nobody has numbers for these levels and difficulties yet: your play and players who share fill in as they come.")
    : `${played} Your usual ${lr && !part ? "at these levels and difficulties" : "there"}: ${timeWords(v.usualHours * 60)}.${shared.length ? ` Players who share fill in at ${shared.map(s => `${s.from}–${s.to}`).join(", ")}.` : ""}${lb ? ` Your best played this way: ${timeWords(lb.hoursAtNow * 60)} (${esc(lb.trio)}, its ${lb.from}→${lr.end}).` : ""}`;
  return `<div class="${staleIf(wait).trim()}"><div class="row" style="gap: 10px; margin-top: 12px; align-items: center; flex-wrap: wrap">
      <span class="delta ${wayClass(a == null ? null : v.way)}" style="font-size: 15px">${words}${part}</span>${infoTip("bandVerdict")}</div>
    <div class="dim" style="font-size: 12px; margin-top: 4px; max-width: 620px; line-height: 1.45">${line}</div></div>`;
}

/** The route Home follows for this relevel: the engine's answer for the choice used (docs/specs/route-one-answer.md), "Fastest from here" included. Its name is Ask's card words; a row has none but its levels. */
const bandRoute = b => b.toGo;
/** The card's hours to the cap (or to where the route's hours stop): the same (i) as the old line, and the same engine hours. */
function bandToGoCard(b, act) {
  const t = bandRoute(b), end = t.reachesTo ?? cap();
  return bandToGo(b, act).replace(/<b class="gold">≈ (.*?) to go on your route<\/b>/, `<b class="gold">≈ $1 to ${end}</b>`).replace(/<\/span> · no hours yet.*$/, "</span>");
}
function bandToGo(b, act) {
  const t = bandRoute(b), none = t.noHoursFrom != null ? ` · no hours yet for ${t.noHoursFrom}–${t.noHoursTo}` : "";
  const extra = `<p>At ${xpWords(xpOf(act.rank))}, plus ≈ ${fmt(t.minutesPerMove, 0)} min a move${t.moves ? ` (${plural(t.moves, "move")} ahead)` : ""}.${t.sharedLevels.length ? ` Levels ${lvRange(t.sharedLevels)} are from players who share: you haven't played them.` : ""}</p>`;
  const rough = t.try ? `<p>${esc(t.try.rough)}</p>` : "";
  return `<span style="white-space: nowrap"><b class="gold">≈ ${timeWords(t.hours * 60)} to go on your route</b>${infoTip("bandToGo", extra + rough)}</span>${none}`;
}

/** The beta's dim line under a relevel with no crawl yet: the route answer in force, as the band path's line says it. */
function nowRouteLine() {
  const fh = fromHereLine(data.reinc?.now?.worldLine);
  if (fh) return fh;
  return `<div class="dim" style="font-size: 11.5px; margin-top: 4px">Your route: ${esc(data.reinc?.now?.worldLine ?? data.reinc?.now?.name ?? "your saved choice")}${data.reinc?.now?.try ? ` · a try at ${esc(data.reinc.now.try)}` : ""} · <button class="link" data-go="ask" data-ask-q="level">Change →</button></div>`;
}

/** A "from here" for this relevel (the page data's route, the engine's words): the route line says so, with the way back. Null when there is none. */
function fromHereLine(routeWords) {
  const r = data.route, f = r?.fromHere;
  if (!f) return null;
  return `<div class="dim" style="font-size: 11.5px; margin-top: 4px">Your route: ${esc(f.words)}, this relevel only${routeWords ? ` (${esc(routeWords)})` : ""} · <button class="link" data-from-here-end="1">Back to ${esc(r.savedName)}</button> · <button class="link" data-go="ask" data-ask-q="level">Change →</button></div>`;
}
/** The words under a route strip: dashed, the try's dots, and the ◆ with the token count the route answer holds (Ask's "Next reincarnation token: 5 of 8"). */
function routeLegend(stops, striped = false) {
  const t = data.route?.token, count = t && t.needed > 0 ? ` (${Math.min(t.done, t.needed)} of ${t.needed} places)` : "";
  return "dashed = your route ahead" + (striped ? " · striped = D0 to D3" : "") + (stops.some(s => s.try) ? " · dotted = a try: a place with few visits, to learn it" : "") + (stops.some(s => s.token) ? ` · ◆ counts toward your next reincarnation token${count}` : "");
}
function routeLine(act, b) {
  const t = bandRoute(b);
  const how = t.runs.length === 0 ? "no hours yet" : t.runs.length === 1 ? `D${t.runs[0].difficulty} to ${t.runs[0].to}` : t.runs.map((r, i) => `${i ? "then " : ""}D${r.difficulty} to ${r.to}`).join(", ");
  const tryAt = t.try ? ` · a try at ${esc(t.try.range)}` : "";
  const fh = fromHereLine(t.worldLine ?? how);
  if (fh) return fh;
  return `<div class="dim" style="font-size: 11.5px; margin-top: 4px">Your route: ${t.worldLine ? esc(t.worldLine) : t.name ? (t.runs.length > 3 ? esc(t.name) : `${esc(t.name)} (${how})`) : how}${tryAt} · <button class="link" data-go="ask" data-ask-q="level">Change →</button></div>`;
}

/** The splits by stretch: your hours at each place and levels, your usual's, and the minutes between; the route ahead faded. */
function bandSplits(act) {
  const G = "grid-template-columns: minmax(0, 2.4fr) repeat(2, minmax(0, 1fr)) minmax(0, 1.3fr)";
  const b = data.reinc.bandHome, v = b.verdict, route = bandRoute(b);
  const row = (label, you, usual, delta, way, o = {}) => `<div class="splitmini${o.now ? " now" : ""}" style="${G}${o.faded ? "; opacity: .6" : ""}">
      <span style="${o.now ? "color: var(--gold); font-weight: 650" : "color: var(--soft)"}">${label}</span>
      <span class="num" style="text-align: right; color: var(--gold); font-weight: 600">${you == null ? "·" : (o.faded || o.approx ? "≈ " : "") + fmt(you)}</span>
      <span class="num" style="text-align: right; color: #8fb8f5">${usual == null ? "·" : fmt(usual)}</span>
      <span class="num ${delta != null ? wayClass(way) : "muted"}" style="text-align: right; white-space: nowrap">${delta != null ? wayWords(way, delta) : o.blank ? "" : "no usual"}</span></div>`;
  const sharedTag = ahead => `<span class="tag" title="${ahead ? "These hours are from players who share" : "Your usual here is from players who share"}">shared</span>`;
  const range = (a, z) => `<span style="white-space: nowrap">${a}–${z}</span>`;
  // Part of the levels have no usual: the hours are the judged levels' (the engine's judgedHours), and the row says which levels those are.
  const played = v.stretches.map(s => {
    const part = s.usualHours != null && s.noUsual?.length > 0 && s.levels?.length > 0;
    const label = `${esc(s.place)} ${range(s.from, s.to)}${s.shared ? " " + sharedTag(false) : ""}${part ? `<div class="dim" style="font-size: 11.5px; font-weight: 400">judged at ${lvRange(s.levels)} · no usual at ${lvRange(s.noUsual)} yet</div>` : ""}`;
    return row(label, part ? s.judgedHours : s.hours, s.usualHours, s.aheadMinutes, s.way, part ? { approx: true } : {});
  }).join("");
  const sharedLv = new Set(route.sharedLevels);
  const ahead = route.strip.map(l => row(`${esc(l.place)}${l.token ? " ◆" : ""} ${range(l.from, l.to)}${runsWords(l.runsLow, l.runsHigh, l.guess) ? ` · ${runsWords(l.runsLow, l.runsHigh, l.guess)}` : ""}${l.try ? ` <span class="tag try">try</span>` : l.know ? ` <span class="tag try">${esc(l.know)}</span>` : ""}${[...sharedLv].some(L => L >= l.from && L < l.to) ? " " + sharedTag(true) : ""}`, l.hours, null, null, null, { faded: true, blank: true })).join("");
  return `<section class="card${staleIf(goalWaiting())}" style="padding: 16px 18px" aria-label="Your time at each place">
    <div class="h">Your time at each place</div>
    <div class="dim" style="font-size: 11.5px; margin-top: 2px">Hours at each stretch against your usual there, at the difficulty you played it; faded, your route ahead.</div>
    <div class="splitmini head" style="${G}"><span>Place · levels</span><span style="text-align: right">You (h)</span><span style="text-align: right">Usual (h)</span><span style="text-align: right">+/−</span></div>
    ${played}${row(`now ${b.level}`, act.activeHours, null, null, null, { now: true, blank: true })}${ahead}
  </section>`;
}

/** The reason line (the engine's lr.reasons): kill speed in the verdict's colours, then a grey fact for each D3 or D4 stretch; "" with no reason worth a line. */
function reasonLine(lr) {
  const r = lr.reasons;
  if (!r) return "";
  const pct = k => Math.abs(k.percent), parts = [
    ...r.killSpeed.map(k => `<span class="${k.percent > 0 ? "good" : "warn"}">${k.percent > 0 ? "Ahead" : "Behind"} at ${k.from}–${k.to}: kills ${pct(k)}% ${k.percent > 0 ? "faster" : "slower"} than your usual there.</span>`),
    ...r.difficulty.map(d => `<span class="dim">D${d.difficulty} at ${d.from}–${d.to} took ${fmt(d.hours, 1)} h; ${d.fastHours != null ? `your fast relevels (D0–D2) take ${fmt(d.fastHours, 1)} h there${d.d4Hours != null ? `, your D4 ones ${fmt(d.d4Hours, 1)} h` : ""}` : `your D4 relevels take ${fmt(d.d4Hours, 1)} h there`}.</span>`)];
  return parts.length ? `<div class="reason">${parts.join(" · ")}</div>` : "";
}

function bandRaceCard(act) {
  const b = data.reinc.bandHome, a = b.verdict.aheadMinutes, lr = homeLevelRace(), lb = lr?.best;
  const title = lr && lr.from > 1 ? `The race from ${lr.from} to ${cap()}` : `The race to ${cap()}`;
  if (lr) return levelRaceHomeCard(lr, title);
  return `<section class="card${staleIf(goalWaiting())}" style="padding: 16px 20px 12px" aria-label="The race">
    <div class="between"><div class="h">${title}</div><button class="link" data-go="relevels">All relevels →</button></div>
    <div class="legend" style="margin-top: 10px">
      <span><i style="background: var(--gold)"></i>You · dashed = projected</span>
      ${b.usualCurve.length > 1 ? `<span><i style="background: var(--blue)"></i>Your usual at the same difficulties</span>` : `<span class="dim">No usual at these levels yet</span>`}
      ${a != null && b.verdict.way !== "even" ? `<span class="${wayClass(b.verdict.way)}">${timeWords(a)} ${a > 0 ? "ahead of" : "behind"} your usual at ${b.level}</span>` : ""}
    </div>
    <div class="chart" id="raceChart"></div>
    <div class="dim" style="font-size: 11.5px; margin-top: 4px">Your usual: the middle of your visits at those levels and difficulty.</div>
  </section>`;
}

/** Home's race against your relevels like this one (docs/specs/typical-like-for-like.md): every word is the engine's `levelRaceHome`. */
function levelRaceHomeCard(lr, title) {
  const lb = lr.best, stretches = lr.stretchWords.map((w, i) => i === lr.stretchWords.length - 1 && !lr.done ? `${w} so far` : w);
  const sub = [...stretches, ...(lr.refigured ? [`all at your ${xpWords(lr.xp)}`] : [])].join(" · ");
  const v = usualVerdictWords(lr), line = lr.typical.length > 1, missing = usualMissingWords(lr);
  const verdict = v ? `<span class="${wayClass(lr.verdict.way)}">${esc(v)}</span>` : "";
  const bestSentence = lb ? ` Your best: a relevel of yours that played ${lr.from}–${lr.end} at the same difficulties, timed from its own ${lb.from}.` : "";
  return `<section class="card${staleIf(goalWaiting())}" style="padding: 16px 20px 12px" aria-label="The race">
    <div class="between"><div class="h">${title}</div><button class="link" data-go="relevels">All relevels →</button></div>
    ${sub ? `<div class="dim" style="font-size: 12px; margin-top: 2px">${esc(sub)}</div>` : ""}
    <div class="legend" style="margin-top: 10px">
      <span><i style="background: var(--gold)"></i>You · dashed = projected</span>
      ${line ? `<span><i style="background: var(--blue)"></i>Your usual at the same difficulties</span>` : ""}
      ${lb ? `<span><i style="border-top: 2px dotted #a9b1ba; height: 0; background: none"></i>Your best played this way: ${esc(lb.trio)}, from its ${lb.from}</span>` : ""}
      ${verdict}
    </div>
    <div class="chart" id="raceChart"></div>
    ${missing ? `<div class="dim" style="font-size: 12px; margin-top: 6px">${esc(missing)}</div>` : ""}
    ${reasonLine(lr)}
    <div class="dim" style="font-size: 11.5px; margin-top: 6px">Your usual: the middle of your last ${lr.usualWindow} relevels since the ${esc(lr.patchWords)} patch that played each level the same way, solo or grouped, at the same difficulty (D0, D1 and D2 count as one)${lr.refigured ? `, at your ${xpWords(lr.xp)}` : ""}.${bestSentence}${infoTip("raceByLevels")}</div>
  </section>`;
}

// ---------------------------------------------------------------- the trio on: sure, best effort or unknown (docs/specs/per-character-xp.md)
// The engine's reinc.trioNow says which; these pages only pick the words. Sure has none.
const trioNow = () => data.reinc?.trioNow ?? null;
const trioBest = () => trioNow()?.state === "bestEffort";
const trioUnknown = () => trioNow()?.state === "unknown";
/** What makes a best-effort number exact: the engine's `settles` (a /who alone does it) and `from` (what the count rests on). */
function trioExact(atCap) {
  const t = trioNow();
  if (t.settles) return "exact after a /who";
  if (t.from === "who") return atCap ? "exact when the bar is full" : "exact at your next ding";
  return atCap ? "exact after a /who, and when the bar is full" : "exact after a /who and your next ding";
}
/** The (i) for it: why the number is about right, by what the count rests on. */
const trioInfo = () => infoTip("trioPlace", `<p>${{
  carried: "You've been in a starting city since your last /who, where classes can be swapped, so Pathfinder counts this for the trio it last saw.",
  slot: `You swapped to loadout ${slotNo(data.reinc)}: Pathfinder counts its classes from that loadout's last /who.`,
  who: "Part of it was earned before Pathfinder could name your trio, or before your log began.",
}[trioNow().from] ?? ""}</p>`);
/** What an unknown trio holds: the XP read since it was last known, at its level, that a /who gives to the classes (nothing held, no line). */
function heldLine() {
  const t = trioNow();
  if (t?.state !== "unknown" || !(t.held > 0)) return "";
  const pctWords = t.held < 1 ? "under 1%" : `${fmt(t.held, 0)}%`;
  return `<div class="muted" style="font-size: 12.5px; margin-top: 4px; max-width: 640px">${pctWords} of level ${t.heldLevel}'s bar earned so far counts once a /who names your trio, if you type it before you next enter a starting city.</div>`;
}

/** Under the trio at the cap, before the next cap's day: how full level 50's bar is and what Campaign does with this trio (the engine's capFill). */
function capFillLine(cf) {
  if (!cf) return "";
  const n = capFillNames(cf), bar = cf.bar, full = cf.full === true, day = `<span class="nw">${n.day}</span>`;   // 12-08 never wraps at the hyphen
  const b = t => `<b style="color: var(--text)">${t}</b>`;
  const head = bar == null ? "" : full ? `Level ${n.cap}'s bar is ${b("full")}` : `Level ${n.cap}'s bar: ${b(`${cf.floor ? "at least " : cf.estimated || trioBest() ? "≈ " : ""}${cf.barWords} full`)}`;
  const floorNote = bar != null && cf.floor && !full ? ` (your log began after this trio reached ${n.cap})` : bar != null && trioBest() ? ` (${trioExact(true)}${trioInfo()})` : "";   // one bracket, never two
  const l = cf.leg, hrs = l && !full ? capLegWords(l) : "", hrsTail = hrs ? ` · ${b(hrs)} to fill on your route${capLegTip(cf, l)}` : "";
  let html = "";
  if (cf.plan === "next" && relWords() && !data.reinc?.relevelWords?.trioKnown) html = "";   // the trio isn't known (a class changed): "this trio" would name nothing
  else if (cf.plan === "next") html = `Your ${relWords() ? "plan" : "campaign"} reincarnates this trio next (${relWords() ? "reincarnation" : "run"} ${cf.run}), so its XP at ${n.cap} is lost when it does. The motes you farm here are kept.`;
  else if (capNotOwned(cf)) {   // not bought: the bar is kept for when they buy; no date, no hours, no strip (kunark-owned-words)
    const later = cf.plan === "levelsOn" ? "" : `, unless this trio reincarnates first${cf.run != null ? ` (${relWords() ? `reincarnation ${cf.run} in your plan` : `run ${cf.run} in your campaign`})` : ""}`;
    if (bar != null) html = `${head}${floorNote}, kept for ${n.next} if you buy ${n.name}${later}.${full ? ` More XP at ${n.cap} adds nothing to it.` : ""}`;
  } else if (cf.plan === "levelsOn") {
    html = full ? `${head}${floorNote}, so this trio starts ${n.name} at ${n.next}. More XP at ${n.cap} adds nothing to it.`
      : bar == null ? `Your ${relWords() ? "plan" : "campaign"} doesn't reincarnate this trio again, so fill level ${n.cap}'s bar before ${day} and it starts ${n.name} at ${n.next}${hrs ? `: ${b(hrs)} on your route${capLegTip(cf, l)}` : ""}.`
      : `${head}${floorNote}${hrsTail}. Your ${relWords() ? "plan" : "campaign"} doesn't reincarnate this trio again, so fill it before ${day} and it starts ${n.name} at ${n.next}.`;
  } else if (bar != null) {
    const tail = `unless this trio reincarnates before ${day}${cf.run != null ? ` (${relWords() ? `reincarnation ${cf.run} in your plan` : `run ${cf.run} in your campaign`})` : ""}`;
    html = `${head}${floorNote}, kept for ${n.next} ${tail}${hrsTail}.`;
  }
  return html ? `<div class="muted" style="font-size: 12.5px; margin-top: 4px; max-width: 640px">${html}</div>` : "";
}

// ---------------------------------------------------------------- the route past the ding (docs/specs/route-past-ding.md)
// capFill.leg (Home) and route.capLegs (Ask) are the engine's leg from the bar now to full: the pages only draw it.
/** "≈ 1.3 h", "at most ≈ 2.9 h"; "" with no numbers (never "0 h"). */
const capLegWords = l => l?.hours == null ? "" : `${l.atMost ? "at most " : ""}≈ ${timeWords(l.hours * 60)}`;
/** The (i) for the bar's hours. */
function capLegTip(cf, l) {
  const left = l.from == null ? `level ${cf.cap}'s bar` : `the ${fmt(100 - l.from, 0)}% left of level ${cf.cap}'s bar`;
  const moves = l.moves > 0 ? `, plus ≈ ${fmt(l.minutesPerMove, 0)} min a move` : "";
  const body = l.place ? `The hours to fill ${left} at ${esc(l.place)}, from your ${plural(l.crawls, "crawl")} there at ${cf.cap}, at this trio's XP to level${moves}.` : `Nobody has numbers at ${cf.cap} yet.`;
  return infoTip("capLeg", `<p>${body}</p>`);
}
/** The bar's strip: what was filled since the ding (solid), the route's leg to full (dashed), the bar now (the white mark). Measured in the bar, never in levels. */
function capStrip(cf, leg = cf?.leg) {
  const l = leg;
  if (!cf || !l) return "";
  const parse = x => ({ name: x?.zone ?? "", d: x?.zone ? x.difficulty ?? null : null });   // the engine names the place and its difficulty apart
  const label = (p, w) => w >= 4 && p.name ? esc(shortPlace(p.name) + (p.d != null && p.d !== 4 ? " D" + p.d : "")) : ""; // layout
  let at = 0;
  let solid = (l.since?.parts ?? []).map(x => {
    const p = parse(x), c = placeHue(p.name), w = Math.max(0, Math.min(x.percent, 100 - at)), left = at;
    at += w;
    if (!x.place) return `<div class="rseg" style="left: calc(${left.toFixed(2)}% + 1px); width: calc(${w.toFixed(2)}% - 2px); background: var(--faint); color: var(--text)" title="${esc(`Outside your crawls: ${fmt(x.percent, 0)}% of ${cf.cap}'s bar`)}">${w >= 15 ? "outside crawls" : ""}</div>`;   // layout: no place is grey, never a crawl's colour
    const bg = p.d != null && p.d < 4 ? `repeating-linear-gradient(135deg, ${c} 0 6px, ${c}b0 6px 9px)` : c; // layout
    return `<div class="rseg" style="left: calc(${left.toFixed(2)}% + 1px); width: calc(${w.toFixed(2)}% - 2px); background: ${bg}" title="${esc(x.place ? `${x.place} · ${plural(x.crawls, "crawl")} · ${fmt(x.percent, 0)}% of ${cf.cap}'s bar` : `Outside your crawls: ${fmt(x.percent, 0)}% of ${cf.cap}'s bar`)}">${label(p, w)}</div>`;
  }).join("");
  // the ding's play is not told by place: one grey part, never a blank
  if (!l.since && l.from) solid = `<div class="rseg" style="left: 1px; width: calc(${l.from.toFixed(2)}% - 2px); background: var(--faint); color: var(--text)" title="${esc(`Filled since the ding: ${fmt(l.from, 0)}% of ${cf.cap}'s bar`)}">${l.from >= 20 ? "filled since the ding" : ""}</div>`; // layout
  const left = l.from ?? 0, width = 100 - left, p = parse(l);
  const dashed = l.noNumbers || !l.place
    ? `<div class="rseg gapseg" style="left: calc(${left.toFixed(2)}% + 1px); width: calc(${width.toFixed(2)}% - 2px)" title="Nobody has numbers at ${cf.cap} yet: no crawls there in your logs.">${width >= 20 ? `no numbers at ${cf.cap} yet` : ""}</div>`
    : `<div class="rseg next" style="left: calc(${left.toFixed(2)}% + 1px); width: calc(${width.toFixed(2)}% - 2px); border-color: ${placeHue(p.name)}; color: ${placeHue(p.name)}" title="${esc(`Your route: ${l.place} until the bar is full · ${capLegWords(l)}`)}">${width >= 4 ? esc(`${shortPlace(p.name)}${p.d != null && p.d !== 4 ? " D" + p.d : ""} · ${capLegWords(l)}`) : ""}</div>`;
  const mark = l.from == null ? "" : `<div class="rhere" style="left: calc(${l.from.toFixed(2)}% - 1px)" title="the bar now: ${cf.floor ? "at least " : ""}${fmt(l.from, 0)}%"></div>`;
  const since = l.since?.crawls ? ` · ${cf.floor ? "since your log began" : "since the ding"}: ${plural(l.since.crawls, "crawl").replace(" ", "\u00a0")} · ${timeWords(l.since.hours * 60)}` : "";
  const striped = (l.since?.parts ?? []).some(x => parse(x).d != null && parse(x).d < 4);   // layout
  return `<div class="rstrip" style="margin-top: 16px">${solid}${dashed}${mark}</div>
    <div class="rticks"><span class="num" style="left: 0">${cf.cap}'s bar: ding</span><span class="num" style="left: 50%; transform: translateX(-50%)">50%</span><span class="num" style="right: 0">full</span></div>
    <div class="between" style="margin-top: 8px; gap: 8px 12px; align-items: flex-start; flex-wrap: wrap">
      <span class="sub num" style="flex: 1 1 60%">${l.place ? `Next: ${esc(l.place)} until the bar is full` : `No numbers at ${cf.cap} yet`}${since}</span>
      <div class="dim" style="font-size: 12px; text-align: right; margin-left: auto">dashed = your route ahead${striped ? " · striped = D0 to D3" : ""}</div>
    </div>
    <div class="dim" style="font-size: 11.5px; margin-top: 4px">Your route: ${esc(ROUTE_WORDS[l.choice] ?? l.choice)} · <button class="link" data-go="ask" data-ask-q="level">Change →</button></div>`;
}
/** The releveling line's tail: ": ≈ 1.3 h at Kedge Keep D0" (the bar from empty at the ding); "" with no numbers. */
const capThenHours = cf => cf?.leg?.hours != null && cf.leg.place ? `: ${capLegWords(cf.leg)} at ${esc(cf.leg.place)}` : "";
const capThenTip = cf => cf?.leg?.hours != null && cf.leg.place ? ` ${capLegWords(cf.leg)} at ${cf.leg.place} fills it on your route (${ROUTE_WORDS[cf.leg.choice] ?? cf.leg.choice}).` : "";

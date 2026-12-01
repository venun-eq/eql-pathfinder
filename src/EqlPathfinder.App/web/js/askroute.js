"use strict";
// ---------------------------------------------------------------- ask: your route in the beta
// docs/specs/routes-you-can-shape.md, "Ask: building your route". The page data's `route` is what's saved. A pick here is a draft: it previews
// ({type: "routePreview"}, answered {kind: "routePreview", route, key}) and only Use this route saves it (the `route` setting, the whole entry).
// A pick the engine refuses is answered with no route: the page drops it and says so (routeNote). Use is off until the draft as it stands now has its preview.
// From and To (docs/specs/routes-shape-settings.md): routeRange is a look at other levels, {from, to}, null at the default (your level to the cap, the page data's own).
// It lives in the page only: never saved, put back on leaving Ask. A preview over it carries `from` and `to` beside `route`, and its key has them too.
let routeRange = null, routeRangeNote = null;
let routeDraft = null, routePrev = null, routeOther = false, routeNote = null, routeNoteFor = null;   // routeNoteFor: the key of the route in force when the note was made
const routePin = { open: false, q: "", at: 0, focus: false };

const routeEntry = r => ({ choice: r.savedChoice ?? r.choice, switchLevel: (r.savedChoice ?? r.choice) === "row" ? (r.savedChoice ? r.savedSwitchLevel : r.switchLevel) ?? null : null,
  pins: r.pins.map(p => ({ place: p.pin.place, difficulty: p.pin.difficulty ?? null })), fitToken: r.token.fit, try: r.tryOn !== false });
const routeKey = d => JSON.stringify(d);
const routeBase = () => ({ from: data.route.from, to: data.route.to });
/** The range being looked at, or null when it is the default (a ding that makes the two meet puts it back). */
const routeMoved = () => routeRange && (routeRange.from !== data.route.from || routeRange.to !== data.route.to) ? routeRange : null;
/** The key a draft previews under: the entry as JSON, then the range while it is moved. */
const routeAskKey = d => { const m = routeMoved(); return JSON.stringify(m ? { ...d, from: m.from, to: m.to } : d); };
const sameText = (a, b) => a.toLowerCase() === b.toLowerCase();   // pins compare by the text the engine was sent
const ROUTE_WORDS = { likeYouPlay: "Like you play", mostMotes: "Most motes", balanced: "Balanced", fastest: "Fastest", seeTheWorld: "See the world" };
// Eight colours with no yellow, so a pinned leg's gold outline stands out.
const ROUTE_COLORS = ["#5b9cf0", "#8fd18f", "#c79bf2", "#e8907e", "#7fd1c7", "#e58bb9", "#9aa7bd", "#b7d56a"];

/** The draft and what is shown for it: the saved route when nothing changed, else the engine's preview of the draft (null until it answers). */
function routeState() {
  const saved = data.route, entry = routeEntry(saved);
  if (routeDraft && routeKey(routeDraft) === routeKey(entry)) routeDraft = null;   // saved (here or in Settings): follow the data
  const draft = routeDraft ?? entry, dirty = routeDraft != null, moved = routeMoved() != null;
  const shown = dirty || moved ? (routePrev?.key === routeAskKey(draft) ? routePrev.route : null) : saved;
  const view = shown ?? (moved ? routePrev?.route : null) ?? saved;   // while a new range is worked out, the cards stay as they were, faded
  return { saved, draft, dirty, moved, shown, view, waiting: (dirty || moved) && !shown };
}

function routeSet(changes) {
  const { draft } = routeState();
  routeNote = null;
  routeDraft = { ...draft, ...changes };
  if (routeDraft.pins.length > (data.route.maxPins ?? 8)) routeDraft.pins = routeDraft.pins.slice(0, data.route.maxPins ?? 8);
  if (routeDraft.choice !== "row") routeDraft.switchLevel = null;
  if (routeKey(routeDraft) === routeKey(routeEntry(data.route))) routeDraft = null;
  routeAsk();
  renderAsk();
}

/** Asks the window for the draft as it stands over the range as it stands (nothing to ask at the default with nothing changed). */
function routeAsk() {
  const m = routeMoved();
  if (!routeDraft && !m) return;
  const { draft } = routeState();
  post("routePreview", { route: { choice: draft.choice, switchLevel: draft.switchLevel, pins: draft.pins, fitToken: draft.fitToken, try: draft.try }, key: routeAskKey(draft), ...(m ? { from: m.from, to: m.to } : {}) });
}

/** A step on From or To: the number changes at once; the other end gives way so From stays below To, and a hard end does nothing. */
function routeStep(which, dir) {
  const cap = data.route.to, cur = routeMoved() ?? routeBase();
  let { from, to } = cur;
  if (which === "from") { from += dir; if (from >= to) to = from + 1; }
  else { to += dir; if (to <= from) from = to - 1; }
  if (from < 1 || to > cap) return;
  routeSetRange(from, to);
}
function routeSetRange(from, to) {
  const b = routeBase();
  routeRange = from === b.from && to === b.to ? null : { from, to };   // back on the default: it follows a ding again
  routeRangeNote = null; routeNote = null;
  routeAsk();
  renderAsk();
}

function routeUse(entry) {
  const e = entry ?? routeDraft;
  if (!e) return;
  routeNote = null;
  post("setting", { key: "route", value: e });
  renderAsk();   // the data message that follows makes it the saved route
}

onHost(e => {
  if (e.data?.kind !== "routePreview") return;
  if (e.data.route) routePrev = { key: e.data.key, route: e.data.route };
  else if ((routeDraft || routeMoved()) && routeAskKey(routeState().draft) === e.data.key) routeRefuse();   // a late answer for an older pick (another key) changes nothing
  if (page === "ask") renderAsk();
});

/** Leaving Ask (core.js show): the refusal line is over. */
function routeLeft() { routeNote = null; routeRange = null; routeRangeNote = null; }

/** The window couldn't work out the pick: drop it, back to the route in force, and say so (what the player asked for didn't happen). */
function routeRefuse() {
  const m = routeMoved();
  if (m) {   // the range goes back to its default, and a pick over it is asked again there
    const b = routeBase();
    routeRange = null; routePrev = null;
    routeRangeNote = `Couldn't work out levels ${m.from}–${m.to}, so Ask is back on ${b.from}–${b.to}.`;
    routeAsk();
    return;
  }
  const saved = data.route, was = routeDraft, entry = routeEntry(saved);
  const row = (rows, s) => rows?.find(r => r.switchLevel === s)?.name;
  const nameOf = (c, s) => c === "row" ? row(saved.rows, s) : ROUTE_WORDS[c];
  const pick = was.choice !== entry.choice || was.switchLevel !== entry.switchLevel ? nameOf(was.choice, was.switchLevel) : null;
  const mine = nameOf(entry.choice, entry.switchLevel);
  routeDraft = null; routePrev = null;
  routeNoteFor = routeKey(entry);
  routeNote = `Couldn't work out ${pick ?? "that change"}, so your route ${mine ? `is still ${mine}` : "stays as it was"}.`;
}

/** One end of the range: the same .stepper as the old Level from A to B, its ends dimmed where a click can do nothing. */
const routeStepper = (which, v, off) => { const w = which === "from" ? "From" : "To";
  return `<span class="stepper"><button data-route-step="${which}" data-d="-1" aria-label="${w} one level lower"${off[0] ? " disabled" : ""}>−</button><span class="v num">${v}</span><button data-route-step="${which}" data-d="1" aria-label="${w} one level higher"${off[1] ? " disabled" : ""}>+</button></span>`; };

function routeQuestion(a) {
  const b = routeBase(), cur = routeMoved() ?? b, cap = b.to;
  const nf = newLv()?.from ?? (cap > cap_() ? cap_() : null);   // from Kunark the new levels are a range of their own
  const chips = [[b.from, b.to], [1, cap], ...(nf != null && nf < cap ? [[nf, cap]] : [])].filter(([f, t], i, all) => all.findIndex(([f2, t2]) => f2 === f && t2 === t) === i);
  const row = chips.length > 1 || routeMoved() ? pres("route-range", chips.map(([f, t]) => [`${f},${t}`, `${f}–${t}`]), v => v === `${cur.from},${cur.to}`) : "";
  return `<div class="askq"><span>Your route from ${routeStepper("from", cur.from, [cur.from <= 1, cur.from + 1 >= cap])}
      to ${routeStepper("to", cur.to, [cur.to <= 2, cur.to >= cap])}</span>
      ${a.trio ? `<span class="ak" style="font-size: 12.5px">${esc(a.trio)}${a.rank > 0 ? ` at +${a.xpExtra}% XP to level` : ""}</span>` : ""}<span class="grow"></span></div>
    ${row}${routeRangeNote ? `<div class="warn" style="font-size: 12.5px; margin-top: 8px">${esc(routeRangeNote)}</div>` : ""}`;
}
const cap_ = () => cap();

function routeCards(st) {
  const v = st.view, d = st.draft, choices = v.choices;
  const cards = [];
  if (v.finishedRelevels > 0 || v.choice === "likeYouPlay" || d.choice === "likeYouPlay")   // a finished relevel always gives the way back to it
    cards.push(`<button class="rcard${d.choice === "likeYouPlay" ? " on" : ""}" role="radio" aria-checked="${d.choice === "likeYouPlay"}" data-route-choice="likeYouPlay">
      <span class="rname"><i class="rdot"></i>Like you play</span><span class="rwhat">The difficulties your last relevels used, in long stretches</span>
      ${d.choice === "likeYouPlay" ? `<span class="rbig num">${timeWords(v.card.hours * 60)} · ${Math.round(v.card.t5)} T5-eq</span>${v.card.token ? `<span class="ak">${esc(v.card.token)}</span>` : ""}` : `<span class="rbig num dim">Pick to see</span>`}</button>`);
  for (const c of [...choices, ...(v.world ? [v.world] : [])]) {
    const on = d.choice === c.choice, name = ROUTE_WORDS[c.choice];
    const what = c.words;
    const less = on && c.less
      ? `<span class="ak">${esc(c.less)}</span>` : "";
    cards.push(`<button class="rcard${on ? " on" : ""}" role="radio" aria-checked="${on}" data-route-choice="${c.choice}">
      <span class="rname"><i class="rdot"></i>${name}</span>${what ? `<span class="rwhat">${esc(what)}</span>` : `<span class="rwhat">&nbsp;</span>`}
      <span class="rbig num">${timeWords(c.hours * 60)} · ${Math.round(c.t5)} T5-eq</span>${c.token ? `<span class="ak">${esc(c.token.line)}</span>` : ""}${less}</button>`);
  }
  const balanced = choices.find(c => c.choice === "balanced");
  const b = v.balanced;
  return `<div class="lbl" style="margin-top: 12px">How you level</div>
    <div class="rcards" role="radiogroup" aria-label="How you level">${cards.join("")}</div>
    <div class="ak" style="margin-top: 8px; font-size: 12.5px; line-height: 1.5">Balanced keeps D4 while each extra hour there earns ${Math.round(b.threshold)}+ T5-eq: ${esc(b.words)}.</div>
    ${balanced ? routeRows(st) : ""}`;
}

function routeRows(st) {
  const v = st.view, d = st.draft, rows = v.rows ?? [];
  if (rows.length < 2) return "";
  const body = rows.map((r, i) => {
    const s = r.switchLevel, tag = r.choice, name = r.name;
    const on = tag ? d.choice === tag : d.choice === "row" && d.switchLevel === s;
    const lost = rows[i + 1]?.lostPerHourSaved;
    return `<div class="rrow${on ? " on" : ""}"><span>${name}${tag ? ` <span class="dim">· ${ROUTE_WORDS[tag]}</span>` : ""}</span>
      <span class="num">${fmt(r.hours)}</span><span class="num">${Math.round(r.t5)}</span><span class="num">${lost == null ? "·" : Math.round(lost)}</span>
      <span>${tag ? "" : `<button class="btn" data-route-use-row="${s}" aria-label="Use ${esc(name)}">Use</button>`}</span></div>`;
  }).join("");
  return `<button class="link" data-route-other="1" aria-expanded="${routeOther}" style="margin-top: 6px; align-self: flex-start">Other switch levels ${routeOther ? "▴" : "▾"}</button>
    ${routeOther ? `<div class="rtable"><div class="rrow rtabhead"><span>Route</span><span>Hours</span><span>T5-eq</span><span>T5-eq lost per hour saved</span><span></span></div>${body}
      <div class="ak" style="margin-top: 8px">Each row against the next faster one: the T5-eq it gives up for each hour it saves. Use takes a row as your own.</div></div>` : ""}`;
}

/** Matches for the pin box: every place alone (the cheapest difficulty for your choice), and each of its difficulties. */
function routePinMatches() {
  const words = routePin.q.toLowerCase().split(/\s+/).filter(Boolean), out = [];
  for (const o of data.route.pinOptions ?? []) {
    const opts = [{ place: o.place, difficulty: null, where: o.difficulties.map(x => "D" + x).join(" · ") },
      ...(o.difficulties.length > 1 ? o.difficulties.map(x => ({ place: o.place, difficulty: x, where: "" })) : [])];
    for (const x of opts) {
      const text = (x.place + (x.difficulty == null ? "" : " D" + x.difficulty)).toLowerCase();
      if (words.every(w => text.includes(w))) out.push(x);
    }
  }
  return out.slice(0, 40);
}

function routePinBox(st) {
  const d = st.draft, full = d.pins.length >= (st.view.maxPins ?? 8);
  const list = routePin.open && !full ? routePinMatches() : [];
  routePin.at = Math.min(routePin.at, Math.max(0, list.length - 1));
  const chips = d.pins.map(p => {
    const hit = st.view.pins.find(x => sameText(x.pin.place, p.place));
    const pending = st.waiting;
    let what;
    if (!hit) what = `<span class="dim">${esc(p.place)}: pinned. Placing it…</span>`;
    else if (hit.from == null) what = `<span class="dim">${esc(p.place)}: pinned. ${st.moved ? `No numbers for it at ${st.view.from}–${st.view.to}.` : "Placed once there are numbers."}</span>`;
    else if (hit.run) what = `<b>${esc(p.place)}</b> <span class="nw">D${hit.difficulty} · ${esc(hit.words)}</span>`;
    else what = `<b>${esc(p.place)}</b> <span class="nw">D${hit.difficulty} · ${hit.from}–${hit.to}</span>`;
    const cost = !hit || hit.from == null ? "" : hit.extraHours === 0 ? "already on your route" : "+" + timeWords(Math.max(1, Math.round(hit.extraHours * 60)));
    return `<div class="pinrow${pending ? " stale" : ""}"><span>${what}</span><span class="grow"></span><span class="num ${hit?.extraHours > 0 ? "" : "dim"}">${cost}</span>
      <button class="x" data-route-unpin="${esc(p.place)}" aria-label="Remove the pin on ${esc(p.place)}">✕</button></div>`;
  }).join("");
  return `<div class="rbox"><div class="h" style="font-size: 15px">Dungeons you want</div>
    <div class="combo" style="margin-top: 10px"><input type="search" id="routePinBox" role="combobox" aria-autocomplete="list" aria-expanded="${list.length > 0}" aria-controls="routePinList"
      placeholder="Pin a dungeon…" autocomplete="off" value="${esc(routePin.q)}"${full ? " disabled" : ""}>
      <div class="combolist" id="routePinList" role="listbox" aria-label="Dungeons"${list.length || (routePin.open && !full) ? "" : " hidden"}>${list.length
        ? list.map((x, i) => `<div class="opt${i === routePin.at ? " on" : ""}" role="option" aria-selected="${i === routePin.at}" data-route-pin="${i}"><span>${esc(x.place)}${x.difficulty == null ? "" : ` D${x.difficulty}`}</span><span class="where">${esc(x.where)}</span></div>`).join("")
        : `<div class="none">No dungeon matches.</div>`}</div></div>
    <div style="margin-top: 8px">${chips}</div></div>`;
}

function routeToken(st) {
  const v = st.view, t = v.token, d = st.draft;
  const chips = t.chips.map(c => {
    const notes = [];
    if (!c.done && c.pinned) notes.push("pinned");
    const price = c.extraHours > 0 ? ` · +${timeWords(Math.max(1, Math.round(c.extraHours * 60)))}` : "";   // what the place added when fitted; nothing when it added nothing
    if (!c.done && c.run) notes.push(`${c.runWords}${price}`);
    else if (!c.done && c.from != null) notes.push(`route, ${c.from}–${c.to}${price}`);
    if (c.noNumbers) notes.push("no numbers");
    const note = notes.length ? ` (${notes.join(", ")})` : "";
    return `<span class="tchip${c.done ? " done" : ""}${notes.length && !c.noNumbers ? " on" : ""}" title="${esc(c.place)}">${c.done ? "✓ " : ""}${esc(c.short)}${note ? `<span class="dim">${esc(note)}</span>` : ""}</span>`;
  }).join("");
  const left = t.needed - t.done;
  const total = d.fitToken && left > 0 && t.switchWords ? ` · ${esc(t.switchWords)}` : "";   // the picked card's token time, the engine's words
  return `<div class="rbox"><div class="h" style="font-size: 15px">Next reinc token: ${Math.min(t.done, t.needed)} of ${t.needed}</div>
    <div class="ak" style="margin-top: 6px; font-size: 12.5px">${t.chips.length ? `Finish a crawl in any ${t.needed} of these ${t.chips.length} places to earn one. <span class="gold">◆</span> marks them on your route.` : "The places for this expansion's token aren't known yet."}</div>
    <div class="tchips">${chips}</div>
    <div class="ak" style="margin-top: 8px; font-size: 12.5px">Counted from your log: the game's own lines${t.done === 0 ? "; none yet" : ""}.${t.noNumbers.length ? ` No numbers at your levels for ${esc(t.chips.filter(c => c.noNumbers).map(c => c.short).join(", "))}, so they can't be fitted.` : ""}</div>
    ${left > 0 ? `<div class="row" style="gap: 10px; margin-top: 10px"><button class="switch" role="switch" aria-checked="${d.fitToken}" aria-label="Fit the rest into this relevel" data-route-fit="${!d.fitToken}"></button>
      <span class="ak">Fit the rest into this relevel${total}</span></div>` : ""}</div>`;
}

/**
 * The strip's x positions. A run has its own slot of 28 px (24 px and a 2 px gap each side) taken from the whole bar's width: a level's place is its share of what
 * is left, plus the slots of the runs before it. Returns a calc() term for the left of `L`, after the runs played at L (a leg starting there) or before them (a leg ending there).
 */
function stripX(v, runs, L, afterRuns) {
  const before = runs.filter(r => r.from < L).length + (afterRuns ? runs.filter(r => r.from === L).length : 0);
  return `((100% - ${runs.length * 28}px) * ${(L - v.from) / (v.to - v.from)} + ${before * 28}px)`;
}

/** A run on the strip: its own 24 px segment in its own slot, a 2 px gap of the card colour each side; after the ding it sits in the room at the bar's right end. */
function runSegment(l, v, runs, color) {
  const title = `${l.name} ◆, ${l.at}`;
  const edge = "box-shadow: 0 0 0 2px var(--panel)" + (l.pinned ? ", 0 0 0 3.5px var(--gold)" : "");
  const place = l.ding ? `left: calc(100% + 4px); width: 24px` : `left: calc(${stripX(v, runs, l.from, false)} + 2px); width: 24px`;
  return `<div class="leg run" title="${esc(title)}" style="${place}; ${edge}; background-color: ${color}"><span class="lb">◆</span></div>`;
}

function routeAnswer(st) {
  const v = st.view, span = v.to - v.from, pct = L => (L - v.from) / span * 100;
  const travel = v.travel, mins = Math.round(v.travelHours * 60);
  const moves = v.moves === 0 ? "No moves between places" : `${plural(v.moves, "move")} · ≈ ${timeWords(mins)} (${Math.round(travel.minutes)} min a move, ${travel.yours ? "from your logs" : "a guess until your logs have 5 moves"})`;
  const COLORS = ROUTE_COLORS;
  const legs = v.legs, plain = legs.filter(l => !l.run), ding = legs.some(l => l.run && l.ding), runs = legs.filter(l => l.run && !l.ding);   // a run sits on its level's tick and adds none; one after the ding has its own room
  const ticks = [v.from, ...plain.map(l => l.to).filter(L => L > v.from && L < v.to)];
  const gaps = v.gaps ?? [], covered = span - gaps.length;
  const mark = l => `${l.token ? " ◆" : ""}${l.pinned ? " (pinned)" : ""}`;
  return `<div class="row" style="align-items: baseline; flex-wrap: wrap; gap: 12px"><span class="ask-big num">≈ ${timeWords(v.hours * 60)}</span>
      <span class="muted" style="font-size: 16px">${v.from}–${v.to} on ${esc(v.name)}</span>
      ${gaps.length ? `<span class="num warn" style="font-size: 16px; font-weight: 650">for ${covered} of ${span} levels</span>` : ""}</div>
    <div class="muted" style="font-size: 13px">${esc(moves)}</div>
    ${v.worldNow?.why ? `<div class="ak" style="font-size: 13px">${esc(v.worldNow.why)}</div>` : ""}
    ${v.choice === "seeTheWorld" ? "" : `<div class="row" style="gap: 10px; margin-top: 8px; align-items: center"><button class="switch" role="switch" aria-checked="${st.draft.try}" aria-label="Try a place with few visits now and then" data-route-try="${!st.draft.try}"></button>
      <span class="ak">Try a place with few visits now and then${v.tryPrice && st.draft.try ? ` · ${esc(v.tryPrice)}` : ""}${infoTip("tryPlaces")}</span></div>`}
    ${gaps.length ? `<div class="warn" style="font-size: 13px">No numbers ${esc(gapWords(gaps))}: the hours leave ${gaps.length === 1 ? "that level" : "those levels"} out.</div>` : ""}
    <div class="askbar" role="img" aria-label="${esc(legs.map(l => l.run ? `${l.name} ${l.at}` : `${l.name} ${l.from} to ${l.to}`).join(", "))}"><div class="track"></div>
      <div class="barin"${ding ? ` style="width: calc(100% - 28px)"` : ""}>
      ${legs.map((l, i) => l.run ? runSegment(l, v, runs, COLORS[i % COLORS.length]) : `<div class="leg${l.pinned ? " pin" : ""}${l.difficulty === 0 ? " d0" : ""}${l.try ? " try" : ""}" title="${esc(l.name + mark(l))}, levels ${l.from}–${l.to}" style="left: calc(${stripX(v, runs, l.from, true)} + 1px); width: calc(${stripX(v, runs, l.to, false)} - ${stripX(v, runs, l.from, true)} - 2px); background-color: ${COLORS[i % COLORS.length]}"><span class="lb">D${l.difficulty}${l.try ? " try" : ""}${l.token ? " ◆" : ""}</span></div>`).join("")}
      ${gaps.map(L => `<div class="gap" title="Level ${L} to ${L + 1}: no numbers" style="left: calc(${stripX(v, runs, L, true)} + 1px); width: calc(${stripX(v, runs, L + 1, false)} - ${stripX(v, runs, L, true)} - 2px)"></div>`).join("")}
      ${[...ticks, v.to].map(L => `<span class="t num" style="left: calc((${stripX(v, runs, L, false)} + ${stripX(v, runs, L, true)}) / 2); transform: translateX(${L === v.from ? "0" : L === v.to ? "-100%" : "-50%"})">${L}</span>`).join("")}</div></div>
    <div>${legs.map((l, i) => `<div class="askleg"><span class="dot" style="background: ${COLORS[i % COLORS.length]}"></span>
      <div style="min-width: 0"><div style="font-weight: 650; font-size: 14px">${esc(l.name)}${mark(l)}${l.try ? ` <span class="tag try">try</span>` : l.know ? ` <span class="tag try">${esc(l.know)}</span>` : ""}</div><div class="ak">${l.run ? esc(l.words) : `Levels ${l.from}–${l.to}`} · ${l.try ? esc(l.tryWords) : esc(l.source)}${l.price ? ` · ${esc(l.price)}` : ""}${l.note ? ` · ${esc(l.note)}` : ""}</div></div>
      <div><div class="num" style="font-weight: 650; font-size: 14px">${l.try ? "≈ " : ""}${timeWords(l.hours * 60)}</div><div class="ak">time</div></div>
      <div><div class="num" style="font-size: 14px">${l.ding ? "—" : l.levelsPerHour != null ? (l.ratesRough ? "≈ " : "") + fmt(l.levelsPerHour) : ""}</div><div class="ak">levels/h</div></div>
      <div><div class="num" style="font-size: 14px">${l.t5PerHour != null ? (l.ratesRough ? "≈ " : "") + Math.round(l.t5PerHour) : ""}</div><div class="ak">T5-eq/h</div></div></div>`).join("")}</div>${capThenLine(st)}`;
}

/** The engine's leg past the ding for the draft's choice (the answer's capLegs), with Home's fill for the words; null with none. */
function capLegOf(st) {
  const cf = data.reinc?.homeNow?.capFill, legs = st.view?.capLegs;
  if (!cf || !legs) return null;
  return legs[st.draft.choice] ?? legs.balanced ?? null;
}

/** The whole answer card: pins and the token side by side, the route, and Use this route. */
function askRoute(a) {
  const st = routeState(), v = st.view;
  const bar = capLegOf(st);
  if (bar && data.reinc.homeNow.mode === "farming" && !v.legs.length) return `<div class="h2">${esc(data.reinc.homeNow.capFill.cap)}'s bar</div><div class="rans">${capStrip(data.reinc.homeNow.capFill, bar)}</div>`;   // at the cap: the route is the bar's leg alone
  if (routeNote && routeNoteFor !== routeKey(routeEntry(data.route))) routeNote = null;   // the route in force changed (Settings, another copy): the note is about another route
  if (!v.legs.length && !(v.gaps ?? []).length)
    return `<div class="h2">No route yet</div><div class="muted">Neither your logs nor the players who share have numbers at levels ${v.from}–${v.to} yet. A route shows here as they arrive.</div>`;
  const ready = !st.dirty ? data.route.neverChose : !!st.shown;
  const m = routeMoved(), b = routeBase();
  const line = routeNote && !st.dirty ? null
    : st.waiting ? "Working it out…"
    : m ? `A look at ${m.from}–${m.to}: ${st.dirty ? `once you use it, Home follows ${ROUTE_WORDS[st.draft.choice] ?? st.view.rows?.find(r => r.switchLevel === st.draft.switchLevel)?.name ?? st.view.name}` : "Home follows your route"} from ${b.from} to ${b.to}.`
    : st.dirty ? "Home follows it once you use it." : data.route.neverChose ? "Home follows it." : data.route.fromHere ? "This is your route: Home follows it from your next relevel." : "This is your route: Home follows it.";
  const fh = data.route.fromHere ? `<div class="dim" style="font-size: 12px; margin-bottom: 8px">This relevel follows ${esc(data.route.fromHere.words)} (picked on Home).</div>` : "";
  return `${fh}${routeCards(st)}
    <div class="rtwo">${routePinBox(st)}${routeToken(st)}</div>
    <div class="rans${st.waiting ? " stale" : ""}">${routeAnswer(st)}</div>
    <div class="row" style="gap: 12px; align-items: center; margin-top: 4px"><button class="btn primary" data-route-use="1"${ready ? "" : " disabled"}>Use this route</button>
      ${line == null ? `<span class="warn" style="font-size: 12.5px">${esc(routeNote)}</span>` : `<span class="ak" style="font-size: 12.5px">${esc(line)}</span>`}</div>`;
}

/** After each Ask render: the pin box keeps its focus and caret while typing (a data message redraws the page). */
function routeAfterRender() {
  const box = document.getElementById("routePinBox");
  if (box && routePin.focus) { box.focus(); const n = box.value.length; try { box.setSelectionRange(n, n); } catch { } }
}

(() => {
  const body = $("#askBody");
  const pick = i => {
    const x = routePinMatches()[i];
    if (!x) return;
    const { draft } = routeState();
    routePin.q = ""; routePin.open = false; routePin.at = 0;
    routeSet({ pins: [...draft.pins.filter(p => !sameText(p.place, x.place)), { place: x.place, difficulty: x.difficulty }] });
  };
  body.addEventListener("input", e => {
    if (e.target.id !== "routePinBox") return;
    routePin.q = e.target.value; routePin.open = true; routePin.at = 0; routePin.focus = true; renderAsk();
  });
  body.addEventListener("focusin", e => { if (e.target.id === "routePinBox" && !routePin.open) { routePin.open = true; routePin.focus = true; renderAsk(); } });
  // Ask's redraw replaces the box, and the browser tells the old one it lost focus (askRedrawing, ask.js): that isn't the player leaving.
  body.addEventListener("focusout", e => {
    if (e.target.id !== "routePinBox" || askRedrawing) return;
    routePin.focus = false;
    setTimeout(() => { if (!routePin.focus && routePin.open) { routePin.open = false; renderAsk(); } }, 150);
  });
  body.addEventListener("keydown", e => {
    if (e.target.id !== "routePinBox") return;
    const n = routePinMatches().length;
    if (e.key === "ArrowDown") { routePin.at = Math.min(n - 1, routePin.at + 1); renderAsk(); e.preventDefault(); }
    else if (e.key === "ArrowUp") { routePin.at = Math.max(0, routePin.at - 1); renderAsk(); e.preventDefault(); }
    else if (e.key === "Enter") { pick(routePin.at); e.preventDefault(); }
    else if (e.key === "Escape") { routePin.open = false; renderAsk(); }
  });
  body.addEventListener("mousedown", e => { if (e.target.closest("[data-route-pin]")) { e.preventDefault(); routePin.focus = true; } });
  body.addEventListener("click", e => {
    const b = e.target.closest("[data-route-choice],[data-route-use-row],[data-route-other],[data-route-pin],[data-route-unpin],[data-route-fit],[data-route-try],[data-route-use],[data-route-step],[data-route-range]");
    if (!b || !data?.route) return;
    const d = b.dataset;
    if (d.routeStep) { askFocus = `[data-route-step="${d.routeStep}"][data-d="${d.d}"]`; routeStep(d.routeStep, Number(d.d)); }
    else if (d.routeRange) { const [f, t] = d.routeRange.split(",").map(Number); askFocus = `[data-route-range="${d.routeRange}"]`; routeSetRange(f, t); }
    else if (d.routeChoice) routeSet({ choice: d.routeChoice, switchLevel: null });
    else if (d.routeUseRow) { routeSet({ choice: "row", switchLevel: Number(d.routeUseRow) }); routeUse(); }
    else if (d.routeOther) { routeOther = !routeOther; renderAsk(); }
    else if (d.routePin) pick(Number(d.routePin));
    else if (d.routeUnpin) { const { draft } = routeState(); routeSet({ pins: draft.pins.filter(p => !sameText(p.place, d.routeUnpin)) }); }
    else if (d.routeFit) routeSet({ fitToken: d.routeFit === "true" });
    else if (d.routeTry) routeSet({ try: d.routeTry === "true" });
    else if (d.routeUse) { if (routeDraft && routePrev?.key === routeAskKey(routeDraft)) routeUse(); else if (!routeDraft && data.route.neverChose) routeUse(routeState().draft); }
  });
})();

/** Under the route's strip, for a trio that levels on: "Then fill 50's bar before 12-08: ≈ 1.3 h at Kedge Keep D0." (the draft's choice; each card's hours stay to the ding). */
function capThenLine(st) {
  const cf = data.reinc?.homeNow?.capFill, leg = capLegOf(st);
  if (cf?.plan !== "levelsOn" || capNotOwned(cf) || !leg || st.view.to < cf.cap) return "";
  return `<div class="dim" style="font-size: 12px; margin-top: 8px">Then fill ${cf.cap}'s bar before ${cf.day?.slice(5)}${leg.hours != null && leg.place ? `: ${capLegWords(leg)} at ${esc(leg.place)}` : ""}.</div>`;
}

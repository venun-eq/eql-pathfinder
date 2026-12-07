// Plan → Leveling's edits (docs/specs/trio-edits-page.md): ▲ ▼, Back to Pathfinder's, the left-class lines and Change…'s popover.
// campaign.js's campLevelingTab draws the board and calls these; every number here is the engine's (reinc.levelingBoard, the preview's answer).

let lvOpen = null;       // the open Change…: { number, own, picked, pickTrio, pickFor, answer, waiting }
let lvN = 0;             // the number of the last question posted; an answer with a lower one is stale and dropped
let lvBusy = false;      // a move, save or Back is on its way: the board stays as it was, faded
let lvFail = false;      // the save never came back
let lvTimer = 0;
let lvSent = 0;          // the number of the last change posted; the window answers with it (settings.levelingAnswered)
const lvAnswered = () => data?.settings?.levelingAnswered ?? 0;

const lvList = a => a.length < 2 ? (a[0] ?? "") : a.slice(0, -1).join(", ") + " and " + a.at(-1);
const lvSame = (a, b) => a.length === b.length && [...a].sort().join() === [...b].sort().join();
const lvRows = () => data?.reinc?.levelingBoard?.rows ?? [];
const lvTiles = () => (data?.reinc?.levelingBoard?.columns ?? []).flatMap(c => c.tiles);

/** A change was posted: the board stays as it was, faded, until the page data answers it (lvOnData); if nothing comes, the save failed. */
function lvSend(kind, extra) {
  lvBusy = true; lvFail = false;
  lvSent = Math.max(lvSent, lvAnswered()) + 1;   // past any the window has answered, after a reload too
  clearTimeout(lvTimer);
  lvTimer = setTimeout(() => { if (lvBusy) { lvBusy = false; lvFail = true; if (page === "campaign") renderCampaign(); } }, 8000);
  post(kind, { ...extra, n: lvSent });
  renderCampaign();
}
/** New page data: only the answer to the change posted unfades the board, and a late one clears "wasn't saved"; a refresh that went out before the change keeps the board faded. */
function lvOnData() {
  if (lvAnswered() < lvSent) return;
  lvBusy = false; lvFail = false;
  clearTimeout(lvTimer);
}

/** ▲ ▼ and Change… for a row; none of the arrows when there is one row. */
function lvRowButtons(r, rows) {
  const tip = (word, h) => h == null ? word : `${word}: ${timeWords(h * 60)} ${h > 0 ? "more" : "less"}`;
  const arrow = (up, ch, h, off) => { const t = tip(up ? "Move up" : "Move down", h); return `<button class="iconbtn" data-lv="move" data-n="${r.number}" data-up="${up}" title="${t}" aria-label="${t}"${off ? " disabled" : ""}>${ch}</button>`; };
  return (rows.length > 1 ? arrow(true, "▲", r.moveUp, r.number === 1) + arrow(false, "▼", r.moveDown, r.number === rows.length) : "")
    + `<button class="btn sm" data-lv="change" data-n="${r.number}" aria-expanded="${lvOpen?.number === r.number}">${lvOpen?.number === r.number ? "Close" : "Change…"}</button>`;
}

/** The order's heading: Pathfinder's order, or yours with the way back; the lines for classes play took off a changed trio. */
function lvHeading(b) {
  if (b.pathfindersOrder) return `<span class="dim" style="font-size: 12px">Pathfinder's order: the fewest hours${lvBusy ? ` <span class="chip">updating…</span>` : ""}</span>`;
  return `<span style="font-size: 12px"><span class="dim">Your order</span> · <button class="link" data-lv="back">Back to Pathfinder's</button>${lvBusy ? ` <span class="chip">updating…</span>` : ""}</span>`;
}
function lvAfterHeading(b) {
  const groups = new Map();
  for (const x of b.left ?? []) { const k = x.earnedOn + "|" + x.left; groups.set(k, [...(groups.get(k) ?? []), x.member]); }
  const lines = [...groups].map(([k, ms]) => { const [on, left] = k.split("|"); return `<div class="dim" style="font-size: 12.5px; margin-top: 4px">You leveled ${esc(lvList(ms))} on ${esc(on)}, so it left your ${esc(left)}.</div>`; });
  return (lvFail ? `<div class="warn" style="font-size: 12.5px; margin-top: 4px">Your change wasn't saved. Try again.</div>` : "") + lvBoth(lines);
}
const lvBoth = lines => lines.join("");

/** The price in the total, after the hours. */
const lvPrice = b => b.extraHours == null ? "" : ` · ${timeWords(Math.abs(b.extraHours) * 60)} ${b.extraHours > 0 ? "more" : "less"} than Pathfinder's order`;

/** The Next card's line when the player's first row costs more than Pathfinder's. */
function lvMovedNote(b, r1, raceName) {
  if (b.movedByRace) {
    const s = r1.stretches, lone = s[0], after = s[1]?.who.filter(x => !lone.who.includes(x)) ?? [];
    return `You moved it first. ${esc(raceName)} earns first on any trio, so it climbs ${lone.from}→${lone.to} alone${after.length ? ` before ${esc(lvList(after))} earn` : ""}.`;
  }
  return `You moved it first. Pathfinder's order plays ${esc(b.pathfindersFirst)} first, ${timeWords((b.movedHours ?? 0) * 60)} less in all.`;
}

// ---- Change…: a popover under its row, as Swap…'s
function lvPopEl() {
  let el = $("#lvPop");
  if (!el) {
    el = document.createElement("div");
    el.id = "lvPop"; el.className = "camp-pop"; el.hidden = true;
    el.addEventListener("click", e => { const t = e.target.closest("button"); if (t) lvClick(t); });
    document.body.appendChild(el);
  }
  return el;
}
const lvUnpad = () => { const m = $("#main"); if (m) m.style.paddingBottom = ""; };
function lvClose(refocus) {
  const n = lvOpen?.number;
  lvOpen = null; lvUnpad();
  const el = $("#lvPop"); if (el) { el.hidden = true; el.innerHTML = ""; }
  if (page === "campaign") renderCampaign();
  if (refocus && n) $(`[data-lv="change"][data-n="${n}"]`)?.focus();
}
function lvOpenFor(number) {
  if (lvOpen?.number === number) return lvClose(true);
  const row = lvRows().find(r => r.number === number); if (!row) return;
  const own = row.trio.split("/");
  lvOpen = { number, own, picked: own.slice(), pickTrio: null, pickFor: [], answer: null, waiting: false };
  post("levelingPick", { number, n: ++lvN });
  renderCampaign();
  lvPopEl().querySelector("button:not([disabled])")?.focus();
}
function lvAsk() {
  const o = lvOpen;
  if (o?.picked.length !== 3 || lvSame(o.picked, o.own)) { if (o) { o.answer = null; o.waiting = false; } return lvPaint(); }
  o.waiting = true;
  post("levelingPreview", { number: o.number, picked: o.picked, n: ++lvN });
  lvPaint();
}

onHost(e => {
  const k = e.data?.kind, o = lvOpen;
  if (k !== "levelingPick" && k !== "levelingPreview") return;
  if (!o || e.data.number !== o.number || e.data.n < lvN) return;
  if (k === "levelingPick") {
    const trio = e.data.answer?.trio;
    if (trio && lvSame(o.picked, o.own)) {
      o.pickTrio = trio; o.picked = trio.split("/");
      o.pickFor = o.own.filter(c => o.picked.includes(c) && lvTiles().some(t => t.code === c && !t.atCap));
      return lvAsk();
    }
    return;
  }
  if (!lvSame(e.data.answer?.picked ?? [], o.picked)) return;
  o.answer = e.data.answer; o.waiting = false;
  lvPaint();
});

function lvClick(t) {
  const d = t.dataset.lv, n = Number(t.dataset.n), o = lvOpen;
  if (d === "move") return lvSend("levelingMove", { number: n, up: t.dataset.up === "true", trio: lvRows().find(r => r.number === n)?.trio });
  if (d === "back") return lvSend("levelingBack");
  if (d === "change") return lvOpenFor(n);
  if (!o) return;
  if (d === "cancel") return lvClose(true);
  if (d === "keep") { o.picked = o.own.slice(); o.pickTrio = null; return lvAsk(); }
  if (d === "cls") {
    const c = t.dataset.code, at = o.picked.indexOf(c);
    if (at >= 0) o.picked.splice(at, 1); else if (o.picked.length < 3) o.picked.push(c); else return;
    o.pickTrio = null; o.answer = null;
    return lvAsk();
  }
  if (d === "save") {
    const a = o.answer; if (!a?.saves || o.waiting) return;
    const number = o.number, picked = o.picked.slice(), trio = o.own.join("/");
    lvOpen = null; lvUnpad(); const el = $("#lvPop"); if (el) { el.hidden = true; el.innerHTML = ""; }
    return lvSend("levelingSave", { number, picked, trio });
  }
}

/** The popover's picture, from the board's tiles and the preview's answer. */
function lvPopHtml() {
  const o = lvOpen, b = data.reinc.levelingBoard, C = b.cap, tiles = lvTiles(), rows = b.rows;
  const hint = o.picked.length < 3 ? (o.picked.length === 2 ? "Pick 1 more" : "Pick three classes") : "Three picked: click one to drop it";
  const hoursWords = h => h == null ? "" : `≈ ${h.toFixed(1)} h`;
  const cell = c => {
    const t = tiles.find(x => !x.isRace && x.code === c.key), on = o.picked.includes(c.key);
    if (!t) return `<button class="cell lvc" disabled title="Pathfinder hasn't seen this class earn XP yet."><b>${esc(c.key)} –</b><span class="lt2">not seen</span></button>`;
    const under = t.atCap || t.number === o.number ? "" : t.number != null ? `on ${t.number}` : "no trio yet";
    return `<button class="cell lvc${on ? " now" : ""}" data-lv="cls" data-code="${esc(c.key)}" aria-pressed="${on}"><b>${esc(c.key)} ${t.atCap ? C : t.level}</b><span class="lt2">${under}&nbsp;</span></button>`;
  };
  let pre = "";
  const a = o.answer;
  if (o.picked.length === 3 && !lvSame(o.picked, o.own)) {
    if (a) {
      const atCapAll = o.picked.every(c => tiles.some(t => t.code === c && t.atCap));
      if (!a.saves && atCapAll) pre = `<div class="dim" style="margin-top: 10px">All three are at ${C}: this trio has nothing to level.</div>`;
      else if (a.row) {
        const merged = [];
        for (const s of a.row.stretches) { const p = merged.at(-1); if (p && p.who.join() === s.who.join() && p.to === s.from) p.to = s.to; else merged.push({ ...s }); }
        const climb = merged.map(s => `${lvList(s.who)} ${s.from}→${s.to}`).join(", then ");
        const other = rows.find(r => r.number !== o.number && r.trio === a.row.trio);
        const lines = [];
        const mover = c => c.length === 1 ? "moves" : "move";
        if (other) {
          const going = o.own.filter(c => o.picked.includes(c));
          lines.push(`${a.row.trio} is already ${other.number}: ${lvList(going)} ${mover(going)} there${a.leaves ? ", and this row leaves the order" : ""}.`);
        } else {
          const byFrom = new Map();
          for (const m of a.moves) byFrom.set(m.from, [...(byFrom.get(m.from) ?? []), m.member]);
          for (const [from, ms] of byFrom) lines.push(`${lvList(ms)} ${mover(ms)} here from ${from}.`);
        }
        for (const g of a.gone) if (g !== o.own.join("/")) lines.push(`${g} leaves the order: nothing below ${C} is left on it.`);
        const yours = a.hoursBefore != null && a.hoursAfter != null && a.hoursBefore.toFixed(1) !== a.hoursAfter.toFixed(1) ? `Your order: ${hoursWords(a.hoursBefore)} → ${hoursWords(a.hoursAfter)}` : "";
        pre = `<div style="margin-top: 10px"><b>${esc(a.row.trio)}</b>: ${esc(climb)}${a.row.hours != null ? ` · <span class="nw">${hoursWords(a.row.hours)}</span>` : ""}</div>`
          + lines.map(x => `<div class="dim" style="font-size: 12.5px; margin-top: 2px">${esc(x)}</div>`).join("")
          + (yours ? `<div class="dim" style="font-size: 12.5px; margin-top: 2px">${yours}</div>` : "");
      }
    }
    if (pre && o.waiting) pre = `<div style="opacity: .5">${pre}</div>`;
  }
  const canSave = !!a?.saves && !o.waiting && o.picked.length === 3 && !lvSame(o.picked, o.own);
  return `<div role="dialog" aria-label="Change ${esc(o.own.join("/"))}">
    <div class="pop-h"><div><b>Change ${esc(o.own.join("/"))}</b>${o.waiting ? ` <span class="chip" style="margin-left: 6px">updating…</span>` : ""}</div><span class="dim" style="font-size: 12px">${hint}</span></div>
    ${o.pickTrio ? `<div class="dim" style="font-size: 12.5px; margin-bottom: 8px">Pathfinder's pick for ${esc(lvList(o.pickFor))}: the fewest hours. <button class="link" data-lv="keep">Keep ${esc(o.own.join("/"))}</button></div>` : ""}
    <div class="lvgrid">${data.reinc.classes.map(cell).join("")}</div>
    ${pre}
    <div style="display: flex; gap: 8px; justify-content: flex-end; margin-top: 12px"><button class="btn sm" data-lv="cancel">Cancel</button><button class="btn primary sm" data-lv="save"${canSave ? "" : " disabled"}>Save</button></div>
  </div>`;
}
let lvPopHtmlLast = "";
function lvPaint(fromScroll) {
  const o = lvOpen, el = lvPopEl();
  if (!o || page !== "campaign" || campTab !== "leveling" || !data?.reinc?.levelingBoard?.rows.some(r => r.number === o.number)) { if (o && page !== "campaign") lvOpen = null; el.hidden = true; lvPopHtmlLast = ""; lvUnpad(); return; }
  const html = lvPopHtml();
  if (html !== lvPopHtmlLast) {
    const inside = el.contains(document.activeElement), key = document.activeElement?.dataset?.code;
    el.innerHTML = lvPopHtmlLast = html;
    if (inside) (key ? el.querySelector(`[data-code="${CSS.escape(key)}"]`) : null)?.focus();
  }
  el.hidden = false;
  const anchor = $(`[data-lv="change"][data-n="${o.number}"]`); if (!anchor) { el.hidden = true; lvPopHtmlLast = ""; return; }
  let r = anchor.getBoundingClientRect();
  const w = Math.min(640, innerWidth - 24);
  el.style.width = w + "px";
  // Opens under its row: when that would run off the window, the page scrolls up first (not past the row's own place under the header), and only then does it open above.
  const need = r.bottom + 6 + el.offsetHeight - (innerHeight - 12), main = $("#main");
  if (!fromScroll && need > 0 && main) {
    // A short page can't scroll that far: it gets room under it while the popover is open.
    const want = Math.min(need, Math.max(0, r.top - 90)), room = main.scrollHeight - main.clientHeight - main.scrollTop;
    if (room < want) main.style.paddingBottom = (parseFloat(main.style.paddingBottom || 0) + want - room) + "px";
    main.scrollTop += want; r = anchor.getBoundingClientRect();
  }
  el.style.left = Math.max(12, Math.min(r.left + r.width - w, innerWidth - w - 12)) + "px";
  const h = el.offsetHeight, below = r.bottom + 6;
  el.style.top = (below + h <= innerHeight - 12 ? below : r.top - h - 6 >= 12 ? r.top - h - 6 : Math.max(12, innerHeight - h - 12)) + "px";
}
/** After campaign.js draws the page: the popover follows its button, or closes when the row or the tab is gone. */
function lvAfterRender() {
  if (lvOpen && (campTab !== "leveling" || !lvRows().some(r => r.number === lvOpen.number))) { lvOpen = null; lvPopHtmlLast = ""; }
  lvPaint();
}
document.addEventListener("click", e => { const t = e.target.closest("#campBody [data-lv]"); if (t) lvClick(t); });
document.addEventListener("mousedown", e => { if (lvOpen && !$("#lvPop")?.contains(e.target) && !e.target.closest('[data-lv="change"]')) lvClose(); });
document.addEventListener("keydown", e => { if (e.key === "Escape" && lvOpen) lvClose(true); });
$("#main")?.addEventListener("scroll", () => { if (lvOpen) lvPaint(true); }, { passive: true });

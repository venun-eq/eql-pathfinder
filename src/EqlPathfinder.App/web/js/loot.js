"use strict";
// ---------------------------------------------------------------- loot
// Every pickup arrives separately (it's the biggest list), only while this page is open: {t, k: 0 mote / 1 fragment,
// r: tier 1-10, n: count, v: its Major-eq, c: from a Reward Chest, s: source, p: place, i: inside an instance visit}.
let lootRows = null, lastLoot = null, dropLimit = 300;
let dropView = store.get("drops", "frag"), lootZone = store.get("lootZone", ""), lootSource = store.get("lootSource", "all");
let lootTime = store.get("lootTime", "all"), lootMeasure = store.get("lootMeasure", "count");
const MOTE_COLOR = "#7d8894";
const t5Each = v => v >= 1 ? String(v) : "1/" + Math.round(1 / v);
const big = v => v >= 10000 ? fmt(v / 1000, 0) + "k" : v >= 1000 ? fmt(v / 1000, 1).replace(/\.0$/, "") + "k" : String(Math.round(v));

/** What the engine answered for the filter (LootTiles.Of): tiles, the tier table and places; null until it does. */
let lootTiles = null, lootTilesN = 0, lootAppliedN = 0, lootAsked = null;
/** Asks the window for the tiles of the filter as it stands, again when `force`: the numbers are the engine's, the page draws them. */
function askLootTiles(force) {
  const f = { time: lootTime, zone: lootZone, source: lootSource }, k = JSON.stringify(f);
  if (!force && k === lootAsked) return;
  lootAsked = k;
  post("lootTiles", { ...f, n: ++lootTilesN });
}

function renderLoot() {
  if (!data) return;
  askLootTiles();
  const A = lootTiles?.tiles ?? null;
  const full = lootRows != null && A != null;
  const waiting = A == null, behind = lootTilesN > lootAppliedN;   // no answer yet: the numbers are unknown, not zero; a newer filter is posted: the old ones fade
  const wait = `<tr><td class="empty" colspan="COLS">Loading every pickup…</td></tr>`;
  ["#lootTiles", "#lootChart", "#ledgerTable"].forEach(sel => $(sel).classList.toggle("stale", waiting || behind));
  // The list's window starts where the engine says it does (its clock, not the page's).
  const since = A?.since ? Date.parse(A.since) : null;
  const keepRow = x => (!since || Date.parse(x.t) >= since) && (!lootZone || x.p === lootZone) && (lootSource === "all" || (lootSource === "chest") === !!x.c);
  $("#lootSince").textContent = lootTiles?.loggedSince ? `Looted since your logs began, ${dt(lootTiles.loggedSince)}` : "";
  $("#lootStatus").textContent = full ? "" : "loading every pickup…";
  ["lootZone"].forEach(id => $("#" + id).disabled = !full);
  [["#lootSourceSeg", lootSource], ["#lootTimeSeg", lootTime], ["#lootMeasureSeg", lootMeasure], ["#dropSeg", dropView]].forEach(([sel, v]) =>
    $$(sel + " button").forEach(b => { const on = (b.dataset.v ?? b.dataset.drops) === v; b.classList.toggle("on", on); b.setAttribute("aria-pressed", on); b.disabled = !full && sel !== "#lootMeasureSeg" && sel !== "#dropSeg"; }));

  // Per tier, as the engine counted them (tier 0 is a blank so a pickup's tier is its index).
  const T = [{ tier: 0, name: TIERS[0], value: 0, motes: 0, frags: 0, chestMotes: 0, chestFrags: 0, killItems: 0, chestItems: 0, t5: 0, moteT5: 0, fragT5: 0 },
    ...(A?.tiers ?? []).map(t => ({ tier: t.tier, name: t.name, value: t.value, motes: t.motes, frags: t.fragments, chestMotes: t.chestMotes, chestFrags: t.chestFragments,
      killItems: t.killItems, chestItems: t.chestItems, t5: t.t5, moteT5: t.moteT5, fragT5: t.fragmentT5 }))];
  const kills = A?.kills ?? 0, crawls = A?.crawls ?? 0, items = A?.items ?? 0, total = A?.total ?? 0, fragN = A?.fragments ?? 0, fragT5 = A?.fragmentT5 ?? 0;
  const ratedH = A?.ratedHours ?? 0, ratedT5 = A?.ratedT5 ?? 0;
  const live = T.slice(1);
  $("#lootTiles").innerHTML = waiting ? ["Major-eq · motes and fragments", "fragments", "Major-eq of it above Major", "from Reward Chests"].map(k => `<div class="stat"><div class="v num"><span class="dim">—</span></div><div class="k">${k}</div></div>`).join("") : [
    [`<span class="gold">${fmt(total, 0)}</span>`, `Major-eq${infoTip("t5eq")} · ${items.toLocaleString()} motes and fragments`],
    [`${fragN}`, `fragments · ${fmt(fragT5, 0)} Major-eq`],
    [fmt(A?.highT5 ?? 0, 0), "Major-eq of it above Major"],
    ratedH > 0 ? [
                  `<span class="gold">${fmt(ratedT5 / ratedH, 0)}</span>`, `Major-eq per active hour in instances (${fmt(ratedH, 1)} h)`]
                  : [total ? fmt((A?.chestT5 ?? 0) / total * 100, 0) + "%" : "—", "from Reward Chests"],
  ].map(([v, k]) => `<div class="stat"><div class="v num">${v}</div><div class="k">${k}</div></div>`).join("");

  // Zone list: every place you've looted, most Major-eq first (the engine's order).
  if (full) {
    const opts = A.places.map(p => [p.place, p.t5]);
    const sel = $("#lootZone");
    if (sel.dataset.n !== String(opts.length)) {
      sel.innerHTML = `<option value="">Everywhere</option>` + opts.map(([k, v]) => `<option value="${esc(k)}">${esc(k)} · ${fmt(v, 0)} Major-eq</option>`).join("");
      sel.dataset.n = String(opts.length);
    }
    sel.value = lootZone;
    if (sel.value !== lootZone) { lootZone = ""; sel.value = ""; }
  }

  // Table: counts and how often each tier drops.
  const rate = (n, d) => d > 0 && n > 0 ? (n / d < 0.1 ? fmt(n / d, 3) : n / d < 10 ? fmt(n / d, 2) : fmt(n / d, 1)) : "";
  $("#rateNote").textContent = full ? (kills ? `${kills.toLocaleString()} kills and ${plural(crawls, "finished crawl")} in instances behind the rates` : "no instance kills in this selection") : "";
  const shown = live.filter(t => t.motes + t.frags > 0).sort((a, b) => b.tier - a.tier);
  $("#ledgerTable thead").innerHTML = `<tr><th class="l">Tier</th><th>Major-eq each</th><th>Motes</th><th>Fragments</th><th>% of items</th><th>Per 100 kills</th><th>Per crawl (chest)</th><th>Major-eq</th></tr>`;
  $("#ledgerTable tbody").innerHTML = shown.length ? shown.map(t => `<tr>
      <td class="l">${t.tier >= 6 ? "<b>" + esc(t.name) + "</b>" : esc(t.name)}</td><td class="dim">${t5Each(t.value)}</td>
      <td>${t.motes ? t.motes.toLocaleString() : ""}</td><td class="gold">${t.frags || ""}</td>
      <td class="dim">${items ? fmt((t.motes + t.frags) / items * 100, (t.motes + t.frags) / items < 0.01 ? 2 : 1) + "%" : ""}</td>
      <td>${full ? rate(t.killItems * 100, kills) : ""}</td><td>${full ? rate(t.chestItems, crawls) : ""}</td>
      <td>${fmt(t.t5, t.t5 < 10 ? 1 : 0)}</td></tr>`).join("") +
      `<tr style="font-weight: 650"><td class="l">Total</td><td></td><td>${live.reduce((a, t) => a + t.motes, 0).toLocaleString()}</td><td class="gold">${fragN}</td><td></td>
        <td>${full ? rate(live.reduce((a, t) => a + t.killItems, 0) * 100, kills) : ""}</td><td>${full ? rate(live.reduce((a, t) => a + t.chestItems, 0), crawls) : ""}</td><td>${fmt(total, 0)}</td></tr>`
    : waiting ? wait.replace("COLS", 8) : `<tr><td class="empty" colspan="8">Nothing looted in this selection.</td></tr>`;

  lastLoot = { T, kills, crawls, items };
  drawLootChart();

  // Drops
  const pool = (full ? lootRows.filter(keepRow) : []).filter(x => dropView === "frag" ? x.k === 1 : dropView === "high" ? x.r >= 6 : true);
  $("#dropTable thead").innerHTML = `<tr><th class="l">When</th><th class="l">What</th><th>Count</th><th>Major-eq</th><th class="l">From</th><th class="l">Where</th></tr>`;
  $("#dropTable tbody").innerHTML = pool.length ? pool.slice(0, dropLimit).map(x => {
    const frag = x.k === 1, v = x.v;
    return `<tr><td class="l">${dt(x.t)}</td><td class="l"><span class="tag ${frag ? "frag" : ""}">${frag ? "fragment" : "mote"}</span> ${x.r >= 6 ? "<b>" + esc(TIERS[x.r]) + "</b>" : esc(TIERS[x.r])}</td>
      <td>${x.n}</td><td class="${frag ? "gold" : ""}">${fmt(v, v < 1 ? 2 : 1)}</td><td class="l">${esc(x.s ?? "")}</td><td class="l dim">${esc(x.p ?? "")}</td></tr>`;
  }).join("") : !full ? wait.replace("COLS", 6) : `<tr><td class="empty" colspan="6">Nothing here in this selection.</td></tr>`;
  const n = pool.reduce((a, x) => a + x.n, 0);
  $("#dropCount").textContent = !full ? "" : `${pool.length.toLocaleString()} pickups · ${n.toLocaleString()} ${dropView === "frag" ? "fragments" : "items"}`;
  $("#dropMore").innerHTML = pool.length > dropLimit ? `<button class="btn" id="dropMoreBtn">Show ${Math.min(500, pool.length - dropLimit)} more (${(pool.length - dropLimit).toLocaleString()} left)</button>` : "";
}

/** Grouped bars per tier, motes and fragments side by side; counts on a log scale so the rare tiers stay visible. */
function drawLootChart() {
  const host = $("#lootChart");
  if (!host || !lastLoot || page !== "loot") return;
  const w = host.clientWidth;
  if (w < 240) return;
  const { T, kills, crawls, items } = lastLoot;
  const tiers = T.slice(1), count = lootMeasure === "count";
  const val = (t, frag) => count ? (frag ? t.frags : t.motes) : (frag ? t.fragT5 : t.moteT5);
  const max = Math.max(...tiers.flatMap(t => [val(t, false), val(t, true)]), 0);
  $("#lootScaleNote").textContent = count ? "· count, log scale: each gridline is 10× the one below" : "· Major-equivalent";
  if (!lootTiles) { host.innerHTML = `<div class="empty">Loading every pickup…</div>`; return; }
  if (max <= 0) { host.innerHTML = `<div class="empty">Nothing looted in this selection.</div>`; return; }
  const H = 290, L = 46, R = 10, Tp = 24, B = 34, pw = w - L - R, ph = H - Tp - B;
  let top, Y, ticks;
  if (count) {
    top = 10 ** Math.max(1, Math.ceil(Math.log10(max)));
    const lo = 0.5;
    Y = v => v <= 0 ? 0 : Math.log10(v / lo) / Math.log10(top / lo) * ph;
    ticks = []; for (let t = 1; t <= top; t *= 10) ticks.push(t);
  } else {
    const p = 10 ** Math.floor(Math.log10(max)), m = max / p;
    top = (m <= 1 ? 1 : m <= 2 ? 2 : m <= 5 ? 5 : 10) * p;
    Y = v => v / top * ph;
    ticks = [0, top / 4, top / 2, top * 3 / 4, top];
  }
  const gw = pw / tiers.length, bw = Math.min(28, gw * 0.3);
  const bar = (x, h) => { const y = Tp + ph - h, r = Math.min(4, h / 2, bw / 2); return `M${x},${Tp + ph}V${y + r}Q${x},${y} ${x + r},${y}H${x + bw - r}Q${x + bw},${y} ${x + bw},${y + r}V${Tp + ph}Z`; };
  let s = `<svg width="${w}" height="${H}" viewBox="0 0 ${w} ${H}" role="img" aria-label="Motes and fragments by tier, ${count ? "count on a log scale" : "in Major-equivalent"}. The table below has the numbers.">`;
  for (const t of ticks) { const y = Tp + ph - Y(t); s += `<line x1="${L}" x2="${w - R}" y1="${y}" y2="${y}" stroke="#262f3a"/><text x="${L - 8}" y="${y + 4}" fill="#8d959e" font-size="11" text-anchor="end">${big(t)}</text>`; }
  s += `<line x1="${L}" x2="${w - R}" y1="${Tp + ph}" y2="${Tp + ph}" stroke="#3a4552"/>`;
  tiers.forEach((t, i) => {
    const cx = L + gw * i + gw / 2;
    [[false, cx - bw - 1, MOTE_COLOR], [true, cx + 1, "var(--gold)"]].forEach(([frag, x, color]) => {
      const v = val(t, frag);
      if (v <= 0) return;
      const h = Math.max(2, Y(v));
      s += `<path d="${bar(x, h)}" fill="${color}"/>`;
      s += `<text x="${x + bw / 2}" y="${Tp + ph - h - 5}" fill="#c9cfd6" font-size="10.5" text-anchor="middle">${count ? big(v) : fmt(v, v < 10 ? 1 : 0)}</text>`;
    });
    s += `<text x="${cx}" y="${H - 12}" fill="${t.tier >= 6 ? "#ece7da" : "#a9b1ba"}" font-size="11.5" text-anchor="middle"${t.tier >= 6 ? ' font-weight="600"' : ""}>${esc(t.name)}</text>`;
    s += `<rect class="hitTier" data-tier="${t.tier}" x="${L + gw * i}" y="${Tp}" width="${gw}" height="${ph + 20}" fill="transparent"/>`;
  });
  host.innerHTML = s + "</svg>";
  const tip = $("#tip");
  host.querySelectorAll(".hitTier").forEach(r => {
    r.addEventListener("mousemove", e => {
      const t = T[Number(r.dataset.tier)];
      const all = t.motes + t.frags;
      tip.innerHTML = `<div style="font-weight: 600; margin-bottom: 4px">${esc(t.name)} · ${t5Each(t.value)} Major-eq each</div>
        <div class="r"><i style="background: ${MOTE_COLOR}"></i>motes<span style="margin-left: auto; padding-left: 12px" class="num">${t.motes.toLocaleString()}</span></div>
        <div class="r"><i style="background: var(--gold)"></i>fragments<span style="margin-left: auto; padding-left: 12px" class="num">${t.frags.toLocaleString()}</span></div>
        <div class="r dim">${items ? fmt(all / items * 100, all / items < 0.01 ? 2 : 1) : 0}% of items · ${fmt(t.t5, 1)} Major-eq</div>
        ${kills ? `<div class="r dim">${fmt(t.killItems / kills * 100, 2)} per 100 kills · ${crawls ? fmt(t.chestItems / crawls, 2) : "—"} per crawl from chests</div>` : ""}`;
      tip.hidden = false;
      tip.style.left = Math.min(e.clientX + 14, window.innerWidth - tip.offsetWidth - 8) + "px";
      tip.style.top = Math.max(8, e.clientY - tip.offsetHeight - 10) + "px";
    });
    r.addEventListener("mouseleave", () => { tip.hidden = true; });
  });
}

function lootSeg(sel, set) {
  $(sel).addEventListener("click", e => {
    const b = e.target.closest("button");
    if (!b || b.disabled) return;
    set(b.dataset.v ?? b.dataset.drops);
    dropLimit = 300;
    renderLoot();
  });
}
lootSeg("#lootSourceSeg", v => { lootSource = v; store.set("lootSource", v); });
lootSeg("#lootTimeSeg", v => { lootTime = v; store.set("lootTime", v); });
lootSeg("#lootMeasureSeg", v => { lootMeasure = v; store.set("lootMeasure", v); });
lootSeg("#dropSeg", v => { dropView = v; store.set("drops", v); });
$("#lootZone").addEventListener("change", e => { lootZone = e.target.value; store.set("lootZone", lootZone); dropLimit = 300; renderLoot(); });
$("#dropMore").addEventListener("click", e => { if (e.target.id === "dropMoreBtn") { dropLimit += 500; renderLoot(); } });


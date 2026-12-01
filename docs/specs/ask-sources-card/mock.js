(function wait() {
  if (!(typeof data !== 'undefined' && data?.reinc)) return setTimeout(wait, 1000);
  if (typeof askAnswer === 'undefined' || !askAnswer?.sources) {
    if (!wait.asked) { wait.asked = 1; show("ask"); }
    return setTimeout(wait, 1000);
  }
  setTimeout(() => { try { draw(); } catch (e) { const p = document.createElement("pre"); p.style.cssText = "position:fixed;top:0;left:0;z-index:99;background:#300;color:#fff;font-size:16px"; p.textContent = e.stack; document.body.appendChild(p); } }, 1500);
})();

function draw() {
  const a = askAnswer;
  // mock: the community numbers of the user's pasted panel (the isolated copy fetches none)
  const c = { players: 13, crawls: 3639, stretches: 558, generated: '2026-11-26T00:10:00', minPlayers: 2, minCrawls: 5, maxShare: 0.2, leftYouOut: true, youAndOne: ['Befallen D1', 'Befallen D2', 'Befallen D4'].concat(Array(48).fill('x')) };
  const n = v => Number(v).toLocaleString("en-US");
  const leftOut = (a.dddLeftOut || 0) + (a.openLeftOut || 0) + (a.noRateLeftOut || 0) + (a.bonusLeftOut || 0); // mock only: the engine gives this
  const tip = k => `<button type="button" class="infotip" aria-label="${k}">i</button>`;
  const row = (chip, text, sub, t) => `<div class="row" style="align-items: flex-start; margin-top: 10px"><span class="chip ${chip[1]}" style="flex: none">${chip[0]}</span>
    <span style="line-height: 1.45"><span class="soft">${text}</span>${t ? " " + t : ""}${sub ? `<br><span class="ak">${sub}</span>` : ""}</span></div>`;
  const card = (mine, comm, left) => `<section class="card" style="padding: 16px 18px 14px; margin-bottom: 14px">
    <div class="row" style="align-items: center; gap: 6px"><div class="h">Where this answer comes from</div>${tip("How is this answer worked out?")}</div>
    ${row(["Your logs", "gold"], mine)}
    ${comm}
    ${left ? `<div class="ak" style="margin-top: 12px; line-height: 1.45">Left out: ${left} of your visits. History shows them as they happened. ${tip("What's left out?")}</div>` : ""}
  </section>`;
  const mine = `${n(a.sources.instances)} crawls · ${n(a.sources.open)} open-world hunts`;
  const commRow = you => row(["Community", ""], `${n(c.players)} players${you ? ", you among them" : ""} · ${n(c.crawls)} crawls · ${n(c.stretches)} open-world hunts`, `Updated ${dt(c.generated)}`, tip("How do your times and theirs combine?"));
  const plenty = card(mine, commRow(true), n(leftOut));
  const notSharing = card(mine, commRow(false), n(leftOut));
  const newPlayer = card("None yet: every crawl you play from now counts here.", row(["Community", ""], "Not here yet: Pathfinder looks for them every 30 minutes."), "");
  const gap = card(mine, row(["Community", ""], "Players who share don't cover the open world in a group yet. Switch Who with to Solo to see theirs."), n(leftOut));

  const pop = (title, body) => `<div class="info-pop" style="position: static; width: 340px; max-height: none; margin-bottom: 14px"><div class="pop-h"><b>${title}</b><button type="button" class="iconbtn">✕</button></div>${body}</div>`;
  const drift = a.driftPerMonth != null ? `<p>${driftNote(a.driftPerMonth)}</p>` : "";
  const two = c.youAndOne;
  const pops = [
    pop("How this answer is worked out", `<p>Estimates for where to go next, from your past visits: active minutes per level, at your trio's XP to level. Older visits count less: half at ${a.halfLifeDays} days, a quarter at ${a.halfLifeDays * 2}. A level seen in only one crawl counts 2 minutes slower until there are more.</p>${drift}<p>${n(a.sources.grouped)} of your crawls and hunts were grouped. How a visit went against your usual is on the overlay and in History.</p>`),
    pop("Your time and theirs", `${INFO.blend.body}<p>A shared number needs ${c.minPlayers} players and ${c.minCrawls} visits, and no one player counts for more than ${Math.round(c.maxShare * 100)}%.</p><p>Your own play is left out of theirs, so the ${n(two.length)} places only you and one other player have played (${two.slice(0, 3).join(", ")} …) have no shared number: it would be one player's.</p>`),
    pop("Left out of this answer", `<table><thead><tr><th class="l">Why</th><th>Visits</th></tr></thead><tbody>
      ${a.dddLeftOut ? `<tr><td class="l">Before the 11-10 patch, DDD did most of the damage</td><td>${n(a.dddLeftOut)}</td></tr>` : ""}
      ${a.openLeftOut ? `<tr><td class="l">Open world before the patch, bard trio</td><td>${n(a.openLeftOut)}</td></tr>` : ""}
      ${a.noRateLeftOut ? `<tr><td class="l">No rate: under ${rateFromKills() ?? 8} kills, or unfinished</td><td>${n(a.noRateLeftOut)}</td></tr>` : ""}
      ${a.bonusLeftOut ? `<tr><td class="l">Bonus-XP events</td><td>${n(a.bonusLeftOut)}</td></tr>` : ""}
      </tbody></table><p>Bonus XP makes a place look faster than it is, and damage outside instances wasn't kept before the patch. History shows them all as they happened.</p>`),
  ].join("");
  const lab = t => `<div class="ak" style="text-transform: uppercase; letter-spacing: .06em; margin: 0 0 8px 2px">${t}</div>`;
  const ov = document.createElement("div");
  ov.style.cssText = "position: fixed; inset: 0 0 0 112px; z-index: 40; background: var(--bg); padding: 28px; overflow: hidden";
  document.body.appendChild(ov);
  ov.innerHTML = `<div style="display: grid; grid-template-columns: 480px 480px 360px; gap: 28px; align-items: start">
    <div>${lab("Plenty: you share")}${plenty}${lab("Plenty: you don't share")}${notSharing}</div>
    <div>${lab("New, log just turned on (nothing shared yet)")}${newPlayer}${lab("Players who share don't cover what you picked")}${gap}</div>
    <div>${lab("Each (i) opened")}${pops}</div></div>`;
}

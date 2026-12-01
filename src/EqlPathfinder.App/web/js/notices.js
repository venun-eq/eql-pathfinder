"use strict";
// ---------------------------------------------------------------- one-time notices
// A banner across the top of Home for news an update brings that people should see once: shown until any of its
// buttons is clicked, then never again on this copy (settings NoticesSeen). New installs are marked as having seen
// what the welcome tour already told them. To add one: an entry here (newest last), and the app shows the first
// one not yet seen whose "when" holds.
const NOTICES = [
  {
    id: "usage-counts",
    when: s => s.usage === true,
    icon: '<path d="M3 3v18h18"/><path d="M7 15l4-4 3 3 5-6"/>',
    title: "New: Pathfinder sends anonymous usage counts",
    text: "A daily summary: which pages you open, which Ask questions, how long it runs, your version, and crashes. Never your logs, " +
      "character or play, and never a file path. It shows us what crashes and which pages earn their place.",
    buttons: [["see", "See what's sent"], ["off", "Turn off"], ["ok", "OK", true]],
  },
  {   // Kunark's opening day: asked once of a player the app still assumes owns it (kunark-owned-choice). After Not yet it stays, with no buttons, while the logs are read again.
    id: "owned-kunark",
    when: () => data?.reinc?.kunark?.ask === true,
    hold: () => kunarkWaiting && data?.reinc?.kunark?.rereading === true,
    icon: '<path d="M12 3l8 4v5c0 4.5-3.2 8-8 9-4.8-1-8-4.5-8-9V7z"/>',
    view: () => {
      const k = data.reinc.kunark;
      return kunarkWaiting
        ? { key: "wait", title: `${k.name}: not yet`, text: `${k.oldCap} is your cap until your log shows ${k.name} or you change it in Settings. Reading your logs again for it: a few minutes.`, buttons: [] }
        : { key: "ask", title: `Do you own ${k.name}?`, text: `Without it, ${k.oldCap} stays your cap, and level ${k.oldCap}'s bar is kept for when you buy it. Not sure? Pathfinder tells from your log. One answer for every character on this PC: Settings can change it.`,
            buttons: [["owned", "Yes", true], ["notOwned", "Not yet"], ["unsure", "Not sure"]] };
    },
  },
  {   // the beta's routes: asked once of whoever hasn't chosen (the tour asks new players; it marks this seen when it did)
    id: "how-you-level",
    when: () => data?.route?.neverChose === true,
    icon: '<path d="M4 19l5-7 4 4 7-11"/><path d="M15 5h5v5"/>',
    get title() { return data?.settings?.routesForEveryone ? "New: your route" : "New in the beta: your route"; },
    get text() { return data?.settings?.routesForEveryone ? "Pathfinder now plans each relevel as a route and compares each stretch of levels with your usual there. How do you like to relevel?" : "Home now compares each stretch of levels with your usual at the same difficulty. How do you like to relevel?"; },
    buttons: [["likeYouPlay", "Like I play", true], ["mostMotes", "Most motes"], ["balanced", "Balanced"], ["fastest", "Fastest"], ["later", "Later"]],
  },
];

// Settings → the usage switch scrolls into view once its preview arrives (core.js).
let usageScroll = false;

// Not yet was clicked on Home: the banner stays, with no buttons, until the logs are read again.
let kunarkWaiting = false;

function renderHomeNotice() {
  const s = data?.settings, el = $("#homeNotice");
  if (!el) return;
  if (kunarkWaiting && data?.reinc?.kunark?.rereading !== true && data?.reinc?.kunark?.ask !== true) kunarkWaiting = false;   // the read is over
  $("#page-home .home")?.classList.toggle("kunark-wait", kunarkWaiting);   // the cards below fade while the logs are read again
  const seen = x => (s.noticesSeen ?? []).includes(x.id);
  const n = s ? NOTICES.find(x => x.when(s) && !seen(x) || x.hold?.()) : null;
  el.hidden = !n;
  if (!n) { el.dataset.id = ""; el.dataset.key = ""; return; }
  const v = n.view?.() ?? n, key = n.id + (v.key ?? "");
  if (el.dataset.key === key) return;   // already drawn: don't redraw under the pointer
  el.dataset.id = n.id;
  el.dataset.key = key;
  el.innerHTML = `
    <svg class="ni" width="26" height="26" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${n.icon}</svg>
    <div class="nt"><b>${esc(v.title)}</b><div class="muted">${esc(v.text)}</div></div>
    <div class="nb">${v.buttons.map(([a, label, primary]) => `<button class="btn${primary ? " primary" : ""}" data-notice="${a}">${esc(label)}</button>`).join("")}</div>`;
}

$("#homeNotice").addEventListener("click", e => {
  const b = e.target.closest("[data-notice]");
  const id = $("#homeNotice").dataset.id;
  if (!b || !id) return;
  const action = b.dataset.notice;
  post("notice", { id, action: id === "owned-kunark" ? "ok" : action });   // the host marks it seen; the answer itself goes through the setting
  data.settings.noticesSeen = [...(data.settings.noticesSeen ?? []), id];
  if (id === "owned-kunark") {
    if (action !== "unsure") post("setting", { key: "kunarkOwned", value: action });   // Not sure: the log decides, nothing changes now
    if (action !== "unsure") data.settings.kunarkChoice = action;   // on at once, as Settings does
    if (action === "notOwned") { kunarkWaiting = true; data.reinc.kunark.rereading = true; }
    if (action === "owned") data.reinc.kunark.ask = false;
  }
  if (id === "how-you-level" && action !== "later") { post("setting", { key: "routeChoice", value: action }); Object.assign(data.route, { choice: action, switchLevel: null, neverChose: false }); }
  if (id === "usage-counts" && action === "off") { post("setting", { key: "usage", value: false }); data.settings.usage = false; renderSettings(); }
  if (id === "usage-counts" && action === "see") { usageScroll = true; show("settings"); post("usagePreview"); }
  renderHomeNotice();
});

// ---------------------------------------------------------------- What's new, after an update
// A dialog over whatever page is open, drawn whenever the window sends settings.whatsNew (null: none waiting). It is seen
// only when the player closes it (Got it, the cross, Esc or a click on the dimmed page): then the window is told, once.
/** A release's notes as saved: a "- " line is a list item, any other line a paragraph. */
function notesHtml(notes) {
  const out = [];
  let list = false;
  for (const raw of String(notes ?? "").split("\n")) {
    const line = raw.trim();
    if (!line) continue;
    const item = /^[-*]\s+/.test(line);
    if (item && !list) out.push("<ul>");
    if (!item && list) out.push("</ul>");
    list = item;
    out.push(item ? `<li>${esc(line.replace(/^[-*]\s+/, ""))}</li>` : `<p>${esc(line.replace(/^#+\s*/, ""))}</p>`);
  }
  if (list) out.push("</ul>");
  return out.join("");
}

/** The line the release notes carry when a version re-reads: tools/pipeline-common.ps1 Format-ReleaseText writes it, and tools/check.ps1 keeps the two equal. */
const SHIPPED_REREAD = "After this update, Pathfinder re-reads your logs once. It takes a few minutes, and History fills back in when it's done.";

/** The saved notes for What's new. While this copy re-reads, the app's own line below says so, so the notes' shipped line goes. */
function whatsNewNotes(w) {
  if (!w.rereading) return w.notes;
  return String(w.notes ?? "").split("\n").filter(l => l.trim() !== `- ${SHIPPED_REREAD}`).join("\n");
}

function renderWhatsNew() {
  const dlg = $("#whatsNew"), w = data?.settings?.whatsNew;
  if (!w) { if (dlg.open) dlg.close(); dlg.innerHTML = ""; return; }
  if ($("#report").open) return;   // after Report a problem closes (below)
  dlg.innerHTML = `<div class="rp-head"><div><div class="h" id="whatsNewTitle">Updated to ${esc(w.version)}</div>
      ${w.from ? `<div class="dim" style="font-size: 12.5px">You were on ${esc(w.from)}</div>` : ""}</div>
      <button class="rp-x" data-wn="close" aria-label="Close" title="Close (Esc)">×</button></div>
    <div class="wn-body">${w.notes?.trim() ? notesHtml(whatsNewNotes(w)) : "<p>This version's notes are on the website.</p>"}</div>
    ${w.rereading ? `<div class="dim wn-reread">Re-reading your logs once for this version: a few minutes. Your pages fill in when it's done.</div>` : ""}
    <div class="rp-foot"><button class="btn primary" data-wn="close">Got it</button><span class="grow"></span>
      <a class="link" href="https://eqlpathfinder.com/changelog" target="_blank" rel="noopener">Every release on eqlpathfinder.com →</a></div>`;
  if (!dlg.open) { dlg.showModal(); dlg.querySelector(".btn.primary")?.focus(); }
}

function closeWhatsNew() {
  const w = data?.settings?.whatsNew, dlg = $("#whatsNew");
  if (w) { data.settings.whatsNew = null; post("whatsNewSeen", { version: w.version }); }
  if (dlg.open) dlg.close();
  dlg.innerHTML = "";
}
(() => {
  const dlg = $("#whatsNew");
  dlg.addEventListener("click", e => { if (e.target === dlg || e.target.closest("[data-wn=close]")) closeWhatsNew(); });
  dlg.addEventListener("close", closeWhatsNew);
  $("#report").addEventListener("close", renderWhatsNew);
})();

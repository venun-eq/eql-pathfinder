// Draws the time-first-default design into a copy of the build's web folder (mock only: numbers for Like you play are made up).
import fs from "fs";
const web = process.argv[2];
const ed = (f, pairs) => { let t = fs.readFileSync(`${web}/${f}`, "utf8"); for (const [a, b] of pairs) { if (!(a instanceof RegExp ? a.test(t) : t.includes(a))) throw new Error(`${f}: not found ${a}`); t = t.replace(a, b); } fs.writeFileSync(`${web}/${f}`, t); };
ed("welcome.html", [[/const HOW = \[[\s\S]*?\]\];/, `const HOW = [["fastest", "Fastest (recommended)", "The quickest places at each level"], ["balanced", "Balanced", "D4 while it pays, then fastest"],
  ["mostMotes", "Most motes", "D4 all the way"], ["likeYouPlay", "Like I play", "Follows your relevels; Fastest until you've finished one"]];`],
  ['(howChoice ?? "likeYouPlay")', '(howChoice ?? "fastest")']]);
ed("js/notices.js", [['buttons: [["likeYouPlay", "Like I play", true], ["mostMotes", "Most motes"], ["balanced", "Balanced"], ["fastest", "Fastest"], ["later", "Later"]],',
  'buttons: [["fastest", "Fastest", true], ["balanced", "Balanced"], ["mostMotes", "Most motes"], ["likeYouPlay", "Like I play · +1.5 h"], ["later", "Later"]],'],
  ['How do you like to relevel?" : "Home now compares each stretch of levels with your usual at the same difficulty. How do you like to relevel?"',
   'Until you pick, your route is Fastest. How do you like to relevel?" : "Home now compares each stretch of levels with your usual at the same difficulty. Until you pick, your route is Fastest. How do you like to relevel?"']]);
ed("js/askroute.js", [[/function routeCards\(st\) \{[\s\S]*?\n  const balanced = /, `function routeCards(st) {
  const v = st.view, d = st.draft, order = ["fastest", "balanced", "mostMotes"];
  const choices = [...v.choices].sort((a, b) => order.indexOf(a.choice) - order.indexOf(b.choice));
  const cards = [];
  for (const c of [...choices, ...(v.world ? [v.world] : [])]) {
    if (c.choice === "seeTheWorld") lyp();
    const on = d.choice === c.choice, name = ROUTE_WORDS[c.choice];
    const what = c.words;
    const less = on && c.less ? \`<span class="ak">\${esc(c.less)}</span>\` : "";
    cards.push(\`<button class="rcard\${on ? " on" : ""}" role="radio" aria-checked="\${on}" data-route-choice="\${c.choice}">
      <span class="rname"><i class="rdot"></i>\${name}</span>\${what ? \`<span class="rwhat">\${esc(what)}</span>\` : \`<span class="rwhat">&nbsp;</span>\`}
      <span class="rbig num">\${timeWords(c.hours * 60)} · \${Math.round(c.t5)} T5-eq</span>\${c.token ? \`<span class="ak">\${esc(c.token.line)}</span>\` : ""}\${less}</button>\`);
  }
  if (!v.world) lyp();
  function lyp() {
    if (!(v.finishedRelevels > 0 || v.choice === "likeYouPlay" || d.choice === "likeYouPlay")) return;
    const f = v.choices.find(c => c.choice === "fastest"), m = { hours: f.hours + 1.5, t5: Math.round(f.t5 * 1.3) }, on = d.choice === "likeYouPlay";
    cards.push(\`<button class="rcard\${on ? " on" : ""}" role="radio" aria-checked="\${on}" data-route-choice="likeYouPlay">
      <span class="rname"><i class="rdot"></i>Like you play</span><span class="rwhat">The difficulties your last relevels used, in long stretches</span>
      <span class="rbig num">\${timeWords(m.hours * 60)} · \${Math.round(m.t5)} T5-eq</span><span class="ak">+\${timeWords((m.hours - f.hours) * 60)} over Fastest</span></button>\`);
  }
  const balanced = `]]);
ed("js/settings.js", [['const opts = [["likeYouPlay", "Like you play"], ["mostMotes", "Most motes"], ["balanced", "Balanced"], ["fastest", "Fastest"],',
  'const opts = [["fastest", "Fastest"], ["balanced", "Balanced"], ["mostMotes", "Most motes"], ["likeYouPlay", "Like you play"],'],
  ['const trade = [...(r.choices ?? []), ...(r.world ? [r.world] : [])].filter(c => c.choice !== "likeYouPlay").map(c => `${ROUTE_WORDS[c.choice]} ${fmt(c.hours)} h, ${Math.round(c.t5)} T5-eq`).join(" · ");',
   'const ord = ["fastest", "balanced", "mostMotes", "likeYouPlay", "seeTheWorld"], f = (r.choices ?? []).find(c => c.choice === "fastest"); const all = [...(r.choices ?? []).filter(c => c.choice !== "likeYouPlay"), ...(f && r.finishedRelevels > 0 ? [{ choice: "likeYouPlay", hours: f.hours + 1.5, t5: Math.round(f.t5 * 1.3) }] : []), ...(r.world ? [r.world] : [])].sort((a, b) => ord.indexOf(a.choice) - ord.indexOf(b.choice)); const trade = all.map(c => `${ROUTE_WORDS[c.choice]} ${fmt(c.hours)} h, ${Math.round(c.t5)} T5-eq${c.choice === "likeYouPlay" ? ` (+${fmt(c.hours - f.hours)} h)` : ""}`).join(" · ");']]);
ed("index.html", [[/(<ul>\s*)<li><b>Most motes<\/b>(.*?)<\/li>\s*<li><b>Balanced<\/b>(.*?)<\/li>\s*<li><b>Fastest<\/b>: the fewest hours, at every level.<\/li>\s*<li><b>Like you play<\/b>: the difficulty you chose at each level in your own relevels.<\/li>/,
  `$1<li><b>Fastest</b>: the fewest hours, at every level. Your route until you pick another.</li>
          <li><b>Balanced</b>$3</li>
          <li><b>Most motes</b>$2</li>
          <li><b>Like you play</b>: the difficulty you chose at each level in your own relevels, Fastest until you've finished one. Ask and Settings show how much longer it takes than Fastest.</li>`]]);
console.log("ok");

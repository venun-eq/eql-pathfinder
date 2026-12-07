// Demo copies of the game's logs for the app-screenshots skill (.claude/skills/app-screenshots/SKILL.md, "Demo data"): the character renamed Kestrel, other players replaced by Adventurer, chat removed.
// It prints counts only, never a name or a line. Names are held in memory and written nowhere.
// Usage: node demo-logs.mjs <the game's Logs folder> <demo folder> <character> [guild]
import fs from 'fs'; import path from 'path';
const [SRC, DEMO_DIR, ME, GUILD = ""] = process.argv.slice(2);
if (!ME) { console.error("usage: node demo-logs.mjs <Logs folder> <demo folder> <character> [guild]"); process.exit(2); }
const DEMO = "Kestrel", OTHER = "Adventurer";
const started = Date.now();
const outLogs = path.join(DEMO_DIR, "Logs"); fs.mkdirSync(outLogs, { recursive: true });
const files = fs.readdirSync(SRC).filter(f => new RegExp(`^eqlog_${ME}_[A-Za-z]+(\\.\\d{4}-\\d{2}-\\d{2})?\\.txt$`).test(f)).sort();

const W = /[A-Z][a-z]{3,}/g;
const SOLO = /^[A-Z][a-z]{3,}$/;
const N = "([A-Z][a-z]{3,})";
const POSS = "(?:[`']s [a-z]+)?";
const bodyOf = l => (l.length > 27 && l.charCodeAt(0) === 91 && l.charCodeAt(25) === 93) ? l.slice(27) : null;
const speech = /^[^']{1,90}? (?:says?|tells?|told|shouts?|auctions?)\b[^']*'/;
const petLine = new RegExp(`^${N} told you, 'Attacking .+ Master\\.'$`);
const whoLine = /^(?:\s*(?:AFK|<LINKDEAD>)\s*)*\[(?:ANONYMOUS|\d+ [^\]]+)\] ([A-Z][A-Za-z]+)/;
// The /who list's other shapes: a corpse's entry has no [level class] in front.
const whoish = / ZONE: |'s corpse \([A-Z][A-Za-z ]*\)(?: |$)| \([A-Z][A-Za-z ]*\) <[^>]+>/;
const whoishName = /([A-Z][a-z]{3,})(?:'s corpse)? \(/;
const mineWhoish = new RegExp(`(?:^|\\s)${ME}(?:'s corpse)? \\(`);
const motd = /^(?:GUILD MOTD|Guild MOTD|Guild Message of the Day)/;
const slainBy = /^(.+?) has been slain by (\S+)!$/;

// Where only a player stands: a channel, a tell, a group or instance line, a looter, a roll, the /who list.
const strongSources = [
  `^${N} (?:tells (?:you|the group|the guild|the raid|your party|your raid|[A-Za-z]+:\\d+)|says out of character|auctions|shouts)`,
  `^You (?:told|tell) ${N}\\b`,
  `^${N} (?:has joined|has left|joins|leaves) the (?:group|raid|guild)`,
  `^${N} (?:invites you|has invited you|is now the leader|has asked you to join|has gone Linkdead|is not online)`,
  `^You (?:invite|notify) ${N}\\b`,
  `^Player ${N} creating instance`,
  `^--${N} has looted `,
  ` rolled by ${N}\\.$`,
].map(s => new RegExp(s));
// Where a player or a creature stands: someone who speaks, fights, casts, heals or is hurt.
const weakSources = [
  `^${N} says?\\b`,
  `^${N} looted `,
  ` has been slain by ${N}!$`,
  `^${N}${POSS} [a-z]+ .+ for \\d+ points? of (?:[a-z-]+ )?damage`,
  `^${N} begins (?:casting|to cast) `,
  ` damage from .+ by ${N}\\.$`,
  `^${N} (?:has )?healed `,
  `^${N} has taken \\d+ damage from `,
].map(s => new RegExp(s));

// Words that are the game's own (places, creatures, items, spells, abilities): kept as they are, so the app reads
// the same play. The second entry lists the groups that hold a creature's whole name.
const gameSources = [
  [/^You have entered (.+)\.$/, []],
  [/^You have slain (.+)!$/, [1]],
  [/^You have been slain by (.+)!$/, [1]],
  [/^You [a-z]+ (.+?) for \d+ points? of (?:[a-z-]+ )?damage(?: by (.+?)\.)?/, [1]],
  [/^(.+?) has taken \d+ damage from your (.+?)\.(?: \(Critical\))?$/, [1]],
  [/^(.+?) is [a-z]+ by YOUR [a-z]+ for \d+ points?/, [1]],
  [/^(.+?) (?:tries to )?[a-z]+ YOU\b/, [1]],
  [/^You have taken \d+ damage from (.+?) by (.+?)\.$/, [2]],
  [/^You looted (.+?) from (.+?)(?: and stored it in your currency)?\.?$/, []],
  [/^--You have looted (.+?) from (.+?)'s corpse\.--$/, []],
  [/^You offered \d+ (.+?) to (.+?)\.$/, []],
  [/^You have been given: (.+)$/, []],
  [/^You begin casting (.+?)\.$/, []],
  [/^You have been assigned the task '(.+)'\.$/, []],
  [/^Your task '(.+)' has been updated\.$/, []],
  [/^You have (?:gained the ability|improved) (.+)$/, []],
  [/creating instance (.+?) \d+\.$/, []],
  [/join the instance: (.+)$/, []],
  [/^Ability #\d+: (.+)$/, []],
  [/^There (?:is|are) \d+ players? in (.+)\.$/, []],
];
const STOP = new Set(("You Your Yours This That These Those They Them Their There Then When What Where Which While With Without " +
  "Some Someone Something Everyone Anyone Nobody Players Player Welcome Level Levels Experience Group Guild Raid Master Reward " +
  "Chest Auto Target Targeted Beginning Channel Channels Consider Sorry Error Could Would Should Cannot Please Hail Time Game " +
  "Server Loading Entering Zone Corpse Instance Dungeon Crawl Solo Refined Task Tasks Ability Description Cost Rank Race Class " +
  "Reincarnation Completionist Token Mote Fragment Potential Major Minor Void Touched Constructed Infinite Critical Damage " +
  "Spell Spells Adventurer Kestrel General Trade Auction Auctions Local Party Friends Friend Leader Member Members Officer " +
  "Recruit Anonymous Linkdead").split(" "));

function eachLine(file, fn) {
  const fd = fs.openSync(file, 'r'); const buf = Buffer.allocUnsafe(1 << 24); let rest = '';
  for (;;) {
    const n = fs.readSync(fd, buf, 0, buf.length, null); if (!n) break;
    const parts = (rest + buf.toString('latin1', 0, n)).split('\n'); rest = parts.pop();
    for (const p of parts) fn(p.charCodeAt(p.length - 1) === 13 ? p.slice(0, -1) : p);
  }
  if (rest) fn(rest); fs.closeSync(fd);
}
const addWords = (set, s) => { if (!s) return; const m = s.match(W); if (m) for (const w of m) set.add(w); };

// Pass 1: who is a player, what is the game's own, which names are this character's pets.
const cand = new Set(), strong = new Set(), game = new Set(), solo = new Set(), pets = new Set();
for (const f of files) eachLine(path.join(SRC, f), l => {
  const b = bodyOf(l); if (b === null) return;
  const pet = petLine.exec(b); if (pet) { pets.add(pet[1]); return; }
  if (b.includes("'") && speech.test(b)) {
    let m = strongSources[0].exec(b) || strongSources[1].exec(b);
    if (m) { cand.add(m[1]); strong.add(m[1]); } else if ((m = weakSources[0].exec(b))) cand.add(m[1]);
    return;
  }
  const who = whoLine.exec(b);
  if (who) {
    if (who[1] === ME) { const r = /\((.+?)\)/.exec(b); if (r) addWords(game, r[1]); } else { cand.add(who[1]); strong.add(who[1]); }
    return;
  }
  if (whoish.test(b)) { const m = whoishName.exec(b); if (m && m[1] !== ME) { cand.add(m[1]); strong.add(m[1]); } return; }
  for (const re of strongSources) { const m = re.exec(b); if (m) { cand.add(m[1]); strong.add(m[1]); } }
  for (const re of weakSources) { const m = re.exec(b); if (m) cand.add(m[1]); }
  for (const [re, npc] of gameSources) {
    const m = re.exec(b); if (!m) continue;
    addWords(game, m[1]); addWords(game, m[2]);
    for (const g of npc) if (m[g] && SOLO.test(m[g])) solo.add(m[g]);
  }
  const sb = slainBy.exec(b);
  if (sb && (sb[2] === ME || pets.has(sb[2]))) { addWords(game, sb[1]); if (SOLO.test(sb[1])) solo.add(sb[1]); }
});
const mine = n => n === ME || pets.has(n);
const ambiguous = n => game.has(n) || STOP.has(n);
// Replaced wherever the word stands: a name that is no word of the game's.
const everywhere = new Set([...cand].filter(n => !mine(n) && !ambiguous(n)));
// Replaced only where a player stands: a player's name that is also a word inside a place, item or spell name.
const positional = new Set([...strong].filter(n => !mine(n) && ambiguous(n) && !solo.has(n)));
const left = [...cand].filter(n => !mine(n) && ambiguous(n) && !positional.has(n));

let posAny = null, posRes = [];
if (positional.size) {
  const A = `(?:${[...positional].join("|")})`;
  posAny = new RegExp(`\\b${A}\\b`);
  posRes = [
    `(?<=^(?:--)?)${A}(?= (?:has looted|looted|has joined|has left|joins|leaves|invites you|has invited you|is now the leader|has asked you to join|has gone Linkdead|is not online|has been slain by|begins casting|begins to cast|has healed|healed|has taken \\d+ damage from)\\b)`,
    `^${A}(?=${POSS} (?!(?:of|the|and|in|from|to|for|at|on)\\b)[a-z]+ .+ for \\d+ points? of (?:[a-z-]+ )?damage)`,
    `(?<= has been slain by )${A}(?=!$)`,
    `(?<= damage from .+ by )${A}(?=\\.$)`,
    `(?<=^Player )${A}(?= creating instance)`,
    `(?<=^You (?:invite|notify) )${A}\\b`,
    `(?<= rolled by )${A}(?=\\.$)`,
    `(?<= [a-z]+ )${A}(?= for \\d+ (?:points?|hit points?))`,
  ].map(s => new RegExp(s));
}

// Pass 2: write the copies, and compare what the app reads before and after.
const kinds = [
  ["zone", /^You have entered /], ["slain", /^You have slain /], ["xp", /^You gain(?:ed)? (?:party |reward )?experience/],
  ["level", /^You have gained a level!/], ["loot", /^(?:You looted |--You have looted )/], ["crawlDone", /^You have completed the Dungeon Crawl/],
  ["reincarnation", /^You have (?:gained the ability|improved) .*Reincarnation/], ["myHits", /^You [a-z]+ .+ for \d+ points? of /],
  ["hitsOnMe", /^.+? [a-z]+ YOU for \d+ points? of /], ["task", /^(?:You have been assigned the task '|Your task ')/],
  ["given", /^You have been given: /], ["offered", /^You offered /], ["death", /^(?:You have been slain by |You died)/],
  ["altList", /^(?:Ability #\d+: |Description: |Cost per Level: )/], ["instance", /creating instance /], ["petLines", petLine],
];
const raw = {}, demo = {}, changed = {}, zonesRaw = new Set(), zonesDemo = new Set();
const inc = (o, k) => { o[k] = (o[k] || 0) + 1; };
const t = { read: 0, written: 0, chatDropped: 0, whoDropped: 0, motdDropped: 0, continuationDropped: 0,
  othersReplaced: 0, replacedWhereAPlayerStands: 0, meReplaced: 0, guildReplaced: 0, meLeft: 0, guildLeft: 0 };
const meAnyCase = new RegExp(ME, "i"), guildWord = GUILD ? new RegExp(`\\b${GUILD}\\b`) : null;
const swap = w => {
  if (w === ME) { t.meReplaced++; return DEMO; }
  if (everywhere.has(w)) { t.othersReplaced++; return OTHER; }
  if (GUILD && w === GUILD && !game.has(w)) { t.guildReplaced++; return "Guild"; }
  return w;
};
const onlyMe = w => w === ME ? DEMO : w;
const atPlayer = () => { t.replacedWhereAPlayerStands++; return OTHER; };
for (const f of files) {
  const out = fs.openSync(path.join(outLogs, f.replace(ME, DEMO)), 'w'); let pending = [], lastDropped = false;
  const flush = () => { if (pending.length) { fs.writeSync(out, Buffer.from(pending.join('\r\n') + '\r\n', 'latin1')); pending = []; } };
  eachLine(path.join(SRC, f), l => {
    t.read++;
    const b = bodyOf(l);
    if (b === null) {   // a line with no timestamp continues the one before it
      if (lastDropped) { t.continuationDropped++; return; }
      const c = l.replace(W, swap); if (meAnyCase.test(c)) t.meLeft++; pending.push(c); t.written++; return;
    }
    let hit = null;
    for (const [k, re] of kinds) if (re.test(b)) { inc(raw, k); (hit ??= []).push(k); }
    if (hit && hit[0] === "zone") zonesRaw.add(b);
    const sb = slainBy.exec(b), sbMine = !!sb && (sb[2] === ME || pets.has(sb[2]));
    if (sb) { inc(raw, "slainByAnyone"); if (sbMine) inc(raw, "slainByMeOrPet"); }
    const who = whoLine.exec(b);
    if (who && who[1] === ME) inc(raw, "whoMe");
    lastDropped = true;
    if (b.includes("'") && speech.test(b) && !petLine.test(b)) { t.chatDropped++; return; }
    if (motd.test(b)) { t.motdDropped++; return; }
    let nb = b;
    if (who || whoish.test(b)) {
      if (!(who ? who[1] === ME : mineWhoish.test(b))) { t.whoDropped++; return; }
      nb = nb.replace(/<[^>]*>/, "<Guild>");
    }
    lastDropped = false;
    if (posAny && posAny.test(nb)) for (const re of posRes) nb = nb.replace(re, atPlayer);
    nb = nb.replace(W, swap);
    if (meAnyCase.test(nb)) t.meLeft++;
    if (guildWord && guildWord.test(nb)) t.guildLeft++;
    for (const [k, re] of kinds) if (re.test(nb)) { inc(demo, k); if (k === "zone") zonesDemo.add(nb); }
    const sd = slainBy.exec(nb);
    if (sd) { inc(demo, "slainByAnyone"); if (sd[2] === DEMO || pets.has(sd[2])) inc(demo, "slainByMeOrPet"); }
    if (who && who[1] === ME) inc(demo, "whoMe");
    if (hit || sbMine) {   // the same line, but for this character's name?
      if (nb !== b.replace(W, onlyMe)) { if (hit) for (const k of hit) inc(changed, k); if (sbMine) inc(changed, "slainByMeOrPet"); }
    }
    pending.push(l.slice(0, 27) + nb); t.written++;
    if (pending.length >= 200000) flush();
  });
  flush(); fs.closeSync(out);
}
for (const f of ["dbstr_us.txt", "spells_us.txt"]) fs.copyFileSync(path.join(SRC, "..", f), path.join(DEMO_DIR, f));

const same = Object.keys({ ...raw, ...demo }).every(k => raw[k] === demo[k]);
console.log(JSON.stringify({
  files: files.length, seconds: Math.round((Date.now() - started) / 1000), lines: t,
  names: {
    found: cand.size, seenWhereOnlyAPlayerStands: strong.size, pets: pets.size,
    replacedEverywhere: everywhere.size, replacedWhereAPlayerStands: positional.size,
    leftBecauseAlsoAGameWord: left.length,
    ofThoseACreaturesWholeName: left.filter(n => solo.has(n)).length,
    ofThoseSeenWhereOnlyAPlayerStands: left.filter(n => strong.has(n)).length,
  },
  whatTheAppReads: { raw, demo, countsMatch: same, linesThatDifferBeyondTheCharactersName: changed },
  zones: { raw: zonesRaw.size, demo: zonesDemo.size, same: zonesRaw.size === zonesDemo.size && [...zonesRaw].every(z => zonesDemo.has(z)) },
}, null, 1));

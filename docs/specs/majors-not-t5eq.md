# T5-eq becomes Major-eq

**Why:** "T5-eq" is Pathfinder's word, not the game's. The game calls the tier-5 mote a Mote of Major Potential, and
players say "Major" (the user, 11-30: "They say major I think"). The unit stays what it is, one number for every tier
of mote and fragment that drops, converted to Major motes, and must keep reading as a conversion (the user, 12-01:
"still needs to be major 'equivalent' or some other way of saying it. We're trying to find a single number or way to
represent the variety of motes that drop as a bearing/measurement"). Before 1.0 (the user, 12-01: "It seems silly to
launch 1.0 with T5, only to change it shortly after"). Gate: everyone. Release: minor (every page's unit changes).
Holds 1.0. Queue row 3; from the review of 12-01 (C2) and Inbox 8 tour-says-what-t5-is.

**Out of scope:** the code's names (`T5`, `T5PerHour`, `t5`, `highTierT5` and the rest), the settings' names in
`settings.json`, and the shared data's field names: players never see them, and renaming shared fields would touch
what's sent (a risky change for nothing a player gains). The command-line tool's output is for us and may keep
"T5". Release notes already shipped keep "T5-eq": they are history.

## What the player sees

### The unit

| | Before | After |
|---|---|---|
| A number of it | `120 T5-eq` | `120 Major-eq` (no plural: `1 Major-eq`, `0.5 Major-eq`, `120 Major-eq`) |
| A rate, in a label, column, chip or overlay row | `T5-eq/h` | `Major-eq/h` |
| A rate, in a sentence | `T5-eq an hour`, `T5-eq per active hour` | `Major-eq an hour`, `Major-eq per active hour` (each sentence keeps its own words around the unit) |
| Explained (Help's title, the (i)) | `T5-equivalent` | `Major-equivalent` |
| The tightest columns (History's visits, Ask's place table) | `T5`, `T5/h` | `Major-eq`, `Major-eq/h` (no shorter form: see "Room" below) |
| Tiers above it | `above T5`, `Above T5`, `above-T5` | `above Major`, `Above Major` |
| Per level (Route ranking, Balanced) | `+4 T5 per level` | `+4 Major-eq per level` |

**The one word: Major-eq.** It names the game's mote and says on its face that it's an equivalent, so "120 Major-eq"
can't be read as 120 Major motes that dropped (design.md rule 34, added in this branch). It keeps the shape players
already know from "T5-eq", so every line keeps its length within three letters, and it has a rate form that fits:
"Major-eq/h". Its colour stays gold (rule 29: a unit's colour).

**Runner-up: "Majors' worth"** ("120 Majors' worth"). It reads the most naturally in a sentence, but it has no rate
form ("Majors' worth an hour" doesn't fit a column, an overlay row or a chip, and "Majors/h" reads as a count) and no
short form, so pages would carry two names for one unit. Also weighed: "≈ 120 Majors" (≈ already means "a guess" on
every page, as on the Reward Chest's XP, rule 2), and "in Majors" (needs a noun after the number: "120 in Majors"
reads as a fragment of a sentence).

### Where "Majors" would read wrong, and what each says instead

- **A count of real Major motes keeps saying so:** "50 Major motes → 25 Greater" (Upgrades' condensing), the Loot
  tier table's "Major" row, "32 Major fragments", "a Major fragment". Help's "2 Majors are 10 gear points" becomes
  "2 Major motes are 10 gear points".
- **A converted amount never says bare "Majors":** Upgrades' "Farm **120 Majors**" (today: it reads as 120 Major
  motes, though any tier will do) becomes "Farm **120 Major-eq**". Help's "Majors still to farm" becomes
  "Major-eq still to farm", and "about 1,640 Majors' worth of Infinite motes" becomes "about 1,640 Major-eq in
  Infinite motes".
- **The Major row is its own anchor:** Loot's table says "Major · 1 Major-eq each", and a Fragment of Major "2
  Major-eq". That is right, and the (i) below says why in one line.
- **"Above Major" is the tiers, not the number:** "★ 2 drops above Major · 6 Major-eq". Above Major means Greater and
  up. Ask's farm source line said "Above T5 counts only Major and higher", which is wrong (the engine counts Greater
  and up, `MoteTier.IsHighTier`); it becomes "Above Major counts Greater and up."
- **"Most motes"** (the route) stays: it's the game's word for the loot, and Major-eq is what it's measured in.

### Before and after, by kind of place

Numbers below are made up.

**The (i) beside the unit** (core.js `t5eq`), and Help's section title and first line:

```text
Before                                                After
What's T5-eq?                                         What's Major-eq?
T5-equivalent: every mote on one scale. A Major       Major-equivalent: every mote and fragment you loot,
mote (tier 5) is 1, and each tier is worth twice      counted as the Major motes it's worth. A Major mote is
the one below: Greater 2, Superior 4, up to           1, and each tier is worth twice the one below: Greater
Infinite 32.                                          2, Superior 4, up to Infinite 32.
It's also how many Majors make one by condensing.     It's also how many Major motes make one by condensing.
...                                                   ...
Help: "Motes, fragments and T5-equivalent"            Help: "Motes, fragments and Major-equivalent"
"T5-equivalent (T5-eq) puts every mote on one         "Major-equivalent (Major-eq) puts every mote on one
scale: spell points ÷ 16."                            scale, counted in Major motes: spell points ÷ 16."
Help's table header: "T5-eq per mote"                 "Major-eq per mote"
```

**Home** (the session card, the drop card, the route line, verdict chips, Next):

```text
Before                                                After
T5-eq so far this session (i)          46             Major-eq so far this session (i)          46
T5-eq an hour this session, in crawls  52             Major-eq an hour this session, in crawls  52
[46 T5-eq · 31 from motes] [212 kills]                [46 Major-eq · 31 from motes] [212 kills]
Drops above T5 this session     All loot →            Drops above Major this session    All loot →
46 T5-eq this session → Upgrades                      46 Major-eq this session → Upgrades
≈ 6.2 h · 140 T5-eq (i) · mostly D4                   ≈ 6.2 h · 140 Major-eq (i) · mostly D4
[18% more T5-eq/h]  [Usual T5-eq/h]  [No usual T5-eq/h yet]   → the same with Major-eq/h
T5-eq/h · the place                                   Major-eq/h · the place
To beat: 7.3 h · 210 T5-eq                            To beat: 7.3 h · 210 Major-eq
```

**The overlay** (WPF, OverlayWindow.xaml.cs, OverlayRows.cs, the drop banner in PageAnswers.cs):

```text
Before                                                After
T5-eq/h     [=========|===]  52   more                Major-eq/h  [=========|===]  52   more
14 T5-eq so far · the rate starts at 20 kills ...     14 Major-eq so far · the rate starts at 20 kills ...
48 T5-eq/h in crawls · 41 with resets · 92 total      48 Major-eq/h in crawls · 41 with resets · 92 total
nothing above T5 yet                                  nothing above Major yet
★ Fragment of Greater · 4 T5-eq · Reward Chest        ★ Fragment of Greater · 4 Major-eq · Reward Chest
★ 2 drops above T5 · 6 T5-eq                          ★ 2 drops above Major · 6 Major-eq
Usual T5-eq/h: 50 against 52                          Usual Major-eq/h: 50 against 52
Levels/h: 1.2. T5-eq/h: 48.                           Levels/h: 1.2. Major-eq/h: 48.
```

"Major-eq/h" is 10 characters, the length of "Kill speed" and shorter than "XP per kill", which share its
label column: it fits without widening.

**Loot** (tiles, measure switch, tier table, drop table, chart, the note under it, the place list):

```text
Before                                                After
[Count | T5-eq]                                       [Count | Major-eq]
1,240 T5-eq (i) · 3,100 motes and fragments           1,240 Major-eq (i) · 3,100 motes and fragments
fragments · 220 T5-eq                                 fragments · 220 Major-eq
T5-eq of it above T5                                  Major-eq of it above Major
T5-eq per active hour in instances (31 h)             Major-eq per active hour in instances (31 h)
Tier | T5-eq each | Motes | ...                       Tier | Major-eq each | Motes | ...
When | What | Count | T5-eq | From | Where            When | What | Count | Major-eq | From | Where
Everywhere / Hate · 410 T5-eq                         Everywhere / Hate · 410 Major-eq
· T5-equivalent  (chart's scale note)                 · Major-equivalent
"T5-eq: Major 1, doubling each tier up..."            "Major-eq: Major 1, doubling each tier up..."
```

**History** (visit table headers, the totals strip, the relevel line, verdict words, the race chart's tip):

```text
Before                                                After
... | Verdict | T5 | T5/h | Above T5 | Chest | ...    ... | Verdict | Major-eq | Major-eq/h | Above Major | Chest | ...
41 T5-eq per active hour · 1,240 T5-eq looted         41 Major-eq per active hour · 1,240 Major-eq looted
in these · 310 of it above T5                         in these · 310 of it above Major
D4 1–41 · D1 41–50 · 38 T5-eq/h                       D4 1–41 · D1 41–50 · 38 Major-eq/h
18% more T5-eq/h · Usual T5-eq/h · no usual           18% more Major-eq/h · Usual Major-eq/h · no usual
T5-eq/h yet                                           Major-eq/h yet
```

**Ask** (farm answer, route cards, the trade table, the place table, Balanced's line, source lines):

```text
Before                                                After
6.3 h · 140 T5-eq                                     6.3 h · 140 Major-eq
3.6 h and 430 T5-eq less than Most motes              3.6 h and 430 Major-eq less than Most motes
Route | Hours | T5-eq | T5-eq lost per hour saved     Route | Hours | Major-eq | Major-eq lost per hour saved
Balanced keeps D4 while each extra hour there         Balanced keeps D4 while each extra hour there
earns 100+ T5-eq: twice the 50 T5-eq/h a trio         earns 100+ Major-eq: twice the 50 Major-eq/h a trio
farming motes usually earns.                          farming motes usually earns.
Place | Visits | Lv/h | T5/h | Above T5/h | ...      Place | Visits | Lv/h | Major-eq/h | Above Major/h | ...
T5-eq/h  Hate D4                                      Major-eq/h  Hate D4
T5-eq per active hour, motes and fragments            Major-eq per active hour, motes and fragments
together, Reward Chest included. Above T5 counts      together, Reward Chest included. Above Major counts
only Major and higher.                                Greater and up.
D4 at 40 earns 95 more T5-eq than D1 for each ...     D4 at 40 earns 95 more Major-eq than D1 for each ...
```

**Upgrades:** `Cost 320 T5-eq (i)` → `Cost 320 Major-eq (i)`, "motes at T5-eq, fragments at their best other use" →
"motes at their Major-eq, fragments at their best other use", "From your bank · T5-eq of motes" → "Major-eq of
motes", "Still to farm (T5-eq)" → "Still to farm (Major-eq)", "≈ 2.4 h at 50 T5-eq/h" → "≈ 2.4 h at 50 Major-eq/h",
"Your motes · 410 T5-eq in motes" → "410 Major-eq in motes", and Farm **120 Majors** → Farm **120 Major-eq** (above).

**Settings:** the farm rate box's unit `[ 50 ] T5-eq/h` → `[ 50 ] Major-eq/h`; the route choices' "Fastest 4.8 h,
53 T5-eq" → "53 Major-eq"; the fragment setting's "This only changes how loot counts in T5-eq" → "in Major-eq"; How
you play's "judged by T5-eq per hour" → "Major-eq per hour"; the farm rate's (i) "in T5-eq" → "in Major-eq".

**The tour** (welcome.html): "Every mote counted · In T5-equivalent, with drops above T5 called out as they land." →
"Every mote counted · In Major-equivalent, with drops above Major called out as they land."; the route choices'
"≈ 4.8 h, 53 T5-eq" → "53 Major-eq"; the overlay picture's "T5-eq/h" row → "Major-eq/h".

**Route ranking** (core.js's ranking, wherever "rank by" shows): "+4 T5 per level" → "+4 Major-eq per level"; "52
T5-eq/h" → "52 Major-eq/h"; "6.1 above-T5 T5-eq/h" → "6.1 Major-eq/h above Major"; their help lines "T5-equivalent
per active hour..." → "Major-eq per active hour...", "from drops above T5 only (Greater and up...)" → "from drops
above Major only (Greater and up...)".

**The website** (site/index.html, with the release to everyone): the words and alt texts say Major-eq. The pictures
there still show "T5-eq" until they are retaken; beside-a-companion (row 7) retakes the front page's picture before
1.0's promotion, and the others follow site-screenshots.

**What's new:** this branch's note says it in one line, for example "T5-eq is now Major-eq: the same number, every
mote and fragment you loot counted as the Major motes it's worth."

### Room

Rendered with the page words swapped (a copy of today's build, real data, 1274 px at 150%):

- [Loot, after](majors-not-t5eq/loot-after.png): the tiles, the Count | Major-eq switch and the tier table's
  "Major-eq each" and "Major-eq" columns fit as they are. "Major-eq of it above Major" reads right.
- [History, after](majors-not-t5eq/history-after.png): the totals strip fits ("Major-eq per active hour",
  "Major-eq looted in these", "of it above Major"). The visit table already scrolls sideways at this width today, with
  the unit's columns past Verdict, so the longer headers add width to a table that scrolls anyway. Keep each header
  whole and its number right-aligned under it (rule 26: make room by widening, keep the numbers players read). Ask's
  place table is the same kind of table and takes the same rule.

The overlay is drawn by the app itself, so this render can't show it; its label column already holds "Kill speed"
and "XP per kill", which are as long as "Major-eq/h" or longer.

### The tour's one line, and beta-page-slips

Two rows touch the tour. **This branch** renames the unit in every existing string, the tour's included.
**beta-page-slips** (row 4) adds the one new line that says what the unit is where a newcomer first meets it, and
writes it with "Major-eq". A line that fits the tour's tile, for that branch to take or better:
"Major-eq: every mote and fragment you loot, counted as the Major motes it's worth (a Greater is 2)." This branch
holds 1.0 and goes first; if beta-page-slips merges first, its line says T5-eq and this branch's sweep catches it
(the check below finds it).

### States

The unit is a word, so every state that shows it today shows the new word, and no state is added: nothing yet
("No usual Major-eq/h yet", Loot's waiting tiles), too little ("14 Major-eq so far · the rate starts at 20 kills"),
plenty, waiting (faded, unchanged) and the narrow window (the headers above). No zero changes meaning.

## Answers (the user, 12-01)

All three as recommended: the unit is "Major-eq"; the big drops are "above Major" (the (i) and Ask's source line say "Greater and up"); the website's text changes in this branch, and beside-a-companion retakes its pictures later.

## Done when

- [x] No "T5" a player can read is left: a test reads every page's text (index.html, welcome.html, the page scripts'
      strings) and the engine's player-facing strings, and finds no `T5-eq`, `T5/h`, `T5-equivalent`, `above T5` or
      a column header "T5"
- [x] No bare "Majors" for a converted amount: Upgrades' Farm line says Major-eq - seen in main-upgrade.png
- [x] Home's session and drop cards say Major-eq and "Drops above Major" - seen in main-home.png
- [x] The overlay's row says "Major-eq/h", whole, in its label column - seen in overlay-*.png (the farming one)
- [x] Loot's tiles, switch and tables say Major-eq and "above Major" - seen in main-loot.png
- [x] History's headers read "Major-eq", "Major-eq/h", "Above Major", whole, with the numbers right-aligned under
      them - seen in main-crawls.png
- [x] Ask's route cards, trade table and farm answer say Major-eq; the farm source line says "Above Major counts
      Greater and up." - seen in main-ask-*.png
- [x] Help's section is "Motes, fragments and Major-equivalent", and the (i) asks "What's Major-eq?" - seen in
      main-help.png
- [x] Settings' farm rate box ends "Major-eq/h" - seen in main-settings.png
- [x] The tour's "Every mote counted" says Major-equivalent and above Major - seen in welcome-*.png
- [x] Real Major motes still say "Major motes" (Upgrades' condensing line, Help's gear line)

## Reviews
- architect: (12-01, review of eea3c0aa) one must fix: `MajorEqWordsTests.NoPlayerReadableT5IsLeft` is red (run once): it reads comments, so the reverted comments in PathfinderStore.cs and CommunityBuilder.cs fail it, and it walks the gitignored `site/.cloudflare/` build output (shipped changelog). Skip comment lines and exclude `/site/.cloudflare`. No JSON key, settings name, DOM id, `data-v`, `infoTip` key or CSS selector was renamed; the overlay's and Upgrades' label comparisons match their producers; Ask's "Above Major counts Greater and up" matches `MoteTiers.IsHighTier`; tests changed after their commit kept their meaning.
- designer: (12-01, review of 5b45ff71) no must fix. Checked as the regular, the new player and the casual: Home farming (session card, chips, "Drops above Major", When you're done), the overlay rows, Loot (tiles, Count | Major-eq, tier and drop tables, waiting state), History's totals strip, relevel line and visit headers (rendered scrolled: "Major-eq", "Major-eq/h", "Above Major" whole, numbers right-aligned under them), Ask (farm answer, route cards, Balanced's line, the Every place grid's farm-rate line), Upgrades ("Farm 1,264 Major-eq", "430 Major motes → 215 Greater" kept), Help's motes section and its "2 Major motes" line, the (i) text, Settings, the tour's welcome, how-you-level and overlay steps, and the release note. **Should fix:** main-ask-farm50.png, the place table's header right of the bars: "Major-eq/h" and "above Major" sit about 11 px apart and read as one header, "Major-eq/h above Major" (rule 12, rule 1). Name the column "Above Major/h", as Every place's table does (ask.js:417), and widen (the header is ask.js:189) that farmgrid column so the two headers part clearly. Not seen: Every place's picked-cell table (main-ask-places-41.png draws Home: a broken shot, not this change); its headers are auto-sized table cells. **Not this change:** that broken shot; Loot's tiles print "10677" and "2941 Major-eq" without a thousands separator (main-loot.png).
- lead: (12-01) fixed the architect's must fix: the guard skips comment lines and `/site/.cloudflare`, and passes (5b45ff71). Fixed the designer's should fix: Ask's farm table header is "Above Major/h", as Every place's table says, and its columns are wider (84 px and 104 px, 12 px apart). The two "not this change" findings went to docs/debt.md.

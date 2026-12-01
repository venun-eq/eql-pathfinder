# Routes try places you know little, and See the world (beta)

**Why:** A route built only from places with numbers keeps sending you to the same places, so nobody learns whether
another place is better. The user, 11-25: routes try places you have little data on now and then, and say so; and a
fourth choice, See the world, for players who want neither motes nor speed but places they haven't been much. Part of
the routes line (docs/specs/routes-design.md, "Exploring places with little data" and "See the world"). Behind the
beta; the beta comes off only when all six routes rows have shipped.

**Players:** the regular (tries, and See the world against months of visits); new with the log just turned on (every
stop is from players who share); not sharing and among few sharers (what "few visits" counts); the casual (a try must
read as a small, priced choice, not as a mistake). A trio at the cap sees nothing new.

**Waiting for the user** before an engineer starts: every case below as a mock-up, on one page:
[routes-explore/cases.html](routes-explore/cases.html), and the questions at the end.

## What the player sees

*The designer's section. Mock-ups are drawn with the app's own styles (app.css) in headless Edge; "before" pictures
are real renders of today's beta from a copy of the database. Numbers are made up, consistent with routes-design's
regular: RNG/ENC/BST Iksar, relevel 10, +30% XP to level, on Balanced.*

### Words

- **A try:** a stop on your route at a place with under 3 visits (yours and players who share counted together), put
  there now and then to learn whether it beats the places you know. Tag `try` (grey, dashed edge: a price is a fact,
  rule 21; never green, red or amber). Its sub-line: `a try: 1 visit so far (players who share) · ≈ +6 min`.
- **See the world's stops** say how well you know them, in a grey tag: `new to you` (0 of your visits), `been once`,
  `been twice`, `been 9 times`. Every stop on that choice carries one, because it is the point of the choice.
- "Few visits", never "thin", "uncertain", "explore" or "sample". "New to you" only when you have no visits there.

### How tries work (every choice but See the world)

- **At most one try a relevel,** at the difficulty your route already plays at those levels: a try swaps the place,
  never the difficulty. On Fastest, only when it costs 5 min or less; on the others, 15 min or less.
- **It holds still:** drawn once for the relevel, so Ask, Home, the overlay and the Next line show the same try, and it
  doesn't hop as crawls arrive (engineering rule 14: one answer, read by every view).
- **Once played, it is held** for the rest of its levels (visits as of the relevel's start, level by level; only closed crawls count, so the open crawl keeps it), and no second is drawn.
- **A place with no visits anywhere is never a try:** it has no numbers, so it would be a guess shown as an hour
  (rule 2). It joins once anyone has been.
- **Its price shows** on the switch and on its leg: the extra time against the place it replaced, from the expected
  numbers, with `≈`. A try that costs nothing shows no price.
- **Its time is a rough guess,** and the places that show its hours say so (Home's "to go" (i), the overlay's foot).

### Case 1: a route with a try, on Ask

Before: [ask-before.png](routes-explore/ask-before.png). After: [ask-try.png](routes-explore/ask-try.png)

![Ask with a try](routes-explore/ask-try.png)

- Under the moves line, a switch, on by default: `Try a place with few visits now and then · +6 min this relevel`.
  Its (i): `Now and then your route puts in a place with under 3 visits (yours and players who share), to learn if it
  beats the places you know. At most one a relevel; on Fastest only when it costs 5 min or less. Its time is a rough
  guess until you've played it.` Off: the route has no try, and the switch has no price. Saved with the route
  (choice, pins, Fit the token) per character, like Fit the rest into this relevel; only Use this route saves it.
- The try's leg: `Kurn's Tower D4` + `try` tag; `Levels 21–24 · a try: 1 visit so far (players who share) · ≈ +6 min`;
  its time `≈ 34 min`. Its bar segment is striped and labelled `D4 try`.
- The cards include their try (a card is its route without the token's stops, try kept), so a card still reads the
  same whichever is picked.
- *Changed from routes-design's example* (`Unrest D2 · new to you: about +6 min, and next time we'll know`): a try
  keeps the route's difficulty, so a Balanced D4 stretch is never quietly played at D2; and "next time we'll know"
  promised what one visit can't give (a usual needs 3).

### Case 2: the same try on Home and the overlay

Home before: [home-before.png](routes-explore/home-before.png). After: [home-try.png](routes-explore/home-try.png)

![Home with a try ahead](routes-explore/home-try.png)

- The strip: the try's box dotted where the rest of the route ahead is dashed, labelled `Kurn's · try`. Legend adds
  `dotted = a try: a place with few visits, to learn it`.
- Next line: `Next: Kurn's Tower D4 (a try) until 24, then Estate of Unrest D4 · …`.
- Route line: `Your route: Balanced (D4 to 42, then fastest) · a try at 21–24 · Change →`.
- "To go"'s (i) adds: `Kurn's Tower D4 (21–24) is a try: 1 visit so far, so its time is a rough guess.`
- Splits: the try's row ahead reads `Kurn's Tower D4 · 21–24 · try · ≈ 0.6`, faded like the rest ahead.
- Once played, it is a stretch like any other: judged against the usual if one exists (none under 3 visits, so `no
  usual yet`, as today). No line says "tried": a line that only says all is well is noise.

Overlay before: [overlay-before.png](routes-explore/overlay-before.png). After: [overlay-try.png](routes-explore/overlay-try.png)

![The overlay during a try and between crawls](routes-explore/overlay-try.png)

- In the try's crawl: title `Kurn's Tower D4 · 21–22 · a try`; both bars grey `no usual yet` (rule 21, nothing
  judges them); foot `A try: 1 visit here before this one. This crawl gives your route its numbers.`
- Between crawls: `NEXT ON YOUR ROUTE` · `Kurn's Tower D4 · a try · to 24 · ≈ 11 min a level`.

### Case 3: See the world, places you've been a lot and a little

After: [ask-world.png](routes-explore/ask-world.png) (before: [ask-before.png](routes-explore/ask-before.png), no fifth card)

![See the world picked](routes-explore/ask-world.png)

- **A fifth card,** after Fastest: `See the world` · `Places you've been least, at Balanced's difficulties` ·
  `9.3 h · 330 T5-eq`; picked, `0.7 h longer and 32 T5-eq less than Balanced` (it is measured against Balanced, the route
  it changes). Each number says its own way: `longer`/`quicker` for hours, `more`/`less` for T5-eq; `the same as
  Balanced` when both round to nothing. *Changed at review (11-26):* `+0.7 h and 32 T5-eq less` read as 0.7 h less. At Ask's width the cards wrap to a second row; that is fine and keeps each card's words whole (rule 26).
- **How it picks:** Balanced's difficulty at each level; at each stretch, among places with numbers at that difficulty
  and no more than half as long again as the quickest, the one with the fewest of your visits; ties to the quicker.
  Stretches at least 3 levels long, so it doesn't hop. Pins and the token as on every choice.
- **Each leg** names how well you know it (`new to you`, `been once`, `been twice`) and its price against the place
  Balanced would use: `+8 min against New Sebilis`.
- **A stretch where you know everything with numbers** keeps the quickest and says why: `Befallen D4 · been 9 times`,
  `nothing newer to you has numbers here`.
- **No try switch** on See the world: every stop is already chosen for being new to you.
- **Home and the overlay:** the route line `Your route: See the world · Change →`; the Next line and the overlay's
  NEXT carry the tag's words: `Crushbone D4 · new to you · to 10` (third panel of overlay-try.png).

### Case 4: See the world when nothing near is new to you

After: [ask-world-known.png](routes-explore/ask-world-known.png)

![See the world with everything known](routes-explore/ask-world-known.png)

- Card: `You know every place with numbers at 1–50: Balanced's route` and Balanced's numbers.
- Under the hours: `Every place with numbers at these levels has 3 or more of your visits, so this is Balanced's
  route. New places join it as players who share bring their numbers.`
- Legs carry `been 12 times` etc. Home's route line: `Your route: See the world (Balanced's places for now)`.

### Case 5: Settings → How you play

Before: [settings-before.png](routes-explore/settings-before.png). After: [settings-world.png](routes-explore/settings-world.png)

![Settings with See the world](routes-explore/settings-world.png)

- `See the world` is a fifth button in How you level's seggroup, and the trade line adds `See the world 9.3 h, 330`.
  A saved row (`Yours: D4 to 45`) stays a sixth, as today.
- **The tour step and the beta notice keep their four.** See the world is for players who already know what they
  want; the first question stays short. Settings and Ask offer it.

### Case 6: a new player, almost no data

Before: [new-player-before.png](routes-explore/new-player-before.png). After: [new-player.png](routes-explore/new-player.png)

![A new player's route](routes-explore/new-player.png)

- See the world's card: `Everywhere is new to you yet: Balanced's route for now`, Balanced's numbers. Its legs, if
  picked, all say `new to you`.
- Tries: only where players who share have under 3 visits and a better-known place exists at that difficulty. Most
  first relevels have none: the switch shows without a price, and no leg is tagged.
- **Not sharing, offline:** "few visits" counts what this PC has (your visits, and the community file when there is
  one). With no numbers at all, today's `No route yet` stands.
- **Among few sharers:** a place only you have shared counts your visits once (yours), not twice.
  Already right, no change: the community file the route reads has your own play taken out (`CommunityView.Without`, applied in `CommunityData` where the view is built), so OwnVisits + SharedVisits counts you once.

### Case 7: a trio at the cap

[cap-same.png](routes-explore/cap-same.png) (today's render, unchanged)

- Home opens on Farming and the overlay shows farming: no route ahead, so no try and no See the world (rule 16).
- Ask's route is still a look from 1 to the cap, with its try and its fifth card as in cases 1 and 3.
- **Kunark:** a try or a See the world stop only goes to a place with numbers (yours or players who share), so levels nobody has numbers for are never tried (rule 2). Once players who share bring 1-2 visits at 51-55, those places are the likeliest tries, said the same way.

### Waiting, wrong, the window

- **Waiting:** a pick or a switch flip keeps the answer faded until the new one arrives (rule 9), as Ask does today.
- **An older app** reads a saved `seeTheWorld` as Like you play and keeps its pins (routes-you-can-shape's test
  already covers it); an older app ignores the try switch's field.
- **Narrow and 150%:** five cards wrap; the switch line wraps under its switch; tags never cut the place name (rule 26).

### Options: how the player turns tries off

[options-try.png](routes-explore/options-try.png)

![Three ways to turn tries off](routes-explore/options-try.png)

- **A, one switch saved with your route (pick).** On by default, price beside it, like Fit the rest into this relevel.
- **B, Skip on each try.** A click each time; nothing says "never".
- **C, always on, marked only.** Simplest, but a speed player can't drop the +6 min (rule 8: time first).

### Reused and new

Reused: `.rcards`/`.rcard`, `.askbar .leg`, `.askleg`, `.switch`, `.tag`, `infoTip`, `.seggroup`/`.setrow`, Home's
strip, legend, route line and Next line, the overlay's NEXT. New: `.tag.try` (dashed grey edge), the `new to you` /
`been N times` tags (grey), a striped `.leg.try` and a dotted strip box, one switch, a fifth card and seg button.

### Done when

- [x] Ask: a try's leg with the `try` tag, "a try: N visit(s) so far · ≈ +N min", a striped bar segment - seen in main-ask-route-try.png
- [x] Ask: the switch "Try a place with few visits now and then · +N min this relevel", its (i) - seen in main-ask-route-try.png
- [x] Ask: with the switch off, no try and no price - seen in main-ask-route-try-off.png
- [x] Home: the try's dotted strip box, "(a try)" in the Next line, "a try at 21–24" in the route line, the legend line - seen in main-home-band-try.png
- [x] Home: "to go"'s (i) names the try as a rough guess - seen in main-home-band-try-info.png
- [x] Overlay: "· a try" in the title, grey "no usual yet" bars, the foot - seen in overlay-leveling-try.png
- [x] Overlay: NEXT "· a try · to 24" - seen in overlay-early-try.png
- [x] Ask: See the world's fifth card, picked, with its price against Balanced in words that say which way each number goes ("0.7 h longer and 32 T5-eq less than Balanced") - seen in main-ask-route-world.png
- [x] Ask: See the world's legs tagged "new to you" / "been N times" with "+N min against <place>", and a known stretch's "nothing newer to you has numbers here" - seen in main-ask-route-world.png and main-ask-route-world-legs.png
- [x] Ask: See the world with every place known reads "Balanced's route" and says why - seen in main-ask-route-world-known.png
- [x] Settings: See the world in How you level, its hours in the trade line - seen in main-settings-how-you-play.png
- [x] New player: See the world's "Everywhere is new to you yet" card, no try tag - seen in main-ask-route-new-player.png
- [x] At the cap: Home's Farming unchanged - seen in main-home-farming-new-loadout.png
- [x] Off the beta: Ask, Home and the overlay unchanged - seen in main-ask-level.png (and main-home.png, overlay-leveling-standard.png)

## Before the build

The user chose (11-25) to build this after the six model-boundary branches are all on main: relevel-on,
engine-internal, even-and-durations, page-answers, now-answer, model-gate. Build the try and See the world into the
engine's one "now" answer and the route solve. home.js, ask.js and the overlay only show what that answer says:
model-gate fails check.ps1 on any new sum, filter or threshold in them.

## The user's answers (11-25, on the mock-up page)

1. **How tries are turned off:** A, one switch saved with the route, its price beside it.
2. **Tries on by default:** on, with the price shown.
3. **See the world in the tour and the beta notice:** no, Settings and Ask only.
4. **Which places a try or See the world may pick** (the user's note on case 1: "in your example you used Kurn's
4. **Which places a try or See the world may pick** (the user, 11-26, replacing the 11-25 list of expansion zones): only places with numbers, yours or players who share. There is no list of expansion zones. A place nobody has been is never a try and never a See the world stop. Done when: a test with a place of 0 visits anywhere picks no try and no See the world stop. The mock-ups' Kurn's Tower stands for any such place; real renders use one with numbers at those levels.
## Engine part (part 1: tests/EqlPathfinder.Engine.Tests/RouteExploreTests.cs)

Every fact a page shows comes ready from the answer (`RouteAnswer.Try`, `.World`, each `RouteStop`'s `Try/TryWords/Price/Know/Note`, `StripBox.Try/Know`, `RouteCards.World`, `NowAnswer.Try`, `NowStop.Try/Know/Price`).

- [x] A try: one, at the difficulty the route plays, 1-2 visits (yours and shared), at most 15 min (Fastest 5), holding still by the relevel's key; the switch (`RoutePrefs.Try`, `RouteInputs.Try`) off draws none
- [x] A place with no visits anywhere is never a try; a place with 0 visits anywhere is never a See the world stop either (no list of expansion zones: numbers decide)
- [x] See the world (`RoutePrefs.SeeTheWorld`): Balanced's difficulties, stretches of 3+ levels, fewest of your visits within 1.5x the quickest, ties to the quicker; every leg says how well you know it and its price against Balanced's place; "known" and "new" cases read as Balanced's route and say why
- [x] The fifth card is priced against Balanced; the three cards are unchanged; `seeTheWorld` and the try switch save and read back

## Reviews

- designer: design 11-25 (seven cases, mock-ups; the user took all three picks, then dropped any list of expansion zones). Review 11-26: must fix "+0.7 h … less than Balanced" read as quicker, fixed ("0.7 h longer and 32 T5-eq less"); should fix shot data that broke the rules it proves (Kunark place, D4 try on a D2 route, legs not adding up, known card off Balanced), overlay title cut its levels, ≈ on a try's rates, new-player shot too short: all fixed and re-rendered (82f2d86, 47254f3). splits-ahead-usual to the Inbox.
- architect: three reviews 11-26. First: must fix the try moved at each ding and a second try followed a played one; See the world priced against a Balanced without its try; should fix overlay tagged crawls outside the try's levels, visits from the leg's first level, leftovers: fixed (868306b). Second: must fix the try dropped mid-crawl (open crawl counted) and TryPlayed compared two different counts: fixed with a held try and visits as of the relevel's start (47254f3). Third: must fix an overrunning crawl wasn't the try, and the try's end was kept in memory (rule 15): fixed from facts alone, held visits read now, the redraw runs to the cap (e8b35a6, e8397dc). Other players' visits during the relevel can still free a second try: accepted, in TryStateFor's comment. A service-level test of a held try ending past its crawl needs a purpose-built log: in docs/debt.md.

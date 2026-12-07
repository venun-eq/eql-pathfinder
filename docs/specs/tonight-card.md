# Where to level: Home opens on the move to make now

**Why:** The review of 12-01 (M1, C6, C4, M4, C9, value prop A) found the most useful thing Pathfinder knows, where to
level now and how long it takes, as the smallest grey line under the bar on Home ("Next: Estate of Unrest D4 until 26…"),
and the overlay before a crawl saying only "Waiting for your first kill". After: Home opens on the move, then how it's
going, then the detail; the overlay before the first kill names the place. 1.0 is "the night Pathfinder can be
believed": one move, one number for it on every page (the engine's answer, never re-solved by a view).
**Players:** everyone below the level cap on the beta (Gate: beta, design rule 24). Worst today for the casual player,
who wants the recommended answer without reading the strip, and the regular, who checks Home before a session.
**Branch:** slices 1 (Home's card) and 2 (the overlay before the first kill). Slice 3 (a first evening and past 50,
"from 3 players who share") waits for kunark-rehearsal's words for "no numbers at 51–55 yet": an Inbox row for the lead
(below).

## The card's name: "Where to level"

The queue called it "Tonight". Players play at any hour, so the name has to fit any hour (design rule 35, added in this
branch). Weighed:
- **"Today"** breaks for a session past midnight and for a route that runs over several days.
- **"Next up"** fits any hour, but Home already has an **"Up next"** card (the next relevel and the roster, under the
  hero): two cards called "Next up" and "Up next" read as one.
- **"Where to level"** (chosen) fits any hour and any length of route, uses the game's own verb, and is the question
  Ask answers: Home's card and Ask's "Ask: where to level →" are one question and one answer (rule 32, the end-to-end
  path).

Everywhere in this spec, on Home, on the overlay and on the website (beside-a-companion, row 7: "Where to level, and how
long to 50"), the card is "Where to level". The branch keeps its name, tonight-card.

## What the player sees

### Before and after (the relevel on now, below the cap, a crawl played)

Before, Home on the beta today, from made-up demo data at 36 (the move is the grey "Next: Castle of Mistmoore D0 until 42…" under the strip):
![before](tonight-card/before.png)

After, the same demo data, drawn in the real window (the beta notice is hidden: at 1.0 the 1.0 card sits under the hero):
![after](tonight-card/after.png)

The mock-up leaves out three things the build keeps: the XP chip (`+30% XP to level · Paladin ×3`) in the label row
after the trio, the trio's name and helping line under the label when relevel words are on, and the cap-fill line
("then fill 50's bar before 12-08: ≈ 44 min at Plane of Fear D4") under the hours to 50. Its "From your own play" is
wrong: the route line keeps today's words, and where the hours come from stays in the hours' (i). A ◆ place keeps its ◆
in the then-line ("then Plane of Fear D0 ◆ to 49").

The same, in words, for a relevel at 38:

```text
LEVELING NOW · ON WAR/CLR/RNG                                         38 / 50
Warrior Cleric Ranger  Barbarian                     1.2 h so far · ≈ 3.9 h to go on your route (i)
[+40% XP to level · Warrior ×3]
3 min behind your usual (i)
2.1 h from 30 to 38. Your usual at these levels and difficulties: 2.0 h. …
[====played====|- - Mistmoore D0 - -|- - Kedge D2 - - - - - -]
1    10    20    30    40    50
Next: Castle of Mistmoore D0 until 42, then Kedge Keep D2 · 3 crawls · 120 Major-eq · 0 deaths   ← the move, smallest grey
Your route: Fastest (D0 to 42, then D2 to 50) · Change →
[tiles]
```

After:

```text
WHERE TO LEVEL · WAR/CLR/RNG  [+40% XP to level · Warrior ×3] (i)    38 / 50
Castle of Mistmoore D0  to 42  · ≈ 1.2 h                              ≈ 3.9 h to 50 (i)
About 18 min a level · then Kedge Keep D2 to 50
[====played====|- - Mistmoore D0 - -|- - Kedge D2 - - - - - -]
1    10    20    30    40    50
Your route: Fastest · Change →                                   Ask: where to level →
──────────────────────────────────────────────────────────────────────────────
HOW IT'S GOING                     1.2 h so far · 3 crawls · 120 Major-eq (i) · 0 deaths
3 min behind your usual (i)
2.1 h from 30 to 38. Your usual at these levels and difficulties: 2.0 h. …
[tiles]
```
Then the detail, as today: the race card, "Your time at each place", the places card, Up next and the roster.

What changed from the queue's draft ("Castle of Mistmoore D0 to 35 · ≈ 1.2 h, then Kedge Keep D2 · 6.2 h to 50"): the
hours to 50 sit on the right under the level, where Home's to-go has always been, so the place line stays short enough
to read in one look and the total isn't mistaken for the second leg's hours.

### Home's order at 1.0, top to bottom

1. **Notices that change the card's numbers** (`#homeNotice`): "Do you own Kunark?" and the rank question stay above,
   because the hours under them depend on the answer.
2. **The hero card:** "Where to level" (the move, the hours to the cap, the strip, the route line), then "How it's going"
   (the verdict, its sentence, the tiles).
3. **The one-time 1.0 card** (release-1-0 replaces the beta notice with it): under the hero, above the detail. It tells
   and asks nothing, so on its one night Home still opens on where to level.
4. **The detail:** the race card, "Your time at each place", places, Up next, the roster.
5. **The 50 → 55 strip** (kunark-rehearsal's words) stays on the cards at the cap (farming, between relevels), which this
   branch doesn't change: "Where to level" shows below the cap only (rule 16). From 12-08 a trio at 50–54 is "past
   50", slice 3; until it ships, that trio keeps today's Kunark day-one card.
6. **The off-route banner goes.** "You've leveled at D1 since 33 (1.5 h, 3 crawls). Your route says D4 to 36." named a
   part of the route already played (Inbox 1, route-banner-played-part, moves here from beta-page-slips). Its offer moves
   into the card, under the route line, and the card's place line already says what the route says from here:
   `You've played D1 since 33 (1.5 h, 3 crawls).  [Fastest from here]  [Keep my route]`
   The buttons and what they do are today's (rule 19: it offers, and changes nothing by itself).

### The card's states (Home, beta, below the cap)

| State | "Where to level" says |
|---|---|
| A crawl played, route known (above) | `Castle of Mistmoore D0  to 42 · ≈ 1.2 h` / `About 18 min a level · then Kedge Keep D2 to 50`; right: `≈ 3.9 h to 50` |
| Three or more places ahead | `… · then Kedge Keep D2 to 46, and 1 more place` (the strip shows all of them) |
| One place to the cap | `Kedge Keep D2  to 50 · ≈ 2.7 h` / `About 14 min a level` and no "then" |
| The first place is a try, or ◆ | the leg's tag as the strip has it: `Lower Guk D0 · a try  to 40 · ≈ 0.6 h`; `Kedge Keep D2 ◆` with the legend's words in the (i) |
| The route covers only part of the way | right: `≈ 3.1 h to 45` and under it `no hours yet for 45–50`; the place line is unchanged |
| A relevel with no crawl yet (Leveling's card) | the same card from the route answer (`reinc.now`), and no "How it's going" (nothing played: rule 2, no zero) |
| No route at these levels | `No route yet at these levels` / `Ask fills one in once you or players who share have played a few places here.` and the Ask link; no hours |
| Waiting (a choice changed, the answer on its way) | the card as it was, faded (`staleIf`), never blank (rule 9) |
| A "from here" route | the place line is the from-here route's; the route line is today's `fromHereLine` (`… this relevel only · Back to Fastest`) |
| At the cap, farming or between relevels | not shown: those cards are unchanged |
| Off the beta | Home unchanged (rule 24) |
| Narrow window, 150% | the right column drops under the place line; the place name may cut (`.ellip`), the levels and hours never (rule 26) |

**The numbers:** every number is the engine's route answer (`bandHome.toGo` / `reinc.now`): the first leg's place, its
"to", its hours, the hours to the cap and the uncovered levels. "About 18 min a level" is the first leg's own minutes a
level, given by the engine on the leg (the overlay's after-a-crawl line already shows it), not divided on the page.
Where levels come from players who share, the (i) beside the hours to 50 says so, as today (`Levels 41–50 are from
players who share: you haven't played them.`).

**Reused:** `.lbl`, `.big`, `.gold`, `.sub`, `.dim`, `.muted`, `.link`, `.ellip`, `.rstrip` with `askSegs`/`stopSeg`
and `levelTicks`, `bandVerdict`, `paceTiles`, `routeLine`/`fromHereLine`, `infoTip("bandToGo")`, `staleIf`. **New:** the
place line's size (one class, about 22–24 px, `font-weight: 650`, the leg's "to 42" in `.muted` beside it), the line
between the two halves, and the "How it's going" label row (`.lbl` left, the so-far facts right).

### The overlay before the first kill (slice 2)

Before:
```text
Waiting for your first kill                          Log on
Measuring starts at your first kill.
Level 38 · …
```
After, below the cap on a route:
```text
Castle of Mistmoore D0                   to 42 · 18 min a level
then Kedge Keep D2
Measuring starts at your first kill.
Level 38 · …
```
The place and the "then" line are the same legs the overlay already draws after a crawl (overlay-route-legs-only), from
the same route answer, so the overlay, Home and Ask name one place. Compact keeps the head line only. With no route, at
the cap, while reading the logs, with the log off, or on a loadout not known: today's words, unchanged. Off the beta:
unchanged.

## Slice 3, for the lead's Inbox

`first-evening-and-past-50 | (Beta) "Where to level" for a player with no visits of their own at these levels (a first
evening, or 51–55 after 12-08) says whose numbers it is, "from 3 players who share", and what's left: kunark-rehearsal's
"No numbers at 51–55 yet" | tonight-card slice 3 | standard, designer, est. · waits for kunark-rehearsal's words`

## Not doing

- **Slice 3, `first-evening-and-past-50`** (the Inbox row above) waits for kunark-rehearsal's words. Until it ships,
  Home in those states stays the page it is today, never an empty card. A first evening with no play shows today's Leveling card, with no
  "Where to level" (page test `AFirstEveningKeepsTodaysCardNotAnEmptyOne`). A character at 50 or above shows today's
  farming or Kunark day-one card (page test `AtTheCapHomeKeepsTodaysCard`). "From 3 players who share" and the
  51-55 words come with slice 3, after kunark-rehearsal's words.

## Done when

- [x] Home's hero opens on "Where to level": the first place, its "to", its hours, and the hours to the cap on the right - seen in main-home-where-to-level.png
- [x] "How it's going" (verdict, sentence, tiles) sits under it, and the old "Next: … until …" line is gone - seen in main-home-where-to-level.png
- [x] The route covering only part of the way says `≈ 3.1 h to 45` and `no hours yet for 45–50` - seen in main-home-where-to-level-partial.png
- [x] A relevel with no crawl shows the card from the route answer, with no "How it's going" - seen in main-home-unplayed.png
- [x] No route: "No route yet at these levels" and no hours - seen in main-home-where-to-level-none.png
- [x] The card never names a part of the route already played; the off-route banner is gone and its offer sits in the card - seen in main-home-where-to-level-offroute.png
- [x] The narrow window keeps the levels and hours whole - seen in main-home-where-to-level-narrow.png
- [x] Off the beta, Home is unchanged - seen in main-home.png
- [x] The overlay before the first kill names the route's first place, "to 42 · 18 min a level", and the next place - seen in overlay-waiting-route.png
- [x] With no route, the overlay still says "Waiting for your first kill" - seen in overlay-waiting.png
- [x] Each of the Home states above has a page test in `HomePageTests`, so a later merge can't drop it unseen
- [x] Home, Ask and the overlay show the same first place and hours (the one-relevel-number guard extended to the first leg)

## Reviews

- designer: 12-01, changes asked. The renders show the design for the played route, three places, part of the way,
  no route, off-route, narrow, off the beta, first evening, at the cap and the overlay (full and compact). One **must
  fix**: unplayed.png is not a state a player can reach. The card says NEC/MAG/BST 1 / 50 while Up next finishes
  SHD/SHM/WIZ 30 → 50 with the same ≈ 9.5 h. The place line says "Befallen D1 one run at 1 · ≈ 6.0 h" while the strip
  draws Befallen 1–30, and it has no "About N min a level". The fix: make the `home-unplayed` splice in DevSnapshots.cs
  one relevel, then render again. If "one run at 1" is still there, whereCard (home.js:623) should take "one run at" only
  from a token run's leg and say "to 30" otherwise. One **should fix**, made here: slice 3's "Not doing" line said "the
  designer's decision". It now says the slice waits for kunark-rehearsal's words.
- architect: 12-01, one must fix. `NowAnswers.Of` now takes the first two strip boxes, not the first two stops, and a box merges a place's difficulty change ("Mistmoore D0 to 42, D2 to 46" becomes "Mistmoore D0" to 46): the overlay's Next after a crawl loses the move to D2, and the waiting words and Home's card say "D0 to 46" with an averaged "min a level". Fix: the engine gives the first two stops once (unmerged, each with its own minutes a level), Home's card, the overlay's Next and its waiting words read that, and the strip keeps its boxes; a test with a same-place difficulty change. Proof of "same first place" otherwise holds: `WhereToLevelTests` ties Home's strip to the overlay's `Ahead`, and `RouteOneAnswerTests` ties Ask's strip to Home's.
- lead: 12-02, findings acted on, read by the lead, no second review. The architect's must fix: the engine gives the
  route's first two stops unjoined (`RouteAnswer.First`), with a WhereToLevelTests case for D0 to 42 then D2 to 46; Home's
  card, Up next and the overlay read it. The designer's must fix: `home-unplayed` is one relevel a player could have.
  By the user's choice, Up next says "to" `ReachesTo` when the route covers only part of the way, the same answer as the
  card. Plan's board still reads `where.Hours` as hours to 50 (queued by the coordinating lead to confirm). The
  designer's three slips outside this change went to docs/debt.md. Merged with beta-page-slips and history-kept; check green.

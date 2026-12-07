# Every stop says why, and its next best way

**Part 1 built (12-02, the engine).** The pages are part 2. Index:
[suggestions-three-questions](suggestions-three-questions.md) (the user's pick A1, with the #51 rule).

**Why:** Ask offered the Ruins of Old Guk crawl at level 18 with "players who share" and nothing else (report #51).
The player asks *why here?* and *what else?* After this, each stop on the route says what it rests on, in counts, and a
stop none of your own visits back also shows the next best way through its levels and what it costs.

**Players:** the fresh character (every stop rests on players who share, so every stop gets a next best line); the
regular (most stops are their own visits; the line shows on the jumps, typically 0–2 stops); not sharing (reads the
same counts). Worst today for the fresh character at a jump such as Guk at 18.

## Picture

Before: [before-guk.png](suggestions-three-questions/before-guk.png). After: [stop-says-why/after.png](stop-says-why/after.png)
(Guk's counts are from the shared runs, every other number is made up).

The options pass's A1 picture said "2 solo runs from 16 and 19 · 0–1 deaths". The app's community file holds counts
per place and level (all play, solo and grouped), not each run's start level or deaths, so this draft says what the
counts say. Start levels and deaths come with [shared-runs-detail](shared-runs-detail.md). The next best way is now a
way through the stop's levels and may be several places (the user's B note).

## What the player sees

**Ask, Your route, each stop's grey line** (`.askleg .ak`, as today): `Levels 18–25 · ` then the reason:
- Your visits only: `your 6 visits here` (your visits that played any of the stop's levels).
- Players who share only: `players who share: 2 runs at level 18, both solo` (runs that played the stop's first level;
  `all solo`, `15 solo`, or `all in groups`). When the stop's busiest level has at least twice the runs of its first
  level, it adds ` · most at 22–25`.
- Both: `your 3 visits here · players who share: 9 runs at level 35`.
- A try keeps its own words (`a try: 1 visit so far (…)`); a token run keeps its words; a pinned stop gets the reason.

**A second grey line, `Next best: …`,** on a stop none of your visits back, unless it is pinned, a try or a token run:
`Next best: Befallen D0 18–21, then Castle of Mistmoore D0 from 21 · +20 min`. Up to three places, each with its
levels ("from 21" when the last one carries on into the next stop), then `and 2 more places`. "Next best:" in the
text colour, the rest `.ak`. The price is plain text (rule 21), written by `timeWords` (rule 27): `+20 min`; on Most
motes and Balanced also the Major-eq, `+20 min · −6 Major-eq`; `about the same` when both round to nothing.
- When no other place has numbers at some of the stop's levels, no Next best line: the reason line ends
  ` · the only place with numbers at 18–20`.

**Home, Where to level:** the first place's line is as today; under it, a `.sub` line with the same reason, and the
same Next best line when it applies. The "then" place carries its short reason in brackets:
`then Castle of Mistmoore D0 to 35 (your 6 visits), and 2 more places`. Up next's "Next: …" keeps only the names:
the card above it on the same page has the reasons.

**The overlay, NEXT ON YOUR ROUTE:** the place, and its short reason in the dim line (`your 6 visits` or
`players who share: 2 runs at 18`). No Next best: changing the route is Ask's and Home's.

**No runs at all.** A level with no numbers is never a stop, so it gets no reason and no next best. On Kunark's first
night Ask and Home say only `No numbers at 51–55 yet.` (kunark-rehearsal), and Home's `no hours yet for 53–55`
(kunark-card-level-between moves where it starts) has nothing beside it. Below 50 a gap reads as today. Once 51–55 has
a few runs, its stops read like any other (`players who share: 1 run at level 51, solo · the only place with numbers
at 51–53`).

## Readers

- **The reason** (counts and words, long and short): one owner, a new `StopWhy` built in `RouteAnswers.RouteFor` from
  the cells' `PlaceLevels` (own, shared all-play and solo) and put on `RouteStop.Why` and on each `StripBox` it
  belongs to (copied, never rebuilt). Readers: askroute.js (the stop line), home.js `whereCard` (first place and
  "then"), `OverlayRows.WaitingWords`, the agreement test (owned-facts-agree).
- **The next best way:** one owner, `RouteAnswer`, from the route model solved again with that place left out at the
  stop's levels: a new `RouteAsk.Without` (place, from, to) that `RouteShape.Shape`'s `Options(L)` honours, every
  other level held to the route's own cell (`RouteAsk.Held`). The price is that route's hours and Major-eq less the
  route's, words by `RouteExplore.PriceWords` (as a try's). Never worked out on a page. Readers: askroute.js, home.js
  `whereCard` (first place), the agreement test. Later readers: other-ways-per-stop, players-like-you (narrows when it
  shows).
- **Cost:** one extra small solve per stop that shows the line (only the stop's levels are free; the rest are held):
  0–2 for a regular, up to the number of stops (4–6 on 1–50) for a fresh character. Worked out once per answer for
  the route in force and an Ask preview, not for Ask's three cards (they draw no stops), and kept with the answer in
  `TrackerService._routes` by its inputs' key, so Ask, Home and the overlay share one computation.

## Engine, as built

- `RouteCell.SharedSolo` (from the community file's solo view, `RouteModel.Cells`' third argument); `StopWhy` (`Long`, `Short`, `OwnVisits`, `SharedRuns`, `Solo`, `MostFrom/To`, `OnlyFrom/To`) and `NextBest` (`Places`, `More`, `Hours`, `T5`, `Price`, `Words`, `Line`) in `Analysis/StopWhy.cs`.
- `RouteStop.Why` / `.NextBest` and `StripBox.Why` / `.NextBest` (also `RouteToGo.Stops`, `.Strip`, `.First`): one owner, `StopFacts` (`Analysis/StopFacts.cs`), kept on the `RouteAnswer`; the next best is solved when first read and kept. A zone is left out at every difficulty (`RouteAsk.Without`); only then, when the level's best cell is the one left out, the solve keeps the difficulty and takes the other zones at it. Price words have one owner, `RouteExplore.PriceWords(hours, t5)`.
- A stop's reason counts your visits as the most any of its levels has, the shared runs at its first level; a next best stops at `ReachesTo` and a stop at or after it has none.

## Done when

- [x] A stop with only shared runs says the runs at its first level and how many solo - `StopWhySaysSharedCounts`
- [x] "most at a–b" shows only when the busiest level has twice the first level's runs - `StopWhyMostAtWhenThin`
- [x] The next best way covers the stop's levels and may be several places, priced against the whole route - `NextBestCoversTheStopsLevels`
- [x] No next best on a stop your visits back, a pin, a try or a token run - `NextBestOnlyWhereNoVisitOfYours`
- [x] No reason and no next best beside "No numbers at 51–55 yet." or a gap - `NoReasonBesideNoNumbers`
- [x] Ask, Home and the overlay draw the engine's words for the same stop - `EveryViewReadsTheSameFacts` (engine); the pages draw `why`/`nextBest` fields as they are
- [x] A fresh character's 1–50 answer takes under 50 ms more than today (a made-up 1–50 route of seven zones; only the next-best reads are timed) - `NextBestSolveCost`
- [x] Ask's stops - seen in `main-ask-route-why.png`; Home's card - seen in `main-home-where-why.png`; the overlay - seen in `overlay-waiting-route.png`

## Tier and estimate

Standard (players read something new; engine and pages, nothing stored or sent). From here about **330k**: engineer
220k, architect 50k, designer's review 60k (this design pass is spent). Was 300k with both designer passes, before the
B note made the next best a solve. **Cut first, if 12-05 is at risk:** (1) Home's Next best line (Home keeps the
reason, about 20k); (2) the overlay's short reason (about 25k); (3) "most at a–b" (about 15k). Ask's reason and Next
best are the floor.

## Not doing

- Start levels, deaths, rank: shared-runs-detail. A fold of other ways and "Use this way": other-ways-per-stop.
- The tour's route and Plan → Leveling: no stop lines today, none added.

## Where

`Analysis/RouteAnswer.cs` (`RouteStop`, `RouteFor`), `Analysis/RouteShape.cs` (`RouteAsk`, `Shape`'s `Options`),
`Analysis/RouteToGo.cs` (`StripBox`), `Analysis/RouteExplore.cs` (`PriceWords`), `Live/OverlayRows.cs`,
`web/js/askroute.js` (the stop at line ~268), `web/js/home.js` (`whereCard`), `DevSnapshots.cs` (the two shots).

## Pages, as built (part 2)

- Readers: Ask `.askleg` reads `legs[].why` and `legs[].nextBest` (RoutePage.cs); Home `whereCard` reads `first[].why.long`, `.nextBest.line` (first place) and `second.why.short` (the "then"); the overlay reads `NowStop.Why` (the short reason) in the waiting card's dim line.
- Cut: none. The page-level agreement is `NowPageAndRoutePageCarryTheSameWhy` (added in the fix round), besides the engine's `EveryViewReadsTheSameFacts`.
- Shots: `ask-route-why`, `home-where-why`, `overlay-waiting-route` (the overlay shows it in the waiting card).

## Reviews
- architect: 12-02, engine sound; must fix: Home's unplayed-relevel card (NowPage.first) dropped why/nextBest, counts "at level N" came from the ±1 window, the try and token-run cases were untested; should fix: the timing test, Options' fallback, one owner for price words. All fixed by a fresh engineer (2c0fc0ec, 7626ab84); the lead read the count and NowPage fixes.
- designer: 12-02, the reasons and Next best read as designed on Ask, Home and the overlay; should fix: the shot's made-up Next best on a pinned stop, Home's order (reason before "Then"), capitals at line starts, release note in the app's words. All fixed and re-rendered; "46–46" went to docs/debt.md.

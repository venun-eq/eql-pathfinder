# The overlay decides its rows once, keeps the XP penalty's number, and judges levels/h below the cap

**Why:** `OverlayWindow.DrawCrawl` and `DrawDone` each decide which rows show (two conditions that can drift), the
header cuts "+20% XP to level" off when the place's name is long (and drops it for a D4 crawl), and a D4 crawl below 50
shows levels/h grey with no verdict. Routes audit 11-26 #14 (design.md rule 19: below the cap levels/h is always shown
and judged) and #22 (on routes: `≈ 3.4 h to 50 on your route`, `NEXT ON YOUR ROUTE`, `Usual: N players who share`),
with the words and mock-ups of [routes-design.md](routes-design.md) "The overlay" (overlay-after.png, overlay-d0.png).
The overlay shows engine answers (engineering rule 14): the rows, words and tones come from `OverlayRows`.
**Players:** everyone leveling below 50 (rows, penalty, levels/h verdict); players on the routes beta (route words).

## What the player sees
- **Rows:** one plan for the crawl card and the done card: leveling = Levels/h, T5-eq/h, Kill speed, XP per kill; a farmed
  or grouped crawl below the cap = **Levels/h**, T5-eq/h, Kills/min (both judged rows kept before any drop); at the cap and raids as today. Levels/h never drops out below 50.
- **One tone rule, both yardsticks, on and off routes:** Levels/h is held against its own tick; inside the band `on pace` (grey), past it `x% slower` (red) or `x% faster` (green). Levels/h is the first row of every crawl card below the cap.
- **Levels/h is judged below the cap, for everyone:** a tick (your usual here), its own bar colour, its own word (`on pace`,
  `12% fast`, `19% slow`, `warming up`, `no usual yet`); T5-eq/h keeps its judge beside it (rule 21). At D0 the card keeps today's four rows (routes-design says levels/h only there: an open question, not built).
- **The XP penalty's number** (`+20% XP to level`) has its own line under the header, never trimmed by a long place name, on the
  crawl and the done card, wherever the trio's penalty is above 0 (a motes-judged D4 crawl too).
- **On routes (beta):** the level row says `≈ 3.7 h to 50 on route` (the mock-up's words, so the level bar keeps its width); between crawls `NEXT ON YOUR ROUTE`
  replaces `NEXT · estimated T5-eq/h`; Levels/h says `25% faster than the usual here` / `25% slower than the usual here`; with no usual
  of yours, players who share are the yardstick: `Levels/h: 5 players who share. Yours counts from your 3rd visit; this is your 2nd.`

## Done when
- [x] One place decides the rows for both cards, and the crawl card's and done card's rows agree - `OverlayRowsTests`
- [x] Levels/h is in every row set below the cap, and out of the cap's - `OverlayRowsTests`
- [x] The penalty's words come from one function; none at +0% - `OverlayRowsTests`
- [x] Levels/h gets a tick, a tone and a word from the engine; off routes the old words, on routes the "than the usual here" words - `OverlayRowsTests`
- [x] With no usual of yours on routes, players who share are the yardstick, with the foot and the visit count - `OverlayRowsTests`
- [x] One tone rule for both yardsticks, on and off routes - `OverlayRowsTests.OneToneRuleForBothYardsticksOnAndOffRoutes`
- [x] Below the cap both judged rows show before the first drop; above it, an empty row drops - `OverlayRowsTests.BelowTheCapBothJudgedRowsShowBeforeAnyDrop`
- [x] A live farmed crawl carries its levels verdict off the beta too (History's stay beta only) - `VerdictsTests`
- [x] The route's words: ETA with its note, NEXT ON YOUR ROUTE - `OverlayRowsTests`
- [x] D4 and D0, on routes and off, seen in docs/specs/overlay-rows/after-*.png

## Edge cases
- Nothing yet / too little: `warming up` under the rate's kills; `no usual yet` with no usual and under 3 players who share (a grey bar, no foot).
- Loadout not known: no verdicts, as today. A try's crawl: nothing judges it, as today.
- A farming crawl at the cap: T5-eq/h alone. Raid: boss only.
- A non-buyer's cap and the done card's bar line: unchanged. Off the beta, no route word anywhere.
- Narrow window: the penalty wraps on its own line; the words wrap above the bar.

## Not doing
- Levels/h usual from the route's band (`BandCompare`): the overlay's levels/h is judged on RunPace's usual, as History's `Leveled`.
- History, Home, place by place: unchanged.
- D0's rows and its grey levels/h: left for the separate overlay UX pass (designer, after this branch).

## Where
`src/EqlPathfinder.Engine/Live/OverlayRows.cs`, `Verdicts.cs`, `TrackerService.Snapshots.cs`, `OverlayWindow.xaml(.cs)`, `DevSnapshots.cs`.

## Reviews
- engineer: D0 on routes shows today's four rows; routes-design says "levels/h only" at D0-D2 (question for the user, not built).
- architect: first pass 2 must fix (the beta gate leaked through the model's EtaNote; the live levels verdict unproven) and 2 should fix (the dashed bar read from text; a misplaced summary), all fixed by a fresh engineer with service-level tests (OverlayOffBetaTests). Second pass after merging routes-one-gate: no must fix; T5-eq/h kept beside Levels/h on a first visit (Shows takes the row), the spec's row order and the tone rule's test, fixed by the lead.
- designer: first pass 4 must fix (gate leak; levels/h worded from kill speed; two tone rules; NEXT ON YOUR ROUTE without units) and 3 should fix (Levels/h first, the foot names its number, the done card's T5 word, "on route"), all fixed. Second pass: no must fix; Levels/h never takes kill speed's word without a tick, and the T5 foot reads "Against your usual here", fixed by the lead. Its ideas (a long "125% faster than the usual here" at the card's edge; compact has no penalty line; D0's header "on pace" green beside a grey row) go to the overlay UX pass.

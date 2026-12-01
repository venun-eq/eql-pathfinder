# Kunark day one: Home's 50 → 55 card shows how it's going

**Standard**, est. 250k, designer first and after. Holds 1.0: ships before 12-08. From the designer's review of
[route-kunark-day-one](route-kunark-day-one.md) (11-29), with day-one-relevels-card merged in (11-30).

**Why:** on Kunark's day, most players level a trio from 50 that never reincarnated. Home already heads that card
`LEVELING NOW · 50 → 55`, but it says nothing about the play: no hours, no levels/h, an empty strip, and "4 levels to
go" with no word on why there are no hours. The play past 50 isn't grouped as anything (Journeys.Build skips a group
that starts at the cap of its day), so Home has nothing to read. And the "Your relevels" card under it says "Mostly
D4, like Ask's route: best 8.7 h · typical 9.7 h": hours for 1–50, beside a card for 50–55 (rule 18).

**Players:** everyone who owns Kunark and levels past 50 on a trio with no reincarnation since: the regular, and the
player whose log was turned on that day alike. A non-buyer (cap 50) gets none of this: Home keeps the bar at 50
(kunark-owned-answer). Not sharing changes nothing here: nobody has numbers at 51–55 on day one.

## What the player sees

Before (12-09, PAL/MNK/SHM Iksar at 51, 1.2 h played since 50):

```text
LEVELING NOW · 50 → 55                                                          51 / 55
PAL / MNK / SHM Iksar                                                      4 levels to go
[No extra XP to level past 50]
                                                     (no strip: nothing played past 50 is drawn)
No route past 50 yet: ...                                           Ask: where to level →
Your route: Like you play · places past 50 once there are numbers

Your relevels   Mostly D4, like Ask's route: best 8.7 h · typical 9.7 h          All relevels →
One bar per relevel, ... Faded: mostly at another difficulty, so not compared. Your best and the latest five.
★ WAR/CLR/RNG  [=========]                         (bars for 1–50, the best starred, some faded)
```

After ([home-kunark-day-one.png](routes-design/home-kunark-day-one.png), the routes design's mock-up; the layout
is the card Home draws today, so no new mock-up):

```text
LEVELING NOW · 50 → 55                                                          51 / 55
PAL / MNK / SHM Iksar                                 1.2 h since 50 · 4 levels to go (i)
[No extra XP to level past 50] (i)
1.6 levels/h since 50                                                  (grey: no verdict)
No usual at 51–55 yet: your play and players who share fill it in.
[ Kunark place D0 |: 51–55: no numbers yet ]
50        51        52        53        54        55
No route past 50 yet: ...                                           Ask: where to level →
Your route: Like you play · places past 50 once there are numbers

Your relevels   Levels 1–50                                                     All relevels →
One bar per relevel, as long as its active hours, coloured by where the hours went. Your latest five.
WAR/CLR/RNG  [=========]                                (no star, none faded: nothing compared)
```

Changed from the mock-up: "1.6 levels/h at 51" reads "since 50", because the number is all play since 50 and
"at 51" reads as level 51's alone (rule 1). "Nobody has played them. Players who share fill in first" became "your
play and players who share fill it in": Pathfinder can't know that nobody has played them (rule 2), and it's one
sentence. The chip keeps today's words.

### The hero, by state

- **Nothing yet** (at 50 on the day, nothing played past it): as today. `50 / 55`, `5 levels to go (i)`, no "since",
  no levels/h line, no strip segment.
- **Too little** (played past 50, no rate yet): `14 min since 50 · 5 levels to go (i)`; the levels/h line reads
  `Levels/h once a crawl past 50 is done or ${rateFromKills()} kills in` (dim), with the same "No usual" line under it.
  The strip shows the place being played, up to the white "now" mark.
- **Plenty** (the picture above): `1.2 h since 50`, `1.6 levels/h since 50` in the hero's big text weight but
  `var(--gray)` (rule 21: no verdict judges it), the "No usual" line in `.dim`, the places played past 50 as segments
  on the strip (as relevelStops draws a relevel's), the gap `51–55: no numbers yet` after them.
- **Numbers arriving** (the route has hours for some levels): the to-go reads `≈ 54 min to 54 · no hours yet for
  54–55 (i)` (today's `bandToGo` words, from the engine), and the "No usual" line names only the levels the engine
  says have none: `No usual at 54–55 yet: ...`. Levels/h stays grey in this branch (see Not doing).
- **Waiting** (a re-read, a changed choice): the card stays drawn, faded (`staleIf`), as today.
- **A done relevel played on past 50** (finished at 50 on 12-05): History and Campaign keep it done at 50; Home's card
  is this one, "since 50" counting only the play past 50.
- **A trio that filled 50's bar before the day** (rule 25): it starts at 51, so the words read "since 51" and "levels/h since 51" (the record's From, never a literal 50).
- **The window:** narrow, the right column wraps between "1.2 h since 50" and "4 levels to go (i)", each kept whole
  (`white-space: nowrap`).

### The (i) on "4 levels to go"

A new `INFO` entry in core.js, `pastCapToGo`:

- title `No hours yet`, q `Why are there no hours to go?`
- body: `<p>Nobody has numbers at 51–55 yet. A place gets hours once you've played it ${usualRuns()} times at those
  levels, or ${usualRuns()} players who share have.</p><p>Until then, the levels count down as you ding.</p>`

The levels come from the engine (51–55 here; 54–55 once numbers arrive), never literals.

### Your relevels, under a 50 → 55 card

Only while Home's card is a leveling past the old cap. Every other Home keeps today's card.
- Head: `Levels 1–50` (`.muted`), where it said "Mostly D4, like Ask's route: best … · typical …" or "None … like
  Ask's route yet".
- No ★, no faded bars, no best: the bars are the latest five (or all, if fewer), by end date.
- The dim line: `One bar per relevel, as long as its active hours, coloured by where the hours went.` plus `Your
  latest five.` when there are more. The "Faded: …" sentence goes.

### Reused, and new
- Reused: the leveling card's layout (`levelingHero`), `.lbl`, `.big.num`, `.num.muted`, `b.gold`, `.dim`, `.rstrip`
  with `stopSeg`/`rhere`/`levelTicks`, `gapSegs`, `infoTip`, `timeWords` for every span (rule 27), the
  `relevelsCard` bars.
- New: the levels/h line (a `div` like the band verdict's, `font-size: 15px`, grey), the `pastCapToGo` INFO entry, the
  relevels card's past-cap head.
- Every number is the engine's (one engine answer per shown number): hours since, levels/h, the levels with no usual
  and the to-go. The page draws them and works nothing out.

## Done when
- [x] On 12-09 at 51 after 1.2 h past 50, the card shows "1.2 h since 50", a grey "1.6 levels/h since 50", "No usual at
  51–55 yet: your play and players who share fill it in." and "4 levels to go" with its (i) - seen in
  home-kunark-day-one.png
- [x] The strip shows the place played past 50 from 50 to the now mark, then "51–55: no numbers yet" - seen in
  home-kunark-day-one.png
- [x] The (i) on "4 levels to go" opens "No hours yet" with the words above - seen in home-kunark-day-one-togo.png
- [x] Played past 50 with no rate yet: "14 min since 50" and the dim "Levels/h once …" line, no number - seen in
  home-kunark-day-one-early.png
- [x] With route hours for 51–54: "≈ 54 min to 54 · no hours yet for 54–55" (rule 27) and "No usual at 54–55 yet" - seen in
  home-kunark-day-one-shared.png
- [x] Under the 50 → 55 card, Your relevels reads "Levels 1–50", with no "like Ask's route", best, typical, ★ or faded
  bar - seen in home-kunark-day-one.png
- [x] Under an ordinary relevel's or Leveling card below 50, Your relevels is unchanged - seen in main-home.png
- [x] A non-buyer at 50 after 12-08 gets no 50 → 55 card - a test (the engineer names it)
- [x] Journeys.Build, Campaign, History, Relevels.Of and SharePayload give the same answers with and without play past
  the old cap - a test (the engineer names it)

## Not doing
- **A verdict on levels/h once shared numbers arrive** (rule 19 wants it): the band compare on the past-cap
  leveling, its splits and race cards. Nobody has numbers on 12-08, so day one is right without it; it needs its own
  row soon after (the designer's report, 11-30).
- The overlay (its "Levels/h 1.6 · no usual yet" is the routes design's, not this branch's).
- A first leveling from 1 (no reincarnation either): route-kunark-day-one's edge case, unchanged.

## Notes for the engineer (architect, 11-30)
Group the play past the old cap as a `Leveling` record (TrioKey, Members, From, To, Start, End, ActiveHours, Legs,
Curve; init-only CrawlIds, Kills, Finished, KillPace) from a new `Journeys.PastCap`, not a `Journey`.
`Journeys.Build`, Campaign, History, `Relevels.Of` and `SharePayload` are unchanged (a Done-when line proves it). A
non-buyer gets none. A done relevel played on stays done. relevel-levelings will extend the record later
(`Journey.Levelings` reuses it with `On` and `Waits` added init-only), so keep it plain.

## Reviews
- designer: review of the screenshots (11-30): checked home-kunark-day-one, -togo, -early, -shared and a fresh
  main-home.png (relevel 12 at 37/50: its race card and strip as on main; the relevels card's new head is behind
  `pastCap`, so nothing else moves). Must fix: the strip with numbers arriving draws no route between the now mark
  and the gap (52–54 blank, while the words say "≈ 54 min to 54" and the legend says "dashed = your route ahead"),
  and the shared shot's fixture has hours with no route, so it shows "No route past 50 yet … no crawls there" beside
  them. Should fix: the gap's tooltip says "nobody has played them", the claim this design took out (rule 2); D0
  places draw solid and unlabelled, as D4 does (race.js, from before this branch: on every strip, main-home.png's
  Mistmoore and Kedge too). Taken: "No usual" starting where the route's hours stop (the line, the gap and the to-go
  read one engine span); "54 min" for the spec's "0.9 h" (rule 27).
- architect: review of the diff (11-30): must fix: with nothing played past 50, or a route covering every level
  to 55, the card lost today's "≈ X h to 55 on your route" line and dashed strip; the `pastCapToGo` (i) named 51–55
  while its line names the engine's span; race.js `stopSeg`, `askSegs` and `where` took D0 as false (this branch is
  the first strip with D0 places, so fixed here, the designer's should fix too). Should fix: the unchanged-outputs test
  also compares Relevels.Of, SharePayload's relevels and reincarnations, paces and History's groupings now. All fixed
  in 71b9254e and 038bfe9d with the designer's must fixes (dashed route ahead before the gap, the shared fixture, the
  gap's tooltip), with a routed and a narrow shot; the lead read the fix pass. Debt: Up next's hours past 50, and the
  routed strip drawn on 1–55.

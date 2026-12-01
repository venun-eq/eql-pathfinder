# Token runs: a reinc-token place or a pin is one run, not a stretch of levels

**Why:** The reinc token needs one finished crawl in each of 5 of the 8 places, not levels there. Today Your route
(Ask, beta) puts each token place, and each pin, on a whole level, so it sent the user to Nagafen's Lair D2 for 44–46 at
the slowest rate on the route (2.0 levels/h, 59 min). The user, 11-25: "We don't need to level in nagafens lair. We
just need to do one run … run it at 45 or even 46, where the level/h is low, to get it out of the way, or earlier in
the process if the level/h is better and motes are okay." And on pins: "Kedge is one of the best places for
levels/hour. If I pin it for a reinc-token place, it should still be able to keep me there for multiple levels
depending on my 'How you level' preference."
**Players:** the regular on the beta with a token round open, and anyone who pins a dungeon. Built on
[routes-you-can-shape](routes-you-can-shape.md); its words stay except where this page says otherwise.

## What the player sees

**The rule in one line:** a token place or a pin is at least one run. It costs the run's time less what the XP it earns
saves on the levels around it, and it goes where that is least: often where the route is slowest, because there the
run's XP saves the most. It stays for levels only where leveling there is worth it for How you level, as any other
place does (design rule 8: time first, the cheapest path).

### Before and after (the user's route, 35–50, Like you play)

![Today](token-runs/ask-route-before.png)

Today: Nagafen's Lair D2 holds 44–46 for 59 min at 2.0 levels/h, the slowest leg but one. The token card says
"Fit the rest into this relevel · no extra time", which doesn't match.

![After](token-runs/ask-route-after.png)

After (mock-up, made-up numbers on the real route): Kedge Keep D1 keeps 43–46, then one Lair run at 46 (22 min, 70% of
a level), then Hate D1 from where the run left off. 6.4 h becomes 6.1 h, with one more move. Under the picture, what
differs from the mock-up: **the strip gets no tick for the run's end** (the "46.7" under the bar is the mock-up's
slip): a run sits on the tick of the level it is played at, and the next leg starts at that same tick.

### Ask → Your route

**The strip** (`.askbar`): a run is a segment of its own, its own colour, centred on the tick of its level, always 24 px wide
in a 28 px slot of its own taken from the bar's width, so no leg is covered (a leg left under 24 px shows no label and
keeps at least 14 px), labelled `◆` alone (no `D2`: the leg below says it), with a 2 px gap
of the card's colour each side so it never touches its neighbours (rule 12). Its `title`: `Nagafen's Lair D2 ◆, one
run at 46`. The legs either side keep their whole levels.

**The legs** (`.askleg`), the run's row:
- name as any leg: `Nagafen's Lair D2 ◆`, plus ` (pinned)` when it's a pin;
- under it: `One run at 46 · 70% of a level · your visits and players who share` (where the numbers come from, as
  every leg says);
- time: the run's minutes (`22 min`); levels/h and T5-eq/h: the run's own rates, so the player sees why it's only one
  run.
- The leg after it keeps its whole levels (`Levels 46–48`) and its time is less by what the run gave. Its levels/h is
  its own rate over the levels it really plays (46.7–48), never its whole levels over its shorter time.
- `70% of a level`: the run's XP as the game's XP bar shows it, to the nearest 10%. Over a whole level: `1.3 levels`.

**The token card** (`.tchip`): a place the route plays as a run reads `Nagafen's Lair (one run at 46 · +5 min)`; one it
levels through keeps `Kedge (route, 38–40)`. The price is what that place added when it was fitted; a place that adds
nothing says nothing (no "+0 min", no "free"). The switch keeps one total: `Fit the rest into this relevel · +5 min`,
and the chips' prices add up to it.

**Pins** (`.pinrow`), the same words: `Castle of Mistmoore D4 · one run at 30 · +9 min`, or a stretch as today:
`Kedge Keep D2 · 38–43 · already on your route` (the mock-up's pin). A pin landing on a stretch shows the whole stretch
the route stays there, not its first level.

**At the ding** (design rule 25). A run can go after the ding to the cap, when that is cheapest:
- strip: the bar keeps 30 px at its right end only when there is such a run; the segment sits there after a 4 px gap,
  and the cap's tick stays at the ding. It never sits inside the bar, so it never reads as levels gained;
- leg: `One run at 50, after the ding · its XP is banked toward 51` for a trio that levels on, and `One run at 50, after
  the ding` for one Campaign reincarnates next (its XP is then worth nothing and its price is the whole run, so it goes
  here only when nowhere else is cheaper). Never "wasted", never as levels;
- chip: `Nagafen's Lair (one run at 50, after the ding · +31 min)`.
- Which trio keeps it: the one Campaign levels on past the cap. With no campaign plan the XP counts for nothing in the
  price, so the price is never smaller than it may be (rule 2), and the words say neither.

### States
- **Nothing yet / too little:** a place with no run time anywhere (no finished crawl there at those levels in your
  visits or players who share) is placed as today, on a whole level, worded as a stretch. A run's minutes are never a
  guess (rule 2).
- **Plenty:** up to 5 token places and 8 pins, some runs, some stretches. Two runs at one level sit side by side, each
  24 px with its gap, centred on the tick together.
- **Waiting:** as today: the pick fades (`.stale`) until the preview answers; nothing new.
- **Wrong:** none new (nothing is sent).
- **The window:** at 1,150 px and 150% scaling a 24 px run stays readable; a chip with a price wraps inside
  `.tchips` as today. The long leg line wraps under the name, never over the numbers.
- **Off the beta:** nothing changes (routes-you-can-shape).

### Reused and new
Reused: `.askbar .leg`, `.askleg`, `.tchip`, `.pinrow`, `.rbox`, `.stale`, the `◆` mark, `ROUTE_COLORS`. New: a leg's
`run` flag (and the run's level and share of a level) in the route field and the preview, a chip's and a pin's price
and `run`, the strip's run segment and its after-the-ding room. The words come from the engine, as the other route
words do (`RouteWordsTests`).

### Home and the overlay
They don't draw the route yet (compare-by-band). When they do, a run reads `then Nagafen's Lair D2 ◆ · one run at 46`
and never as a stretch with levels. Not this branch's to build.

## Done when
- [x] A token place is one run where that is cheapest: its price is its time less what its XP saves on the levels
      around it, and Lair no longer holds 44–46 on a route like the user's - test
- [x] A token place or a pin stays for levels only where leveling there beats the alternatives for the choice in force;
      a pinned Kedge on a route that levels there keeps its stretch - test
- [x] A run after the ding to the cap counts its XP toward the price only for a trio Campaign levels on past the cap - test
- [x] A place with no run time anywhere is placed on a whole level, as today - test
- [x] The run's segment on the strip: its own colour, `◆` only, 24 px, centred on its level's tick, a gap each side, no
      tick for its end - seen in ask-route-run.png
- [x] The run's leg row: `One run at 46 · 70% of a level · <source>`, the run's time and rates; the next leg's levels/h
      over the levels it plays - seen in ask-route-run.png
- [x] The token chip `Nagafen's Lair (one run at 46 · +5 min)`, prices adding up to the switch's total, no price where
      a place adds nothing - seen in ask-route-run.png
- [x] A pin as one run reads `<place> D4 · one run at 30 · +9 min`; a pin on a stretch shows the whole stretch - seen
      in ask-route-run.png
- [x] A run after the ding: room at the bar's right end, `One run at 50, after the ding`, the chip's `after the ding` - seen in
      ask-route-ding.png
      (docs/debt.md)
- [x] The two new shots added to DevSnapshots' Ask route sequence (`ask-route-run`, `ask-route-ding`)

## For the engineer (what the player can't see)
- **Check first why Lair is on the user's route today.** The real render says the token adds "no extra time", so
  Lair D2 44–46 may be the solver's own pick: Like you play fixes D2 at 44–45 (the user's last relevels played D2
  there, likely their own Lair token runs), and Lair may be the only D2 cell there. If so, one-run token places alone
  won't move it, and the fix is shared with the queue's "Like you play by stretch" row: a past relevel's token run is
  a run, not the difficulty of its levels. Say which in the spec before building.
- A run's minutes and XP: the median finished crawl at that place and difficulty near that level, yours blended with
  the shared as cells are.

## Not doing
- Choosing where the run goes by hand (e.g. "move it to 30"): an idea in the designer's report, not asked for.
- The run after the ding reading `· its XP is banked toward 51`: the words are built, but nothing sets `BanksPastCap` until a Campaign plan levels the trio past the cap (debt e2615f5).
- Home's and the overlay's route lines (compare-by-band).

## Engineer's notes (11-25)
- **Lair on the user's route:** not checkable here (their data). With Like you play a fixed D2 level takes `Best(L, 2)` whatever the token says, so if Lair is the only D2 cell at 44-45, Lair stays there as the player's own difficulty; that is the like-you-play-bands branch's. This branch fixes the token's and the pin's own placement.
- **A run's numbers:** your finished crawls only (median minutes and XP of crawls that began at that level, else the level below, then above), in `PlaceLevels.Runs` (not serialized, never sent). The shared files have none, so a place only others have played is placed on a whole level as today. Debt: carry runs in the shared files.
- **Price:** run hours less min(1, its levels) of the chosen step's hours at the tick (XP over a whole level saves no more than that level: never a smaller price than it may be). Moves to and from the run are paid. After the ding: a credit only with `RouteAsk.BanksPastCap`; nothing sets it yet (no Campaign hook), so today it is always false.
- **Edge cases:** no run data -> a whole level; two runs at one tick -> savings clamp at one level; a pin or token place already on the route as a stretch -> no run, price 0; a run at the first level starts with no move.

- **Review fixes (11-25):** merged main (a level that holds runs tries every state; Balanced's steadiness cost stays out of Moves and the hours shown). A pin or token place kept as a level keeps its full step, so a run's saving comes off once. The strip gives each run a 28 px slot taken from the bar's width (so no leg is covered; a run is always 24 px, its "true share when wider" is dropped); a leg under 24 px shows no label; the switch is the sum of its chips; an after-the-ding row shows "-" for levels/h; a pin's "D4 · 28–35" stays together; the track ends at the ding run. The two demo routes are rebuilt (one run at a place off the route, totals that match). A pinned place off the free route holds several levels when it is slightly quicker and the move is paid once (RouteRunTests); the strip's pixel layout is proven by the shots only.

## Reviews
- designer: first review, 4 must fix (the run covered its neighbours' legs, narrow legs' labels collided, the switch's
  total didn't match its chips, the demo routes weren't routes the engine makes) and 3 should fix (the track ran past
  the ding run, an after-the-ding row showed levels/h, a pin's text wrapped mid-phrase); second review (e155353, shots
  ask-route-run, -run-legs, -ding, -ding-legs, -run-narrow, -run-narrow-legs): all fixed, nothing to fix. Checked: the
  run sits on 47's tick with a gap each side at both widths; the 45–47 leg drops its label at 1,150 px; the chips add up
  to the switch (+15, and +35 after the ding); legs and moves add up to 8.6 h and 9.0 h; the run's 1.9 levels/h is 70%
  of a level over 22 min and Hate's 3.6 levels/h is over the 2.3 levels it plays; the ding run sits after the 50 tick
  and reads "—" for levels/h. Idea, not this change: with nine legs `ROUTE_COLORS` repeats, so the ding run takes New
  Sebilis's blue.
- architect: first review, 1 must fix (a pin or token place kept as a level kept its already-reduced step, so a run's
  saving came off that level again on every re-solve) and should fixes on the tests (a pin holding levels past a run,
  Most motes' placement, the token total) and on merging main's Solve; second review (527976b..e155353): nothing to
  fix. Checked: Solve keeps the best state per (place, difficulty), and off a run level its predecessors (own key, same
  place, best two overall) are exact since every switch or move costs the same; a run level tries every state; Moves
  and `HoursOf` leave the steadiness cost out; `Full()` is on all three forced paths (pin, token on route, token
  placed); the double-saving test fails without it; the demo runs' moves, saving and prices match what Solve does.
  Not blocking: at a run level a difficulty change at the run's own place pays no switching cost.

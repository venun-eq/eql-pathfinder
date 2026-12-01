# Routes audit, the player's side (designer, 11-26)

The whole routes feature (route-model, compare-by-band, routes-you-can-shape, routes-shape-settings, routes-explore,
routes-help) walked as each player in design.md, across Home, the overlay, Ask, Settings → How you play, the tour, the
beta notice, Help, History and Campaign. Renders: `--snapshot` from a copy of the user's database (off-screen, isolated),
plus the beta's Home drawn from the snapshot's own beta page data in headless Edge. qa audits the engine side
separately.

## Checks

| # | Check | Result |
|---|---|---|
| 1 | Home's verdict equals the sum of its splits (53 min = −10 −10 +11 −4 −27 −5 −8) and the race's "53 min ahead at 43" | pass |
| 2 | "To go" agrees: hero `≈ 3.5 h to go on your route`, race end `you ≈ 9.9 h` (6.4 + 3.5), Up next; one answer (docs/model.md) | pass |
| 3 | The off-route notice when play went harder than the route | **draft** [off-route-both-ways](off-route-both-ways.md) |
| 4 | After "Fastest from here": Home, Settings and Ask say it's this relevel's only | **draft** [off-route-both-ways](off-route-both-ways.md) |
| 5 | Swapping loadouts mid-relevel: route per character; "Fastest from here", the try and the off-route dismissal keyed to the relevel (`RelevelKey`), so a swap shows each relevel its own | pass in the engine; Settings flips its lit button on a swap while a "from here" is on: part of 4 |
| 6 | A changed trio, a new loadout: Home's loadout cards as today; the route takes the trio on now | pass (not rendered on routes: DevSnapshots draws those cards off routes) |
| 7 | After reincarnating: a new relevel key, so "from here", the try and the notice start fresh; the token count carries on from the log | pass (code) |
| 8 | At the cap: Ask's route for "the next relevel" uses the trio on now at today's XP | **draft** [route-next-relevel-at-cap](route-next-relevel-at-cap.md) |
| 9 | New player: Ask's cards, See the world "everywhere is new to you yet", Settings without "At +X% XP" | pass |
| 10 | The five choices' names: Like you play / Most motes / Balanced / Fastest / See the world the same in Ask, Settings, Help, Home's route line; "Like I play" in the tour and the notice (first person, by design) | pass |
| 11 | Home's route line wording ("D2 all the way" for the rest of a relevel), the ◆ legend, "Ask's route →" | **draft** [routes-words-pass](routes-words-pass.md) |
| 12 | The tour's How you level: foot names a source for numbers the cards don't show | **draft** [routes-words-pass](routes-words-pass.md) |
| 13 | Help: routes card against the other cards; "doesn't forecast hours for a trio" contradicts "to go on your route" | **draft** [routes-words-pass](routes-words-pass.md); "at least 2 of them" matches the community file's 2 players: pass |
| 14 | Levels/h judged below the cap on every page (rule 19, replaced 11-25): Settings' farm line, place by place, Visits, the overlay | **draft** [levels-judged-below-cap](levels-judged-below-cap.md); overlay = `overlay-rows` |
| 15 | History: no "mostly D4" / "mixed"; Relevels' "How it went" | **draft** [relevels-how-it-went](relevels-how-it-went.md) |
| 16 | "Your best played this way" on Home (the signed-off yardstick's second half) | **draft** [band-best-this-way](band-best-this-way.md) |
| 17 | Beta gates and beta words: Help and the tour read Join the beta alone; the notice says "New in the beta" and shows at the cap | **draft** [routes-one-gate](routes-one-gate.md), for release-1-0 |
| 18 | Settings' trade line and See the world's card show Balanced's numbers twice when See the world is Balanced's route (`See the world 9.6 h, 410` beside `Balanced 9.6 h, 410`) | add to `same-route-cards` (queued) |
| 19 | The splits' ahead rows under "Usual (h)"; a try's row | queued: `splits-ahead-usual` |
| 20 | Campaign's leveling row hours on routes come from the route (model.md); planned runs show no hours | pass |
| 21 | Off routes: Home, Ask, History unchanged (main-home.png) | pass |
| 22 | Overlay on routes: "≈ 3.4 h to 50" without "on route", `NEXT · estimated T5-eq/h` rather than `NEXT ON YOUR ROUTE`, no "Usual: N players who share" foot (routes-design, "The overlay") | add to `overlay-rows` with 14; not rendered on routes (the overlay renders are off routes) |
| 23 | Review renders: `main-ask-steppers*.png` (From and To) all show Help since routes-help's shot (`show('help')` and nothing shows Ask again), so Ask's stepper states are no longer rendered | add to `devsnapshots-from-data` (one line: `show('ask')` before the steppers shots) |
| 24 | Not routes: place by place and Visits show `Nagafen's Lair D2 42–42` (a crawl that gained under a level) | not this change: belongs with `visits-tab` |
| 25 | Kunark (55) on routes | not rendered here; Ask past 50 is `ask-bands-past-cap` (queued) |

## Inbox rows (for the lead to merge into docs/queue.md)

| # | Row | What the player gets | From | Tier, budget | Waits for | P | You |
|---|---|---|---|---|---|---|---|
| | [off-route-both-ways](specs/off-route-both-ways.md) | (Beta) Back at D4 on a D2 route, the notice offers Most motes from here, not Fastest; "from here" says it's this relevel's only on Home, Settings and Ask, with a way back | routes-audit 11-26, designer | risky (a saved field: `RoutePrefs`), 300k est., designer | | P1 | |
| | [routes-words-pass](specs/routes-words-pass.md) | (Beta) Home's route line says "D2 to 50", not "all the way"; the ◆ legend always; "Your route →"; the tour's cards carry the numbers its foot names; Help stops saying hours aren't forecast | routes-audit 11-26, designer | small, 120k est., designer | | P2 | |
| | [levels-judged-below-cap](specs/levels-judged-below-cap.md) | (Beta) Below the cap, levels/h is judged on place by place, Visits and Settings' words too, as Home's verdict already is (rule 19); overlay-rows joins 1.0 for the overlay | routes-audit 11-26, designer; overlay-rows | standard, 250k est., designer | | P2 | |
| | [relevels-how-it-went](specs/relevels-how-it-went.md) | (Beta) History says how a relevel went by its levels ("D4 1–35 · D2 35–43"), never "mostly D4" | routes-audit 11-26, designer; routes-design Done when | standard, 250k est., designer | | P2 | |
| | [routes-one-gate](specs/routes-one-gate.md) | Routes turn on in one place; Help and the tour stop showing routes on a regular build; the notice says "New: your route" at 1.0 | routes-audit 11-26, designer; release-1-0 | small, 100k est., merge into release-1-0 | | P2 | |
| | [band-best-this-way](specs/band-best-this-way.md) | (Beta) Home on routes shows your best when a relevel was played the same way, as signed off | routes-audit 11-26, designer; compare-by-band "Not built here" | standard, 250k est., designer | | P3 | |
| | [route-next-relevel-at-cap](specs/route-next-relevel-at-cap.md) | (Beta) At the cap, Ask's route names your next relevel's trio and its XP after reincarnating | routes-audit 11-26, designer | standard, 200k est. | penalty-one-answer | P3 | |

Into existing rows (their id in From): `same-route-cards` (#18), `overlay-rows` (#14, #22; and into the v1.0
milestone), `devsnapshots-from-data` (#23).

**Hold 1.0:** off-route-both-ways, routes-words-pass, levels-judged-below-cap (with overlay-rows), relevels-how-it-went,
routes-one-gate. Not: band-best-this-way (recommended before), route-next-relevel-at-cap.

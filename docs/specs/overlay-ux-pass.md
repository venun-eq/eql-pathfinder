# The overlay reads like today's app (draft: the user took every pick, 11-30)

**Why:** the user, 11-30, after overlay-rows: "perhaps we should consider if the UX/UI of it should be updated. The
application has gone through a decent amount of changes since". The overlay is the relevel planner's live view
(complement stance, docs/queue.md), so it should say what Home says, in Home's words, with one verdict per number.
**Players:** everyone leveling below 50 with the overlay on; Compact users; players on the routes beta.

## Today, rendered from the logs (11-30, main at d36f8643)

| D0 crawl | D0, slow | Compact | Done card | Done, dings 50 | D4 on routes |
|---|---|---|---|---|---|
| ![](overlay-ux-pass/before-d0.png) | ![](overlay-ux-pass/before-d0-slow.png) | ![](overlay-ux-pass/before-compact.png) | ![](overlay-ux-pass/before-done.png) | ![](overlay-ux-pass/before-done-ding.png) | ![](overlay-ux-pass/before-d4-route.png) |

What a player meets against today's app:
1. **D0 shows four rows**: T5-eq/h grey (nothing judges it below D3, rule 19), Kill speed and XP per kill green when all is well (a line that only says all is well is noise).
2. **The header's verdict is Kill speed's**: "24% slow" in red above a grey Levels/h (rule 21). D4 cards put each word on its row.
3. **Compact has no "+20% XP to level"** (rule 10: show the penalty of the level the player is at).
4. **"125% faster than the usual here"** runs to the card's edge, the yardstick repeated on every row.
5. **The done card is an equation** ("2.0 levels/h from kills = 3.0 kills/min × 60 × 1.13% of a level"), no bars, and its title is cut ("Kedge Keep D0 do…", "Kedge Kee…"): queue row overlay-done-card, debt.md line 38 (DrawDone's words in code-behind).
6. **The level row isn't Home's**: "next 7m" (rule 27 says "7 min"), "≈3.7 h to 50 on route" where Home says "≈ 3.6 h to go on your route", and nothing of Home's "1.4 h ahead of your usual".

## The choices (the user, 11-30: "they all look good", every pick below; overlay-crawl-card before 12-08, the other two after 1.0)

| # | Question | Pick | Others |
|---|---|---|---|
| 1 | D0–D2 rows | **C:** Levels/h alone, judged, with one line saying why only when it is off its tick ("Slow kills: 3.1 a minute, your usual here 4.1. XP per kill normal here.") | A today's four rows; B Levels/h only (routes-design) |
| 2 | Header verdict | **B:** the clock only; each row says its own word, on every card | A keep; C header takes Levels/h's word, rows wordless |
| 3 | Compact penalty | **B:** in the level row, "next 7 min · +20% XP to level" | A leave out; C its own line |
| 4 | Long words | **B:** "125% faster" / "19% slower" / "on pace" on both yardsticks; the foot names it once: "Against your usual here: your 6 visits." | A keep; C time words ("10 min a level, usual 23") |
| 5 | Done card | **B:** the crawl card's rows, finished; title "✓ Kedge Keep D0 done", time on the right, the result on the line under it ("≈ +0.82 levels · +30% XP to level"); the equation goes to Help | A fix the cut title only; C one summary line, then NEXT |
| 6 | Level row | **C:** Home's number and words ("≈ 3.6 h to 50", "next 7 min"), and on routes one line "This relevel: 1.4 h ahead of your usual", from Home's answer | A "7 min" only; B Home's number and words, no standing line |

## What the player sees (with the picks)

| D0 on pace | D0 slow | Compact | Long word | Done | Done, dings 50 | D4 on routes |
|---|---|---|---|---|---|---|
| ![](overlay-ux-pass/after-d0-pace.png) | ![](overlay-ux-pass/after-d0-slow.png) | ![](overlay-ux-pass/after-compact.png) | ![](overlay-ux-pass/after-long-word.png) | ![](overlay-ux-pass/after-done.png) | ![](overlay-ux-pass/after-done-ding.png) | ![](overlay-ux-pass/after-d4-route.png) |

Sketches in the overlay's colours and sizes (headless Edge), not renders. Words:
- Header: place and difficulty, the clock (crawl) or `20 min` (done). No verdict word in the header.
- Penalty: `+20% XP to level` under the title (Standard, Detailed); in the level row in Compact; none at +0%.
- Judged row: label, number, word (`on pace` grey, `19% slower` red, `12% faster` green, `warming up`, `no usual yet`), full-width bar with its tick. T5-eq/h says `more` / `less`.
- D0–D2 why line, only off the tick: `Slow kills: 3.1 a minute, your usual here 4.1.` / `XP per kill low for here.`, coloured by its own verdict.
- Foot: `Against your usual here: your N visits.` or `Against N players who share.` (today's foot words, shortened).
- Done: `✓ <place> done` · `<N> min`; under it `≈ +0.82 levels` (or `+0.62 levels, then +30% of 50's bar`) `· +30% XP to level`; a crawl that dings the cap: `To the ding, in 5 active minutes. 50's bar is kept for 51, unless these classes and race reincarnate first.` (rule 30: not "this trio").
- Level row: `next 7 min · ≈ 3.6 h to 50` (rule 27); on routes `This relevel: 1.4 h ahead of your usual` in the verdict's colour.

Reused: OverlayWindow's Row, the judged-row layout of the D4 cards, the level footer, the foot note. New: the why line (from RunNote's slow note), the done card's sub-line, the standing line.

## Edge cases
- Nothing yet / too little: `no usual yet` / `warming up` on the row; no why line; no standing line until Home has one.
- Loadout not known: dashed bars, `type /who` stays in the foot, not the header.
- At 50: T5-eq/h alone, as today. Raid: boss only (DevSnapshots can't render a raid, debt.md line 73).
- Off the routes beta: no standing line, no route words (rule 24).
- 150% scaling and a long place name: the title keeps the whole name and wraps; the result never shares its line.

## Done when (for the build, after the choices)
- [ ] D0–D2 crawl, on pace and slow - seen in rows-d0.png, leveling-slow.png
- [ ] No verdict in any header - seen in leveling-slow.png, early.png, not-known.png
- [ ] Compact shows the penalty - seen in rows-d4-compact.png
- [ ] Short words with the foot naming the yardstick, on routes and off - seen in rows-d4-route-shared.png
- [ ] Done card: whole title, rows, no equation - seen in done-leveling.png, done-dinging.png, rows-done-d4-route.png
- [ ] Level row in Home's words and number - seen in rows-d4-route.png

## Also found (not a choice; each goes with the branch that touches it)
- NEXT's heading says `Lv/h`; the rows say `Levels/h`.
- Detailed's `tick = your usual here at 45, from 14 runs` and Home's "runs" against the overlay's "visits": one word.
- The bar line's "unless this trio reincarnates" (rule 30), as queue row penalty-words-classes-and-race.

## Not doing
- The overlay's look beyond the card (fonts, colours, sizes): it already matches Home's palette.
- Detailed's session and last-crawls lists: unchanged.

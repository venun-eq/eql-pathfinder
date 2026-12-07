# The beta's pages read right

**Why:** before the beta's pages are everyone's (1.0), each says one true thing in the game's words. Eleven slips
from the 12-01 beta review (N4, N6, N8, N9, N10, C7, C2, C10), the Inbox (route-banner-played-part,
cap-fill-line-when-none-fits, tour-says-what-t5-is) and ux-small-slips' Ask sources card line. Gate: everyone.
Release: patch, outside 1.0 (target: in it if green by 12-06). Queue row 4.

**Out of scope:** Home's order and everything above "how it's going" (tonight-card owns it); any new number.

## What the player sees

Checked on 12-01 against main at 98850e6f: `--snapshot` from a copy of the database, and a beta copy
(`SELFTEST=mock`, `"Beta": true`) on Plan → Leveling. Every slip below is still there; none is dropped.

### 1. One trio, one name: the game's (N4)

| | Before | After |
|---|---|---|
| Plan → Leveling, Next, the tiles and The trios, in order | `BER/PAL/ROG` | `PAL/ROG/BER` |
| Ask (unchanged, already right) | `PAL/ROG/BER` | `PAL/ROG/BER` |
| Who levels | `HIE, BER, PAL, ROG 1→50` | `PAL, ROG, BER 1→50 · High Elf 1→50` |

A trio is written in the order the game wrote it (the log's /who, as Ask already shows it: the page data's
`homeNow.now.trio` is `PAL/ROG/BER` while the board says `BER/PAL/ROG`). A trio the log has never seen keeps the
plan's order. The race is never in a list of classes: it follows them, named in full, after a `·`.
When the race's levels differ from the classes', its own range shows (`· High Elf 1→50`); when the race is at 50 it
isn't in Who levels at all. Before: [before-plan-leveling.png](beta-page-slips/before-plan-leveling.png) (made-up
state).

### 2. Plan → Leveling keeps the race apart (N8)

Seen on real play 12-01: a High Elf reincarnated today at PAL/ROG/BER 44, and the board says
`3 of 16 classes below 50, 13 and Barbarian at 50`, with `BAR 50` among the class chips under AT 50 and High Elf
nowhere. Two faults: the board's race is an old one, and the race sits among the classes.

- The board shows one race: the one you're on now (the page data's `homeNow.now.race`), never a race you played
  before. Past races are Roster's.
- The race gets a slim column of its own at the left of the board, labelled `RACE`, before `1–9`: one tile,
  `High Elf 44` with its trio under it as a class tile has (`1 PAL/ROG/BER`), or a chip `High Elf 50` at the cap.
  Reuses `.lcol.lslim`, `.ltile`, `.capchip`. The level columns hold classes only.
- The count line counts classes and names the race on now: `3 of 16 classes below 50, 13 at 50 · High Elf 44`.
- Nothing known about the race on now (no /who since the reincarnation): the column says `type /who` in `.dim`, as
  the board's empty state does.

### 3. Races you haven't unlocked asks, and says what it assumes (N9)

| Before | After |
|---|---|
| `RACES YOU HAVEN'T UNLOCKED` over 16 plain chips: reads as "you have none" | `WHICH RACES HAVE YOU UNLOCKED?` · `.dim`: `Pathfinder plans as if you have all 16. Untick any you haven't: it's planned last.` |

Each race is a chip: ticked (`✓ Human`, gold, `aria-pressed="true"`) by default; a click unticks it
(`Human · not unlocked`, plain) and plans it last, as `locked` does today. A race the log or Roster shows you've
reincarnated with (rank 1 or more) can't be unticked: it reads `✓ Barbarian · played`, not a button (rule 6). The
stored setting is unchanged (the unticked races are `locked`).

### 4. The farm answer says the time it is from (N10)

Ask → Mote farm at my level, `Since the 11-10 patch` chosen, when no shared farm has enough players since the patch:

| Before | After |
|---|---|
| Under your best place: `All time (before the 11-10 patch there were no fragments, so older rates run lower), at 50.` | `Since the 11-10 patch, at 50.` |

Your rows are since the patch, so the line under them says so. The players' table below keeps its own label,
`Players who share · all time: none has enough players since the patch yet`. `All time` appears only when the
player chose All time.

### 5. Ask's side card fits, and the page never scrolls sideways (ux-small-slips)

Before (main-ask-sources-new-player.png): `Where this answer comes from` cuts `None yet: every crawl you play fro…` at
its right edge, and a sideways scrollbar runs under the page. After: the value wraps inside the card
(`None yet: every crawl you play / from now on counts.`), and Ask has no sideways scroll at 1274 px wide, at the
narrow window, or at 150%.

### 6. Home's place rows show the levels they judge (C7) - Home, page test

Seen on real play: `Estate of Unrest D0 18–24 · 0.5 · 0.3 · −3 min`, where 18–21 have no usual, so the 0.3 h usual
and the minutes cover 21–24 only and the row doesn't add up.

| Before | After |
|---|---|
| `Estate of Unrest D0 18–24` · You `0.5` · Usual `0.3` · `−3 min` | `Estate of Unrest D0 18–24`, and under it in `.dim` 11.5px: `judged at 21–24 · no usual at 18–21 yet` · You `≈ 0.2` · Usual `0.3` · its minutes |

When a stretch has levels with no usual, the You column shows the hours of the judged levels (the engine's
`JudgedHours`, with `≈` because it's the stretch's hours split by levels) and the second line names both ranges
(levels as `lvRange` writes them). A stretch fully judged is unchanged: one line, its hours, no `≈`. A stretch with
no usual at all is unchanged (`no usual`). The `+/−` column and its colour are the engine's, as today.

### 7. The bar's hatching has a key (C10) - Home, page test

Home's strips (the relevel's route strip and 50's bar strip) stripe a part played below D4, with no word for it.
After: wherever a strip draws a striped part, its key adds `striped = D0 to D3`, after `dashed = your route ahead`
(`dashed = your route ahead · striped = D0 to D3`). No striped part: no such words. History's race legend says
`striped = D1 to D3` over the same stripes, which also fall on D0: it says `striped = D0 to D3` too.

### 8. "reinc" says "reincarnation" (C2)

| Before | After |
|---|---|
| Ask's route: `Next reinc token: 5 of 8` | `Next reincarnation token: 5 of 8` |
| Home's strip key: `◆ counts toward your next reinc token (5 of 8 places)` | `◆ counts toward your next reincarnation token (5 of 8 places)` |

Every other "reinc" a player can read, in the pages or in the engine's words (a route's token line), the same way.

### 9. The tour says what Major-eq is (C2, Inbox 8)

majors-not-t5eq renamed the unit and left this line to this branch (its spec, "The tour's one line"). A newcomer
first meets the unit on the tour's first step, in the Every mote counted tile.

| Before | After |
|---|---|
| **Every mote counted** · `In Major-equivalent, with drops above Major called out as they land.` | **Every mote counted** · `Each mote and fragment you loot counts as the Major motes it's worth (a Greater is 2), and drops above Major are called out as they land.` |

### 10. Plan stops promising a bar no run reaches (Inbox 4)

Plan → Reincarnations, Your runs, the leveling run's line: `…, then fill 50's bar before 12-08`, while the line under
it says `No more runs fit before Kunark on 12-08`. After: when the run being leveled doesn't reach 50 by 12-08, the
line ends without `then fill 50's bar before 12-08`. The line under it is unchanged and says the rest. Whether the run
reaches 50 by then is the engine's (capFill or the deadline's count), never the page's sum (rule: one engine answer
per number). When it does reach 50 by then, the words stay.

### 11. Home's off-route banner names the route ahead (Inbox 1) - NOT DOING

At 36 the gold banner says `You've leveled at D4 since 30 (…). Your route says D4 to 36.`, over a route line from 36
on that says D2. After: the route's words start at the level you're at, `Your route says D2 from 36.` (the engine's
`offRoute.routeWords`). **This item leaves this branch** if tonight-card's design replaces the banner: it then goes
to tonight-card. Home's order is tonight-card's.

## States

Each slip is words or a part of a page that's already there, so its states are that page's. The ones that change:
no race known on now (2: `type /who`), no shared farm since the patch (4), a new player with no crawls (5), a
stretch with no usual, part usual and all usual (6), a strip with and without a part below D4 (7).

## Done when

- [x] Plan → Leveling writes the trio on now `PAL/ROG/BER` in Next, the tiles and the order, and Who levels reads `PAL, ROG, BER 44→50 · High Elf 44→50` - seen in main-plan-leveling.png
- [x] The board has a `RACE` column with the race on now, no race among the class chips, and the count line reads `… classes below 50, … at 50 · <race> <level>` - seen in main-plan-leveling.png and a beta copy's Plan → Leveling (High Elf, not Barbarian)
- [x] `Which races have you unlocked?` with every race ticked by default, a played race fixed, an unticked race `· not unlocked` - seen in main-campaign-more.png
- [x] Under `Since the 11-10 patch`, the line under your farm says `Since the 11-10 patch`, and the players' table keeps its all-time label - seen in main-ask-farm50.png
- [x] Ask's sources card wraps a new player's `None yet…` inside the card, and no sideways scrollbar - seen in main-ask-sources-new-player.png and main-ask-route-run-narrow.png
- [x] Home's place row with part of its levels judged shows `judged at 21–24 · no usual at 18–21 yet` and `≈` hours of those levels; a fully judged row is unchanged - seen in a beta copy's Home, and a HomePageTests case for each
- [x] Home's strip key says `striped = D0 to D3` when a striped part is drawn, and not when none is; History's legend says D0 to D3 - seen in main-home-farming-bar-route.png, main-relevels-routes.png, and a HomePageTests case for each
- [x] No "reinc" as a word a player can read: `Next reincarnation token` - seen in main-ask-route-token-quicker.png, and the page text test
- [x] The tour's Every mote counted tile explains Major-eq in the words above - seen in welcome-welcome.png
- [x] Plan's leveling run line has no `then fill 50's bar before 12-08` when no run reaches 50 by then - seen in main-campaign-cap-none.png

### Designer's review, 12-01

Rendered at 24e7c69d: `--snapshot` on the 11-19 Kestrel demo logs, and Home's place rows with a made-up partly
judged stretch in headless Edge.

- Seen and right: the race chips (main-campaign-more.png), the sources card's wrap at 1274 px
  (main-ask-sources-new-player.png), the striped key (main-home-farming-bar-route.png and a made-up relevel strip),
  `judged at 21–24 · no usual at 18–21 yet` with `≈ 0.2`, and the fully judged and no-usual rows unchanged (Home
  render), `Next reincarnation token: 3 of 5` (main-ask-route-token-quicker.png), the tour tile (welcome-1-welcome.png),
  `BER, PAL, ROG 1→50 · High Elf 1→50` and the count line `· High Elf 1` (main-plan-leveling.png).
- **Must fix:** main-plan-leveling.png, the RACE column: the tile `High Elf 1` / `1 BER/PAL/ROG` is wider than the
  slim column and runs under the `1–9` column's first tile (rule 12, nothing touches). Size the column to its tile
  (min-content of the race's tile, or the width `High Elf 44` + `1 PAL/ROG/BER` needs in the game's font), so the
  tile sits inside its column with the board's usual gap.
- **Should fix:** main-ask-farm50.png, the sources card: `7 crawls at 50 since the patch` and `24 players · 5,018
  crawls ·` run to the card's right border, with none of the left side's padding. Let the value column shrink
  (`min-width: 0`) inside the card's padding, as the new player's value now does.
- **Should fix:** main-ask-route-run-narrow.png, the question tabs: `Every place` sticks out past the Ask card's right
  edge at the narrow window (slip 5's promise: Ask fits at narrow). Let the tabs wrap or tighten at that width.
- Not confirmed by these renders: the trio on now in the game's order (the made-up board's trio is one the log never
  saw), slip 4's line (the demo has no farm of its own since the patch, so `All time` is the players' and true),
  slip 10 (main-campaign-cap-none.png stops above Your runs), History's legend (below the shot), the sources card at
  narrow and at 150%.

## Not doing

- Item 11 (the off-route banner's route words): moves to tonight-card, whose "Where to level" card replaces the banner.

## Reviews

- architect: 3 must fix (the race-on-now filter proven only as a unit, so it moved into `LevelingBoard.Of` with a board test that has an old Barbarian; Ask's since-patch farm line checked only in source, now a drawn-page test; Home's !band key drew stripes without naming them, now keyed and tested), 3 should fix (a played race still locked was planned last, now `Campaign.StillLocked` drops it without touching the stored setting; the trio's game order moved from campaign.js into `BoardPage.GameOrder`; `askKeep` wraps by the caller's flag). All fixed (e9b4bfff, 17199d59, ebc89eb5). Checked: N9 stores nothing new.
- designer: 1 must fix (the RACE tile ran under the 1–9 column: the column is now as wide as its tile, seen in main-plan-leveling.png) and 2 should fix (the sources card's text against its right border, `min-width: 0`; Ask's "Every place" tab out of the card at narrow width, the tabs wrap), plus the idea of naming Major-eq in the tour tile. All fixed and seen in the engineer's renders. The trio's game order and History's legend weren't seen in the demo renders; page tests cover them.

# Below the cap, levels/h is judged everywhere, as rule 19 says

Routes-audit 11-26, designer; designed and built 11-30. Beta: routes; at 1.0 for everyone.

**Why:** design.md rule 19 was replaced on 11-25 (the user, routes: "Levels/h should always be prominently tracked no
matter the goal … Even if I'm doing D4 content, I want to know how my levels/h compare to other D4 runs"). Home's
verdict follows it in the beta, but four places still say and do the old rule, so on one relevel the player reads two:
- **Settings → How you play**, the farm row: `Pathfinder judges a visit at these by T5-eq per hour against your usual
  there, and the rest as leveling, by levels per hour. …`
- **Help → How you play and the farm rate:** the same rule in the same words.
- **Home → This relevel, place by place:** `Farmed difficulties are judged in T5-eq an hour`; each D4 row's only verdict
  is `Usual T5-eq/h`, and its levels/h is plain. Directly above, the verdict says `53 min ahead of your usual` for the
  same levels.
- **History → Visits:** a D4 row below the cap carries only its T5-eq/h word, and the Verdict column's tip and the
  Leveling, Farming and Grouped filters' tips state the old rule.

The overlay (T5-eq/h first and judged at D4 below the cap, levels/h grey) is `overlay-rows`' (routes-audit #14), in
the 1.0 milestone already.

**Players:** the regular who levels at D4 (most of the user's relevels); the casual who reads Settings to learn what
the switch does. A new player has no rows, and the card and Visits stay as they are for them.

## Before

![Place by place: D4 rows judged by T5-eq/h only](levels-judged-below-cap/main-home-band-lower.png)

![Settings explains the old rule](levels-judged-below-cap/main-settings-how-you-play.png)

![The overlay at D4 below the cap (overlay-rows' part)](levels-judged-below-cap/overlay-motes-leveling-standard.png)

## What the player sees

**The rule on screen.** Below the cap (`cap()`: 50, then 55), a visit at a farmed difficulty (default D3, D4), in
grouped play or in an instance never finished gets the leveling verdict a D0 visit gets, and its T5-eq/h verdict
beside it, levels/h first. The leveling verdict is the existing one (kill speed's word, `On pace`, `19% slow`,
`12% fast`; the amber place chip; `low XP per kill`), against your usual at the same place and difficulty, solo or
group the same: D4 against D4. At the cap, nothing changes: T5-eq/h alone. Raids: their boss, as today. "Below the cap"
is the level the visit started at.

**Settings → How you play,** the farm row's line (replaces both sentences before "To rank places"):

> Below 50, every visit is judged by levels per hour; at these difficulties, in grouped play and in instances you
> never finished, by T5-eq per hour too. At 50, by T5-eq per hour alone. To rank places your own way, use Ask.

(50 is `cap()` both times.)

**Help → How you play and the farm rate,** the paragraph's first two sentences:

> Below the level cap, Pathfinder judges every visit by levels per hour against your usual at that place and
> difficulty; at the difficulties you farm (Settings → How you play), in grouped play and in instances you never
> finished, by T5-eq per hour too. At the cap, by T5-eq per hour alone. On Ask, Rank by decides what "best" means:

The Settings link stays the button it is now.

**Home → This relevel, place by place.** The card's line:

> Levels/h falls about 4–7% a level everywhere. Each row says if it was you or the place; at difficulties you farm,
> it judges T5-eq/h too.

A row at a farmed difficulty, or grouped, below the cap:
- **Chips:** two, stacked in the row's right column, right-aligned, 4 px apart: the leveling chip on top (the one a
  D0 row would get: the amber `Hate levels faster`, else kill speed's word, else `No usual yet`), the T5-eq/h chip
  under it (`farmChip` as today, `Grouped · ` prefix included). Stacked, because the side column is 380 px and two
  chips side by side squeeze the place name and its numbers into a sliver.
- **Sub-line:** as today, `11.1 → 8.5 levels/h · 77 T5-eq/h`, and now with the leveling row's sentences after it:
  `. Hate levels faster at this difficulty.` or `. 2 runs slow on kills.`
- **Too little:** with no usual for either, one chip, `No usual yet`, not two. With no rate yet for either, one
  chip, `Too short to judge yet`, and the sub-line `Too short for a rate yet` as today. When only one has its usual
  or rate, both chips show, the other one grey and naming its measure: `No usual T5-eq/h yet` (`Grouped · ` kept when
  grouped) or `No usual levels/h yet`. A single chip stays `No usual yet`, without the `Grouped · `.

**History → Visits,** a D3/D4, grouped or unfinished row below the cap: the Verdict cell leads with the leveling words
as a D0 row has them (`On pace`, `19% slow`, `low XP per kill`, `Hate levels faster`), then ` · ` and the T5-eq/h word
(`12% less T5-eq/h`, `Grouped · Usual T5-eq/h`). With no usual for either: `no usual yet` once; no rate for either:
`too short` once. With one of the two missing, it names its measure: `no usual T5-eq/h yet` (`Grouped · ` kept) or
`no usual levels/h yet`. At the cap, as today.

The Verdict column's tip:

> Judged by what you played. Below 50, every visit by levels per hour: kill speed against your usual at the same
> place and difficulty (on pace is within one run's normal swing), and another place at the same difficulty that
> levels faster, by your crawls before that one. At D3, D4 (your farmed difficulties), in grouped play and in
> instances you did not finish, by T5-eq per active hour too, against your usual of the same kind there. At 50, by
> T5-eq per hour alone. Raids: the boss.

(`D3, D4` is `farmWords()`.) The filters' tips:
- **Leveling:** `Crawls below 50 at difficulties you don't farm: judged by levels per hour.`
- **Farming:** `Your farmed difficulties (D3, D4; Settings → How you play), instances you left before they completed,
  and everything at 50: judged by T5-eq per hour, and below 50 by levels per hour too.`
- **Grouped:** `Played in a group: judged by T5-eq per hour against your other grouped visits, and below 50 by levels
  per hour too.`

The filters keep their kinds: a D4 visit below the cap is still under Farming.

**Waiting:** after the farmed difficulties change in Settings, both verdicts fade until refreshed, as the T5-eq/h one
does today (`farmWaiting`, `stale`).

**Off the beta:** every word and verdict above reads as today, Settings and Help included, until the routes gate
comes off at 1.0 and everyone reads the new ones. The words follow the same switch as the verdicts
(`data.settings.beta`), so no player reads a rule the page beside it doesn't follow. Anything else that reads a visit's
kill speed (the Kill speed tile, a relevel's own pace) is unchanged off the beta.

**Reused:** the verdict chips (`.chip`, `good`/`warn`/`amber`), `farmChip`, `paceChips`' leveling words, `.legrow`,
`.setrow`, the `stale` fade. **New:** the stacked chip column in a `.legrow` (a small flex column, no new colour).

## Done when
- [x] Settings' farm row says every visit below 50 is judged by levels per hour, and these difficulties by T5-eq per hour too - seen in main-levels-judged-settings.png
- [x] Help's farm-rate paragraph says the same - seen in main-levels-judged-help.png
- [x] Place by place's line says each row says if it was you or the place, and T5-eq/h too where you farm - seen in main-levels-judged-home-band-lower.png
- [x] A D4 row in place by place has its leveling chip above its T5-eq/h chip, nothing touching - seen in main-levels-judged-home-band-lower.png
- [x] A D4 row below 50 in Visits leads with its leveling word, then ` · ` and its T5-eq/h word - seen in main-levels-judged-crawls.png
- [x] Off the beta, Settings, Help, place by place and Visits read as today - a page test (HomePageTests' kind)

**Severity:** should fix (two rules on one page). **Holds 1.0:** yes; at 1.0 rule 19 is the rule for everyone.

## Reviews

- architect: one must fix (no engine test for Stretches' StopLevelPace/StopLevelSlow) and three should fixes (farmWord's prefix by argument and Home's both-none chip, the usual test with earlier D3 and other-place visits, 0.85 named once as KillSpeeds.SlowEdge); all fixed (6e4d1342 and the commit before). The Kill speed tile, a relevel's own pace and off-beta pages found unchanged; debt logged for Home's leveling-stop count (4f6ca21d).
- designer: one must fix (a grey "no usual yet" beside a word that judges read as a contradiction; it now names its measure, "no usual T5-eq/h yet" or "no usual levels/h yet") and two should fixes (the Home band shot changed no row; no beta Help shot); all fixed, shots main-levels-judged-*. Home's "T5-eq/h · the place" tile during a D4 crawl stays out of this branch (Inbox: live-tile-levels-judged).

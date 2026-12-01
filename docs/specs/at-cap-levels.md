# At the cap, a visit shows the bar it filled

**Tier:** risky (what's stored: visits are re-read once; the user allowed it, 11-25). design.md rule 25.

**Why:** At 50, Crawls leaves Gained empty and a quest hand-in still reads as levels ("+0.05"), so a player farming
the cap sees nothing for the bar they fill, though it's kept for Kunark's 51 (12-08). A crawl's completion XP reads
"+R?" until the next ding, sometimes hours later, and never at the cap. A visit that dings 50 early shows its levels
an hour over the whole visit, so 1 level in 8 minutes reads 1.6 Lv/h. After: an at-cap visit shows the % of the bar
it filled, the completion XP shows at once as "≈" (20% of the crawl's kill XP, findings below), and a dinging visit's
Lv/h stops at the ding. A bar filled on a trio that then reincarnates, before the cap rose, is worth nothing.
**Players:** the regular at the cap (farming, between relevels) and on a relevel; worst for a trio about to
reincarnate, told a bar it will lose is "banked".

```text
Crawls, today                                   after (numbers made up)
Nek 4  50→50  Gained              Lv/h          Nek 4  50→50  Bar +19% ≈          (kept for 51)
Kedge 4 38→39 Gained 1.15 +R?     Lv/h 2.4      Kedge 4 38→39 Gained ≈1.37        Lv/h ≈2.9
Nek 4  49→50  Gained 1.00         Lv/h 1.6      Nek 4  49→50  Gained 1.00 +30% bar Lv/h 7.5 (to the ding)
```

## Done when
- [x] A hand-in's XP at the cap fills the bar and gains no level - `AHandInAtTheCapFillsTheBarAndGainsNoLevels`
- [x] A crawl's completion XP at the cap is a fifth of the bar its kills filled, marked an estimate - `ACrawlsCompletionXpAtTheCapIsAFifthOfTheBarItFilled`
- [x] Below the cap the completion XP is an estimate at once (20% of the kill XP), and the ding replaces it with the measured one - `ACrawlsCompletionXpIsAFifthOfTheCrawlsXpUntilTheDingSizesIt`
- [x] A crawl over several levels converts each kill to raw XP by its level's bar, and the fifth back into the bar it lands in - `ACrawlSpanningLevelsEstimatesItsCompletionXpInRawXp`
- [x] Completion XP that dings spills into the next bar by the table (39→40: 3.5% of 40, not 8%) - `ACompletionXpThatDingsSpillsIntoTheNextBarByTheTable`
- [x] Completion XP that dings the cap stops sizing; the rest goes into the cap's bar by the table - `ARewardThatDingsTheCapStopsSizingAndBanksTheRest`
- [x] The table is the fitted one in the findings - `EachLevelsBarIsTheFittedOne`
- [x] A dinging visit's levels an hour count the minutes to the ding; the rest is bar - `ADingingVisitsLevelsAnHourStopAtTheDing`
- [x] An at-cap visit is worth nothing when a reincarnation clearly on its loadout follows before the cap rises - `AnAtCapVisitIsWorthNothingWhenItsOwnLoadoutReincarnates`
- [x] Another trio's, or a trio carried with no /who in the visit, keeps its bar - `AnAtCapVisitKeepsItsBarWhenTheReincarnationIsNotClearlyItsLoadout`
- [x] A cap that rose first (Kunark) keeps the bar - `AnAtCapVisitKeepsItsBarWhenTheCapRisesBeforeTheReincarnation`
- [x] The data message carries the bar and its estimate flag - `PageDataTests` (every field listed)
- [x] History: an at-cap visit's Gained reads "+N% bar", Lv/h empty - seen in main-crawls-cap.png (the "At 50" group)
- [x] History: a crawl not yet sized reads "≈" in Gained and Lv/h, and no "+R?" or "~" remains - seen in main-crawls-cap.png
- [x] History: a visit that dings the cap reads "0.62 +30% bar" and "7.5 to ding" - seen in main-crawls-cap.png
- [x] History: a visit lost to a reincarnation reads "+N% bar, lost", dim - seen in main-crawls-lost.png (the fixture has no lost visit: that row, and Home's 71%, were patched in by DevSnapshots.cs, so the words are proven and the data is a stand-in)
- [x] Overlay done card at the cap: the dim "+N% of 50's bar, kept for 51 unless this trio reincarnates" line - seen in overlay-done-farming.png (its crawl set at the cap)
- [x] Overlay done card below the cap: "≈ +1.37 levels" and the "estimated until your next ding" line - seen in overlay-done-leveling.png (its reward not sized yet)
- [x] Home's farming chips end with "+N% of 50's bar" - seen in main-home-farming-classes-changed.png, or a farming shot with a session bar

## What the player sees

![Sketch: History's rows, the overlay's done card three ways, Home's chip](at-cap-levels/sketch.png)

A sketch in app.css (headless Edge, made-up rows), not the real window: no layout changes, only the words in an
existing cell, row or chip. Changed from the picture above: the "≈" goes before the number everywhere, the "(kept
for 51)" words moved into the hover and the overlay line, and a dinging visit's bar sits in Gained beside its levels.

**One mark, one meaning.** "≈" (dim, before the number) means "this includes the completion XP, estimated". It
replaces the gold "+R?" and the dim "~" (two rewards in one level, now split by their estimates). The ding that
sizes the reward drops the "≈". The cap and the next level come from the data (50 and 51 here), never literals.

**History → Visits, Gained and Lv/h** (`crawls.js` COLS; no new class):
| State | Gained | Lv/h | Hover on Gained (or Lv/h) |
|---|---|---|---|
| Below the cap, sized by a ding | `1.15` (today) | `2.4` | none (today) |
| Below the cap, not sized yet | `≈1.37` | `≈2.9` | "1.15 levels from kills and ≈0.22 from the completion XP, a fifth of the XP the kills gave. Your next ding measures it." |
| No kill XP known (all unsized) | `1.15 +?` (dim "+?") | as today | "Plus the completion XP, measured at your next ding." |
| Dings the cap | `0.62 +30% bar` | `7.5 to ding` ("to ding" dim) | Lv/h: "Levels an active hour up to the ding to 50: 0.62 levels in 5 active minutes. After the ding it filled 30% of 50's bar." |
| At the cap, kept | `+19% bar` (`≈+19% bar` with a reward not sized) | empty (today) | "19% of level 50's bar. It gives no level now and is kept for 51 when the cap rises, unless PAL/MNK/SHM reincarnates first." Add ", with the completion XP estimated" after "bar" when "≈" |
| At the cap, lost | `+24% bar, lost` all dim | empty | "Lost to the reincarnation on 11-23: WAR/CLR/RNG reincarnated before the cap rose and started again at 1." |
| At the cap, the cap since rose | `+19% bar` | empty | "19% of level 50's bar, carried into 51 when the cap rose." |

- No colour on any of it: no verdict judges the bar (rule 21). "Lost" is a fact, dim, never `--warn` or red.
- Gained's column tip adds: "At 50, the share of 50's bar filled: no level now, kept for 51. ≈: the completion XP
  is estimated until your next ding."
- The "levels gained" tile sums levels only; the bar is never added to it (rule 25: never show the bar as levels).
- Sorting by Gained: an at-cap row sorts as 0 levels (below every leveling row), as its empty cell does today.

**Overlay, done card** (`OverlayWindow.DrawDone`; one new dim line, the existing `Line(…, Dim, 11)`):
- Below the cap, not sized: header right `≈ +1.37 levels · 22 min`; the second line becomes `≈2.9 levels/h with
  the completion XP, estimated until your next ding`.
- The ding to the cap: header right `+0.62 levels +30% bar · 31 min`; the rate row `7.5 levels/h to the ding, in 5
  active min`; then dim `+30% of 50's bar after it, kept for 51 unless this trio reincarnates`.
- At the cap: header and T5-eq rows as today; under them dim `+19% of 50's bar, kept for 51 unless this trio
  reincarnates` (`≈ +19%` when the reward isn't sized). The done card never says "lost": the reincarnation comes
  after it. Compact overlay: header only, as today, so the bar shows only in the header of a dinging visit.

**Home → Farming at 50** (`farmingHero`'s chips, the existing `.chip num`): a last chip `+71% of 50's bar`
(`≈ +71%…` when estimated), hover "Kept for 51 when the cap rises, unless this trio reincarnates first." Shown only
when the session filled some bar: no "+0%" chip on a session with no crawl or no XP yet.

**States.** Nothing yet: no at-cap visit, nothing new shows. Too little: no kill XP known, "+?" as above. Waiting:
the one re-read after the update shows History as any re-read does (rows fill as it goes). Wrong: a reincarnation
the log never saw, or a visit with no /who, keeps its bar (the spec's edge case), so "lost" appears only when certain
(rule 3). Narrow and 150%: Gained's widest cell is `0.62 +30% bar`, nowrap like the other cells; the table already
scrolls sideways. As each player: the regular at 50 sees each farm's bar and the session's; a trio about to
reincarnate reads "unless this trio reincarnates" before, and "lost" after, never "banked"; new to the app with no
ding seen still gets the bar (it needs only the kills); not sharing / few sharers: nothing shared changes.

## The rule (from [reward-xp-findings.md](reward-xp-findings.md), 191 crawls)
Completion XP = 0.20 × Σ (each kill's % × its level's bar), in raw XP, at every difficulty and rank. Shown as % of
the bar it lands in, spilling across a ding by the table. Bars are relative: bar(L) = bar(L-1) × growth(L), growth
from the findings' fitted table (2 to 49). Typical miss 3.7%, 9 in 10 within 12.5%; below level 10 up to a quarter.

## Edge cases
- **Too little:** a crawl with 0 kill XP (all kills unsized) has no estimate, and reads as today until the ding.
- **Nothing yet / start of log:** the level's start unknown (log turned on mid-level, a swap): the estimate still
  stands (it needs only the crawl's kills); only a spill across a ding needs where the bar stood.
- **The log disagrees with the estimate:** no ding within 1.5 s of the reward line means it didn't ding: the
  estimate is held below the bar's remainder. A ding that came means it did: the part to the ding is measured.
- **Two rewards in one level** (today an even split, "~"): the ding splits the remainder by their estimates.
- **A level the table lacks:** 1, 50 and Kunark's 51 to 55. 50's growth is measured the same way from the 49→50
  dings before this ships (findings' `rx.mjs` already reads them); a level with none uses 1.10, rx.mjs's own stand-in.
- **The rules change:** 30/35/40/45 are about twice their neighbours; Kunark's hell levels are unknown till played.
  The table is data in one file, so a refit changes no stored fact.
- **Play the log never saw / unclear loadout:** a reincarnation the log has no line for, or a visit with no /who,
  keeps its bar (the user: unclear keeps it). The Plan is never read for this.
- **A death in the crawl** loses XP the estimate doesn't see; the ding's measured value replaces it, as today.
- **Old versions in the field / re-sends:** what's shared stays the measured reward (`Share`, 0 while sizing): the
  estimate is worked out at view time and never sent, so no history is re-sent.
- **Starting and stopping:** the one re-read after the update (RereadGuardTests: version and hash in one commit,
  `reread: true`). The fixture holds no cap lines: add a few scrubbed ones (50, a hand-in, a reward) to what's hashed.

## Not doing
- Carrying the banked bar into level 50's position when Kunark opens (kunark-cap's work). This shows it.
- Changing the community numbers or what's shared: they keep the measured reward.
- A bar table from the game: none exists in its files; the user chose the fitted one as the working table.

## Questions
- **Architect (Mode: decide):** (1) store each visit's kill % by level (a new fact, so the re-read) and estimate in
  `VisitStats.From`, against storing the estimate on `VisitReward`; this spec assumes the first. (2) Do levels/h and
  the pace verdicts take the "≈" estimate, or only measured rewards as today? Recommended: take it (it's 4% off;
  "+R?" left a just-finished crawl 20% slow). (3) Where the "lost" flag lives: `VisitStats` from `CapBank.Lost`.
- **Designer:** answered in "What the player sees" (Gained holds the bar, beside the levels on a dinging visit).
  It assumes the architect's (2) is "take it": if levels/h keeps measured rewards only, Lv/h drops its "≈" and the
  rest stands.

## Decisions
The architect's, 11-25. Where one differs from a line above, this one holds.

- **What's stored: facts the log gives, and nothing that comes from the table** (rule 1). The table will be refit
  (50, Kunark's 51 to 55), and a number worked out with it and then stored would need a re-read each time.
  - `Visit`: the kills' percent by the level each XP line was read at (kills only, the cap's level too), and when
    the ding to that day's cap was read inside the visit. `KillPercent` and `CapPercent` stay as they are; a test
    holds that the levels below the cap add up to `KillPercent`.
  - `VisitReward`: the level its line was read at, where the bar stood then (null when not known), and a copy of
    the visit's percent by level at that line. A kill paired in the reward's own second is in the copy; a
    straggler after it isn't. `Share` stays the measured percent, the sum of what dings sized.
  - No table and no column: `visits.json` holds the whole visit. A row from before the re-read has none of these,
    so it has no estimate and reads as today.
- **The estimate is worked out when shown, by one function over plain values** (the copy by level, the landing
  level, the bar's position, the measured parts), which `VisitStats.From` and `SessionStats.From` both call. It
  never writes to `Share`. Plain values so the community job can call the same one later (debt.md).
  `Visit.RewardPercent` and `LevelsGained` stay measured: sharing and `rx.mjs` (through the Cli's crawl table)
  read them, so a refit never feeds on its own estimates.
- **Two rewards in one level keep today's even split in `Share`, flagged `Estimated`; the visit shows each one's
  own estimate, "≈" for good.** This replaces the edge case "the ding splits the remainder by their estimates": a
  split by estimates stores and shares a number that depends on the table, the re-read guard's hash would move at
  every refit, and it gains under 1% of a crawl's levels. It needs a test: qa wrote none for this line.
- **A reward read at the cap of its day is closed at once:** `Sizing` false, `Share` 0, never in
  `OpenLevelRewards` or `AwaitingReward`. Today each one waits for a ding that can't come, the state keeps every
  at-cap visit, and the ding to 51 on 12-08 would close them all at once as a split of whatever that bar had
  left. A reward that dings the cap
  keeps the measured part to the ding and closes there. The part in the cap's bar is always view-time.
- **`Estimated` and `Unknown` on a stored reward keep their meaning** (older apps and the job read them).
  `VisitStats.RewardEstimated` is worked out: true when what's shown holds an estimate no ding will replace.
- **Re-read: `EngineState.CurrentVersion` 21, `reread: true`, `job: false`.** The version and `RereadGuardTests`'
  hash move in one commit with the fixture's cap lines. The fight meter's version stays. A checkpoint from 20 is
  dropped by the raise, so no old open reward is carried over.
- **What's sent: nothing new, and three kinds of unit change once.** No new field, `ShareBuilder.Schema` and
  `site/privacy.html` as they are. The re-read corrects facts already shared, so these re-send: every finished
  crawl at the cap (its reward row goes from sizing to closed), a visit whose hand-in at the cap was a reward row
  (the row goes), and a crawl whose reward dinged the cap. This replaces "no history is re-sent" above. The
  server's daily limit spreads it over days, as it did for versions 13 and 14. The job sums `share` and ignores
  the flags, so its numbers move only where a hand-in at the cap had counted as levels.
- **Levels an hour take the estimate** (question 2: yes), in History, the overlay, Ask's rows, relevel totals and
  the session. A rate that reads a fifth low until the next ding and then jumps is the larger error (typical miss
  3.7% of the reward, under 1% of the crawl's levels), and rule 10 wants a number that holds once the visit is
  over. The pace and XP-per-kill verdicts read kills only and don't move; a verdict that reads a crawl's levels an
  hour takes the estimate with it, so a crawl just finished stops reading a fifth slow against its own history.
  Zero kill XP known: no estimate.
- **Lv/h to the ding divides by one new `ActiveTime` function** (minutes up to an instant, the same idle rule and
  pauses), with a test that at the visit's end it equals `ActiveTime.Minutes` (rules 8 and 9). `VisitStats`
  carries those minutes beside the rate. The sample is the kills up to the ding: under `Rates.MinKills` there is
  no rate, since "finished" vouches for a whole crawl and not for the part before a ding (rule 2).
- **"Lost" is never stored** (question 3): it is hindsight, and it changes when a later reincarnation is read or
  an expansion's day moves. `CapBank` gives when the bar was lost (`Lost` is "that isn't null"), from the visit,
  the roster's `Seen` times and `Expansions`: the visit's trio named by a /who inside it (`TrioConfirmed`; a
  slot's memory isn't enough), all three classes reincarnating together after it, and no expansion starting in
  between. It reuses how `Relevels.Of` groups a trio's reincarnation; no second rule. It is attached where
  History's rows are built, beside `Verdicts.Apply` (`VisitStats.From` has no roster), and the day goes to the
  page as a time, drawn through `dt`.
- **The engine names the row's state, the page maps it to words** (rule 4): one field on `VisitStats` with the
  design table's seven states, chosen in one function with a test per state. History, the overlay's done card and
  Home's chip read it, so they can't word one crawl two ways (debt.md's "+0.90 levels" beside "0.90 +R?"). The
  cap and the next level come from `CapOn` (rule 13).
- **Level 50's entry is a same-mob measure, not a fit, and `XpBars` says so beside the number** (rule 2). A fit
  needs a reward sized inside 50's bar, which no log has before a ding to 51. The two methods agree except at
  30/35/40/45, so if 50 is one of those the spill reads about twice too big, "≈" either way. It is view-time: a
  refit after 12-08 changes one file and needs no re-read. No test pins 50.
- **Taking it back:** a release that stops showing the estimate. The stored extras are ignored by any reader, and
  the corrected units are right either way. Nothing here is the user's to decide.

**The build, in three parts, a fresh engineer each** (one would pass 200k; each part ends green on its own tests):
1. **Facts.** `Records.cs`, `Tracker.cs` (`EmitKill`, `FlushPending`, `OnReward`, `OnLevel`), version 21, the
   fixture and `RereadGuardTests`. Tests on the visit's stored facts, with the two-rewards one.
2. **Numbers.** `XpBars` (the table, then 50 measured), the estimate function, `VisitStats.From`,
   `SessionStats.From`, `ActiveTime`, `CapBank`, the state field, the page data and `PageDataTests`. All of
   `AtCapLevelsTests` green.
3. **Drawn.** `crawls.js`, `OverlayWindow.DrawDone`, Home's chip, the screenshots, the release note, and debt.md's
   three paid lines removed (the hand-in at the cap, the overlay's wording, Lv/h past the ding).

## Where
- `src/EqlPathfinder.Engine/Tracking/XpBars.cs` (new): the growth table, linked to the findings.
- `Tracking/Tracker.cs`: `FlushPending` (a hand-in at the cap goes to `CapPercent`), `OnKill`/`EmitKill` (% by
  level), `OnLevel` (split by estimates; a spill at the cap stops sizing). `Tracking/Records.cs`: `Visit`, `VisitReward`.
- `Tracking/VisitStats.cs`: `From` (the estimate, `CapBar`, Lv/h to the ding). `Tracking/CapBank.cs`: `Lost`.
- `src/EqlPathfinder.App/web/js/crawls.js` (Gained, Lv/h), `OverlayWindow.xaml.cs` (the last-visit line).

## Reviews
- architect: one must fix (a 49→50 visit lost its levels and 'to ding' once its trio reincarnated): fixed, a dinging visit keeps 'ding' and only its bar reads lost or carried (CapRose), with two tests; two should fixes (the done card's repeated rate, a cap-dinging reward with the level's start unknown) fixed with a test. Fix read by the lead, no second review.
- designer: one must fix (the dinging done card's rate had no 'to the ding'): fixed, drawn whenever the visit dings; should fixes fixed: ≈ on the rate row's own number, the bar line under its verdict, the header keeps 'done' (DoneZone), the spec's ticks name the right shots, the release note's bump. Overlay re-shot.

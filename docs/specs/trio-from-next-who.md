# A relevel starts where it started, even when /who comes later

**Why:** After a reincarnation (report #49, 0.17.0-beta.1) History -> Every relevel shows "HIE, BER, PAL, ROG · 15->48" under
"Reincarnated High Elf, PAL, ROG, BER to 1": levels 1-14, their time and "1.6 h ahead" are missing, Plan -> Leveling starts at 15.
The same cause says "Loadout not known" on the meter after a class change with no /who, and splits one relevel in two rows.
**Players:** everyone who relevels; worst for those who type /who late.

## Cause
The reincarnation lines name the trio; ~3 s later the class change marks the slot `classes` and visits open as `unmet`
(Tracker.cs:255). `unmet` never takes the next /who (Journeys.cs:285, TrioInference.cs:135), so TrioRelevels skips them.

## Fix (view time, nothing stored)
`PlayFacts.From(..., forPages: true)` (TrackerService.Facts()) passes the loadout rows to `TrioInference.Attribute`, which fills an `unmet`
visit: (1) with the next /who's trio when the levels run on (no gap, over every visit, open-world ones too) in the same slot and no other-slot row or classes-changed row
lies between; else (2) with the trio of a burst of exactly three classes the roster saw reincarnate (taken from the roster, not a carried
trio), when the loadout row at the burst is this visit's slot. The swap check starts at the chain's first unmet visit (the game writes a
same-slot swap row before the next login, between the reincarnation and the first visit). Never across a swap.

## 1. Does anything sent read these answers? Yes, so it is kept as it was (user, 12-02)
Sharing reads `PlayFacts.From` without `forPages` (`TrackerService.SentFacts()`, journeys built from it): trios, sources and relevels sent are
exactly as before; nothing under Engine/Sharing changed. Pinned by `WhatIsSentIsExactlyAsBefore` (unit ids and hashes).
**Temporary difference:** a relevel shown as 1→48 here is still shared as 15→48, and crawls before the /who still go as source "none",
until the one-trio-timeline row (docs/debt.md).

## Done when
- [x] History -> Every relevel starts at 1 (`HistoryEveryRelevelStartsAtOne`); Home's verdict (`HomesVerdictRunsFromTheFirstLevel`); Plan -> Leveling (`PlanLevelingStartsAtOne`).
- [x] Meter: known between a full-three reincarnation and the first /who; not known after a swap (`TheMeterKnows...`, `TheMeterStaysNotKnownAfterASwapUntilAWho`).
- [x] After swap, play, /who: one relevel from the swap on (`ASwapAndThenAWhoNamesOneRelevelFromTheSwapOn`).
- [x] Never across a swap or a second classes change, nor over a level gap (three tests); a same-slot swap row before the first visit does not block it.
- [x] Kunark's first night (`KunarksFirstNightKeepsEachStretchItsOwn`): the stretch before the last swap stays not known; the stretches on the /who's loadout, even at 50, take its trio.
- [x] What is sent is unchanged.

## Meter
Fights are stored with their trio label (FightStore.cs:105, untouched): fights fought before the /who keep the stored label (none), so they
do not count toward "the usual". Relabelling stored fights goes to the one-trio-timeline row.

## Not doing
Exact-text trio names in the meter, a ding that skips a level read as a swap, the one-timeline rebuild, any wording.
After a reincarnation, a class change in the same slot before the first /who writes no stint (OnClassesChanged returns early once the slot is `classes`, Tracker.cs:880), so pages and the meter show the reincarnated trio until the next /who. Fixing it changes how the tracker records class changes: its own queue row.

## Where
`Analysis/TrioInference.cs` (`FillUnmet`), `Analysis/PlayFacts.cs` (`forPages`, `Timeline`), `Live/TrackerService.Queries.cs` (`Facts`, `SentFacts`).

## Reviews
- architect: 12-02, no must fix; pin run against main passes unchanged; should fixes done: a TrackerService test that SharePayload uses SentFacts (`SharePayloadSendsTheReportShapeAsItWas`), gap 0 over all visits (`AnOpenWorldVisitWithAGapBetweenStopsTheFillBack`, `AGapInTheLevelsStopsTheFillBack`); a class edit before the first /who after a reincarnation goes to its own queue row (user, 12-02).

# The overlay's crawl card reads like today's app

**Why:** the first four picks of [overlay-ux-pass.md](overlay-ux-pass.md) (the user took every one, 11-30), built:
the design, the words and the mock-ups are there. The done card (5) is branch overlay-done-card, the level row's words
and the standing line (6) are overlay-relevel-line, both after 1.0.
**Players:** everyone leveling with the overlay on; Compact users.

## Done when
- [x] D0-D2 crawl: Levels/h alone, with one why line only when off its tick (`BelowTheCapEveryRowSetHasLevelsAndTheCapsHasNone`, `TheWhyLineSpeaksOnlyWhenLevelsHIsOffItsTick`) - seen in `rows-d0.png`, `leveling-slow.png`
- [x] No verdict word in any header; each row says its own - seen in `leveling-slow.png`, `early.png`, `not-known.png`
- [x] Compact's level row carries "+20% XP to level", none at +0% (`TheLevelRowCarriesThePenaltyInCompactOnly`) - seen in `rows-d4-compact.png`
- [x] Short words ("19% slower", "12% faster") on both yardsticks, the foot naming it once in visits (`LevelsHIsJudgedAgainstItsOwnTickWithShortWordsOffRoutes`, `OnRoutesLevelsHUsesTheSameShortWordsOutsideTheBand`, `TheFootNamesTheYardstickOnceInVisits`) - seen in `rows-d4-route-shared.png`
- [x] Also found: NEXT says `Levels/h` (`NextFollowsTheRouteOrNamesItsUnitAndPenalty`); Detailed's tick line is gone for the foot, which says "visits" as Home does

## Edge cases
- No usual / warming up: the word on the row, no foot, no why line.
- Loadout not known: dashed bar, "type /who" stays in the foot note, not the header.
- Farming at the cap, raids, a try: rows and header as before, except the header never carries a verdict word.
- D3/D4 and grouped crawls keep their rows (Levels/h, T5-eq/h, Kills/min).

## Not doing
- The done card and the level row's other words (see Why). The level row says "next 7 min" (Q3's words); its other words stay "≈3.7 h to 50", for overlay-relevel-line.

## Reviews
- architect: no must fix; should fix: dead Kill speed / XP-per-kill code removed, the why line in the invariant culture, one D3/D4 foot naming each basis; two older items logged in debt.md. All done in 650fcf09.
- designer: must fix: the completion note hid the yardstick foot on most D0 cards, now the foot always shows and the note joins it only when Levels/h is red; should fix: D3/D4 foot names both bases, "runs" to "visits" in the no-usual line, slow demo XP normal. Done in 650fcf09, re-rendered in 89fb29af; the lead read the foot fix (its string parsing logged in debt.md).

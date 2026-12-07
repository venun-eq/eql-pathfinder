# Home and History show only what you played

**Why:** On the demo log (the user's, names replaced, kept on this PC), Home says "Parked relevel PAL/RNG/MNK Ogre
24/50" and "Up next: Finish PAL/RNG/MNK Ogre" for a trio the player never reincarnated into, and History heads the
real PAL/ROG/BER relevel "1→5" while the player is at 24. After: a parked relevel is one the log saw (a reincarnation,
or a trio a /who named), and the relevel on now owns every crawl since its reincarnation, so its header says 1→24.
**Players:** the regular and the old player new to the app; worst for anyone who dies or camps early in a relevel
before typing /who.

## Picture
```text
Before (demo log, 12-01)                         After
Home  ON PAL/ROG/BER High Elf 24/50              ON PAL/ROG/BER High Elf 24/50
      Parked relevel PAL/RNG/MNK Ogre 24/50      (no parked relevel)
History  PAL/ROG/BER High Elf  1→5               PAL/ROG/BER High Elf  1→24
         PAL/RNG/MNK* Ogre     5→15  3 crawls    (its crawls are PAL/ROG/BER's)
```

## Reproduced (qa, 12-01)
- **N3, reproduced.** One reincarnation in the log on 12-01 (02:45:31: High Elf, Paladin, Rogue, Berserker). The
  crawls of 14:24 (1→5) to 15:01 (12→15) and a West Commonlands stop at 14:41 are stored with no trio: the first /who is
  the 15:24 crawl's (PAL/ROG/BER High Elf). History shows 14:24 as PAL/ROG/BER and the next four as PAL/RNG/MNK Ogre.
- **Cause (qa, 12-01): the spell check overturns the fill-back.** `Journeys.Attribute` fills all four back from the 15:24
  /who (the levels chain 1→15 unbroken). Then `TrioInference.Attribute` checks each against its casts: the 14:34 crawl
  cast Strike ×3 and Bramblecoat ×2, which PAL/ROG/BER explains under 85%, so it picks the trio that fits best, preferring
  a loadout some /who once showed: PAL/RNG/MNK, with the race that /who gave (Ogre, `RaceShown`, since only PAL is shared).
  The swap then carries forward (`replacement`) to 14:41, 14:46 and 15:01. The 14:31 death is not the cause.
  Those four become a journey keyed to the same 02:45 reincarnation (PAL's latest); `Relevels.Of` pairs the event with
  one journey and the other falls through as unpaired, so `HomeState.Of` parks it.
- **History's "1→5",** a consequence of the same split: the real journey's first crawl ends at 5.
- **Stored or not: not.** The visits table holds the trio as null; the wrong trio is filled when journeys are built.
  The fix is a view-time change, so the tier stays **standard**, with no re-read.
- **N2 (best at D0 0.2 h · 0 T5-eq), reproduced, same family.** The 11-24 19:09 Plane of Fear crawl (49→50, no /who,
  only wizard spells) gets a "partial" spell guess: BRD/WIZ/ENC Half Dark Elf, an old loadout picked because it shares
  ENC with the next /who. `Journeys.Build` makes it a finished relevel of 0.17 h, which every pace then calls best.
- **Not yet checked:** the "open world" stop between two instances, N13 (the meter's Kedge Keep D0
  stint):** not yet checked. **history-kept's loss: reproduced 12-01 on its own branch (docs/specs/history-kept.md there). This fix re-reads nothing, so it didn't set it off.**

## Done when
- [x] Crawls with no trio after a reincarnation, until the next /who or swap, belong to that reincarnation's trio and
  race, whatever spells they cast - `CrawlsBeforeTheFirstWhoBelongToTheReincarnatedTrio`
- [x] No parked relevel without a reincarnation or a /who naming its trio - `AParkedRelevelIsOneTheLogSaw`
- [x] A trio guessed from spells that name only some of its classes starts no relevel of its own; the crawl stays
  in History without one - `ALoadoutGuessedFromSpellsMakesNoRelevel`
- [x] The relevel on now holds every crawl since its reincarnation, 1 to the level now - `TheRelevelOnNowRunsFromItsFirstLevel`

## Edge cases
- **Play the log never saw:** a trio a /who names with no reincarnation in the log still parks (a veteran's old relevel).
- **A second copy / loadout swap:** a real swap (the loadout files) to another slot still ends the trio; a death or
  a re-entry into the same zone is not a swap.
- **Same name, different thing:** two reincarnations within 300 s (a burst) keep one relevel each, as today.
- **A real swap with no /who:** spells that fit no trio of the reincarnation, on a visit that doesn't carry on its levels,
  still swap (the 10-05 cases in `TrioInferenceTests` stay green).
- **Nothing yet:** a reincarnation with no crawl after it stays an unplayed relevel, as today (`HomeStateTests`).

## Not doing
- Storing a trio on old visits: the fill stays at view time, so nothing is re-read.

## Where
- `src/EqlPathfinder.Engine/Analysis/TrioInference.cs` (`Attribute`: a fill-back the reincarnation agrees with stands),
  `src/EqlPathfinder.Engine/Analysis/Journeys.cs` (`Attribute`, `Build`),
  `src/EqlPathfinder.Engine/Analysis/Relevels.cs` (`Of`: unpaired journeys), `Analysis/HomeState.cs` (`Of`: Parked)

## Reviews
- **architect:** (12-01) sound. No must fix. The tests fail without each part (the reincarnation block, the partial filter, the clicky list); the build commit changed the tests only in whitespace. A dropped "partial" crawl leaves its relevel's hours (not Done or 50, which come from the ding), as any crawl past the last /who does today: debt row, as is the shimmer line for clickies. Should fix: `ALoadoutGuessedFromSpellsMakesNoRelevel` also asserts PAL/WIZ/BER is Done at 50.
- **lead:** (12-01) the should fix is in (the test asserts PAL/WIZ/BER Done at 50; passes). The user: keep the clicky list for now is the recommendation given; the shimmer line is a debt row.

# Ask reads the levels past 50

**Why:** From 12-08 the cap is 55, and Ask still stops at 50. "Best mote farm at level 55" answers nothing even with
farming at 55 in the log, and says "at 50". At 51 to 54 the farm answer is empty and says "50", Every place labels those levels
"51–49", and at 50 the farm lists the old cap's farms instead of the leveling around 50. The players who share help with none of
it: the community file keeps levels 1 to 49, and the job files their farming at 55 as farming at 50. After: Ask answers
at every level up to the cap, with the labels it uses today ("at 55", "counts levels 51–53"), from your logs and theirs.
**Players:** everyone past 50 from 12-08. Worst for the first players at 55, who find the farm answer empty.

## Done when
- [x] Best farm at 55 ranks the crawls played at 55, and none of the old cap's at 50 - `BestFarmAt55RanksTheCrawlsPlayedAt55` (band "50" today)
- [x] The farm at 51 to 54 reads the levels around it, labelled as below 50 - `AFarmAt52ReadsTheLevelsAroundIt` ("50", no rows today)
- [x] From 12-08 the farm at 50 reads the leveling around 50, not the old cap's farms - `AFarmAt50AfterKunarkReadsLevelingAround50NotTheOldCapsFarms`
- [x] Before 12-08 the farm at 50 is the cap's band, as today - `BeforeKunarkTheFarmAt50StillReadsTheCapsBand` (passes; seen failing with `RowsAt` reading 50 as below the cap)
- [x] Every place labels 49 to 54 by the levels they draw on ("48-50", "51-53", "53-54") - `EveryPlaceLabelsLevelsPast49ByTheLevelsTheyDrawOn` ("48-49", "51-49", "53-49" today)
- [x] Ask's page writes "at 55" at the cap of 55, never "levels 55" - `AskPageTests.NoFarmingAtTheNewCapReadsAt55`
- [x] Shared leveling at 52 reaches the farm at 52 with its players, and the file still passes every installed app's check (schema 1 or 2, 49 a place) - `SharedLevelingAt52ReachesAsksFarmAt52AndOldAppsStillReadTheFile` (no rows today)
- [x] Shared farming at 55 is band "55" in the file, never "50" - `SharedFarmingAt55IsTheBand55NotTheBand50` (["50"] today)
- [x] The shared minutes at 52 reach the route (`CommunityView.MinutesAt`, `PlayersAt` read the joined arrays) - `SharedMinutesAt52ReachTheRoute` (null today)

## Edge cases
- **Nothing yet:** no play past 50 reads "No farming at 55" and "No farming at levels 51–53", as at 50 today.
- **Too little:** one crawl at 55 is "Too little farming at 55", with Ask.MinCrawls as below the cap.
- **The rules change:** the cap comes from `TrackerOptions.CapOn(now)`, the one seam kunark-owned will make the player's.
  So a player whose cap stays 50 after 12-08 reads band "50" at 50, and a buyer reads 49–51. Nothing here reads
  `Expansions.All[0].LevelCap` or a literal 49, 50 or 55.
- **Same name, different thing:** level 50 is the cap's band before 12-08 and a window after. Farming at 50 before
  12-08 (the visit's own `Cap` 50) stays in band "50" and is never leveling at 50; leveling at 50 after it (`Cap` 55)
  is never in band "50". Today's filter in `AskData.From` tests only the last band name (`BandNames[^1]`): it must
  hold for every cap's band once "55" is added.
- **Old versions in the field:** every installed app's `CommunityData.Parse` refuses a file with a place's arrays not
  49 long, so longer arrays would leave them with no community numbers at all until they update. Levels past 49 go in
  added fields: old apps ignore them (System.Text.Json skips unknown members) and read 1 to 49 as before. Band "55"
  is a new label that old apps never ask for (`RowsAt` reads only "50"). Band "50" keeps its meaning: without this
  branch the job would fill it with play at 55 from 12-08, and apps before kunark-cap would offer 55's farms at 50.
- **Re-sends:** nothing new is sent and nothing is re-sent: a shared kill row already carries its level.
- **Something leaving the PC:** nothing new.
- **Damage at a level past 50:** "Is my damage normal" reads the same rows, and the players' typical damage the
  window at 51 to 54 and band "55" at 55 (`BuildDamage`'s `Typical`), with players counted against the cap, not 50.

## Not doing
- The XP penalty past 50 in shared numbers (penalty-by-level-shared), the planner's ranks (planner-rank-past-cap),
  Ask's not-sharing words (ask-not-sharing-past-cap), and the cap per player (kunark-owned).
- New words or a new band wording: labels are today's extended. The levels between caps get a band of their own name ("50-54", decision 7) only
  so the file's bands stay apart; no page draws it.
- Renaming `KunarkCapTests.AskAnswersNothingAboveTheBaseCapUntilTheBandsLand`: still true (no level-50 farm at 55),
  though its name says the bands haven't landed. The engineer may rename it.

## Where
- `src/EqlPathfinder.Engine/Analysis/Ask.cs`: `AskData.BandNames`, `BandOf`, the band filter in `From`, `WindowOf`,
  `Near`; `Ask.RowsAt`, `Farms`, `FarmCrawls`, `Damage` take the cap
- `src/EqlPathfinder.Engine/Pages/AskPage.cs`: `BuildContext.Around`, `BuildFarm`, `BuildDamage`, `Places`
- `src/EqlPathfinder.Engine/Community/CommunityBuilder.cs`: `Places` (49 arrays), `Bands`' order; `CommunityData.cs`:
  `Parse`, the `CommunityView` constructor, `PlayersAt`, `PlayersNear`, `PlayersFor(b, level)`, `Without`
- `src/EqlPathfinder.App/web/js/ask.js`: `f.band === "50"` (the farm header, `askFarm`, the counts line, damage) reads
  the answer's `at` against `levelCap`
- `docs/community-job.md`: the file's new fields. The note is `job: true`

## Open questions for the architect
1. **The file's shape past 49.** Recommended: per place, one added field holding the same arrays from level 50 to the
   highest cap less one (5 today), schema still 2; the app joins them to its 54. Or a new file beside v1.json. Either
   way no player must update first; longer arrays would make every installed app drop the file.
2. **Band names from the list of expansions** (the tens to the first cap, each cap its own, the levels between caps
   one band), so a later cap is an entry in `Expansions.All` and no edit here.
3. **Apps already out with Kunark** (0.10.4x) keep "51–49" in Every place and an empty farm at 51 to 55 until they update, and read the
   new file as they read today's. Acceptable?

## Decisions
The architect, 11-29. Given: the cap comes from `TrackerOptions.CapOn(now)`, and no installed player may have to
update before the community numbers they have keep working. **None does:** every app out today reads the new file
exactly as it reads today's. Answers past 50 are new, and those come with the update.

**The file (who else reads it)**
1. **Added fields in v1.json, schema still 2. No second file.** `places` keeps arrays of 49 for good: every installed
   `Parse` drops the whole file otherwise, and a schema above 2 does the same. A second file is a second fetch, a
   second saved copy and a second thing for the job to upload, for nothing an added field can't carry. The schema
   rises only for a file an old app must not read.
2. **The shape: a list beside `places`, named `placesPast49`,** on the file and on `solo` and `group`
   (`CommunityFile`, `CommunityTables`). Each entry is a `CommunityPlace` with the same members, its arrays starting
   at level 50. A list of its own, and not a field inside each place, because a place played only past 49 (a Kunark
   zone) would otherwise sit in `places` with 49 empty cells, a shape no released app has ever been given. `places`
   stays what today's job would write. The 49 is in the name because the old check fixes that number for ever.
3. **The next cap is longer arrays in the same field.** The job writes them as long as its highest cap less 50 (5
   today). The reader takes what is there up to its own `AskData.BarCount`, fills the rest as not played, and never
   refuses a file for the tail: missing, null or empty means nothing past 49, and an entry whose own arrays disagree
   in length is dropped alone. The 49 check on `places` stays as it is. A reader that checked for 5 would repeat
   today's trap at the next expansion.
4. **Joined once, in `CommunityView`.** The two-part shape lives in the file's records only. The view builds one
   `PlaceLevels` and one players array per place, `BarCount` long, and every reader (`Near`, `Window`, `PlayersAt`,
   `PlayersNear`, `MinutesAt`, `Without`) is bounded by the array, with no 49 of its own (rule 14). That gives the
   route's "players who share" minutes at 50 to 54 as well: it is the same answer, so it needs its own proof (report).
5. **Bands are added names. "50" keeps its meaning:** play at 50 when 50 was the cap. Old apps ask only for "50",
   so "50-54" and "55" pass them by, as bands for a place they don't list do. An app without this build that shares
   and farms at 55 takes itself out of band "50" where it never was: that hides a row at most, never shows one
   player's play alone, and ends when it updates.
6. **`job: true`, and the app and the job ship in the one release.** A new app with an old file reads nothing past
   49 ("No farming at…"). An old app with a new file reads as today. Either order is safe, as is a copy offline or
   mid-update with its saved file.

**Bands and windows**
7. **A band is one function of the level and the cap the play was under:** at or above its cap, the cap's own name
   ("50", "55"); below it, the leveling band holding the level. Leveling bands come from `Expansions.All`: the tens
   to the first cap less one, then one band from each cap to the next cap less one. So the band between is
   **"50-54", not "51-54"** ("Not doing" says 51-54: this replaces it). With 51-54, leveling at 50 under cap 55 has
   no band, and `From` keeps a filter that must know which names are caps, the very line the spec calls fragile.
   With the cap as an argument the filter goes, and "50" can hold only play at cap 50. A visit with no `Cap` takes
   the lowest listed cap that holds its level, which is today's answer for 1 to 50. `BandNames` (the file's order)
   is built from the same list. No page draws "50-54".
8. **The cap is always passed in, never looked up.** `AskData.From` and the job read each visit's own `Cap` (the
   cap it was played under). A question reads `o.CapOn(input.Now)` once in `AskPage.Build` and hands it down
   (`RowsAt`, `Farms`, `Damage`, `Near`, `WindowOf`, `PlayersFor`). `Expansions.All` is read for the band names and
   for sizing arrays only. kunark-owned then changes what `CapOn` and a visit's `Cap` return, and nothing here:
   a player kept at 50 reads band "50", and the job files a non-buyer's farming at 50 in "50" the day
   kunark-owned-community gives it each sharer's cap. Until then it reads as leveling at 50 with no levels: it
   enters no level cell (`Levels` needs 0.05 of a level) and only the band nobody draws.
9. **A window's label and its numbers come from one span:** from the level less `WindowLevels` to the asker's cap
   less one. `Window`, `WindowOf` and `PlayersNear` all take it, so a player whose cap is 50 reads "48-49" at 49 and
   draws on 48 and 49 only, whatever the file holds at 50 (rule 8).

**The rest of the table**
10. **Stored:** nothing. Bands and windows are worked out from visits when shown, so no re-read (`reread: false`).
11. **Sent:** nothing new, and nothing re-sent: a kill row already carries its level, and no unit's hash moves. The
    file publishes levels 50 to 54 and band "55" under the same `Rules` as every other cell, so the first players at
    55 are shown only once two of them stand behind a number. `site/privacy.html` needs no change.
12. **The server, how updates arrive:** untouched. **Limits and cost:** at most five more cells an array a place.
13. **Taking it back:** the job stops writing `placesPast49` and the new bands, and every app reads "nothing yet"
    past 49. Once released the names stay: a field or band may be dropped, never given another meaning.

**Apps already out with Kunark (0.10.4x), question 3:** acceptable. Until they update they show "51–49" and an empty
farm past 50, as they would without this branch, and they are spared its worse case: from 12-08 today's job files
farming at 55 under "50" and offers it to them at 50.

## Reviews
- architect: two must fix. (1) `PlaceLevels.Window` and `CommunityView.PlayersNear` with no cap now stop at `CapHolding(level) - 1`, where main read to the array's end: after 12-08 `Window(50)` reads only level 49 and `Window(49)` loses 50, so the route (`RouteModel.Blend`), RunPace, NextRanking and Ask's stretches lose the cells at 49 and 50 (no cell at all with play only at 50-51); with no cap, read to the array's end, with a route test at 50 after Kunark. (2) `OldAppsStillReadIt` loops over an empty `places` (play at 52 or 55 only), and skips `solo`/`group`: give `FileOf` a level below 50 in the same place and check all three lists. Should fix: the damage note's `bandText(m.band)` at the cap writes "levels 55"; `BuildPoolSummary` counts `file.Places` only, so a place played only past 49 isn't counted. efed5c3's test change is decision 7, not a bent test; `SharedMinutesAt52ReachTheRoute` fails on main and without the join.
  All four fixed by a fresh engineer, each with a test seen failing first (970375b, bf5435a, e8b15e3, 84fa343, 52c1ffe); the lead read the Window/PlayersNear fix: with no cap it reads to the array's end as main did, a passed cap still stops at cap-1. The route now reads the shared numbers at 50, so the debt line "The community file has no XP at 50" was removed.
- designer: not needed, the spec has no "What the player sees": Ask's existing labels and wording reach past 50 ("at 55", "51-53"), no new words, layout or setting; AskPageTests pin the wording.

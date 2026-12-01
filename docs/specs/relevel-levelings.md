# One engine answer for a relevel: its levelings, its members, its loadouts' pace

**Why:** [character-relevels-design](character-relevels-design.md) branch 2. Rule 30 gives a kill's XP to the lowest member
or members, so a reincarnation's four members level in stretches (the race alone, then each class swapped in). Today a
journey is one loadout's crawls and says nothing of who leveled, each member's level, or its earlier lives. And
`Stretches` merges a reincarnation played on two loadouts into one kill pace (try-and-pace-gaps' second half). Pages
(branches 3, 4) draw what this answers; nothing on screen changes here.

## Done when
- [x] A journey's `Levelings` follow rule 30: who earned (`Members`), who was capped help (`On`), who waited (`Waits`, with the level) - `TheRotationsLevelingsFollowRule30`
- [x] Two members at the same lowest level level together as one leveling - `TwoMembersAtTheSameLevelLevelTogether`
- [x] A relevel played all four together is one leveling, no ons, no waits - `AnOrdinaryRelevelIsOneLeveling`
- [x] A leveling's hours, levels, from/to and crawls add up to its journey's - `LevelingsAddUpToTheirJourney`
- [x] `Journey.Lives`: the burst's four members, each with its level now, its hours and its levelings - `EachMemberHasItsLevelAndHours`
- [x] A member's earlier lives (an earlier reincarnation of the same race or class) are listed, newest first - `AMembersEarlierLivesAreListed`
- [x] A stop never joins crawls of two loadouts, so each loadout keeps its own stop pace - `AStopNeverJoinsTwoLoadouts`
- [x] A stretch played on several loadouts lists each loadout's kill pace and levels/h (`Stretch.Loadouts`), and no longer blends them into one old/new/per-level figure - `AStretchKeepsEachLoadoutsPace`
- [x] Ordinary players' journeys, shared relevels and stretches are unchanged - `JourneyGuardTests` and `StretchTests` stay green

## Edge cases (the ones that have bitten)
- **Member level unknown:** never guessed. A member with no seen reincarnation near the burst isn't one of its four; a loadout member that isn't is capped help (`On`), as `PlayedOnACapLoadout` already assumes.
- **Race unknown on a visit:** its levelings list the classes only; the race isn't asked.
- **Crawl with no shown level:** it continues the leveling before it.
- **A class capped before the burst's end:** counted `On`, not a wait.
- **Open-world hunts:** join the leveling whose crawls they sit in (by time), so hours add up.
- **Two below-cap members from different reincarnations in one loadout:** the accepted limit of 11-29: the later burst's journey takes them; the other counts as `On`.
- **Past-cap play (Kunark day one):** `PastCap`'s `Leveling` is unchanged except `On` empty; it stays out of a done relevel's hours (Build already stops at the member's cap). Branch 3 folds `Journeys.PastCap`'s levelings into the members' current lives before any page draws a level: `MemberLife.Level` stops at 50 while the member is at 53 after Kunark day one.
- **Catch-up within a crawl:** a member who is caught up earns the whole crawl where it happens (a crawl 1→12 credits SHD at 10 with all of it). Segments are crawls, so this is their grain, not a bug.
- **Play with nobody left to level:** earners carry on only from the same journey (`Who.At`). No test: `Build` ends a journey at the cap, so the engine can't reach this through visits today; the guard is protection.
- **Sharing:** `SharedRelevel` is not touched (STOP rule: if it must change, this branch becomes risky). `Levelings` and `Lives` are engine-only (`JsonIgnore`) until branch 3 chooses what pages get.

## Where
`Analysis/Leveling.cs` (`On`, `Waits`, `Wait`), `Analysis/Journeys.cs` (`Levelings`, `Lives`, `MemberLife`, built in `Build`), `Analysis/PaceNumbers.cs` (`Stretches`, `LoadoutPace`). Tests: `RelevelLevelingsTests.cs`.

## Reviews
- architect: (11-30, two passes) first pass asked for the catch-up rule, carry-on only within one journey, the PastCap line and Earlier from a snapshot; 21164892 has all four. Catch-up and three-lives tests fail without their fix. `PlayWithNobodyLeftToLevelDoesNotBorrowAnotherLoadoutsEarners` passes on the old line too (as does a capped crawl at 50 after run 4): Build ends a journey at the cap, so the guarded path isn't reached today; the guard stays as defence, its test proves nothing yet. No must fix.

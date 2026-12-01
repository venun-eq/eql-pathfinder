# Community numbers read each sharer's cap

**Specified 11-30** (qa: spec and failing tests; from the draft of kunark-owned-audit, 11-29). Risky: Community/,
`job: true`. Fifth of [kunark-owned](kunark-owned.md).

**Why:** From 12-08 the community job reads every shared unit at 50 as below the cap (`CommunityBuilder.CapOn` reads
the date alone). A non-buyer's farming at 50 then leaves the "50" farm rows and counts as leveling toward 55 with
0 XP a kill, and their reincarnation at 50 reads as a run stopped short of 55. Players see the community numbers at 50
stay true after 12-08: farming at 50 by those who stay at 50 is still in the farm rows, and the leveling rows at 50
hold only those who can level.

**Players:** everyone who reads community numbers at 50 (Ask, the route's "players who share"); worst in the first
weeks, when few have passed 50.

## Proposal
- **Nothing new is sent.** A kill row already carries its level and XP % (`SharePayload.KillRow`), and the unit its
  day. The job already groups units by sharer (`CommunityBuilder.Build`, by `Player`); it runs kunark-owned-detect's
  `OwnershipEvidence.Of` on them, then `Ownership.Of` and `ListFor` as the app does, and reads each unit's cap from that
  sharer's list by the same `Expansions.CapOn`. Older apps' units read right too, since the facts are the same.
- The PC's choice isn't sent and isn't needed: until a bar is full, a buyer's and a non-buyer's kills at 50 fill the
  same bar; from a full bar the log tells them apart.
- `CommunityBuilder.CapOn(day, level)` (in `Visit`, `Recompute`, `KnownXpKills`, `Hunt`) takes the sharer's list.
  `SharerList(crawls, stretches)` is the list for one sharer, for penalty-by-level-shared to read a reincarnation unit by.

## Done when
- [x] At 50 on 12-10, a non-buyer's crawl is in the "50" band, a buyer's, a sharer with 5 silent kills and one whose log never printed an XP line in "50-54"; an older app's open-world hunt at 50 reads the same - `AtFiftyAfterKunarksDayEachSharerIsReadAtTheirOwnCap` (fails: all four in "50-54")
- [x] XP lines at 50 on 12-12 after a silent bar on 12-10 are still play at the old cap - `AnXpLineAt50AfterASilentRunIsNoProofOfKunark` (fails: "50-54")
- [x] A silent bar on 12-10 then a ding to 51 on 12-14: the 12-10 crawl is in "50", the 12-14 ones in "50-54" - `ASharerWhoBuysKunarkLaterIsAtTheOldCapUntilTheirFirstLevelPast50` (fails: all three in "50-54")
- [x] A non-buyer's reincarnation at 50 on 12-12 is at their cap (a finished run), a buyer's is one short of 55 - `ANonBuyersReincarnationAt50OnTheTwelfthIsAtTheirCap` (fails: 55 for both; `SharerList` is a stub)
- [x] Nothing new is sent and the privacy page is unchanged - `git diff main -- src/EqlPathfinder.Engine/Sharing site/privacy.html` is empty, and `ShareTests.ThePreviewHoldsTheFactsButNoNameAndNoClockTime` still reads schema 5

## Edge cases
- **Too little:** fewer than `OwnershipEvidence.SilentRun` (10) silent kills at 50 in a row, or no unit at 50: assumed,
  Kunark from 12-08, today's reading. Nobody below 50 reads any differently.
- **Play the log never saw / XP lines off:** a sharer none of whose shared kills has an XP line (`xp` > 0 or null) says
  nothing about a full bar: assumed. The evidence reads only what the sharer's units hold.
- **A state the app never builds:** a kill row's `xp` is `null` for an XP line with no percent (it counts as a line, as
  `OwnershipFacts.From` reads `XpUnknown`) and `0` for no line. Build the evidence from those, never from derived numbers.
- **Same name, different thing:** a sharer is a PC, not a character, and units carry no name. All of a sharer's units
  are one set of facts (one answer for the PC, as kunark-owned-answer has it). Two accounts on one PC, one a buyer:
  proof wins for both, the app's own limit.
- **Order:** units by `Day`, then `Seq` (the PC's order across crawls and stretches), kills by their `t`. Per day,
  never a clock time: `Seq` and `t` only order, they don't leave the job.
- **The rules change:** 12-08 itself says nothing (`OwnershipEvidence.Of` starts silent runs the day after); a proof
  after a silent run is owned from the proof's day, not the launch (`Ownership.Of`, the user 11-30).
- **Proof:** a level past 50 in a unit (a kill row's level, `LevelEnd`, a ding row) or a Kunark zone
  (`Expansion.Zones`). An XP line at 50 is not (kunark-evidence-relevel).
- **Old versions in the field:** an older app's units read the same, since they carry the same kill rows; a unit with
  no level in its kill rows gives no evidence. An older app still sends open-world kills at 50: they read at the
  sharer's cap like the rest. An older job reads as today until the NAS has the new build (`job: true`).
- **Re-sends and limits:** the job sends nothing. The app's own share filters open-world kills at the cap by
  `o.CapOn` (`SharePayload.cs:151`), so when a PC's answer changes, those units' hashes move and they're re-sent once;
  the daily limit counts them. No change to the share for that.
- **Something leaving the PC:** nothing new; the community file holds the same cells, re-filed.
- **Determinism:** a day that doesn't parse reads as today (`DateTime.Today`) in `CapOn`; the tests use fixed days and
  a fixed `now`.

## Decisions
- **Nothing new is sent** (the user, 11-30). The job infers each sharer's cap from the facts it already receives, via
  `OwnershipEvidence.Of` and `Expansions.CapOn`. No "bought Kunark" field; `SharePayload` and `site/privacy.html` stay
  as they are.

- **One formula, new facts only** (rule 8). The job's only new code puts a sharer's units into `OwnershipFacts`
  (built straight as `OwnershipDay`s: `OwnershipFacts.From` takes clock times, which units don't have). From there it's
  the app's own calls: `OwnershipEvidence.Of(facts, All[i], All[i-1].LevelCap)` for each expansion past the first, then
  `Ownership.ListFor(All, Ownership.Of(All, evidence, choice: null))`. The job has no choice to read, so proof, then hint,
  then assumed. A kill has an XP line when its `xp` is null or above 0, as `OwnershipFacts.From`'s `HasXp` reads it. A
  row the job can't read counts as a line, so it ends a silent run and leans to assumed.
- **SharerList's shape (qa's question 1):** `SharerList(crawls, stretches)` stays a pure function of one sharer's units,
  returning the list (rule 15). `Build` calls it once per sharer, before `Visit` and `Hunt`, and passes the list in.
  `CapOn(list, day, level)` takes it, and so do `Visit`, `Recompute`, `KnownXpKills` and `Hunt`. Their current public
  overloads keep reading `Expansions.All`, because the CLI, `tools/analysis/sharers.cs` and the tests call them.
  penalty-by-level-shared adds reincarnation units to `Build` and reads each one's day with
  `Expansions.CapOn(SharerList(...), day, 50)`. A reincarnation unit carries no level, so it adds nothing to the evidence
  and `SharerList` needs no third argument.
- **A sharer is the server's `player` key, pooled (qa's question 2).** Units carry no character, so a sharer's facts are
  one set: their silent runs and "XP lines seen" count across everything that key sent. The app judges each character
  apart (`PathfinderStore.KillEvidence`), then takes one answer for the PC. Pooling differs from that in two rare
  cases. Silent kills from two characters can add up to a run, and one character's XP lines can count for another
  character whose lines are off. In both, the play really is at 50 with a full bar or no lines. A buyer on that key is
  read at 50 until their first level past 50 proves Kunark, the same limit as two accounts on one PC.
- **What proves Kunark (qa's question 3):** a unit's `TopLevel` is the highest of its kill rows' level (position 4),
  `LevelStart`, `LevelEnd` and its ding rows' level, taking only levels from 1 to 200 (`Visit`'s own bounds). Proof is
  a `TopLevel` above 50, or a crawl's or stretch's `Zone` in `Expansion.Zones` (null for Kunark today, so it starts
  working once that list is filled). An XP line at 50 is no proof. A kill row with no level is `DayKill(0, …)`: it
  neither starts nor breaks a run at 50.
- **Every unit with a day that parses is evidence,** including ones `Visit` or `Hunt` leave out (bonus XP, DDD,
  before schema 4, under 3 minutes). A bonus crawl's ding to 51 is still a ding. A unit whose day doesn't parse adds no
  evidence. It still reads as today in `CapOn`, as it does now.
- **Order:** days oldest first. Within a day, units go by `Seq` and then `Id`, and kills by `t`. With "share new play
  only", `Seq` starts again at 1 in each upload (`ShareBuilder.Build` numbers only the window), so within one day,
  units from two uploads can sit in the wrong order. That can only move where a run of 10 silent kills at 50 starts
  or ends inside that day. Accepted: no clock time is sent, and nothing new is.
- **Who else reads it:** older apps' units carry the same kill rows and read the same. An older job reads as today
  until the NAS has the new build, so the release note says `job: true`, `reread: false` (the app reads no log
  differently) and `bump: patch`. The community file's schema and cells don't change, so older apps read it as before.
- **Limits and cost:** one more pass over each sharer's kill rows, the same order as `Recompute`'s. Nothing is
  stored or sent, and no limit changes. `Num` parses a row's JSON at every call. That was already so, and it isn't
  this change's to fix.
- **Taking it back:** the job rebuilds the community file from the stored units every run, so going back to the old
  job build puts back today's reading at the next run. Nothing in it can't be undone, and nothing here is the user's
  to decide beyond the decision above.

## Not doing
- community-cap-bar (the cap's bar an hour from others): crawl kill rows at the cap are already sent and dropped in
  `Recompute`; open-world kills at the cap (`SharePayload.cs:151`) and hand-ins at the cap (`Tracker.FlushPending`)
  aren't sent. Its own row.
- Reading reincarnation units in the job: penalty-by-level-shared reads them against `SharerList`.

## Where
- `src/EqlPathfinder.Engine/Community/CommunityBuilder.cs`: `CapOn` and its callers, `Build` (the per-sharer list),
  `SharerList` (stub now)
- `src/EqlPathfinder.Engine/Tracking/OwnershipEvidence.cs` (`OwnershipDay`, `DayKill`), `Expansions.cs` (`Ownership.Of`, `ListFor`)
- `docs/community-job.md`: a line on the sharer's cap
- `tests/EqlPathfinder.Engine.Tests/CommunityBuilderTests.cs`

**Tier:** risky, est. 300k. **Holds 1.0:** yes (the user, 11-29).

## Reviews
- qa: spec and four failing CommunityBuilderTests (792e1fec), each counting the crawls and hunts it puts in.
- Decisions, by the architect: Decisions written (b0f8d6a3): facts pooled per server player key, proof is a level past 50 or a Kunark zone, nothing for the user.
- architect: no must fix; one should fix, no test reached a ding row's level: fixed by the lead, a non-buyer's ding row [120,50] keeps the cap at 50. Zone proof untestable until Kunark's zones are filled: a line in docs/debt.md. dotnet format's CS0246 warnings are not from this diff.
- designer: not needed, no new words or screens; the community numbers at 50 change only after 12-08.

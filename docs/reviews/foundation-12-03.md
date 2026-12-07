# Foundation review, 12-03

A health check of the whole app, not of one change: the user's question was whether an app written by AI in three
weeks, with every change reviewed on its own, is a sound base to keep building on. Main at `8298fe0a`.

**Method.** Tools first, read second.
1. Measured: .NET's own complexity, coupling and maintainability rules (CA1502, CA1506, CA1505, with lowered
   thresholds) and every other analyzer rule, in a copy of main. `Microsoft.CodeAnalysis.Metrics` crashes on .NET 10,
   so the analyzer rules report the same figures. Also coverlet coverage over all tests and git churn by file.
2. Read: one `architect` per hotspot area (5), pointed at the worst methods by those numbers, scoring SOLID with
   examples and skipping what debt.md and queue.md already hold. One skeptic per area then tried to refute each bug
   and fragility finding.
3. Cost: about 880k tokens (the reading and the skeptics; the measuring was nearly free).

## Verdict

The core is sound: the event engine (`Tracker`, one Apply switch, state that round-trips), the log reading path, the
domain map in model.md, 95.5% line coverage of the engine's own code, nullable clean but one spot, and an engine that
references no other project. The risk is in the joins: `TrackerService` (one class over 11 partials, about 25
hand-keyed caches), string contracts between C# and the pages that fail without a word, a stored format that is the
engine's own classes with no schema version, and the screenshot tool.

| Area | Verdict | S | O | L | I | D |
|---|---|---|---|---|---|---|
| Event engine and parser | Sound | 4 | 3 | 4 | 3 | 3 |
| Engine analysis (routes, campaign, leveling) | Usable; some rules written 4 to 7 times | 2 | 2 | 4 | 3 | 3 |
| `TrackerService` | Weak: god object, hand-keyed caches | 1 | 2 | 4 | 3 | 2 |
| App shell and the page bridge | Weak: plain-string messages, the shell can't be tested | 2 | 2 | 4 | 3 | 2 |
| Stored and sent | Reading and privacy sound; storage weak | 2 | 2 | 4 | 3 | 3 |
| Screenshot tool and CLI | `DevSnapshots` weak; the CLI is thin where it matters | 1 | 1 | 3 | 3 | 2 |

## The measurements

| Measure | Result |
|---|---|
| Tests | 2,352; one failure in the full run was the known flake under load (page-tests-pass-under-load) and passed alone |
| Coverage | engine own code 95.5% of lines; branches 81%. Least covered: `ShareClient` 15%, `UsageClient` 0%, `LogReader.FindOffset` 0%, `Planner.Advise` 0% |
| Complexity over 15 | 137 methods. Worst: Cli `Main` 163, `OverlayWindow.DrawDone` 133, `RouteShape.Shape` 95, `DevSnapshots.Run` 95, `LevelingBoard.Build` 75, `MainWindow.OnMessage` 75 |
| Coupling | `TrackerService` 296 types, `DevSnapshots` 238, `App` 178, `MainWindow` 132 |
| Churn (commits) | `DevSnapshots.cs` 212 (and the most fix commits, 23), `home.js` 127, `TrackerService.cs` 103 |
| Analyzer notes in src | 75 catch-alls (18 in `MainWindow`), 9 undisposed fields, 7 dead conditions (all harmless, checked), 2 SQL-from-string (false positives, checked) |
| Not measured | Copy-paste detection (the tool couldn't be downloaded) |

## What it became

Five rows in queue.md's Now, first by the user's word (12-03): `fail-loudly`, `cache-keys-follow-ranks`,
`share-privacy-shape`, `updater-before-store`, `store-format-safe`. The larger structural items are lines in
debt.md, paid when a feature next works in that code.

## Every finding

The reviewer's tier and budget, then the skeptic's verdict. File and line numbers are as of `8298fe0a`.


### TrackerService and Tracker

Tracker.cs and PathfinderEngine are a sound base to build on. Tracker is a deterministic event-to-state machine (one Apply switch, a sink for output, state that round-trips through JSON). TrackerService is not. It is the log loop, the import, persistence, about 25 hand-keyed caches and the page-data assembly in one class split over 11 partials. Those partials share private fields, so a partial is no boundary, and every new page number means editing it. The biggest risk is the derived-answer layer: each cache builds its own string key, and invalidation works four different ways (key strings, same-object checks, 30-second wall-clock expiry, and nulling a field by hand). That is why stale numbers and per-second recomputation creep in as features are added.

- **S 1/5.** TrackerService.cs:18 owns the follow loop (:320), the import (:198), the checkpoint (:416) and the sink (:441). Its partials also hold about 25 derived caches and the page composition: ReincarnationData (Queries.cs:232-353) is a 120-line orchestrator that returns a 40-field anonymous object.
- **O 2/5.** SettingsKey (TrackerService.cs:152) is a hand-written list that every new option a cached build reads must be added to. Every new Plan or Home number means editing ReincarnationData's chain of about 30 locals (Queries.cs:240-352).
- **L 4/5.** Mostly n/a: there is little inheritance. Sink : ITrackerSink (TrackerService.cs:441) keeps its contract.
- **I 3/5.** ITrackerSink is small and focused (TrackerService.cs:441-481). But the App and PageData.Build (Pages/PageData.cs:149) depend on the concrete TrackerService, whose public surface is about 60 methods.
- **D 2/5.** The constructor creates LoadoutWatch and reads game files itself (TrackerService.cs:78-83). TimeProvider is injected, yet Step and the caches read DateTime.Now (TrackerService.cs:402-428, Queries.cs:36).

**engine-core-1** (bug, small, 130k): Cache keys stand in a sum of ranks for the roster, and an entered-count change clears only 3 of about 20 caches
- Where: src/EqlPathfinder.Engine/Live/TrackerService.Queries.cs:509 (AskSegments key), :541 (Facts key), :51 (PlayKey), :189-199 (ApplyEnteredCounts)
- Evidence: The Facts and AskSegments keys use s.Roster.Classes.Values.Sum(i => i.Rank). ApplyEnteredCounts nulls _journeys, _trio and _nextCache and bumps _revision, which neither key reads. The import resets only _journeys and _trio (TrackerService.cs:224, :262). Roster.Apply (EngineState.cs:210) can change ranks while the sum stays the same.
- Consequence: A player corrects Settings counts from WAR 2 / CLR 1 to WAR 1 / CLR 2. The sum is unchanged, so Facts and AskSegments, and through _askCache.Key also Judged, PaceData and the route cells (Route.cs:173), keep their rank-0 normalisation from the old counts until a crawl closes or the hour turns. More broadly, any new input to a derived answer must be added by hand to each of about 6 key strings.
- Fix: Add a roster revision that SetRank and Apply bump, and use it in place of the sum in every key. Then fold the keys into one per-service memo keyed on (visitsRevision, rosterRevision, SettingsKey, hour), so a new input is added once.
- Already known: queue.md live-cache-keys and debt.md:64 cover the missing revision for open-world loot, and debt.md:222 the wall-clock expiry. New here: the rank-sum proxy is wrong for edits that keep the sum, and ApplyEnteredCounts and the import clear caches by hand, so they miss the ones nobody listed.
- Skeptic: **confirmed** (small, 120k): Queries.cs:509 and :541 key on s.Roster.Classes.Values.Sum(i => i.Rank). They don't use a roster revision, and race ranks are left out entirely. ApplyEnteredCounts (:191-195) bumps only _revision, which those keys don't read, and SettingsKey (TrackerService.cs:152) has no EnteredCounts. So an edit that keeps the sum the same leaves Facts, AskSegments, the route cells (Route.cs:173) and class rows stale until the hour turns.

**engine-core-2** (fragility, small, 120k): On the beta, every snapshot rebuilds the whole route input from scratch only to look up the cached answer
- Where: src/EqlPathfinder.Engine/Live/TrackerService.Snapshots.cs:65 and :408; TrackerService.Route.cs:41-47 and :101-164; TrackerService.Queries.cs:491-495
- Evidence: BuildSnapshot runs every second in a crawl (Snapshots.cs:408). It calls NowFor, which calls RouteAnswerFor before checking _now (Route.cs:44). RouteInputsFor then copies all visits (AllVisits), runs Travel.Of and ReincToken.Of over them, calls Journeys() twice, and builds Draw twice. Each Draw calls AskData() (:134), and AskData() is not cached: it runs AskData.From (PaceDrift, Scaled, Levels twice) on each call. The _routes cache saves only the solve.
- Consequence: The cost grows with the player's history and runs on the one tracker thread, so page queries wait behind it while the game is running. When routes leave the beta (the 1.0 target), every player pays it every second in a crawl. A new route input that is expensive makes it worse without anyone noticing.
- Fix: Cache AskData() under _askCache.Key. Have NowFor reuse _now while the journeys key, the route-cells revision and the saved prefs are unchanged, and build RouteInputs only on a miss. Add a test that counts the AskData builds across two snapshots.
- Already known: none
- Skeptic: **overstated** (small, 100k): The structure holds. NowFor (Route.cs:44) calls RouteAnswerFor, which builds RouteInputsFor in full before the _routes lookup at :216: AllVisits, Travel, ReincToken, Draw twice and an uncached AskData() at :134. Step publishes every second in a crawl (TrackerService.cs:408). But the cost was never measured, and Journeys, the cells and the solve are cached. It is a perf smell, not a known stall.

**engine-core-3** (fragility, small, 100k): TrackerService's threading contract is implicit: import only before Start, nothing after Dispose, results read off the tracker thread
- Where: src/EqlPathfinder.Engine/Live/TrackerService.cs:177 (ImportHistoryAsync), :367-371 (Step), :342-353 (Query), :432-437 (Dispose)
- Evidence: ImportHistoryAsync has no guard against a running loop. Step looks built for an overlap: it drains queries and then, `if (_importing) { Publish(); return; }`, runs BuildSnapshot. In an overlap both would read _engine and _history while the import thread replaces them. Dispose cancels the loop and leaves _queries undrained, so a Query enqueued after that never completes. MainWindow then serializes the Query result on a pool thread (MainWindow.xaml.cs:608), and nothing checks that the result holds no live state.
- Consequence: Correct today only because App calls the import before Start and remakes a disposed service. A future 're-read from Settings' that imports on a started service races the engine. A click during RemakeForAnswerAsync, such as Rebuild campaign (App.Settings.cs:121), awaits forever. A query that returns a live roster list or a Visit can throw 'Collection was modified' when it is serialized.
- Fix: Throw from ImportHistoryAsync when _loop != null (or run the import through the loop). When the loop exits, fault the queued and later queries with ObjectDisposedException. Document that query results must be copies, and add a test for each.
- Already known: debt.md:152 has CloseDown disposing the store mid-import, and debt.md:239 the first refresh after Start. New: import-after-Start is unguarded, and Query after Dispose never completes.
- Skeptic: **overstated** (small, 80k): Nothing calls ImportHistoryAsync on a started service: RebuildThenStartAsync awaits the import, then calls Start (App.xaml.cs:272-275), so the overlap scenario can't happen today. Dispose (TrackerService.cs:432) does cancel the loop without draining _queries, so a Query left hanging is real. It only hits a query enqueued in the short window before RemakeForAnswerAsync's old.Dispose(), though, not any click during the remake.

**engine-core-4** (design, standard, 350k): Page composition lives inside the service: ReincarnationData is a 120-line orchestrator returning an untyped object
- Where: src/EqlPathfinder.Engine/Live/TrackerService.Queries.cs:232-353
- Evidence: ReincarnationData (cyclomatic complexity 53, maintainability index 24) threads about 30 locals through campaign, relevels, Home, races, the board and bands, and returns `new { ... }` with about 40 fields that the JS reads by name. It also writes service fields as side effects (NoteCampaign at :234, _capLegInputs in CapFillNow at :368-387) that RouteInputsFor (Route.cs:151) and CapLegsFor (CapRoute.cs:56) read later. AskPage is already done the better way: Pages.AskPage.Build(query, AskInputs).
- Consequence: Every Plan, Home or History feature edits this one method, and order matters inside it. A renamed field breaks a page without any compile error, and a new consumer of _levelsOnNow or _capLegInputs depends on which page asked last.
- Fix: Split it as AskPage was split. TrackerService gathers a typed ReincInputs record (cached owners only), and Pages.ReincPage.Build(inputs) composes a typed record that the JS contract tests serialize. Do it incrementally, one block (campaign, Home, races, beta) per branch.
- Already known: queue.md route-one-campaign covers _levelsOnNow, _capLegInputs and the campaign built twice; debt.md:18 the duplicated PageData object. New: the method's shape itself, which is why both keep recurring.
- Skeptic: not checked (a design finding)

**engine-core-5** (design, standard, 400k): TrackerService is a god object whose 11 partials share private state
- Where: src/EqlPathfinder.Engine/Live/TrackerService.cs:18-60 plus the fields in Queries.cs:13-22, Snapshots.cs:9-14, Route.cs:12-18, CapRoute.cs:13-17, Campaign.cs:9-13
- Evidence: 296 coupled types from 27 namespaces. The loop, the import and the checkpoint sit beside about 25 cache fields and the route, campaign, sharing, Kunark and board queries. A partial reads fields that another partial sets (CapRoute.cs:17 _levelsOnNow is set by NoteCampaign and read in Route.cs:151). TrackerService.cs changed in 103 commits and appears in 12 fix commits.
- Consequence: Parallel feature branches collide on the same class and its keys. A reviewer of one partial can't see the state it depends on, which is how stale caches and order-dependent fields (engine-core-1, -4) get past one-change-at-a-time reviews.
- Fix: Split in two. LiveTracker keeps the loop, import, checkpoint, sink and Query. A PlayAnswers object, made from an EngineState and history snapshot at a revision, owns every derived cache and the public query methods. Move the partials over one at a time behind the same public signatures.
- Already known: none
- Skeptic: not checked (a design finding)

**engine-core-6** (fragility, small, 80k): Entered counts reach the roster two ways, and a failed read's fresh engine gets neither
- Where: src/EqlPathfinder.Engine/Live/TrackerService.cs:76, :188-196 (DropHalfRead), :223, :261; TrackerService.Queries.cs:191; src/EqlPathfinder.Engine/Tracking/Tracker.cs:696-700 (SetRanks)
- Evidence: The service calls Roster.Apply(EnteredCounts) at four sites. Apply also creates entries for typed classes the log never saw. Separately, Tracker.SetRanks applies counts, but only to entries that already exist. DropHalfRead creates NewEngine(null) and calls no Apply, and App then follows the log live after a failed read (App.xaml.cs:272-277).
- Consequence: After a failed history read, a class or race the player typed a count for has no rank until they edit the counts again or restart, which shifts XP and the route hours. Any new path that remakes an engine has to remember the fifth call.
- Fix: Call Roster.Apply in one place, NewEngine (or the Tracker constructor), and remove the four scattered calls. Add a test that a failed read followed by live lines keeps the entered ranks.
- Already known: none
- Skeptic: **overstated** (small, 80k): DropHalfRead (TrackerService.cs:195) calls NewEngine(null) and no Roster.Apply. But Tracker.SetRanks (Tracker.cs:683/696) still applies the entered counts to every class and race the live log brings in. Only typed counts for entries the log never saw go missing, and only in a state where the read already failed and history is gone. The four scattered Apply calls are a fair cleanup point.

**engine-core-7** (fragility, small, 110k): The beta route switch and the saved route reach the engine two ways, and the source is chosen again at each site
- Where: src/EqlPathfinder.Engine/Live/TrackerService.Snapshots.cs:65; TrackerService.Queries.cs:88, :241, :283, :298-303, :350-351
- Evidence: BuildSnapshot reads _options.Route and _options.Routes, which the App writes on the UI thread (App.Settings.cs:178, :320). ReincarnationData gets route and routes as arguments from MainWindow (_app.SavedRoute, settings.Routes). Inside it, `routeAnswer != null ? strip... : home.Route.Legs...` picks between two sources at 5 sites, plus PastCapLeveling at :88.
- Consequence: When routes leave the beta, or a new route-derived number is added, one site left on the other source makes the overlay or the race bars disagree with Home. That is the 'one engine answer per shown number' rule, broken inside the engine.
- Fix: Have NowAnswer expose one RouteLegs value (legs, minutes, T5, ranges) with the beta and Ask choice made once, and have ReincarnationData read the same TrackerOptions.Route and Routes the snapshot reads instead of separate arguments.
- Already known: queue.md clean-feature-flags covers the beta flag in general. New: the two inputs for the saved route, and the five sites that pick a source inside ReincarnationData.
- Skeptic: **overstated** (small, 90k): The source is picked in four adjacent ternaries in one expression (Queries.cs:298-303) plus PastCapLeveling, so drift is unlikely. The App writes _options.Route at the same place it saves the route (App.Settings.cs:178, :198), and both are set in StartTracking (App.xaml.cs:217-218), so the two inputs agree today. The fragility is real but small.

**engine-core-8** (fragility, small, 100k): TrackerOptions is a mutable settings object shared between the UI thread and the tracker thread
- Where: src/EqlPathfinder.Engine/Tracking/EngineState.cs:3-62 (TrackerOptions); TrackerService.cs:127-131; src/EqlPathfinder.App/App.Settings.cs:55-56, :240
- Evidence: The App writes 12 TrackerOptions properties on the UI thread, some as non-atomic pairs (FarmRateManual, then FarmRateMode). The tracker thread reads them in SettingsKey, in the replay (Tracker.Options.CapOn, SetRanks reading EnteredCounts) and in every query. Today the writes replace whole references, and the keys contain both halves of the pair.
- Consequence: Benign today. The next option that is a mutable collection mutated in place, or a cache keyed on one half of a pair, gives torn reads or 'Collection was modified' on the tracker thread. Those are hard-to-reproduce errors.
- Fix: Make TrackerOptions an immutable record that the App replaces atomically (Volatile.Write through a setter on the service), so each query and Step reads one consistent copy.
- Already known: debt.md:41 has the same pattern for SettingsForPage's overlay dictionaries. New: the engine's own options.
- Skeptic: **overstated** (small, 80k): Every App write replaces a whole reference (App.Settings.cs:29 makes a new dictionary for EnteredCounts, and :240 assigns an array), and SettingsKey holds both FarmRate fields. The reviewer says it is benign today. This is a speculative hardening against a future in-place mutation, not a defect.


### Engine analysis

This is a usable foundation, and better documented than most. docs/model.md names an owner for nearly every shown number, and the known duplications are already tracked in docs/model.md, debt.md and queue.md: Journey/Relevel next to TrioRelevel, Ask.Chain next to RouteShape, and five ways of attributing a trio (queue rows 45 and 52). The biggest risk not already tracked is that the planner and route solvers are monoliths that update captured dictionaries in place. Campaign repeats the same reincarnation step, the Completionist rule and the run-state strings in four or five places, and RouteShape.Shape solves, places pins, fills token places and snapshots/restores its state inside one roughly 270-line method. A new rule therefore has to be added in several places, and a place that gets missed fails without any error. None of the compiler's dead conditions hides a bug: RouteShape:365 compares a constant, LevelingBoard:605/611 and Campaign:233 are false positives, and CampaignFirstLane:141 is a constant false that does no harm.

- **S 2/5.** RouteShape.cs:572 Shape (cx 95) solves, places pins, fills token places greedily, and snapshots/restores mutable state (:678-686) in one method; the same file also builds player text (RunLegWords :369, BalancedPrice :363).
- **O 2/5.** A new campaign run state means editing the string tests in Campaign.cs:246, CampaignCarries.cs:10, CampaignCombos.cs:7, CampaignEdits.cs:27-29 and campaign.js:123/934/939.
- **L 4/5.** n/a: the analysis code is static classes plus sealed records, with no inheritance to substitute.
- **I 3/5.** LevelingBoard.cs:269 receives narrow Func seams (i.Pace, i.Multiplier), which is good, but CampaignRun (CampaignModels.cs:226) is a positional record with 15 parameters and string-typed State/Kind fields that the pages read.
- **D 3/5.** Xp.cs:7 and BoardInput inject the penalty and pace as functions, but 14 sites call the static Planner.XpMultiplier directly, including Tracking/XpBars.cs:69 and EngineState.cs:55, so Tracking depends upward on Analysis.Planner.

**engine-analysis-1** (fragility, standard, 250k): Campaign applies a reincarnation to the ranks in four separate places
- Where: src/EqlPathfinder.Engine/Analysis/Campaign.cs:310-328 (EvaluatePlannedRun), :290-306 (EvaluateCompletedRun), :355-380 (History); CampaignCarries.cs:238-247 (CompletionistAt); CampaignCombos.cs:172 (CompAt)
- Evidence: Each of these does its own +1 to class/race ranks, adds a gain while the rank is at or below 3, computes Completionist as Math.Min(3, pc.Values.Min()) (Campaign.cs:210, 315, 324, 366), and takes the trio rank as the max class rank. CampaignCarries.CompletionistAt re-runs the simulation from classRanks, while CampaignCombos.CompAt reads the 'completionist' gains on the view: two answers to 'which run lands Completionist N'. Evaluate also updates pc in place through EvaluatePlannedRun, which is why the analyzer wrongly calls Campaign.cs:233 always false.
- Consequence: Any change to how a reincarnation counts (a race-rank passive, Kunark rank caps, the race counting toward the bar, an 'unannounced' reincarnation) has to be made identically in 4-5 places. If one is missed, the run numbers in the carries/combos text disagree with the plan's rows, and no test compares them.
- Fix: Add one pure CampaignRanks.Apply(ranks, race, classes) -> (newRanks, gains, past, completionistGain, trioRank) and call it from all three evaluators. Make CompletionistAt read the view's gains, as CompAt does. Add a row to OwnedFactsAgreeTests for 'Completionist lands at run N'.
- Already known: none (model.md's 'Sums on pages' rows cover the tiles, not the planner's rank play-forward)
- Skeptic: **overstated** (standard, 200k): The duplication is real. Campaign.cs:315-327 (EvaluatePlannedRun), :363-379 (History) and CampaignCarries.cs:238-247 (CompletionistAt) each replay +1 ranks on their own. But EvaluateCompletedRun (:286-303) counts backward with Then() rather than repeating a +1, and CombosCompAt (CampaignCombos.cs:172) reads the view's 'completionist' gains, so it is a consumer rather than a copy. That makes three forward replays, not four or five. CompletionistAt also uses ClassNames.All instead of Abbrevs and skips 'leveling' runs, so a mismatch is possible but has not been shown. This is a pure engine refactor across about three files.

**engine-analysis-2** (fragility, small, 120k): Campaign run State is a string contract with C# and JS, and 'still to play' is defined seven times
- Where: src/EqlPathfinder.Engine/Analysis/CampaignModels.cs:226 (CampaignRun.State); Campaign.cs:246; CampaignCarries.cs:10 (ToPlay); CampaignCombos.cs:7 (Future); CampaignEdits.cs:27,29; web/js/campaign.js:123,934,939
- Evidence: `r.State is "next" or "planned"` appears in four C# files, and campaign.js repeats `x.state === "next" || x.state === "planned"`. The states are set as literals in Campaign.cs:305,306,328, and the JS also compares against 'current', 'trio' and 'leveling'.
- Consequence: Adding a run state (for example 'held', 'skipped' or a Kunark-only run) or renaming one compiles fine and fails without any error: whichever predicate isn't updated silently drops or counts the run in carries, combos, edits, the run count or the page's next-run pick.
- Fix: Make State an enum serialized as a string, and give CampaignRun a single computed `ToPlay` (sent to the page as `toPlay`) that every C# predicate and campaign.js reads. Add a test that every enum value is handled in the page's switch.
- Already known: none
- Skeptic: **confirmed** (small, 150k): `r.State is "next" or "planned"` appears in Campaign.cs:246, CampaignCarries.cs:10, CampaignCombos.cs:7 and CampaignEdits.cs:27,29. It also appears in sites the reviewer did not cite: RelevelNumbers.cs:22, CapFill.cs:51 and CapDeadline.cs:32, which adds 'leveling'. campaign.js:123/934/939 repeat it, so the finding if anything undercounts. The local page reads the strings, so the server is not involved.

**engine-analysis-3** (fragility, standard, 350k): RouteShape.Shape: about 270 lines of closures updating shared state, and the 'Without' rule written twice
- Where: src/EqlPathfinder.Engine/Analysis/RouteShape.cs:572-841 (Shape); :577-578 (Without) vs :640 (the token-clear path); :626 (dummy RouteCell)
- Evidence: The local functions Solved, Place, FillWith, LockAt and Restore all read and write the captured `cur`, `forced` and `crawls`, and a token set is tried by snapshotting and restoring them (:678-686). Token clears come from model.ClearOnlyAt and skip All()/Without, so line 640 copies the `ask.Without` level/place test by hand. Line 626 builds a zeroed RouteCell only so the `match` predicate can be reused, so a predicate that reads ClearHours or another field sees 0.
- Consequence: The next placement rule (a zone gate, a 'never here' place, a second kind of token) added to Without() won't apply to token clears. Any new placement step has to keep the snapshot/restore in sync by hand. None of the steps can be unit-tested on its own; they can only be reached through the whole Shape.
- Fix: Pull out a RouteSearch class that owns cur/forced/crawls with explicit Try/Commit/Restore, and give each phase (pins, tokens, hunts) its own method. Route every candidate source, ClearOnlyAt included, through one Allowed(cell, L) filter. Pass a place/level key to `match` instead of a fake cell.
- Already known: debt.md:241 (route-from-runs) records that the solver costs legs in level-based hours; this finding adds the structural risk and the duplicated Without rule
- Skeptic: **confirmed** (standard, 350k): RouteShape.cs:640 copies the ask.Without level/place test from :577-578 by hand, for ClearOnlyAt cells that skip All(). :626 builds a zeroed RouteCell only to reuse the match predicate. The snapshot/restore of cur/forced/crawls at :678-686 is maintained by hand. Restructuring a solver of about 270 lines without changing its behaviour justifies a standard budget.

**engine-analysis-4** (fragility, standard, 250k): Rank-0 pace (levels × penalty per active hour) is recomputed in about 6 places under two penalty conventions
- Where: src/EqlPathfinder.Engine/Analysis/Ask.cs:96 (XpMultiplier = XpAt(LevelStart)), :317, :468, :491; PaceDrift.cs:34; RunPace.cs:71,119,127; vs CrawlFacts.cs:19, CrawlMatrix.cs:178-180 and Tracking/XpBars.cs:69 (PenalisedBar, per level)
- Evidence: Ask, PaceDrift and RunPace use one multiplier per visit, taken at its starting level (`v.Levels * v.XpMultiplier`). CrawlFacts and CrawlMatrix multiply each level's bar by that level's own rank, re-deriving XpBars.PenalisedBar inline. The concept 'XP at rank 0' has no single owner.
- Consequence: Past the first cap the rank differs by level (TrioRankAt). Once Kunark visits cross 50→51, or when the penalty rule changes, Ask's rates, the pace drift and the kill-speed usual move one way and the crawl matrix/route another, because they normalise the same visit differently.
- Fix: Add one owner on the visit/segment, e.g. `BaseLevels` (the sum over levels of level share × XpAt(level)) next to VisitStats. Have Ask, PaceDrift and RunPace read it, and have CrawlFacts and CrawlMatrix call XpBars.PenalisedBar instead of re-deriving it.
- Already known: docs/model.md 'XP to level' row lists the readers of Planner.XpMultiplier; this finding adds that they normalise by two different conventions (start level vs per level)
- Skeptic: **overstated** (standard, 200k): The two conventions are real: Ask.cs:96 uses XpAt(LevelStart) and PaceDrift.cs:34 uses v.XpMultiplier, while CrawlMatrix.cs:178 and CrawlFacts.cs:19 multiply per level. Ask itself already mixes them, since Ask.cs:380 uses per-level XpAt(L). The two only differ for a visit whose rank changes partway through, which means crossing a cap, so the consequence is a future Kunark risk rather than a disagreement today. The proposed fix is also only partly right: CrawlMatrix takes a rankByLevel func, not the roster/trio/time inputs that XpBars.PenalisedBar (XpBars.cs:65) needs.

**engine-analysis-5** (design, small, 80k): The penalty owner lives in Planner next to CLI-only and unused code
- Where: src/EqlPathfinder.Engine/Analysis/Planner.cs:27 (XpMultiplier), :49 (Advise, 0% covered); RouteAnalysis.cs:106 (LevelingOptions); ClassDamage.cs (no callers)
- Evidence: Only EqlPathfinder.Cli/Program.cs:538 calls Advise, and only Program.cs:548 calls LevelingOptions. A grep finds no reference to ClassDamage outside its own file. Meanwhile Tracking/XpBars.cs:69 and EngineState.cs:55 reach up into Analysis.Planner for the core penalty rule.
- Consequence: No bug. But it costs every reader: the most important rule in the domain sits in a class named for an old feature, Tracking depends on Analysis, and about 300 lines of untested engine code (Advise also picks its own open journey, debt.md:142) look live to the next agent who greps for an answer.
- Fix: Move XpMultiplier, RunCost and XpByRank into a `Penalty` static in Model or Tracking. Delete ClassDamage. Move Advise and LevelingOptions into the CLI project, or delete them.
- Already known: debt.md:142-143 mention Planner.cs:52's own journey pick and the CLI calling solvers; this finding adds the dead and CLI-only code and the misplaced owner
- Skeptic: not checked (a design finding)

**engine-analysis-6** (fragility, small, 60k): The Balanced threshold (2 × farm rate) is computed in five places
- Where: src/EqlPathfinder.Engine/Analysis/RouteModel.cs:304; RouteShape.cs:364 (BalancedPrice), :418 (ValueOfHour); CapRoute.cs:71; RouteHelp.cs:32
- Evidence: Each site multiplies RouteModel.BalancedTimesFarmRate by its own farmRate. BalancedPrice already returns the threshold and its wording, but the other four don't use it.
- Consequence: If Balanced's price ever gets a floor, a per-player rate or a Kunark rate, the help text, the cap route and the solver can each show a different price for the same choice.
- Fix: Add one RouteModel.BalancedThreshold(farmRate) and have every site, including BalancedPrice, read it.
- Already known: none
- Skeptic: **overstated** (small, 50k): All five sites (RouteModel.cs:304, RouteShape.cs:364/418, CapRoute.cs:71, RouteHelp.cs:32) multiply the same named constant RouteModel.BalancedTimesFarmRate (:111) by a farm rate. A change to the factor is already central. Only a future floor or per-player rate would split the sites, so this is a minor one-helper cleanup.

**engine-analysis-7** (design, trivial, 20k): The compiler's dead conditions are leftovers or false positives, not lost behaviour
- Where: src/EqlPathfinder.Engine/Analysis/CampaignFirstLane.cs:141; RouteShape.cs:365; LevelingBoard.cs:605,611; Campaign.cs:233
- Evidence: CampaignFirstLane:141: `cost == null` follows `if (cost == null) return` on line 137, so Tail always gets saysFree=false; that is the intended value. RouteShape:365 compares the const 2 == 2; the else branch only runs if the constant changes. LevelingBoard:605/611: NowKey is string?, so `row != null` is a real guard (null == null would otherwise mark the tile 'now'). Campaign:233: ClassesMet reads pc, which EvaluatePlannedRun changes in place; the analyzer can't see that.
- Consequence: Nothing today. The warnings will lead the next reader to 'clean up' a guard that is needed (LevelingBoard) or the classesAt logic (Campaign).
- Fix: Write `false` at CampaignFirstLane:141. Leave LevelingBoard and Campaign as they are, with a short comment at each, or suppress the specific warning there.
- Already known: none
- Skeptic: not checked (a design finding)


### App shell and the page bridge

The engine side of the bridge is sound: there is one serializer setting (PageJson), PageSettings has required fields, the engine builds every answer, and page tests run the real page. The shell around it is a sound base for features, but not cheap to build on. Every message and every setting is a string matched in a hand-written switch, and unknown names are dropped without a word. The App and its windows can't be tested, so 13 test files check the App's source text and not its behaviour. The single biggest risk is a misnamed or unhandled page message, setting key or guard that does nothing in silence (debt.md:157 is already one such case), with no test anywhere that pairs what the scripts send with what C# handles.

- **S 2/5.** MainWindow.xaml.cs:166-264 OnMessage parses JSON, validates fields, counts usage metrics and dispatches about 35 message types in one switch. The App partial class (178 coupled types) owns the settings, the TrackerOptions mirror, every window, sharing, updates and usage.
- **O 2/5.** A new page message needs a new case in MainWindow.OnMessage:178 plus a new copy of the async void SendX boilerplate (MainWindow.xaml.cs:267-376, eight near-identical methods). A new setting needs a new case in App.Settings.cs:206 ApplySetting. Nothing is open to extension through a registry.
- **L 4/5.** n/a: almost no inheritance in the shell. Windows derive from Window only, and OverlayChrome/MeterWindow use no substituted base types.
- **I 3/5.** Mostly n/a, since there are no interfaces. PageSettings (Engine/Pages/PageData.cs:37-86) is one wide record of about 30 fields that every page receives, and each window takes the whole App (WelcomeWindow ctor, MainWindow _app) when it uses a handful of members.
- **D 2/5.** MainWindow reaches into the concrete App 57 times (_app.Settings, _app.Service, _app.SetBank…). With no abstraction, the shell can't be built in a test, so tests check its source text instead: RouteRangeTests.cs:84 Assert.Contains("RoutePrefs.Owner(_service?.Logs.Key, RouteKey)", source).

**app-shell-1** (fragility, small, 120k): The page-to-C# contract is plain strings, and unknown names or failed guards are dropped without a word
- Where: src/EqlPathfinder.App/MainWindow.xaml.cs:259 (default: return), :215-222 (when guards); App.Settings.cs:206-256 (ApplySetting has no default); WelcomeWindow.xaml.cs:347-394
- Evidence: OnMessage switches on m.GetProperty("type") with `default: return;`. ApplySetting's switch has no default, and its `when` guards (routeChoice without a character, notice actions limited to ok/see/off, the seen page list) fall through with no log line. The pages post 28 message types and 13+ setting keys, and no test checks that each one is handled. debt.md:157 (a notice's "later" action ignored by the guard) is one case already found by accident.
- Consequence: A new or renamed message type, setting key or button action (a typo in one of 18 post("setting") calls, or a new value outside a `when` list) does nothing: no error in error.log, no change on the page. No test fails. This is the most likely way a future feature ships half-wired.
- Fix: Log an unknown type, an unknown key and a refused guard once each to error.log. Expose the handled names as one static list, and add a test that scans web/js and welcome.html for post("<type>") and setting keys and checks that each one is handled.
- Already known: none. debt.md:17 covers only the route-refusal case and debt.md:157 one instance; this is the general rule and the test.
- Skeptic: **confirmed** (small, 120k): MainWindow.xaml.cs:259 is `default: return;`. ApplySetting (App.Settings.cs:206-256) has no default, and its `when` guards fall through without logging. debt.md:156 records the `notice` guard dropping how-you-level's `later`, a real case of a silent drop. Logging plus a scan test is a fair fix.

**app-shell-2** (fragility, standard, 350k): The App shell can't be tested, so 13 test files check its source text
- Where: tests/EqlPathfinder.Engine.Tests/AppPageTests.cs:122-131, RouteRangeTests.cs:84, PlannerSwitchTests.cs:114-118 (and 10 more files); src/EqlPathfinder.App/MainWindow.xaml.cs:166, App.Settings.cs:206
- Evidence: The test project doesn't reference EqlPathfinder.App, so the tests that cover the shell's wiring use File.ReadAllText on MainWindow.xaml.cs and App.Settings.cs, then Assert.Contains on code strings. OnMessage (cx 75) and ApplySetting (cx 44), the dispatch every feature goes through, have no tests that check behaviour. engineering.md:119 names source-text tests as a review smell.
- Consequence: A rename or a refactor breaks these tests while the behaviour is right, and wrong wiring passes as long as the string is still present. Each new feature adds to the untested dispatch.
- Fix: Move message dispatch and ApplySetting into a plain class (for example a PageBridge over a small IAppHost interface for the App's actions) in a project the tests reference. Test it by sending JSON messages, then replace the source-text asserts.
- Already known: none (engineering.md names the anti-pattern; no debt or queue row)
- Skeptic: **confirmed** (standard, 300k): The test csproj references only EqlPathfinder.Engine (line 22). 14 test files name App source, and AppPageTests.cs:110/122/208 call File.ReadAllText(MainWindow.xaml.cs) then assert on strings. engineering.md:118 calls source-text tests a smell. Extracting a PageBridge is a real refactor of the dispatch every page goes through.

**app-shell-3** (fragility, small, 150k): Each answer type guards against stale answers in its own way; Ask, Upgrades and the page data have no guard, and serializing on Task.Run can reorder posts
- Where: src/EqlPathfinder.App/MainWindow.xaml.cs:521-526 (PostAsk), :363-376 (SendUpgrade), :588-612 (Refresh); web/js/core.js:168-169
- Evidence: lootTiles, crawlTiles, comboPrice, levelingPreview/Pick and routePreview each carry an `n` and a guard of their own, written separately in C# and in core.js, campcombos.js, leveling.js and askroute.js. Ask, upgrade and the page data carry none (core.js:168 `askAnswer = e.data`). Each answer is serialized with `await Task.Run(...)` and then posted, so two answers in flight can reach the page in the order their serializations finish.
- Consequence: A big Ask answer (places) can finish serializing after a smaller one asked later, and the page then shows the earlier question's answer until the next 15-second refresh. Each new request/answer feature has to rebuild the n-guard by hand, and the six existing copies show it gets done differently each time.
- Fix: Add one MainWindow helper, Answer(kind, n, Func<TrackerService, object>), that serializes inside the query or chains the posts in order and stamps n. In core.js, drop an answer older than the latest n for its kind in dispatchHost, generically. The eight SendX methods then become one-liners.
- Already known: none
- Skeptic: **overstated** (small, 130k): Real: PostAsk (:521-526) and SendUpgrade (:363-376) carry no `n`, and core.js:168 takes any ask answer. But svc.Query runs in order on the tracker thread, so posts can only reorder in the Task.Run serialization window, which is narrow. The 'until the next 15-second refresh' part is wrong: Refresh posts page data, not an Ask answer, so a stale Ask stays until RefreshAsk or a new question. The main value is one shared guard helper.

**app-shell-4** (fragility, small, 100k): AppSettings are copied by hand into the shared TrackerOptions in about 15 places
- Where: src/EqlPathfinder.App/App.xaml.cs:85-92, :195, :217-218; App.Settings.cs:29, :44, :55-56, :158, :178, :198, :240, :247, :320; WelcomeWindow.xaml.cs:439; DevSnapshots.cs:366
- Evidence: Every setting the engine reads is written twice: startup copies FragmentValue, Goal, FarmDifficulties, FarmRateMode, FarmRateManual and Plan, and each setter copies its own again (`_settings.FarmRateMode = …; _options.FarmRateMode = …`). The --snapshot preview builds its own TrackerOptions. The UI thread changes the instance while the tracker thread reads it.
- Consequence: A new engine-read setting copied at startup but not in its setter, or the other way round, is right only after a restart (or only until one). The snapshot preview drifts from the app without notice.
- Fix: Have a single AppSettings.ApplyTo(TrackerOptions, characterKey) that startup, every setter (after Save), the welcome window and DevSnapshots all call, plus a test that a changed AppSettings field reaches TrackerOptions.
- Already known: none
- Skeptic: **overstated** (small, 90k): The pattern is real: App.xaml.cs:85-92 copies at startup and each setter copies again (App.Settings.cs:44, 55-56, 158, 240, 247, 320). But every engine-read setting I checked is copied in both places, and Plan has no setter left, so nothing diverges today. DevSnapshots:366 is a dev preview, and its own TrackerOptions is deliberate. The values are reference swaps, so the thread claim is minor.

**app-shell-5** (fragility, small, 120k): The farm verdict's words and colour are written three times, and the overlay takes its colour from two sources
- Where: src/EqlPathfinder.App/OverlayWindow.xaml.cs:228-235 (FarmWord), :175 and :187 (DrawCrawl); web/js/home.js:238 (farmChip); web/js/crawls.js:135-139
- Evidence: The verdict strings "more"/"less"/"usual"/"early"/"none" are matched and worded separately in C# and in two scripts. OverlayRows.Levels already gives the levels row its Word and Tone, but the farm row has no Word. In DrawCrawl the brush comes from FarmWord's verdict switch while the bar's tone comes from fm.Tone. DrawCrawl also sums drops itself (`drops.Sum(d => d.Count)`, :204).
- Consequence: A new verdict, or a reworded one, changes one surface and leaves the others behind, and the C# side falls back to "no usual yet" for any value it doesn't know. The overlay can show a word whose colour disagrees with its bar.
- Fix: Give FarmPace a Word (and use its Tone for the word's brush), as OverlayRows.Levels does for levels, and have the overlay, home.js and crawls.js draw it. The engine sends the above-Major count.
- Already known: debt.md:43 and queue.md #35 cover DrawDone's wording only; this adds DrawCrawl's farm word and its JS copies
- Skeptic: **overstated** (small, 100k): FarmWord (OverlayWindow.xaml.cs:228-235) takes its brush from the verdict while the bar uses fm.Tone (:175), and home.js:239-240 and crawls.js:137 match the same verdict strings. The colour mismatch can't happen while the engine derives Tone from the verdict, and the surfaces word the verdict differently on purpose ('usual' vs 'Usual Major-eq/h'). Giving FarmPace a Word, as OverlayRows.Levels has, is a reasonable small cleanup.

**app-shell-6** (design, small, 100k): A new page touches about 8 lists and branches, more than debt.md counts
- Where: src/EqlPathfinder.App/MainWindow.xaml.cs:215-216, :431 (PageNames), :503 (Pages); web/js/core.js:64 (PAGES), :66 (PAGE_NAMES), :73 (GROUPS), :106-113 (show's per-page branches), :195-204 (render list)
- Evidence: MainWindow.Pages at :503 is a fourth copy of the page list besides the three debt.md:36 names. Each page also has an entry in PAGE_NAMES and the render() call list, plus a per-page if in show() for its requests.
- Consequence: A new page that misses MainWindow.Pages can't be returned to after Restart to update. One that misses render() draws only when it is opened, and one that misses the seen list goes uncounted in usage.
- Fix: Fold this into queue #29 app-message-plumbing. Keep one C# list used by all three places, and let each page script register its render and on-show request with core.js, not core.js listing them.
- Already known: debt.md:36 and queue.md #29 (three lists); this adds MainWindow.Pages:503 and core.js's render()/show() lists
- Skeptic: not checked (a design finding)

**app-shell-7** (design, standard, 250k): Every 15-second refresh resends the whole history and makes the open page ask for its own answer again
- Where: src/EqlPathfinder.Engine/Pages/PageData.cs:151 (History(5000)); src/EqlPathfinder.App/MainWindow.xaml.cs:64-65; web/js/core.js:183-185
- Evidence: Each timer tick builds and serializes history(5000) plus reinc. The page then replies by posting loot (the full loot list, MainWindow.xaml.cs:266 calls it 'the biggest list'), ask, or upgrade again, so the engine also rebuilds AskPage, the loot rows or UpgradePage every 15 seconds, even with nothing new in the log.
- Consequence: The cost grows with each player's history (Kunark adds levels and visits). Every new field on the page data, or new on-data re-ask, multiplies it, and the more often the data arrives, the more stale answers can arrive late (see app-shell-3).
- Fix: Stamp the page data with the tracker's change counter, skip the refresh (or the history) when it hasn't moved, and have core.js re-ask only when that stamp changes.
- Already known: none
- Skeptic: not checked (a design finding)

**app-shell-8** (design, trivial, 40k): The crawl overlay's settings have two names, and their allowed values are listed twice
- Where: src/EqlPathfinder.App/App.Settings.cs:233-236 and :290-292
- Evidence: The welcome tour posts overlayVisible/overlaySize/overlayMode, and Settings posts overlay.crawl.visible/size/mode. Each path has its own list of allowed values ("Compact"/"Standard"/"Detailed", "Auto"/"Leveling"/"Farming").
- Consequence: Adding a size or mode value to one list and not the other makes it work from Settings but do nothing from the tour (or the reverse), with no log line (see app-shell-1).
- Fix: Have welcome.html post overlay.crawl.<option>, or map the tour's names to those keys and fall through to ApplyOverlaySetting. Keep the allowed values in one place, OverlayKinds.
- Already known: none
- Skeptic: not checked (a design finding)


### Stored and sent

The inputs side is sound. Log reading is one shared path: LogReader for bytes, LogFollow for files moved aside (used by both the tracker and the meter), and LineParser with CombatParser as its fallback for the formats. The share payload is built to carry no names or clock times. The storage side is the weak foundation. Stored rows are domain objects saved as JSON. Columns are written by position with no schema version. A database that won't open closes the app before the updater starts. The biggest risk: the next column or property change to the store, or a rollback with `-Promote`, quietly breaks saving or drops a player's kept history. Analyzer notes checked: CA2100 is a false positive (the table names come from constant arrays and `take` is an int). FindOffset's 0% coverage only matters to the CLI, the one place that calls it.

- **S 2/5.** LineParser.cs:144-227: ParseLine is both the line classifier and the charm/pet state machine (_c, _pets, EndCharm, Engaged). SharePayload.cs:91-181: Build orders, filters, hashes and formats rows in one method.
- **O 2/5.** CommunityData.cs:65-69, 29-40 and 137-198: adding a community metric means editing CommunityPlace, Joined.Both, the CommunityView constructor and three loops in Without. PathfinderStore.cs:97/118/128: adding a column means editing positional INSERTs.
- **L 4/5.** n/a, little inheritance. The LogEvent record family (CombatParser.cs:9-31) is consumed by pattern matching without breaking substitution.
- **I 3/5.** FightMeterService.cs:74 exposes the whole FightStore (writes included) where readers need only Session/InPlace/SessionBefore. ITrackerSink is small (LogScrubber.cs:53).
- **D 3/5.** ShareClient.cs:60 takes HttpClient, Uri and key, and UsageRecorder takes a clock (both good). Sharing.cs:292-302 builds the client and calls the static ShareLedger.Load inside the WPF class, so the sync policy can't be tested with fakes.

**io-data-1** (fragility, risky, 400k): Stored rows are written by column position, and there is no schema version
- Where: src/EqlPathfinder.Engine/Storage/PathfinderStore.cs:97,118,128 (Commit); Combat/FightStore.cs:64 (Save); PathfinderStore.cs:64-76 (constructor)
- Evidence: visits, loot, levels and fights are written with `INSERT ... VALUES (...)`, which fills columns by position. Only kills got a named column list, after the xp_unknown ALTER (line 108, with a comment that a revert must keep it). Migrations are hand-written pragma_table_info checks, one per column, with no PRAGMA user_version. docs/code-map.md recipe 7 still tells authors to edit 'the positional INSERT … VALUES' and says 'nothing runs ALTER TABLE', which is stale.
- Consequence: Next time a column is added to loot, levels, visits or fights, a rollback breaks saving. `ship.ps1 -Promote <older>` ships older code over a database the newer build widened, and every Commit throws 'table loot has 11 columns but 10 values were supplied'. Pathfinder then saves no history while it runs. Each new migration is also another ad-hoc check, untested against an old database.
- Fix: Give every INSERT a named column list. Add a meta/user_version schema number with an ordered list of migrations. Add a test that opens a database with an extra trailing nullable column on each table and commits a batch. Correct code-map recipe 7.
- Already known: none (code-map.md recipe 7 describes the pattern as the way to do it)
- Skeptic: **overstated** (risky, 400k): PathfinderStore.cs:97 (visits), :118 (loot), :128 (levels) and FightStore.cs:64 are positional INSERTs, and only kills has a named list (:108). Nothing breaks today, though. The rollback failure needs a future column added without a named list, and the comments at :62-63 and :106 show the authors already guard against it. Recipe 7 (code-map.md:213) is half stale: it says 'nothing runs ALTER TABLE' and also 'add that there'. The core fix (named column lists plus a test against a widened table) is mechanical. A user_version migration framework is extra scope.

**io-data-2** (bug, risky, 450k): A corrupt or un-migratable pathfinder.db closes the app before the updater can deliver a fix
- Where: src/EqlPathfinder.App/App.xaml.cs:93-99 (OnStartup) vs :107 StartUpdater; src/EqlPathfinder.Engine/Live/SetupRead.cs:37-38 (Classify)
- Evidence: Any exception from `new PathfinderStore(...)` (open, PRAGMA, CREATE, ALTER) shows a MessageBox and calls Shutdown() before StartUpdater runs. SetupRead.Classify recognises SQLite codes 5, 6 and 13 but not 11 (SQLITE_CORRUPT) or 26 (SQLITE_NOTADB). Everything in the file except loadout_events can be rebuilt from the logs.
- Consequence: A player whose database is damaged (disk error, a sync tool, a crash mid-checkpoint with synchronous=NORMAL), or who meets a future migration that throws, sees the same error on every start. Their copy never downloads the version that would fix it.
- Fix: Start the update check before the store opens. On SQLITE_CORRUPT or SQLITE_NOTADB, move the file aside (pathfinder.db.broken-<date>), open a fresh one and re-read the logs, keeping loadout_events from the old file if it can be read. Add a test with a garbage file.
- Already known: none
- Skeptic: **confirmed** (risky, 450k): App.xaml.cs:93-99: any exception from new PathfinderStore calls Shutdown() before StartUpdater at :107, so a database that can't be opened blocks the update that would fix it. Two caveats: SetupRead.Classify is not on this path, so its missing codes 11 and 26 are beside the point, and a corrupt file is rare. The fix touches update delivery and stored data.

**io-data-3** (fragility, risky, 400k): The stored format is the engine's own classes: the checkpoint holds all of EngineState, and the visits.json column holds the whole Visit
- Where: src/EqlPathfinder.Engine/Storage/PathfinderStore.cs:14 (Checkpoint.State), :101 (JsonSerializer.Serialize(v)), :28 (default options, no pinned names)
- Evidence: Visit and EngineState are saved under their C# property names. Fight pins short names with [JsonPropertyName] (Fight.cs:7-66); Visit and EngineState pin nothing. Since history-kept (Checkpoint.KeptFrom), rows whose log lines are gone are never re-read, so old JSON must keep loading with whatever the classes look like now.
- Consequence: Renaming or retyping a Visit or EngineState property during a refactor silently empties that field in a player's kept history, because System.Text.Json ignores unknown members. A type change throws in LoadCheckpoint instead. Nothing fails in the tests, because every test writes and reads with the same build.
- Fix: Pin the stored names on Visit and EngineState with [JsonPropertyName], or save through storage DTOs. Check in old checkpoint and visit JSON as fixtures, with a test that they load with every field filled.
- Already known: debt.md:34 (RereadGuardTests only hashes the serialized EngineState). This adds kept history, which is never re-read, and renames that drop fields silently.
- Skeptic: **confirmed** (risky, 400k): PathfinderStore.cs:28 uses default JsonSerializerOptions. Checkpoint.State is EngineState (:14), and no JsonPropertyName appears in the Engine outside Fight.cs. KeptFrom (:19) means kept rows are never re-read. So renaming a property silently drops the old value, and no same-build round-trip test catches it.

**io-data-4** (design, risky, 450k): Share sync deletes data on the server, and that logic lives untested in the WPF class
- Where: src/EqlPathfinder.App/Sharing.cs:279-335 (SyncAsync), :186-218 (Run backoff)
- Evidence: Several rules live in the App class with no unit tests: the ledger diff (todo by id and hash), saving the ledger after each batch, withdrawing only when read.Settled, swallowing transient errors and not_found during withdrawal, and the retry-after and 5-minute backoff. ShareClient is 15% covered and its async send 0%. The engine has ShareUnits, but the order that guards against deleting what should stay is here.
- Consequence: A change to unit ids or hashes (a schema bump 're-sends every unit'), or to the order of upload and withdraw, can withdraw a player's shared crawls from the server or re-upload in a loop, and only a live self-test would show it.
- Fix: Move the sync loop into an engine ShareSync that takes a ShareClient (over a fake HttpMessageHandler) and a ledger interface. Tests: a failed batch keeps the ledger as it was, an unsettled read never withdraws, 429 waits for RetryAfter.
- Already known: none
- Skeptic: not checked (a design finding)

**io-data-5** (fragility, standard, 350k): CommunityView.Without undoes the job's weighting with its own formula, and lists every metric by hand
- Where: src/EqlPathfinder.Engine/Community/CommunityData.cs:126-200 (Without, Weight at :129); :54-75 (Joined); CommunityBuilder.cs:598 (CappedWeights)
- Evidence: Weight() assumes your weight is min(MaxShare, myCrawls/crawls). CappedWeights renormalises after capping, so that is only right when no one else is capped. Each of the 16 array metrics is copied by hand in Joined.Both, the constructor and three loops in Without.
- Consequence: Changing the job's weighting (MaxShare, a median, a trimmed mean) or adding a metric leaves 'your play left out' wrong with no failing test. A metric missed in Without keeps your own play counted twice in the blend.
- Fix: Give the job's per-cell aggregation one owner (CommunityBuilder) with Combine and Remove(me). Add a property test that Without(mine) equals the numbers built from everyone except you, over random fixtures.
- Already known: debt.md:236 covers a second PartyShare formula in CommunityBuilder. This is a different duplicate: the inverse of the weighting.
- Skeptic: **confirmed** (standard, 300k): CommunityData.cs:129: Weight uses min(MaxShare, myCrawls/crawls). CappedWeights (CommunityBuilder.cs:598-612) water-fills: it caps the large players and divides the rest by free/(1-k*s), so an uncapped player's weight is not myCrawls/crawls once someone else is capped. The metric lists copied by hand are real duplication. The numeric error appears only when another player is capped.

**io-data-6** (fragility, standard, 300k): LineParser mixes classifying lines with charm and pet state, and its order-dependent branches can swallow a new format
- Where: src/EqlPathfinder.Engine/Parsing/LineParser.cs:144-227 (ParseLine); Combat/FightMeterService.cs:87,107
- Evidence: The chat guard (:163) and the catch-all for 'Your ' lines (:183-190) return null before later branches run. CombatParser runs only when LineParser returns null (FightMeterService:107). Charm and pet state (_c, _pets) live inside the parser. The tracker and the meter each run their own instance from separate checkpoints.
- Consequence: A new 'Your …' or ', ' line added below those branches never fires, and nothing reports it, because UnknownShapes counts only unmatched shapes. Charm fixes must be made twice, and the tracker and the meter can disagree about the same pet.
- Fix: Extract a CharmTracker out of the parser so ParseLine only classifies. Add a test that every sample in docs/log-formats.md produces its event through Parse plus CombatParser.
- Already known: debt.md:178 covers NormalizeMob vs IsPetTarget. This adds the structure behind it.
- Skeptic: **confirmed** (standard, 300k): LineParser.cs:163-178 returns null for every line containing ", '". :182-189 returns null for every 'Your ' line after the charm check, so any branch placed below them never runs. FightMeterService.cs:107 falls back to CombatParser only on null. Charm state (_c, _pets) lives in the parser instance. This is a real trap for the next format someone adds.

**io-data-7** (fragility, small, 80k): FightStore.Relabel takes a different lock from the rest of the class, and the two stores have different locking contracts
- Where: src/EqlPathfinder.Engine/Combat/FightStore.cs:178 (Relabel) vs :47-163; Storage/PathfinderStore.cs (no lock; callers use TrackerService._storeLock)
- Evidence: Relabel uses `lock (_db)` and opens a transaction. Every other member uses `lock (_lock)`. FightMeterService.Store exposes the store publicly (:74). PathfinderStore relies on its callers to lock.
- Consequence: Today only the meter thread touches fights.db. The first page or CLI read (LookBack, InPlace) on another thread during a Relabel runs a command on a connection with a pending transaction and throws InvalidOperationException. A new PathfinderStore caller that forgets _storeLock corrupts the connection's state.
- Fix: Use lock (_lock) in Relabel. Pick one contract: either each store locks inside, or it is documented as single-owner and its Store property is not exposed.
- Already known: none
- Skeptic: **overstated** (small, 80k): FightStore.cs:178 locks _db while every other member locks _lock (lines 47-163), and Store is public (FightMeterService.cs:74). But Relabel is called only from the meter (:45, :143). The App never touches meter.Store, and the CLI is single-threaded, so the failure needs a new caller on another thread. The fix is a one-line lock change plus a note.

**io-data-8** (fragility, small, 120k): Privacy of the share payload is checked by one substring test, not by its shape
- Where: tests/EqlPathfinder.Engine.Tests/ShareTests.cs:184-189; src/EqlPathfinder.Engine/Sharing/SharePayload.cs:35-62
- Evidence: The guard is DoesNotContain("Venun"/"12:0") on one fixture. The payload carries free-text keys and values taken from log text: SharedDamage.ByAbility, Casts, SharedReincarnation.Name, Zone. Nothing stops a later field from being a DateTime or a name.
- Consequence: A new SharedCrawl field holding a time or a pet's name, or a change to ability keys (for example a pet's name as its ability), passes this test whenever the fixture doesn't contain the exact string checked. Names or clock times would then leave the PC, against site/privacy.html.
- Fix: Add a reflection test over the SharePayload and UsagePayload types: no DateTime, DateTimeOffset or TimeSpan members, and string fields only from an allow-list. Also add a scrubbed real-log fixture whose character, group and pet names are asserted absent.
- Already known: none
- Skeptic: **confirmed** (small, 120k): ShareTests.cs:184-189 checks privacy only with DoesNotContain("Venun"/"12:0"/...) on one fixture, so nothing checks the payload's shape. A new time or name field would pass. A reflection check that the payload has no DateTime or TimeSpan members is cheap. A string allow-list is harder, because ability names are legitimately free text. The change is a test only.


### Screenshot tool and CLI

The CLI is a sound base where it matters: the community job (Program.cs:134-167) and the numbers check's `import --dump-history` (Program.cs:299-335) are thin wrappers around engine members (CommunityJob, TrackerService.History). DevSnapshots is weak. Run is one sequential script of about 1,350 lines. In it, 307 ExecuteScriptAsync calls and about 150 hand-written `data.x = ...` assignments create each screen's state by patching what the engine sent, and all of them share one mutable page. That is why nearly every visible change edits this file and why it appears in so many fix commits. The biggest risk is that a shot shows a state the app cannot reach while a review takes it as proof. Nothing ties those patched fields back to what the engine produces.

- **S 1/5.** DevSnapshots.cs:357 Run renders the overlays, the title bar, the splash, the campaign solver demos (494-576), the Ask answers (624-635), the Upgrades demo (637-652), it rewrites index.html (656-664), and then runs every page shot in one method.
- **O 1/5.** DevSnapshots.cs:707-1100: adding a shot means inserting more script into the middle of Run. There is no shot list to add an entry to, so every visible feature edits this method.
- **L 3/5.** n/a. The only subclass is PreviewClock : TimeProvider (DevSnapshots.cs:351), and it substitutes correctly. CollectSink : ITrackerSink (Program.cs:555) also does.
- **I 3/5.** n/a, few interfaces here. ITrackerSink (Program.cs:555) is small and fully used.
- **D 2/5.** DevSnapshots.cs:369/377-383 reads the developer's real logs folder and the live community file over the network directly. The renders cannot be given a fixture, so their output depends on the machine and the hour.

**tooling-1** (fragility, standard, 350k): Shot states are hand-made patches of page data that nothing checks against the engine's output
- Where: src/EqlPathfinder.App/DevSnapshots.cs:1072-1095 (rsShort), :807, :737, :1403
- Evidence: rsShort rewrites about 10 engine-owned fields to fake a route that reaches level 25: journeys.at(-1).etaTo, homeNow.level, journeyRaces.now.now.level, reinc.now.reachesTo/strip/first. Line 807 rewrites reachesTo/hours/words for every route choice. The file has 307 ExecuteScriptAsync calls and about 150 `data.* =` assignments.
- Consequence: Renaming a page-data field, or adding a field the engine derives from another, leaves the patch writing to a property nobody reads. Or the patch skips the new field. Either way the PNG shows a mix the engine would never send, and the shot is still accepted as the 'Done when' proof. Debt lines 73, 189, 197 and 203 are four cases of exactly this.
- Fix: Build each state with the engine from made-up inputs (a fixture store or plan passed to PageData.Build, as tests' PageHarness does). Where a patch stays, the harness checks that every patched path already exists in what the engine sent, and fails otherwise.
- Already known: queue.md row 28 devsnapshots-from-data and debt.md 73/189/197/203 list individual shots. This adds the cause they share (no link between patched paths and the engine's page data), the scale (about 150 patches), and a cheap guard: patched paths must exist.
- Skeptic: **confirmed** (standard, 350k): DevSnapshots.cs:1073-1080 (rsShort) and :807 do hand-assign about 10 engine-owned fields with Object.assign, which creates any missing property silently. So a renamed field gives a quiet stale patch, not an error. The cause is already tracked as queue row 28; what's new is the existence guard, and it pairs naturally with tooling-2.

**tooling-2** (fragility, standard, 250k): Every page shot runs in one shared, mutable page, so each shot depends on the shots before it
- Where: src/EqlPathfinder.App/DevSnapshots.cs:674-1400 (CaptureWeb callback in Run)
- Evidence: State is saved and restored by hand: window.rsSaved at :1072/:1094, Window.Width at :761-766 and :768-775, routeDraft/routePrev/routeNote reset at the start of each script (:740, :783, :803), and data.settings.beta/routes switched at :810-813 and never reset in one place.
- Consequence: A shot inserted in the middle inherits whatever the previous script left behind: a flag, a width, a patched route. It then renders a different screen with no error. The beta-flag leak in debt.md 160 is one instance, and any new feature's shot can repeat it.
- Fix: Declare shots as data, e.g. `record Shot(string Name, string Page, string Setup, int? Width)`. A loop resets the page before each one by re-posting previewMessages (or reloading preview.html), then runs Setup and captures.
- Already known: debt.md 160 covers only the beta flag. This finding is the general cause, with a fix that removes the whole class.
- Skeptic: **confirmed** (standard, 250k): :810 sets data.settings.beta = true and nothing resets it. :1074/:1097 save and restore state by hand through window.rsSaved, and :761-775 swap Window.Width by hand. Every shot inherits what the shot before it left behind. This is the same DevSnapshots rewrite as tooling-1 and should be one branch, not two.

**tooling-3** (bug, small, 80k): `status --share-test` uploads the player's real history to the production API by default
- Where: src/EqlPathfinder.Cli/Program.cs:351-387 (import/status --share-test)
- Evidence: It registers a throwaway key against `Opt("--api") ?? ShareProtocol.DefaultApi` (production), uploads every unit of the real SharePayload, and relies on a finally block calling DeleteEverythingAsync.
- Consequence: If the run is killed with Ctrl+C or a crash, or the delete call fails, the developer's full history stays on the production server under a second player. Every 30 minutes the community job then counts that history as a separate player, which breaks the MinPlayers/MaxShare protection meant to stop one person standing for two. It also sends real data to production from a dev command.
- Fix: Make --api required for --share-test (or default to staging), and refuse the production URL unless --prod is given. Apply the same default to share-smoke, which uploads only made-up units.
- Already known: none
- Skeptic: **overstated** (small, 80k): Program.cs:363 does default to ShareProtocol.DefaultApi, and the delete runs only in the finally block at :382-386. Ctrl+C kills the process without running it, and a failed delete also leaves rows behind, so an orphaned duplicate can happen. But this is a deliberate developer command run on a --db copy. The payload is the same anonymized SharePayload the app already shares, not new private data. The impact is a possible one-off duplicate player in the pool, not a routine leak.

**tooling-4** (fragility, small, 80k): The CLI `crawls` table computes its own Lv/h and T5/h instead of the engine's rate
- Where: src/EqlPathfinder.Cli/Program.cs:465-478 (PrintCrawls)
- Evidence: It computes `v.LevelsGained / activeH` and `t5 / activeH`, with activeH = (min - idle)/60, max(1e-6). The engine's rule is Rates.PerHour(levels, minutes, finished, kills), which has the MinKills/unfinished gate (Journeys.cs:19, Leveling.cs:23).
- Consequence: Specs cite `pathfinder crawls` as the source for numbers checks (reward-xp-findings.md:78, visit-loadout-swap.md:27). When the engine's rate rule changes (a gate, an at-cap rule, chest XP), the CLI keeps printing the old figure, and a check against it can agree or disagree for the wrong reason.
- Fix: Print the History row as the page gets it (svc.History, already used by --dump-history), or call Rates.PerHour, so the CLI has no rate formula of its own.
- Already known: none. debt.md 101/143 cover the CLI calling Campaign/Journeys solvers directly, not its rate formula.
- Skeptic: **overstated** (small, 80k): Program.cs:467/476 divide by (min-idle)/60, which is the same arithmetic as Rates.PerHour(x, activeMinutes) at Rates.cs:25. The only difference is the Has(finished, kills) gate at :28, and leaving it out looks deliberate: this is a raw developer table that also lists open visits. I found only chestless-crawls.md citing `pathfinder crawls`, not the two spec lines the finding names, and numbers-check recomputes independently on purpose. The drift risk is minor.

**tooling-5** (design, small, 100k): The CLI is one Main made of early-return if blocks, and it falls through to a full log parse by default
- Where: src/EqlPathfinder.Cli/Program.cs:14-23, 25-389, 410-452
- Evidence: Seven commands are `if (cmd == ...) { ...; return; }` blocks. Anything else, including a misspelled command, falls through to parsing every log and printing crawls (default: PrintCrawls). Global --from parsing at :22 special-cases `upgrade`.
- Consequence: This is low risk for the NAS job, whose branch is thin and always returns. A new command that misses one `return`, or a typo in a script's command name, silently runs the default parse of the real logs and exits 0, which a scheduled job would read as success.
- Fix: Use a dictionary from command name to a static method, one file per command, and send unknown commands to usage with exit code 1. Keep `community` and `import/status` as the first two to move.
- Already known: none
- Skeptic: not checked (a design finding)

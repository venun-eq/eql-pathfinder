# Where you are is one answer: the relevel, its level, the hours to go and what's next

**Why:** The relevel you are on, its level, its hours to go and the overlay's Next are each worked out where a page needs them: the hours were laid over the journeys in two places (`WithHomesTimeToGo`) and Campaign's dev render read the raw ones; the overlay's Next kept its own cache key that never saw a community file arrive, so it stayed on the old route until a crawl; Home's page and the overlay read two copies of the saved route; and on the beta a relevel with no crawl yet showed "Next:" from Ask's chain while the overlay showed the route answer's stops. After: one `NowAnswer` is built once and Home, Campaign and the overlay read it.
**Players:** everyone on the routes beta with a relevel open (the overlay's Next, Home's Up next). Off the beta only Ask's start moves: on a relevel not played yet it starts at the relevel's level, not the level left in the loadout.

## What the player sees
On the beta, a relevel with no crawl yet: Up next's "Next: X until N, then Y." names the route's own first stops (the ones Ask's route and the overlay name, a token run marked ◆), where it said Ask's separate chain. The card says "≈ H h to 50 on your route" under the level, from the route answer. Ask's ribbon (a second route drawn from Ask's chain) is not drawn there: the route answer's strip takes its place (dashed, with the "you are here" marker and the level ticks), captioned "dashed = your route ahead · ◆ counts toward your next reinc token", and the dim line under it says "Your route: <name> · Change →" from the route answer, not Ask's "Counting motes" chain. Up next's first step reads "<level> → 50 in ≈ <hours> active hours on your route". The level on the card, the hours, the strip's first stop and Next all start at one level: the relevel's own (HomeState's, engineering rule 12), never the 42 left in the loadout from before reincarnating. In the dev render the card shows the answer exactly as the engine sends it.

## Done when
- [x] Home's page, the journeys Campaign reads and the overlay say one relevel, level, hours to go and first Next stop for one state - `NowAnswerTests.HomeCampaignAndTheOverlayReadOneAnswer`
- [x] A community file arriving between crawls moves the overlay's Next - `NowAnswerTests.ACommunityFileMovesTheOverlaysNext`
- [x] A relevel with no crawl yet on the beta reads the route answer's strip (Ask's first stop), with no bandHome - `NowAnswerTests.ARelevelWithNoCrawlReadsTheRouteAnswer`
- [x] The route starts where the character is when the curve is at the cap and the character is not - `NowAnswerTests.ARouteStartsBelowTheCapWhereTheCharacterIs`
- [x] `Journey` keeps the model's hours; `WithHomesTimeToGo` is gone; `MainWindow.Refresh` passes the overlay's saved route - the first test, and the code
- [x] The beta's Up next card with no crawl - seen in `main-home-now-answer.png` (a new shot in DevSnapshots); the overlay leveling is `overlay-leveling-standard.png`, unchanged in look

## Edge cases
- A route with no stops left: the model's hours stay (`Hours` null). Off the beta: no route in the answer, Home's Ask answer stands.
- A relevel on with no crawl yet has no journey: `NowAnswer.Level` is HomeState's relevel level, `JourneyIndex` stays null, and `LevelNow()` (Ask's and the route's start) reads the same.
- Several open relevels: the one HomeState picks is on (`JourneyIndex`); parked ones keep the model's hours.
- A relevel curve at the cap while the character is below it: the route starts at the character's level, not 1. At the cap: 1, as before.
- The 30 s journeys rebuild does not rebuild the answer: its key is the journeys' key, the route's key and its cells' revision.

## Not doing
- `RouteInputs`' and the saved route's shape (routes-explore adds fields). A "try" stop goes in `NowAnswer` beside `Next`.
- Off the beta, Ask.Chain stays Home's answer. On the beta Ask.Chain still runs for the farm card and the other pages that read `home`.
- Page code in page-answers' and even-and-durations' lines.

## Where
- `Analysis/NowAnswer.cs`: `NowAnswer`, `NowInputs`, `NowAnswers.Of`, `RouteLevel`
- `Live/TrackerService.Route.cs`: `NowFor`, `RouteLevel`, `NowPage`; `Snapshots.cs`: the overlay; `Queries.cs`: `ReincarnationData`
- `App/MainWindow.xaml.cs`, `App.xaml.cs` (`SavedRoute`), `DevSnapshots.cs`; `web/js/core.js` `suggestedRoute`, `home.js` `levelingHero`

## Reviews
- designer: Next read as the parked relevel's, Ask's ribbon drawn beside the route answer, the dim line said Ask's chain, Up next had no route hours, ◆ unexplained; second look: the strip, caption, card hours and Up next now start at 42 on one route, and the doubled "≈ 3.7 h active hours" is fixed (home.js). Still open: the ◆ stop is too narrow for its label, so the caption explains a mark not on screen (askSegs: draw "◆" alone when the label won't fit); "Your route: your saved choice" never names the route (NowPage sends no name: send RouteAnswer.Name, read it like routeLine's t.name). Fixed: LevelOn is the one rule, tested on 1 vs 42; ◆ drawn on a narrow stop; the route named; the off-beta Ask start said.
- architect: the answer didn't cover a relevel on with no crawl or journey, so the card's level and the route's start had two sources (must fix); second review: Of, NowPage, the card and Up next now read HomeState's level, but must fix: the relevel branch of LevelNow (the route's and Ask's start) is a second copy of Of's rule and no test fails if it is reverted (share one NowAnswers function and test it with a level unlike the character's); should fix: Ask's start also moves off the beta, which the spec's Players line and the release note don't say. Fixed: LevelOn is the one rule, tested on 1 vs 42; ◆ drawn on a narrow stop; the route named; the off-beta Ask start said.

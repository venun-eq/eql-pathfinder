# A relevel's route keeps its own try and its own Fastest from here

Built 11-29: qa's spec and failing tests, the architect's decisions D1-D8, the engineer's build, from the routes-audit draft (11-26). Risky: it changes what settings.json
holds for "Fastest from here" (`RoutePrefs.FastestFor`). Beta: routes.

**Why:** Three things a route promises "for this relevel" belong to whichever loadout played last, or change once
the relevel has its first crawl:
1. **The try moves after your first crawl.** Up next and Ask show "a try: Kedge Keep D1 at 40–41" the moment you
   reincarnate. After your first crawl the try is drawn again and can be another place. routes-explore promised
   "the same for the same relevel".
2. **Another loadout's crawl counts as this relevel's try.** You're releveling RNG/ENC/BST, swap to your parked
   MNK/DRU/SHM relevel, play Kedge Keep D1 (a place you've been once) and swap back. RNG/ENC/BST's route now
   holds "a try: Kedge Keep D1 40–41" it never drew, and won't draw its own.
3. **Fastest from here is lost when you swap.** You pick it on one relevel, swap, and pick it on the other. Back
   on the first, its route is your saved choice again, with nothing to say so.

**Players:** the regular who rotates trios and swaps between open relevels (the cheapest path parks relevels), and
for (1) everyone on the beta who reincarnates. New, log just turned on: no relevel, so nothing changes.

```text
Before (RNG/ENC/BST, after swapping to MNK/DRU/SHM for one Kedge crawl and back):
  Up next  Guk D2 36–40 · Kedge Keep D1 40–41  a try: 1 visit so far (your visits)   <- MNK/DRU/SHM's crawl
After:
  Up next  Guk D2 36–40 · Guk D2 40–44 ...   (its own try, or none, as drawn when it began)
```

## Cause
- `TrackerService.TryStateFor`: the crawls it reads are every crawl since the relevel's first visit, of any trio.
- `RouteInputsFor`: `TrySeed = FastestFromHere() ?? ""`, and that key (`Journeys.RelevelKey`, `TrioKey@Start`) needs
  a journey, which exists only after the first crawl, so the seed is `""` until then.
- `RoutePrefs.FastestFor` holds one relevel key; `FastestFrom` replaces it.

## Done when
- [x] Back on a relevel after another loadout played a place once, that crawl is not this relevel's try - `AnotherLoadoutsCrawlIsNotThisRelevelsTry` (today: TryHeld is MNK/DRU/SHM's Kedge Keep D1 40–41)
- [x] The try's seed, and the key Fastest from here is saved against, are the same before and after the first crawl - `TheTrysSeedIsTheSameBeforeAndAfterTheFirstCrawl` (today: `""` before)
- [x] Fastest from here picked on A, then on B: back on A it still holds - `FastestFromHereStaysWithEachRelevel` (today: B's pick replaced A's)
- [x] The click writes every open relevel's pick and drops a finished one's, and what it wrote reads back - `SavingFastestFromHereKeepsTheOpenRelevelsAndDropsFinishedOnes` (today: only A's key is written)
- [x] A settings.json from before this change (one `FastestFor` string, the old key) still holds for that relevel - `AFastestFromHereSavedBeforeThisVersionStillHolds` (a guard: passes today, seen failing with the key moved to the reincarnation)
- [x] An app from before this change still reads what this one writes - `AnOlderAppStillReadsTheSavedRoutes` (a guard: passes today, seen failing when `FastestFor` is written as a list)

All in `RoutesAuditTests`. `FastestFromHereToSave` is a stub (today's behaviour) the engineer fills; the window's
`SetFastestFromHere` calls it in place of `RoutePrefs.FastestFrom`, so which keys are kept is the engine's decision.

## Edge cases
- **Old versions, reading in:** a saved `FastestFor` string reads as that one relevel's pick. Its key is the old
  form (`TrioKey@` the first crawl's start), so the open relevel answers to its old form too, or the pick lapses
  for one relevel on the beta if the architect says so (the guard test then goes, in a commit that says why).
- **Old versions, reading out:** settings.json is read whole (`AppSettings.Load`): a property that changes type
  makes an older app's whole file unreadable, and it starts a new copy. So `FastestFor` keeps its meaning (one string,
  or none) and the list is a new property beside it. Name it for what off-route-both-ways adds next: one entry per
  relevel, its key and the choice it follows from there (Fastest here; that row adds Most motes and the level).
- **Nothing yet / a state the app never builds:** a reincarnation with no /who yet has no relevel on, so no key and
  nothing saved (as today). A reincarnation with a /who and no crawl has a key (from `HomeState`'s relevel on, which
  has `TrioKey` and `Reincarnated` without a journey): the test builds it from reincarnation lines, no visits.
- **Same name, different thing:** two relevels of one trio (one finished, one open) are told apart by the
  reincarnation's time. A rotation's journeys share one reincarnation and differ by trio, so each keeps its own.
- **Starting and stopping:** the try's state stays from facts, so a restart reads the same (existing guards).
- **A new saved choice** (Use this route, Settings): ends Fastest from here, as today. Recommended: every
  relevel's, since the player chose again (a question for the user, below in the report).
- **Too much:** the list holds only open relevels when written, and `RoutePrefs.Check` bounds it (a few entries,
  each key 1 to 80 characters), so a hand-edited file can't grow it.
- **Something leaving the PC:** the keys hold clock times. They stay in settings.json, never in a route code, the
  page data or anything sent.

## Not doing
- off-route-both-ways' behaviour (Most motes from here, the level, "this relevel only" on the pages): only the saved
  shape is named so it can carry it.
- Reading a parked relevel's try for display: the route is the relevel on's, as today.

## Where
- `src/EqlPathfinder.Engine/Live/TrackerService.Route.cs`: `TryStateFor` (the crawls of the journey's own trio, or
  its `CrawlIds`), `RouteInputsFor` (`TrySeed`, `here`), `FastestFromHere` (from `RelevelOn`), `FastestFromHereToSave`
- `src/EqlPathfinder.Engine/Analysis/Journeys.cs`: `RelevelKey` (`TrioKey@Reincarnated`, per rotation-relevels D6)
- `src/EqlPathfinder.Engine/Analysis/RouteShape.cs`: `RoutePrefs` (the list, `FastestFrom`, `ToSave`, `Check`)
- `src/EqlPathfinder.App/App.Settings.cs`: `SetFastestFromHere`

**Tier:** risky (stored), est. 300k. **Waits for:** nothing. **Holds 1.0:** yes, for (1) and (2).

## Decisions
The architect, 11-29. What changes is one character's entry in settings.json: no table, no re-read
(`reread: false`), `job: false`, nothing new sent, no server or infrastructure.

**D1. The key is `TrioKey@Reincarnated`, read from the relevel on.** `Journeys.RelevelKey` takes a trio key and a
time (`yyyyMMddTHHmmss`, as today), and the journey's overload passes `j.Reincarnated`. `FastestFromHere()` and
`TrySeed` read `RelevelOn(journeys)`: HomeState's pick, the one `LevelNow` and `NowFor` read (rule 12), so a relevel
with no crawl has its key and no second rule says which relevel is on. No relevel on: no key and seed `""`, as today.
- **An unplayed relevel holds the time its journey will** (rotation-relevels D6 left this line here). Today
  `Relevels.Of` gives an unplayed row the race line's second (`e.At`) and a journey gets the latest class time of
  its burst (`Journeys.StartOf`), so the key would move a second at the first crawl. The unplayed row takes the
  burst's time from the lines `StartOf` ends with, as one function internal to `Journeys`. `EventAt` stays the race
  line's: Campaign matches runs by it.
- **The seed test's log needs its race line.** `Log.Reinc` writes class lines only, and an unplayed relevel exists
  only for a race line with its three classes (`Campaign.Events`; NowAnswerTests' unplayed relevel writes one). So
  `TheTrysSeedIsTheSameBeforeAndAfterTheFirstCrawl` can't pass from the relevel on as written (read, not run). Its
  `Start()` adds `Race Reincarnation: Ogre` (the /who's race, or HomeState doesn't pick the relevel) one second
  before the class lines, so the test also fails on the race line's second. The test keeps its meaning, and the
  game always writes the four lines (the user, 11-29). A key with no relevel on, to spare that edit, would be a
  second "relevel on".
- Known limit, read and not run: a rotation's loadout whose trio isn't the event's three has no relevel on before
  its first crawl (HomeState's rule), so its seed is `""` until then. Not this branch's.

**D2. An old saved key keeps holding.** `FastestFor` is in force when it equals the relevel on's key or its old form
(`TrioKey@` its journey's `Start`; an older app could save only after a first crawl). Letting it lapse would change
a chosen route with the update and say nothing, which is fault 3. The old form is one small function in `Journeys`,
with a comment that it goes when the beta's switch does.
- The try's seed does move for a relevel open at the update (it was `""` or the old key). Accepted, on the beta,
  once for each open relevel: a try shown ahead may be drawn again, and a held try may show to its crawl's end
  and not the draw's (`TryOf` with no `rangeEnd`). A played try stays played. The release note says so.

**D3. The list is `RoutePrefs.FromHere`: `List<RouteFromHere>`, `RouteFromHere(string Relevel, string Choice)`.**
In settings.json: `"FromHere": [{ "Relevel": "BST/ENC/RNG@20261125T093000", "Choice": "fastest" }]`. One entry for
each relevel; a second for the same key replaces the first. off-route-both-ways adds Most motes as another `Choice`
and the level as a new property on the record: a property added reads both ways.
- `FastestFor` stays `string?` and is read only. What the window saves writes it null. Writing both would be two
  sources for one fact, and an older app can't match the new key anyway.
- One function on `RoutePrefs` answers "the choice this relevel follows from here" from a key and its old form (the
  list, then `FastestFor`). `RouteInputsFor` is its only caller, so nothing else compares keys. This branch puts
  only `fastest` in force. Another word is kept as written and reads as the saved choice.
- `RoutePrefs.FastestFrom(old, key, cap)` stays pure: it adds or replaces that key's entry, in a new list (the
  tracker thread reads the saved entry, so no list is edited), and leaves the rest.
- `TrackerService.FastestFromHereToSave(saved)` is what the window saves. Null with no relevel on. Else: the entries
  whose key is an open relevel's (Home's `Now` and `Parked`, from the one `HomeState.Of`), a `FastestFor` that is an
  open relevel's in either form rewritten as that relevel's entry, the relevel on's entry, and `FastestFor` null,
  all through `Check`.
- `ToSave` (Use this route, Settings, the tour) clears the list and `FastestFor`: the lead's default, which the
  user can overturn. It is also what stops a page setting an entry, since `route` deserializes a whole `RoutePrefs`.
- `Check`: at most `MaxFromHere` = 16 entries (open relevels are a handful, parked ones and a rotation's four; 16
  keeps a hand-edited file small), each `Relevel` 1 to 80 characters and `Choice` 1 to 20. Over any of them the
  save is refused, as with pins.
- `RouteAnswerTests.OnlyTheClickSavesFastestFromHere` asserts `click.FastestFor`: that line moves to the list's
  entry, with the same meaning (only the click saves a relevel's pick). `FastestForNeedsOneToEightyCharacters` stays.

**D4. The try's crawls are this journey's, by the rule that's there.** `LevelingSegment` has no visit id, so
`CrawlIds` can't pick segments. `TrackerService.Band.cs` has the rule already (`Mine`: the segment's trio key is the
journey's, and it starts at or after `Reincarnated` less 30 s). It becomes one function that `BandHomeFor` and
`TryStateFor` both call (rule 8). The cells "before" stay as of the journey's `Start`.

**D5. Who else reads it.**
- An older app (a hand-installed older build; an isolated copy has its own settings.json): reads the file whole and
  ignores `FromHere`, so every other setting is kept. It follows the saved choice, and its next save drops the list
  (docs/debt.md: `AppSettings` has no `[JsonExtensionData]`, accepted there). `AnOlderAppStillReadsTheSavedRoutes`
  holds the read.
- The overlay reads `TrackerOptions.Route`, the same entry the window saves. The server, the NAS job, shares and
  usage counts never see `RoutePrefs`.
- Privacy: a key holds a clock time, now the reincarnation's second where it was the first crawl's. It stays in
  settings.json and in `RouteInputs.TrySeed`. `RoutePage` and `RouteCode` carry neither it nor `FromHere`: the page
  gets `fastestFromHere`, a yes or no, as today. `site/privacy.html` is unchanged.

**D6. Two things at once.** `SetFastestFromHere` reads `_settings.RoutesFor(who)` on the window's thread before the
query and passes the entry in: the dictionary is the window's, and the tracker thread gets the entry, which is never
edited. A choice saved in the query's few milliseconds loses to the click, as today.

**D7. Limits, and taking it back.** D3 bounds the list and each click prunes it, so nothing grows with play. To
undo: a build that stops reading `FromHere` follows everyone's saved choice, with no data to repair. So these are
the architect's to take.

**D8. The gate.** `Test-NeedsDecision` names none of the files that hold what settings.json stores, so `ready`
didn't ask for this section, and it should have. docs/debt.md has the line (11-19), now with `RouteShape.cs` and
`Journeys.RelevelKey`. The gate isn't changed in this branch.

## Reviews
- qa: spec and failing tests; found settings.json is read whole, so `FastestFor` stays a string and the list goes beside it. Asked whether a new saved choice ends Fastest from here on every relevel or the one you're on; the lead took every relevel, as today, for the user to overturn.
- architect (decide, Fable): D1-D8 (key `TrioKey@Reincarnated` from HomeState's relevel on, `RoutePrefs.FromHere`, old key read once); the gate gap for settings.json's route keys extended in docs/debt.md.
- architect: one must fix, done by the lead: `FastestFromHereIsTheRelevelYouAreOn` lost its check of where the saved key comes from; it now asserts HomeState's relevel on gives the Troll's key. Should fix, done: `AnOldSavedPickOnAParkedRelevelMovesIntoTheList` proves an old `FastestFor` on a parked relevel moves into the list on the first click.

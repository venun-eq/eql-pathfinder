# Visits says how each zone was played

**Built 12-01 (engineer), from the designer's draft of 11-30.** From [visit-kinds](visit-kinds.md), the user's answer 3: "Instance" until the log says
completed.

**Why:** History → Visits' buttons say how a row is judged: Leveling, Farming, Grouped, Raids, Not judged. A respawning
instance reads "Farming" because it ended without "completed", and so does a crawl left early; nothing on the page says
which was a crawl, an instance or the open world. After: the buttons and a Way column say how the zone was played, and
how a row is judged moves into its Verdict cell.
**Players:** players who farm respawning instances; the regular, who filters a long History; new, log just turned on,
who sees one or two rows and needs them named.

```text
TODAY
 [All 1336] [Leveling 94] [Farming 371] [Grouped 70] [Raids 467] [Not judged 334]
 Start          Time    Zone       Levels ...  Verdict          ...  Done
 Nov 29, 20:43  42 min  Hate D0    47→49  ...  on pace          ...   ✓
 Nov 28, 22:10  1.5 h   Sebilis D3 50     ...  12 T5/h · slow   ...
AFTER (counts made up)
 [All 1402] [Crawls 500] [Instances 499] [Open world 66] [Raids 467]
 Start          Time    Zone        Way          Levels ...  Verdict                   ...
 Nov 29, 21:25  24 min  Hate        Open world   49→50  ...  Leveling · no usual yet
 Nov 29, 20:43  42 min  Hate D0     Crawl ✓      47→49  ...  Leveling · on pace
 Nov 28, 22:10  1.5 h   Sebilis D3  Instance     50     ...  Farming · slow
```

## What changes, as the player meets it
- **A Way column after Zone**, one of: "Crawl ✓" (the instance said completed; plain text, green is for verdicts), "Instance", "Open world", "Raid" ("Raid ✓"
  when its boss died, the boss's name on hover). It replaces the Done column, which said the same two things.
- **Way's (i):** "Instance: a respawning instance, or a crawl left before it completed. The log doesn't say which." A
  crawl in progress reads "Instance" until it completes.
- **The buttons are the ways:** All, Crawls, Instances, Open world, Raids, each with its count; a way with no row has no
  button, as today. A saved pick from today's buttons opens on All.
- **The Verdict cell starts with how it was judged:** "Leveling ·", "Farming ·", "Grouped ·", then today's verdict. A row
  in no pace or rate has a dim "not judged", its hover "In no pace or rate."
- The Zone cell drops open-world-visits' "(open world)": Way says it.

## States
- **Nothing yet:** All alone, and the empty table's line as today.
- **The window:** "Open world" is the longest word, ten letters; the column never wraps. At 150% the table scrolls as
  today.

## Done when
- [x] The Way column and the buttons by way with counts (`VisitsPageTests`: `TheWayColumnNamesHowEachZoneWasPlayed`, `TheKindsAreCounted...`; seen in `main-crawls.png`)
- [x] The engine sends `way` on each row (`VisitWays.Of`, `VisitWaysTests`); the page reads it and Way sorts
- [x] The Verdict cell's lead word, and a dim "not judged" (hover "In no pace or rate.") for a row in no pace or rate (`TheVerdictCellStartsWithHowTheRowWasJudged`)
- [x] A saved pick from the old buttons opens on All (the new `visitWay` key starts at All)
- [x] "(open world)" is gone from Zone (`ChoosingAKindShowsOnlyItsVisits`)

## Edge cases
- A raid is "Raid" without a boss kill, "Raid ✓" with it (boss on hover); a raid's Verdict has no lead word.
- An unknown-zone open-world row is "Open world" in Way, "Unknown zone" in Zone.
- Way sorts like the others: the engine's `way` is a field of the row.

## Proposal and size
Standard, 300k with the designer's passes. The engine says each row's way (`VisitWays.Of`: completed, raid,
open world) as `way`, and how it's judged stays its `kind`. Nothing stored or sent changes.
**Waits for:** open-world-visits (the Open world button needs its rows).

## Where
- `src/EqlPathfinder.App/web/js/crawls.js`: `KINDS`, `visitKind`, `COLS` (Done → Way), `paceChips`
- `src/EqlPathfinder.App/web/index.html`: the Visits filter row; Help's text on Visits if it names the buttons

## Reviews
- architect: (12-01) changes asked. Must: the release note's `reread: true` is wrong (no `EngineState.CurrentVersion` raised; `ship.ps1` would tell every player their logs are re-read), make it `false`. Must: `wayOf`/`wayCell` in crawls.js are an "if" about the player's data on the page (rules 4, 14), and with no field the Way header is still `sortable` and marks itself sorted without moving a row (against the edge case). The engine sends `way` beside `kind` (`VisitWays.Of` next to `VisitKinds.Of`, used where `VisitStats` builds the row, with an engine test); the page reads `v.way`, and Way sorts for free. Should: `TheTabIsCalledVisits`'s `"Crawls ("` can't fail; read the tab's own text instead. Should: no row proves "Grouped ·" or a raid's Verdict with no lead word. Sound: the four changed assertions keep their meaning (counts 9 → 10 with the open-world row, Done's tooltip moved into Way's, Not judged's hover now in the Verdict test); the filter, counts and empty chosen button follow the spec; nothing stored or sent.
- architect: second look (12-01, 160e8741): approved. Resolved: `reread: false`; `VisitStats.Way` (from `VisitWays.Of`, raid
  iff `Kind` is raid) is serialized with the row, crawls.js reads `v.way` for the cell, the buttons, their counts and the sort
  (internal keys sort in the order the words read); the tab test reads the tab strip; Lambda Rift proves "Grouped ·" and Delta
  Sanctum a raid's Verdict without a lead word; "not judged" is dim with its hover; Crawl and Raid ticks are plain. Should: the
  page fixture sets `way` by hand with the page's old rule, and the fixture's other rows are real engine output, so no test
  would notice if `way` stopped reaching the page (a renamed or ignored property); assert `like["way"]` is a string before the
  override. Nothing else broke. Done in 35f5cc73.
- designer: (12-01) changes asked (main-crawls.png, a copy of the real database; checked the buttons and their
  counts, Way's words and width, Zone without "(open world)", the Verdict's lead word, the release note, Help). Must:
  a row in no pace or rate shows an empty Verdict, and its hover sits on an empty span that can't be hovered:
  Relevel 13's Kedge Keep D0 rows read blank under the open world's "Leveling", and the "Not judged" button that said
  why is gone. Write a dim "not judged" there, its hover "In no pace or rate." Must: "Crawl ✓" and "Raid ✓" are green,
  but no verdict judges them (rule 21; the Verdict already says "<boss> killed" in green): plain text, the tick is
  enough. Agreed with the architect on `reread: false` and on Way sorting from an engine `way`. Accepted departures:
  the lead word alone where the engine gives no verdict words; the old button tooltips on the lead word. Idea: the
  search matches Way's words ("instance", "crawl"). Not this change: completed D0 crawls at 34–43 in Relevel 13 get
  no verdict at all (engine `Judged()`), and the tiles say "2163 visits shown" beside "2166 of 2166".
  All four fixed in 160e8741 (a dim "not judged" with its hover, plain ticks, `reread: false`, way from the engine);
  the idea is Inbox row visits-search-way, the two finds are in docs/debt.md.

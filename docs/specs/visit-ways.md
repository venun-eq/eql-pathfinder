# Visits says how each zone was played

**Draft, 11-30 (designer).** From [visit-kinds](visit-kinds.md), the user's answer 3: "Instance" until the log says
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
- **A Way column after Zone**, one of: "Crawl ✓" (the instance said completed), "Instance", "Open world", "Raid" ("Raid ✓"
  when its boss died, the boss's name on hover). It replaces the Done column, which said the same two things.
- **Way's (i):** "Instance: a respawning instance, or a crawl left before it completed. The log doesn't say which." A
  crawl in progress reads "Instance" until it completes.
- **The buttons are the ways:** All, Crawls, Instances, Open world, Raids, each with its count; a way with no row has no
  button, as today. A saved pick from today's buttons opens on All.
- **The Verdict cell starts with how it was judged:** "Leveling ·", "Farming ·", "Grouped ·", then today's verdict. A row
  in no pace or rate has an empty cell, its hover "In no pace or rate.", as today's Not judged.
- The Zone cell drops open-world-visits' "(open world)": Way says it.

## States
- **Nothing yet:** All alone, and the empty table's line as today.
- **The window:** "Open world" is the longest word, ten letters; the column never wraps. At 150% the table scrolls as
  today.

## Done when (to grow with the engineer's spec)
- [ ] The Way column and the five buttons with counts - seen in `main-crawls.png`
- [ ] The Verdict cell's lead word, and an empty one for a row not judged - seen in `main-crawls.png`

## Proposal and size
Standard, 300k with the designer's passes. Page only: the way comes from what each row already says (completed, raid,
open world), and how it's judged stays the engine's `kind`. Nothing stored or sent changes.
**Waits for:** open-world-visits (the Open world button needs its rows).

## Where
- `src/EqlPathfinder.App/web/js/crawls.js`: `KINDS`, `visitKind`, `COLS` (Done → Way), `paceChips`
- `src/EqlPathfinder.App/web/index.html`: the Visits filter row; Help's text on Visits if it names the buttons

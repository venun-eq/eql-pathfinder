# Your carries get a trio each, and a trio that keeps two says why

**Why:** Report #25: with five carries (RNG, WIZ, ENC, MAG, NEC), Campaign put RNG with ENC in run 10 while run 12
(ROG / SHM / BER) had no carry at all. Class roles promises "each trio gets a carry, the best ones spread out", and
the plan gave no reason for breaking it. After, each trio to play gets at most one of your carries wherever that costs
no run and no XP to level, and a trio that still has two says, in one line, what splitting them would cost.
**Players:** everyone on the new planner, since Pathfinder's own list has four carries. Worst for the regular with
five or more carries: 15 carry runs in a 16-run plan leave almost no room, so a pair shows up in nearly every plan.

## Picture

Report #25's plan in outline. The rank pips and the XP column are left out; ROG / SHM / BER and RNG / ENC are the
report's, the rest is made up.

```text
Before                                                 After, if a free seating existed
 10    HFL  RNG  ENC  CLR    +20%   Swap… ⋯           10    HFL  RNG  SHM  CLR    +20%   Swap… ⋯
 11    OGR  WIZ  WAR  DRU    +20%   Swap… ⋯           11    OGR  WIZ  WAR  DRU    +20%   Swap… ⋯
 12    TRL  ROG  SHM  BER    +20%   Swap… ⋯           12    TRL  ROG  ENC  BER    +20%   Swap… ⋯
       ^ 10 has two carries, 12 none, no word why            ENC and SHM swap: one carry each, ROG / BER
                                                             kept, each trio still has haste, no line
```

```text
After, if something higher won (the line is new; the row is as it was)
 10    HFL  RNG  ENC  CLR    +20%   Swap… ⋯
       RNG and ENC share this trio: splitting them breaks your combo ROG / BER.
```

The line is the run line's existing note (`.rnote`, under the cells, 12 px muted), so the row's layout doesn't change
and no mock-up is needed.

## What the player sees

### Your runs, when a free seating exists

No trio to play has two of your carries, and nothing is said. A thing that costs nothing says nothing (design.md,
"A line that only says all is well is noise"). The run lines, pips, XP column and Swap… are as they are today.

### Your runs, when a trio keeps two carries

Under that line's cells, in the line's note (`.rnote`, reused: `grid-column: 2 / -1`, 12 px, `--muted`), one sentence:
**"RNG and ENC share this trio: "** then the first thing, in the plan's own order, that every split would break.
Three carries read "RNG, ENC and MAG share this trio: …". The carries are named in the player's order from Class
roles, best first. Plain text, never `.warn` and never a colour (rules 21 and 22): it is a price or a choice, not a
fault. The engine gives every number and name; campaign.js draws the words, as for Your combos' price line.

The reasons, in the order the plan weighs them, and the words (the numbers are made up):

| What splitting them would break | The words after "RNG and ENC share this trio: " |
|---|---|
| There are fewer trios than carry runs | "your carries have 15 runs to play and the plan has 14 trios." |
| A Must or Unlock now combo | "splitting them breaks your combo ROG / BER." |
| A run you pinned | "run 12 is pinned." |
| A run you changed by hand | "you set run 12 by hand." |
| One more run | "splitting them costs +1 run: 17, not 16." |
| More XP to level | "splitting them makes run 11 need +30% XP to level, not +20%." (rule 10: never "XP ×") |
| Your classes done later | "splitting them finishes your classes at run 15, not 14." |
| A Completionist rank later | "splitting them brings Completionist 2 at run 13, not 11." |
| A Prefer combo | "splitting them breaks your combo ROG / BER." |
| What you want first | "splitting them changes the order you set in What you want first." |
| One strong slow per trio (on) | "splitting them puts SHM with ENC (One strong slow per trio, in Class roles)." |
| The survival check | "splitting them leaves run 12 a trio that doesn't hold up at D4." |
| Haste | "splitting them takes haste from run 12, which hits with weapons." |

The table's order is this design's reading of rule 8 (the player's Musts, then runs, XP, classes before races, then
preferences and Pathfinder's checks). Where the planner already weighs two of them the other way, the line follows
the planner and the table is reordered to match, so the line always names what actually won. Only the first reason
shows: one sentence, as plain words ask. The combo's classes are written as Your combos writes
them ("ROG / BER"); a Must and a Prefer read the same, since the player knows which they set. The run named is the one
the split would change, as numbered in the left column. The difficulty is the one the survival check reads ("D4").

**No line** on:
- a trio the player put both carries in themselves: a hand edit of this very line, a pin on it, or a combo of their
  own that holds both. They chose it, so the line would only repeat them.
- played and leveling runs: history, locked (as the note's other lines are today).
- any plan with no carries, or one.

**Beside another note:** the line where `.rnote` already says "OGR isn't unlocked yet: …" comes after it, as its own
sentence.

### Class roles

Unchanged. Its promise ("each trio gets a carry, the best ones spread out, in this order") becomes true wherever it
is free, and the run says why where it isn't.

### Every state

- **Nothing yet / too little:** a new player's plan is built the same way; the line depends on the plan only, never on
  the log.
- **Plenty:** a 48-run plan past 3/3: each run line that keeps two carries has its own line. Lines that repeat a
  loadout ("10–12") have one note for the line, as today.
- **Waiting:** while the plan rebuilds, the note stays with the rest of the line, faded as the run list is today; it
  never blanks.
- **Wrong:** nothing new: the plan is worked out on this PC.
- **Narrow, 150%:** `.rnote` wraps under the cells; the longest line above (about 95 characters) takes two lines at
  under 1150 px, and the row's columns don't move.

## Done when

- [x] Report #25's plan (carries RNG, WIZ, ENC, MAG, NEC): no trio to play holds two carries, or each that does has a
  reason, and that reason is the first one a split would break - a test on that plan
- [x] With Pathfinder's four carries and with five, every trio to play has at most one carry wherever a seating with
  the same runs, XP to level and choices exists - a test
- [x] Each reason in the table gives its words, and only the first reason shows - a test
- [x] No line on played or leveling runs, on a trio the player set with both carries, or with one carry or none - a
  test
- [x] Your runs with the carries spread out: no line with two carries, no carries note - seen in
  `main-campaign-carries.png`
- [x] A line that keeps two: "RNG and ENC share this trio: …" in the muted note under its cells, the row's columns
  where they were - seen in `main-campaign-carries-shared.png`
- [x] The same line at under 1150 px: the note wraps under the cells and touches nothing - seen in
  `main-campaign-carries-shared-narrow.png`

## Built (engineer)

- **What was found first:** no free seating was missed. 40 made-up progress states with five carries and with Pathfinder's four, check on and off,
  RNG ranked and not: none had a split that costs nothing. Report #25's pair was the ranked RNG ("What you want first") or the class ranks, so the
  branch is the line, not a planner change. Tests: `CarriesOnePerTrioTests`.
- **Where:** `Analysis/CampaignCarries.cs` (`Campaign.CarryShares`), wired in `TrackerService.Campaign.cs` into the run row's `warnings` (the `.rnote`, after the "isn't unlocked" sentence).
- **Different from the table:** the engine writes the whole sentence (testable), campaign.js only draws it. "Pinned" and "set by hand" are one reason (a hand edit pins).
  The order is the planner's own, from its pieces (`TradeBarred`, `CountBrokenRuns`, `MeasurePlanCost`'s `Cost` fields): a Must, a pin, **What you want first** (before any cost: the planner never
  trades a ranked class later), a combo broken, runs, XP to level, class ranks sooner (Completionist among them), combos kept, then the Class roles score (slow, survival, haste, else "lowers how well
  these trios fit your Class roles"). "One more run" reads "costs +N runs: 17, not 16"; a missed goal reads "leaves WIZ short of your goal"; "never" reads "splitting them never finishes your classes".
  Only a no-carry trio is tried as the other side of a split; the "your carries have N runs ... only M runs are left to play" line shows only when the pairs are forced. A pair whose trio has a played run
  reads "part of it is played, so the runs left keep it", and one with no unstarted carry-free trio to swap with reads "no other trio you haven't started is without a carry".

## Reviews

- designer: (11-25) no must fix; five should fix, all fixed by a fresh engineer: the shared shot pasted on a trio without RNG, "costs another run" counted the runs and named the short class, "at run never" wording, the haste catch-all named a reason that wasn't true, "the plan has N trios" counted runs. The side-column overlap on main went to the user: queued as campaign-side-overlap, its two debt lines merged.
- architect: (11-25) must fix, the line kept its own copy of the planner's cost order (What you want first came after XP): fixed, each split is now judged with the planner's own pieces (TradeBarred, CountBrokenRuns, MeasurePlanCost/Cost, per-run quality), with report #25's plan and a ranked-pair test. Should fix: quality per run, silent pairs with a played run or no free trio: fixed.
- architect: (11-25, second review of the fix) no must fix; three should fix, fixed by the lead: Improve now calls TradeBarred itself, the ranked test asserts the unranked pair's exact cost line, and a combo line names only a combo whose runs together drop.

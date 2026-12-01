# A relevel says where it was played

**Draft, 11-30 (designer).** From [visit-kinds](visit-kinds.md), the user's answer 5: relevel, then session, then visit.
The session lines are [sittings](sittings.md)'; this is the relevel's part.

**Why:** a relevel says how fast it went and at what difficulties ("D4 1–36 · D2 36–50"), but not that some of it was
played in the open world or in instances that never completed. After open-world-visits, a relevel holds every way of
playing: its header and its row say how many visits of each, and its words and lane show the open world where it was.
**Players:** levelers who hunt outside instances; the regular comparing relevels.

```text
TODAY
 Visits:   Relevel 11 · BRD/ENC/WAR · +40% XP to level · 1→49
 Relevels: Relevel 11  ...  D0 1–49
AFTER (counts made up)
 Visits:   Relevel 11 · BRD/ENC/WAR · +40% XP to level · 1→50 · 22 crawls, 3 instances, 6 open world
 Relevels: Relevel 11  ...  D0 1–49 · open world 49–50
           lane: ▆▆▆▆▆▆▆▆▆▆▆▆ D0 ▆▆▆▆▆▆▆▆▆▆▆▆|░ open world ░
```

## What changes, as the player meets it
- **Visits' relevel header** ends with its visits by way, in the Way column's words: "22 crawls, 3 instances, 6 open
  world"; a way with none is left out. The numbers are the whole relevel's, as the header's others are.
- **Relevels' stretch words** name the open world as a stretch: "open world 49–50". It has no difficulty, so none is
  written.
- **The lane** (routes beta) draws an open-world stretch as a block of its own, labelled "open world", greyed
  as unjudged stretches are.
- Levelings stay where character-relevels-design put them.

## States
- **Nothing yet / too little:** a relevel with one way says it once ("4 crawls").
- **The window:** the header line is cut at the right, counts last; the stretch words wrap as today.

## Done when (to grow with the spec)
- [ ] A relevel header with counts by way - seen in `main-crawls.png`
- [ ] "open world 49–50" in a relevel's words and its lane block - seen in `main-relevels.png`

## Proposal and size
Standard, 250k with the designer's passes. The counts and words come from the engine (`RelevelStretches`, the journey's
visits); pages only draw them. Nothing stored or sent changes beyond open-world-visits'.
**Waits for:** open-world-visits (the rows) and visit-ways (the words for each way).

## Where
- `Analysis/RelevelStretches.cs` (the fold's words), `Journeys`/`Stretches` (counts by way); crawls.js `relevelGroups`;
  race.js (the lane, `.rwords`)

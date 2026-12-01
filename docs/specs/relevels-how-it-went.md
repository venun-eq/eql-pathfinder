# History describes a relevel by its levels, and every page numbers it the same

**Built 11-30** (engine: `RelevelNumbers`, `RelevelStretches`; pages: race.js, crawls.js, home.js; shots `main-crawls-routes`, `main-crawls-regular-build`, `main-relevels-routes`, `main-relevels-regular-build`, `main-relevels-splits-numbers`). Designed (routes-audit 11-26, designer; feedback #37 merged in 11-30). The routes design's History part, which no
routes branch built, and the relevel numbers players read today.

**Why:** routes-design ("History → Relevels", and its Done when: "History → Relevels: 'How it went', no 'mostly'
word") and design.md rule 18: "No relevel carries one word ('mostly D4', 'mixed'): a finished one describes itself by
its bands ('D4 1–41 · D1 41–50')." On routes, Home never says "mostly"; History still does:
- **Visits,** the relevel's line: `Relevel 11 · RNG/ENC/BST · +30% XP to level · now · mostly D4 · 60 T5-eq/h (your D4
  relevels: 46 T5-eq/h typical)`. This relevel was D4 to 35 and D2 since: report #23's case.
- **Relevels** has no "How it went": the strip's colours show places, not difficulties, and nothing in words.
- The "Mostly D4" (i) (`core.js` `mostly`) explains the word that should be gone.

And feedback #37 (the user, 0.10.54): NEC/MAG/BST, WAR/CLR/ROG and RNG/DRU/BRD all read "relevel 3". The four
reincarnations of the Nov 11 sitting share one number today, because the number is counted per reincarnation time
(`Journeys.RelevelNumbers`), and Home, Visits and Relevels each count it for themselves. Campaign lists the same four
as runs 2 to 5. Round three's question 1 settled it: one number for one relevel, everywhere, Campaign's.

**Players:** the regular reading History after a relevel; anyone who played two ways in one relevel; anyone who
reincarnated several times in one sitting (the user's Nov 11).

## Before

![Visits: "mostly D4" on a relevel played D4 then D2](relevels-how-it-went/main-crawls.png)

![Relevels: no How it went](relevels-how-it-went/main-relevels.png)


## What the player sees

Two parts, two gates:

| Part | Who sees it | Why |
|---|---|---|
| **One number per relevel** | Everyone, now | A number players read today is wrong (queue: "anything that makes a number players see right") |
| **How it went** | The routes switch: the page data's `routes` (`RouteSwitch.On`), the one switch Home, Ask, the overlay and the tour already follow (routes-one-gate) | Rule 24: off routes, Home still races a relevel against your others "mostly" at its difficulty, so History keeps the word Home's comparison stands on. At 1.0 `RouteSwitch.ForEveryone` turns it on for everyone, and release-1-0 deletes the "mostly" words, `typicalOfKind` and the (i) |

### One number per relevel, everywhere

The number is Campaign's run number: the runs your ranks hold that the log never saw (the counts set on Roster) come
first, then every reincarnation the log saw, in the order Campaign lists them (the order you played them: of the Nov 11
sitting, PAL/MNK/ENC first and NEC/MAG/BST last, as campaign-played-trios settled). Each reincarnation has its own
number. A reincarnation played on several loadouts (a relevel played apart) keeps one number on each of its rows. The
engine numbers once; every page and every engine sentence reads that number and counts nothing itself.

Where it shows (the user's log, after):

| Where | Today | After |
|---|---|---|
| Campaign | `Run 12 of 48` | unchanged: the source |
| Visits, the relevel's line | `Relevel 3 · NEC/MAG/BST` | `Relevel 5 · NEC/MAG/BST` |
| Relevels, each row under the trio (new) | `Erudite · Nov 14` | `relevel 5 · Erudite · Nov 14`; the one on: `relevel 12 · Erudite · now, level 45` |
| Relevels, the list of relevels against each other | `NEC/MAG/BST relevel 3` | `NEC/MAG/BST relevel 5` |
| Home, leveling | `Leveling now · relevel 12` | the same words, the same number as History and Campaign |
| Home, at the cap | `Up next · relevel 13 · run 13 of 48 in your campaign` | `Up next · relevel 13 of 48 in your campaign`: one number, said once |

- With no reincarnation in the log and no counts set (new to the app, old to the game), Home's Up next keeps today's
  `Up next · run 1 of 48 in your campaign` with no relevel number; History has no relevel rows to number.
- Setting the counts on Roster moves every number at once, on every page, as it moves Campaign's.
- The relevel row's trio column widens from 150 px to 190 px (`.relrow` and `.splitrow`: Routes and Splits share the
  name cell, `relevelName`), so `relevel 12 · Half Dark Elf · now, level 45` fits whole (rule 26). The strip gives up
  the 40 px.

### How it went (routes on)

![Relevels with How it went under each strip and the number under each trio](relevels-how-it-went/relevels-mock.png)

*Mock-up on this PC's log, in the real window. The words are worked out in the page from the strip's stops by the rule
below; the engine's own fold will differ here and there. The numbers are the log's order (12 for the relevel on).*
*Changed from the draft:* the words sit in a line under each level strip, not in a column after Trio. A column took
about 200 px from the strip; under the strip it takes none, the row grows by one short line, and `1–36` sits under the
levels it names.

**The rule (the engine's, once, one string per relevel):**
1. Each level the relevel has played takes the way most of its XP was earned: `D0` to `D4` for an instance (a normal
   instance or a crawl) at that difficulty, `open world` for the open world, `instance` for an instance with no difficulty (a Solo or Group instance).
2. Levels side by side with the same way are one stretch: `D4 1–35` (from level 1 to the ding to 35).
3. A stretch under 3 levels joins the neighbour it touches that has more levels (the one before, when equal).
4. Stretches at D0, D1 and D2 side by side join, named by their lowest and highest: `D0–D2`, `D1–D2`.
5. At most three stretches: while there are more, the shortest joins its larger neighbour.
6. The first stretch starts at the first level the log saw for this relevel (`D4 12–50` when the log began at 12).
   The last ends at the cap when it's done, and at the whole level now when it isn't (`D2 35–43` at 43.6).

Pages show the string as given and never fold it.

**Relevels → Every relevel, Routes:** under each row's level strip, one line, 11.5 px, `var(--soft)`:
`D4 1–36 · D2 36–50`; the relevel on `D4 1–8 · D0–D1 8–45`. One line; at a narrow window it ends in `…` and the whole
string is its `title`. By hours: the same line. Splits: no line (its columns already break the relevel down by levels,
and each cell's hover names place and difficulty).

**Relevels → the race's legend:** `Your best: MNK/SHM/MAG Wood Elf · D4 1–36 · D2 36–50`.

**Visits, the relevel's line:** `Relevel 11 · RNG/ENC/BST · +30% XP to level · now · D4 1–36 · D2 36–43 · 60 T5-eq/h ·
levels/h fell from 19.3 to 3.3, …` (the rest as today). `mostly D4` and `(your D4 relevels: 46 T5-eq/h typical)` go:
there is no "kind" of relevel to compare with any more; Home compares level by level (rule 18).

**The "Mostly D4" (i)** is never opened on routes (no routes page calls it). It stays for players off routes until 1.0.

**Off routes (the switch off):** Visits' line, the (i) and the Relevels rows read as today, except the relevel number
(above), which everyone gets.

### Every state

- **Nothing yet:** no relevel: Every relevel's empty line and Visits with no relevel line, as today.
- **Too little:** a relevel two levels in is one stretch, `D4 1–3` (step 3 joins stretches to each other; a lone one
  stays). One played only in the open world so far reads `open world 1–4`.
- **Plenty:** twelve rows read one line each (the mock-up). Three stretches at most keep the longest near 37
  characters (`D0–D2 1–35 · D4 35–41 · D0–D2 41–50`).
- **Waiting:** a re-read keeps the rows, faded, as today (rule 9); the words come with the rows, never a blank line.
- **Wrong:** nothing new; History reads only the local log.
- **The window:** narrow and 150%: the trio column keeps 190 px; the line under the strip cuts with `…`, the whole in
  its `title`.

## Done when
- [x] Each relevel has one number, Campaign's: the Nov 11 sitting reads 2, 3, 4 and 5 - test on a log with four
      reincarnations in one sitting; seen in main-crawls.png and main-relevels.png
- [x] A relevel played on several loadouts has one number on each of its rows - test
- [x] Home says `Leveling now · relevel N` with History's N - seen in main-home.png; at the cap `Up next · relevel N
      of M in your campaign`, one number - seen in the cap Home shot
- [x] Relevels' rows say `relevel N · race · date` under the trio, whole, in Routes and Splits - seen in main-relevels.png
- [x] Relevels on routes has each relevel's stretches under its strip, and the race's "Your best" names its stretches - seen in main-relevels.png
- [x] Visits' relevel line on routes reads its stretches, with no "mostly", "mixed" or "relevels: … typical" - seen in main-crawls.png
- [x] The stretches follow the six steps above - engine tests, one per step
- [x] With routes off, Visits still reads "mostly D4", the Relevels rows have no stretch line, and the numbers are the
      new ones - seen in main-crawls-regular-build.png (a new shot, like routes-one-gate's regular-build shots)

**Release:** patch (a fix to a number, and a beta part of a page already there); routes leaving the beta is
release-1-0's minor. **Severity:** should fix (a signed-off part not built; two names for one relevel). **Holds 1.0:**
yes; at 1.0 Home and History would name the same relevel two ways.

**Numbering order (the user, 11-30):** a relevel's number is Campaign's run number, in the order each trio was first
played (Campaign's `PlayOrder`), not the order of the reincarnation events. On the 11-30 log the Nov 11 sitting reads
Iksar 2, Froglok 3, Ogre 4, Erudite 5.

## Reviews
- designer: design pass, then review of the shots: must fix, the Nov 11 sitting read 5, 5, 5 (journeys matched to Campaign's events by exact burst time); should fix, the Home cap-line shot and the release note's "of 48". All fixed (ab25d079): pairing by race, shot rendered, note reworded; three debt lines (Visits' sticky header, Relevels dates by first crawl, a Campaign snapshot's overlapping column).
- architect: review at 746f2393: two must fixes, numbering tests that passed under the old numbering (Nov 11 spaced 2 h apart; wiring test starting at 1), both rewritten and proven red on the old code; should fixes, "instance" for no-difficulty legs and page tests for Visits and Home's cap line, both done; debt lines for the old-numbering fallbacks. Second review of ab25d079: no must fix; should fix, a journey with no race lost its sibling, fixed by the lead (null race still pairs).

# Plan → Leveling lists the trios that level your classes now

**Why:** Report #45 (0.13.0-beta.1, Plan → Leveling): "This is super confusing. What am i looking at?" The player had just
made reincarnation 14 (High Elf, BER, PAL, ROG, all at 1). Under "Trios to level with, from your class roles" Leveling
listed 25 trios such as `SHD/SHM/WIZ · HDE, SHD, SHM, WIZ 48→50` and `CLR/PAL/MNK · FRG, MNK, PAL 43→50`: every class in
them is at 50 today, HDE (Half Dark Elf) and FRG are races of earlier reincarnations, and BER/PAL/ROG wasn't there.
After: one line, `BER/PAL/ROG · HIE, BER, PAL, ROG 1→50`, and a line only ever names a class or race below 50 at its
level now.
**Players:** anyone with a few reincarnations behind them; worst for a veteran who swaps trios often (one stale line
per trio ever swapped away from below 50).

```text
Before (this PC's data, 25 lines)                  After
SHD/SHM/WIZ · HDE, SHD, SHM, WIZ 48→50             BER/PAL/ROG · HIE, BER, PAL, ROG 1→50
RNG/MAG/BER · HDE, BER, MAG 43→50
… 23 more, every class in them at 50 now
```

**Reproduced:** a copy of this PC's database through the branch's build (`--snapshot`): the page data's
`reinc.relevelWords.trios` is the report's list, line for line, beside `below` = BER 1, PAL 1, ROG 1 and `now` null.

**Causes.**
- *Wrong data (engine):* `RelevelWords.Trios` lists each trio's latest relevel that didn't end at the cap, with the
  climbers and level it had when it stopped. A relevel that ended because another trio was played (or a member
  reincarnated) never ends at the cap, so it stays on the list after its classes reach 50 on other trios, are
  reincarnated, and change race. The members' level now (`MemberState`) is passed in and never read.
- *Missing data (engine):* a reincarnation nobody has leveled since has no relevel, so its own trio is never listed.
- *Right data, confusing words (page, designer's):* the heading says "from your class roles" but the list comes from
  play; with no loadout known (`trioKnown` false) nothing says which trio is on or what to log in; the foot's "About 2
  more reincarnations' leveling fits … (to reincarnation 15)" counts 14's own leveling in the 2. HIE in the heading and
  HDE in the list are two races, not one misspelt: HDE leaves with the stale lines.

## What the player sees

The layout stays as it is: the climb card on top, the trio card, the Kunark line under it. What changes is the
words on the trio card and the Kunark line, and the trio card now holds only the trios that level a class below 50.

| Before (report #45) | After (mock-up, this PC's data) |
|---|---|
| ![Before](plan-leveling-clear/before.png) | ![After](plan-leveling-clear/after.png) |

```text
Before                                                         After
Trios to level with, from your class roles                    Trios with classes below 50
                                                               Which trio you're on isn't known yet. Type /who in game and Home follows it.
SHD/SHM/WIZ · HDE, SHD, SHM, WIZ 48→50                         BER/PAL/ROG · HIE, BER, PAL, ROG 1→50
… 24 more lines
Log in a trio and Home follows it. Change a trio: Swap… ·     Change a trio: Swap… on a reincarnation · Class roles →
About 2 more reincarnations' leveling fits before Kunark      Back at 50 before Kunark on 12-08: about reincarnations 14 and 15,
on 12-08 (to reincarnation 15), at the 3.8 h a day …          at the 3.8 h a day you releveled in the last 14 days (i)
```

So "what do I level next, and on which trio" is read from the trio card: its first line is the trio on now when one is
listed, else the newest reincarnation's own trio, and the line above the list says whether the app knows which trio
you're on.

**The trio card** (`section.card`, `.h2`, `.tline` lines as today; nothing new in `app.css`):
- Heading: `Trios with classes below 50` (was "Trios to level with, from your class roles": the list comes from play,
  not from Class roles).
- Lines as today, `<trio> · <climbers> <level>→<cap>`, in the engine's order. The trio on now keeps its gold `now` chip
  and `Its route →`.
- One `.muted` line (12.5px) between the heading and the lines, saying which trio is on:
  - **The trio on now is listed:** no line; its own line is first and carries `now`.
  - **A trio is known and isn't listed** (`trioKnown`, no line with `now`): `You're on PAL/MNK/SHM, at 50.` from
    `data.reinc.currentTrio`. The cap from `cap()`.
  - **Not known** (`trioKnown` false): `Which trio you're on isn't known yet. Type /who in game and Home follows it.`
    These are Home's own words for the same state (`farmingHero`'s "Type /who in game and Home follows …").
- Foot: `Change a trio: Swap… on a reincarnation · Class roles →` ("Log in a trio and Home follows it." leaves: the
  line above says it when it's needed).
- **No lines:** `below` empty: `No class below 50 in your log.` (true for a player with every class at 50 and for one
  whose log just started, where "No trio has leveled a class yet" was false for the first). `below` not empty but no
  line (classes /who placed and the log never saw earn, as Edge cases): `Your classes below 50 haven't earned XP with
  your log on yet.` The which-trio line shows above the second and not the first: with nothing to level, which trio
  you're on doesn't matter here.

**The Kunark line on Leveling** (`campDeadlineLine`, state `count`) names the reincarnations instead of counting
"more", so the one leveling now is plainly in it. The range runs from the first reincarnation the count includes (the
oldest one leveling, or the next to make when none is) to `lastRun`, through `campRunNo`:
- 1: `Back at 50 before Kunark on 12-08: about reincarnation 14, at the 3.8 h a day you releveled in the last 14 days`
- 2: `… about reincarnations 14 and 15, at …`; 3 or more: `… about reincarnations 14 to 17, at …`
- 0: `Back at 50 before Kunark on 12-08: none, at the 3.8 h a day you releveled in the last 14 days`
- The (i) says "It adds" where it said "The count adds"; the rest of it as today. The `nohours` and `norate` states keep
  their words. Reincarnations' old band (line 349, the non-beta Campaign) keeps its words.

**Every state.** *Nothing yet:* the climb area's "Your classes' climbs show here after a reincarnation." as today, the
card's `No class below 50 in your log.` and no which-trio line. *Plenty:* a veteran mid-way through two
reincarnations sees one line per trio still carrying a class below 50, a handful at most, never one per trio ever
swapped. *Waiting:* the page as today (the data is the page data). *The window:* lines wrap as today (`flex-wrap`);
the which-trio line wraps under the heading at 150%.

## Layout options (12-01, waiting for the user's choice)

The user, on after.png: "I still don't look at this list and think 'oh this makes sense.' And can we improve the Ux
over a simple list?" Three layouts, each drawn for a new player (first climb, WAR/CLR/WIZ and Human at 23), Kunark
day one (a buyer: all 16 classes and High Elf at 50, cap 55) and a mid-campaign player (9 at 50; ENC 38, DRU 34, BRD 34,
SHM 31; reincarnation 14's HIE, BER, PAL, ROG at 1). Static mock-ups on the app's app.css, made-up data. Each must
answer at a glance: what to level next, on which trio, how far each class has to go, and how long.

| | New player | Kunark day one | Half at 50 |
|---|---|---|---|
| **A · Next up, then your classes**: a hero card for the trio to level next with `Its route →`, four tiles (levels to go, hours, the date back at the cap, classes below it), then a lane per class, grouped under the trio that levels it, and the classes at the cap as chips | ![](plan-leveling-clear/options/a-new.png) | ![](plan-leveling-clear/options/a-kunark.png) | ![](plan-leveling-clear/options/a-half.png) |
| **B · Board by level**: one line for the next trio, then every class as a tile in a level column (1–9 … At 50; on Kunark day 50 … At 55) with the trio that levels it under its name, the trio on now outlined gold (`.cell.now`), the order of trios and the totals under it | ![](plan-leveling-clear/options/b-new.png) | ![](plan-leveling-clear/options/b-kunark.png) | ![](plan-leveling-clear/options/b-half.png) |
| **C · The way back, in order**: a bar of the whole way back split by trio, sized by hours (by levels where no hours are known), with the total and the date; then numbered steps, one per trio, each with its climbers' small lanes, its hours and, on step 1, `Its route →`; the last step hands back to Reincarnations | ![](plan-leveling-clear/options/c-new.png) | ![](plan-leveling-clear/options/c-kunark.png) | ![](plan-leveling-clear/options/c-half.png) |

What each costs the player:
- **A** shows every class's distance best, but the order of trios after the first and the time per trio are small
  print; a Kunark day of 16 lanes, each 50→55, is long.
- **B** shows the whole roster in one look, and is weakest where it matters most: on Kunark day every tile sits in the
  50 column and five columns say "none"; the order and the hours are a sentence under the board.
- **C** reads top to bottom as the path (rule 32): how long and when, then what to do first and on which trio, then
  what follows, ending at the next reincarnation. Distance per class is there, smaller than in A.

**Designer's pick: C.** It answers the four questions in the order the player asks them, it is the plan → trios →
route path in one card, and it holds up in all three cases (one step for a new player, six for Kunark day, four
mid-campaign). It reuses `.routebar` (`.track`, `.seg`, `.here`, `.lab`), `.step` and `.badge`; new is only the small
per-class lane (solid what's leveled, dashed what's to go, grey: no verdict judges it, rule 21). It is also where
relevel-words Part 2's climb picture and ask-route-any-trio's `Its route →` on every step would land.

Seen while drawing, for whichever option is chosen:
- **The race is a member of every trio**, so with High Elf at 1 any trio levels High Elf first (rule 30). Step 1 says
  so: "High Elf is at 1, so it earns first on any trio: level it with reincarnation 14's own classes." That one line
  is what makes the order make sense.
- **Hours are never a fact:** "≈ 9.5 h" names its source (your last relevels at these levels; players who share for a
  new player, said so); 51–55 on Kunark day has none ("hours not known yet", the bar sized by levels). A date shows
  only after a week of play.
- **A full bar at 50** (rule 25) shows as the first level of the lane already filled, "51 on the first kill".
- For a first climb the heading reads "To 50", not "Back at 50" (c-new.png still says "Back").

## Done when
- [x] Plan → Leveling's trio card reads `Trios with classes below 50`, then `Which trio you're on isn't known yet. Type /who in game and Home follows it.`, then the one line, and its foot `Change a trio: Swap… on a reincarnation · Class roles →` - seen in main-plan-leveling-real.png
- [x] The Kunark line reads `Back at 50 before Kunark on 12-08: about reincarnations 14 and 15, at the 3.8 h a day you releveled in the last 14 days` - seen in main-plan-leveling-real.png
- [x] The trio on now is the first line with `now` and `Its route →`, and no which-trio line above it - seen in main-plan-leveling.png
- [x] With no class below 50, the card reads `No class below 50 in your log.` - seen in main-plan-leveling-none.png (a new shot)
- [x] A trio's line names only the classes and race that last leveled on it, at their level now - `ATrioLineNamesOnlyTheClassesThatLastLeveledOnItAtTheirLevelNow`
- [x] A trio whose climbers have all reached the cap since is not listed - `ATrioWhoseClimbersAllReachedTheCapSinceIsNotListed`
- [x] A reincarnation not leveled since is listed on its own trio, its race and classes at 1 - `AReincarnationNotLeveledSinceIsListedOnItsOwnTrioFromOne`
- [x] Plan → Leveling from this PC's data shows the one BER/PAL/ROG line - seen in main-plan-leveling-real.png

## Edge cases
- **Nothing yet:** no reincarnation in the log: no lines, and the page's "No trio has leveled a class yet." as today.
- **Climbed apart (relevel-model case 13):** BER to 10 on WAR/DRU/BER, PAL and ROG not leveled: `WAR/DRU/BER · HIE,
  BER 10→50` and `BER/PAL/ROG · PAL, ROG 1→50`. A class not leveled since it reincarnated sits on its reincarnation's trio.
- **Play the log never saw:** a class below 50 the log placed by /who but never saw earn has no trio: it stays out of
  the list and in Home's Parked, as today.
- **A state the app never builds:** the tests run real log lines through the engine. `RelevelWordsTests`' hand-made
  trio test now passes the members the engine always sends beside the relevels (its own commit).
- **Same name, different thing:** `WAR/DRU/BRD` and `BRD/DRU/WAR` are one trio (`ClassNames.TrioKey`).
- **The rules change:** from Kunark's day a buyer's classes at 50 are below 55, so each would be listed under the trio
  it last earned on: see the open question. A non-buyer's cap stays 50 and nothing changes.
- **Order:** the trio on now first, then a reincarnation's own trio, then the rest by when they last earned, newest first.

## Not doing
- A new layout: the climb card and the trio card stay where they are. Putting a reincarnation's trio inside its climb
  card is relevel-words Part 2's to weigh, with the climb picture.
- Where a fresh reincarnation should level from class roles (a carry trio): its own trio is what the plan made.
- The climb picture and `Its route →` for a trio not on now: relevel-words Part 2 and ask-route-any-trio.

## Where
- `src/EqlPathfinder.Engine/Analysis/RelevelWords.cs`: `Trios` (from `members` and the relevels), `TrioLine`, `Of`.
- `src/EqlPathfinder.Engine/Live/TrackerService.Queries.cs`: the `relevelWords` call (inputs already there).
- `src/EqlPathfinder.App/web/js/campaign.js`: `campLevelingTab` (heading, which-trio line, foot, no-lines words) and
  `campDeadlineLine` (the Kunark line on Leveling only, and its (i)).
- `src/EqlPathfinder.App/DevSnapshots.cs`: a real-data Leveling shot, and `main-plan-leveling-none.png`.
- Tests: `tests/EqlPathfinder.Engine.Tests/PlanLevelingTests.cs`, `RelevelWordsTests.cs`.

## Reviews
- architect: (12-01) pass after one fix made in review: a race leveled on a trio of capped classes (rule 30: High Elf at 1 on WAR/DRU/SHM) had no group to join and left the list, so Leveling said "You're on WAR/DRU/SHM, at 50." while it leveled the race; it now stands on that trio (`ARaceLeveledOnATrioOfCappedClassesIsListedOnThatTrio`, failed before). The page test now also proves no which-trio line above the trio on now. The two corrected page tests keep their meaning (heading and foot). The Kunark range matches CapDeadlines.Of's walk (leveling first, then next/planned by N; LastRun = the last that fits).
- designer: (12-01) pass, no must fix. main-plan-leveling-real.png answers report #45: one line `BER/PAL/ROG · HIE, BER, PAL, ROG 1→50` under the new heading, the which-trio line, the new foot and the Kunark line, word for word as designed; the trio on now (main-plan-leveling.png) has `now`, `Its route →` and no line above. I rendered the two states nobody had (known and not listed: `You're on PAL/MNK/SHM, at 50.`; classes below 50 with no line): both as designed, nothing touches. **Should fix:** (1) the Kunark line's (i) on Leveling still says "run 14", "for run 15" and "each run after it" beside a line that says "reincarnations 14 and 15" (rule 32, one name): when `byNumber`, campaign.js 878-879 say "reincarnation" (my spec's "the rest as today" missed it). (2) main-plan-leveling-none.png is a state no player sees: the climb card above it reads HIE 32 · BRD 32 · SHM 32 · ROG 1 and the Kunark line "reincarnations 13 and 14" while the card says "No class below 50 in your log." Make the shot all at 50: no leveling climb ("Your classes' climbs show here after a reincarnation.") and the Kunark line as it reads then. **Idea** (for the board branch): HIE under "classes", and "1→50" read as done by some.
- engineer: (12-01) the five should-fixes are done: (i) says reincarnation by number, the which-trio line drops ", at 50", the deadline line has no lastRun fallback, a page test proves "No class below 50 in your log.", and the none shot has every class at 50.

# kunark-rehearsal

Queue: Now, row 6 (12-01 triage). Standard since 12-02, when the rehearsal found a line on Ask that needs new
words (the user approved it, about 385k). Patch, holds 1.0. Everyone (no gate).

## Why

Kunark opens on 12-08 and the levels go from 50 to 55. On that night nobody has shared a crawl at 51–55, so every
place-naming answer past 50 starts empty and fills as players share. This row proves on this PC, with made-up shared
crawls, that Home, Ask and the overlay say so plainly and then name a place once the community numbers have one.
It also writes down what is watched and done by hand that week (docs/kunark-launch-runbook.md).

## What the rehearsal found (12-02, on main c1b43def)

`KunarkRehearsalTests` (engine) and `KunarkRehearsalPageTests` (pages): 8 of 10 pass on today's main.

- **Works:** the community job names a place past 50 only once it passes the rule (2 players, 5 crawls, no player
  over 20%): 1 player × 10 crawls and 2 × 2 crawls name none, 2 × 3 name it. Below the rule, Home's past-50 card,
  Ask's route and the overlay name no place. Once a place passes, all three name it.
- **Works:** Ask's "Players who share" line shows either the counts or "Not here yet: Pathfinder looks for them every
  30 minutes.", never both.
- **Slip 1 (Inbox day-one-strip-title):** Home's 50 → 55 strip's gap title is long
  (`No numbers at 51–55 yet: your logs and the players who share have no crawls there yet.`). It should say
  `No numbers at 51–55 yet.` and stop there (the designer's words, routes-words-pass.md, "kunark-day-one-pace's gap
  title"). Test: `HomesStripSaysNoNumbersAt51To55YetAndStopsThere`.
- **Slip 2 (review N11, confirmed):** with nothing shared at 51–55, Ask's route says `No route yet` while the card
  beside it says `24 players · 4,972 crawls`, which are other levels' players. The card's line has to say the
  players who share aren't at the route's levels yet. Its words are the designer's (below). Test:
  `AsksSourcesCardSaysTheSharedCountsAreNotAtTheRoutesLevels` (qa's placeholder words, replaced with the designer's).

## Done when

1. Both slips' tests are green, and the eight that pass stay green.
2. Slip 1 is the one string in home.js, made after tonight-card is on main (home.js is its page).
3. Slip 2 is in the designer's words, made after beta-page-slips is on main (it changes the same card's padding and
   wrap), and rendered at the normal width and narrow.
4. docs/kunark-launch-runbook.md is on main, with a line in docs/README.md.

- [x] Beside `No route yet` at 50–55, the card reads `24 players · 4,972 crawls` and under it `No numbers at
  50–55 yet.`, then `Updated …` - seen in main-ask-route-kunark-none.png (a new DevSnapshots shot)
- [x] The same card at the narrow window: the line wraps inside the card, `50–55` whole, nothing past the
  border - seen in main-ask-route-kunark-none-narrow.png
- [x] With a place at 50–52 and none at 53–55, the card shows the counts and `Updated` only - `AsksSourcesCardAddsNothingWhenTheRouteHasAPlaceAtSomeLevels` (the
  engineer names it)
- [x] Without the shared numbers, `Not here yet: Pathfinder looks for them every 30 minutes.` alone, as today -
  `AsksSourcesCardShowsTheCountsOrNotHereYetNeverBoth`
- [x] `AsksSourcesCardSaysTheSharedCountsAreNotAtTheRoutesLevels` asserts `No numbers at 50–55 yet.` (qa's
  placeholder replaced)
- [x] A changed Kunark answer (assumed, then "not owned", in Kunark week at 50) with every log in place reads the
  logs again once, the history reads as before, Home stops asking, and the next start reads nothing -
  `AChangedKunarkAnswerWithEveryLogInPlaceReadsTheLogsAgainOnceAndTheHistoryReadsAsBefore` (made-up logs, history-kept's)
- [x] The same answer after the log is deleted, and after it is zipped: relevels, best and usual are kept without a
  line read again, one read, no second round, no read at the next start -
  `AChangedKunarkAnswerAfterALogIsTidiedKeepsTheHistoryAndAsksAndReadsOnce(deleted|zipped)`

## What the player sees

Slip 2: Ask → Your route, the side card `Where this answer comes from`, its `Players who share` line. For a player
who bought Kunark, past 50 on 12-08 and 12-09, before any place at the route's levels has enough shared crawls.

**Before** (the route says nobody has numbers there; the card beside it seems to say 24 players do):

```
 No route yet                                   │ Where this answer comes from (i)
 Neither your logs nor the players who share    │ Your logs          212 crawls · 9 open-world hunts
 have numbers at levels 50–55 yet. A route      │ Players who share  24 players · 4,972 crawls (i)
 shows here as they arrive.                     │                    Updated 12-09 00:10
```

**After** (one line added under the counts; the counts stay as players read them today, rule 26):

```
 No route yet                                   │ Where this answer comes from (i)
 Neither your logs nor the players who share    │ Your logs          212 crawls · 9 open-world hunts
 have numbers at levels 50–55 yet. A route      │ Players who share  24 players · 4,972 crawls (i)
 shows here as they arrive.                     │                    No numbers at 50–55 yet.
                                                │                    Updated 12-09 00:10
```

At the narrow window the value column wraps at the spaces, never inside `50–55` or a count and its unit:

```
 Players     24 players ·
 who share   4,972 crawls (i)
             No numbers at
             50–55 yet.
             Updated 12-09 00:10
```

**The words:** `No numbers at <from>–<to> yet.` (Home's strip form, so one fact reads one way on both pages: the lead, 12-02), with `<from>` and `<to>` the route's own, the same two
numbers as `No route yet`'s line beside it (`levels ${v.from}–${v.to}` in askroute.js). Never a literal 51 or 55.
qa's placeholder (`· none at 50–55 yet`) went: "none" after "crawls" reads as "no crawls there", which Pathfinder
can't know (a player may have 3 crawls at 51 that don't pass the rule yet; rule 2, and routes-words-pass dropped the
same claim from the strip). "No numbers" is what the route, the strip and the bar's gaps already say.

**When each line shows** (the order is today's, first match wins):

| State | The line's value |
|---|---|
| The filters leave the players who share out (`communityGap`) | unchanged: `Players who share don't cover … yet. Switch …` |
| The shared numbers haven't arrived | unchanged: `Not here yet: Pathfinder looks for them every 30 minutes.` |
| They arrived, and the route reads `No route yet` (no place at any of its levels) | **new:** the counts, `No numbers at 50–55 yet.`, then `Updated …` |
| They arrived, and the route has a place at some or all of its levels | unchanged: the counts, then `Updated …` |

- **Some levels have a place, others don't:** the card adds nothing. The route already says which levels have no
  numbers, in its own warn line (`No numbers from level 53 to 55: the hours leave those levels out.`) and as blanks
  on its bar, and each leg names its source. Saying it on the card too would say it twice.
- **Below 50:** the same rule. A route reading `No route yet` with shared counts beside it gets the same line with
  its own levels (rare: the players who share cover 1–50 today).
- **A player who didn't buy Kunark** stays at 50: their route never runs to 55, so they never read 51–55 here.
- **Off routes** (Ask's Level from A to B): unchanged, its no-route words are `noRouteSub`'s (routes-words-pass, 7).

**Reused:** the side card and its `.ask-src` grid, `.soft` (the new line is the counts' colour: it is a fact about
the same players, not a verdict, so neither `--warn` nor `.ak`), the `Updated` `.ak` line under it. **New:** one
`<div>` in `poolLine` (ask.js) between the counts and `Updated`, shown when the answer is Your route and
`askRoute` draws `No route yet`. No new class. It sits in beta-page-slips' card (padding and `min-width: 0` on
the value column), so it is built after that branch is on main.

## Edge cases

- **Nothing yet:** launch night, no sharer at 51–55: every page says there are no numbers there yet and names no
  place (tested).
- **Too little:** below the rule (1 player, or under 5 crawls): still no place (tested, three pools).
- **The rules change:** Kunark itself. The rule stays as the owner set it until 12-09 (queue notes, 12-01).
- **Old versions in the field:** an app before this one keeps the long strip title and the bare counts; nothing it
  reads changes.
- **Window size and scaling:** slip 2's longer line renders narrow (Done when 3).
- A player who didn't buy Kunark stays at 50: the 51–55 words are never shown to them (kunark-owned); the card keeps
  its cap-bar line.

## Not doing

- Changing the rule's numbers: decided again 12-09 with real numbers.

## Reviews
- architect: no must fix. routeHasNoNumbers() agrees with askRoute's "No route yet" in every state, and the re-read tests fail both ways (no read, or a loop). Should fixes, both done: the askRoute comment moved back above askRoute, and a page test for the cap-bar state (AsksSourcesCardAddsNothingBesideTheCapBar, seen failing with the cap guard taken out).
- designer: no must fix. Ask's line in Home's form confirmed on the renders, wide and narrow. Should fix done: the runbook quotes the strip's visible label and its hover title. The (i) wrapping alone after the counts on Ask's card is older than this branch: a line in docs/debt.md.

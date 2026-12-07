# What players like you did at each stop

**Draft (12-02, the designer).** Index: [suggestions-three-questions](suggestions-three-questions.md) (the user's
pick C2). After [stop-says-why](stop-says-why.md) and [shared-runs-detail](shared-runs-detail.md).

**Why:** "Am I strong enough to do it?" The app doesn't know anyone's gear, but it knows how players at your rank who
play the way you do got on there. The user asked: "Would this just add text beneath every leg … What logic would we
use to determine when to show this extra verbiage or not?"

**Players:** the fresh character (rank 0, all stops rest on players who share); the regular on a jump; the veteran.

## Picture

[C2.png](suggestions-three-questions/C2.png) (the options pass). Changed since: no separate line (below).

## What the player sees

It adds no line. It changes words in stop-says-why's reason, and only on a stop that rests on players who share
(a stop your visits back answers it with "your N visits"):
- Runs by players like you back it: `players who share: 2 runs from 16 and 19, solo, rank 0–2 like you · 0–1 deaths`.
- Some do: `players who share: 32 runs at 18–25, 2 by players like you (from 16 and 19)`.
- None do: `players who share: 2 runs at level 18, none by players like you yet`, and the Next best line shows.
- "Like you": the way you level (solo or grouped, from your own visits; solo with none), the sharer's rank within one
  of yours, a run that started at your level or below. Said once, in an (i) on Ask's route card (rule 28).

stop-says-why's Next best line then shows on a stop that neither your visits nor players like you back (the #51
rule as the user agreed it), so this removes lines rather than adding them.

**How a whole route reads:** a fresh character's 1–50 route has 4–6 stops; every reason line changes words, and the
Next best line stays on the 1–2 jumps where nobody like you has gone. A regular's route changes 0–2 lines.

**The user chose one line everywhere (12-02):** the words show only on a stop whose evidence is other players' runs,
and merge into the reason; no stop gets a second line.

## Readers

`StopWhy` (stop-says-why) owns the words, from shared-runs-detail's fields and your rank and way of leveling (the
engine's). Readers as stop-says-why's: askroute.js, home.js `whereCard`, the overlay's short reason, the agreement
test.

## Tier and estimate

Standard, designer; about **250k**.

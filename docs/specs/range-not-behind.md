# A range in place of "behind players who share"

**Draft (12-02, the designer).** Index: [suggestions-three-questions](suggestions-three-questions.md) (the user's
pick D2). After [shared-runs-detail](shared-runs-detail.md). Folds queue row usual-from-sharers.

**Why:** the user: "What if the user is so far behind on power, than whenever they load the app, they're continually
disappointed because they never measure up to the community?" Where you have no usual of your own at some levels,
the players who share stand in (rule 18), and a fresh character reads "behind players who share by 1.9 h" night
after night. After this, those levels show how long players who share take, quickest to slowest, with you placed
in it, and ahead or behind is only ever against your own usual (rule 33).

**Players:** the fresh character (worst today); the new-to-the-app veteran; the regular at a new difficulty.

## Picture

Before: [before-two-players.png](suggestions-three-questions/before-two-players.png). After:
[D2.png](suggestions-three-questions/D2.png).

## What the player sees

- Home's relevel card, at levels where your usual is the players who share's: no ahead or behind. A grey range bar
  (rule 21: no verdict colour) with the middle half marked and you on it: `Players who share take 1.2–3.4 h for 1–12
  (most 1.6–2.5 h). You: 2.9 h, inside the range.` Outside it: `quicker than every player who shares here` or
  `slower than players who share here so far`, still grey.
- Levels where you have a usual keep today's verdict against it.
- The overlay's verdict and History's line for a relevel follow the same rule.
- usual-from-sharers' wording goes with it: one word for "no usual of yours yet", said once.
- The exact words and the bar are the design pass's, with the meter's words from meter-usual-this-trio.

This changes rule 18's "the players who share fill in, said so": the fill becomes a range, not a verdict. The user
agreed on 12-02 ("a range, never a verdict"); this branch rewrites rule 18 in docs/design.md when it builds.

## Readers

`BandCompare` owns it: a band with a shared usual carries the range and your place in it, no `Way`. Readers: home.js
(relevel card, race chart legend), the overlay's verdict, History's relevel line, the agreement test.

## Tier and estimate

Standard, designer; about **350k** (it touches what Home judges; behind the beta until it ships whole, rule 24).

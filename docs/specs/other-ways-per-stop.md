# Other ways through each stop

**Draft (12-02, the designer).** Index: [suggestions-three-questions](suggestions-three-questions.md) (the user's
pick B1). After [stop-says-why](stop-says-why.md).

**Why:** "What are my alternatives?" stop-says-why shows one next best way, and only where none of your visits back
the stop. The user (12-02): "be wary of suggesting an alternative for the EXACT level band … Befallen is only a good
alternative up until 20 or 21. It could be that 'an' alternative, is actually multiple places." So every stop can
open its other ways, each a way through the stop's levels, one place or several, priced against the route, and the
player can take one.

**Players:** everyone with a route; most of all the regular who knows a place the route skips.

## Picture

Before: [stop-says-why/after.png](stop-says-why/after.png). After: [other-ways-per-stop/after.png](other-ways-per-stop/after.png),
redrawn for the user's note (the options pass's [B1.png](suggestions-three-questions/B1.png) showed one place per way).
The picture puts "2 other ways ▴" at the end of a long reason line, where it wraps; the build puts it on the Next best
line where there is one (`Next best: … · +20 min · 1 more way ▾`), else at the end of the reason.

## What the player sees

- Each stop's line ends with `2 other ways ▾` (none: nothing). Opening it shows `Other ways through 18–25, without
  The Ruins of Old Guk`, then up to three ways, each: the places with their levels (`Befallen D0 18–21, then Castle of
  Mistmoore D0 21–25`), their reasons in stop-says-why's words, the price (`+20 min`), and `Use this way`.
- A stop stop-says-why gives a Next best line keeps it: that line is the first other way.
- `Use this way` leaves the stop's place out at those levels and the route re-solves (the player's choice, held like a
  pin, rule 8); the stop then reads `Guk left out · Put back`.

## Readers

The engine's `RouteAnswer` owns the list (stop-says-why's solve, repeated without each way found so far, at most
three). Readers: askroute.js; Home and the overlay read none of it. "Use this way" is saved with the route's choices:
the architect decides whether a new field there makes this risky (what's stored).

## Tier and estimate

Standard, designer; about **300k** (more solves per stop, cached with the answer as stop-says-why's). Depends on
stop-says-why.

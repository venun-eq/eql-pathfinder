# Ask's route for a trio that isn't on now

**Draft** (the designer, 12-01), its own branch. It comes from relevel-words' path (design rule 32): Plan's Leveling
lists the trios to level with, and each has `Its route →`. Today Ask's route is only for the trio logged in, so a
trio that's planned next has no route until the player logs it in.
**Tier:** standard (it shows players something new, so the designer goes first and reviews). It sends nothing new and
stores nothing new (below). **Gate:** Beta, with the relevel branches (rule 24). **Release:** minor.
**Needs:** relevel-model (on main) for each class's level and rank (`TrioRelevels.Members`). relevel-words part 1 for
Plan's `Its route →`. It can build beside relevel-history.

**Why:** the user, 12-01: "Planning reincarnations, and planning trios, and ask routes, all connect for an end-to-end
experience to get users from where they are to where they want to be."

## Before and after

![Ask's route today (the trio on now only) and after (any trio from your plan)](ask-route-any-trio/before-after.png)

*A sketch with made-up numbers on the app's app.css (relevel-history's `design-sketch.html`, view `ask-any`).*

## What the player sees

- **Today:** `Your route from [38] to [50]  SHD/SHM/BRD at +45% XP to level`, always the trio logged in.
- **After:** a `For` row of `.chip`s above the range. Each chip is a trio:
  - The trio on now comes first, `SHD/SHM/BRD · on now`.
  - Then Plan's `Trios to level with` that still have a class below the cap, in the plan's order.
  - The chip picked is gold (rule 29).
  - Only one trio (the one on now, no plan): no `For` row, as today. Nothing logged in and no plan: as today.
- **Picking a trio not on now:**
  - The range starts at its lowest class's level today (`TrioRelevels.Members`) and ends at the cap.
  - The trio's name and its own penalty: `PAL/CLR/ROG at +30% XP to level` (`+≈30%` when a rank could change it, as
    relevel-words).
  - One `.dim` line under the range: `Not logged in now: ROG levels 1→50 (PAL and CLR are at 50). Log it in and Home
    follows this route.`
  - Then the route's cards and its zones, as for the trio on now. The way (Most motes, Balanced, Fastest) is How you
    play's, so the route is the one Home will show once the trio is logged in.
  - At the foot, `Back to Leveling plan →`.
- **Arriving from Plan's `Its route →`:** that trio's chip picked, the range from its level to the cap.
- **What isn't kept:** a range or a route card changed for a trio not on now is a look and isn't saved. Its line
  says so after a change: `This is a look: log PAL/CLR/ROG in to keep a route for it.` The trio on now saves as today.
- **The numbers** are the route's own estimate, `≈` as today. Ask's route already estimates trios from typical rates.
  A trio never played gets its route's hours here, never on Plan (rule 2 there: Plan shows only played hours and
  Home's `+≈`).

## Every state

- **Nothing yet** (no plan, or no planned trio below the cap): no `For` row; today's Ask.
- **Too little:** a planned trio whose classes the log never placed: chip shown, range from 1, line `Its classes'
  levels aren't in your log yet, so this starts at 1.`
- **Plenty:** more chips than fit wrap to a second line (at most the plan's trios, usually 2–4).
- **Waiting:** a route on its way keeps the last cards faded (rule 9).
- **Wrong:** a route that can't be worked out: today's note, `Couldn't work out levels 1–50, so Ask is back on …`.
- **The window:** at 150% the chips wrap above the range; the range's steppers keep their room (rule 12).

## Done when

- [ ] The `For` row with the trio on now and Plan's trios; a trio not on now picked shows its range, penalty and line - seen in main-ask-route-any.png (a new shot)
- [ ] Plan's `Its route →` lands with that trio picked - seen in main-ask-route-from-plan.png
- [ ] After a change on a trio not on now, `This is a look: …` - seen in main-ask-route-any-look.png (a new shot)

## Size

**About 60k:**
- **Engine, about 35k:** the route answer takes a trio key as well as the one on now. It reads the trio's levels and
  rank from `Members` and solves it with today's route.
- **Page, about 25k:** the chips, landing from `Its route →`, the look line, and three shots.

Plus the designer's review (about 100k). It stores nothing: if the user wants a planned trio's choice kept until it's
logged in, that is a stored route choice (the risky tier) and a question first.

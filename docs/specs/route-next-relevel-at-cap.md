# At the cap, the route is for your next relevel, and says which

**Draft** (routes-audit 11-26, designer). Beta: routes.

**Why:** at the cap Ask's route, Settings' trade line and the tour's numbers are "the next relevel", 1 to the cap. The
route's hours are worked out for the trio on now at the XP to level it has now (`TrackerService.RouteInputsFor`:
`TrioRankAt(trio, L)` for today's ranks). Reincarnating raises each class below rank 3 one rank, so every level of the
next relevel needs 10% more XP than the route counted; and Campaign's next run is often another trio. Ask's question
line says `Your route from 1 to 50 · RNG/ENC/BST at +30% XP to level` (or `+20%`), a number for a relevel that will be
at another penalty or another trio: a guess shown as a fact (rule 2), and two pages disagreeing (rule 14: Campaign
names the next run).

**Players:** the regular at 50 between relevels, planning the next one; anyone whose campaign rotates trios.

**Before** (no render: the review renders of Ask's From and To show Help since routes-help's shot, see
routes-audit-design.md): Ask at the cap reads `Your route from [1] to [50] · RNG/ENC/BST at +30% XP to level`, with
hours at +30%.

## What the player sees

- **With a campaign:** the route is for Campaign's next run, at the XP it will have after reincarnating:
  `Your next relevel, 1 to 50 · WAR/CLR/RNG (Campaign's run 12) at +20% XP to level`.
- **Without one:** the trio on now, one reincarnation on: `Your next relevel, 1 to 50 · RNG/ENC/BST after
  reincarnating, at +30% XP to level` (a class at rank 3 stays at 30%).
- Settings' trade line takes the same `At +20% XP` as Ask. Home's Farming card, if it shows the route, the same.
- Below the cap, unchanged: the relevel on now.

The engine picks the trio and its XP once (with `penalty-one-answer`'s rank); every page reads it.

## Done when
- [ ] At the cap with a campaign, Ask's route names Campaign's next run and its XP after reincarnating - seen in ask-route-at-cap.png
- [ ] At the cap without one, it names the trio on now one reincarnation on - seen in ask-route-at-cap-nocampaign.png
- [ ] Settings' trade line uses the same XP as Ask - seen in settings-how-you-play.png

**Severity:** should fix. **Holds 1.0:** no: the hours are off by one rank's 10% at most, and only between relevels.
If qa's audit filed the XP side, merge this into it.

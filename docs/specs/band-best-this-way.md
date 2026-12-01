# Home on routes keeps "your best", when one was played the same way

**Draft** (routes-audit 11-26, designer). The half of the signed-off yardstick that compare-by-band left out ("Not
built here: 'Your best played this way', the shared-usual footnote's player counts").

**Why:** the user's pick, 11-25 (routes-design, choices.html): the yardstick is "your usual band by band, **plus your
best when a relevel was played the same way**". Today's Home (off routes) leads with `6 min ahead of your best at D4`
and the race draws the best. On routes the best is gone from Home altogether: the verdict line says only `Your usual
there: 7.3 h`, the race has no grey dotted line, and the regular loses the number they race. At 1.0 everyone loses it.

**Players:** the regular with many finished relevels. A new player has no best and sees no change.

## Before

![Home on routes: the usual only](band-best-this-way/main-home-band.png)

## What the player sees

As signed off (routes-design, "Home, releveling", and its mock-up `routes-design/home-after.png`):
- The verdict's line: `6.4 h to 43. Your usual at these levels and difficulties: 7.3 h. Your best played this way:
  6.1 h (MNK/SHM/MAG).` The best shows only when a finished relevel played every stretch so far at the same
  difficulty (D0–D2 counting as one, as the route does); otherwise the sentence ends after the usual.
- The race: a grey dotted line, legend `Your best played this way: MNK/SHM/MAG`, at this trio's XP (as the race
  re-figures relevels today).
- The shared footnote under "Your time at each place": `shared: 5 players who share (you've been to Hate D0 once).`
  where a row carries the `shared` tag (its count is the other left-out piece).

**Reused:** the verdict line, `drawGhost`'s best line, `.legend`, the `shared` tag. **New:** none.

## Done when
- [ ] A relevel played D4 then D2 shows a best played the same way, named, beside the usual - seen in home-band.png
- [ ] With no such relevel, the sentence ends after the usual and the race has no best - seen in home-band-nobest.png
- [ ] The shared footnote names how many players stand behind a shared row - seen in home-band.png

**Severity:** should fix. **Holds 1.0:** no, recommended before it: History → Relevels still has the best, but Home is
where the regular races it.

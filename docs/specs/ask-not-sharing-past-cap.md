# Ask's wording for players who don't share, past the old cap

**Why:** kunark-cap gave Ask's past-50 answers a "not sharing" variant: "…your logs have no crawls there yet. Once
other players share, their places show here." It is shown whenever the shared numbers are missing from the answer,
which isn't the same thing as the player not sharing. Every copy downloads the community numbers, sharer or not
(site/privacy.html, "Updates and community numbers"; `CommunityFeed.On` is always true). So a player who doesn't share
reads exactly what a sharer reads, and that is true. The variant only shows in two cases, and it's wrong in both:
the numbers haven't arrived yet (first run, offline since install), or they arrived but don't cover the Where / Who
with picked (Ask's `communityGap`). "Once other players share" tells them nobody shares yet. Neither is the case,
and the side card says something else ("Not here yet: Pathfinder looks for them every 30 minutes", or "Players who
share don't cover the open world yet").

**Players:** everyone whose answer has no shared numbers in it: a new player in their first half hour, anyone
offline, and anyone with Where on Open world (or Who with not matched). A player who doesn't share, with the numbers
in, sees no change: their answers already read like a sharer's.

## What `a.community` means

`a.community` (the Ask answer's `Community`, `AskPage.BuildPoolSummary`) is set when the community numbers arrived and
cover this answer's slice. It says nothing about whether the player shares. With it missing there are two cases, and
the answer already tells them apart:
- **Not arrived:** no `a.community`, no `a.communityGap`.
- **Not covered:** no `a.community`, `a.communityGap` is "the open world" or "solo and grouped play apart".

race.js's `noRouteSub(shared, top)` already reads `shared` this way. It gets a third argument, `gap` (Ask passes
`a.communityGap`; Home has no gap, so Home always gets the not-arrived words).

## What the player sees

The heading, the bar, the hours and the `.muted` / `.sub` classes all stay as they are. Only the sentence after
"your logs have no crawls … yet." changes. "Kunark", "51 to 55", "12-08" and "50" come from the data, as today.

**Ask, where to level 50–55, no route** (`askLevel`, the `.h2` "No route past 50 yet" and the `.muted` line under it)
- Numbers in: unchanged. "Kunark opened levels 51 to 55 on 12-08, and neither your logs nor the players who share
  have crawls there yet. Ask fills this in as players level there."
- Not arrived. Before: "Kunark opened levels 51 to 55 on 12-08, and your logs have no crawls there yet. Once other
  players share, their places show here." After: "Kunark opened levels 51 to 55 on 12-08, and your logs have no
  crawls there yet. Other players' numbers haven't arrived yet."
- Not covered (Where: Open world). Before: as not arrived. After: "Kunark opened levels 51 to 55 on 12-08, and your
  logs have no crawls there yet. Players who share don't cover the open world yet." (Who with: "…don't cover solo
  and grouped play apart yet.", the words of the side card's line.)

**Ask, where to level 1–55, numbers to 50** (the sentence under the hours)
- Numbers in: unchanged.
- Not arrived. Before: "No route past 50 yet: Kunark opened levels 51 to 55 on 12-08, and your logs have no crawls
  there yet. Once other players share, their places show here." After: "No route past 50 yet: Kunark opened levels 51
  to 55 on 12-08, and your logs have no crawls there yet. Other players' numbers haven't arrived yet."
- Not covered: "…your logs have no crawls there yet. Players who share don't cover the open world yet."
- With crawls to 52, the same, with "No route past 52 yet" and "no crawls past 52 yet", as today.

**Home at the old cap, leveling, no route** (`levelingHero`'s `.sub`, the same function)
- Numbers in: unchanged.
- Not arrived. Before: "…your logs have no crawls there yet. Once other players share, their places show here."
  After: "…your logs have no crawls there yet. Other players' numbers haven't arrived yet."

**Below the cap, the same two cases** (the same cause, one line each, so 40–50 and 50–55 explain a missing number
the same way)
- No crawls at all (`askLevel`, "No crawls between levels 20 and 30"). Before, both cases: "Your logs have nothing
  at these levels. Once other players share, their places show here." After, not arrived: "Your logs have nothing at
  these levels, and other players' numbers haven't arrived yet." Not covered: "Your logs have nothing at these
  levels, and players who share don't cover the open world yet." Numbers in: unchanged.
- Some levels with no numbers ("No numbers from level 23 to 25: …"). Not arrived: unchanged ("your logs have no visit with
  a rate there, and other players' numbers haven't arrived yet"). Not covered. Before: the same words, which say
  the numbers haven't arrived when they have. After: "your logs have no visit with a rate there, and players who
  share don't cover the open world yet, so the hours leave those levels out."

**Checked and unchanged** (as a player who doesn't share, with the numbers in and without them)
- Best farm at 55: "Other players answer this one" and "It shows here once 2 players have farmed at this level since
  the patch" ("enough players" without numbers). "Other players" already leaves the player out. True for both.
- The pool tile ("Players who share · open world, solo"), "Shared numbers don't cover the open world yet.", "Not
  enough players at these levels yet.": shown only when numbers arrived. True.
- The penalty line, difficulty and compare cards, You against players who share, Damage ("needs players who share"),
  the Where this answer comes from card, When others share: nothing there says or assumes that the player shares.
  "Your own shared runs are left out of theirs" shows only to a sharer (`leftYouOut`).

**States:** nothing yet and too little are the not-arrived and numbers-in rows above. Waiting: when the numbers
arrive the answer redraws with the numbers-in words, nothing blanks. Wrong (offline): the not-arrived words, which
are true until the first download. The window: one sentence in an existing wrapping line, so narrow and 150% are as
today.

## Done when
- [x] Ask 50–55 with no numbers says "Other players' numbers haven't arrived yet." and not "Once other players
  share" - `AskPastTheCapWithoutTheNumbersSaysTheyHaventArrived`
- [x] Ask 50–55 on Open world with numbers that don't cover it says "Players who share don't cover the open world
  yet." - `AskPastTheCapOnTheOpenWorldSaysTheSharedNumbersDontCoverIt`
- [x] Ask 1–55 with numbers to 50 and none arrived: "No route past 50 yet: … Other players' numbers haven't arrived
  yet." - in `AskFrom1To55GivesHoursToLevel50InGreyAndTheTwoPartPenaltyLine`
- [x] Home at 50 after launch with no numbers: "Other players' numbers haven't arrived yet." - in
  `HomeAt50AfterLaunchIsLevelingTowards55WithNoRouteYetAndNoExtraXp`
- [x] Below the cap, no crawls and Open world: "Your logs have nothing at these levels, and players who share don't
  cover the open world yet." - `AskWithNoCrawlsOnTheOpenWorldSaysTheSharedNumbersDontCoverIt`
- [x] "Once other players share" appears nowhere in web/js - the page tests above, and a search of the folder
- [x] Below the cap, a level with no numbers and Who with not covered: "players who share don't cover solo and grouped play apart yet, so the hours leave…" - `AskWithALevelMissingAndSoloAndGroupedApartSaysTheSharedNumbersDontCoverIt`

## Reviews
- architect: no must fix; 1 should fix (no test for the warning line's not-covered words or the Who with gap): fixed, `AskWithALevelMissingAndSoloAndGroupedApartSaysTheSharedNumbersDontCoverIt`. The hand-set `communityGap` in the fixtures matches what `AskPage.Build` writes.
- designer: no must fix, no should fix; the wording matches "What the player sees" in every state. Its idea (the same missing test) is the architect's fix above.

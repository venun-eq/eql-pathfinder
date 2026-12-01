# Like you play stops bouncing between difficulties

**Why:** Ask -> Your route (beta), Like you play, read "Kedge D2, Guk D1, Keep D2, Keep D1, Lair D2, Fear D1, Fear D0, Hate D4": each level took the difficulty your last three relevels played most, so a mixed history flipped level by level. (User question 11-25: "It bounces difficulties a bunch, why?")
**Players:** anyone with a finished relevel whose difficulties varied.

## What the player sees
Before: levels 20-22 D2, 23 D1, 24-29 D2, 30 D1, 31-33 D2 gives a route that hops D2, D1, D2, D1, D2.
After: the one-level D1 flips take their neighbours' D2, so the route holds D2 across 20-33. A switch stays where your relevels hold the new difficulty for three levels or more (D2 to 29, then D4 from 30 to 40 stays as two stretches).
A past relevel's reinc token run (a single crawl at one of the token's places) doesn't set the difficulty of its levels: they take the difficulty of the nearest level you played.

On this PC's data (11-25, 35 to 50): before, "Kedge D2, Guk D1, Keep D2, Keep D1, Lair D2, Fear D1, Fear D0, Hate D4"; after, Castle of Mistmoore D4 35-36, then D2 at Guk, Kedge Keep, Nagafen's Lair, Fear and Hate to 50: one switch, where the past relevels left D4. The cards and legs draw as before.

![Like you play on this PC's data, after](like-you-play-bands/after.png)

The rule, in words: Like you play keeps the difficulty you usually played each level at, then a stretch of one or two levels takes the longer neighbour's difficulty (the earlier one on a tie; the first or last stretch takes its only neighbour's), shortest first.

## Done when
- [x] A one- or two-level stretch between two longer ones takes the longer neighbour's difficulty - `LikeYouPlayFoldsAShortFlipIntoItsLongerNeighbour`
- [x] Stretches of three or more levels stay; a one- or two-level first or last stretch takes its only neighbour's - `LikeYouPlayKeepsLongStretchesAndFoldsAShortEndIntoItsNeighbour`
- [x] The shortest stretch folds first - `LikeYouPlayFoldsTheShortestStretchFirst`; a history shaped like the user's holds one difficulty - `LikeYouPlayHoldsOneDifficultyOnAMixedHistoryLikeTheUsers`
- [x] An alternating history settles into long stretches, none of one or two levels inside the route - `LikeYouPlayHasNoShortStretchInsideTheRoute`
- [x] A past relevel's token run (a single crawl at a place the token listed that day) casts no vote for its levels; they take the nearest played level's difficulty - `ALairTokenRunIsASingleRunAndDoesNotSetTheDifficultyOfItsLevels`

## Edge cases
- A leg of one crawl at a listed place counts as a token run (legs carry no token line); two or more crawls there are a stretch you played.
- Levels a relevel never played stay unlisted; stretches run over the levels that have a difficulty.
- One finished relevel: its own stretches are smoothed the same way (a one-level D1 inside D2 reads D2).
- A tie between two neighbours of equal length goes to the earlier one.
- Every level a token run (nothing to follow): Like you play gives no difficulties, and the route is Balanced's.

## Not doing
- Token places and pins (branch token-runs); the three-relevel vote itself is unchanged.

## Reviews
- architect: no must fix; should fix: the ends rule (decided: fold short ends), a test on the user's history, shortest-first untested; all fixed in the commit that follows this one in git log
- architect: (second review, token runs) one must fix, the fill read its own fills (snapshot, with a test between two difficulties); should fix: all-NoVote returns null; debt 78e7926 (TokenLines in PlayedBy); fixed in the commit that follows this one in git log
- designer: no must fix. Rendered this PC's data in an isolated copy (after.png): D4 35-36, then D2 to 50, no bounce; cards and legs as before. Fixed the wording: this spec (the token-run rule, the user's own after, the all-token edge), the release note (the game's "reinc token", what the token run's levels take) and calculations.md (the folding and token runs). Idea: the card's "Each level at the difficulty your last relevels used" could read "The difficulties your last relevels used, in long stretches"

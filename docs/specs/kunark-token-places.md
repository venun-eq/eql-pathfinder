# The reinc token's places on Kunark day

**Built** (11-29): Kunark's entry in `Expansions.All` lists its 8 places by the game's zone names; from 12-08 the
token's card, its ◆ marks and its stops on the route fit to them. A non-buyer keeps Classic's 8 (the existing
`ANonBuyersTokenOnTheTenthOfDecemberFitsToClassicsPlaces`). No version raise: the list is read only when a route is
drawn (the `TokenPlaces` doc).

**Why:** From 12-08 the route knows no places for the reincarnation token: Kunark's entry in `Expansions.All` has
none, and `RouteShape` reads the newest expansion's list for the day (`?? []`). Ask's token card, its "any 5 of
these 8 places", the `◆` marks and the token's stops on the route then have nothing to fit, for every relevel,
1 to 50 included, until a release fills the list in. kunark-cap left it to routes-you-can-shape, which shipped
without it (no row held it).

**Players:** everyone on the beta (and on 1.0) who reincarnates after 12-08. A player who hasn't bought Kunark keeps
Classic's 8: kunark-owned-answer makes `RouteShape` read the player's list, not `Expansions.All` (kunark-owned, 11-29).

## Kunark's token places (the user, 11-29)

Chardok, Karnor's Castle, Sebilis, Charasis (Howling Stones), Kaesora, City of Mist, Nurga, Droga. Map each to the
zone names the log and the game files use (game-data skill); check whether "Sebilis" is the zone the Classic list calls New Sebilis or another one.

From the game's `Resources\ZoneNames.txt` (11-29): Chardok, Karnor's Castle, **The Ruins of Sebilis** (id 89: the
old ruins; New Sebilis Expedition is id 99, a Classic crawl and not on either list), **Howling Stones** (Charasis),
Kaesora, The City of Mist, The Mines of Nurga, The Temple of Droga. Classic's list uses the same full names ("The
Ruins of Old Guk"), and `RouteShape.SamePlace` strips " Expedition" and difficulty the same way for both.

**Left to 12-08:** no log has a Kunark crawl's "You have entered" line or the token task's Kunark lines yet. If the
game names a crawl differently there (say "Ruins of Sebilis Expedition"), the token's lines won't tick that place off;
one line here then, checked against the first log of 12-08.

## Proposal (before the list was known)
- On 12-08, read the token task's lines in a log (`Dungeon Crawler's Reincarnation Token`) for Kunark's 8 places
  and fill in the entry; a release the same day. If the game keeps the Classic list, Kunark's entry repeats it.
- Until then, the route keeps the Classic list past 12-08 rather than none, if the architect agrees that a wrong
  list for a day is better than no token at all (the token's lines in the log show what's done either way).

## Done when
- [x] On 12-09 the route fits the token to Kunark's places - `RouteRunTests.ATokenOnTheNinthOfDecemberListsKunarksEightPlaces`
  (12-09 lists Kunark's 8, 12-07 still Classic's, New Sebilis not among them)

## Cases that have bitten (docs/quality.md)
- A date boundary: tested on both sides (12-07 23:00 and 12-09).
- A non-buyer: the list follows the player's answer, already tested.
- Record equality over a list: `KunarkCapTests` compared the whole Kunark record, now by name, day and cap.

## Where
- `src/EqlPathfinder.Engine/Tracking/Expansions.cs` (`All`), `Analysis/RouteShape.cs` (the day's list, line ~618)

**Tier:** small, est. 80k. **Waits for:** nothing. **Holds 1.0:** yes (the user, 11-29).

## Reviews
- architect: (Sonnet, 11-29) no must fix; confirmed no version raise (the list is read only when a route is drawn; `Ownership.Key` and the community job don't read it). Should fix: the token card's chips had no short names for the new places. Done: `ReincToken.ShortName` drops "Ruins of", "Mines of", "Temple of" (Sebilis, Nurga, Droga) and keeps "City of Mist"; rows added to `TheTokensPlacesHaveShortNames`.
- designer: not needed, the card, chips and ◆ marks are drawn as before; only the eight names in them change, as the user gave them.

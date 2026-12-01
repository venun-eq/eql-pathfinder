# Ask's route cards say what each route does

**Why:** Report 11-25 (0.10.38): "Most motes" and "Balanced" both say "D4 all the way" with wildly different numbers.
Cause: the words read only the last level with D4 (`highTo`), so D3 early and D4 at the top read like D4 throughout.
Then the first fix guessed "fastest elsewhere", which is false (Balanced plays D0-D3 at other levels).
**Players:** anyone on Ask -> Your route (beta).

## What the player sees
One rule, naming the difficulties the route really plays (levels with no numbers are skipped):
- D4 at every level: "D4 all the way". One or two levels off D4: "D4 all but 40".
- D4 from the start up to a level: "D4 to 40, then D3" (or "then D1–D3" when the rest mix).
- Else the D4 ranges: "D4 at 39–43, 46–50 · D2 elsewhere" ("D1–D3 elsewhere"); over three ranges: "D4 at 30 of 49 levels · D2 elsewhere".
- No D4: "D3 all the way", "D0–D2 all the way". Fastest's card reads the same way.
- Balanced with the same words as Most motes but other places: "D4 all the way, quicker places 39–50".
Level ranges use en dashes, as the token chips do. Two routes share words only when they play the same difficulties at the same levels, or say where they differ.

## Done when
- [x] A route's words name the difficulties it plays by the rule above - `RouteWordsReadEveryLevelNotTheLastD4`
- [x] Same words, different places add where - `SameWordsDifferentPlacesSayWhereTheyDiffer`
- [x] The three cards' `words` come from it (Fastest too) - `TheBetaAddsTheRouteInForceAfterSettings` (fixture: "no levels on the way", which the old words couldn't say)

## Edge cases
- Gaps (levels with no numbers) are skipped, not counted as another difficulty. No levels at all: "no levels on the way".
- A row of the switch table keeps `SwitchWords` (it is a switch level by definition).

## Where
`RouteShape.RouteWords`, `WordsWhereItDiffers`; `TrackerService.Queries.cs` (choices). `highTo` (row tags) is unchanged.

## Reviews
- architect: one must fix (no test that the cards use the words), fixed; should fixes (words that guess 'fastest', long words) fixed with the designer's wording; debt 2d6f8b9 (switch table tags by highTo)
- designer: must fix 'fastest elsewhere' is false, named the real difficulties; en dashes, same-words-different-places, release note, Fastest's words: all done

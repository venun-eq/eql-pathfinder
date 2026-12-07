# The quickest route is the default

**Why:** Pathfinder's motto is "relevel faster", and design.md rule 8 says the default is the cheapest way to what the
player asked for, time first. The routes beta breaks it: the tour preselects "Like I play (recommended)", the beta
notice's gold button is Like I play, and a player who never picks gets Like you play (or Balanced, before a finished
relevel). The review of 12-01 (N5) saw Like I play at 6.3 h recommended beside Fastest at 4.8 h for the same 53 T5-eq.
The owner, 12-01, decision (2): "Okay": the quickest is the default, and Like I play shows its price. Gate: beta
(routes leave the beta with release-1-0). Release: minor, because what the default means changes. Holds 1.0.

Out of scope: the unit's name (T5-eq stays; majors-not-t5eq is its own row), and a price on Balanced and Most motes
(their hours already sit beside Fastest's on every card).

## What the player sees

### The rule, in one line

The route in force is **Fastest** unless the player picked another way. Like you play is a choice like Balanced and
Most motes, and wherever it is offered with numbers it says how much longer it takes than Fastest: `+1.5 h over
Fastest`. The order everywhere is the default first, then the trades away from it: **Fastest, Balanced, Most motes,
Like you play, See the world**.

### Who changes, and who doesn't

| The player | Before | After |
|---|---|---|
| Never picked (Later on the notice, Next in the tour without a click, or never asked) | Like you play with a finished relevel, else Balanced | **Fastest.** Home's route line reads `Your route: Fastest` |
| Picked Like you play (tour, notice, Settings or Ask) | Like you play | **Kept.** Ask and Settings now show its price |
| Picked Like you play, no finished relevel yet | Balanced until one finishes | Fastest until one finishes (the fallback is the default) |
| Picked Most motes, Balanced, Fastest, See the world or a row of Ask's table | That | Unchanged |
| Fastest from here on Home (this relevel only) | That | Unchanged |

An explicit choice is kept: rule 9 says a choice shows that it's chosen, and nothing in the stored settings tells a
considered click from a click on the gold button, so any reset would also overwrite players who meant it. The price
beside it on Ask and Settings is what turns that choice back into an informed one. A word a later version writes, which
this version doesn't know, reads as Fastest (today it reads as Like you play, and Balanced in `RouteStrategies.Resolve`).

### 1. The tour's How you level step (welcome.html, `HOW` and `renderHow`)

Before: [tour-before.png](time-first-default/tour-before.png) - Like I play (recommended)
first and preselected, then Most motes, Balanced, Fastest.

After: [tour-after.png](time-first-default/tour-after.png). Same heading, lead
and cards (`.choice`, `.opt`, `.sel`); the order and the preselected card change:

| Card | Second line |
|---|---|
| `Fastest (recommended)` (preselected) | `The quickest places at each level · ≈ 7.5 h, 175 T5-eq` |
| `Balanced` | `D4 while it pays, then fastest · ≈ 8.9 h, 342 T5-eq` |
| `Most motes` | `D4 all the way · ≈ 11.5 h, 583 T5-eq` |
| `Like I play` | `Follows your relevels; Fastest until you've finished one` (no numbers: a new player has none of their own) |

As today, only a click writes anything, and the numbers come from the players who share (`howFoot` unchanged). Next
without a click now leaves the player on Fastest, which is what the preselected card said.

### 2. The beta notice on Home (notices.js, `how-you-level`)

Before: [notice-before.png](time-first-default/notice-before.png) - gold `Like I play`,
then Most motes, Balanced, Fastest, Later.

After: [notice-after.png](time-first-default/notice-after.png).

- Title unchanged: `New in the beta: your route` (`New: your route` once routes are for everyone).
- Text: `Home now compares each stretch of levels with your usual at the same difficulty. Until you pick, your route
  is Fastest. How do you like to relevel?` For everyone: `Pathfinder now plans each relevel as a route and compares
  each stretch of levels with your usual there. Until you pick, your route is Fastest. How do you like to relevel?`
- Buttons: **`Fastest`** (gold, primary) · `Balanced` · `Most motes` · `Like I play · +1.5 h` · `Later`.
- `Like I play` shows only with a finished relevel (before one, it is Fastest). Its price follows the time rule
  (rule 27, `timeWords`): `+40 min`, `+1.5 h`. When it rounds to even, or Like you play is the quicker, the button is
  `Like I play` alone: a thing that costs nothing says nothing.

### 3. Ask's route cards (askroute.js, `routeCards`)

Before: [ask-cards-before.png](time-first-default/ask-cards-before.png) - Like you play first, showing `Pick to see` until picked; then Most motes, Balanced, Fastest, See the world.

After: [ask-cards-after.png](time-first-default/ask-cards-after.png) (a player who picked Most motes). The same `.rcards`/`.rcard`,
in the order Fastest, Balanced, Most motes, Like you play, See the world. Like you play always shows its numbers, like
the others, with its price under them in `.ak`:

```
Like you play
The difficulties your last relevels used, in long stretches
8.7 h · 234 T5-eq
+1.5 h over Fastest
```

- No price line when it rounds to even or is quicker (as above).
- Picked with no finished relevel (the card shows then, from the saved word the page data sends beside the one in
  force: `savedChoice` is `likeYouPlay`, `choice` is `fastest`): gold, second line `Fastest until you've finished a
  relevel`, Fastest's numbers, no price. Settings shows Like you play pressed. Fastest's own second line, when the
  engine has none, is `The quickest places at each level`.
- A player who never picked sees Fastest gold (`.on`), and the line beside Use this route stays `Home follows it.`
- The numbers are for what was asked: the same range, the trio's XP penalty, pins and token places as the other cards.

### 4. Settings → How you play → How you level (settings.js, `howYouLevelRow`)

Before: [settings-before.png](time-first-default/settings-before.png) - buttons Like you play,
Most motes, Balanced, Fastest; the hint lists the three cards' hours and leaves Like you play out.

After: [settings-after.png](time-first-default/settings-after.png), drawn for a player with no finished relevel, so Like you play has no numbers yet. Same `.seggroup`.

- Buttons: `Fastest` · `Balanced` · `Most motes` · `Like you play` · `See the world` (when shown) · `Yours: <row>`
  (when saved).
- Hint, same order, with Like you play and its price when there's a finished relevel: `Fastest 7.2 h, 180 T5-eq ·
  Balanced 8.4 h, 355 T5-eq · Most motes 10.9 h, 583 T5-eq · Like you play 8.7 h, 234 T5-eq (+1.5 h over Fastest).
  Pin dungeons in Ask.` The `At +N% XP:` lead stays.
- A player who never picked sees Fastest pressed.

### 5. Help → How your route is picked (index.html `#help-routes`)

After (words only, no picture): the list in the same order:

- **Fastest**: the fewest hours, at every level. Your route until you pick another.
- **Balanced**: (unchanged)
- **Most motes**: (unchanged)
- **Like you play**: the difficulty you chose at each level in your own relevels, Fastest until you've finished one.
  Ask and Settings show how much longer it takes than Fastest.
- **See the world**: (unchanged)

The engine's `route.help.example` (`#routesExample`) is checked against these words: an example that names the route
"you get" names Fastest.

### Everywhere else the choice shows

Home's `Your route: <name>`, the overlay's route and History's routes take the choice in force, so they change with it
and need no words of their own. Home's `Fastest from here` is unchanged.

### States

- **New, log just turned on:** the tour preselects Fastest; no Like I play button on the notice; no Like you play card
  in Ask.
- **The regular, never picked:** the route becomes Fastest; Home's line says so; the notice (until answered) says
  `Until you pick, your route is Fastest.`
- **The regular, picked Like you play:** kept, priced on Ask and Settings.
- **Waiting:** Like you play's card fades with the others while an answer is on its way (`.rans.stale` unchanged).
- **Not sharing / few sharers:** the tour's numbers stay from players who share, and the step shows no numbers
  without their file (unchanged).

The after pictures are mock-ups: the demo log, rendered with the build's web folder changed by [mock-edit.mjs](time-first-default/mock-edit.mjs). Like you play's numbers there (Fastest + 1.5 h,
×1.3 T5-eq) are made up.

## For the engineer

- `RouteShape.InForce`, `RouteStrategies.Resolve` and `RoutePrefs.Choice`'s default: no word, an unknown word, and
  Like you play without a finished relevel all read as Fastest.
- `RouteStrategies.All` and the cards: Fastest, Balanced, Most motes, then Like you play and See the world.
- Like you play's hours, T5-eq and price over Fastest come from the engine with the cards (one engine answer per shown
  number: the page never subtracts), whenever there's a finished relevel, chosen or not.
- The tour's preselect (`howChoice ?? "fastest"`), `HOW`, the notice's buttons and text, Settings' row and Help.
- DevSnapshots: the demo route gets Like you play's numbers, and the shots below show it.

## Done when

- [x] The tour preselects Fastest (recommended), first, then Balanced, Most motes, Like I play with "Fastest until you've finished one" - seen in welcome-how-you-level.png
- [x] The notice's gold button is Fastest, its text says "Until you pick, your route is Fastest.", and Like I play carries its price - seen in main-home-beta-notice.png
- [x] Ask's cards run Fastest, Balanced, Most motes, Like you play; Like you play shows its hours, T5-eq and "+… over Fastest" without being picked - seen in main-ask-route-draft.png
- [x] Settings' How you level starts with Fastest, and its hint lists Like you play with its price (a new shot on the demo route, which has finished relevels) - seen in main-settings-how-you-play-regular.png
- [x] Help lists Fastest first with "Your route until you pick another." - seen in main-help-routes.png
- [x] A player who never picked has Fastest in force: Ask's Fastest card gold - seen in main-ask-route-new-player.png - and in the beta Home's kind line reads "Your route: Fastest · Change →" (not "Counting motes") - seen in main-home-route-line.png
- [x] Like you play picked with no finished relevel: Ask shows its card gold, "Fastest until you've finished a relevel", Fastest's numbers, no price; Settings shows it pressed - seen in main-ask-route-like-no-relevel.png

## Reviews

- designer: checked all seven shots against "What the player sees"; order, words, prices and the gold card match. Fixed the release note ("In the routes beta"). Must: Like you play picked with no finished relevel had no gold card (rule 9); Home's kind line kept the old default's reason. Should: Fastest's empty second line. All three fixed in bdc72f58, with main-ask-route-like-no-relevel.png and main-home-route-line.png; the idea about the gold card's "less than Most motes" went to the queue's Inbox.
- architect: the default, the order and the engine's price over Fastest are right and proven in the engine; the changed tests follow the spec. Must: page tests for Ask's cards and the notice's buttons, added in TimeFirstDefaultPageTests. Should: a test that route.like is null with no finished relevel, added. Renamed a misnamed test. Its debt line for the unbuilt Ask card was removed when the card was built (savedChoice keeps the saved word; the route in force stays Fastest), a small change the lead read.

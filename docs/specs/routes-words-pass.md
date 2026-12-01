# Routes' words agree: Home's route line, its legend, the splits ahead, the tour, Help and past 50

**Small, one step up for the tour (line 5).** Beta: routes. Holds 1.0 (the user, 11-29). From the routes audit (11-26,
designer), with two Inbox rows folded in: splits-ahead-usual (routes-explore review, 11-26) and kunark-noroute-words
(route-kunark-day-one review, 11-29). Designed 11-30 against main at f9958e1f (0.10.55): every line below was checked
against the code as it is today, and none of the seven has shipped yet.

**Why:** each line is a place where two parts of the app say different things about the same route, or say
something that isn't true. A new player reads the tour, Home and Help on day one, and a Kunark buyer reads the past-50
words on 12-08.

**Players:** everyone on routes. The new player reads the tour and Help first. The Kunark buyer at 51 reads line 7.
Not sharing: lines 5 and 7 say what happens without the shared numbers.

## Before

![Home on routes, from the user's own data](routes-words-pass/main-home-band.png)

![The tour step](routes-words-pass/welcome-how-you-level.png)

![Help, the routes card beside the relevels card](routes-words-pass/main-help-routes.png)

## What the player sees

![Home with lines 1-3 fixed](routes-words-pass/words-after.png)

*The after picture is the same page with the three strings changed by hand. It doesn't show line 4 (the splits
ahead): the words are below, and a render after the build checks them.*

### 1. Home's route line names the levels it covers

`home.js` `routeLine`, the `how` words for a route ahead of one run.

- Today: `Your route: Like you play (D2 all the way) · Change →` on a relevel played at D4 from 1 to 35, now at 43.
  The words describe only the route ahead, so they contradict the strip above them.
- After: `Your route: Like you play (D2 to 50) · Change →`. One run reads `D<d> to <its To>`, as each run of two or
  three already does (`D4 to 40, then D0 to 50`). "All the way" leaves this line.

*Changed from the draft:* the draft kept "all the way" when the route ahead starts at 1. `D4 to 50` is true there
too, and one way of writing it is one case fewer. The tour's `D4 all the way` stays: it describes a whole relevel.

### 2. The ◆ legend whenever the strip has a ◆

`home.js`: the legend under the strip in the leveling hero on the band path (today `dashed = your route ahead` plus
the dotted try words), and the not-played-yet hero's legend (today `… · ◆ counts toward your next reinc token`, with
no count).

- Today, the band path: `dashed = your route ahead`, while the strip, Next and "Your time at each place" mark Plane
  of Fear D2 ◆ and Plane of Hate D2 ◆.
- After, both paths: `dashed = your route ahead · ◆ counts toward your next reinc token (5 of 8 places)`, the ◆ part
  only when a stop on the strip has `token`. The dotted try words stay between the two when there is a try. The count
  is the one Ask's token box reads (`Next reinc token: 5 of 8`, askroute.js, from the route answer's token done and
  needed), never figured on the page. Without that count, the words end at "token".
- One helper draws the legend for both paths, so they can't drift apart again.

### 3. `Your route →` on the XP per kill tile

`home.js` `paceTiles`, the link at the end of the tile's text.

- Today: `Ask's route →`, two lines under `Your route: … Change →` and beside "to go on your route" in the hero.
- After, on routes (`bandOn`): `Your route →`, same target (Ask's Your route tab). Off routes: `Ask's route →`, as
  today, until routes leave the beta.

### 4. The stretches ahead in "Your time at each place" read as the route's estimate

`home.js` `bandSplits`: the `ahead` rows, the card's dim line, and the `shared` tag's title.

- Today: the faded rows after `now 43` put the route's hours under `Usual (h)` (`≈ 0.4`, `≈ 1.6`). They are the
  route's estimate for this trio, not a usual (rule 20). On a try's row (main-home-band-try.png, routes-explore review)
  the column claims a usual at a place where the overlay says `no usual yet` (rule 2).
- After: the estimate moves to `You (h)`, as `≈ 0.4` in the faded row: your time there, projected, as the race chart's
  "You · dashed = projected" already does. `Usual (h)` reads `·` and `+/−` stays blank on those rows. The dim line
  under the heading: `Hours at each stretch against your usual there, at the difficulty you played it; faded, your
  route ahead.`
- On an ahead row the `shared` tag's title reads `These hours are from players who share` (today every row says "Your
  usual here is from players who share").

```text
Place · levels                    You (h)   Usual (h)    +/−
Kedge Keep D2 39–43                 1.1        1.2      −8 min
now 43                              6.4         ·
Kedge Keep D2 43–44               ≈ 0.4         ·               (faded)
Ruins of Old Guk D2 44–46 [try]   ≈ 0.5         ·               (faded)
Plane of Fear D2 ◆ 47–49          ≈ 0.8         ·               (faded)
```

### 5. The tour's cards carry the numbers its foot names

`welcome.html`, the How you level step (`HOW`, `renderHow`, the foot `<p class="small">`), and `WelcomeWindow.xaml.cs`.

- Today: the foot says `From players who share, with no XP penalty.` and no card has a number (rules 1 and 28).
- After, with the community file on this PC:
  - `Like I play (recommended)` · `Follows your relevels; Balanced until you've finished one` (no numbers: it
    follows the player)
  - `Most motes` · `D4 all the way · ≈ 11.5 h, 583 T5-eq`
  - `Balanced` · `D4 while it pays, then fastest · ≈ 8.9 h, 342 T5-eq`
  - `Fastest` · `The quickest places at each level · ≈ 7.5 h, 175 T5-eq`
  - Foot: `From players who share: levels 1–50, with no XP penalty.`
- Every number names its unit (the draft's `342` and `175` had none: rule 1). Times by `timeWords` (rule 27).
- The numbers are the engine's: the three choices' routes solved from the players who share alone, at no XP penalty,
  from 1 to the highest level they cover (50 today: the foot names the engine's levels, never a literal), posted to
  the tour as a message of its own. Without a community file on this PC: the cards as today, and no foot.
- Waiting: the cards draw at once without numbers, and the numbers and the foot join them when the message comes.
  Nothing blanks.
- *Why a step up:* the tour gets no route numbers today, so this line needs an engine answer and a message, not only
  words. It is the request's own line, so it stays in (For the user, 2).

### 6. Help stops saying hours aren't forecast

`index.html`, the "Your relevels, like-for-like" card's `<p class="small">` (give it an id); `help.js`
`renderHelpRoutes` sets its words by the same beta switch that shows the routes card.

- Today: `Pathfinder doesn't forecast hours for a trio. How fast one levels depends on what each class does with the
  other two, so a trio you haven't played can't be measured from the ones you have. Ask's hours by place come from
  crawls, yours and the community's.` On routes, Home forecasts `≈ 3.5 h to go on your route` for any trio.
- After, on routes: `Hours to go on Home are your route's estimate: your usual at each stretch, across all your trios,
  re-figured for this trio's XP penalty. Where your visits are thin, players who share fill in.` (routes-design,
  "Usuals across your trios".)
- After, off routes: `Ask's hours by place come from crawls, yours and the community's.` Off routes, Home also shows
  `≈ … to 50 by Ask's route` on a relevel not played yet, so the first two sentences are false there too.
- The card's first line stays: `History → Relevels compares the relevels you played, never trios you haven't.`

### 7. Past 50, the no-route words say what a route needs

`race.js` `noRouteSub` (used by Home's leveling hero and by Ask's Your route), and `ask.js` where Ask adds a
sentence after it.

- Today, with the shared numbers: `No route past 50 yet: Kunark opened levels 51 to 55 on 12-08, and neither your logs
  nor the players who share have crawls there yet.` False for a player at 51 who has crawled there: a route needs a
  few crawls at a place, not one. Ask then adds `Ask fills this in as players level there.`
- After, with the shared numbers: `No route past 50 yet: Kunark opened levels 51 to 55 on 12-08. A route there needs a
  few crawls at a place, yours or from players who share.` Ask's added sentence goes: this one says it.
- After, without them: `… on 12-08. A route there needs a few crawls at a place in your logs. Players who share don't
  cover 51–55 yet.` or, before the shared numbers arrive, `… Other players' numbers haven't arrived yet.`
- Past a level that has a route (`top` above 50), `there` reads `past 52`, as today: `A route past 52 needs a few
  crawls at a place, …`.
- Agrees with kunark-day-one-pace, which keeps this line on its 50 → 55 card and adds an (i) saying a place gets hours
  once it has been played enough times at those levels. That branch owns the card; this one changes only the words
  `noRouteSub` returns and Ask's sentence after them.

### Reused, and new

Reused: `.dim`, `.splitmini`, `.tag`, the `.opt` radio cards, `.small`, `infoTip`, `timeWords`. New: one legend helper
(line 2), the tour's numbers message (line 5), an id on Help's relevels line (line 6). No new class.

## Done when
- [x] The route line says `D2 to 50`, never "all the way" - seen in main-home-band.png
- [x] The ◆ legend with its count shows on the band path whenever the strip has ◆ - seen in main-home-band.png
- [x] The not-played-yet hero's ◆ legend has the same count - a test, `TheNotPlayedYetHeroCarriesTheTokenCountToo`
  (main-home-unplayed.png draws the farming card, so no shot shows it)
- [x] The XP per kill tile links `Your route →` on routes - seen in main-home-band.png
- [x] The rows ahead in "Your time at each place" carry `≈` hours under You (h) and `·` under Usual (h), and the dim
  line names the route ahead - seen in main-home-band.png
- [x] A try's row ahead shows no usual - seen in main-home-band-try.png
- [x] The tour's three cards carry `≈ h, T5-eq` and the foot names levels 1–50 - seen in welcome-how-you-level.png
- [x] Without a community file, the tour's cards have no numbers and there is no foot - a test (the engineer names it)
- [x] Help's relevels card, on routes, says hours to go are your route's estimate - seen in main-help-routes.png
- [x] Past 50 with no route, Home and Ask say `A route there needs a few crawls at a place, yours or from players who
  share.` - seen in main-home-kunark-day-one.png; Ask's words by a test,
  `PastFiftyWithTheSharedNumbersSaysARouteNeedsAFewCrawls` (the same `noRouteSub` as Home's shot)

## For the user

Choices design.md doesn't settle. Each is taken as recommended, the cheapest to change later, and the build goes
ahead on it.

1. **"A few crawls" or a number?** Line 7 says "a few", the request's words; kunark-day-one-pace's (i) names a number
   of times. *Recommended:* "a few" now; once the engine hands the route's threshold to the page, both lines name the
   same number.
2. **The tour's numbers need an engine answer**, which takes this branch past Small. *Recommended:* keep them (they
   are the request). The cheaper fallback, if the budget says no: drop the foot, so no line stands without a number.
3. **Off routes, Help's relevels line** loses its two false sentences rather than gaining new ones. *Recommended:* as
   here, since off routes ends at 1.0.

## Not this change

- **kunark-day-one-pace's gap title** on its 50 → 55 strip reads `No numbers at 51–55 yet: nobody has played them, in
  your logs or from the players who share.` It makes the claim line 7 removes, and its own spec says Pathfinder can't
  know that (rule 2). For that branch's review: `No numbers at 51–55 yet.`
- On routes, Home still says "Ask's route" where line 3 doesn't reach: `≈ … to 50 by Ask's route` on a relevel's card
  without a route strip, and "like Ask's route" on Your relevels. One word for the route everywhere on routes is a
  pass of its own.

**Severity:** should fix. **Holds 1.0:** yes; every line is something a new player reads on day one.

## Reviews

- designer: no must fix. Two should fixes, both done: the tour's `≈ 7.5 h, 175 T5-eq` stays together at a line's end
  (no-break spaces, so "≈" never parts from its numbers), and the release note is three bullets with the past-50 words
  marked "For everyone". The two shots that are missing (the not-played-yet legend, Ask past 50) are words drawn by
  helpers a shot already shows, so a test each is enough. Not this change, in the queue's Inbox: Home's banner says
  "Your route says D4 to 36" at level 36 above a route line that says D2 from there; Help and Home could say "the XP
  penalty of the classes and race you're on" for "this trio's XP penalty".
- architect: one must fix, done: the not-played-yet hero's ◆ count had no test, and the old words would have passed
  (`TheNotPlayedYetHeroCarriesTheTokenCountToo` sends the strip fixture's message with the token's count). Should fix:
  the tour's `tourMinutes` copies core.js `timeWords`, now a line in docs/debt.md. Noted: the build changed what one
  test means. A hole in the shared numbers at level 20 gave the tour no numbers; it now gives numbers for levels 1–20
  and the foot says "levels 1–20". Accepted, since the foot stays true. The tour draws the engine's numbers and works
  out none of its own; nothing new is sent or stored.

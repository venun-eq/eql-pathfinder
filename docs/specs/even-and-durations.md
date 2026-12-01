# One "even", one way to write a time

**Why:** Home has three rules for "even" and the pages have six ways to write a span of time (the architect's review
at main 178053a). So Home's relevel hero could say "Even with your best" while the splits' "now" row beside it said
"+1 min" (40 seconds behind: the hero is even under a minute, the splits under 30 seconds), and one span read
"1.5 h" on Home, "1 h 30" in Ask and "90 min" in the splits. The player can't tell which one is right.
**Players:** everyone below the cap (Home's hero, its verdict and its splits), and anyone reading Ask, History →
Visits or Upgrades. Worst for the regular, who reads Home and Ask side by side every relevel.

## What the player sees

Nothing new is added: the same places, the same classes (`.delta`, `.good`, `.warn`, `.muted`, `.num`), new words
only where a rule below changes them.

### The one "even"

**A difference is "even" when it rounds to 0 whole minutes: under 30 seconds either way.** Why this one: it's the
only rule where the word and the number can't disagree. Anything that would print as "1 min" is not even, and
nothing ever prints "0 min" or "+0 min". The engine sends it with each difference (ahead, behind or even), and every
page takes its word and its colour from that, so the hero, the verdict, the splits and the race card's legend agree.

| The engine says | Sentence (hero, verdict) | Column (splits, Ask's Other ways) | Colour (splits; Ask's Other ways stays grey, `.dim`, by rule 21) |
|---|---|---|---|
| even | "Even with your best" / "Even with your usual" | "even" | grey (`.muted`) |
| ahead | "12 min ahead of your usual" | "−12 min" (splits: − is quicker, as today) | green (`.good`) |
| behind | "1.5 h behind your best" | "+1.5 h" | red (`.warn`) |

The race card's legend ("12 min ahead at 41") stays out when even, as it is today. The signs keep the meaning each
place gives them today.

### The one way to write a time

One formatter in core.js, for every span written in words:

| The span, rounded to whole minutes | Reads | Today, somewhere |
|---|---|---|
| 0 (under 30 s) | **"under 1 min"** | "0 min", "1 min" (Upgrades' floor) |
| 1 to 59 min | **"14 min"** | the same everywhere |
| 1 h to under 100 h | **"1.5 h"**, one decimal | "1 h 30" (Ask, Visits), "90 min" (splits), "1 h 30 min" (off-route notice) |
| 100 h and up | **"1,240 h"**, whole hours | Upgrades already; Home would say "124.0 h" |

A difference uses the same words with its sign: "+14 min", "−1.5 h", or "even" (above). A price keeps its "+":
Ask's "+27 min for the token", "+1.1 h for the token".

Why decimal hours from an hour: every hour figure the player compares a span with is already decimal (Home's
"6.2 h so far", "≈ 7.3 h to go", the splits' You (h) and Usual (h), "reached 41 after 7.3 h"), so a span written
"1 h 05" beside them has to be converted in the head. And the "05" in "1 h 05" is a number with no unit (rule 1).
This is the user's call, below: Ask and Visits chose "1 h 05" in their own specs.

Kept as they are: a column whose header carries the unit (the splits' You (h), Usual (h)) holds plain numbers;
rates ("min a level", T5-eq/h) aren't spans; History → Visits' Time tooltip keeps minutes to one decimal so its four
parts add up (visits-tab.md); "5 min ago" (Settings → Sharing) is a time of day, not a span.

### Before and after

Made-up numbers.

**Home, relevel hero (no beta), 40 s behind your best at 37:**
```text
Before                                         After
[Steady]  Even with your best          ← grey  [Steady]  1 min behind your best   ← red
Your time at each place                        Your time at each place
  now 37   6.2   6.2   +1 min ← red              now 37   6.2   6.2   +1 min ← red   (same as the hero)
  38       ≈ 6.9 7.1   −12 min                   38       ≈ 6.9 7.1   −12 min
  41       ≈ 9.6 8.0   +95 min                   41       ≈ 9.6 8.0   +1.6 h        ← was minutes past an hour
```
(The "now" row's sign follows the splits' own meaning, + is slower, as today.)

**Home, the verdict (beta), 50 s ahead of your usual, and 52 min played:**
```text
Before                                                        After
Even with your usual                               ← grey     1 min ahead of your usual                        ← green
0.9 h played at the levels that have a usual. …               52 min played at the levels that have a usual. …
Splits:  Hate D4 21–28   1.9   1.9   −1 min                   Splits:  Hate D4 21–28   1.9   1.9   −1 min      (agree now)
Race card legend: (nothing)                                   Race card legend: 1 min ahead at 28
```
At 20 s ahead, both read "Even with your usual" and "even", grey, and the legend says nothing.

**Home, the hero's totals under an hour (a relevel just started, nearly done):**
```text
Before                                  After
0.4 h so far · ≈ 0.6 h to go            24 min so far · ≈ 36 min to go
```

**Home, off-route notice:**
```text
Before  You've leveled at D1 since 33 (1 h 30 min, 3 crawls). Your route says D4 to 41.
After   You've leveled at D1 since 33 (1.5 h, 3 crawls). Your route says D4 to 41.
```

**Ask, Level from A to B (legs, Other ways, the source line):**
```text
Before                                     After
Hate D4      1 h 05   time                 Hate D4      1.1 h    time
Other ways   Fear D4 the whole way  2 h 12  +1 h 07      Other ways   Fear D4 the whole way  2.2 h  +1.1 h
             Hate D0 the whole way  1 h 05  +0 min                    Hate D0 the whole way  1.1 h  even
You 1 h 05 · players who share 58 min      You 1.1 h · players who share 58 min
```

**History → Visits, Time column:** "1 h 07" → "1.1 h"; a 20-second visit "0 min" → "under 1 min". It still sorts by
its minutes.

**Upgrades:** "≈ 40 s" of farming read "≈ 1 min at 9 T5-eq/h"; now "≈ under 1 min at 9 T5-eq/h". 12.4 h read
"12 h"; now "12.4 h" (one decimal under 100 h, like Home).

**Home, Farming card:** "45 min in crawls · 1.3 h in all" stays; a session's first seconds read "under 1 min in
crawls", not "0 min".

### States
- **Nothing yet / too little:** no difference to judge, so no word: "No usual at these levels yet", "no usual" in
  the splits, no hero delta, all as today. A span of a few seconds reads "under 1 min", never "0 min".
- **Plenty:** as above; a long relevel's totals pass 10 h with one decimal ("12.4 h so far").
- **Waiting:** faded as today (`.stale`); nothing new.
- **Wrong:** nothing here talks to the server.
- **The window:** "+1.6 h" is shorter than the "+95 min" it replaces, so the splits' +/− column gains room.

## Questions for the user

1. **From an hour up: "1.5 h" or "1 h 30"?** ANSWERED 11-25: "1.5 h" everywhere, Ask legs and Visits included (design.md rule 27).

## Done when
- [x] The engine sends one even/ahead/behind with each difference: even under 30 s either way, at 29 s and 31 s - an engine test
- [x] Home's hero at 40 s behind reads "1 min behind your best" in red, and the splits' now row "+1 min" - seen in `main-home.png`
- [x] The verdict, the splits and the race card's legend agree on even - seen in `main-home-band.png`
- [x] A split over an hour reads "+1.6 h", never "+95 min" - a page test
- [x] The off-route notice reads "(1.5 h, 3 crawls)" past an hour - seen in `main-home-off-route.png`
- [x] Ask's legs and Other ways read "1.1 h", and an equal way reads "even", never "+0 min" - seen in `main-ask-level.png`
- [x] Visits' Time over an hour reads "1.1 h" - a page test
- [x] Under 30 s reads "under 1 min" and never "0 min"; 100 h and up reads "1,240 h" - a page test on the formatter

## Not doing
- A wider "even" (within a few percent of the usual). It would be a judgement the engine makes, not a rounding rule:
  an idea for its own branch.
- The other `fmt(h) h` texts on Campaign, Relevels history and the race chart's tooltips: already the hour form
  over an hour. Those that can be under an hour go to docs/debt.md.
- The overlay (WPF): its own formatting, its own branch if it differs.

## Where
- Engine: the even/ahead/behind rule, one function beside `Rates`, sent with the hero's `ahead`, the verdict's and
  each stretch's `aheadMinutes`, and each split's `delta`.
- core.js: one formatter for a span and its signed form; it replaces `fmtDelta`/`deltaClass`, `minWords` and
  `took` (home.js), the off-route `min` (home.js:715), `fmtMin` (ask.js, used by askroute.js), `clockWords`
  (crawls.js) and `hoursText` (upgrade.js).
- home.js: the hero's `aheadText` and its colour, `bandVerdict`, `bandRaceCard`'s legend, both splits cards, the hero's
  "so far" and "to go", the verdict's "h played".

## Cases that apply
- Exactly 30 s rounds to 1 min, so it is ahead or behind, not even; 29 s and 31 s are tested.
- A difference with no usual has no `way`: no word, as today. The pages never decide "even" themselves.
- 99.96 h rounds to "100.0 h" and so is written "100 h" (whole hours); 59.6 min rounds to 60 and reads "1.0 h".
- Ask's alternatives that cover only some levels have no `way` and show their note, as today.

## Reviews
- architect: race.js's legend decided even itself and the debt.md merge conflicted (must fix); three minute-writers and two missing page tests and a regex typo (should fix); all fixed.
- designer: Ask's token price and Ask's big number and cards kept their own hour forms (must fix); Home's other spans, Visits' 488 h, travel minutes and the spec's table (should fix); all fixed.

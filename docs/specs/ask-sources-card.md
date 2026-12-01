# Ask: where this answer comes from, in a few lines

**Tier:** small (ask.js, core.js's INFO, app.css; one count from the engine). **From:** queue Next #3, report #21,
[sharing-value](sharing-value.md)'s Ask point. **Waits for:** nothing. No open branch touches ask.js.

**Why:** Ask's side card "Where this answer comes from" is a wall of text: two source sentences, a five-sentence
community paragraph, a method paragraph and up to three "Left out:" paragraphs, about 270 words on a 480 px card.
The user, 11-26: "this wall of text on the Ask page is awful. It screams AI slop." And on its look: "The highlighted
'your logs' (gold border) make it looks like it's 'picked' or chosen OVER community."

**Players:** every player who opens Ask. Most for **sharing, among few sharers** (the "you among them" and the
places with only you and one other must stay findable), **not sharing** (no "you among them"), and **new, log just
turned on** (no zeros that read as facts).

## What the player sees

### Before (today, real data)

![Today: the whole Ask page, the card on the right](ask-sources-card/before.png)

```text
Where this answer comes from
[Your logs]  Behind every answer: 566 instance visits and 46 open-world hunts, 102 of them grouped.     <- gold chip
[Community]  13 players (you among them), 3639 shared crawls and 558 open-world hunts, updated
             Nov 26, 00:10. A number shows once 2 players and 5 visits stand behind it, and no one
             player counts for more than 20%. Shown: instances and open world, solo and grouped
             together, every trio. You share, so your own play is left out of their numbers. Where only
             you and one other player have played (Befallen D1, Befallen D2, Befallen D4 and 48 more),
             there's no number for you: it would be one player's.
Estimates for where to go next, from your past visits. How a visit went ... (8 sentences of method)
Left out: 346 crawls from before the 11-10 patch where DDD ... (3 sentences)
Left out: 7 visits with no rate (under 8 kills ...). History shows them as they happened.
Left out: 27 visits and hunts during bonus-XP events, ... History shows them as they happened.
```

### After

![After: every state of the card, and each (i) opened](ask-sources-card/after.png)

The mock-up was drawn before the user's point on gold: it still shows a gold "Your logs" chip and a "Community" chip.
The wireframe below is the design: plain grey labels, "Players who share". Everything else in the picture stands.

```text
Where this answer comes from (i)                                     <- (i): how it's worked out
Your logs           566 crawls · 46 open-world hunts
Players who share   13 players, you among them · 3,639 crawls · 558 open-world hunts (i)   <- (i): how theirs mixes in
                    Updated Nov 26, 00:10
Left out: 68 of your visits. History shows them as they happened. (i)                     <- (i): the four reasons
```

Three lines and a footnote, each with a number. The how and the why are one click away, beside the line they explain
(rule 13).

What changed from the draft's picture, and why:
- **No chips, no gold.** "Your logs" and "Players who share" are plain grey labels in a left column, the same weight:
  both are sources behind one answer, and a gold border says "picked" (the user, 11-26; design.md rule 29).
- **"Community" is now "Players who share",** the words the route's legs ("your visits and players who share"), the
  answer tables and the card below already use. Two names for one thing made the player wonder if they were two.
- **"Crawls", not "instance visits",** on both lines, so the two counts read as the same kind of thing.
- **Numbers take a thousands comma** (3,639), as Loot's do (`toLocaleString("en-US")`).

### Each line, by question

| Question | Your logs | Players who share | Left out |
|---|---|---|---|
| Your route (level) | `566 crawls · 46 open-world hunts` | as above | as above |
| Level, without a route | `566 crawls · 46 open-world hunts · 9 places at levels 20–30` | as above | as above |
| Mote farm | `212 crawls at 50 since the patch` (today's words, no full stop) / `None at levels 41–45 with 2 or more crawls` | as above | as above |
| Which difficulty | `38 crawls in Hate at levels 40–50` / today's two "Nothing at…" / "No zone…" lines | as above | as above |
| Damage | `6 places at 50, your damage only` | as above | as above (no "no rate", as today) |
| Every place | `48 leveling stretches since the patch · 37 places at levels 1–50` | as above | as above |

Each Your logs text is today's, cut to its numbers: the same counts ask.js has now, nothing new summed.

### States

| State | Your logs | Players who share | Left out |
|---|---|---|---|
| **Plenty, sharing** | counts | `13 players, you among them · 3,639 crawls · 558 open-world hunts` (i), then `Updated Nov 26, 00:10` | `Left out: 68 of your visits. …` (i) |
| **Plenty, not sharing** | counts | `13 players · 3,639 crawls · 558 open-world hunts` (i), then the update | as above |
| **Shared numbers not here yet** | counts | `Not here yet: Pathfinder looks for them every 30 minutes.` (no (i)) | as above |
| **They don't cover the filter** (`communityGap`) | counts | `Players who share don't cover {gap} yet. Switch {Where to Everywhere or Instances / Who with to Solo or grouped} to see theirs.` | as above |
| **New, log just turned on** (no crawls and no hunts) | `None yet: every crawl you play from now counts here.` Never "0 crawls · 0 open-world hunts" | whichever of the above applies | no line |
| **Nothing left out** | | | no line: a line that only says all is well is noise |
| **No open-world hunts** | `566 crawls` (a zero part is left off, not shown as "0 open-world hunts") | `… · 3,639 crawls` (the same) | |
| **Waiting** (an answer on its way) | unchanged: Ask keeps the last answer, faded, as today | | |
| **Narrow / 150%** | the label column stays 118 px; values wrap under themselves, never under the label | | |

### The three (i)s

All three are core.js `INFO` entries opened by `infoTip`, the popover every other (i) uses. Their bodies are getters
that read `askAnswer`, like `farmRate` reads the settings. Today's wording moves into them, cut where it repeated.

1. **Beside the title: "How this answer is worked out"** (new `askMethod`). Today's `method` text for the question,
   then `driftNote` as its own paragraph, then for level and places `{grouped} of your crawls and hunts were grouped.`,
   then `How a visit went against your usual is on the overlay and in History.` (not on Damage, as today). The level
   text loses its blend sentences: they live in (2).
2. **Beside Players who share: "Your time and theirs"** (new `askShared`). For level and places, `INFO.blend`'s body
   first (the one place the blend rule is written: place-one-answer changes it there and nowhere else). Then
   `A shared number needs 2 players and 5 visits, and no one player counts for more than 20%.` (or `each player counts
   equally`, as today). Then, when you share: `Your own play is left out of theirs, so the 51 places only you and one
   other player have played (Befallen D1, Befallen D2, Befallen D4 …) have no shared number: it would be one
   player's.` "Shown: instances and open world, solo and grouped together, every trio" is dropped: the Where and Who
   with buttons right above say it.
3. **Beside Left out: "Left out of this answer"** (new `askLeftOut`). INFO's tiny table, a row only for a reason with
   visits:

   | Why | Visits |
   |---|---|
   | Before the 11-10 patch, DDD did most of the damage | 346 |
   | Open world before the patch, bard trio | 24 |
   | No rate: under 8 kills, or unfinished (farm: `crawls at 50 since the patch you didn't finish, under 8 kills`) | 7 |
   | Bonus-XP events | 27 |

   Then `Bonus XP makes a place look faster than it is, and damage outside instances wasn't kept before the patch.
   History shows them all as they happened.` (each clause only when its row is there).

### Room for one more line

routes-explore will add a line here. It takes the same form, a grey label and a value with a number, between
Players who share and Left out (for example `Trying   2 places you have little data on` (i)). The card is then four
lines, still short.

### Reused and new

- **Reused:** `.card`, `.h`, `.soft`, `.muted`, `.ak`, `infoTip`, `INFO` and the `.info-pop` popover with its table.
  The "When others share" card below is unchanged.
- **New:** a two-column label/value row in the `/* Ask */` section of app.css (`.ask-src`: grid, `118px 1fr`, gap
  10 px, line-height 1.45, label `--muted`, value `--soft`). The two `chip` spans go.

### What it needs from the engine

- **`leftOut`: how many of your visits this answer left out, one number,** each visit counted once (today's four
  counts, by the question's own rule: Damage has no "no rate" row). ask.js has only the four parts, and adding them
  in the page is a new sum that model-gate will fail. The four parts stay in the answer for the (i)'s table.
- Nothing else: every other number on the card is one ask.js has today.

## Done when

- [x] The card is the title with its (i), a Your logs line, a Players who share line with its (i) and the update
      under it, and a Left out line with its (i): no paragraph of method on the card - seen in main-ask-sources.png
- [x] "Your logs" and "Players who share" are plain grey labels of the same weight: no chip, no gold, on any
      question - seen in main-ask-sources.png, main-ask-farm50.png
- [x] Counts have thousands commas ("3,639 crawls") - seen in main-ask-sources.png
- [x] Left out shows one total from the engine, and no line when nothing is left out - seen in main-ask-sources.png,
      main-ask-sources-new-player.png
- [x] Not sharing drops "you among them" - seen in main-ask-sources-not-sharing.png
- [x] A new player reads "None yet: every crawl you play from now counts here.", never a zero - seen in
      main-ask-sources-new-player.png
- [x] Each (i) opens its popover with the words above; the Left out table fits its 340 px popover with no
      sideways scroll - seen in main-ask-sources-askLeftOut.png, main-ask-sources-askShared.png,
      main-ask-sources-askMethod.png
- [x] Mote farm, Which difficulty, Damage and Every place keep their own Your logs text, cut to its numbers - seen
      in main-ask-farm50.png, main-ask-diff.png, main-ask-dmg.png, main-ask-places.png

## Reviews

- **Designer, design (11-26):** this page. The mock-up is drawn in the real window from the real answer; the
  community numbers are the user's pasted panel, since an isolated copy fetches none. Script:
  [mock.js](ask-sources-card/mock.js) (`EQLPATHFINDER_SELFTEST=mock`).
- **Architect, diff (11-26):** no must fix. The four reasons are disjoint by construction: Segments stops at the first
  of DDD, open-before-patch and bonus, and "no rate" is counted from the segments that survived them, so the (i) rows
  and the one total are the same four engine fields (7 at 43-50 is the level window 38-49, not visits dropped).
  Should fix: ask.js `renderAsk` sums `sources.instances + sources.open` for "None yet" (two tests, no sum); the
  Damage no-rate rule lives in both AskPage.Build and `askLeftOutRows` (zero `NoRateLeftOut` on dmg in the engine);
  the farm no-rate words moved into the (i) and no test reads them since c6bbe73.
  fixed: the architect's three should-fixes: the page sum is now `!a.sources.instances && !a.sources.open`; the engine zeroes `NoRateLeftOut` on Damage and the page check is dropped; AskPageTests reads the farm no-rate wording in the (i).
  fixed: Left out counts over the question's scope: DDD, open-before-patch and bonus now count only the visits in the question's levels and Where/Who with, as no rate does (PlayFacts.Segments hands back what it left out; AskPage.InScope).
- **Architect, review of the scope fix (11-26):** no must fix. The two DddTests fail on the old code (it counted the one
  visit outside levels 10-20 and under Where = open); the only caller outside tests, TrackerService.AskPage, always
  passes the visits, so the all-scope fallback is test-only. The level windows match each answer's own (farm, dmg,
  places, diff: the at level within one, at the cap from the cap; level: from - 5 up to to). Fixed here: the farm and
  places "since the patch" scope now drops visits from before the patch, as the farm no-rate does, with a test. Known:
  places and diff "no rate" still counts over the level window, not the at window (older, in AskPage.CreateContext).
  The mock-up numbers at lines 31 and 110 (346, 24, 7, 27) are the first drawing, not the real answer.
- **Designer, review of the screenshots (11-26):** checked main-ask-sources (sharing, not sharing, new player, each
  (i) open), farm50, diff, dmg and places against this page and rules 1, 2, 12, 13, 14, 28 and 29; the gap state read
  in ask.js (`poolLine`), word for word as above. No gold, no chips, same-weight labels; commas; Left out = the sum of its four reasons, each counted in the question's own scope (68 at 43-50 on the real data),
  Damage has no "no rate"; no zero on the new player's card; values never wrap under the label
  at the 320 px side column. No must fix. Should fix: (1) in the 156 px value column a count is split from its unit
  ("558 / open-world hunts", "you among / them", "at levels / 43–50"): each "·" part goes in a `white-space: nowrap`
  span, so a line breaks only at a "·". (2) Mote farm reads "None at 50 since the patch with 2 or more crawls" beside an
  answer that says "Your logs have 6 crawls with a rate there": the line reads as no crawls (rule 2). Say the count the
  answer already has: "6 crawls at 50 since the patch, no place with 2 yet". The Done when shots are renamed to the
  ones the render makes.
  fixed: each "·" part is in a nowrap span (`askKeep`); the farm line reads "6 crawls at 50 since the patch · no place with 2 yet" from `farm.crawls` and `farm.minCrawls`. Re-rendered main-ask-sources and main-ask-farm50.
- architect: two reviews, no must fix; the three should-fixes and the scope fix are done, and the places/difficulty no-rate window is in docs/debt.md (details above).
- designer: screenshots reviewed, no must fix; both should-fixes done and re-rendered (details above).

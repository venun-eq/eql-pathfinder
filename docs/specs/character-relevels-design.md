# Each race and class levels on its own: a product study

**Why:** a guildmate reincarnates and then plays the four members one at a time: the race on three classes already
at 50, then each new class swapped in at 1 beside two at 50. That is four levelings for each reincarnation. History
mislays the later ones: the first reads "Leveling outside a relevel", the next reincarnation's sit under the last
one's header, and the chart has no line for them. [rotation-relevels.md](rotation-relevels.md) (qa) holds the log
facts and the tests. This page is the product side: where the app treats the trio as the thing that levels, what
each player wants to see, the layouts, and how to ship it. The user's answers of 11-29 are folded in.

**The user, 11-29:** "the experience earned is given to the lowest level character(s) of the trio that are capable
of earning XP from the kills. The trio itself means nothing. It's just an ephemeral pairing of characters. The
campaign can be useful as an abstraction to track reincarnation pairs, but it must not override the core mechanics
of the game." And: "tracking those bard levels, and even showing it somehow is important."

That is design.md rule 30, with the catch-up the user added: with a BRD 15, ENC 20 and WAR 25, the BRD alone levels
15→20, then the BRD and ENC together 20→25, then all three. A leveling follows from the members' levels. It is never
a choice, and the screen never offers it as one.

## The game facts this rests on

- **A reincarnation is always a burst of four** (the user, 11-29). It is only possible with three classes and the
  race at the cap (50, or 55 from Kunark), and all four go to 1 together. A race or class is never reincarnated
  alone.
- **Afterwards the four can level apart,** each paired with other classes already at the cap. The XP goes to the
  lowest member or members, and the others wait (rule 30). "If a user chooses to do that, it should be part of their
  campaign."
- **A swap writes nothing to the log.** Only a later /who or ding shows it (qa).
- **The XP penalty:** the app uses the trio's highest class rank at that level today, even when it comes from a class
  at the cap. It stays: the user's log fits it and doesn't fit the earning class's own rank (branch 5, checked 11-30,
  docs/pace.md).

## Words

- **Member:** the race or one of the three classes in the loadout (an engine word, not shown on screen). Players
  name them, so the screen does too: "BRD", "Human", and "HUM" where space is tight (rule 14).
- **Relevel:** stays what it is on screen: one reincarnation, played to the cap. It is the burst of four, with every
  leveling of those four inside it, whatever else they were paired with.
- **A leveling:** one stretch in which the same member or members earn the XP ("BRD 1→20 on ENC/RNG"). The screen
  names it by who levels and with whom, and never needs a noun for it except in a count ("one at a time"). "Run"
  stays Campaign's word for a reincarnation ("Run 7 of 48"), though the guildmate calls each leveling a run.
- **On / with:** "BRD 1→20 **on** ENC/RNG": the members after "on" were at the cap and earned nothing. "CLR **with**
  BRD": both leveled.

## 1. Where the app treats the trio as the thing that levels

| Place | Today | Should belong to | Note |
|---|---|---|---|
| Roster (`Incarnation`: level, reincarnations, rank) | **per member** already, and right (qa) | member | the source of truth. `TouchRoster`'s comment ("gain XP together") says the opposite of rule 30 and should be fixed |
| A relevel (`Journeys.Build`) | grouped by the trio's key and its classes' latest reincarnation. Ignores the race. Drops every crawl once the three classes reached the cap, so the race's own leveling has no relevel | the burst of four, with its levelings inside | branch 1 |
| Which relevel a crawl is in (`Stretches.RelevelOf`) | the oldest relevel still open, so one parked at 10 takes every later crawl | the relevel of the member(s) earning XP in that crawl | branch 1 |
| The relevel's level (`Journey.Level`, `Relevels.Of`) | the shown level, or the lowest class (the race is left out) | the lowest of its four; each member's own level shown beside it | WAR/CLR/BRD "continues to say level 1 even as the BRD levels" |
| XP to level (`Journey.Rank`, `Roster.TrioRankAt`) | the trio's highest class rank at that level | unchanged: the log fits it (11-30) | branch 5, done |
| A run in Campaign (`Campaign.Events`) | a race and three classes within 5 minutes | the same burst, with every later leveling of its members | already the right unit. A swap is never a new run |
| Campaign's ranks, pips, "18 of 48 ranks" | per member | member | already right (rules 4, 5) |
| Campaign's "Leveling" chip and level | the relevel's | the relevel's: lowest member, members listed | rule 17 holds |
| Plan (the planner) | runs of whole loadouts | unchanged | |
| Home's hero, Up next, parked | the relevel on, its level | the relevel on, naming the member leveling now ("BRD 23 of 50 · WAR, CLR at 1") | rule 16 holds |
| History → Relevels, the race chart, Splits | one line and one row per trio relevel | section 3 | |
| History → Visits headers | one per stretch (relevel / cap / outside) | one per relevel, a sub-line per leveling | |
| Routes (`RouteInputs`, "Fastest from here" key `TrioKey@start`) | keyed by the trio and its first crawl | keyed by the reincarnation | the same re-key as queue row 6, route-state-per-relevel (section 5) |
| Pace and the usual (`RunPace`, `BandCompare`, `Journeys.HoursPerLevel`, typical) | levels/h by place and level, any loadout | like for like: a leveling **on** capped members is compared only with others like it | rule 18; a class at 1 on two capped classes kills faster |
| Sharing (`SharedCrawl`, `SharedRelevel`, `SharedReincarnation`) | raw crawls with trio, race, rank and the shown level; a relevel keyed `TrioKey\|Reincarnated`; the Visits grouping | the same, the relevel keyed by its burst; plus a raw fact for who earned the XP | section 5 |
| Community numbers (`CommunityBuilder`) | levels/h by place and level from every sharer's crawls | the same, with levelings on capped members kept apart | today a rotation's quick low levels sit in everyone's numbers |

## 2. The players' journeys

| Case | What happens in the game | Per member, the player wants | Per relevel |
|---|---|---|---|
| **Ordinary**: play all four together | all four at the same level, all level | nothing new | **exactly today's screens.** One leveling: no lanes, no sawtooth. The regular sees no change |
| **The guildmate's rotation**: 1→10 at D4 New Sebilis, four times | the race on three classes at 50, then each class at 1 on two at 50 | each member's level ("Iksar 10 · SHD 10 · SHM 10 · WIZ 10"), each leveling's hours and T5-eq | one relevel, its total hours and motes. It stays open at 10, so it lists as parked, never "done". His next reincarnation's crawls go under the next relevel, not this one |
| **One at a time to 50** | as above, but to the cap | each member's hours to 50, against its own last time | the burst's total, against relevels played together: the real trade (about 18 h against about 9 h, plus the motes) |
| **Two classes at 1 at once** | both are lowest, both level | both move together | one leveling, "CLR + BRD 1→50 on RNG" |
| **Catch-up**: a member parked part way | the lowest levels alone until it reaches the next, then they level together (rule 30) | each member's own lane, with its wait | the levelings follow from the levels: "BRD 1→20", "CLR 1→20 · BRD waits at 20", "CLR + BRD 20→50" |
| **New to the app, old to the game** | the app never saw the capped classes reincarnate, so it doesn't know they're at 50 | nothing it can't know | where member levels are unknown, the relevel shows as today, one leveling at the shown level. A member's level is never guessed (rule 2) |

## 3. The layouts

All pictures are drawn in the real window on top of today's Relevels page. **The numbers come from real play:** the
hours per level band are the medians of the 10 finished relevels in this PC's log (a copy of the database, read
through a `--snapshot`): 1→10 0.47 h, 10→20 0.9 h, 20→30 1.5 h, 30→40 2.2 h, 40→50 3.4 h. Whole relevels 1→50
took 6.9 to 11.3 h (median 9.2 h). **A member leveled on capped help is an assumption:** 65% of a trio's hours at
each level (kills come quicker, but its bar and each kill's XP are the same), and two leveling together on one capped
class take 80%. So one member 1→50 is about 5.5 h, not 1.8 h. Four of them one at a time come to about 18.5 h against
about 9 h together. The guildmate's 1→10 at D4 is drawn at 0.39 to 0.47 h each (a trio's 1→10 here is 0.3 to 0.8 h).
The first players who level this way and share replace the 65%.

The example: Relevel 12, Human WAR/CLR/BRD, reincarnated Nov 20. The Human 1→50 on ENC/RNG/SHM, the BRD 1→20, the CLR
1→20 while the BRD waits, the CLR and BRD together 20→50, and the WAR now at 26. Beside it is the guildmate's Iksar
SHD/SHM/WIZ, 1→10 four times, parked at 10, and an ordinary RNG/ENC/BST.

Today: [Relevels](character-relevels-design/before-relevels.png), [Visits](character-relevels-design/before-visits.png).

### A. One relevel, its levelings inside

![Option A](character-relevels-design/option-a.png)

- One row per reincarnation, with member levels under the name. The levelings are indented rows under it, each with
  its hours, route and T5-eq. The race draws one line that drops to 1 at each swap, its end the burst's hours.
- **Costs:** levelings in the engine's relevel. A sawtooth is new to the chart.
- **Weak spot:** five rows for one relevel, and the guildmate's 1→10 is a sliver at the bottom of a 1→50 chart.

### B. Every leveling is its own relevel (not redrawn: the user leans to A and C)

![Option B](character-relevels-design/option-b.png)

- Each leveling is a row and a line of its own. Its best and typical mix one-member levelings with whole trios, the
  burst's total is lost, and History's count stops matching Campaign's runs.

### C. A view by class and race

![Option C](character-relevels-design/option-c.png)

- "By relevel | By class and race". Each member's pips, its level, its latest leveling and the one before. Its chart
  shows one member's levelings on its own hours, the wait at 20 dashed. Visits gains a Leveling column.
- **Costs:** a second view, a second chart, a new column. **Weak spot:** an ordinary relevel shows four identical
  rows, and it overlaps Plan → Roster.

### A+C. A's rows, each member's lane inside (recommended, preselected)

![Option A+C](character-relevels-design/option-ac.png)

- The race chart and the relevel rows are A's. Under a relevel leveled apart, the levelings are drawn as **one lane
  per member** on that relevel's own hours, not as rows. The lane shows when that member earned XP ("1→20", "20→50 with
  CLR"), a dashed "waits" where the rule held it back, and a dashed "≈ 4.0 h to 50" ahead. At the right end is C's
  comparison, that member's last time ("before: 9.0 h, with DRU/NEC (Nov 3)"). For the guildmate it's the T5-eq of
  each 1→10.
- **Why this mix:** the lanes show rule 30 as it happens (who earned, who waited, who caught up), and the player reads
  it without a word of explanation. Each relevel scales its lanes to its own hours, so the guildmate's 1.7 h of 1→10s
  is as readable as an 18 h rotation. That's where A's chart fails him. C's per-member "before" sits where the member
  is, so there's no second view and no four identical rows for an ordinary relevel: lanes appear only when members
  leveled apart. The relevel stays the campaign's run, as the user asked.
- **Costs:** A's engine work plus a lane strip (`.chart`-like, new). The route bars move to each lane's tooltip, or
  to a click on the lane. Visits takes A's sub-lines (not drawn again here).
- **Breaks:** nothing the regular sees.

## 4. A class swap is a leveling, not a new relevel

**Settled (the user, 11-29):** a Campaign run is the four-member burst, and every leveling of those members is inside
it. A swap reincarnates nothing, so ranks and pips don't move. The relevel's level is its lowest member, and each
member's level is listed. History's relevel count, Campaign's "Run 7 of 48" and Home's "relevel on" stay one thing
(rules 5, 16, 17).

## 5. Migration and sharing: what it costs

- **Stored:** nothing new. Who earned XP in a crawl comes from data already stored: the visits' shown levels, the
  loadout from /who, and each member's reincarnations (`Incarnation.Seen`). A member's level at a crawl is 1 at its
  reincarnation and, after that, the highest shown level it was played at, up to the cap. A member never seen
  reincarnating is unknown, and its relevel shows as today. No reread: journeys are worked out on load.
- **Saved per character:** "Fastest from here" is keyed `TrioKey@start`. Queue row 6, route-state-per-relevel, already
  moves that key to "a relevel's key comes from its reincarnation" and keeps a short list for the open relevels. That
  is the key this needs too.
- **Shared, and risky:** `SharedRelevel` is keyed `TrioKey|Reincarnated`, and the Visits grouping is sent as well, so
  new keys and new groupings re-send. For the community to keep levelings on capped members apart, a crawl needs a
  raw fact saying who earned the XP: each member's level at the crawl's start. That is a schema bump, and
  `site/privacy.html` gets a line (levels only, no names). The architect decides.

### Branches

| # | Branch | What | Tier | Order |
|---|---|---|---|---|
| 1 | rotation-relevels (this one, qa's tests) | every crawl under its own reincarnation, the race's own leveling included; a parked relevel no longer takes later crawls; the relevel keyed by its burst | risky (shared relevel ids and grouping) | first. **Takes in** route-state-per-relevel's key rule ("a relevel's key comes from its reincarnation"), so the relevel's key is changed once. Row 6 keeps its saved-list part and builds on this key |
| 2 | relevel-levelings | the engine: a relevel has `Levelings` (members, from→to, hours, legs, on whom, waits); its level is the lowest member; each member's level and last time in the one answer pages read; **each member's lives** (one per reincarnation: its levelings, its hours, its relevel), so a relevel and a member draw the same rows (round three) | standard; risky if `SharedRelevel` changes shape | after 1 and after row 6, so it reads the settled key |
| 3 | history-levelings | the chosen layout (A+C) on Relevels, A's sub-lines in Visits, the capped members dimmed in the Trio cell; the member view (a class or race name opens its lives, ← goes back) and the relevel's number on its row (round three); designer review | standard | after 2 |
| 4 | home-campaign-members | Home's hero names the member leveling; Campaign's leveling row lists member levels | small | after 2 |
| 5 | penalty-check | confirm in game whose rank sets the bar when one member levels on capped classes; change it only if today's rule (the trio's highest) is wrong | trivial to confirm; small if wrong, folded into penalty-one-answer | any time |
| 6 | capped-help-pace | like for like: a leveling on capped members is compared only with its kind, here and in the community numbers; the new shared fact | risky (sharing, Community/) | after 2; behind the beta until whole (rule 24) |

## Questions for the user

1. **Which layout?** A, C or A+C. Preselected: **A+C**. **Answered 11-29: A+C**, "building an abstract UX above
   the individual classes + races". Round three, below, draws it.
2. **The 65% guess** for a member leveled on capped help: keep it as the mock-ups' number, or get the guildmate's
   hours first? Recommended: keep the mock-ups as they are. The app never shows the guess: it compares only with
   real levelings of the same kind (branch 6).

## Round three: one set of member rows, two views

**The user, 11-29:** "I still like A and C. Let's imagine how A would look for an active relevel that has a relevel
previously that uses some, or even all of those same 4 class+race … I want to make sure we're clearly building an
abstract UX above the individual classes + races."

### The layers

1. **Members: the truth.** The race and each class has its level, its XP bar and its reincarnations. One
   reincarnation of one member, played from 1, is a **life** (BRD's 3rd life). Its hours are the hours it earned XP.
2. **Levelings: derived** from the members' levels by rule 30. A leveling is a stretch in which the same members earn.
   Its hours belong to each member in it ("CLR with BRD 20→50, 5.7 h" is in CLR's life and in BRD's).
3. **The relevel (Campaign's run): the grouping.** It is the four lives one burst started, and nothing else. It owns
   no number of its own: its hours are its levelings, each counted once; its level is its lowest member.

**The rule on screen:** a relevel's row is fully explained by its member rows beneath it, and a member's row reads
the same (lane labels, hours, rank) in its relevel and in its own history. A shows the rows by relevel, C by member.

**Where A+C keeps it, and where it would break without a fix:**
- **Members leveling together add up to more than the relevel.** BRD 6.6 h and CLR 6.6 h share 5.7 h. Fix, drawn: a
  sum line under the lanes, "14.5 h counts each leveling once: HUM 5.5 + BRD 0.9 + CLR 0.9 + CLR with BRD 5.7 + WAR
  1.5", and "Its hours" on each member row.
- **Rounding.** Each leveling is rounded to 0.1 h first and the relevel adds the rounded parts, so the sum line adds up
  on screen.
- **A wait is nobody's hours.** It is drawn dashed in the lane, and left out of every sum.
- **"Its last time" can be a different kind** (alone now, all four together then). The words say how it was played;
  ahead, behind or even only between levelings of the same kind (rule 18, branch 6).
- **The lane's scale is the page's** (the relevel's hours in A, the member's own clock in C). Words and numbers match;
  bar lengths compare only within one table.
- **The re-figured hours.** Today's Active is re-figured for the relevel's penalty, with the hours played under it.
  The sum line adds hours played; each leveling's re-figuring uses its own penalty (branch 5).
- **A leveling can span two relevels** (question 3 below): the one place where the layers don't nest.

### The pictures

![Repeated members](character-relevels-design/option-ac2-repeat.png)

- **Relevel 12, Human WAR/CLR/BRD, now:** the same four as relevel 5. The row says so: "the same four as relevel 5:
  9.6 h, all together", and the race draws relevel 5 in grey. Each member row ends with its last life: HUM, CLR, WAR
  "2nd time · last 9.6 h in relevel 5, all four together (Nov 3)"; BRD "3rd time · last 9.0 h in relevel 7, with
  DRU/NEC (Nov 12)", because its latest life before this one was elsewhere.
- **Relevel 11, Erudite DRU/MAG/BER: two new members.** Erudite and DRU point back to relevel 7. MAG and BER say "1st
  time the log saw · nothing to compare yet", never a zero or a guess (rule 2).
- **Relevel 10, played all four together:** today's row, with its number added to the date line.
- Every member name and every "relevel N" is a link (dotted underline, `.link`).

![A member's history](character-relevels-design/option-ac2-member.png)

- **Clicking BRD** opens BRD's history in place: "← Relevel 12" and "Every relevel › BRD" above it, then a strip of
  every class and race with its pips (C's index; BRD's chip is gold, the one chosen, rule 29), BRD's climbs on its own
  clock (the wait at 20 dashed, "6.6 h + 0.9 h waiting"), and one row per life. The top row is relevel 12's BRD row:
  the same lane, the same 6.6 h, labelled by relevel instead of by member. Each relevel is a link back to its row.
- C is no longer a tab: it is where a name leads. "← Relevel 12" returns to the row it came from.

![An ordinary relevel](character-relevels-design/option-ac2-ordinary.png)

- **This PC's real log, unchanged:** the race, the rows, the routes. The one change is that each class and race name is
  a link to its history (dotted; BST drawn as on hover). No lanes for a relevel played all together.

The hours: relevels 5, 7 and 10 to 12 are made up from this PC's band medians (as in round two). The real page shows
BRD's real lives with the same shape (RNG/DRU/BRD Froglok, Nov 12, 9.4 h played; DRU/BRD/NEC Barbarian, Nov 19,
9.0 h played).

### Questions (round three)

1. **How a relevel is named in a link.** (a) Its number, Campaign's, in the row's date line ("relevel 12 · now"),
   the same number in Visits' headers and Campaign's "Run 12 of 48"; (b) its trio, race and date ("DRU/BRD/NEC
   Barbarian, Nov 19"), with no number. **Pick: (a)**, one number for one burst everywhere (rules 5 and 17). It counts
   from Campaign, so a player with runs before the log sees their real number.
2. **Where C lives.** (a) Inside Relevels, opened by a name, with "←" back (drawn); (b) a third tab beside Visits,
   Loot and Relevels. **Pick: (a)**: one place for relevels, the member view always one click from a relevel and
   back, and the regular sees no new tab.
3. **A leveling shared by two relevels.** BRD from relevel 7 parked at 20, and CLR from relevel 8 at 20, level
   together: their hours belong to both relevels. (a) Show it in both, marked "with CLR (relevel 8)", and count it
   once in any total across relevels; (b) split its hours between them. **Pick: (a)**: a member's row stays whole and
   reads the same everywhere; splitting makes a number nobody played.

## Every state, for A+C

- **Nothing yet / too little:** as today. A relevel played all together has no lanes.
- **Member levels unknown** (new to the app, old to the game): one leveling at the shown level, today's row, no
  lanes.
- **Plenty:** lanes fold under a finished relevel (one click opens them), so the list stays as long as today's. The
  relevel on is open.
- **Parked below the cap** (the guildmate's 1→10): listed as parked ("parked at 10"), never "done".
- **Waiting:** as today, the rows stay faded.
- **Narrow / 150%:** the "before" column drops under its lane. Lane labels cut their words and keep their levels.

## Done when (for branch 3, A+C as drawn)

- [ ] A relevel leveled apart is one row with each member's level under its name - seen in relevels-rotation.png
- [ ] Under it, a lane per member on the relevel's hours: when it earned XP, "waits" where it was held, ≈ to go - seen in relevels-rotation.png
- [ ] Each lane ends with that member's last leveling (hours, with whom, day), or the T5-eq of a 1→10 - seen in relevels-rotation.png
- [ ] The guildmate's 1→10 relevel has readable lanes on its own hours and reads "parked at 10" - seen in relevels-rotation.png
- [ ] The race draws a relevel leveled apart as one line that drops to 1 at each swap - seen in relevels-rotation.png
- [ ] An ordinary relevel looks exactly as today - seen in main-relevels.png
- [ ] Visits: a sub-line per leveling, the capped members dim in the Trio cell - seen in crawls-rotation.png

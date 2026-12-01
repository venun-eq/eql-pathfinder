# What a visit, a session and a relevel are, for the three ways to play a zone

**Options, 11-30 (designer). Design only: no code.** Answered by the user on 11-30 (below): A on every choice. Each
choice is now a draft (the list at the end), open-world-visits first.

**Why:** the user, 11-30: "Are we being too 'hand-wavy' with the definition of a visit? What is a visit? How should we
break up a users gaming session? How do we define and break-up a relevel? We need to capture open world xp, dungeon
crawl xp and 'normal instance' xp with equal importance." (design.md 31). Today the three are not equal:
- **A visit is only an instance.** History → Visits has no open-world row. Kills outside an instance become hunting
  stretches (kills under 4 minutes apart in one zone) that add to a relevel's hours and Ask's open-world rows, and are
  never shown; at the cap they are dropped. On 11-29 a Plane of Hate crawl completed at 49, the game removed the player
  to the open Plane of Hate, and 26 kills and the ding to 50 landed on no row: the relevel ends at 49.
- **A normal instance has no name.** Visits' buttons say how a row is judged (Leveling, Farming, Grouped, Raids, Not
  judged). A respawning instance is "Farming" because it ended without "completed", and so is a crawl left early.
- **Time is measured two ways.** An instance: zoning in to zoning out, idle gaps over 3 minutes taken out. The open
  world: first kill to last, plus a minute for the pull.
- **"Session" means three things.** Home's "this session" is visits at one place and difficulty under 30 minutes apart;
  "Drops above T5 this session" is since the app started; the log's own session starts at
  `Welcome to EverQuest Legends!`. History shows none of them.
- **A relevel** is settled (character-relevels-design, 11-29): one reincarnation burst, played to the cap, its
  levelings inside. It ends at the ding to the cap, but a ding on no row is lost to it.

**Players:** levelers who hunt outside instances (before the first crawl, when a ding is close, with friends), worst at
the last level of a relevel. Players who farm respawning instances, whose rows read "Farming" whatever they did. New,
log just turned on: a first evening in the open world leaves Visits empty. The regular, whose long History gains rows.

## Words (what each choice builds on)

- **Place:** a zone and the way it's played. "Plane of Hate D0" and "Plane of Hate (open world)" are two places.
- **Visit:** one stay in one place, from entering it to leaving it. Every visit is a row in Visits, whatever its way,
  with the same columns and the same rules: time from zoning in to zoning out; active time is that less idle (a gap
  with no kill beyond 3 minutes); levels, T5-eq, kills and deaths from what happened there. A stay with no kill, no XP
  and no loot (walking through, the bind zone) gets no row.
- **Way:** open world, instance, crawl, raid. A crawl is an instance that said "completed". The log can't tell a crawl
  left early from a respawning instance (log-formats.md, "What kind of instance"): choice 2.
- **Solo or multiplayer** is said only where the log shows it: "Grouped" when most kills gave party experience (as
  today). Which scaling an instance was made with is never in the log, so it's never shown or guessed (rule 2). The
  open world is always multiplayer scaling, so it's compared only with the open world (pace.md, as today).
- **Session:** choice 3. **Relevel:** as settled. It takes every visit in which its members earned XP, of any way, and
  ends at the ding to the cap on whichever row that lands. Its hours are its visits' active hours, one rule for all.

## Choice 1: where an open-world visit starts and ends

The 11-29 evening in Visits, today and after (the crawl's row is real; the open-world row's minutes are made up):

```text
TODAY
 Relevel 11 · ... · ends 49
 Start          Time    Zone                Levels  Gained  Lv/h  Kills  Done
 Nov 29, 20:43  42 min  Plane of Hate D0    47→49   1.97    2.8    152    ✓
                                  (26 kills and the ding to 50: on no row)
AFTER (A)
 Relevel 11 · ... · 1→50
 Nov 29, 21:25  24 min  Plane of Hate       49→50   0.41    ...     26
                        (open world)
 Nov 29, 20:43  42 min  Plane of Hate D0    47→49   1.97    2.8    152    ✓
```

**A. Zone line to zone line, as an instance (recommended).** An open-world visit starts when you zone in and ends when
you zone out or the session ends; active time by the instance's rule. Out to the open world and back into the same
instance within 10 minutes stays one instance visit, as today; kills in the open world between are a row of their own.
*Costs the player:* nothing new to learn, since every row means "I was here". A long stay with a break inside is one
row with the idle taken out, as a crawl with a break is.

**B. Hunts, split by a 4-minute gap (today's stretches, shown).** *Costs:* one stay can be five rows; a pause to med
splits a hunt, though the same pause in an instance doesn't. Not equal.

**C. One row per zone per session.** *Costs:* the row spans time spent elsewhere (a crawl in between), so its clock is
meaningless, and a ding in the crawl between sits inside the row's span.

**What open-world-after-crawl builds** (the queue's row): option A. The 11-29 stay is one row, "Plane of Hate (open
world)", 49→50, and the relevel ends at 50. The rule covers every open-world stay, not only after a crawl. At the cap,
open-world visits get rows like any other, showing the share of the bar (rule 25).

## Choice 2: telling a normal instance from a crawl

On this PC today, 1,466 visits: 500 completed crawls, 467 raids and 499 other instances (a respawning instance, a crawl
given up, or too short to judge). Those 499 have no name of their own.

```text
TODAY: the buttons say how a row is judged
 [All 1336] [Leveling 94] [Farming 371] [Grouped 70] [Raids 467] [Not judged 334]
AFTER (A or B): the buttons are the ways to play; how it's judged stays in the Verdict cell ("Farming · 12 T5/h")
 [All] [Crawls] [Instances] [Open world] [Raids]       a Way column: "Crawl ✓", "Instance", "Open world", "Raid"
```

**A. Say what the log proves (recommended).** "Crawl" once it says completed; "Instance" otherwise. A crawl in
progress reads "Instance" until it completes. The (i) on Way says: "Instance: a respawning instance or a crawl left
before it completed. The log doesn't say which." *Costs:* a crawl given up reads "Instance", not "Crawl, left".
**B. Read respawns from the kills.** An instance with more kills than any completed crawl of that place and difficulty
reads "Respawning"; under that, "Instance". *Costs:* a guess near the line, and a place with no completed crawl can
never be called respawning (rule 2); one more word.
**C. Ask on the row.** A one-click "Crawl / Respawning" on rows without "completed", remembered for that place.
*Costs:* the numbers are only right if the player answers, and most won't (rule 6 allows it, since the log can't know).

## Choice 3: what a session is

```text
A: a thin line between rows in Visits (times real, from this PC's 11-29)
 ── Sun 29 Nov · 19:08–00:05 · 4.9 h · 12 visits ─────────────
 Nov 29, 23:53  11 min  Estate of Unrest D1 ...
 ...
 ── Sun 29 Nov · 16:46–17:09 · 0.4 h · 1 visit ─────────────
```

**A. A sitting (recommended).** From entering the world (`Welcome to EverQuest Legends!`) to camping out, switching
character, or 30 minutes with nothing in the log. Every "this session" means it: Home's farming card, "Drops above T5
this session", Visits' lines. *Costs:* Home's farming rate today restarts when you change place; after, "T5-eq so far
this session" counts the sitting, and the rate's line names its place ("Hate D4 this session").
**B. A streak at one place (today's rule, given the name).** No session lines in History. *Costs:* "session" keeps
meaning something no player calls a session.
**C. A calendar day.** *Costs:* an evening past midnight splits in two.

## Choice 4: how History breaks up a relevel

```text
A: relevel, then session, then visit
 Relevel 11 · ... · 1→50 · 31 visits: 22 crawls, 3 instances, 6 open world      (counts made up)
 ── Sun 29 Nov · 19:08–00:05 · 4.9 h ─────────
 ...its rows
 Relevel 12 · CLR/SHD/WIZ · ...
 ── Sun 29 Nov · 19:08–00:05 · 4.9 h, continued ───
Relevels: the Routes lane draws an open-world block where the relevel played there, labelled "open world"
```

**A. Relevel, then session, then visit (recommended).** Visits keeps its relevel headers ("At 50" and "Leveling
outside a relevel" too); session lines split them, and a session that crosses a reincarnation shows in both,
"continued". Relevels' row counts its visits by way; its lane and stretch words already know the open world
("D4 1–36 · open world 49–50"). Levelings stay in Relevels (character-relevels-design). *Costs:* one more line kind.
**B. Visits by session only; relevels only in Relevels.** *Costs:* which relevel a crawl was in leaves Visits.
**C. A switch: group by relevel or by session.** *Costs:* a control few will touch; the default has to be right anyway.

## Every state

- **Nothing yet:** a first evening in the open world shows its rows. Visits with none: "No visits yet. Each place you
  kill something in, with /log on, gets a row."
- **Too little:** a 2-kill open-world visit is "too short to judge" like a 2-kill instance, and the box hides it.
- **Waiting:** the re-read that builds open-world rows shows as today's re-read does.
- **Plenty:** the regular's 1,466 rows grow by the open-world visits; the filter and the box keep them in hand.
- **The window:** a Way column is one short word; the session line is one line, cut at the right, never wrapped.

## The user, 11-30

A on all five questions of the choices page, nothing under "anything else". The page numbered them 1 to 5: 1 is Choice
1 above, 2 is "What open-world-after-crawl builds", 3 to 5 are Choices 2 to 4.
1. **An open-world visit is zone line to zone line** (Choice 1, A).
2. **Every open-world stay is a row**, not only the one after a crawl: the row open-world-after-crawl is renamed
   **open-world-visits**.
3. **"Instance" until the log says completed** (Choice 2, A).
4. **A session is a sitting** (Choice 3, A). Home's farming card counting the whole sitting is accepted, with no objection.
5. **Relevel, then session, then visit** (Choice 4, A).

The user's note on 1, verbatim: "Keep in mind that users will zone out (Leave instance) and zone back in (Enter
instance) in order to get back to the entrance of the zone sometimes for strategic reasons. This is available for any
instance (normal or dungeon crawl). The other option is Leave & Quit Instance or Quit Instance. The only way to really
know is if a zone is left, and rejoined, and a reward chest follows, then you can assume that leave and rejoin isn't a
new line. Instances are also given numbers when spawning the instance, but I'm not sure if those numbers show up in the
logs again. This may not be something we can nail perfectly, you'll have to review my logs thoroughly. I did this a lot
(leave instance and rejoin instance) in the past."
Today's rule is "out and back into the same instance within 10 minutes stays one visit". The note is open-world-visits'
first open question: qa reviews the user's logs and proposes the rule.

**Gate and sizing (the user, 11-30: "Go with your recommendations"):** the four drafts ship one by one, each for
everyone, not behind the beta (open-world-visits fixes a wrong answer, the others change words and grouping). The
architect sizes sittings when it is picked up; it may come out standard.

## The drafts it turns into (docs/specs/README.md)

| Order | Draft | What | Tier, est. | Waits for |
|---|---|---|---|---|
| 1 | [open-world-visits](open-world-visits.md) | Every open-world stay a row, zone line to zone line; one time rule; a relevel ends at the ding on any row; visit-after-complete's cause 1; the leave-and-rejoin rule from the user's logs | risky, 800k | release-1-0, visit-after-complete |
| 2 | [visit-ways](visit-ways.md) | The Way column and buttons; how a row is judged moves into its Verdict cell | standard, 300k | 1 |
| 3 | [sittings](sittings.md) | One session everywhere: Home's farming card, Drops above T5, and session lines in Visits inside the relevel headers | risky, 450k | 2 |
| 4 | [relevel-parts](relevel-parts.md) | A relevel's visits counted by way, in Visits' header and on Relevels; the open world in its stretch words and lane | standard, 250k | 1, 2 |

Estimates include the designer's two passes. Changed from the options: the session lines inside relevel headers moved
from relevel-parts to sittings, so Visits is regrouped once, by the branch that adds the lines.

## For the user

1. **An open-world visit:** A zone line to zone line, like an instance (pick); B hunts split by a 4-minute gap; C one
   per zone per session.
2. **A normal instance:** A "Instance" until "completed" makes it a crawl (pick); B guess "Respawning" from the kills;
   C ask on the row.
3. **A session:** A a sitting, login to camp or 30 quiet minutes (pick); B a streak at one place; C a calendar day.
4. **History:** A relevel, then session lines, then visits (pick); B by session only; C a switch.

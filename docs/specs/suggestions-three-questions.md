# Suggestions answer three questions: Why here, What else, Am I strong enough

**Index (decided 12-02).** The user chose **A1, B1, C2, D2** on the choices page, agreed to the #51 rule and to the
Home, overlay and Plan lines, and asked for the smallest part before Kunark: stop-says-why, on main by 12-05. The
options below are the record; the pictures and their words are in
[options.json](suggestions-three-questions/options.json).

**The user's notes.** On B: "be wary of suggesting an alternative for the EXACT level band … Befallen is only a good
alternative up until 20 or 21. It could be that 'an' alternative, is actually multiple places to change over the
overall route." So another way covers the stop's whole levels and may be several places; the engine owns it, and
stop-says-why's next best uses it. On C: "Would this just add text beneath every leg?" players-like-you changes the
reason's words and adds no line (the user chose one line everywhere, 12-02).

**Round 2 (12-02, the same page).** The user chose to build stop-says-why's counts version before 12-08 (start
levels and deaths wait for shared-runs-detail), one reason line everywhere for players-like-you, and a range, never a
verdict, where players who share stand in (range-not-behind changes rule 18 when it is built).

## The drafts, in order

| # | Draft | What the player gets | Tier, estimate | Depends on |
|---|---|---|---|---|
| 1 | [stop-says-why](stop-says-why.md) | Each stop says what it rests on, in counts; a stop no visit of yours backs shows its next best way through its levels and the price, on Ask, Home and the overlay | standard, 330k from here · minor, before 12-05 | nothing |
| 2 | [shared-runs-detail](shared-runs-detail.md) | Nothing visible: the community file adds runs' start levels, deaths and rank group per place, and the spread of relevel times per band | risky, 350k est. · `job: true`, from 12-09 | nothing |
| 3 | [other-ways-per-stop](other-ways-per-stop.md) | "2 other ways" under each stop, each one place or several, priced, with Use this way | standard, 300k est. · minor | 1 |
| 4 | [players-like-you](players-like-you.md) | The reason says what players at your rank, playing your way, did there; the next best shows where nobody like you went | standard, 250k est. · minor | 1, 2 |
| 5 | [range-not-behind](range-not-behind.md) | Where players who share stand in for your usual, a range with you in it, never "behind" them | standard, 350k est. · minor (Beta until whole) | 2 |

## Queue rows this changes (the lead edits docs/queue.md)

- **59 crawl-fits-the-level:** replaced by stop-says-why (the user's A, with the #51 rule). Its branch's spec and
  failing test were written for B (d936574a) and are dropped. #51 is answered when stop-says-why lands.
- **usual-from-sharers:** folded into range-not-behind, and changed: the players who share stand in as a range, not
  a verdict (rule 18's fill; the user agreed 12-02), and its one word for the state goes with it.
- **meter-usual-this-trio:** untouched. Its designer passes share the words with range-not-behind now.
- **sharing-value:** narrowed. "A place answered only by others says so" is stop-says-why's reason line on Ask; the
  row keeps what a sharer's own play added.
- **first-evening-and-past-50:** changed. Its "from 3 players who share" on Home is stop-says-why's reason, drawn
  from the engine; its 51–55 words stay alone ("No numbers at 51–55 yet."). Builds after stop-says-why.
- **first-trio-at-10:** untouched (which trio, not which place).
- **kunark-card-level-between:** untouched; no reason sits in the levels with no hours, so the two don't meet.

**Why:** the user, 12-02: "We suggest a route, but never: 'Here are some other ideas'." A player who reads a
suggestion asks three things: *Why here? What are my alternatives? Am I strong enough to do it?* "It's okay to
suggest it" (a hard place, or D4 to a fresh player without the gear or AA), but the app has to answer them. And: "What
if the user is so far behind on power, than whenever they load the app, they're continually disappointed because they
never measure up to the community?" Report #51 (Ask offered the Ruins of Old Guk crawl at 18-19 with no reason) is
the first case. The 12-01 player review raised the same for new players and D4.

**Players:** the fresh character (rank 0, no visits, the route is all players who share); the regular at rank 1-2
whose route jumps to a place above their level; the rank-3 veteran who is quicker than most; not sharing (reads the
same community numbers, sends none).

## The problem, as the player sees it today

![Today at level 18](suggestions-three-questions/before-guk.png)

At level 18 Ask's route opens on **The Ruins of Old Guk D0, levels 18-25 · players who share**, 1.5 h. Nothing on the
card says why: that two players who share went 16→25 and 19→31 there, solo, at D0, with 0-1 deaths; that most runs
there start later, at 22-24; that Befallen D0, which this player knows, is 20 minutes slower. The player sees a
dungeon whose mobs are far above them and a source that is a word, not a number. There is no other idea on the
card: the five choices at the top (Fastest, Balanced, Most motes, Like you play, See the world) trade motes for time,
and every one of them can pick Guk at 18. Nothing says whether this player is likely to manage it.

![Today, two players at level 1](suggestions-three-questions/before-two-players.png)

For a fresh character every number on the route is from players who share, and those players are mostly rerunning
with AA and gear. Home then judges the first night against them ("behind players who share by 1.9 h"), night after
night. A rank-3 veteran on the same route reads their own usual and is "ahead". The fresh player is never told that
they are inside the normal range for a first relevel, or that they are getting quicker.

![Today's route card, new player (snapshot)](suggestions-three-questions/before-new-player.png)

## What the app knows (no new sharing)

A shared run carries, per kill, the XP, whether it was party XP, the seconds and the character's level, and the run's
difficulty, deaths and the sharer's rank (solo and group tables built apart). This player's own visits carry the same,
and the app knows their level and rank. It does not know anyone's gear, AA count or the other group members'
levels. Every option below reads only those facts, except where it says "needs new sharing".

For #51: 32 Ruins of Old Guk runs start at 15-24; 25 solo (no party XP on any kill), 7 grouped; 0-5 deaths. The two
that start nearest 18 are D0 16→25 and D0 19→31, both solo, 0-1 deaths. 30 more start at 20-24.

## The options

The mock-ups are Ask's route card at level 18 on Fastest (Guk numbers from the shared runs, every other number made
up), drawn in the page's own styles. A, B and C each add to the same stop; they combine.

### A. Why here?

| Id | Title | In the player's words | Needs |
|---|---|---|---|
| A1 | A reason on every stop ([png](suggestions-three-questions/A1.png)) | Each stop's grey line says what it rests on: "2 solo runs by players who share, from 16 and 19, at D0 · 0-1 deaths", or "your 6 visits · your quickest of 4 places at these levels". | The runs behind each route cell: count, start levels, solo/grouped, difficulty, deaths. All in the shared and own runs; the engine sends them on each leg (one owner: the cell) |
| A2 | Why here? opens under the stop ([png](suggestions-three-questions/A2.png)) | A "Why here?" on each stop opens three lines: how quick it is and the next place's price, the runs that started near your level, and where most runs start. | As A1, plus the next-best place at those levels (Every place already has it) |
| A3 | One sentence for the whole route ([png](suggestions-three-questions/A3.png)) | Under the hours, one line: "at 18-25, Guk is where players who share leveled quickest (2 solo runs from 16 and 19); from 25 on, the places you've leveled quickest yourself." | As A1, summed up by the engine as words |

**Pick: A1.** It answers "why" where the player is looking, in one line with numbers (rules 1 and 28), and it is
the smallest piece. A2's panel is a good (i) for A1's line later; A3 hides the reason for the stop that needs it in a
sentence about the whole route.

### B. What are my alternatives?

| Id | Title | In the player's words | Needs |
|---|---|---|---|
| B1 | Other places under each stop ([png](suggestions-three-questions/B1.png)) | "2 other places" on each stop opens them with their price against the route's: Befallen D0 +20 min, your 4 visits. "Use instead" pins it there. | Every place's cells at those levels (the app has them) and pins (built) |
| B2 | A short list of other ideas ([png](suggestions-three-questions/B2.png)) | Under the route, "Other ideas": three of different kinds (somewhere you know, with a friend, toward your token), each with its price and a Preview. | The same cells, grouped runs apart (the app has them), the token's places (built). The engine picks the three |
| B3 | A plan B where the route is bold ([png](suggestions-three-questions/B3.png)) | Only on a stop that is bold (few runs near your level, or none of yours), a dashed plan B under the strip: "If Guk is too much: Befallen D0 · +20 min · Switch to it". | A1's facts, a rule for "bold", and the next-best place |

**Pick: B1.** Every stop gets its alternatives, priced against the route, and "Use instead" is the pin players
already have, so nothing new is chosen by the app (rule 22) and the cheapest route stays the default (rule 8). B3 is
B1 opened by itself on a bold stop, worth adding once "bold" has a rule the user agrees with. B2's three kinds are
the engine choosing on the player's behalf.

### C. Am I strong enough?

| Id | Title | In the player's words | Needs |
|---|---|---|---|
| C1 | Their hours at your kill speed ([png](suggestions-three-questions/C1.png)) | "At places you both played, you kill about 15% slower than they did": the stop shows ≈ 1.7 h for you beside their 1.5 h. | Your kills and theirs at the same places, levels and difficulty (the app has both). A ratio from other places is a guess and is shown as ≈ |
| C2 | What players like you did there ([png](suggestions-three-questions/C2.png)) | "Players like you (solo, rank 0-2, from 16-21): 2 runs, 16→25 and 19→31, at D0, 0-1 deaths. You are rank 1." A plain tag says "done solo near your level". | The shared runs by rank, solo/grouped, start level, deaths (the app has them) and your rank |
| C3 | Your first crawl answers it ([png](suggestions-three-questions/C3.png)) | The stop says the first crawl decides; after it, Home and Ask compare your deaths and kill speed with the runs there and offer to keep Guk or move you to Befallen D0. | Your first visit there, the runs there, and the route's offer to follow play (off-route detection, built) |
| (C4) | Your gear or AA beside theirs (not drawn) | "Players with gear like yours ..." | **Needs new sharing (risky, privacy page)**: gear and AA are not sent, and showing others' gear is the user's open question (11-30). Not a pick |

**Pick: C2.** It is true with no guess (rule 2), it works for a fresh player with no visits (it needs only level and
rank), and it says plainly when nobody like you has done it ("Nobody solo at rank 0-2 has shared a run below 20 here
yet"). C3 is its follow-on once the player has been there; C1 turns a likeness between places into hours, which reads
as a fact it isn't.

### D. Far behind on power: how comparisons read

Each picture shows the same route at level 1 for a fresh character (rank 0, no gear, two nights in) and a rank-3
veteran (30 relevels).

| Id | Title | In the player's words | Needs |
|---|---|---|---|
| D0 | Today ([png](suggestions-three-questions/before-two-players.png)) | Both read players who share's numbers; the fresh character is "behind players who share by 1.9 h" every night. | |
| D1 | Compared with players at your rank ([png](suggestions-three-questions/D1.png)) | The route's hours come from players at your rank who share: ≈ 11.6 h from 9 players at rank 0; everyone's 8.2 h behind an (i). | The sharer's rank (sent). Thin at some ranks and levels, and rank is AA, not gear |
| D2 | A range, with you placed in it ([png](suggestions-three-questions/D2.png)) | The route shows how long players who share take, quickest to slowest, with the middle marked and you on it: "inside the range, with 1 in 4 players who share", and your kill speed getting quicker. Ahead or behind is only ever against your usual. | Every shared relevel's hours (the app has them) and yours |
| D3 | Your own pace first ([png](suggestions-three-questions/D3.png)) | The route's hours are at your pace so far (≈ 12.4 h from your 5 visits); players who share move behind an (i). | Your visits re-figured to each place: a forecast from few visits |

**Pick: D2.** It is true for everyone and shames no one: the fresh player sees they are inside the normal range and
getting quicker, the veteran sees they are among the quickest, and every verdict stays against your own usual (rule
33). D1 splits a small pool thinner and treats rank as power; D3 shows a forecast from a few visits as the headline
(rule 2).

## The rule for #51

**Ask may suggest any place where your runs or players who share's runs started within a level, and the stop says
whose runs they were and how they went** (count, start levels, solo or grouped, difficulty, deaths); **where none of
those runs is by a player like you** (solo, your rank or near it, from your level or below), **the stop also shows the
next-best place at those levels and its price.** Guk at 18 stays on the route, with "2 solo runs by players who share,
from 16 and 19, at D0 · 0-1 deaths" and "Befallen D0 +20 min" beside it.

## The smallest piece, and Elsewhere

Now [stop-says-why](stop-says-why.md), which also says what Home and the overlay show. Plan → Leveling waits for
range-not-behind.

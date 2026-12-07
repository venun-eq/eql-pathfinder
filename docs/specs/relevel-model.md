# A relevel is a trio that levels

**Draft, 12-01 (the lead, from the user's answers).** Next is a design pass by the `designer` (`Mode: options`): one
options page with a picture per choice and the recommendations preselected (memory: design choices on a page), then
the lead sizes the rebuild as branches and asks the user once. Replaces the unit [history-levelings](history-levelings.md)
was built on (parked on its branch, `feature/history-levelings`, not on main).

**Why:** history-levelings made "the relevel" the characters reincarnated together: BRD/CLR/IKS reincarnated in one
sitting became "relevel 16", leveled apart in lanes. 0.10.60 already numbers every relevel by Campaign's count of
reincarnations ("relevel 13 of 48 in your campaign"). The user, 12-01: "Just because BRD/CLR/IKS got reincarnated,
doesn't mean that's the relevel. The relevel is the TRIO that goes from 1 -> 50 or from ANY level to ANY other level
... Track the trios that level. Only track reincarnations for the purpose of deleveling to 1, and xp penalty
tracking (which we can infer I think, and will need to post 3/3 when the log won't notify us)."

**The end goal (the user, 12-01):** insights, not only measurements. "How can I go faster? How can I see more of EQ?
What is the community doing? Why is the community doing it this way?", easy to take in. Today the numbers are by
level ("what's normal at level 20"); later, "how my WAR/DRU/BRD compares to other WAR/DRU/BRDs that are sharing",
and what specific trios or carries have in common.

## Settled (the user, 12-01)

1. **Every character in the trio counts.** WAR and DRU at 50 carrying a BRD 1→23 is one relevel, "WAR/DRU/BRD · BRD
   1→23". Levels/h, motes/h and every other number belong to the trio, capped helpers included.
2. **One concept, one name.** Campaign is the planning ground for what ends up in History: a planned relevel and a
   played one are the same thing, with one number. No "run" beside "relevel". A reincarnation is an event inside it
   (a character to 1, its penalty rank up).
3. **A partial relevel counts for the levels it covers.** A 20→50 counts toward typical from 20 to 50 when it says
   something; band by band, as routes compare (design rule 18).
4. **Who earns XP stays the game's** (design rule 30's first half): the lowest member or members earn, the rest wait.

## Open: the design pass answers these, with pictures

- **When a relevel ends, and how it resumes.** The user: "a relevel only ENDS when it reaches max XP", but swapping the
  trio shouldn't simply end it, "or if it does, there should be a clever way to resume it". The two cases:
  - WAR/DRU/BRD takes the BRD 1→25, then SHD/SHM/BRD takes it 26→50.
  - WAR/DRU/BRD is set down for days, other trios are played between, then picked up again.
  The lead's sketch, one option among others: a relevel runs until its leveling character(s) reach the cap and is
  made of trio stretches, each number attributed to its stretch's trio; the same trio picked up again resumes.
- **One numbering** across Campaign, History and Home, replacing 0.10.60's reincarnation count, and what players who
  read "relevel 13 of 48" see when it changes.
- **The race and typical by level range,** with partial relevels in.
- **How each choice sets up trio-to-trio comparison** with sharers later (that later step changes what's sent: risky).
- **The penalty rank** from counted reincarnations, and asking for 3/3 where the log can't say.
- What shipped that changes: 0.10.60's numbers and words, Campaign's runs, design rule 30's last half, Home's "Up next".

## Options (design pass)

**12-01, the designer.** The user picks on [relevel-model/choices.html](relevel-model/choices.html) (pictures, my
picks preselected, a note per question, Save). The pictures are sketches with made-up numbers, rendered from HTML in
the app's colours; nothing here is built. Every option keeps the four Settled answers. "Later" says what each makes
easy or hard for comparing a trio with sharers' same trio; that step changes what's sent and is not designed here.

### 1. When a relevel ends, and how it resumes (`ends`)

Both of the user's cases are on each picture. "Ends" means the ding to 50 of the last character leveling (rule 25:
a reincarnation needs only the ding and the bar after it is banked; Home is then on Farming, rule 16). The page asks
the user to say if "max XP" meant a full bar.

| Option | What the player sees | Cost | Later |
|---|---|---|---|
| **A. Runs to the cap; trios are stretches** (pick) ![](relevel-model/q1-a.png) | One row per climb to 50: "BRD 1→50 · relevel 14 · 2 trios", the strip split "WAR/DRU/BRD · 1→25 · 3.2 h" / "SHD/SHM/BRD · 25→50 · 4.1 h". Set down and picked up: one row, a dashed gap, "set down 7 days at 30, while relevel 16 and relevel 17 were played"; Home: "Back on relevel 15 · WAR/DRU/BRD 30 / 50 · set down 7 days" | A trio carrying two climbs at once (a fresh SHM beside the BRD at 25) is drawn in both, counted once | Easy: the stretch (trio, levels, hours, difficulty) is the unit to compare, and it exists |
| **B. One trio; a swap ends it, linked** ![](relevel-model/q1-b.png) | Relevel 14 "WAR/DRU/BRD · BRD 1→25 · BRD went on in relevel 15 →", relevel 15 "SHD/SHM/BRD · BRD 25→50 · ← from relevel 14". The same three characters, nobody reincarnated between, resume | A climb is two or three rows; the count grows with each swap, so "of 48" can't be known ahead | Easiest to say; "how long is a 1→50" stitches rows back |
| **C. The player says at the swap** ![](relevel-model/q1-c.png) | Home: "BRD 25 is on a new trio: SHD/SHM/BRD. Relevel 14 was WAR/DRU/BRD, 1→25. Is this the same relevel?" [Same relevel, a new trio] [A new relevel] | A question every swap; rule 19 reads play rather than asking | Hard: relevels of different shapes per player |

**Pick A.** It is the user's "a relevel only ends when it reaches max XP", it is what Campaign plans (one planned
relevel, one climb: Settled 2), and every number still belongs to a trio, through its stretch (Settled 1). Resuming
needs nothing clever: a character below 50 that levels again is still on its relevel.

### 2. One numbering (`numbering`)

| Option | Someone who reads "relevel 13 of 48" today sees | Later |
|---|---|---|
| **A. Number the climbs, in Campaign's order** (pick) ![](relevel-model/q2-a.png) | The same number and total. Campaign's "Run 13 of 48" → "Relevel 13 of 48". History's two rows that both said "relevel 11" become "BRD 1→50 · relevel 11 · 2 trios". The climb before the first reincarnation: "first time to 50", unnumbered; reincarnations from Roster's counts take the numbers before the log's first | None: numbers stay on this PC |
| **B. Number every trio that leveled** ![](relevel-model/q2-b.png) | Numbers move once ("Your relevel 13 is relevel 15: relevels 6 and 11 were each played on two trios", a one-time card); "of 48" becomes "36 to go", which can grow with play | None |

**Pick A** (it follows from 1A): nothing a player has read moves, and rule 5's locked count stays.

### 3. Typical and the race by levels (`race`)

Example: relevel 15, SHD/SHM/BRD, the BRD 25→38 so far at D4.

| Option | What the player sees | Cost | Later |
|---|---|---|---|
| **A. Level by level, partials in** (pick) ![](relevel-model/q3-a.png) | A table by levels: "25–30 · 41 min · your typical at D4 44 min · from 7 relevels, 2 of them partial"; "Typical 25→38 at D4: 2.1 h · this relevel 2.0 h · 4 min ahead"; "Best played the same way: relevel 9, 25→38 in 1.8 h (cut from its 1→50)" | A typical 1→50 is a sum of levels, not one relevel anyone played (the best line stays a real one) | Easy: the community's side has the same shape, and sharers' partials count |
| **B. Whole spans only** ![](relevel-model/q3-b.png) | Raced against real relevels cut to 25→50: "Relevel 9 · 3.1 h · best", "Relevel 11 · 3.6 h · typical (the middle)"; "Not raced: relevel 13 (30→50) and relevel 14 (1→25) didn't cover 25→50" | Odd spans race few or none; Settled 3 met only in part | Hard: few sharers cover the same span |
| **C. Same trio first** ![](relevel-model/q3-c.png) | "On SHD/SHM/BRD, 25→38: once before · relevel 6, 2.2 h", then any trio as A; the verdict follows the trio from 3 relevels | A campaign rarely repeats a trio; two verdicts to read | It is the later step, on own play first |

**Pick A.** It is rule 18 with partials in, fills fastest, and keeps the routes yardstick the user chose (usual by
levels and difficulty, best only when played the same way).

### 4. The penalty rank (`penalty`)

A reincarnation is counted from a drop to 1; ranks from 3/3 on aren't announced, so they come from the count.

| Option | What the player sees | Cost | Later |
|---|---|---|---|
| **A. Count; ask where the log can't see** (pick) ![](relevel-model/q5-a.png) | Per member: "WAR ●●● 3/3 · 4 reincarnations counted: 2 announced, 2 from drops to 1 after 3/3"; for one the log came late to: "SHM ●●◌ 2/3? · 2 reincarnations in your log, which started after SHM was first played. Is it at 3/3?" [Yes, 3/3] [No, 2/3]; "+≈60% XP to level, from 12 reincarnations counted · exact once SHM is answered". The answer goes into Roster's counts | "≈" until answered | Easy: the rank at each level is known, so the penalty adjusts at view time |
| **B. Set every rank up front** ![](relevel-model/q5-b.png) | "Your ranks before your log": 16 classes, 16 races and a total | 32 rows the log could mostly find (rule 6); casual players skip it | Wrong when skipped |
| **C. The log alone** ![](relevel-model/q5-c.png) | "SHM ●●◌ at least 2/3", "at least +55% XP to level, from 11 reincarnations in your log" | Penalty and hours run low for anyone who played before logging | Hard: looks slow beside sharers at the same rank |

**Pick A.** Rule 6 (ask only what the app can't find), rule 2 (the guess says so) and rule 1 (the count's source),
on the card where the penalty is read.

### What shipped that changes under these picks

- **0.10.60's numbers** stay. History's rows that share a number (one per trio on one climb) become one row with
  its stretches; report #44's two fixes come with it.
- **Campaign's runs:** "Run 13 of 48" → "Relevel 13 of 48", "Runs 1–12 earn" → "Relevels 1–12 earn"; Home's
  "(run 14 in your campaign)" and "Up next · run 13" (ranks unconfirmed) → "relevel". A planned relevel is a climb
  with its planned trio; a played one may read "2 trios".
- **Rule 30's last half** becomes: a relevel is the climb of its leveling characters to the cap, made of trio
  stretches; each number belongs to its stretch's trio; a reincarnation is an event in it.
- **Home's "Up next"** keeps its words. New: "Back on relevel 15 · … · set down 7 days" on a pick-up; rule 16's
  parked relevels are climbs below 50 whose characters aren't on.
- **The penalty** on Home, Ask and Campaign reads "+≈" with its source until an unknown 3/3 is answered.

### Chosen (the user, 12-01)

- **`ends`: A**, a relevel runs to the cap and each trio that carried it is a stretch. The user's note: "When
  designing this, think of ALL of that swaps that could be made. These are relatively clean. Think about 50 war, 50
  dru, 1 brd level to 25. brd is 25. Then he subs in level 10 shm. now the trio is 10 because of the shm. The brd is
  now helping the shm, but not leveling itself. Think through ALL of the different swaps that can be made, and how it
  _could_ affect designs." Answered case by case in "Swap cases", below.
- **`numbering`: A**, number the climbs in Campaign's order.
- **`race`: A**, level by level, partial relevels in.
- **`penalty`: A**, count from the log and ask where it can't see.
- **The end is the ding**, not a full bar (not answered; rule 25). Only Kunark makes the bar after the ding matter,
  and there it is the head start of the climb to 55 (case 27), so the ding stands.

## Swap cases

**12-01, the designer, second pass.** Every change to who is in the trio and who earns, under the four picks.
Fixed: rule 30's first half (the lowest member or members earn, the rest wait) and the Settled list. The game facts
used: a reincarnation needs the race and three classes at the cap and drops all four to 1 together
([character-relevels-design](character-relevels-design.md), "The game facts"); the race is in every loadout; the XP
to level is the trio's highest class rank at that level, helpers included (docs/pace.md); Kunark's cap is **55**, not
60 (docs/roadmap.md), for buyers only.

Words: a **climb** is a character's way from 1 (or where the log first sees it) to the cap; a **stretch** is a time
one trio played with the same character(s) earning; a character in the trio below the cap that earns nothing
**waits**. A stretch is on the relevel of every character that earns in it.

| # | Case | In the game | Stretch on | Its numbers count toward | History / Home | Under A |
|---|---|---|---|---|---|---|
| **Who comes in** (the climber, BRD, at 25) | | | | | | |
| 1 | A capped helper for a capped helper (DRU 50 out, SHM 50 in) | BRD still earns alone | BRD's relevel, a new stretch | The new trio, from 25 | Strip: a new colour at 25. Home: the new trio, same relevel | Clean |
| 2 | **Lower, below the cap** (the user's: SHM 10 in) | SHM earns alone 10→25; BRD and HUM wait; from 25 all three earn | 10→25: SHM's relevel only. 25→50: both | 10→25 to WAR/BRD/SHM at 10–25; 25→50 once, to both relevels | BRD's row: a grey wait, "helping relevel 12". Home: "Relevel 12 · WAR/BRD/SHM 14 / 50 · BRD and HUM wait at 25 for relevel 14" | **Rule: waits** (swap-2) |
| 3 | Equal (SHM 25 in) | Both earn from 25 | Both relevels | Once, to both | Home: "Relevels 12 and 14 · WAR/BRD/SHM 31 / 50" | Rule: shared stretch, counted once |
| 4 | Higher, below the cap (CLR 30 in) | BRD earns 25→30 alone; CLR waits; then both | 25→30 BRD's; 30→50 both | As 2, mirrored | CLR's row: a wait, "helping relevel 14" | Rule: waits (swap-2) |
| **Who leaves** | | | | | | |
| 5 | A capped helper | By who comes in: 1 to 4 | | | | Clean |
| 6 | **The climber** (BRD 25 out, ENC 50 in) | The race (HUM 25) is still below the cap and in every loadout: it earns alone on three capped classes | Relevel 14 goes on: "WAR/DRU/ENC · HUM 25→50"; BRD set down inside it | The new trio, HUM's levels | Row: BRD's lane ends at 25, the strip goes on; Home: "Relevel 14 · WAR/DRU/ENC · HUM 25 / 50" | Clean, and surprising: swapping the BRD out doesn't stop the relevel |
| 7 | The climber, race already at the cap | Three capped classes and a capped race: nobody earns | No stretch | Farming (rule 16) | Relevel parked: "BRD 25 / 50"; Home on Farming | Clean |
| 8 | A co-climber (BRD and CLR at 30, CLR out) | BRD (and race) earn on | Same relevel | The new trio | CLR set down at 30 inside the row | Clean (swap-1 decides the row) |
| 9 | Two out at once, two in at 1 | Both new ones earn together | Their relevel(s) | Once | As 3 | Clean |
| 10 | All three out (another trio) | The other trio's climbers earn | Theirs | Theirs | The first relevel parked; picked up later, a dashed gap (q1 case 2) | Clean |
| **Several climbing** | | | | | | |
| 11 | Three at different levels (BRD 15, ENC 20, WAR 25) | BRD 15→20, BRD+ENC 20→25, all three from 25 (rule 30) | Split at 20 and 25, each on the relevel(s) of who earns | Once each | Waits drawn on the rows of those waiting | Rule: waits; counted once |
| 12 | Two climbing together, one set down | As 8 | | | | Clean |
| 13 | Reincarnated together, climbed apart (HUM/BRD/CLR/ENC to 1; CLR and ENC set down at 1) | BRD and HUM climb on WAR/DRU; CLR and ENC later | Relevel 14 | Each stretch's trio | One row open for weeks, or a row per climb | **Rule: what relevel 14 is** (swap-1) |
| **One climber, many trios** | | | | | | |
| 14 | Carried by several trios in turn (q1 case 1) | As 1 | One relevel | Each stretch's trio | "2 trios" | Clean |
| 15 | Two trios on alternate days | Stretches alternate | One relevel | Each stretch's trio | Strip in time order, a colour per trio; the row's line sums per trio ("WAR/DRU/BRD 3 stretches 4.1 h") | Clean, a drawing rule |
| 16 | Set down for days, picked up (q1 case 2) | | | | Dashed gap, "Back on relevel 15" | Clean |
| 17 | Set down while its character helps another climb | = 2 or 4 | | | | Rule: waits |
| **Reincarnations mid-climb** | | | | | | |
| 18 | A helper reincarnated mid-climb (WAR 50 with two capped classes and a capped race, BRD 25 on the bench) | A new relevel at 1, new race included. Back with the BRD, **the new race at 1 is lowest: the BRD waits until it reaches 25** | 1→25: the new relevel; from 25: both | As 2 | BRD's row: a wait, "helping relevel 16" | Rule: waits; surprising |
| 19 | A character reincarnated before its climb reached 50 | Impossible: all four must be at the cap | | | | No case: a climb always ends first |
| **No reincarnation before it** | | | | | | |
| 20 | A new character's first climb | All four from 1 | "First time to 50", unnumbered (q2 A) | Typical at those levels | As a relevel, no number | Clean |
| 21 | A class first played later, at 1 (if the game starts it at 1: check) | It earns as any climber | "First time to 50 · SHM", unnumbered | As 2 | Waits drawn on the others' rows | Clean |
| 22 | The log starts mid-climb (BRD first seen at 30) | | The relevel before the log's first, by Roster's counts; with no counts, "started before your log", unnumbered | 30→50 only (Settled 3) | "BRD 30→50 · before your log" | Clean, a numbering rule |
| 23 | A 4th reincarnation of a class (no AA line) | Seen as a drop to 1 | A new relevel | | | Clean (q5 A) |
| **The cap** | | | | | | |
| 24 | No Kunark | Cap 50 | Ends at 50 | | | Clean |
| 25 | Kunark, a climb going on 12-08 | Reincarnating now needs 55 | Ends at 55 | Typical to 55 | "Relevel 15 · ends at 55" | Rule: a climb ends at the cap of the day its last character reaches it |
| 26 | Kunark, the app assumes it and the player hasn't it | A climb at 50 looks unfinished | | | Home asks (kunark-owned-choice), then it ends at 50 | Clean |
| 27 | **Kunark, relevels done at 50 climb 50→55** | WAR, DRU, BRD from three relevels level together | None of them, or all three | 51–55, at +0% (rule 10) | A row "To 55", or three relevels reopened | **Rule** (swap-3) |
| **Around the trio** | | | | | | |
| 28 | A swap changes the XP to level (DRU 3/3 out, SHM 2/3 in: +30% → +20%) | The trio's highest class rank sets the bar | | Each stretch at its own penalty; comparisons adjust at view time | Each stretch shows its "+% XP" | Rule: the penalty is the stretch's |
| 29 | Grouped with other players | XP is split | As the trio's | The trio's, marked grouped (rule 31) | | Clean |
| 30 | Fewer than three classes on (if the game allows: check) | | As any | Named by what's on ("BRD · HUM") | | Clean |
| 31 | A level lost to a death | | | Net levels, the hours spent included | | Clean |
| 32 | The race alone on three capped classes (the guildmate's rotation) | | The race's relevel | "WAR/DRU/BRD · HUM 1→10" | | Clean |
| 33 | Two relevels climbing together to the end (3, 11) | | Both | Once, in Campaign's hours and in typical | Campaign shows both "Leveling"; History draws the stretch on both rows, "with relevel 12" | Rule: counted once |
| 34 | **Each class 1→10 on its own, then together** (the user, 12-01: WAR/DRU/BRD + race to 1; WAR/CLR/ROG, ENC/DRU/MNK, SHD/WIZ/BRD each take one class 1→10 at D4 New Sebilis, then WAR/DRU/BRD 10→50) | Race and WAR earn 1→10 together; then DRU alone (race waits at 10); then BRD alone (race waits); then all four 10→50 | One relevel, four stretches | 1–10: three stretches, each its own trio; 10–50: one. Nothing twice | History: one row, "4 trios". Home per stretch, "HUM waits at 10" (a wait inside its own relevel) | Clean under A; one question: how far along a relevel is while its members sit at different levels (`concept`, choices.html question 8; the lead picks its lowest member, with each member beside it) |

### The rules A needs

- **Waits** (2, 4, 11, 17, 18): a climber in the trio that earns nothing is waiting, not set down. **swap-2.**
- **What a relevel is when its four climb apart** (13). **swap-1.**
- **Kunark's 50→55 after a finished relevel** (27). **swap-3.**
- **One stretch, counted once** (3, 11, 33): a stretch where characters of two relevels earn is drawn on both rows,
  "with relevel 12", and counted once in Campaign's hours, totals and typical.
- **The penalty is the stretch's** (28): each stretch carries its trio's XP to level. Players may not expect a helper's
  rank to change their climb: it's an insight for later ("a 1/3 helper levels this BRD faster").
- **A climb ends at the cap of the day its last character reaches it** (25), from the player's cap (kunark-owned).
- **Numbering a climb the log came late to** (22): Roster's counts, else "before your log", unnumbered.
- **Drawing alternate days** (15): time order, a colour per trio, sums per trio.

### swap-1. Reincarnated together, climbed apart (`swap-1`)

| Option | What the player sees | Cost |
|---|---|---|
| **A. The four it reincarnated, until all four are at the cap** (pick) ![](relevel-model/s1-a.png) | One row per number: "Relevel 14 · HUM/BRD/CLR/ENC to 1 · Nov 28 · 2 trios", stretches naming who climbed, "CLR 1 · ENC 1 · not played since" on the strip; Campaign as today (rule 17) | Open until the last of the four is at the cap; its hours add stretches weeks apart |
| **B. A row per climb, under the reincarnation's number** ![](relevel-model/s1-b.png) | "BRD + HUM 1→50 · relevel 14 · done", later "CLR + ENC 1→50 · relevel 14" | One number on two rows (what `numbering` A merged); "how long was relevel 14" has two answers |

**Pick A.** It is Campaign's run (Settled 2: the planned relevel and the played one are the same thing) and rule 17
already shows it leveling; each stretch still names its trio, so "the trio that levels" is on the strip. The q1-a
picture's title "BRD 1→50" becomes "Relevel 14 · HUM/BRD/CLR/ENC" where the four climbed apart.

### swap-2. A climber the trio carries but doesn't level (`swap-2`)

The user's case: BRD 25 (relevel 14) with SHM 10 (relevel 12).

| Option | What the player sees | Cost |
|---|---|---|
| **A. It waits** (pick) ![](relevel-model/s2-a.png) | Relevel 14's strip: a grey hatched "waits at 25 · helping relevel 12", not counted in its hours. Home: "Relevel 12 · WAR/BRD/SHM 14 / 50 · BRD and HUM wait at 25 for relevel 14, and climb again with the SHM from 25"; at 31, "Relevels 12 and 14 · WAR/BRD/SHM 31 / 50 · SHM, BRD and HUM level together" | A third kind of segment (played, set down, waiting) |
| **B. It's set down** ![](relevel-model/s2-b.png) | A dashed gap, "set down 1.4 h at 25, while relevel 12 was played"; Home lists "Parked: relevel 14 · BRD 25 / 50" | "Parked" names a BRD that's in the trio on screen (rule 16); the row can't tell waited from not played |

**Pick A.** It says what the user said: "the brd is now helping the shm, but not leveling itself". The wait counts
toward nothing of relevel 14's: those hours, levels and motes are relevel 12's.

### swap-3. Kunark's 50→55 for relevels done at 50 (`swap-3`)

| Option | What the player sees | Cost |
|---|---|---|
| **A. A climb of its own, unnumbered** (pick) ![](relevel-model/s3-a.png) | "To 55 · WAR/DRU/BRD · HUM · from Dec 8", 50's banked bar as its head start, "+0% XP"; Home "To 55 · WAR/DRU/BRD 53 / 55"; Campaign unchanged | A row without a number |
| **B. Reopen the relevels it continues** ![](relevel-model/s3-b.png) | Relevels 10, 12 and 14 back to "Leveling", "1→55 · reopened Dec 8", one stretch on three rows | Done comes undone a week after Campaign said so |

**Pick A.** What finished stays finished (rule 5), like "first time to 50" (`numbering` A). A climb still going on
12-08 ends at 55 either way (case 25).

## Reusable from history-levelings' branch

Who earns across reincarnations (`RelevelLevelings`, red-first `SharedLevelingTests`); report #44's two fixes (a
parked relevel listed, Newest by number), still wanted; the architect's mutation proofs (which tests catch nothing).

**Tier:** the design pass alone is docs (the designer, about 200k). The rebuild is likely risky: what's stored changes.

## Decided (the user, 12-01, second round): classes relevel, trios are how

**This replaces the picks above where they differ** (questions 1, 2 and swap-1; the Swap cases table is read with
it). The user, on the choices page's questions 5–8:

- "The core of this is that CLASSES relevel. Trios are simply mechanisms to do that. The trios can be fluid and
  ephemeral."
- On swap-1: "Reincarnated together is irrelevant ... What if CLR/ENC/BRD NEVER pair up as a trio? ... it also could
  just be that the user is trying to get all of his classes down to level 1 quickly, and he'll create his leveling
  trios later."
- On swap-2 (helping): "I like that ... Yes, if we can reliably know that, then I think it's great."
- On swap-3: "Agree. Releveling is as good as the gaming session(s) that use it. Once trios are swapped around, the
  relevel shouldn't try to resume itself days, weeks or even months later."
- On the concept (case 34): "it may be something that is stitched together after. Remember, reincarnations are an
  event. They're not necessarily indicative of a relevel trio. The 1->10 stints would be short relevels (from 1 to
  10), and then once the new trio is made and it starts at 10, it can stitch the history of the other classes on how
  it got to 10 (if we care about that - not even sure we do). It could just be that 10->50 is a brand new trio."

### The model, from those answers

1. **A relevel is one trio's unbroken leveling**: from the level its climbing member(s) start at to where they stop.
   It goes on across sessions while that trio is the one played, and ends when another trio earns XP (any change of
   the three, a capped helper included) or when its climbers reach the cap of the day. It never resumes: the same
   trio picked up after other trios is a new relevel. Short ones count ("WAR/CLR/ROG · WAR 1→10").
2. **Classes (and the race) relevel**: each keeps its level, XP bar, reincarnations and penalty rank (rule 30's first
   half). A class's way from 1 to the cap is the sum of the relevels it earned in. Stitching that into one "how my
   BRD got to 50" view is **not built now** (the user isn't sure it's wanted): the data allows it later.
3. **A reincarnation is an event**: it drops the race and three classes to 1 and raises their ranks. It makes no
   relevel and groups nothing. Campaign plans reincarnations; History records relevels.
4. **Helping** (swap-2 A): a member below the cap that earns nothing in a relevel is shown "helping", where the
   levels say so reliably. Its own relevel isn't held open by it (1).
5. **Kunark** (swap-3 A): a trio leveling 50→55 is simply a relevel, "WAR/DRU/BRD · 50→55". Nothing reopens.
6. **Typical and the race by levels** (question 3 A) and **the penalty rank counted, with one question where the log
   can't see** (question 4 A) stand as picked. Each relevel carries its own penalty (case 28).
7. **The lead's defaults, for the user to correct** (they set words, not the engine):
   - Days without play between two sessions of the same trio, with no other trio earning between: the same relevel.
   - Relevels are named by trio and span ("WAR/DRU/BRD · BRD 1→23"), not numbered. Campaign's "of 48" counts
     reincarnations, so "Run 13 of 48" and 0.10.60's "relevel 13 of 48" become "reincarnation 13 of 48" where they
     count reincarnations. (Question 2's "number the climbs" had nothing left to number.)
   - A relevel with no XP earned (a trio swapped in and out with no kill) isn't one, and doesn't end the one around it.

### The branches (the user approved four, 12-01; before 1.0)

1. **relevel-model** (this branch, risky): the engine and what's stored: relevels as unbroken trio levelings,
   helping, reincarnations as events with counted ranks, the 3/3 answer stored. Reuses history-levelings' "who
   earns" code and tests. Reads trios from loadout events, so real data needs **swap-pair-misread** (another
   session's fix, risky) to be right; the engine is built and tested on its own cases.
2. **relevel-race-by-levels** (standard + designer): typical and the race by level range, short relevels in.
3. **relevel-history** (standard + designer): History's relevel rows, helping, report #44's two fixes, queue row 14.
4. **relevel-words** (standard + designer): Campaign and Home words, reincarnation counts, the penalty "+≈" and the
   "Is it at 3/3?" question.

## Branch 1, relevel-model: the engine and what's stored (qa, 12-01)

**Why, for this branch:** players see no change yet. The engine learns the unit the user chose, so branches 2–4 only draw
it: every relevel, its trio, its climbers and its span, who helped, its hours and penalty; each class's counted rank and
whether it's sure. Today a relevel is a reincarnation's journey (`Relevels.Of` trusts a matched journey's `Done`), so a
rotation (case 34) is one row and a picked-up trio resumes a relevel days later.
**Players:** everyone who relevels. Worst for the rotation player (case 34, the guildmate) and for **new to the app, old
to the game**: a log that starts mid-climb has no relevel today, and a class past 3/3 isn't counted at all.

### Done when
- [x] One trio's relevel goes on across sessions, days apart - `OneTriosRelevelGoesOnAcrossSessions`
- [x] It ends when another trio earns XP, a capped helper swapped in included - `ARelevelEndsWhenAnotherTrioEarnsEvenACappedHelperSwap`
- [x] The same trio picked up after another is a new relevel; a reincarnated class never played is in none - `TheSameTrioPickedUpAfterAnotherIsANewRelevelAndNeverResumes`
- [x] A reincarnation is an event: one burst, its ranks counted, no relevel of its own and none held open - `AReincarnationIsAnEventAndMakesNoRelevel`
- [x] A trio swapped in and out with no XP makes no relevel and doesn't end the one around it - `ATrioSwappedInAndOutWithNoXpMakesNoRelevelAndBreaksNone`
- [x] Case 34 is four relevels: Barbarian+WAR 1→10, DRU 1→10, BRD 1→10, then all four 10→50, done at the cap - `EachClassOneToTenThenTogetherIsFourRelevels`
- [x] A member below the cap that earns nothing in a whole relevel is helping, at its level; each crawl is in one relevel only - `TheRaceHelpsWhileAClassLevelsAloneAndHelpingIsCountedForNobody`
- [x] Rule 30's BRD 15 / ENC 20 / WAR 25 on one trio is one relevel 15→30, three levelings, each climber's own span - `ClimbersAtDifferentLevelsLevelLowestFirstInOneRelevel`
- [x] The race alone on three capped classes is a relevel (case 32) - `TheRaceAloneOnThreeCappedClassesIsARelevel`
- [x] The climber swapped out leaves the race climbing (case 6); a helper's reincarnation brings a new race at 1 that levels first while the BRD waits (case 18) - `TheRaceClimbsOnWhenTheClimberIsSwappedOutAndANewRaceLevelsFirst`
- [x] Kunark: 50→55 after a relevel done at 50 is a new relevel; the old one stays done - `KunarksFiftyToFiftyFiveIsANewRelevelAndTheOneDoneAtFiftyStaysDone`
- [x] A climb going on when Kunark opens ends at the cap of the day, 55 - `AClimbGoingOnWhenKunarkOpensEndsAtTheCapOfTheDay`
- [x] A log that starts mid-climb has a relevel from the level it first sees, marked before the log - `ALogThatStartsMidClimbHasARelevelFromWhereItFirstSeesIt`
- [x] Each relevel carries its own penalty: the trio's highest class count when it started (case 28) - `EachRelevelCarriesItsOwnPenalty`
- [x] A class past 3/3 is counted from its drop to 1, with the race's line or with no line at all (case 23) - `AClassPastThreeOfThreeIsCountedFromItsDropToOne`, `AReincarnationWithNoLineAtAllIsCountedFromTheDropToOne`
- [x] A class played before the log with no stated rank is unsure; one the log states is sure - `AClassPlayedBeforeTheLogHasAnUnsureRankAndOneTheLogStatesIsSure`
- [x] The 3/3 answer is kept and read back: Yes sets 3, No keeps the log's count, both sure - `TheThreeOfThreeAnswerIsKeptAndSetsTheRank`
- [x] Old data reads under the new model with nothing lost: a re-read, the stored route keys and counts still found - the proof the architect names under Decisions

### Edge cases
- **Nothing yet, or a reincarnation alone:** no relevels; the event still counts in Campaign. A relevel of one kill with XP counts (short ones count); one with no XP isn't a relevel.
- **Play the log never saw:** case 22 starts at the first level seen, `BeforeLog`; members it never placed are at the trio's shown level. Ranks stay unsure until answered or stated.
- **The rules change:** the cap is each day's (`Expansions.CapOn`); a non-buyer's stays 50 (kunark-owned decides). A death's lost level counts as net levels.
- **A file format from one watch:** trios come from `PlayFacts`' replay, never `loadout_events.time` alone (swap-pair-misread). A drop to 1 counts only from a /who or a ding, never a slot row alone, so a misread slot can't fake a reincarnation.
- **Same name, different thing:** the same three classes in any order are one trio (`ClassNames.TrioKey`); two relevels of one trio are told apart by their start.
- **Old versions in the field, re-sends:** what's sent stays as today (journey rows by reincarnation); no field changes meaning, so nothing is re-sent.
- **Something leaving the PC:** a relevel's key holds a clock time; it stays in settings.json.
- Open-world hunts and other instances join the relevel of the trio that played them, as journeys do today (`FieldByTrio`).

### What's stored, and how old data reads
Relevels are worked out from the visits, never stored. New on disk: the 3/3 answers (settings.json, per character beside
`EnteredCounts`) and silent reincarnations in the roster (a re-read: engine version 28, `reread: true`). A key that changes
meaning: `Routes.FromHere` (`TrioKey@Reincarnated`, one per reincarnation) must still find the relevel it was saved for.

### Left for the architect (Mode: decide)
1. **The unit's home:** `TrioRelevels.Of` beside `Journeys` (the stub), or `Journeys.Build` regrouped; what `Relevels.Of` becomes (recommended: Campaign's reincarnations with their members' state, no `Done` from a journey). Views read journeys until branches 2–4.
2. **What's sent:** `SharedRelevel` stays per reincarnation in this branch (recommended); trio relevels go out only with the comparing step.
3. **Route keys:** `FromHere` keyed by the relevel's start, an old `TrioKey@Reincarnated` read as the first relevel of that trio after it (as `OldRelevelKey` is read today).
4. **The 3/3 answer:** a map beside `EnteredCounts` (`RankAnswer(AtThree, AsOf)`: Yes = at least 3 as of AsOf, plus the log's after), or folded into `EnteredCounts`. And the rule for unsure (played before the log, no stated rank, count below 3).
5. **Counting a drop to 1:** the evidence (a /who or ding at 1 of a loadout last seen at the cap, with or without the race's line), the version bump and `RereadGuardTests`' hash.
6. **Who earns across reincarnations:** levels kept per member, not per burst (history-levelings' `Owner`/`BurstInfo`); what "earned XP" is (an XP line or ding below the cap; play at the cap is farming).

### Not doing
- History rows, Campaign and Home words, the race by levels, the "Is it at 3/3?" question on screen: branches 2–4.
- Stitching a class's relevels into "how my BRD got to 50" (the user isn't sure it's wanted).
- Fixing swap rows read wrong after a restart: swap-pair-misread.
- From history-levelings, taken: its fixture shape (`RunFrom`, here `Crawl` on any day) and "who earns across reincarnations" (decision 6); its shared-leveling scenario lives on as case 18's test. Not taken: `RelevelRows` (rows are branch 3).

### Where
- `src/EqlPathfinder.Engine/Analysis/TrioRelevels.cs` (new, a stub now): `TrioRelevel`, `ClimberSpan`, `RelevelEnd`, `TrioRelevels.Of`, `RankAnswer`.
- `Analysis/RelevelLevelings.cs`: who earns, by member across reincarnations. `Analysis/Relevels.cs`, `Analysis/Journeys.cs`: per decision 1.
- `Tracking/Tracker.cs` (the reincarnation burst, near line 640: a drop to 1 counted); `Tracking/EngineState.cs` (`Incarnation.Sure` and `Roster.Apply(entered, answers)`, stubs; `CurrentVersion`).
- `src/EqlPathfinder.App/AppSettings.cs` and `App.Settings.cs` (beside `SaveCounts`): the answers kept. `Live/TrackerService.Queries.cs`: one cached answer per play revision.
- Tests: `tests/EqlPathfinder.Engine.Tests/TrioRelevelTests.cs`.

## Decisions
The architect, 12-01, before code, for branch 1. **(test first)** marks behaviour qa's 18 tests don't hold yet: each
gets its failing test before its code. Where a line here differs from "Left for the architect" or "Where", this wins.

1. **The unit's home is `TrioRelevels.Of`, new beside `Journeys`. Nothing that draws or sends moves in this branch.**
   `Journeys.Build`, `Relevels.Of`, `HomeState`, Campaign, routes and `SharePayload` keep reading journeys: regrouping
   `Journeys.Build` would move every page and every shared relevel's id in one release. Each view moves in its own
   branch (2 the race, 3 History, 4 Home and Campaign, where `Relevels.Of` gives way to `Campaign.Events` with
   `TrioRelevels.Members`, 11). `Journey`, `Relevels.Of` and `RelevelLevelings.Apply` go with their last reader.
2. **One pure pass** (rule 15). `Of(PlayFacts, EngineState, TrackerOptions, field)` as the stub has it: its inputs are
   the visits with `facts.Pairs`, the roster's times and `o.CapOn`. No store and no clock: `Cap` is the cap on the day
   of its last play (`o.CapOn(End, To)`), which is what the two Kunark tests hold. `Of` and `Members` are the entries;
   the pass and its helpers are `internal`. `TrackerService.TrioRelevels()` keeps one answer under `Journeys()`'s key,
   on the tracker's thread as `Journeys()` is.
3. **What earns, and what ends a relevel.** A visit or hunt earned XP when it began below the cap of its day, isn't
   `PlayedOnACapLoadout`, and holds a kill with XP (a percent or an unknown amount: rule 11) or levels gained. Only
   those make, join or end a relevel. It ends when: another trio earns (`OtherTrio`); its climbers reach the cap of
   the day (`Cap`); one of its four reincarnates between two of its sessions (`Reincarnated`, new: its levels start
   again, so the span would run backwards) **(test first)**; XP is earned with no trio known (`UnknownTrio`, new: that
   visit is in no relevel, and saying "another trio" would be a guess) **(test first)**. Play at the cap by another
   trio is farming and ends nothing **(test first; the user's to confirm, see the report)**.
4. **Who earns: a level for each member, kept across trios and reincarnations, in that one pass** (history-levelings'
   rule, no longer by burst). A member is at 1 from each of its reincarnations (`Incarnation.Seen`), at the cap of the
   day from each time the log saw it there (5), and between the two where the pass's own visits took it. The shown
   level is a floor for everyone on (the lowest is shown). A member the pass hasn't placed takes the shown level when
   no placed member is at it (case 22, and `BeforeLog`: the relevel's first visit is what placed its lowest climber,
   above 1). When a placed member already explains the shown level, the unplaced one is capped help, as members
   outside the burst are today: a veteran's WAR beside a fresh BRD isn't said to climb from 1 **(test first)**.
   The rule for one kill (lowest open members, the catch-up) is one function, called by this pass and by
   `RelevelLevelings.Apply` (rule 8).
5. **What's stored: the checkpoint's roster only. No table, no column, no settings key.** New on `Incarnation`:
   `CapSeen` (each time the log first saw it at the cap, one for each life; today `ReachedCap` is cleared at the next
   reincarnation, so nothing says who was capped help in an earlier relevel) and `Unannounced` (the times in `Seen`
   that came from a count, 6). New on `Roster`: `LogCameLate`. `Sure` is set where `Rank` is.
6. **A reincarnation with no line is counted only where two /who's pin the loadout.** The last /who before names the
   trio and race at the cap of the day, the next /who names the same three classes, and no swap row lies between
   (rows only ever refuse a count, so a misread or late row can't make one). Then: (a) a burst between them with fewer
   than four lines, every member it names one of this loadout's four: the rest of the four are counted at the burst's
   time (a burst of four lines, or one naming a class outside the loadout, was another loadout's and counts none), so
   `Campaign.Events` sees one event and `Journey.Reincarnated` doesn't move (9); the game wrote a line that second, so
   each was at 3/3 before and its count is at least 4 **(test first)**. (b) no line at all, the same race, the second
   /who at level 1 (a death's 49 is no drop): all four counted once at that /who. Each gets what a line gives
   (`Seen`, `SeenLevels`, level 1, `ReachedCap` cleared). **The limit:** a loadout swapped away before its next /who
   isn't counted, as today; a typed count still wins (`Roster.Effective`). An existing test whose fixture has a race's
   line with no class lines changes meaning under (a): it is reported, not edited.
7. **Ranks.** Without an entry the rank is the larger of the log's count and its last stated rank plus what the log saw
   after it (today a stated 3 hides a 4th). `Sure` when a count was entered, or the log has a line for it, or its count
   is 3 or more; otherwise unsure only when `LogCameLate` (a member first seen above level 1, or a line for a member
   never seen at the cap), so a new character is never asked. Branch 4's "≈" is one function beside `TrioRank`
   (`TrioRankSure`: no unsure class, read as 3, would raise it), added there with its test.
8. **The 3/3 answer is an entered count** (question 4 A: "the answer goes into Roster's counts"; branch 4 posts
   `counts`). The buttons state counts: "Yes, 3/3" is `EnteredCount(3, now)`, "No, 2/3" is the log's count then.
   `Roster.Answer(incarnation, atThree, asOf)` gives the count; `RankAnswer`, `Apply(entered, answers)` and the
   App-side store in "Where" go, and `TheThreeOfThreeAnswerIsKeptAndSetsTheRank` applies the two counts and keeps its
   four assertions. One writer, shown and corrected on Roster, and a rolled-back build still reads it.
9. **Route keys don't change in this branch.** Home's relevel on stays `Relevels.Of`'s, and 6(a)'s time keeps
   `TrioKey@Reincarnated` what it was. For branch 4, decided here: a `TrioRelevel`'s key is `TrioKey@Start`; a saved
   `TrioKey@Reincarnated` is read for the trio on before its first XP and for the first relevel of that trio after
   that time, as `FromHereFor(key, oldKey)` reads `OldRelevelKey` today. A choice ends with its relevel.
10. **What's sent: no new field and no new unit.** `SharedRelevel` stays per reincarnation (trio relevels go out with
    the comparing step). `SharePayload` leaves `Unannounced` times out of `SharedReincarnation` **(test first)**: a
    counted one goes out with that step, marked. What does change is a value: the rank on crawls, hunts and relevels
    of a trio with a class past 3/3 rises to the count (it was low), and those units go up again once, under the
    server's daily limit. `site/privacy.html` already says the rank is sent; no `job: true`.
11. **What branches 2–4 read, so no view sums or re-solves** (rule 14). On `TrioRelevel`, beside the stub's fields:
    `Kills`, `Levels`, `Finished`, `LevelsPerHour` (`Rates`), `T5`, `Deaths`, `Legs`, `Curve` and `RankAtLevel`/`XpAt`
    as of `Start`, each from the function `Journey`'s comes from; `Key` (9). `TrioRelevels.Members`: each class and
    race the log knows with its level now, rank, `Sure`, last reincarnation, and the trio and day it last earned on
    (null: not leveled since it reincarnated) **(test first)**. A number a later branch shows and this lacks is added
    to the record there.
12. **Engine version 29, after swap-pair-misread's 28.** That branch merges first: it mends trios players have wrong
    now, and this engine reads them through `facts.Pairs` alone (never `loadout_events`, `Stints` or a row's `time`),
    so it is right under re-timing on read. Both edit the `CurrentVersion` line and `RereadGuardTests`' two constants,
    so the second merge stops on a conflict and can't pass silently. Part 3 merges main, keeps both notes on the line,
    and sets the hash the guard prints. The fixture gains its own array (a /who at the cap, the race's line alone, a
    /who of the same trio at 1), added last, so a change to 6 moves the hash. Note: `reread: true`.
13. **The proof of "old data reads with nothing lost":** the guard at 29 with that fixture; a saved `FromHere` entry
    still in force on case 23's log (the key is the race's line's time, as an app before this saved it); a typed count
    before a counted reincarnation gives count + 1, and one typed after it wins; and the suites over `Journeys.Build`,
    `Relevels.Of`, Campaign and Home pass unchanged **(test first, the first three)**.
14. **Taking it back, limits, players.** Relevels are worked out when shown and the roster by a re-read, so a wrong
    rule is undone by a revert and one more version; settings.json holds nothing new. The pass is once for each play
    revision, not for each page. Players with a class past 3/3 do see this branch: its count, the XP to level and
    Campaign's reincarnations made rise to what they are. The release note says so; no new words or surfaces.

### The build, in parts (each committed, the suite green on what it claims)
- **Part 1, the roster (about 150k):** 5, 6, 7, 8, 10's filter, the version and guard (12), 13's tests. Turns green:
  the two past-3/3 tests, the unsure test, the 3/3 answer test.
- **Part 2, the unit (about 220k):** 2, 3, 4 and 11's record. Turns green: the other 14.
- **Part 3, the hand-over (about 100k):** `TrackerService.TrioRelevels()`, `Members`, docs/code-map.md and
  docs/model.md, the release note, then main merged once swap-pair-misread is on it (12).

## Reviews

- architect: 12-01, one must fix and two should fix. Must fix: a reincarnation with no line (6(b)) started a journey, so a new SharedRelevel would go out keyed by a counted reincarnation (decision 10 said no new unit). Fixed: ShareBuilder leaves out a relevel starting at a counted, unannounced time (41a66464, test ACountedReincarnationWithACrawlSendsNoRelevel, 6(a) still goes). Should fix: the CurrentVersion comment (2c9162c5) and Place when every member is above the shown level (6997fd29, with its test). The lead read the send filter; no second review, as no fix changed how the engine works.
- designer: not needed, nothing is drawn: TrioRelevels has no page yet (branches 2-4 draw it); the counts that rise are today's numbers, and the release note says so.

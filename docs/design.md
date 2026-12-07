# Design: what the app owes the player

The `designer` agent's page. It designs what players see before code is written, and checks the rendered result
afterwards (docs/roles.md). Every rule here came from something that went wrong, and its case is beside it. When the
user corrects a design decision, add the rule here in the same branch, so no session makes that mistake again.

## Who plays

Check every screen as each of these. Most design mistakes so far were right for the first player and wrong for another.

| Player | What's different for them |
|---|---|
| **The regular** | Logs every session, has months of history, shares. Every page has plenty to show |
| **New, log just turned on** | Installed today and turned `/log` on today. Almost nothing to show. A page must say something true and useful with no data, and never a zero that reads as a fact |
| **New to the app, old to the game** | Played for years before logging. The log shows no reincarnations though they have many, so their ranks are a guess until they set their counts |
| **Not sharing** | Reads the community numbers, sends nothing. None of their own play is in what they compare against |
| **Sharing, among few sharers** | Their own play is a large part of "players who share" unless it's taken out |
| **Casual** | Doesn't know the game's math: what a fragment is worth, how high to take gear. Wants the recommended answer without having to understand the question |

## Rules

1. **Say what a number is and where it comes from.** Upgrades said "2 Greater → 1 Superior" without saying motes or
   fragments. The farm rate now names its source on every page that uses it.
2. **Never show a guess as a fact.** Leave it out, or say it's a guess and how to make it right. Hours for a trio
   the player had never played were removed in 0.9.37: "it feels wrong to even guess at it".
3. **Warn only when certain.** "Your log is off" fired during patching and at character select. It took two fixes
   to reach the rule: the tracked character is in the world and its log is silent, and only then.
4. **Show partial progress, never only a count of finished things.** "0 of 16 classes at your goal", with every
   class at 1/3, read as data that hadn't synced. Show ranks earned (pips, "18 of 48 ranks") beside any such count.
5. **Count what the player has already done.** "Run 1 of 42" for a player six runs in was misleading. Played runs
   are counted and locked: "Run 7 of 48".
6. **Don't ask for what the app can find.** The "Other copies" box asked players to list duplicate items the
   inventory export already held.
7. **A question that needs game math gets a recommended answer as its default.** "How high do you take gear?"
   became "Not sure: recommended", which follows the app's own advice.
8. **The default is the cheapest way to what the player asked for, and time comes first.** In Campaign: the player's
   Must combos, then fewest runs, then least XP to level, then classes before races. A Must is the player's explicit
   choice: it's held above the cheapest path, and its price shows before it's added and in the plan. Unlock now on a
   trio, class or race is the same kind of choice (the user, 11-19: "Unlock now -> must: yes"). When one asks more of
   a class than its goal, the choice wins and the goal says so, with one click to remove or raise it: a goal is never
   raised silently, and no run is spent for it. Everything else,
   the player's preferences and Pathfinder's suggestions, acts only where it costs no run and no XP. Hand edits stay
   possible. The user, 11-19: Must combos "must be held above all else"; and on keeping PAL in every run of a 48-run
   plan, which would reach 200–300% more XP to level a run: "Time is a users most valuable commodity. Our whole motto
   is 'relevel faster', we should lean heavily towards 'time' unless the user explicitly tells us otherwise."
9. **A choice shows that it's chosen, and a click shows its result at once.** A goal the plan already met looked
   the same as no goal. While an answer is on its way, keep what was there, faded. Never blank the page.
10. **The XP penalty is more XP to level, never less XP per kill.** The bar is bigger and a kill gives what it
    always did. "+40% XP to level", never "XP ×1.4". The penalty is by level: a level needs it only for the
    reincarnations made after the trio's classes reached that level, so a new cap's levels need their usual XP at
    first (the user, 11-24: "Level 51-55 however, levels I've never done before, have 0% penalty"). The race
    never counts, at any level (the user decided this 11-30). Show the penalty
    of the level the player is at, and say when it changes along the way.
11. **Pick from what's shown before reaching for drop-downs.** The loadout builder was "a lot of drop downs".
    Goals first, then a picker for hand edits.
12. **Nothing touches.** The spin arrows sat against the number in Your motes. Controls get room, and a box whose
    value is typed selects it on click.
13. **Explain a number where the player is looking**, with an (i) beside it, and keep the long version in Help.
14. **Use the game's words.** Motes, fragments, +9, and the game's race abbreviations (HUM, BAR, ERU, ELF, HIE,
    DEF, HEF, DWF, TRL, OGR, HFL, GNM, IKS, KRN, FRG, HDE) where space is tight.
    A trio is written one way, in the game's order ("PAL/ROG/BER"), and the race follows the classes, never among
    them ("PAL, ROG, BER 44→50 · High Elf 44→50"). The beta showed the same trio three ways, and BAR among 13
    classes at 50 (the user, 12-01).
15. **Names, chat and clock times never leave the PC** (CLAUDE.md). Anything that sends or captures the screen is
    designed around that first.
16. **Home follows the character that's on, and only what's known about it.** Home showed "relevel 7, WAR/CLR/RNG
    32 / 50" while the player was on PAL/MNK/SHM at 50 (report #7): it took the first open relevel. A relevel shows
    only once the loadout on now is known and below the cap; at the cap Home opens on Farming, always; open relevels
    that aren't on are listed as parked, never shown as the one on. The cap comes from the data (50, then 55 from
    Kunark), never a literal.
17. **Campaign says "leveling" for a reincarnated run below the cap, whatever loadout you are on.** Home's "Parked"
    and "Open relevels" are about the loadout on now; Campaign's chip, "Leveling: ...", "Also leveling" and "2 leveling"
    are about the run (the designer proposed "open"; the user chose "leveling", 11-18).
18. **Compare like for like, band by band, and never fold loot into hours.** Home said "To beat: 7.3 h" from
    a relevel played 71% at D0 to a player on a D4 motes route (report #5). Each level band is compared with your
    usual at that band and the difficulty you played it, whatever the rest of the relevel was; where your visits are
    thin, it says so, and players who share may stand beside it, named as theirs and never as your usual (rule 42).
    *Replaced 12-06:* "the players who share fill in, said so". No relevel carries one word ("mostly D4", "mixed"): a finished one
    describes itself by its bands ("D4 1–41 · D1 41–50"). Hours stay plain hours with Major-eq beside them. Net hours
    (loot turned into farming time saved) went to −116 h on 11-18, because a D4 relevel loots ten times what an hour
    of this player's farming does. *Replaced 11-25:* "the route's difficulty picks the relevels it's compared with
    (mostly D4: over half the active hours there)". A relevel played D4 to 35 and then fast had nothing to race (#23,
    #26); the user: "It doesn't know what to compare itself to most of the time."
19. **Read what the player is doing from their play; how they want to level is one personal setting.** Home's
    Fastest | Counting motes switch (0.10.10) and Settings' goal were scrapped on 11-18: "that should be inferred by
    the behavior of the character through logs". **Below the cap, levels/h is always shown and judged**, at every
    difficulty, against your usual at those levels and that difficulty; at difficulties the player farms (default D3,
    D4), in grouped play and in unfinished instances, Major-eq/h is judged beside it. At the cap, Major-eq/h alone; raids by
    boss kills. *Replaced 11-25 (the user, routes):* "Because the goal is ALWAYS releveling … Levels/h should always be
    prominently tracked no matter the goal … Even if I'm doing D4 content, I want to know how my levels/h compare to
    other D4 runs." It replaces "difficulties the player farms, grouped play, unfinished instances and the cap are
    judged by T5-eq/h; the rest by levels/h". A visit is
    compared only with the same kind at the same difficulty: report #9's D4 rows all read "Slower place" against D0.
    The route ahead follows the player's choice of trade (Most motes, Balanced, Fastest, or a row of Ask's table), set
    in Settings → How you play, the tour or Ask, with a default that asks nothing; comparisons never depend on it.
    When play leaves the route for real, Home offers to follow it and changes nothing by itself. *Replaced 11-25,*
    for routes: "only Ask asks what they want" (no goal switch outside Ask). The user made Motes/Balanced/Speed each
    player's choice, with a default, possibly asked in the tour.
20. **"Typical" is the middle of your own plays; "usual" is only a verdict's baseline.** The median of your farming crawls at 50 since the patch reads "Your typical farm at 50 since the patch" on Home, Ask and the farm rate's (i) alike (the user, 11-18: "usual" there clashed with the baseline a verdict is judged against, and "median" is jargon).
21. **A colour is a verdict's.** A bar, a number or a word is green or red only when a verdict judges that very number,
    with the verdict's own usual and band; what no verdict judges is grey, with its tick. Amber is the place (Fading,
    Slower place). The overlay's bars were coloured in the App from other numbers and an amber line at "0.85 − band"
    that no verdict knew, so a bar could be green beside "24% slow" (the user, 11-19: "the bars follow the verdict").
    A price is a fact, not a verdict: "Free." and "+1 run" are plain text. `--warn` is for something the player asked
    for that can't happen or didn't: a clash, a goal the plan misses, a Must a hand edit broke (campaign-your-combos,
    11-19: a green "Free." beside a plain "+1 run" would make the player's own Must look like a mistake).

- **A line that only says all is well is noise** (the user, 11-19: "why do we need the comment at all? Even reading
  this, without context as another player, I wouldn't know what this means"). Words appear for a cost, a broken
  promise or a choice, in terms a player without context understands. A thing that costs nothing says nothing: no
  "Free.", no "Your combos cost nothing".
- **Plain words for gamers, as few as do the job** (the user, 11-25, routes: "The text descriptions … can be written
  more concisely, and in plain English for gamers"; and on the token crawl's "◆ token crawl": "it took me a bit to
  understand"). Name levels and places ("21–28", "Hate D0"), not "band" or "baseline"; say what a mark counts toward
  ("◆ counts toward your next reinc token (5 of 8 places)"); one sentence where there were two.
- **Players know their classes.** What each class brings (tank, heals, slow) isn't spelled out on every row; why the
  plan chose a trio is for a switch the player turns on, if it's built (the user, 11-19, parking campaign-run-chips:
  "I think the people using this know what roles the classes have").

22. **The player's choices are never marked wrong, and the app doesn't flag its own.** A red "falls short" on a Must
    or Prefer reads as "your choice is bad" (the user, 11-19: "a MUST or PREFER (something the user asked for)
    shouldn't come back in red saying 'your choice is bad' basically"). What the app knows goes into how it plans,
    where it costs nothing; a fault it finds in its own plan is a bug to fix, not a warning ("If it something the
    application gave, why did it if it knows the rules"). A verdict never assumes the player will play every run to
    come at today's difficulty ("What if someone doesn't want to level at D4 for these ones?").
23. **The zero state is the default, and the plan holds only what the player overrides.** A fresh plan, and one a
    ready-made goal just set, starts with every list empty: nothing ranked, no combo, no timing, so Pathfinder places
    everything the cheapest way and whatever is in a list is the player's own. A goal says how far; a rank, a timing
    or a combo is an override, added one click at a time. In 0.10.23, Everything 3/3 ranked all 16 races, because a
    race's goal and its rank were one setting (the user, 11-19: "It should start like the classes: nothing ranked,
    and Pathfinder does its thing. The rule: the zero state is the default, and the plan holds only what I
    override.").
24. **A feature that changes what Home compares ships whole, behind the beta until then** (the user, 11-25, routes).
    Beta players see it as each part lands; everyone else sees today's Home, overlay, Ask and History unchanged until
    one regular release brings all of it. New: it replaced nothing.
25. **At the cap, the bar still fills, and only the ding counts for a reincarnation** (the user, 11-25). After the ding
    to the cap there is a whole bar of XP still to earn. It gives no level today, but it is kept: when the cap rises
    (Kunark, 12-08), a trio that filled level 50's bar starts 51 with it done, and one that stopped at the ding has all
    of 50 still to level. Reincarnating needs only the ding to the cap, and a reincarnation drops the trio to 1, so on
    a relevel that ends in a reincarnation, XP past the ding is lost. Say what the bar is worth to this trio: banked
    toward the next cap for a trio that will level on, nothing for one that reincarnates first. Never show the bar
    filling as levels gained, and never call it wasted for a trio that keeps it.
26. **Make room for a new number by widening or tightening, and keep the numbers players already read.** Size the
    space from real names and values in the game's font, so common names fit whole; where a long one is cut, cut the
    name and keep its number. The hit-percentage design dropped the meter's share after each spell name to fit a
    Landed column; the user, 11-25: widen the meter and keep the share.
27. **One "even", one way to write a time** (the user, 11-25). A difference is "even" when it rounds to 0 whole minutes
    (under 30 seconds either way); the engine says ahead, behind or even, and every page takes its word and colour from
    that (`Rates.Way`). A span is "under 1 min", "14 min", "1.5 h" (decimal hours from an hour, one decimal under
    100 h) or "1,240 h" (core.js `timeWords`), on every page, Ask legs and Visits included: "1 h 05" is a number
    with no unit and has to be converted beside Home's decimal hours. Never "0 min" or "+0 min".
28. **Where an answer comes from fits in a few short lines, each with a number; how it's worked out and what's left
    out go behind (i).** Ask's "Where this answer comes from" grew to about 270 words: a community paragraph, a method
    paragraph and three "Left out:" paragraphs (the user, 11-26: "this wall of text on the Ask page is awful. It
    screams AI slop"). A source line is a label and its counts; the rule behind it is an (i) beside it.
29. **A gold border or fill means chosen, and only that:** the Try range, the route's way, a token place on the
    route. Things side by side that are both true (two sources, two kinds of count) look alike, in plain labels. Ask's
    gold "Your logs" chip beside a grey "Community" read as one source picked over the other (the user, 11-26: "make it
    looks like it's 'picked' or chosen OVER community"). Gold numbers for motes and Major-eq stay: that is a unit's
    colour, not a border.
30. **Track each race and class as it levels.** A kill's XP goes to the
    lowest-level member or members of the loadout that can earn it, and the others wait: with a BRD 15, ENC 20 and
    WAR 25, the BRD alone levels 15→20, then the BRD and ENC together 20→25, then all three. Members level apart only
    while one is below another; the lowest always catch up first. The race and each class keep their own level, XP
    bar and reincarnations. A relevel, a level, a penalty and a comparison follow the members that level, and the
    campaign groups members by the reincarnations made together, on top of that. The case: a guildmate leveled the
    race on three classes at 50, then each new class alone, and History lost three of the four (11-29). The user:
    "The trio itself means nothing. It's just an ephemeral pairing of characters. The campaign can be useful as an
    abstraction to track reincarnation pairs, but it must not override the core mechanics of the game"
    ([character-relevels-design](specs/character-relevels-design.md)).
    **Revised 12-01 (the user): a relevel is the trio that levels, and every character in it counts.** WAR and DRU
    at 50 carrying a BRD 1→23 is one relevel, "WAR/DRU/BRD · BRD 1→23", and its levels/h, motes/h and every number
    belong to that trio. Campaign plans the relevels History records: one concept, one name and one number. A
    reincarnation is only an event (a character to 1, its penalty rank up); grouping by reincarnations made
    together, above, no longer makes a relevel. The user: "The relevel is the TRIO that goes from 1 -> 50 or from
    ANY level to ANY other level." Who earns XP is unchanged. When a relevel ends or resumes is open:
    [relevel-model](specs/relevel-model.md).
    **Revised again 12-01 (the user): classes relevel; trios are how.** "The core of this is that CLASSES relevel.
    Trios are simply mechanisms to do that. The trios can be fluid and ephemeral." A relevel is one trio’s unbroken
    leveling, from where its climbers start to where they stop, and every number in it is that trio’s. It ends when
    another trio earns XP or its climbers reach the cap, and never resumes: "Once trios are swapped around, the
    relevel shouldn’t try to resume itself days, weeks or even months later." A member below the cap that earns
    nothing is shown helping. A reincarnation is an event: it groups nothing and makes no relevel; Campaign plans
    reincarnations, History records relevels.
31. **A zone is played three ways, and each counts the same.** The open world; a normal instance, which respawns and
    has no end until you quit it or stay away long enough for it to close; and a dungeon crawl, where killing a share
    of the mobs and a number of rares ends it with a Reward Chest (outside zones offer it only for the planes). Each
    instance is solo or multiplayer, and the open world is always scaled at multiplayer numbers: the mobs' HP, their XP
    and the rest. XP, kills and motes from all three get rows of their own with equal weight: none is the tail of
    another's row. The case: 26 kills and the ding to 50 after a crawl completed sat on no row (11-29 Hate,
    visit-after-complete). The user: "We need to capture open world xp, dungeon crawl xp and 'normal instance' xp
    with equal importance." What a visit, a session and a relevel are on top of the three is queue row visit-kinds.

## Every screen, in every state

Design and check each of these, for each player above that the change touches:

- **Nothing yet:** first run, or the log has no line of the kind this screen needs.
- **Too little:** below the smallest sample the number needs. Say what's there and when the number starts, as Home
  does before 6 minutes in crawls.
- **Plenty:** the usual case, and a long history where lists get long.
- **Waiting:** the first read of the logs, a re-read, an answer on its way.
- **Wrong:** offline, the server said no, a second copy has the database.
- **The window:** narrow, and at 150% display scaling. Players' reports arrive at their own pixels.

## How to look

The `app-screenshots` skill renders every page from real logs without opening a window, draws a mock-up in the real
window, and runs a page in Chrome for typing and clicks. A screenshot shows no hover or focus state. Players' own
screenshots arrive with reports (the `app-feedback` skill).

## What a design says, and what a review returns

- **A design** is the spec's "What the player sees": each state above that applies, the exact words on screen, and
  which existing parts it reuses (docs/code-map.md lists the classes in `app.css`). For a new layout, a mock-up.
  For an open question, two or three options with a pick. The user chooses between designs; the designer doesn't.
- **Every change is told from the player's side** (the user, 11-19): what they see today and what they'll see
  after, with a picture when anything on screen changes (docs/specs/README.md, "Pictures"). Code terms are for what
  players can't see, and even then a line says why it matters to them.
- **A picture is a foundation, not a contract** (the user, 11-19). A draft's wireframe or a mock-up is where the
  design starts. A better way found while designing or building is taken, with a line under the picture saying what
  changed and why.
- **A review** is a short list ranked **must fix** (breaks a rule here, or the player can't tell what happened),
  **should fix**, and **idea**. Each names the screenshot, the place on it, the rule and the fix.

32. **The end-to-end path (the user, 12-01).** "Planning reincarnations, and planning trios, and ask routes, all connect for an end-to-end experience to get users from where they are to where they want to be. Our mission statement is to provide EFFICIENT paths/routes to re-leveling, so it's important to find a smooth transition and integration point between all of these, without building a complex abstraction over the core game mechanics and semantics." So: plan the reincarnation, then the trios that carry the classes back up, then Ask's route for the trio on now, each handing to the next. Every word and unit on screen is one the game already has (class level, reincarnation, trio, zone, difficulty).

33. **Ahead or behind is always against your usual (the user, 12-01).** Every sentence and verdict that says ahead or behind compares with your usual: Home's verdict, History's line for a relevel and its race card, the chart legend. The race chart keeps its dashed best line, labelled as your best, and no sentence next to a verdict says "behind your best".

34. **The loot unit names the game's mote and always reads as an equivalent of it: Major-eq, never "Majors".** Every
    tier of mote and fragment that drops is converted into one measure, counted in Major motes (a Major is 1, a Greater
    2, an Infinite 32), so a night's loot is one number to compare. The unit is "Major-eq" ("Major-eq/h" for a rate,
    "Major-equivalent" where it is explained), with no plural: "120 Major-eq". A bare "Majors" reads as a count of
    Major motes that dropped, so "Majors" and "Major motes" are only for real Major motes ("50 Major motes → 25
    Greater"). Tiers above it are "above Major" (Greater and up). The user, 11-30, on "T5-eq": "They say major I
    think"; and 12-01: "still needs to be major 'equivalent' or some other way of saying it. We're trying to find a
    single number or way to represent the variety of motes that drop as a bearing/measurement."

35. **Words about play time fit any hour, because players play at any time of day.** A card, a label or a line about
    the play ahead says what to do and how long it takes, never when: no "tonight", "this evening" or "today". "Today"
    also breaks for a session past midnight and for a route that runs over several days. The case: the queue's
    "Tonight" card (the user, 12-01: ""Tonight" implies most people play at night"), which became "Where to level",
    a name that also keeps the next place to play apart from "Up next", the next relevel.

36. **A rebuilt card keeps what the old one showed, or the spec says what it drops.** When a change rebuilds or
    replaces a card or a page section, the review renders the old one and the new one at the same made-up state and
    lists everything the old one showed, each marked kept or dropped by a decision in the spec. Rule 26 keeps the
    numbers players already read when a new one needs room; this holds a rebuild to the same. The case: a rebuilt card
    left out something the old card showed and the spec's picture had, with no decision behind it (report #48, 12-02:
    Home's Where to level card left out the played part of its strip).

37. **A suggestion answers three questions from facts the app has: why here, what else, and can I manage it.** Each
    stop says whose runs it rests on, in counts, and a stop no run of yours backs shows the next best way and its
    price; a level with no numbers gets no reason. Another way covers the stop's whole levels and may be several
    places. The case: Ask offered the Ruins of Old Guk at 18 with no reason (report #51); the user, 12-02: "It could
    be that 'an' alternative, is actually multiple places to change over the overall route."
38. **A token run is offered at a difficulty you have finished there, else the easiest; a time borrowed from other
    places says so.** A place you have finished crawls of at D0 and D2 offers the run at those, never at a D4 you
    only hunted; a place you have finished none of offers D0. When the run's minutes come from your crawls at other
    places, its line says "a guess from your crawls at other places near level 44" (the reach is borrowed too), never "your visits". A clear from
    before the DDD nerf counts at its own raw minutes. The case: report #53 offered Paineel D4 at 13 minutes, borrowed
    from short crawls elsewhere, beside a 68-minute clear of the same place; the user, 12-02: "only offer a token run
    at a difficulty I have finished at that place, or the easiest one if I have finished none there. When a time comes
    from my crawls at other places, say so."


39. **A source line says what its number is made from, and gives levels as a span.** "Counted from your 9 runs here
    at levels 9–15", or "a guess from your one run here at level 12" when the source is thin; never a bare "your 9 runs
    here near 10", which leaves the player to work out that this is where the count comes from (the user, 12-03, on
    routes-count-crawls' choices page: "this reads a little confusing. I assume that means that's where the estimates
    are coming from?").

40. **Check a relevel comparison against mixed play before it's built.** Draw Home for each of these, and make the
    line, the legend and the reason line hold for all of them without naming one difficulty for the whole relevel:
    one difficulty all the way (each of D0 to D4); D4 to 25, then fast; D4 and D3 to 25, then D0, going up to D1 near
    the top of a zone's levels; and a first stretch at a difficulty the player has never relevelled at. Where the
    model breaks for a case, change the model, not only the words. The case: option C's Home legend read "Your usual:
    your relevels at D4" and "dashed blue: D3 at 20–29", which can't describe a relevel that changes difficulty (the
    user, 12-05: "the designer should try different use cases to ensure they line up";
    [relevel-compare](specs/relevel-compare.md)).

41. **A comparison may leave old play out; History keeps all of it, as progress.** Home's usual may count only recent
    relevels, said in its footnote. History lists every relevel, each judged against what was usual when it was
    played, and shows how much faster the player has become. The case: the proposal to drop relevels from before the
    11-10 patch (the user, 12-05: "The ratio shrinking month by month 2.5 -> 2.2 -> 1.25 speaks to the player's
    progress: they got stronger (AAs, gear) and better (more efficient runs, less downtime). Do we truly want to hide
    this history?").

42. **Your usual is only your own play; a number from players who share always says so.** Where you have no usual
    yet, the screen says that, and a number from players who share sits beside it with their name on it ("players who
    share take 1.2–3.4 h here"). It never stands in for your usual, and you are never ahead of it or behind it: ahead
    and behind stay against your own usual (rule 33). The case: range-not-behind's draft let players who share stand in
    where you had no usual, and a fresh character read "behind" night after night (the user, 12-06: "Your usual should
    be YOUR usual. If we want to show comparisons to community numbers, it should be explicitly stated as such, so the
    user cannot be confused").

43. **Every "usual" is the same earlier play: this place and difficulty, within 2 levels, any trio, solo apart from
    grouped.** A DPS tick, a kill-speed tick, a levels/h verdict and Home's typical each read the one engine answer, so
    two bars that disagree show something real (XP per kill, pulls), never two yardsticks. Not the exact trio: a player
    who mixes trios would rarely have a usual. Not every level at once: a pass from 32 to 46 judged at 45 against its
    level-32 fights tells you nothing. The case: the fight meter's DPS usual counted every fight at the place with the
    exact trio while levels/h counted within 2 levels with any trio (the user, 12-06: "I'm ahead on leveling speed, but
    behind on DPS, how?"; "Yes, do not keep meter to exact trio"). A setting to count only the exact trio may come
    later (typical-setting).

# Fill level 50's bar before Kunark, or stop at the ding

**Tier:** standard. **Holds 1.0:** yes, and it only helps if it ships well before 12-08 (the user, 11-26).

**Why:** XP at the cap is kept toward the next cap, and only the ding counts for reincarnating (design.md rule 25, the
user 11-25). So before Kunark opens on 12-08, a trio that will level on gains a level by filling 50's bar (it starts
Kunark at 51), and a trio about to reincarnate gains nothing past the ding. Today Home shows only this session's
"+23% of 50's bar" chip, with "kept for 51 unless this trio reincarnates first" in its hover, and Campaign says nothing.
The player can't tell how full the bar is, or which of their trios it pays to fill.

**Players:** the regular at 50 between relevels, farming on one trio while Campaign plans the next; anyone releveling
in the days before 12-08. Worst for a player who farms motes for hours on the trio Campaign reincarnates next.

## What the player sees

Two places on Home and two on Campaign, all lines of words in places that already exist: no new layout and no new
class. Everything here shows **only before the next cap's day**, read from the expansion list (rule 16: "50", "51",
"Kunark" and "12-08" are its entries, never literals). From 12-08 none of it shows, and History's "carried into 51"
rows (at-cap-levels) take over.

**What decides the words** (one engine answer for each trio; the pages only pick words for it):
- **Levels on:** Campaign has no run left to play for this trio (the same three classes).
- **Reincarnates next:** Campaign's next run (the row marked `next`) is this trio.
- **Reincarnates later:** a later run of Campaign is this trio. Whether that comes before 12-08 isn't known, so the
  words say "unless" (rule 3).
- **No plan:** no campaign, or an empty one.

### Home at 50: Farming and Next relevel

![Before: Farming at 50](fill-cap-bar-before-kunark/home-farming-before.png)
![After: a trio that levels on](fill-cap-bar-before-kunark/home-farming-kept.png)
![After: the trio Campaign reincarnates next](fill-cap-bar-before-kunark/home-farming-lost.png)

One line under the trio's name, in both `farmingHero` and `betweenHero` (the same trio card), as the existing
"You changed a class…" note: `.muted`, 12.5px, the percent in `<b style="color: var(--text)">`. Only when the trio on
now is known (a /who) and at the cap.

| The trio | Words |
|---|---|
| Levels on | Level 50's bar: **64% full**. Your campaign doesn't reincarnate this trio again, so fill it before 12-08 and it starts Kunark at 51. |
| Levels on, full | Level 50's bar is **full**, so this trio starts Kunark at 51. More XP at 50 adds nothing to it. |
| Reincarnates next | Your campaign reincarnates this trio next (run 13), so its XP at 50 is lost when it does. The motes you farm here are kept. |
| Reincarnates later | Level 50's bar: **64% full**, kept for 51 unless this trio reincarnates before 12-08 (run 20 in your campaign). |
| No plan | Level 50's bar: **64% full**, kept for 51 unless this trio reincarnates before 12-08. |

**How full the bar is** is one engine number: the trio's bar at the cap since its ding to 50 (its visits' bar plus
their completion XP, as History's "+N% bar" rows count it), at most 100.
- With a completion XP still estimated: "≈ 64% full" (the at-cap-levels mark).
- **The ding wasn't in the log** (new to the app, old to the game, or the log was off): what the log saw is a floor.
  "Level 50's bar: **at least 12% full** (your log began after this trio reached 50)." Then the row's own words.
- **Nothing seen yet** (no ding and no XP at 50 in the log): the bar part is left out, never "0% full". Levels on
  reads "Your campaign doesn't reincarnate this trio again, so fill level 50's bar before 12-08 and it starts Kunark
  at 51."; Reincarnates next as in the table; Later and No plan show no line (nothing to say but "unless").
- The session chip "+23% of 50's bar" stays as it is: it's this session's part.

Under the picture: the mock's trio is made up, so its "When you're done" still names BER / ENC / DRU; in the
Reincarnates next case that card names this same trio.

### Home while releveling

![Before: leveling](fill-cap-bar-before-kunark/home-relevel-before.png)
![After: a trio that levels on](fill-cap-bar-before-kunark/home-relevel-fill.png)
![After: a trio reincarnated back to back](fill-cap-bar-before-kunark/home-relevel-reincarnate.png)

Under "6.4 h so far · ≈ 3.4 h to go (i)", right-aligned, `.dim` 12px, with a hover:
- Levels on: **then fill 50's bar before 12-08**. Hover: "Your campaign doesn't reincarnate RNG / ENC / BST again:
  XP past the ding carries into 51 when Kunark opens on 12-08."
- Reincarnates next (Campaign plays this trio's runs back to back, as Unlock now does): **then reincarnate at the
  ding**. Hover: "Your campaign's next run reincarnates this trio: XP past the ding is lost."
- Later, or no plan: no line (rule 3).

The route still ends at the ding, as today (docs/pace.md, "The bar at the cap").

### Campaign

![Before: the band and Leveling now](fill-cap-bar-before-kunark/campaign-before.png)
![After: the leveling run levels on](fill-cap-bar-before-kunark/campaign-fill.png)

The same two words as Home's relevel, for each leveling run (state "leveling") they apply to:
- **The band's "Leveling:" line** (`campHero` `levLine`), after its hours: " · then fill 50's bar before 12-08" or
  " · then reincarnate at the ding", in a `.nw` span so it wraps whole. "Also leveling" runs take the same words.
- **The run's row in Leveling now** (`campLevelBits`'s cell, `.st`): a third line, `.dim` 12px, "then fill 50's bar"
  or "then reincarnate", with the Home hover as its title (the column is narrow, so the date is in the hover).
- Later, or a run whose trio is not known to be at the cap at the end: nothing.

### Every state

- **Nothing yet / first read:** Home and Campaign as today until the page data has `homeNow` and the plan.
- **No /who for the loadout on:** no line (Home already says to type /who).
- **Plenty:** one line per trio; nothing lists trios that aren't on now.
- **The window:** the Home line is capped at 640 px and wraps; the row's line is two to four words. At 150% the band's
  line wraps before "then".
- **No verdict colour:** none of this is judged (rule 21), and "lost" is plain `.muted`, never `--warn`: it's the
  player's plan, not a mistake (rule 22).
- **Words:** "50's bar", "ding", "reincarnate", "Kunark": the game's and Home's own. Never "banked" in what players read
  (at-cap-levels kept it out of the overlay too) and never "wasted" for a trio that keeps it (rule 25).

## Done when
- [x] The engine says, for the trio on now at the cap and for each leveling run, whether Campaign has no run left for it, reincarnates it next (with the run number), later (with the run number), or has no plan - test
- [x] The engine gives the trio's bar at the cap since its ding: capped at 100, estimated when a completion XP is, a floor when the ding wasn't read, and none when nothing was seen - test
- [x] None of it is sent from the next cap's day on, and before the expansion list has a next cap - test
- [x] Home, Farming at 50, a trio that levels on: "Level 50's bar: 64% full. Your campaign doesn't reincarnate this trio again…" under the trio - seen in main-home-farming-bar-kept.png
- [x] Home, Farming at 50, Campaign's next run: "Your campaign reincarnates this trio next (run N), so its XP at 50 is lost…" - seen in main-home-farming-bar-lost.png
- [x] Home, ding not in the log: "at least N% full (your log began after this trio reached 50)" - seen in main-home-farming-bar-floor.png
- [x] Home, releveling: "then fill 50's bar before 12-08" under the hours to go - seen in main-home-relevel-then.png, and from the engine on real data in main-home.png
- [x] Campaign: the band's Leveling line ends "· then fill 50's bar before 12-08" and the run's row has "then fill 50's bar" - seen in main-campaign-leveling.png (no separate -then shot), and from the engine on real data in main-campaign.png
- [x] Before the next cap is known, and from 12-08: Home and Campaign read as today - tests NothingIsAnsweredFromTheNextCapsDayOrWithoutOne and WithoutTheEngineSayingSoHomeReadsAsToday
- [x] The release note says what the line means for players, in these words

## Open questions
- **Reincarnate more before 12-08?** Every run played before the cap rises needs only 50 levels; after, it needs the
  trio at 55 first and a relevel to 55. That's a bigger lever than any bar, and it's Campaign planning around the
  deadline, not words. Recommendation: its own row, after this ships.
- **The route's "after the ding" runs.** The route engine already prices a run at 50 after the ding as worth the
  level it banks (`RouteAsk.BanksPastCap`), but nothing turns it on. Turning it on for a trio that levels on changes
  routes. Recommendation: leave it to the routes rows; this branch keeps the route ending at the ding.
- **Other trios that level on** (played lines at 50 that Campaign never reincarnates again): Home names only the trio
  on now. Recommendation: not in this branch; an idea row if players ask "which trio should I farm on?".

## Edge cases (from docs/quality.md)
- **Nothing yet:** no campaign or an empty one is "No plan" (words with "unless"); no /who or a loadout the app hasn't met: no line; no XP at 50 read: the bar part is left out, never "0% full".
- **Play the log never saw:** a ding the log lacks is a floor ("at least"), never a full number.
- **The rules change:** the next cap is read from the expansion list (the first entry after now with a higher cap); with none, or from its day, the engine sends nothing and the pages read as today.
- **Same name, different thing:** the trio is matched by class set (`ClassNames.TrioKey`), not by name order; bars lost to a reincarnation (`LostAt`) and carried ones never count.
- **Window size and scaling:** the Home line wraps at 640 px; Campaign's words sit in `.nw` spans.
- **Something leaving the PC:** nothing here is sent anywhere.

## Reviews

- designer: review 11-29: rendered the final build (`--snapshot` on a copy of the database, no script errors). Every Home
  and Campaign state in the table reads as designed, in the words above, in plain `.muted`/`.dim` with no verdict
  colour, and real data shows the engine's answer end to end (main-home.png, main-campaign.png). Should fix: the
  farming shots set a 64% bar, not estimated, beside this session's "≈ +71% of 50's bar" chip, and the relevel shot
  shows 50 / 50 with 3.4 h to go; confirm the bar counts the visit in progress, as the chip does.
  Fixed (engineer, aef857a): the farming fixtures read "≈ 64% full" beside a "≈ +23%" chip, the relevel shot shows a
  trio at 32, a test proves the bar counts the open visit (bar >= the session's part), and the release note says XP
  past the ding at 50 is kept toward 51.
- architect: review 11-29 (must fix: the bar summed bars from before the latest ding; the service wiring had no test), re-check of the two must-fixes. The bar counts only rows starting at or after the latest ding (the newest
  "ding" row, or a later done journey's end; a journey ending inside the ding row's own visit is that ding), proven by
  ABarFromBeforeTheLatestDingIsNotCountedEvenWhenNothingMarksItLost; ReincarnationData's capFill (Home and each run, none from the
  next cap's day, none with no bar) is proven through the service in KunarkCapTests.CapFill.cs. Both fixed; the three engine Done-when
  lines are ticked.

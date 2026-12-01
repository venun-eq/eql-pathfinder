# Campaign: how many runs fit before Kunark

**Tier:** small (one line and its (i) in Campaign's band; no new card, layout or class). **Holds 1.0:** no, a release of
its own before 12-08. Dropped if no session has started it by 12-04 (triage 11-30).

**Why:** a run reincarnated before Kunark opens on 12-08 needs only 50 levels; one still leveling on 12-08 has to reach
55 first. Campaign today costs every run the same whatever day it's played, so the player can't tell how many of their
runs still land at 50 (the user 11-29, fill-cap-bar-before-kunark's open question 1). Triage 11-30 settled the scope:
Campaign says **what fits**; it doesn't reorder runs or say which to play first.

**Players:** the regular with a campaign under way and 8 days to Kunark; anyone mid-relevel in the last days. Only a
player who owns Kunark, or hasn't said (kunark-owned: assume Kunark): a non-buyer's runs all end at 50, so they get no
line.

## What the player sees

![Before and after: Campaign's band, with the other states' words and the (i)](campaign-cap-deadline/campaign-fit.png)

The mock-up shows today's band (Before), the band with the new line (After), then the same line's words in its other
states and the (i)'s text, which a screenshot can't open. The numbers in it (3 runs, 3.1 h a day, 9.7 h) are made up;
the run numbers and the band around them are the regular's real plan.

**Today:** the band (`campHero`) has three lines: Leveling, Next to reincarnate, and "36 runs to go · +63% XP to level
on average · the last needs +100% XP to level".

**After:** a fourth line under the totals, the same `.muted` with `margin-top: 4px`, its second half in a `.nw` span so
it wraps whole, and an (i) (`infoTip("capDeadline")`, a new `INFO` entry in core.js). Plain text, no colour: it's an
estimate, not a verdict (rule 21), and never `--warn` (rule 22: the player's pace isn't a mistake).

| State | The line |
|---|---|
| Some fit, not all | About **3** more runs fit before Kunark on 12-08, at the 3.1 h a day you releveled in the last 14 days (i) |
| One fits | About 1 more run fits before Kunark on 12-08, at the 3.1 h a day you releveled in the last 14 days (i) |
| None fits (not even the run leveling now) | No more runs fit before Kunark on 12-08, at the 0.4 h a day you releveled in the last 14 days (i) |
| No relevel finished with the log on (new player; old to the game, new to the app) | Runs you reincarnate before Kunark on 12-08 end at 50 · how many fit shows after your first relevel with your log on (i) |
| A relevel finished, but no releveling in the last 14 days, or the log began under 3 days ago | Runs you reincarnate before Kunark on 12-08 end at 50 · a relevel takes you about 9.7 h (i) |
| Every run left fits | no line (a line that only says all is well is noise) |
| A non-buyer; no runs left; no next cap in the expansion list; on and after the next cap's day | no line: the band reads as today |

"Kunark", "12-08" and "50" are the expansion list's entries (`CapFills.NextCap`: name, day, the cap before it), never
literals (rule 16). Hours are written by `timeWords` (rule 27); the rate is "N.N h a day".

**The (i):** title "How many runs fit before Kunark?", body:
> Kunark raises the cap to 55 on 12-08. A run you reincarnate before then needs only 50 levels. A run still leveling on
> 12-08 has to reach 55 first (levels 51–55 start at +0% XP to level).
>
> The count is the hours you have left on run 12 (4.2 h), then your typical relevel for each run after it (9.7 h for
> run 13, re-figured to each run's XP to level), against the 3.1 h a day you releveled in the last 14 days. It's an
> estimate: play more and more fit.

With no run leveling, the second paragraph starts "The count is your typical relevel for each run (9.7 h for run 13, …".
In the two states without a count, the second paragraph is the one sentence of what's missing: "How many fit needs a
relevel finished with your log on." or "How many fit needs a few days of releveling in your log."

### Where each number comes from (one engine answer each)

- **Hours left on a run leveling now:** the leveling Campaign run's `EtaHours`, Home's "≈ 4.2 h to go" (NowAnswer),
  already shown on the band's Leveling line. A leveling run without one (no /who for it) counts as a whole run below.
- **Hours a run takes this player:** `JourneyRace`'s `Race.TypicalHours`, the median of the player's finished relevels
  re-figured to a target XP, the same rule as Home's between card (`journeyRaces.next`). Each run to come is re-figured
  to its own XP to level (the run's `xp`), so a +100% run costs more than a +30% one. This is the player's typical
  relevel for any trio, said in the (i) as "your typical relevel"; Campaign still shows no hours for a trio
  (CampaignModels: "how long a trio takes isn't knowable before you play it").
- **Hours a day releveled:** **no engine answer exists today.** New: the active hours of the player's relevels (the
  journeys' crawls, `ActiveTime`, the hours Relevels counts) in the 14 days before now, divided by 14, or by the days
  since the log began when that's fewer. Under 3 days of log, or no releveling in the window, there's no rate (never a
  0 that reads as "you don't play"). The 14 and the 3 are named in `Rates.Samples`.
- **The count:** one new engine answer beside `CapFills` (the page data's `campaign.capDeadline`: the count, the rate,
  the next run's hours, the leveling run's hours, the expansion's name, day and old cap, or which half is missing).
  Hours to spend = the rate × the days from now to the start of the next cap's day. Walk the plan's runs in order, the
  leveling ones first, adding each run's hours; the count is the runs whose total fits. The page only picks words.

### Every state

- **Nothing yet / first read:** no line until the page data has the plan and `capDeadline`; the band as today.
- **Too little:** the two "Runs you reincarnate … end at 50" lines above say what's there and when the count starts.
- **Plenty:** one line, whatever the plan's length; a 48-run plan with 36 to go reads like the mock-up.
- **Waiting (Rebuild, "updating…"):** the line stays with the band, faded with it, never blanked (rule 9).
- **Not sharing / among few sharers:** the player's own play only; no community hours stand in (rule 2).
- **The window:** at 1,150 px and below the band stacks and the line wraps before "at the 3.1 h a day…"; at 150% it
  wraps the same way.

Designer review, 06ae2d51: the (i) leaves out "(levels 51–55 start at +0% XP to level)". Kept out: the line counts runs
to 50, and what levels past it cost is fill-cap-bar-before-kunark's to say.

## Done when
- [x] The engine counts the runs that fit: the leveling run's hours first, then each run at the typical relevel
  re-figured to its XP, against the rate × days to the next cap's day; none when every run fits, for a non-buyer, with
  no next cap, or from its day - test
- [x] The rate is releveling hours in the last 14 days (or since the log began), none under 3 days or with no
  releveling - test
- [x] Some fit: "About 3 more runs fit before Kunark on 12-08, at the 3.1 h a day you releveled in the last 14 days"
  under the totals line, with its (i) - seen in main-campaign-cap-fit.png
- [x] None fits: "No more runs fit before Kunark on 12-08, at …" - seen in main-campaign-cap-none.png
- [x] No relevel finished: "Runs you reincarnate before Kunark on 12-08 end at 50 · how many fit shows after your first
  relevel with your log on" - seen in main-campaign-cap-nohours.png
- [x] No rate: "Runs you reincarnate before Kunark on 12-08 end at 50 · a relevel takes you about 9.7 h" - seen in
  main-campaign-cap-norate.png
- [x] A non-buyer, and the band after the next cap's day: no line - seen in main-campaign.png (or a test, as
  fill-cap-bar-before-kunark did)
- [x] The (i) says each thing once: the specifics (Kunark, 55, 12-08, run 12's hours) and no generic copy of the first
  paragraph after them; its second paragraph is a sentence ("The count adds the hours you have left …") - seen in a
  render of the (i) (the designer's review renders it with a mock script)
- [x] With under 14 days of log, the line names the days the rate was taken over ("in the last 5 days") - test
- [x] The release note says what the line means, in these words

## For the user

Choices docs/design.md doesn't settle; each took the option cheapest to change later.

1. **Hours a day counts releveling only, over 14 days.** Farming at 50 doesn't move a run, so it isn't counted; a player
   who farmed all fortnight gets the "a relevel takes you about 9.7 h" line, not a zero. *Would have asked:* count all
   play, or the last 7 days (the week before Kunark may be busier)? *Recommend:* releveling, 14 days; both are one
   constant.
2. **Every run left fits: no line.** design.md: a line that only says all is well is noise. *Would have asked:* say "All
   4 runs left fit before 12-08"? *Recommend:* no line; rare in a 48-run plan.
3. **The typical relevel prices every trio**, though Campaign shows no hours for a trio not yet played (rule 2). It's
   only ever a count with "About" and its sources in the (i). *Recommend:* keep; it's the only way to the count asked
   for.
4. **Campaign only**, not Home. *Recommend:* Home's 12-08 lines are fill-cap-bar-before-kunark's; an idea row if
   players ask.

## Reviews

- architect: two must fixes, both done. The line said "in the last 14 days" when a shorter log set the rate: the engine
  now hands the page the days it used, so a 5-day log reads "the last 5 days". No test proved each run is priced at its
  own XP to level: one now prices three runs at 0.5, 0.5 and 2.0, and only per-run pricing counts 2. Should fixes, done:
  a rate that rounds to 0.0 h a day reads as no releveling lately; the (i)'s title names no expansion; the typical
  relevel is asked for once per page and multiplied by each run's XP (it is linear in the XP to level), not once per
  run. Spreading a relevel's hours over the days it spans errs low: fewer runs fit, never more.
- designer: two must fixes, both done: the (i) said its first paragraph twice, and the days (above). Should fixes, done:
  "About 3 more runs" counted the run being leveled without saying so, and now reads "(to run 14)"; the 0.0 h a day; the
  title. The designer saw all four states; the (i) and the days line were rendered again after the fix and read by the
  lead. Not this change: with no run fitting, the Leveling line still says "then fill 50's bar before 12-08" (queue
  Inbox), and the side column's overlap near 1,890 px is campaign-side-overlap's.

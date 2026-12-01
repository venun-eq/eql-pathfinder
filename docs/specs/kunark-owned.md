# Kunark is bought: the cap is the player's, not the date's

**Index** (kunark-owned-audit, architect, 11-29). Five drafts, in the order below. All hold 1.0 (the user, 11-29).

**Why:** Kunark is a purchase, per account (the user, 11-29). A player who doesn't buy it stays at 50: they can fill
50's bar, never pass 50, and once the bar is full their kills print no XP lines. Today the app reads the cap from the
date alone, so from 12-08 such a player's farming at 50 reads as leveling 50 to 55 with no levels: Home's route to
55, Campaign's runs to 55, a relevel at 50 never done, and their shared play at 50 counted as leveling with 0 XP a
kill in everyone's community numbers.

**Players:** everyone at 50 from 12-08 who hasn't bought Kunark (and everyone who reads the community numbers).
Until the app knows, it assumes Kunark (the user, 11-29), so a buyer sees no change.

## Decided (the user, 11-29)

- **Kunark is bought per account, and the app assumes one account per installation.** One answer for the whole app:
  the choice, and proof from any character's log (a ding past 50, a Kunark zone), count for every character. This
  replaces the per-character override the audit first proposed (kunark-owned-answer, kunark-owned-detect).
- **A non-buyer plays as today:** they can fill all of 50's bar (ready for 51), never pass 50, and once the bar is
  full their kills print no XP lines. Their bar is kept until they buy.
- **The app detects and asks:** a Settings choice, and a one-time question on Home at 50 from 12-08. Until it knows,
  it assumes Kunark.
- **Nothing new is sent for sharing.** The job works out each sharer's cap from the kill rows it already gets, by the
  app's rule; the privacy page stays as it is.
- **Kunark's zone names are read from the game files on 12-08.** Until then, a ding past 50 is the proof.
- **It holds 1.0, around 12-08.** kunark-owned-answer and kunark-owned-words ship before 12-08.

## What the audit found

- **One seam carries almost all of it.** About 60 of the ~70 reads of the cap go through `TrackerOptions.CapOn`
  (`Tracking/EngineState.cs`), which reads `TrackerOptions.Expansions`: a list set at start-up, never saved. Make that
  list the player's (Kunark's day moved to the day they own it, or never) and Tracker, VisitStats, CapBank, Journeys,
  PlayFacts, RouteAnalysis, RelevelPaces, Planner, AskPage, SharePayload and TrackerService follow without an edit.
  `CapOn`'s "a level past the cap means the next cap has come" already reads a ding to 51 right, owned or not.
- **The rest read `Expansions.All` directly.** `Ask.BarCount`/`MaxCap` and `All[0].LevelCap` (Ask, AskPage, PaceDrift,
  RunPace) mean "the first cap" or size arrays: they stay. Two must change: `RouteShape.cs:618` (the token's places by
  day: a non-buyer keeps Classic's 8) and `CommunityBuilder.CapOn` (the sharer's cap, read from the date today).
- **The cap is baked into stored records.** `Tracker.EmitKill` splits a kill's XP into `CapPercent` or `KillPercent`,
  and `FlushPending`, `ReachedCap` and the ding read it too, all by `Options.CapOn` at read time. So when the answer
  changes, the logs are read again (kunark-owned-answer).
- **Nothing new needs to be sent.** A kill row already carries its level and XP % (`SharePayload.KillRow`), and a
  non-buyer's full bar shows as kills at 50 with no XP from 12-08: the job can read each sharer's cap from the same
  facts by the same function the app uses (kunark-owned-community). The debt line from route-past-ding is corrected.
- **"Per account" for the app:** one answer for the PC: the choice, and proof from any character's log over it
  (kunark-owned-answer; the user, 11-29).

## The order

| # | Draft | What the player gets | Tier, budget | Waits for |
|---|---|---|---|---|
| 1 | [kunark-owned-answer](kunark-owned-answer.md) | Nothing yet: one "player's cap" answer the whole app reads, its store, and a re-read when it changes | risky (what's stored), 350k | |
| 2 | [kunark-owned-words](kunark-owned-words.md) | A non-buyer at 50 reads "your bar is full, kept for if you buy Kunark", not "starts Kunark at 51 on 12-08" | standard, 200k, designer | 1 |
| 3 | [kunark-owned-choice](kunark-owned-choice.md) | Settings' "Do you own Kunark? Yes / Not yet / Not sure: tell from my log", and Home's one-time question at 50 from 12-08 | standard, 250k, designer | 1, 2 |
| 4 | [kunark-owned-detect](kunark-owned-detect.md) | The app tells from the log: a ding to 51, a Kunark zone or XP at 50 after a silent bar prove Kunark; a silent full bar at 50 from 12-08 says not bought | standard, 200k | 1, 2 |
| 5 | [kunark-owned-community](kunark-owned-community.md) | Community numbers read a non-buyer's play at 50 as farming, and their reincarnations at 50 as finished runs | risky (Community/, `job: true`), 300k | 4 |

**Total:** about 1.3M. 2 must ship before 3 and 4: once a player can be a non-buyer (by the choice or the log),
the words have to be there. 3 and 4 can go in either order or side by side. 1 and 2 before 12-08; 4's signals that
need the live game (a login message, a refused zone, Kunark's zone names from the game files) are added on 12-08 as
one more entry each.

## The queued rows this changes

Each keeps its own row; the non-buyer case is one line in each, added by this audit.
- **route-kunark-day-one:** only for a trio whose cap is 55; a non-buyer at 50 gets the bar (2). Waits for 1.
- **kunark-token-places:** a non-buyer's token keeps Classic's places past 12-08 (1 makes `RouteShape` read the
  player's list).
- **ask-bands-past-cap, planner-rank-past-cap:** no wait. Past-50 bands and ranks are fed by buyers only; a
  non-buyer's `CapNow` stays 50, so the planner's runs end at 50.
- **penalty-by-level-shared:** a non-buyer's reincarnation at 50 after 12-08 is a finished run, not one short of 55:
  it reads the sharer's cap from 5. Build after 5, or in the same branch.
- **campaign-cap-deadline (Inbox):** "fits before 12-08" is only for buyers; a non-buyer's runs all end at 50.
- **release-1-0:** waits for all five.

# A non-buyer's bar at 50: kept for if they buy Kunark

**Built** (11-29): the designer's words, the engineer's spec, tests and build; drafted by kunark-owned-audit. Standard. Second of [kunark-owned](kunark-owned.md).

**Why:** fill-cap-bar-before-kunark and route-past-ding tell a trio at 50 to "fill it before 12-08 and it starts
Kunark at 51", and from 12-08 their words go and Home reads as leveling 50 to 55. For a player who hasn't bought
Kunark that's wrong on both days: their bar is still kept (the user, 11-29: "for whenever they buy"), but it starts
nothing on 12-08, there's no route to 55, and a full bar means more XP at 50 gives nothing, not "ready for 51 today".

**Players:** everyone at 50 who hasn't bought Kunark, before and after 12-08. A buyer, and anyone the app hasn't
asked yet ("assumed"), sees today's words.

```text
Before (12-10, not bought, bar full):     LEVELING NOW · 50 → 55   "4 levels to go"   route to 55, no numbers
After:                                    FARMING AT 50   Level 50's bar is full, kept for 51 if you buy Kunark.
                                          More XP at 50 adds nothing to it.
Before (12-01, not bought, bar 64%):      Level 50's bar: 64% full · ≈ 1.3 h to fill … fill it before 12-08 and it starts Kunark at 51.
After:                                    Level 50's bar: 64% full, kept for 51 if you buy Kunark.   (no date, no hours, no strip)
```

## What the player sees

Designed 11-29 (designer). Every word here is for a player the app answers **not owned** (`capFill.owning` is
`NotOwned`, by the choice or by the log), on any day, before 12-08 as well as after. **Assumed and owned read exactly
as today.** "50", "51" and "Kunark" come from the engine (`cap`, `cap + 1`, `expansion`; rule 16), never literals,
and a non-buyer's words never use `day` (it is null for them).

**The one idea:** for a non-buyer, 50's bar is something they keep, not a goal to chase. It waits for the day they
buy, so the app never spends their time on it (rule 8, time first): no hours to fill it, no strip, no "then fill
50's bar", no date. A non-buyer has no deadline at all: they can fill the bar after 12-08 as well as before.

No new layout and no new class: every line keeps its place, class and size (fill-cap's line under the trio is
`.muted` 12.5px, max 640 px, the percent in `<b style="color: var(--text)">`). No colour (rules 21, 22): "if you buy
Kunark" is plain text, never `--warn`, since not buying is the player's choice, not a fault. Words: "50's bar",
"kept", "buy Kunark", "ding"; never "banked", "wasted" or "locked".

### 1. Home at 50 (Farming, and the same line on the Next relevel card)

Before, on 12-01 (fill-cap, with route-past-ding's strip on the beta):
![Before: fill it before 12-08](route-past-ding/home-farming-bar-route.png)

After, a non-buyer whose bar is full:
![After: kept for 51 if you buy Kunark](kunark-owned-words/home-not-bought.png)

Under the picture: drawn on the copy's real trio and session (it was at 46, forced into Farming at 50). The header
reads "FARMING AT 50" (kunark-owned-answer keeps a non-buyer's cap at 50 after 12-08), never "LEVELING NOW · 50 →
55". The strip, its hours, "Next: … until the bar is full", "dashed = your route ahead" and "Your route: … Change"
are gone, because the engine sends a non-buyer no leg. Everything below the divider is unchanged.

The line under the trio, by what Campaign does with this trio:

| The trio | Before (12-01; from 12-08 a non-buyer sees "LEVELING NOW · 50 → 55" and no line) | After, not owned |
|---|---|---|
| Levels on | Level 50's bar: **≈ 64% full** · **≈ 1.3 h** to fill on your route (i). Your campaign doesn't reincarnate this trio again, so fill it before 12-08 and it starts Kunark at 51. | Level 50's bar: **≈ 64% full**, kept for 51 if you buy Kunark. |
| Levels on, full | Level 50's bar is **full**, so this trio starts Kunark at 51. More XP at 50 adds nothing to it. | Level 50's bar is **full**, kept for 51 if you buy Kunark. More XP at 50 adds nothing to it. |
| Levels on, nothing seen at 50 | Your campaign doesn't reincarnate this trio again, so fill level 50's bar before 12-08 and it starts Kunark at 51: **≈ 2.6 h** on your route. | No line. With no number it would only say "kept". |
| Reincarnates later | Level 50's bar: **64% full**, kept for 51 unless this trio reincarnates before 12-08 (run 20 in your campaign) · **≈ 1.3 h** to fill on your route. | Level 50's bar: **64% full**, kept for 51 if you buy Kunark, unless this trio reincarnates first (run 20 in your campaign). |
| Later, full | Level 50's bar is **full**, kept for 51 unless this trio reincarnates before 12-08 (run 20 in your campaign). | Level 50's bar is **full**, kept for 51 if you buy Kunark, unless this trio reincarnates first (run 20 in your campaign). More XP at 50 adds nothing to it. |
| No plan | As Reincarnates later, without "(run 20 in your campaign)". | As Reincarnates later, without "(run 20 in your campaign)". |
| Reincarnates next | Your campaign reincarnates this trio next (run 13), so its XP at 50 is lost when it does. The motes you farm here are kept. | The same words. |

- **≈ and at least**, as fill-cap: "Level 50's bar: **≈ 64% full**, kept for …"; "Level 50's bar: **at least 12%
  full** (your log began after this trio reached 50), kept for 51 if you buy Kunark."
- **The (i) after the hours** (`capLegTip`) goes with the hours.
- **The session chip** "≈ +23% of 50's bar" stays as it is. Its hover, before: "Kept for 51 when the cap rises,
  unless this trio reincarnates first." After: "Kept for 51 if you buy Kunark, unless this trio reincarnates first."
  Once the bar is full the game prints no XP lines, so the chip simply stops growing.

### 2. Home while releveling (the line under the hours)

| The trio | Before | After, not owned |
|---|---|---|
| Levels on | then fill 50's bar before 12-08: ≈ 1.3 h at Kedge Keep D0 (hover: "Your campaign doesn't reincarnate RNG / ENC / BST again: XP past the ding carries into 51 when Kunark opens on 12-08. ≈ 1.3 h at Kedge Keep D0 fills it on your route (Fastest).") | No line, and no hover. |
| Reincarnates next | then reincarnate at the ding (hover: "Your campaign's next run reincarnates this trio: XP past the ding is lost.") | The same: it's true for anyone. |

### 3. Ask, Your route

| Where | Before | After, not owned |
|---|---|---|
| Below 50, a trio that levels on | Under the strip: "Then fill 50's bar before 12-08: ≈ 1.3 h at Kedge Keep D0." | No line. The route ends at the ding to 50. |
| At 50, Farming | "50's bar" and the bar's strip, in place of the route | Ask answers where to farm at 50, as it did before route-past-ding (the engine sends no bar leg). |

### 4. Campaign

| Where | Before | After, not owned |
|---|---|---|
| The leveling band, a trio that levels on | "… · then fill 50's bar before 12-08" | Nothing after the band. |
| The run's row | "then fill 50's bar" | No line. |
| A trio reincarnated next | "· then reincarnate at the ding" / "then reincarnate" | The same. |

A non-buyer's runs end at 50 (kunark-owned-answer), so no row reads "to 55".

### 5. History, a visit at 50 (the hover on its bar gain)

| The visit | Before | After, not owned |
|---|---|---|
| Ding to 50, then bar | "… then 34% of 50's bar. The bar gives no level now and is kept for 51 when the cap rises, unless RNG / ENC / BST reincarnates first." | "… then 34% of 50's bar. The bar gives no level now and is kept for 51 if you buy Kunark, unless RNG / ENC / BST reincarnates first." |
| Bar only | "34% of level 50's bar. It gives no level now and is kept for 51 when the cap rises, unless … reincarnates first." | "34% of level 50's bar. It gives no level now and is kept for 51 if you buy Kunark, unless … reincarnates first." |
| Lost to a reincarnation | "… lost to the reincarnation on 11-20: … reincarnated before the cap rose and started again at 1" | The same. |

"Carried into 51 when the cap rose" stays for a buyer, one who bought late included: their cap rose the day they
did. Which words a visit gets follows the app's answer now, not the visit's day.

### 6. The overlay (the bar line on the done card)

| Before | After, not owned |
|---|---|
| +34% of 50's bar after it, kept for 51 unless this trio reincarnates | +34% of 50's bar after it, kept for 51 if you buy Kunark, unless this trio reincarnates |

*Changed from the draft:* the draft dropped "unless this trio reincarnates" for room. It stays: the overlay's lines
wrap (296 px), and a non-buyer moves on only by reincarnating at 50, so for them that caveat is the one most likely
to come true (rule 25: say what the bar is worth to this trio). The line takes two lines, in the same `Dim` 10.5.

### 7. History, the note under Visits

| Before | After (for everyone: Help is the same page for all) |
|---|---|
| … At the cap the XP still fills the bar, but no level follows: those visits show the share of the bar, kept for the next cap unless the trio reincarnates first. | … kept for the next cap unless the trio reincarnates first. Without Kunark, that cap waits until you buy it, and the bar with it. |

### Every state

- **Nothing yet / first read / no /who:** as today; the Home line needs the trio on now at 50.
- **Too little:** nothing seen at 50 yet gives no line (table 1), except Reincarnates next.
- **Waiting:** after the answer changes, the pages keep today's words until the re-read is done (kunark-owned-choice
  says what's on screen meanwhile); never a mix of the two.
- **The day they buy:** the answer turns owned and the next data message brings a buyer's Home (kunark-cap's 50 →
  55, the bar carried into 51). Nothing here lingers.
- **Not bought, bar lost** (the trio reincarnated): no bar to keep, as for anyone.
- **The window:** Home's line is capped at 640 px and wraps, as fill-cap's; the longest (Later, full) takes two lines
  at 100% and three at 150%.
- **Each player:** only players at 50 with the answer "not owned" see a change. The regular, the new player and the
  casual reader get the same words; the community numbers are kunark-owned-community's.

### For the engineer (no change on screen)

- `capFillNames` (core.js) and `capThenLine` (askroute.js:356) call `cf.day.slice(5)`: with not owned, `day` is
  null. Pick a non-buyer's words before reading `day`, so nothing reads it.

## Cause
- `CapFill` knows the next cap's name and day, not whether the player owns it; `CapFills.NextCap` returns nothing
  from the day, so from 12-08 none of fill-cap's words show. Home, Ask and Campaign draw `capFill` as it is.

## Proposal
- Read `CapFill`'s ownership (kunark-owned-answer): `NotOwned` keeps the bar's answer past 12-08, with no day, no
  route leg (`CapRoutes` sends none) and no then-words but "reincarnate". The words are the engine's state (rule 4):
  pages pick words for a `capFill` that says not owned.

## Done when
- [x] A non-buyer at 50 on 12-10 gets the bar's answer with no day, no leg and no route to 55 - a `CapFillTests` case
- [x] Home, Farming at 50, not owned, full, levels on: "Level 50's bar is full, kept for 51 if you buy Kunark. More XP at 50 adds nothing to it.", header "FARMING AT 50", no strip, no "Your route" - seen in main-home-not-bought.png
- [x] Home, Farming at 50, not owned, part full, Campaign later: "Level 50's bar: 64% full, kept for 51 if you buy Kunark, unless this trio reincarnates first (run 20 in your campaign).", no hours, no date - seen in main-home-not-bought-later.png
- [x] Home, not owned, Reincarnates next: today's "Your campaign reincarnates this trio next (run 13) …" - seen in main-home-not-bought-next.png
- [x] Home, releveling, not owned, a trio that levels on: no "then fill 50's bar" line under the hours - seen in main-home-relevel-not-bought.png
- [x] Ask, Your route below 50, not owned: no "Then fill 50's bar" line under the strip - seen in main-ask-route-not-bought.png
- [x] Campaign, not owned: no "then fill 50's bar" on the band or the run's row - seen in main-campaign-not-bought.png
- [x] History, a visit at 50, not owned: "kept for 51 if you buy Kunark, unless … reincarnates first" - a page test
- [x] Home's session chip hover, not owned: "Kept for 51 if you buy Kunark, unless this trio reincarnates first." - a page test
- [x] Overlay, not owned: "+34% of 50's bar after it, kept for 51 if you buy Kunark, unless this trio reincarnates", wrapped, nothing cut - seen in overlay-not-bought.png
- [x] Help: "Without Kunark, that cap waits until you buy it, and the bar with it." - seen in main-crawls-note.png
- [x] Not owned, nothing reads `capFill.day` (null): main-js-errors.txt is "[]" after the not-bought shots
- [x] Assumed and owned: every page reads as before this branch - the fill-cap and route-past-ding shots unmoved

## Edge cases
- "Assumed" and owned read as today. A non-buyer who buys: the answer turns owned and today's words return.
- Not bought, bar lost (the trio reincarnated): no bar to keep, as for anyone.

## Where
- `src/EqlPathfinder.Engine/Analysis/CapFill.cs`, `CapRoutes` (route-past-ding), `Live/TrackerService.CapRoute.cs`,
  `Live/TrackerService.Queries.cs` (`capFill` for Home, Ask, Campaign)
- `web/js/home.js` (`capFillLine`, the chip's title), `core.js` (the then-words), `askroute.js` (`capThenLine`),
  `crawls.js` (`keptFor`), `web/index.html` (Help), `OverlayWindow.xaml.cs` (the bar line)

**Tier:** standard, est. 200k, designer. **Waits for:** kunark-owned-answer. **Holds 1.0:** yes, and ships before
12-08 (the user, 11-29).

## Carried from kunark-owned-answer
- `CapFill.Day` is null when not owned (kunark-owned-answer): core.js `capFillNames` and askroute.js:356 call `cf.day.slice(5)` and must handle a null day before anything sets not owned.

## Edge cases, as built
- Pages with no capFill (History, the chip, the overlay) read `reinc.capNotOwned` / `LiveSnapshot.CapNotOwned`: true when the next cap is the player's not-owned one. Absent or false reads as today.
- `day` is null for a non-buyer: `capFillNames` guards it, and no not-owned branch reads it.
- A relevel of a trio that levels on, not owned: no leg, so no "then fill" line and no hover; Reincarnates next keeps its words.

## Reviews
- designer (design): "What the player sees" for the 7 places, before and after; a non-buyer gets no hours, strip, "then fill 50's bar" or date.
- designer: no must fix. Should fix, both done: the History note's new sentence was cut off (now `main-crawls-note.png`, the spec points at it), and the release note claimed Campaign says "kept for 51" (reworded). Outside this change: the strip's labels overlapping in the relevel shot (docs/debt.md); Campaign's side overlap is already campaign-side-overlap.
- architect: one must fix, done: nothing proved the engine sends `capNotOwned` (the page tests set it by hand); `KunarkCapTests.NotOwnedWiring.cs` fails with either wire removed. Debt line: the `home-relevel-then` shot throws on the copy's data (0a503f2a).

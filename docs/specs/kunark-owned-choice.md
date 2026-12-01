# Do you own Kunark? A choice in Settings, and one question at 50

**Built** (11-29): from the designer's draft. Standard. The log-says-no hint has no source until kunark-owned-detect: `reinc.kunark.hint` is null today and the row draws it when it arrives. Third of [kunark-owned](kunark-owned.md).

**Why:** The app assumes Kunark until it knows (the user, 11-29). The log can't tell until a bar is full or a level
past 50 shows, so the player is asked: a choice in Settings any time, and once, on Home at 50 from 12-08. The answer
is one for this PC (kunark-owned-answer: one account per installation), and proof in any character's log beats it.

**Players:** everyone at 50 from 12-08; worst for a non-buyer whose bar isn't full yet, whom only the answer tells
apart from a buyer.

```text
Before (12-08, at 50): nothing asked; Home reads every trio at 50 as leveling to 55
After:
  Settings · How you play · Do you own Kunark?    [Yes]  [Not yet]  [Not sure: tell from my log]
  Home, once, at 50 from 12-08:   Do you own Kunark?   [Yes]  [Not yet]  [Not sure]
```

## What the player sees

Two places, both on parts that exist: a `.setrow` with a `.seggroup` in Settings, and a one-time banner on Home
(notices.js `NOTICES`, the `.notice` card with `.ni`, `.nt`, `.nb`, `.btn`, `.btn.primary`). No new class. "Kunark",
"50" and "51" come from the expansion list (rule 16).

### Settings → How you play: "Do you own Kunark?"

![Settings: the row in its four states](kunark-owned-choice/settings-kunark.png)

Under the picture: the four gold "Mock-up:" labels are only there to show the states side by side; the app draws one
row. It's the third row of How you play, after the farmed difficulties, and shows from now on (before 12-08 too), so
a non-buyer can say so before the cap rises and get kunark-owned-words' lines at once.

Buttons: **Yes** · **Not yet** · **Not sure: tell from my log**. Not sure is the default (rule 7: it follows the
app's own reading), and the one on until the player picks.

| State | The hint under "Do you own Kunark?" | Right side |
|---|---|---|
| Not sure, nothing in the log, before 12-08 | Kunark opens 12-08. Without it, 50 stays your cap. One answer for every character on this PC. Until your log shows it, Pathfinder counts on Kunark. | Buttons, Not sure on |
| Not sure, nothing in the log, from 12-08 | The same, without "Kunark opens 12-08." | Buttons, Not sure on |
| Not sure, the log says no | Without it, 50 stays your cap. One answer for every character on this PC. **Venun**'s kills at 50 have given no XP since 12-10, so Pathfinder reads 50 as your cap. | Buttons, Not sure on |
| Yes, or Not yet | Without it, 50 stays your cap. One answer for every character on this PC. | Buttons, the choice on |
| The log proves it | **Venun** reached level 51 on 12-09, so Kunark is yours on every character on this PC. (A zone: "**Venun** entered Field of Bone, a Kunark zone, on 12-09, so …") | `.muted` "Yes, from your log", no buttons |
| Just answered, reading again | The row's hint, then a second line: "Reading your logs again for a cap of 50: a few minutes. Your pages fill in when it's done." (55 after Yes, when Yes changes the answer) | The choice on at once (rule 9) |

- The character's name is the one whose log said so, in `<b data-private>`: names stay on this PC (rule 15), and
  the screen shows them like Settings' "Tracking …" line.
- **Proof has no buttons:** a level past 50 can't be wrong, and it counts for every character (one account per
  PC, the user 11-29). Rule 6: the app doesn't ask what it found.
- A choice of Yes or Not yet beats a "log says no" hint, and the hint line then isn't shown: the player's word wins
  over a guess, and the row doesn't argue with them (rule 22).

### Home: the question, once, at 50 from 12-08

![Home: Do you own Kunark?](kunark-owned-choice/home-question.png)

Under the picture: the banner is drawn over the copy's own trio, forced into Farming at 50. On 12-08 a player the
app still assumes has Kunark sees it above kunark-cap's leveling 50 → 55 card instead: the question is what stops
that card being wrong for a non-buyer.

- **Words:** title "Do you own Kunark?"; text "Without it, 50 stays your cap, and level 50's bar is kept for when
  you buy it. Not sure? Pathfinder tells from your log. One answer for every character on this PC: Settings can
  change it." Buttons **Yes** (`.btn.primary`: it's the answer in force until they say otherwise), **Not yet**,
  **Not sure**.
- **When it shows** (the engine's flag on the page data, rule 4): from the expansion's day; the character on now is
  at its first cap's level (50, any trio, relevel or farming); the answer is "assumed" (no choice, no proof, no
  hint); not seen before on this PC. A player at 46 on 12-08 is asked when they reach 50, not before.
- **Once per PC:** any button marks it seen (`NoticesSeen`), as the other banners. An alt never asks again.
- **After Yes:** the banner goes. Nothing else changes: the app already counted on Kunark, so no re-read.
- **After Not yet:** the banner keeps its place with no buttons and reads "50 is your cap until your log shows
  Kunark or you change it in Settings. Reading your logs again for it: a few minutes." until the re-read ends; then
  it goes, and Home is a non-buyer's Farming at 50 (kunark-owned-words). That is what "Not yet" promises: buying
  later shows in the log (a level 51, or XP at 50 again after a full bar) and the app follows by itself.
- **After Not sure:** the banner goes. Nothing changes now; the log decides (kunark-owned-detect), and Settings has
  the choice.

### Every state

- **Nothing yet:** a player new today, at 50 from 12-08, gets the question like anyone: the log can't know.
- **Old to the game:** the same; a log that starts after they reached 51 answers by itself (proof), and no question.
- **Waiting:** the re-read line is the only thing that says the pages are catching up; Home and the other pages keep
  their words, faded as usual, never blank (rule 9).
- **Wrong:** an isolated copy reads its own settings, as for every choice.
- **The window:** the banner's text wraps beside its buttons as the other banners do; at narrow widths `.nb` drops
  under the text. The Settings row's hint is capped at 640 px.

## Decisions
The architect, 11-29.
- **What's stored: no schema change and no re-read.** `PathfinderStore.FirstDingPast` is a read of the `levels` table that `DingsPast` already reads, and the choice is kunark-owned-answer's `OwnedExpansions` in settings.json, whose shape this branch keeps ("Not sure" is no entry, so an older app reads it as assumed). `EngineState.CurrentVersion` stays: an answer that changes the list re-reads by the checkpoint's `ReadWith`, and the note is `reread: false`.
- **What's sent: nothing new.** The answer, the proof's character and day go only into the page data on this PC (the name in `data-private`). The answer stays out of usage counts: Home's buttons mark the notice seen with the action `ok`, as the other notices do, so "notice-owned-kunark-..." never carries owned or not.
- **Who else reads it:** nobody past this PC. Shares keep their facts; the community job and the Worker see no change, so `job: false`.
- **Taking it back:** a later build can drop the row and the notice; a saved choice stays in settings.json and still sets the list, which is kunark-owned-answer's to undo.

## Proposal
- The choice is the PC's value in settings.json that kunark-owned-answer stores; this branch draws it and asks.
- Home's question is one `NOTICES` entry (`id` from the expansion's name), shown while the page data's flag says so.
- An answer saves, re-applies the player's list and starts the re-read (kunark-owned-answer); the page data says
  while the re-read runs, for the two "Reading your logs again" lines.

## Done when
- [x] The choice saves, and the answer it gives is the one every page reads - an engine test on the answer
- [x] The question's flag: from 12-08, at 50, assumed, not seen; never below 50, before 12-08, after an answer, after proof - engine tests
- [x] Home at 50 from 12-08, assumed: "Do you own Kunark?" with Yes, Not yet, Not sure - seen in main-home-kunark-question.png
- [x] Home after Not yet: "50 is your cap until your log shows Kunark or you change it in Settings. Reading your logs again for it: a few minutes." with no buttons - seen in main-home-kunark-not-yet.png
- [x] Settings, Not sure with nothing in the log: the row, its hint, Not sure on - seen in main-settings-kunark.png
- [x] Settings, the log says no: "…'s kills at 50 have given no XP since …, so Pathfinder reads 50 as your cap." - seen in main-settings-kunark-log-no.png
- [x] Settings, proof: "… reached level 51 on …, so Kunark is yours on every character on this PC." and "Yes, from your log", no buttons - seen in main-settings-kunark-proof.png

## Edge cases
- Below 50, or before 12-08: no question. A level past 50 already seen on any character: no question (the log answered).
- Two characters: asked once on the PC, and the answer is every character's (the user, 11-29).
- An isolated copy: its own settings, as for every choice.

## Where
- `src/EqlPathfinder.App/AppSettings.cs`, `App.Settings.cs` (a new setting, saved as `Route` is),
  `src/EqlPathfinder.App/web/js/settings.js`, `notices.js`; the page data's flag in `Live/TrackerService.Queries.cs`

**Tier:** standard, est. 250k, designer. **Waits for:** kunark-owned-answer, kunark-owned-words.
**Holds 1.0:** yes (the user, 11-29).

## Carried from kunark-owned-answer
The architect's three notes (kunark-owned-answer, 11-29): this branch first makes the list differ, so it owns them.
- (done) Take the answer again when a choice is saved and when a read ends. A read closed part way leaves a character's ding rows half there, so the next start can miss its proof and must read once more after it.
- (done) Remake the service as a character switch does, after any read in progress.
- (done) Give `DevSnapshots.Run` the data folder's answer. It builds its own `new TrackerOptions()` (by default on the real database) and would re-read a "not owned" history as assumed.
- (done) `CapFill.Day` is null when not owned (kunark-owned-answer): core.js `capFillNames` and askroute.js:356 call `cf.day.slice(5)` and must handle a null day before anything sets not owned.

## Reviews
- architect: wrote the Decisions after the build (a new read-only store query, no schema change, nothing new sent). It found three must fixes: Home's banner never marked seen (now posts `ok`), DevSnapshots reading defaults instead of the data folder's answer (now `AppSettings.Load()`), and the remake never run (it ran in an isolated copy: the re-read ended at 36 s and the answer stayed Not yet). Its three should fixes are done too: proof only while the answer is owned, the refresh after the answer, and the doc comment. Two lines went to docs/debt.md.
- designer: every shot matched the spec. Its three should fixes are done: "Kunark: not yet" as the waiting title, Home's cards fade while the logs are read again, and the click sets the choice at once. The release note's wording is fixed, and one line went to docs/debt.md (the "When you're done" card). The re-rendered not-yet shot doesn't show the fade. The lead read the code: the class toggles on Home's static `.home` element, which sits below the banner.

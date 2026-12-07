# Upgrades: one click to start over

**Why:** Once the Upgrades page holds an item, its +N, the points in it, a goal and a list of copies, starting over on
another item means undoing each of those by hand: emptying the box, removing the copies you added, setting the +N,
points, goal and VTPs back. The user, 12-02: "a Clear button on the Upgrades page. Once the page is populated,
starting over should be one click."
**Players:** everyone who uses Upgrades. Worst for the regular, who plans one item after another and whose page
always holds the last one. A new player's page holds nothing yet and shows no Clear.

## Picture

The "What to raise" card's top row, before and after (words only: a button on a page that exists).

```
Today:   What to raise                                        [ Item | Spell ]
After:   What to raise                              [ Clear ]  [ Item | Spell ]
Cleared: What to raise                         [ Undo clear ]  [ Item | Spell ]
```

## What the player sees

**Where:** a plain button, **Clear**, in the top row of the "What to raise" card, on the right, to the left of the
Item | Spell toggle with 12 px between them (rule 12). The toggle stays where it is today, at the card's right edge.
Reused: `.btn` (the bank's Undo is the same plain button; Save counts' `.primary` stays the page's only gold one), the
card's `.between` row. Nothing new in app.css beyond the gap.

**What Clear empties: the plan, and only the plan** (decided, below). That is the "What to raise" card
as a new player first sees it:
- **Item:** the box is empty, with its placeholder "Search your gear, or type any name".
- **Copies:** one row, "Now +0", points in 0. Every copy, from the inventory export or added by you, is gone from the
  list (your gear is still in the box's list to pick again).
- **Spell** (when Spell is on): Now tier 0, Points in 0.
- **Goal:** +10 (tier 10 for a spell), the page's first-open goal.
- **VTPs** (how many to use): 0.
- **Item | Spell:** stays as the player had it. Clear empties what's under the toggle, not the toggle.

What Clear leaves alone: the **Your motes** card (motes, fragments, VTPs you have, "Entered …", and any count you're
typing and haven't saved), and the gear the inventory export lists. The plan card redraws for the cleared request the
way it does after any edit: the old plan stays on screen until the answer arrives (rule 9), never blank.

**States:**
- **Nothing to clear:** the card is as a new player first sees it (the first-open request). No Clear button: a button
  that would do nothing is noise. The toggle sits where it always does, so nothing moves.
- **Populated:** anything differs from the first-open request (an item typed or picked, a +N, points, a goal other
  than +10, a VTP, a copy added or turned off). **Clear** shows.
- **Just cleared:** the card is emptied at once, and the button in the same place reads **Undo clear** (its own words,
  because the bank's card on the same page has an "Undo" of its own). Focus moves to the Item box (the Now select for
  a spell), so the next item can be typed at once.
  - **Undo clear** puts back exactly what was there: the item, every copy with its place, +N, points and on/off, the
    goal and VTPs. The plan comes back the same way. The button reads **Clear** again.
  - The first change the player makes after clearing (typing an item, any select, the toggle, adding a copy) ends the
    Undo: the button becomes **Clear** if the page is populated again, or goes away if it isn't. Leaving the page and
    coming back keeps Undo clear while the app is open; closing the app ends it.
- **Waiting / Wrong:** Clear never waits for anything: the form empties in the page, and the plan's answer follows as
  for any edit. No inventory export yet: the same, the box was typed by hand and is emptied the same way.
- **Narrow window, 150%:** the top row already holds a title and the toggle; Clear (about 60 px) and Undo clear
  (about 100 px) fit beside them at the narrowest width the page supports. If the row wraps, the buttons go under the
  title together, never on top of it.

**Why Undo, and not a confirm** (the lead asked for one of the two; Undo is the pick): a confirm costs every Clear a
second click, and the request was "one click". Undo costs nothing unless the click was a slip, then one click puts it
all back. It follows the bank's Undo beside Save counts, so the page has one way of taking a thing back.

## Decided
**Clear empties the plan only** (user, 12-02). Motes, fragments and VTP counts are kept, and `settings.json` is untouched.
A mis-click is covered by Undo clear, not a confirm.

## Done when
- [x] On a fresh page there is no Clear button; the toggle is where it was - seen in `main-upgrade-fresh.png`
- [x] A populated page shows Clear to the left of Item | Spell, apart from it - seen in `main-upgrade.png`
- [x] After Clear: the Item box empty with its placeholder, one "Now +0" row, goal +10, VTPs 0, and "Undo clear"
  where Clear was; Your motes unchanged, with the bank's Undo and "Undo clear" both on screen, apart - seen in `main-upgrade-cleared.png`
- [x] Clear posts the first-open request, and Undo clear posts the request from before Clear, copies included -
  `UpgradePageTests` (click Clear, read the form and what was posted; click Undo clear, the same)
- [x] A change after Clear, or leaving Upgrades, ends the Undo; unsaved counts in Your motes survive Clear - `UpgradePageTests`

## Readers
- **The cleared request:** owner `UP_DEFAULT` in upgrade.js, the one definition of the request a new player opens on.
  Read by the page's first open and by Clear, so the two can't drift apart; with the target kept as it was.
- **The plan drawn after Clear (and after Undo clear):** owner `UpgradePage.Build` in the engine, sent by
  `MainWindow.SendUpgrade` for the request the page posts, as for any edit. The page works out no number of its own.
- **Whether there is anything to clear:** the request against `UP_DEFAULT` (target aside), in upgrade.js. It shows or
  hides a button and draws no number.

## Not doing
- Clearing the counts in Your motes (decided: no).
- A confirm dialog.
- Changing what the first-open plan shows (the item +0 → +10 with no item named): it is today's first-open state.

## Where
- `src/EqlPathfinder.App/web/index.html`: the "What to raise" card's top row (`#upTarget`'s row).
- `src/EqlPathfinder.App/web/js/upgrade.js`: `UP_DEFAULT`, `setUp`, `syncUpForm`, the page's click handler.
- `src/EqlPathfinder.App/DevSnapshots.cs`: `upgrade-fresh` and `upgrade-cleared` shots beside `upgrade`.
- `tests/EqlPathfinder.Engine.Tests`: `UpgradePageTests`.
- `docs/releases/next/upgrades-clear.md`.

## Reviews
- designer: no must fix. Seen in main-upgrade.png, main-upgrade-cleared.png, main-upgrade-fresh.png; the narrow wrap judged from index.html (Clear and the toggle share one flex group, so they wrap together under the title, as the spec says). Clear sits left of Item | Spell, 12 px apart, plain `.btn`, Save counts still the only gold button. After Clear the form is the first-open request, "Undo clear" is where Clear was, and the motes card is untouched; "Undo clear" (top of What to raise) and the bank's "Undo" (beside Save counts, other card, other words) can't be mistaken. The old plan staying drawn matches the spec (rule 9): setUp redraws only the form and the answer replaces the plan 120 ms later. Should fix: (1) both new shots show a plan the player never sees, "the item: +5 → +10, 992 points" under a "+0" form, because the shot's renderUpgrade() redraws the old answer under the new name; give upgrade-fresh and upgrade-cleared the first-open plan (or `upg.plan = null`, "Working it out…") so the shots show what a player sees. (2) the row is about 1 px taller with Clear than without (Item box at y 180 vs 179 at 150%), so the card shifts when Clear appears or goes; give the top row the button's height (min-height) so nothing moves, as the spec's "Nothing to clear" asks.
- architect: no must fix. The page decides nothing: Clear is `setUp(UP_DEFAULT + target)`, which stores, syncs the form and posts through `requestUpgrade`, so the plan is the engine's answer from `SendUpgrade` → `renderUpgrade`, the same path as any edit (the old plan shows until it lands, rule 9). Undo can't show while doing nothing: `upUndo` lives in memory only (only `upgradeReq`, already cleared, is stored), is set only from a populated request, and every `setUp` but Clear's own, plus `show()` off Upgrades, drops it; `upgradeBank`'s `request` isn't touched. The tests fail without the change (no `#upClear`, no posts of 0/5/0, "Undo clear" kept on return without the core.js line); f9eade54's edit to them keeps their meaning (the return to the page posts once more). Should fix: "unsaved counts survive Clear" is proved only by the bank's Undo staying shown; also read the VTPs box still says 2.
- lead: all three should-fixes done. The fresh and cleared shots draw `upg.plan = null` ("Working it out…") in place of the old answer. The title row has min-height 35px (the `.btn`'s 13px × 1.45 + 14 px padding + 2 px border), so it keeps its height with or without Clear. The test now saves the counts after Clear and reads the 2 VTPs typed before it.

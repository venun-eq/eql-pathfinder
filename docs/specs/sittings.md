# A session is a sitting

**Draft, 11-30 (designer).** From [visit-kinds](visit-kinds.md), the user's answers 4 and 5: a session is a sitting, and
History goes relevel, then session, then visit.

**Why:** "session" means three things today. Home's farming card counts crawls at one place under 30 minutes apart, so
its "this session" restarts when you change place; "Drops above T5 this session" counts since the app started; History
shows no session at all. After: one session everywhere, from entering the world to camping out, and History → Visits
draws a line over each one.
**Players:** farmers at 50 who move between places in an evening (Home's card now counts all of it); the regular, whose
long Visits list gets landmarks; anyone who starts the app after the game (the drops card no longer misses the start).

## What a session is
From entering the world (`Welcome to EverQuest Legends!`) to camping out, switching character, or 30 minutes with
nothing in the log. One character's: two characters in an evening are two sessions.

```text
VISITS, AFTER (time order; times real, from this PC's 11-29; relevel 12's lines made up)
 Relevel 12 · CLR/SHD/WIZ · ...
 ── Sun 29 Nov · 19:08–00:05 · 4.9 h · continued from relevel 11 ────────
 Nov 29, 23:53  11 min  Estate of Unrest D1 ...
 Relevel 11 · ... · 1→50
 ── Sun 29 Nov · 19:08–00:05 · 4.9 h · continued in relevel 12 ──────────
 Nov 29, 21:25  24 min  Hate          Open world ...
 Nov 29, 20:43  42 min  Hate D0       Crawl ✓   ...
 ── Sun 29 Nov · 16:46–17:09 · 0.4 h ────────────────────────────────────
 ...
```
Changed from the options' picture: a session that crosses a reincarnation says where it went on ("continued from
relevel 11", "continued in relevel 12"), so either half reads right in newest-first order; and the line drops its count of
visits, which would differ between the halves. These lines moved here from relevel-parts, so Visits is regrouped once.

## What changes, as the player meets it
- **Visits:** a thin line over each session's rows, inside the relevel headers ("At 50" and "Leveling outside a relevel"
  too): day, clock span, hours from entering the world to leaving it. Only in time order, as the relevel headers; one
  line, cut at the right, never wrapped. Dimmer than a relevel header.
- **Home's farming card:** the big number, its chips (crawls, time, T5-eq, kills, drops above T5) and "T5-eq so far this
  session" count the whole sitting. The first comparison row names the place you're at: "Hate D4 this session",
  against "Players who share, here" and "Your typical farm at 50", so like is still compared with like. A sitting at
  one place reads as today.
- **Drops above T5 this session:** since the sitting began, read from the log, whenever the app was started.
- **Between sittings** (the game closed): Home's card says "Last session" where it said "This session", with the
  day, until the next one begins.

## States
- **Nothing yet:** no sitting with a crawl: "No crawl yet this session. Where to farm is on the right.", as today.
- **Too little:** the rate waits for its kills, as today; the place's row waits for its own.
- **Waiting:** the re-read that finds past sittings shows as today's re-read does.

## Done when (to grow with the spec)
- [ ] Session lines in Visits, one continued across a reincarnation - seen in `main-crawls.png`
- [ ] Home's farming card over two places in one sitting, the place's row named - seen in `main-home-farming.png`

## Proposal and size
Risky, 450k with the designer's passes: a sitting's start and end are log lines nothing stores today, so they become a
stored fact read on a re-read. The architect may find it standard if the stored times are enough. Nothing sent changes.
**Waits for:** visit-ways (the same table, one change at a time).

## Where
- `Tracking/Tracker.cs` (the Welcome line, camping, `EndForSilence`), `SessionStats.From`; home.js `farmingHero`,
  `dropsCard`; crawls.js `relevelGroups`; app.css: a session row beside `tr.grp`

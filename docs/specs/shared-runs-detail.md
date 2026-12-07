# The community numbers say who ran each place, and how long relevels take

**Draft (12-02, the designer).** Index: [suggestions-three-questions](suggestions-three-questions.md). The data that
players-like-you and range-not-behind need.

**Why:** Players see no change from this branch alone. Today the community file the app downloads holds, per place
and level, minutes, Major-eq/h and how many runs played the level (all play, solo and grouped). It doesn't say where
runs started, how they went, at what rank, or how far apart players who share are. So the app can say "2 runs at
level 18, both solo" but not "from 16 and 19, 0–1 deaths, rank 0–2" (C2), and it can't say "players who share take
1.2–3.4 h here" (D2).

**Players:** everyone who reads community numbers; nothing new is sent by any app.

## Proposal

The community job adds, as new fields beside today's (old apps ignore them; docs/community-job.md's rule that a
field is never given another meaning holds):
- per place, start level, solo or grouped and rank group (0, 1–2, 3): the runs started, their deaths (fewest, middle,
  most), and the levels they reached (middle);
- per level band and difficulty: the spread of levels/h across sharers' relevels (quickest, the middle half, slowest),
  and how many players it is from.

Places, never players: a cell shows only with 2 players or more, as today's rule (2 players, 5 crawls, no player over
20%, decided again 12-09).

## Readers

The engine's `CommunityData` parses them once (`CommunityView`); `StopWhy` (stop-says-why) and the band verdict
(`BandCompare`) read them. Pages read only those.

## Tier and estimate

Risky (the server's job and what the app downloads): qa's spec and tests, the architect's decisions (privacy of small
cells, schema), the engineer. About **350k**, `job: true`. After Kunark's first days (from 12-09).

## Decisions

The architect's, before code.

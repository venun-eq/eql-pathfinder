# The community times an open-world visit as your app does

**Draft, 11-30 (architect).** Risky: it changes what's sent. `bump: minor`, `job: true`, no re-read. Part B of
[open-world-visits](open-world-visits.md), split off by the user on 11-30 to keep that branch near its budget.
**Waits for:** open-world-visits. At pickup qa writes the tests under "Done when", and the architect reads the
decisions again against open-world-visits as it was built.

**Why:** after open-world-visits, the app times a stay in the open world as it times an instance: zoning in to zoning
out, less idle. What's shared is still the old hunt, kills no more than 4 minutes apart, and the community job times
it first kill to last plus a minute. So at an open-world place the shared levels an hour read a little faster than your
own for the same play: the walk in and out is in yours and not in theirs. After: an open-world visit is shared with
the two facts the job needs to time it the same way, and one rule times the open world everywhere (engineering 8).
**Players:** anyone whose Ask or route shows an open-world place from the players who share; sharers, whose "See
what's sent" and the privacy page gain one line.

**The user's yes (11-30):** an open-world visit sends how long you were in the zone and any time away, in seconds
from zoning in, and the privacy page says so. Open-world farming at 50 in the shared numbers is a spec of its own:
not sent, as today.

## Done when
- [ ] An open-world visit goes as kind `stretch` with `end` and `pauses`, its kills' `t` from zoning in, its id from the visit; never as `instance` - `ShareTests`
- [ ] A visit with no kill below the cap, on a cap loadout, or in an Unknown zone isn't sent - `ShareTests`
- [ ] A crawl keeps its id, and its hash moves by its number alone - `ShareTests`
- [ ] The job times a stretch with `end` as the app times that visit, and one without as before - `CommunityBuilderTests`
- [ ] A player's old stretch is left out on a day one of their visits covers, and kept on a later day - `CommunityBuilderTests`
- [ ] "See what's sent" shows the new facts with no name, chat or clock time - `ThePreviewHoldsTheFactsButNoNameAndNoClockTime`, extended
- [ ] `site/privacy.html`'s hunt line says "how long you were there and any time away, in seconds from zoning in"
- [ ] `FieldHunts` and the instance-only `TrioNear` are gone from the app; `ActiveTime.OpenWorldMinutes` has one caller, the job's path for old stretches
- [ ] docs/community-job.md and docs/pace.md say how old and new stretches are timed; the release note says `job: true`
- [ ] Before release, the lead has read the unit and byte counts (decision 5)

## Edge cases
- **Old versions in the field:** an older app still sends old stretches, and the job times each by the facts it carries
  (decision 3). An older job reads a new stretch as it read every stretch.
- **Counted twice:** while a re-send is under way a player's old stretches and new visits sit together (decision 4).
- **At the cap, Unknown zone, a bonus-XP event:** not sent, not sent, sent marked `bonus` and left out by the job.
- **Something leaving the PC:** a day, an order, seconds from zoning in and the zone's name. No name, chat or clock time.

## Not doing
- Open-world farming at 50 in the shared numbers; loot, damage, casts, dings or deaths from the open world.
- A new kind of unit, a migration or a Worker change: nothing to deploy.

## Decisions
The architect, 11-30, moved here from open-world-visits (its decisions 6-11 before the split).

1. **An open-world visit goes as a `SharedStretch`, kind `stretch`, with two fields added: `end` and `pauses`,** in
   seconds from zoning in, and the kill rows' `t` counts from zoning in (today: from the first kill). A stretch has
   always meant a hunt in the open world in one zone, and still does. Not a `SharedCrawl` with a new kind: the
   Worker's `KINDS` answers 400 to the whole batch, so a new kind is a deploy by hand that must land before an app
   that ships within the hour. Not kind `instance`: that changes what an instance means to the job and to every query
   by kind. `end` is where its leveling time ends: the ding to the cap when that's inside (`CapDingAt`), else
   `IdleEnd`, as a crawl's. The id is `Code(v.Id)`, and the trio and rank are the visit's own, as a crawl's.
   `ShareBuilder.Schema` stays 5: the job tells by `end`, as it tells a schema-4 crawl.
2. **At 50: not sent.** Kill rows below their day's cap only, and a visit with none, or on a cap loadout, isn't sent.
   At the cap a kill's XP isn't levels, an older job would add it as levels, and farm numbers need loot, which a hunt
   doesn't send.
3. **Old and new in one place's numbers, each timed from the facts it carries.** `CommunityBuilder.Recompute`: a
   stretch with `end` by `ActiveTime.Minutes` (time inside from `end` and `pauses`, less idle: the crawl's function);
   one without, first kill to last plus a minute, the only caller `ActiveTime.OpenWorldMinutes` keeps, with that
   reason beside it. Leaving old ones out (as pre-schema-4 crawls were) empties open-world places while apps wait
   for a click on Restart, and two places are thinner than one. The job's log counts both, and a line in docs/debt.md
   says the old path goes when a month of runs counts none.
4. **No hunt twice while a re-send is under way.** The sync uploads, then withdraws, and a daily limit ends it between
   the two: old stretches and their visits sit together for a day or more. `CommunityBuilder.Build` leaves out a
   player's stretch with no `end` when that player has one with an `end` on that day or a later one (uploads go
   oldest first), `why` "replaced by a visit". The sync loop stays as it is.
5. **The one full re-send is here, and today's limits carry it.** Every `stretch|` id is withdrawn (requests only, 200
   ids a call) and a visit's id takes its place; the count of open-world units changes, so every later unit's `seq`
   and hash move. Crawl ids stay and upsert. An install has 3,000 units and 16 MB a day, and the app already waits on
   `daily_limit` and carries on oldest first from its ledger: nothing to build. All installs share 200,000 units and
   200 MB a day. **Before release** the lead reads `COUNT(*)` and `SUM(length(facts))` over `units` (the live-data
   skill): past half of either, the user raises `max_units_per_day` and `max_upload_bytes_per_day` for the week.
   **To settle at pickup:** docs/debt.md's line on `seq`. A re-send of everything is the one moment a per-day order
   costs nothing extra, and it would make the next re-cut re-send a day and not a history.
6. **Older apps** read the community file only, and its shape is the same (" · open world" places since schema 2).
   `job: true`, so the job times by 3 and applies 4 before the first new stretch arrives.
7. **Taking it back** is a release that sends hunts the old way: the ledger withdraws the visits' units and re-sends,
   and the job's old path is still there. The two facts already sent stay on the server until they're withdrawn.

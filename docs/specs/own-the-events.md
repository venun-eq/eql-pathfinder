# Own the events (draft)

**State:** queued, not started. The first step is the architect's read. Nothing is built before the user has seen its answer.

## The question (the user, 12-03)

"Curious if we should entertain a refactor to build an event sourcing system? Would it make our data more reliable, and easier to build analytic views of the data? What are some advanced data analytic models we could consider? Or methodologies."

## The lead's answer, which the user queued

- **Today.** A log line becomes a typed event (`Parsing/LogEvents.cs`), and `Tracker.Apply` applies events one by one to build the stored rows. A re-read replays the log through the current reader. That is event sourcing in shape, with the game's log file as the event record.
- **The gap.** The app does not own that record. Where a player's log lines are gone, their rows are kept as an older reader left them (`Checkpoint.KeptFrom`, `LogCoverage`), and no later fix reaches them.
- **The proposal.** Pathfinder keeps the game events it reads in its own database (no chat, and nothing new is sent). A re-read replays from its own copy, so every fix reaches all of a player's history, and a new view is a new reading of one event table.
- The lead read docs/code-map.md and docs/engineering.md for this, not the code.

## What the read answers

1. How storage works today, and how much of the proposal is already there.
2. What to keep: the typed events, or the log lines they come from (a reader that learns a new line needs the line).
3. How big it gets for a long-time player, and how an existing database moves over.
4. The shape shared-runs-detail and planned-beside-played should store in, so both follow it.
5. What it costs, in parts, and which part comes first.

## Two models to place

- **Ranges checked against history:** the 103 of 110 proof (docs/specs/routes-count-crawls.md, "The proof") as a standing test that every release replays.
- **Partial pooling:** one estimate that blends a player's runs here, their runs at other difficulties and players who share, weighted by how much of each exists, in place of the four-source ladder.

Others the lead named, for later: a curve over levels, survival analysis for unfinished crawls, drift and change points, routes as a decision under uncertainty, and rules every event must meet.

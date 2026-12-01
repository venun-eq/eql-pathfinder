# engine-internal

## Why
Views (App, overlay, CLI) must not re-solve routes or levels (docs/model.md). A checked-in caller list guarded that by
convention; making the solvers `internal` makes the compiler refuse it.

## Done when
- [x] `RouteModel`, `RouteShape`, `NextRanking`, `BandCompare` and `Ask.Chain` are internal; `RouteAnswer.Model` too. Proof: `SolversAreInternalTests`.
- [x] `RouteAnswers.RouteFor`, `RouteAnswer`, `Journey` stay public. Proof: same test.
- [x] App, CLI and tests build; `tools\check.ps1` green.
- [x] docs/model.md and docs/engineering.md say the compiler enforces it.

## Edge cases
- `RouteStrategies` stays reachable from inside the engine (routes-explore adds a fifth).
- The CLI's `Campaign.*`, `Journeys.Build` and the App's `DevSnapshots` use of `Campaign.Evaluate` stay public: dev reports, not views.
- Nothing changes for players.

## Where
Engine/Analysis: RouteModel, RouteShape, NextRanking, BandCompare, Ask, RouteAnswer.

## Reviews
- architect: (sonnet) one must fix. tools/analysis/sharers.cs calls Ask.Chain, now internal, and no check builds it. Fixed with `InternalsVisibleTo Include="sharers"`, and the script builds. Campaign.* and Journeys.Build stay public for the CLI and DevSnapshots: a debt line (fd26911).
- designer: not needed, a visibility change only, so nothing drawn changes.

# Routes follow Join the beta again

**Why:** 0.10.60 put routes behind one switch, Join the beta *on a beta build*. No beta build has shipped since
0.9.0-beta.3, so every player who joined the beta lost Ask's route preview, Home's route and its stretch-by-stretch
view, Help's routes card and the tour's How you level step. A report from 0.10.60 (#41): "Where did the beta Ask go?"
After this, Join the beta alone turns routes on, as it did before 0.10.60, until 1.0 turns them on for everyone.
**Players:** everyone who joined the beta. Nothing changes for anyone else.

## Done when
- [x] Join the beta on a regular build turns routes on - `RoutesAreOnForTheBetaOrForEveryone`, `PageSettingsCarryTheSwitch`
- [x] Every page, the overlay and the tour still read the one switch (`RouteSwitch.On`): it takes Join the beta alone now

## Edge cases
- **A state the app never builds:** the 0.10.60 tests set "on a beta build" by hand, a state no install was in. The
  switch's tests now cover a regular build, the only kind that ships.
- Join the beta off: routes off, as before. At 1.0 (`RouteSwitch.ForEveryone`): on for all, as before.

## Not doing
- The Join the beta setting's text still says "Beta builds arrive as well as regular ones". docs/debt.md has it.

## Where
- `src/EqlPathfinder.Engine/Pages/PageData.cs`: `RouteSwitch.On`, `PageSettings.Routes`
- Its callers: `App.xaml.cs`, `App.Settings.cs`, `MainWindow.xaml.cs`, `WelcomeWindow.xaml.cs`

## Reviews
- architect: no must fix, no should fix (11-30). Leftovers noted, not acted on: a few tests and DevSnapshots still set `OnBetaBuild = true`, harmless now. check.ps1 then caught PageDataTests' golden messages, whose fixture had Join the beta on with routes expected off: the fixture now has the beta off, so they keep checking the message without routes.
- designer: not needed, nothing new is drawn: beta players get back the same Ask, Home and Help views they had in 0.10.59.

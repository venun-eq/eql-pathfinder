# Old pets are forgotten

**Why:** On 11-26, Venun charmed a cauldron hammerhead in Kedge Keep 2. The charm wore off, the hammerhead was
killed, and Venun left for the open world. There, the meter showed "Lentil" and "Venun incl. pet 100%". Venun's
breakdown had a "cauldron hammerhead" row and a "Joner (pet)" row, but Venun hadn't fought at all. Joner had been
Venun's summoned pet on 10-22 ("Joner told you, 'Attacking a sarcophagus sentry Master.'"), and the name stayed in
the pet set for good. Tonight's Joner is another player's pet. The parser ended the charm, but the tracker went on
labelling pet damage with the charmed mob's name.
**Players:** everyone with a pet or charm. Summoned pet names repeat between players.

## On screen
Nothing new is drawn. A stranger's pet no longer shows up under your name, and your pet's row has the name of the
pet that hit. Tonight's open-world Kedge Keep has no fights of Venun's at all (checked with
`pathfinder fights --scope place` against the real log, 11-26).

## Done when
- [x] A session start ("Welcome to EverQuest Legends!") forgets summoned pets and any charm. This also heals
  checkpoints that hold old names. `ForgetOldPetsTests`
- [x] Another pet telling you "Master" is added beside the one before: from Kunark a pet class has two or three. `AnotherPetSpeakingKeepsBoth`
- [x] A slain pet, or a reincarnation, forgets it. `ForgetOldPetsTests`
- [x] Pet damage is labelled with the pet that hit, never with a charm that already ended. `ForgetOldPetsTests`
- [x] The fights already saved are re-read once (FightMeterService 8, EngineState 22). `RereadGuardTests`

## Edge cases
- A charmed pet's misses are still matched by `Context.Pet`, which clears on a zone entry or a summoned pet. Only
  misses use it.
- A charmed pet's heals count as yours while `Context.Pet` names it, as before.
- A summoned pet that stays across a camp is unknown until it speaks to you again. Its hits before that aren't
  yours, which errs on the safe side.

## Reviews
- architect: (11-26) "Welcome to EverQuest Legends!" is a login only (89 in the real log, each after "Channels:", none on
  any of the 2,131 zone entries); a pet that survives a camp is forgotten until it speaks (14 of 89 logins had its hits
  first, one kill in all). The tracker's bump is needed: the pet set decides `MobSlain.ByYou`, and the fixture's hash
  moved. New tests fail on main. CharmTests' third case restored to prove "a remembered name that hits you is
  forgotten" (the changed assertion had made it pass by Labtik's replace). Must fix: with 2-3 pets from Kunark (12-08),
  a new pet replacing the last drops a live one (`LineParser` PetIdentified, `_pets.Clear()`). Should fix: a charmed
  pet's heals were no longer yours. Lead fixed both: pets are added, not replaced, and the heal path matches `Context.Pet`
  again; tracker hash reset at version 22 (unreleased).
- designer: not needed, nothing drawn changed (the meter's layout and wording are as they were)

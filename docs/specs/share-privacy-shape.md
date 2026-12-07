# What sharing sends is checked by its shape

**Why:** Names, chat and clock times stay on this PC (site/privacy.html). Until now one test guarded that:
`ShareTests` serialised one made-up payload and checked its text lacked "Venun", "pulling", "skeleton" and "12:0". A new
field holding a DateTime, a pet's name or a line of chat passed it whenever that fixture didn't contain those exact
strings (foundation review 12-03, io-data-8). Nothing players see changes; this keeps it that way.
**Players:** everyone who shares, and everyone who sends usage counts.

## Done when
- [x] No type sharing or usage sends (`SharePayload`, `ShareUpload`, `UsagePayload` and everything they hold) has a
  DateTime, DateTimeOffset, TimeSpan, DateOnly or TimeOnly member, however wrapped - `SharePrivacyShapeTests.NothingSentHoldsAClockTypeOrUnlistedText`
  (seen failing with a `DateTime? Started` added to `SharedStretch`)
- [x] Every text member, dictionary keys included, is on a list with why it can't hold a name, chat or a clock time; a new
  one fails until it's listed, and a listed one no longer sent fails too - same test (seen failing with a `string? Note` added to `SharedStretch`)
- [x] Members typed `object` are listed with what goes in them (`ShareUnit.Derived`); a number named like a time
  (â€¦Time, â€¦At, Started, Epoch, â€¦) fails unless listed with why it isn't one; a leaf type the check doesn't know (Guid, char)
  fails; non-public `[JsonInclude]` members are walked - same test
- [x] What a relevel really puts in `Derived` holds no text or clock type, and every compact row of a real log is numbers
  or null - `WhatGoesInDerivedAndInTheRowsIsOnlyNumbers`
- [x] The walk finds a clock type, a time-named number, an unknown type or text nested in a nullable, a list, an array,
  a dictionary's key or value, or a private `[JsonInclude]`, and skips `[JsonIgnore]` - `TheWalkFindsAClockTimeAndANameWhereverTheyHide`
- [x] Both scrubbed real logs in Fixtures/ (the character, the groupmate, every pet that spoke) share none of those names
  and no time of day, in the payload, every unit's unzipped facts or the upload - `ARealLogsNamesAndClockTimesNeverLeave`
  (seen failing with the pet's name put in `ByAbility`'s "pet melee" key: Kibarer, Garn, Konarn and the rest)

## Not covered
`ShareClient`'s small request bodies (register: public key, app version, enrollment and link codes; withdraw: the
character code and unit ids; link: the salt; claim: a code) and `UsageClient.ForgetAsync` (the usage id) are anonymous
types outside these roots: keys and salted codes only (architect, 12-03). Feedback is typed by the player and isn't sharing.
The fixtures have no reincarnation, relevel or open-world stretch below the cap: those are covered by the type walk,
`WhatGoesInDerivedAndInTheRowsIsOnlyNumbers` and ShareTests' made-up log.

## Readers
None: nothing shown or computed changes. The tests read the payload `ShareBuilder.Build`, `ShareUnits.From`/`Batches`
and `ShareClient.Json` produce, the same calls the app's upload makes.

## Edge cases
- **Something leaving the PC:** the whole point. Names come from the fixture itself (each "X told you, 'Attacking"
  speaker), so a future fixture's pets are checked untold. Clock times are any `d:dd` in the JSON.
- **Old versions in the field:** fields are added, never given a new meaning; a new one now carries its reason in the list.
- **A state the app never builds:** the real-log check runs the engine over the real fixtures, not a hand-made payload.

## Reviews
- architect: (Sonnet) no must fix, no leak; every reason in the list traced to the code that fills it. Three should fix,
  all done by the lead: `Derived` and the compact rows checked by what's really put in them; time-named numbers, unknown
  leaf types and private `[JsonInclude]` members caught by the walk; "Not covered" above names ShareClient's small bodies.
  Its idea of asserting the cap fixture has a stretch was wrong (stretches are below the cap only), so that one is left to ShareTests.

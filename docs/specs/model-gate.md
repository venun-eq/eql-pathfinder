# Model gate

**Why:** Home, Ask and the overlay drifted apart because each summed, counted and thresholded page data itself.
The engine side is closed by `internal` types; the page scripts and the overlay's C# had no guard (engineering rule 14,
docs/model.md "The gate").
**Players:** nothing players see.

## Done when
- [x] `tools/modelcheck.mjs` scans `web/js` and the overlay and meter C#, and fails on a site (`.reduce`, `.filter().length`, `Date.now()`, max/min over rows, a threshold literal; in C# LINQ, `Rates.Early/MinKills`, `is > N`) not on `tools/modelcheck.allow`. Proof: check.ps1's "model gate" slips (a new sum, count, clock, threshold, max, overlay LINQ pass, Rates use) each fail naming the site.
- [x] A listed site that no longer exists fails (the list only shrinks). Proof: the stale-line slip.
- [x] It fails closed: an unreadable line, a folder with no scripts. Proof: the unclosed-string and empty-folder slips.
- [x] Layout is allowed: a `// layout` line and a line setting a position pass. Proof: the layout sample.
- [x] The allow-list is seeded from main's real sites (111) with a reason each, and the named sites are on it.
- [x] docs/model.md, engineering rule 14 and the review checklist, code-map and pipeline point at it; queue row 6 gone.

## Edge cases
- Templates over many lines, `${}` holes and regex literals holding quotes are stripped by a small state machine; one it can't follow fails the line.
- Two alike sites need two list lines (one entry covers one site); a site's list text drifts when the line is edited, which forces the list to be updated.
- Comments, `///` docs and blank lines are never sites; `Math.Max` in C# is not a LINQ site.

## Where
`tools/modelcheck.mjs`, `tools/modelcheck.allow`, `tools/check.ps1` (step "model gate"); docs only otherwise. No `src/` change, so no release note.

## Reviews
- architect: must fix (1) `scan` tests LAYOUT on the raw line, strings included, so any line with `style=`/`px`/`width` in its markup is exempt: 9 real sites hide today (loot.js's Total `live.reduce`, roster.js's race count, share.js's `Date.now`, race.js's `x.d < 4`); test it on the stripped `code` and seed those 9. (2) Fails open: a template unclosed at the end of a file, or one whose line starts with `//` or `*` (skipped before `stripJs` sees it), blanks the rest of the file and passes (probed: exit 0 with a `reduce` after it); fail when `st.mode`/`st.depth` aren't back to code at the end of the file, skip comment lines only in code mode, and add that slip. Should fix: the threshold rule misses a comparison after `)` or with the number on the left (campaign.js `Math.abs(d.xp) < 0.005 ? "same XP"`, the old fmtDelta "even" kind; home.js `Math.abs(pb.f - 1) > 0.001`), and the C# has none (MeterWindow `PctBrush`'s `p >= 0.9 … 0.75`, OverlayWindow `m < 600`); `--print` writes the kind where the why goes, so a refresh after now-answer is done by hand from the NEW/GONE lines: have it keep each matched line's why and write `TODO` (which fails) for new ones, so `--print > tools/modelcheck.allow` is the one step; `// layout` matches anywhere in the line, strings included, and needs no list line: match it at the end of the code only. Known and fine as gaps: game numbers, `2 ** t` arithmetic, `.sort` ranking. Sound: the slips each fail on their own rule and name it, the stale-line and empty-folder slips, the list's prefix matching (survives moves and reindents, an edit in the first 80 characters forces an update), one entry per site, 111 as a ratchet (its whys are mostly five generic phrases, so it's an inventory rather than a to-do). Fixed: layout test on stripped code (9 sites now listed), fail-closed on open templates, comparison rules for JS after ) and left-hand numbers and for C#, --print keeps reasons, // layout only at line end.
- designer: not needed, a check script only; nothing players see changes.

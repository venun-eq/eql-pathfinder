namespace EqlPathfinder.Engine.Tracking;

/// <summary>
/// What an expansion changes, from its day (docs/engineering.md rule 13, docs/specs/kunark-cap.md). <paramref name="From"/> is a
/// day on the player's own clock, no time zone: compared with a log line's time, a unit's <c>Day</c> and the service's local "now".
/// </summary>
/// <param name="Zones">Zones that exist only with the expansion, by the game's zone name (rule 13: null until known); a kill or ding in one proves it is owned. Read from stored rows, so filling it in needs no version raise.</param>
/// <param name="TokenPlaces">The 8 crawls the reincarnation token lists, by the game's zone name (rule 13: swapped with the expansion; null until known, and then the token's fit routes to none). Read only when a route is drawn, so filling one in needs no version raise.</param>
public sealed record Expansion(string Name, DateTime From, int LevelCap, IReadOnlyList<string>? TokenPlaces = null, IReadOnlyList<string>? Zones = null)
{
    /// <summary>What the player's answer made of this entry (<see cref="Ownership.ListFor"/>); the shipped list is all assumed.</summary>
    public Owning Owning { get; init; }
}

/// <summary>Every expansion in order. It ships in the release: no setting, nothing fetched. Moving a day or adding an entry raises <c>EngineState.CurrentVersion</c>.</summary>
public static class Expansions
{
    public static readonly IReadOnlyList<Expansion> All =
    [
        new("Classic", DateTime.MinValue, 50, ["Kedge Keep", "Permafrost Keep", "The Ruins of Old Guk", "The Ruins of Old Paineel", "Plane of Fear", "Plane of Hate", "Plane of Sky", "Nagafen's Lair"]),
        // Kunark's 8 (the user, 11-29), as Resources\ZoneNames.txt names them: "Sebilis" is the old ruins, not New Sebilis Expedition; Charasis is Howling Stones.
        new("Kunark", new DateTime(2026, 12, 8), 55, ["Chardok", "Karnor's Castle", "The Ruins of Sebilis", "Howling Stones", "Kaesora", "The City of Mist", "The Mines of Nurga", "The Temple of Droga"]),
    ];

    /// <summary>
    /// The cap on the day of <paramref name="t"/>; when <paramref name="level"/> is above it, the cap of the first later entry that holds
    /// the level (a ding past the cap means the next cap has come). A level past every listed cap keeps the day's cap.
    /// </summary>
    public static int CapOn(IReadOnlyList<Expansion> list, DateTime t, int? level = null)
    {
        int cap = list.Count == 0 ? 50 : list[0].LevelCap;
        int at = 0;
        for (int i = 0; i < list.Count; i++) if (list[i].From <= t) { cap = list[i].LevelCap; at = i; }
        if (level is { } l && l > cap)
            for (int i = at + 1; i < list.Count; i++) if (l <= list[i].LevelCap) return list[i].LevelCap;
        return cap;
    }

    /// <summary>The highest cap in the list: for sizing arrays only.</summary>
    public static int MaxCap(IReadOnlyList<Expansion> list) => list.Count == 0 ? 50 : list.Max(e => e.LevelCap);
}

/// <summary>Whether the player owns an expansion past the first (docs/specs/kunark-owned-answer.md). Assumed until a choice or the log says otherwise.</summary>
public enum Owning { Assumed, Owned, NotOwned }

/// <summary>One expansion's answer: <see cref="Owning.Owned"/> from <paramref name="From"/>, <see cref="Owning.NotOwned"/>, or assumed.</summary>
public sealed record ExpansionAnswer(string Expansion, Owning Owning, DateTime? From = null);


/// <summary>What the player chose for one expansion, as settings.json keeps it: words and a day, never "assumed". <paramref name="From"/> goes only with <paramref name="Owned"/>; none is the launch.</summary>
public sealed record OwnedChoice(bool Owned, DateTime? From = null);

/// <summary>The player's answer for each expansion past the first, and the list of caps it makes (docs/specs/kunark-owned-answer.md).</summary>
public static class Ownership
{
    /// <summary>Each expansion past the first: proof in any log, then the choice, then a hint, then assumed. Proof against "not owned" is owned from its day; against "owned from" the earlier day.</summary>
    public static IReadOnlyList<ExpansionAnswer> Of(IReadOnlyList<Expansion> shipped, IEnumerable<OwnershipEvidence> evidence, IReadOnlyList<ExpansionAnswer>? choice)
    {
        var all = evidence.ToList();
        var answers = new List<ExpansionAnswer>();
        foreach (var e in shipped.Skip(1))
        {
            var chosen = choice?.FirstOrDefault(c => c.Expansion == e.Name && c.Owning != Owning.Assumed);
            // No day before the launch: before it the cap is the old one for everyone, whatever the answer.
            DateTime? chosenDay = chosen is { Owning: Owning.Owned } ? Max(chosen.From ?? e.From, e.From) : null;
            var proofs = all.Where(x => x.Expansion == e.Name && x.Proof).ToList();
            if (proofs.Count > 0)
            {
                // From the day of the proof, as Key writes it: an earlier ding that day turning up later changes nothing.
                var day = proofs.Min(x => x.Day).Date;
                if (day < e.From) day = e.From;
                if (chosenDay is { } c && c < day) day = c;
                // Proof alone is owned from the launch, as assumed reads: a buyer's play keeps its reading. A log that showed it not owned
                // first (a silent run on any character) is owned from the proof's day: the play before it was a full bar at the old cap (the user, 11-30).
                bool silenced = proofs.Any(x => x.AfterSilence) || all.Any(x => x.Expansion == e.Name && !x.Proof);
                answers.Add(new(e.Name, Owning.Owned, chosen == null && !silenced ? e.From : day));
            }
            else if (chosen != null) answers.Add(chosen.Owning == Owning.Owned ? chosen with { From = chosenDay } : chosen with { From = null });
            else if (all.Any(x => x.Expansion == e.Name)) answers.Add(new(e.Name, Owning.NotOwned));
            else answers.Add(new(e.Name, Owning.Assumed));
        }
        return answers;
    }

    /// <summary>The settings' choice as answers (an expansion with no entry has no choice).</summary>
    public static IReadOnlyList<ExpansionAnswer> ChoiceOf(IReadOnlyDictionary<string, OwnedChoice>? saved) =>
        saved == null ? [] : saved.Select(kv => new ExpansionAnswer(kv.Key, kv.Value.Owned ? Owning.Owned : Owning.NotOwned, kv.Value.Owned ? kv.Value.From : null)).ToList();

    /// <summary>The choice in the words Settings shows: "owned", "notOwned", or "unsure" (no entry: the log decides).</summary>
    public static string Word(IReadOnlyDictionary<string, OwnedChoice>? saved, string expansion) =>
        saved != null && saved.TryGetValue(expansion, out var c) ? (c.Owned ? "owned" : "notOwned") : "unsure";

    /// <summary>A copy of the saved choices with one word applied; "unsure" removes the entry. Null for any other word: nothing changes. The saved copy is never edited (the tracker thread may be reading it).</summary>
    public static Dictionary<string, OwnedChoice>? Choose(IReadOnlyDictionary<string, OwnedChoice>? saved, string expansion, string word)
    {
        if (word is not ("owned" or "notOwned" or "unsure")) return null;
        var copy = saved == null ? new Dictionary<string, OwnedChoice>() : new Dictionary<string, OwnedChoice>(saved);
        if (word == "unsure") copy.Remove(expansion);
        else copy[expansion] = new OwnedChoice(word == "owned");
        return copy;
    }

    /// <summary>The player's list of caps: owned from a day after the launch, that day; not owned, never (the cap is still named); assumed, the launch.</summary>
    public static IReadOnlyList<Expansion> ListFor(IReadOnlyList<Expansion> shipped, IReadOnlyList<ExpansionAnswer> answers) =>
        shipped.Select((e, i) => i == 0 || answers.FirstOrDefault(a => a.Expansion == e.Name) is not { } a ? e : a.Owning switch
        {
            Owning.NotOwned => e with { From = DateTime.MaxValue, Owning = Owning.NotOwned },
            Owning.Owned => e with { From = Max(a.From ?? e.From, e.From), Owning = Owning.Owned },
            _ => e,
        }).ToList();

    static DateTime Max(DateTime a, DateTime b) => a > b ? a : b;

    /// <summary>
    /// A character's proof, from its level records: a ding past the cap before an expansion's, the first one's day. From lines alone,
    /// never from the list, so the same logs give the same proof under any list.
    /// </summary>
    public static IReadOnlyList<OwnershipEvidence> EvidenceIn(IEnumerable<LevelRecord> levels, IReadOnlyList<Expansion> shipped)
    {
        var dings = levels.Where(l => l.Kind == "ding" && l.Level != null).ToList();
        var found = new List<OwnershipEvidence>();
        for (int i = 1; i < shipped.Count; i++)
        {
            var first = dings.Where(l => l.Level > shipped[i - 1].LevelCap).OrderBy(l => l.Time).FirstOrDefault();
            if (first != null) found.Add(new(shipped[i].Name, true, first.Time));
        }
        return found;
    }

    /// <summary>The list for the PC: every character's dings, then the saved choice. The one call the app makes.</summary>
    public static IReadOnlyList<Expansion> ListNow(IReadOnlyList<Expansion> shipped, IEnumerable<LevelRecord> dings, IReadOnlyDictionary<string, OwnedChoice>? saved, IEnumerable<OwnershipEvidence>? fromKills = null) =>
        ListFor(shipped, Of(shipped, EvidenceIn(dings, shipped).Concat(fromKills ?? []), ChoiceOf(saved)));

    /// <summary>A list as the checkpoint keeps it (<c>0001-01-01=50,2026-12-08=55</c>): the days and caps stored visits were read with. Names and token places stay out.</summary>
    public static string Key(IReadOnlyList<Expansion> list) =>
        string.Join(",", list.Select(e => e.From.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) + "=" + e.LevelCap));
}

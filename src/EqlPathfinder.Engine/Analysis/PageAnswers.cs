using System.Globalization;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>Visits' six tiles over the visits the page shows (docs/specs/page-answers.md): the page posts their ids and draws this.</summary>
public sealed record CrawlTilesAnswer(int Visits, double ActiveHours, double Levels, double? T5PerHour, double T5, double HighTierT5);

public static class CrawlTiles
{
    /// <summary>The tiles over <paramref name="shown"/>. The rate is over the visits that have one (the engine's null says which): none, no rate.</summary>
    public static CrawlTilesAnswer Of(IEnumerable<VisitStats> shown)
    {
        var rows = shown.ToList();
        var rated = rows.Where(v => v.T5PerHour != null).ToList();
        double ratedMinutes = rated.Sum(v => v.ActiveMinutes);
        double? rate = rated.Count > 0 && ratedMinutes > 0 ? rated.Sum(v => v.T5) * 60 / ratedMinutes : null;
        if (rate is { } r && !double.IsFinite(r)) rate = null;
        return new CrawlTilesAnswer(rows.Count, rows.Sum(v => v.ActiveMinutes) / 60, rows.Sum(v => v.KillLevels + v.RewardLevels), rate,
            rows.Sum(v => v.T5), rows.Sum(v => v.HighTierT5));
    }
}

/// <summary>What Loot is narrowed to: <see cref="Time"/> "all", "30d", "7d" or "24h" (from the engine's clock), a place as <see cref="PathfinderStore.LootRow.Place"/> writes it, and <see cref="Source"/> "all", "chest" or "kill".</summary>
public sealed record LootFilter(string Time = "all", string? Zone = null, string Source = "all")
{
    public DateTime? SinceAt(DateTime now) => Time switch
    {
        "30d" => now.AddHours(-720),
        "7d" => now.AddHours(-168),
        "24h" => now.AddHours(-24),
        _ => null,
    };
}

/// <summary>One tier of Loot's table. <see cref="T5"/> is its motes and fragments at the fragment value; the item counts are those found inside instances.</summary>
public sealed record LootTier(int Tier, string Name, double Value, int Motes, int Fragments, int ChestMotes, int ChestFragments, int KillItems, int ChestItems, double T5, double MoteT5, double FragmentT5);

public sealed record LootPlace(string Place, double T5);

/// <summary>Loot's tiles, tier table and places for one filter. <see cref="Since"/> is where its time window starts (the page keeps its lists to it).</summary>
public sealed record LootTilesAnswer(IReadOnlyList<LootTier> Tiers, int Kills, int Crawls, int Items, double Total, int Fragments, double FragmentT5,
    double HighT5, double ChestT5, double RatedHours, double RatedT5, DateTime? Since, IReadOnlyList<LootPlace> Places);

public static class LootTiles
{
    private static string ZoneOf(VisitStats v) => (v.BaseZone.StartsWith("The ") ? v.BaseZone[4..] : v.BaseZone) + (v.Difficulty is { } d ? $" D{d}" : "");

    public static LootTilesAnswer Of(IReadOnlyList<PathfinderStore.LootRow> rows, IReadOnlyList<VisitStats> visits, double fragmentValue, LootFilter filter, DateTime now)
    {
        var since = filter.SinceAt(now);
        bool KeepRow(PathfinderStore.LootRow x) => (since == null || x.Time >= since) && (string.IsNullOrEmpty(filter.Zone) || x.Place == filter.Zone)
            && (filter.Source == "all" || (filter.Source == "chest") == x.Chest);
        var tiers = Enum.GetValues<MoteTier>().Where(t => (int)t >= 1).ToDictionary(t => t, _ => new int[7]);   // motes, fragments, chest motes, chest fragments, kill items, chest items
        foreach (var x in rows.Where(KeepRow))
        {
            var t = tiers[x.Tier];
            bool frag = x.Kind == LootKind.Fragment;
            t[frag ? 1 : 0] += x.Count;
            if (x.Chest) { t[frag ? 3 : 2] += x.Count; if (x.InInstance) t[5] += x.Count; }
            else if (x.InInstance) t[4] += x.Count;
        }
        var list = tiers.Select(kv => new LootTier((int)kv.Key, kv.Key.ToString(), MoteTiers.T5Value(kv.Key), kv.Value[0], kv.Value[1], kv.Value[2], kv.Value[3], kv.Value[4], kv.Value[5],
            (kv.Value[0] + kv.Value[1] * fragmentValue) * MoteTiers.T5Value(kv.Key), kv.Value[0] * MoteTiers.T5Value(kv.Key), kv.Value[1] * fragmentValue * MoteTiers.T5Value(kv.Key))).OrderBy(t => t.Tier).ToList();
        var kept = visits.Where(v => (since == null || v.Start >= since) && (string.IsNullOrEmpty(filter.Zone) || ZoneOf(v) == filter.Zone)).ToList();
        var rated = kept.Where(v => v.T5PerHour != null).ToList();
        var places = rows.Where(x => !string.IsNullOrEmpty(x.Place)).GroupBy(x => x.Place!)
            .Select(g => new LootPlace(g.Key, g.Sum(x => Valuation.T5(x.Tier, x.Count, x.Kind == LootKind.Fragment, fragmentValue))))
            .OrderByDescending(p => p.T5).ToList();
        return new LootTilesAnswer(list, kept.Sum(v => v.Kills), kept.Count(v => v.Completed), list.Sum(t => t.Motes + t.Fragments), list.Sum(t => t.T5),
            list.Sum(t => t.Fragments), list.Sum(t => t.Fragments * fragmentValue * t.Value),
            list.Where(t => MoteTiers.IsHighTier((MoteTier)t.Tier)).Sum(t => t.T5), list.Sum(t => (t.ChestMotes + t.ChestFragments * fragmentValue) * t.Value),
            rated.Sum(v => v.ActiveMinutes) / 60, rated.Sum(v => v.T5), since, places);
    }
}

/// <summary>The overlay's drop banner, in words.</summary>
public sealed record DropBannerAnswer(string Title, string Detail);

public static class DropBanner
{
    private static readonly CultureInfo CI = CultureInfo.InvariantCulture;

    private static string Name(HighTierDrop x) => $"{(x.Kind == LootKind.Fragment ? "Fragment" : "Mote")} of {x.Tier} Potential" + (x.Count > 1 ? $" ×{x.Count}" : "");

    private static double T5(HighTierDrop x, double fragmentValue) => x.BaseT5 * (x.Kind == LootKind.Fragment ? fragmentValue : 1);

    /// <summary>The banner for the drops showing together, best first: one is named, several are counted and summed.</summary>
    public static DropBannerAnswer Of(IReadOnlyList<HighTierDrop> drops, double fragmentValue)
    {
        var all = drops.OrderByDescending(d => T5(d, fragmentValue)).ToList();
        if (all.Count == 0) return new DropBannerAnswer("", "");
        if (all.Count == 1) return new DropBannerAnswer("★ " + Name(all[0]), $"{T5(all[0], fragmentValue).ToString("0.#", CI)} Major-eq · {all[0].Source}");
        return new DropBannerAnswer($"★ {all.Count} drops above Major · {all.Sum(d => T5(d, fragmentValue)).ToString("0.#", CI)} Major-eq",
            string.Join("\n", all.Select(d => $"{Name(d)} · {T5(d, fragmentValue).ToString("0.#", CI)} Major-eq · {d.Source}")));
    }

    /// <summary>The drops from the crawl that began at <paramref name="crawlStart"/> on.</summary>
    public static List<HighTierDrop> InCrawl(IEnumerable<HighTierDrop> drops, DateTime crawlStart) => drops.Where(d => d.Time >= crawlStart).ToList();
}

using System.Globalization;
using System.Text.Json;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;
using Microsoft.Data.Sqlite;
using Xunit.Abstractions;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// crawl-matrix, the match check (docs/specs/crawl-matrix.md, "Match commands"): the engine's ranges against tools/crawl-ranges.mjs on one copy
/// of a database, stretch for stretch. Needs EQL_RANGES_DB (a copy, opened read-only: nothing is written to it) and, for a copy holding
/// several characters, EQL_RANGES_CHARACTER; without them it passes at once. EQL_RANGES_OUT names a folder for the lines it prints (detail.txt,
/// matrix.txt, fallback.txt), which the script's output is compared with. The script's way of working a crawl's XP, rank and start lives only here,
/// as the oracle for <see cref="CrawlMatrix.For"/> (pass 1); pass 2 asks the same stretches with <see cref="CrawlFacts.Of"/>, the engine's own builder.
/// The output names no characters and no clock times.
/// </summary>
public class CrawlMatrixMatchesScript(ITestOutputHelper output)
{
    private static readonly Dictionary<string, string> Full = new()
    {
        ["WAR"] = "Warrior",
        ["CLR"] = "Cleric",
        ["PAL"] = "Paladin",
        ["RNG"] = "Ranger",
        ["SHD"] = "Shadow Knight",
        ["DRU"] = "Druid",
        ["MNK"] = "Monk",
        ["BRD"] = "Bard",
        ["ROG"] = "Rogue",
        ["SHM"] = "Shaman",
        ["NEC"] = "Necromancer",
        ["WIZ"] = "Wizard",
        ["MAG"] = "Magician",
        ["ENC"] = "Enchanter",
        ["BST"] = "Beastlord",
        ["BER"] = "Berserker",
    };

    private static string S(DateTime t) => t.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture);
    private static int Cmp(string a, string b) => string.CompareOrdinal(a, b);
    private static int Round(double x) => (int)Math.Floor(x + 0.5);
    private static string Js(double x) => Math.Round(x, 2, MidpointRounding.AwayFromZero).ToString("0.##", CultureInfo.InvariantCulture);

    private sealed record Run(Visit V, string T, string Place, int D, string Trio, bool Fin, int Lv, int End, double Min, int Rank, double Raw);
    private sealed class Stretch { public string Place = ""; public int D; public string Trio = ""; public List<Run> Runs = []; }

    [Fact]
    public void TheEnginesRangesMatchTheScriptsStretchForStretch()
    {
        if (Environment.GetEnvironmentVariable("EQL_RANGES_DB") is not { Length: > 0 } path) return;
        var outDir = Environment.GetEnvironmentVariable("EQL_RANGES_OUT");
        using var db = new SqliteConnection($"Data Source={path};Mode=ReadOnly;Pooling=False");
        db.Open();
        List<object?[]> Q(string sql, string c)
        {
            using var cmd = db.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("$c", c);
            using var r = cmd.ExecuteReader();
            var rows = new List<object?[]>();
            while (r.Read()) { var row = new object?[r.FieldCount]; r.GetValues(row!); rows.Add(row.Select(x => x is DBNull ? null : x).ToArray()); }
            return rows;
        }
        string character = Environment.GetEnvironmentVariable("EQL_RANGES_CHARACTER") is { Length: > 0 } ch ? ch
            : (string)Q("select distinct character from visits where $c = $c", "")[0][0]!;
        Assert.True(Q("select distinct character from visits where character = $c", character).Count == 1, "no such character in the copy");

        var reincs = Q("select time, detail from levels where kind = 'reincarnate-class' and character = $c", character).Select(r => ((string)r[0]!, (string)r[1]!)).ToList();
        int RankOf(string trio, string t) => trio.Split('/').Select(c => reincs.Count(r => r.Item2 == Full.GetValueOrDefault(c) && Cmp(r.Item1, t) <= 0)).DefaultIfEmpty(0).Max();
        var partyShare = Q("select visit_id, avg(party) from kills where character = $c group by visit_id", character).ToDictionary(r => (string)r[0]!, r => Convert.ToDouble(r[1]));
        var all = Q("select json from visits where character = $c order by start", character).Select(r => JsonSerializer.Deserialize<Visit>((string)r[0]!)!).ToList();
        var dings = Q("select time, level, detail from levels where kind = 'ding' and character = $c", character).Select(r => (T: (string)r[0]!, L: Convert.ToInt32(r[1]), Trio: (string?)r[2])).ToList();
        var killRows = Q("select k.time, k.level, k.pct, v.trio from kills k join visits v on v.id = k.visit_id and v.character = k.character where k.character = $c and k.xp_unknown = 0", character)
            .Select(r => (T: (string)r[0]!, L: r[1] is null ? -1 : Convert.ToInt32(r[1]), Pct: Convert.ToDouble(r[2]), Trio: (string?)r[3])).ToList();
        var rewardRows = all.SelectMany(v => v.Rewards.Select(r => (R: r, T: S(r.Time), v.Trio))).ToList();
        bool Grouped(Visit v) => partyShare.GetValueOrDefault(v.Id) > 0.5;   // the script's own: over half

        // A crawl's raw XP the script's way: kills by level, plus the chest as measured, else a fifth of the kills'.
        double Raw(Visit v, double m)
        {
            double kill = v.KillPercentByLevel.Sum(kv => kv.Value / 100 * XpBars.Bar(kv.Key) * m), chest = 0;
            bool measured = v.Rewards.Count > 0;
            foreach (var r in v.Rewards)
            {
                if (v.RewardSizing || r.Sizing || r.Estimated || !(r.Share > 0)) { measured = false; continue; }
                double fill = Math.Min(r.Share, Math.Max(0, 100 - (r.BarStart ?? 0))), lv = r.Level ?? 0;
                chest += fill / 100 * XpBars.Bar((int)lv) * m + Math.Max(0, r.Share - fill) / 100 * XpBars.Bar(Math.Min(50, (int)lv + 1)) * m;
            }
            if (!measured) chest = v.Completed ? 0.2 * kill : 0;
            return kill + chest;
        }

        var crawls = all.Where(v => !v.OpenWorld && v.Difficulty != null && !string.IsNullOrEmpty(v.Trio) && v.LevelStart is < 50 && !Grouped(v))
            .Select(v =>
            {
                string t = S(v.Start); int rank = RankOf(v.Trio!, t); return new Run(v, t, v.BaseZone, v.Difficulty!.Value, v.Trio!, v.Completed, v.LevelStart!.Value,
                v.LevelEnd ?? -1, v.ActiveSeconds / 60, rank, Raw(v, Planner.XpMultiplier(rank)));
            }).ToDictionary(r => r.V);

        var stretches = new List<Stretch>();
        Stretch? cur = null;
        foreach (var v in all)
        {
            if (!crawls.TryGetValue(v, out var c)) { if (v.Kills > 0 || v.ActiveSeconds >= 180) cur = null; continue; }
            if (cur == null || cur.Place != c.Place || cur.D != c.D || cur.Trio != c.Trio) stretches.Add(cur = new Stretch { Place = c.Place, D = c.D, Trio = c.Trio });
            cur.Runs.Add(c);
        }

        double? StartFromDing(Visit v)
        {
            int L = v.LevelStart!.Value;
            string start = S(v.Start);
            var ds = dings.Where(x => x.Trio == v.Trio && x.L == L && Cmp(x.T, start) <= 0).Select(x => x.T).OrderBy(x => x, StringComparer.Ordinal).ToList();
            if (ds.Count == 0) return null;
            string d = ds[^1];
            double f = killRows.Where(k => k.Trio == v.Trio && k.L == L && Cmp(k.T, d) >= 0 && Cmp(k.T, start) < 0).Sum(k => k.Pct);
            foreach (var (r, t, trio) in rewardRows)
            {
                if (trio != v.Trio || Cmp(t, d) < 0 || Cmp(t, start) >= 0 || r.Sizing || !(r.Share > 0)) continue;
                if (r.Level == L) f += Math.Min(r.Share, 100 - (r.BarStart ?? 0));
                else if (r.Level == L - 1) f += Math.Max(0, r.Share - (100 - (r.BarStart ?? 0)));
            }
            return f < 100 ? L + f / 100 : null;
        }
        double? StartOwn(Visit v)
        {
            var r = v.Rewards.FirstOrDefault();
            if (r != null && r.Level == v.LevelStart && !r.Sizing)
                return v.LevelStart + Math.Max(0, (r.BarStart ?? 0) - r.KillPercentByLevel.GetValueOrDefault(r.Level!.Value)) / 100;
            if (v.LevelEnd > v.LevelStart) return v.LevelStart + Math.Max(0, 100 - v.KillPercentByLevel.GetValueOrDefault(v.LevelStart!.Value)) / 100;
            return null;
        }

        var allRuns = crawls.Values.ToList();
        CrawlFact Fact(Run r) => new(r.Place, r.D, r.Lv, r.End, r.Fin, false, r.Raw, r.Min, r.Trio, r.V.Start);
        var detail = new List<string>();
        var matrix = new List<string>();
        var rows = new List<(Stretch S, Run First, double Pos, int Target, int Took, int Minutes, CrawlCount? N, IReadOnlyList<CrawlFact> Before)>();
        foreach (var s in stretches)
        {
            if (!s.Runs.Any(r => r.Fin)) continue;
            var first = s.Runs[0];
            int target = s.Runs[^1].End;
            if (target <= first.Lv) continue;
            if ((StartFromDing(first.V) ?? StartOwn(first.V)) is not { } pos) continue;
            int k = s.Runs.FindIndex(r => r.End >= target);
            var upTo = s.Runs.Take(k + 1).ToList();
            int took = upTo.Count(r => r.Fin);
            string head = $"{rows.Count} {s.Place} D{s.D} {s.Trio} rank {first.Rank} {Js(pos)}->{target} took {took}{(upTo.Count - took > 0 ? $"+{upTo.Count - took} unfinished" : "")} {Round(upTo.Sum(r => r.Min))} min";
            var before = allRuns.Where(r => Cmp(r.T, first.T) < 0).Select(Fact).ToList();
            var n = CrawlMatrix.Of(before).For(new CrawlAsk(s.Place, s.D, pos, target, 50, _ => first.Rank));
            bool here = n is { Source: CrawlSource.Here };
            detail.Add(head + (here ? $" | earlier {n!.Crawls}: {n.Low}-{n.High} runs{(took >= n.Low && took <= n.High ? "" : " MISS")}, {n.MinutesLow}-{n.MinutesHigh} min" : " | no range"));
            matrix.Add(head + (here && n!.Check is { } c ? $" | earlier {n.Crawls}: {c.Low}-{c.High} runs{(took >= c.Low && took <= c.High ? "" : " MISS")}, {c.MinutesLow}-{c.MinutesHigh} min" : " | no range"));
            rows.Add((s, first, pos, target, took, Round(upTo.Sum(r => r.Min)), n, before));
        }

        // The fallback: what the script's --fallback summary counts for stretches with no range of their own.
        var none = rows.Where(r => r.N is not { Source: CrawlSource.Here }).ToList();
        string Tally(string name, Func<CrawlCount, bool> pick)
        {
            var got = none.Where(r => r.N != null && pick(r.N)).ToList();
            return $"{name}: ranged {got.Count}/{none.Count}, hit {got.Count(r => r.Took >= r.N!.Low && r.Took <= r.N.High)}";
        }
        var summary = new List<string>
        {
            $"stretches {rows.Count}; with a range of their own {rows.Count - none.Count}, hit {rows.Count(r => r.N is { Source: CrawlSource.Here } n && r.Took >= n.Low && r.Took <= n.High)}",
            Tally("other difficulty", n => n.Source == CrawlSource.OtherDifficulty),
            Tally("one run here", n => n is { Source: CrawlSource.OneRun, TimeMayBeOff: false }),
            Tally("one run elsewhere (the script has none)", n => n is { Source: CrawlSource.OneRun, TimeMayBeOff: true }),
        };

        // Pass 2: the same stretches asked with the engine's own builder (read through the same read-only connection).
        var cpJson = Q("select value from meta where key = 'checkpoint:' || $c", character).FirstOrDefault()?[0] as string;
        if (cpJson != null && JsonSerializer.Deserialize<Checkpoint>(cpJson) is { } cp)
        {
            var opts = new TrackerOptions();
            var partyKills = Q("select visit_id, count(*), sum(party) from kills where character = $c and visit_id is not null group by visit_id", character)
                .ToDictionary(r => (string)r[0]!, r => (Convert.ToInt32(r[1]), r[2] is null ? 0 : Convert.ToInt32(r[2])));
            var pf = PlayFacts.From(all, cp.State, party: partyKills, forPages: true);
            var built = CrawlFacts.Of(pf, opts);
            var builtAt = built.ToLookup(f => (f.Place, f.Start));
            int ranged = 0, hit = 0, moved = 0, rankDiffs = 0, gone = 0;
            var names = new List<string>();
            foreach (var r in rows)
            {
                if (pf.RankAt(r.First.Trio, r.First.V.Start) != r.First.Rank) rankDiffs++;
                var n2 = CrawlMatrix.Of(built.Where(f => f.Start < r.First.V.Start)).For(new CrawlAsk(r.S.Place, r.S.D, r.Pos, r.Target, 50, pf.RankByLevel(r.First.Trio, r.First.V.Start, opts)));
                bool had = r.N is { Source: CrawlSource.Here };
                bool has = n2 is { Source: CrawlSource.Here };
                if (has) { ranged++; if (r.Took >= n2!.Low && r.Took <= n2.High) hit++; }
                if (had && has ? (n2!.Low, n2.High) != (r.N!.Low, r.N.High) : had != has)
                {
                    moved++;
                    // Which input differed, crawl by crawl, among the crawls at this place before the stretch.
                    var causes = new SortedSet<string>();
                    bool Near(CrawlFact f) => f.Place == r.S.Place && f.Difficulty == r.S.D && f.Finished && Math.Abs(f.LevelStart - Math.Floor(r.Pos)) <= 5;
                    foreach (var f in r.Before.Where(Near))
                    {
                        if (builtAt[(f.Place, f.Start)].FirstOrDefault() is not { } b2) { causes.Add("a crawl the engine leaves out"); continue; }
                        if (b2.Grouped) causes.Add("grouped at exactly half");
                        else
                        {
                            if (Math.Abs(b2.RawXp - f.RawXp) > 1e-6 * Math.Max(1, f.RawXp)) causes.Add("chest");
                            if (Math.Abs(b2.Minutes - f.Minutes) > 1e-6) causes.Add("active minutes");
                        }
                    }
                    foreach (var f in built.Where(f => Near(f) && !f.Grouped && f.LevelStart < 50 && f.Start < r.First.V.Start && !r.Before.Any(o => o.Place == f.Place && o.Start == f.Start)))
                        causes.Add(all.First(v => v.Start == f.Start && v.BaseZone == f.Place).Trio is { Length: > 0 } ? "a crawl the script leaves out" : "trio filled from the next /who");
                    string Range(CrawlCount? c) => c is { Source: CrawlSource.Here } ? $"{c.Low}-{c.High} runs, {c.MinutesLow}-{c.MinutesHigh} min" : "no range";
                    names.Add($"  stretch {rows.IndexOf(r)} {r.S.Place} D{r.S.D}, {Js(r.Pos)}->{r.Target}, took {r.Took}: script's way {Range(r.N)}; engine's {Range(n2)}; differs in: {(causes.Count == 0 ? "nothing found" : string.Join(", ", causes))}");
                }
                if (had && !has) gone++;
            }
            summary.Add($"pass 2 (the engine's builder): ranged {ranged}/{rows.Count}, hit {hit}; ranges moved {moved} (a range lost {gone}); stretches whose rank differs from the log's count {rankDiffs}");
            summary.AddRange(names);
            int pass1Hit = rows.Count(r => r.N is { Source: CrawlSource.Here } n && r.Took >= n.Low && r.Took <= n.High);
            Assert.True(hit >= pass1Hit, $"the engine's builder hits {hit}, the script's way {pass1Hit}");
        }
        else summary.Add("pass 2: the copy has no checkpoint for this character");

        foreach (var l in summary) output.WriteLine(l);
        if (outDir is { Length: > 0 })
        {
            Directory.CreateDirectory(outDir);
            File.WriteAllLines(Path.Combine(outDir, "detail.txt"), detail);
            File.WriteAllLines(Path.Combine(outDir, "matrix.txt"), matrix);
            File.WriteAllLines(Path.Combine(outDir, "fallback.txt"), summary);
        }
        Assert.NotEmpty(detail);
    }
}

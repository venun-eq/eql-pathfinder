using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Tracking;
using Xunit.Abstractions;

namespace EqlPathfinder.Engine.Tests;

/// <summary>route-from-runs, open point: how often Fastest shows more counted hours than Most motes or Balanced. A measurement, not a gate: run it by name.</summary>
public class RouteWaysMeasure(ITestOutputHelper output)
{
    private static readonly string[] Places = ["Alpha", "Bravo", "Charlie", "Delta", "Echo", "Foxtrot", "Golf"];

    /// <summary>One made-up scenario from the random source: the route each way gives. Crawl times are wilder than a real player's.</summary>
    private static Func<string, RouteAnswer> Scenario(Random rng)
    {
        int from = 10 + rng.Next(0, 8) * 5, to = Math.Min(50, from + 6 + rng.Next(0, 9));
        var cells = new List<RouteCell>(); var crawls = new List<CrawlFact>();
        foreach (var p in Places.OrderBy(_ => rng.Next()).Take(4))
        {
            int lo = from - 3 + rng.Next(0, 8), hi = Math.Min(50, lo + 4 + rng.Next(0, 12));
            foreach (int d in new[] { 1, 2, 3 }.OrderBy(_ => rng.Next()).Take(1 + rng.Next(0, 2)))
            {
                double h = 0.05 + rng.NextDouble() * 0.35, t5 = 20 + rng.NextDouble() * 100;
                for (int L = lo; L < hi; L++) cells.Add(new RouteCell(L, d, $"{p} D{d}", h, t5, 5, 0, 1));
                int crawlsHere = rng.Next(0, 4);
                for (int c = 0; c < crawlsHere; c++)
                {
                    int at = lo + rng.Next(0, Math.Max(1, hi - lo)); double lv = 0.15 + rng.NextDouble() * 0.7;
                    crawls.Add(new CrawlFact(p, d, at, at, true, false, lv * XpBars.Bar(at), lv * h * 60 * (0.6 + rng.NextDouble() * 0.8), "WAR/CLR/DRU", new DateTime(2026, 11, 1)));
                }
            }
        }
        return choice => RouteAnswers.RouteFor(new RouteInputs
        {
            From = from,
            To = to,
            StartPercent = 0,
            FarmRate = 50,
            Farmed = [3, 4],
            Choice = choice,
            FitToken = false,
            Try = false,
            Cells = cells,
            Crawls = crawls,
            RankByLevel = Enumerable.Repeat(0, to - from).ToList(),
            CellsRevision = "r",
            Trio = "WAR/CLR/DRU",
            TravelMinutes = 0,
        });
    }

    [Fact(Skip = "A measurement (docs/specs/route-from-runs.md, open points): run by name, never gates the build")]
    public void FastestAgainstTheOtherWaysInCountedHours()
    {
        var rng = new Random(7);
        int n = 0, worse = 0; double worstGap = 0, worstPct = 0, worstRange = 0, worstShown = 0; int inside = 0;
        for (int s = 0; s < 300; s++)
        {
            var way = Scenario(rng);
            RouteAnswer Way(string choice) => way(choice);
            var fast = Way(RoutePrefs.Fastest); var others = new[] { Way(RoutePrefs.MostMotes), Way(RoutePrefs.Balanced) };
            if (fast.Stops.Count == 0) continue;
            n++;
            double gap = fast.Hours - others.Min(o => o.Hours);
            if (gap > 1e-9)
            {
                worse++;
                double range = fast.Stops.Where(x => x.Count?.MinutesLow != null).Sum(x => (x.Count!.MinutesHigh!.Value - x.Count.MinutesLow!.Value) / 60);
                if (gap > worstGap) { worstGap = gap; worstPct = gap / fast.Hours * 100; worstRange = range; worstShown = fast.Hours; }
                if (gap <= range) inside++;
            }
        }
        output.WriteLine($"scenarios with a route {n}; Fastest shows more hours than the better of the other two in {worse}; worst gap {worstGap:0.000} h = {worstPct:0.0}% of {worstShown:0.00} h shown; that route's own minute range {worstRange:0.00} h; gaps inside their range {inside} of {worse}");
    }

    /// <summary>The gate: on made-up scenarios, Fastest never shows more counted hours than the other ways, and Balanced is never worse than them on its own measure (Major-eq less the hours at its price).</summary>
    [Fact]
    public void TheWaysNeverContradictEachOtherInCountedHours()
    {
        var rng = new Random(7);
        double value = RouteModel.BalancedTimesFarmRate * 50;
        double Score(RouteAnswer a) => a.T5 - value * a.Hours;
        int checkedScenarios = 0;
        for (int i = 0; i < 40; i++)
        {
            var way = Scenario(rng);
            RouteAnswer fast = way(RoutePrefs.Fastest), bal = way(RoutePrefs.Balanced), most = way(RoutePrefs.MostMotes);
            if (fast.Stops.Count == 0) continue;
            checkedScenarios++;
            Assert.True(fast.Hours <= Math.Min(bal.Hours, most.Hours) + 1e-9, $"scenario {i}: Fastest {fast.Hours:0.000} h, Balanced {bal.Hours:0.000} h, Most motes {most.Hours:0.000} h");
            Assert.True(Score(bal) >= Math.Max(Score(fast), Score(most)) - 1e-6, $"scenario {i}: Balanced {Score(bal):0.0}, Fastest {Score(fast):0.0}, Most motes {Score(most):0.0}");
        }
        Assert.True(checkedScenarios > 20);
    }
}

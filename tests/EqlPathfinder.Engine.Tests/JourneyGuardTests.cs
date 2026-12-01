using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Sharing;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// Docs/specs/rotation-relevels.md, D8 step 2: a player who reincarnates a race with its classes and levels them together
/// (every regular relevel) sees and sends exactly what they did before the rotation change. The hash is of every journey's
/// trio, reincarnation, start, level, done and hours, and of every shared relevel's id and fields, over a log of ordinary
/// relevels: a finished one, a second of the same trio left open, a trio reincarnated seconds apart, and play at the cap.
/// A change that moves it moves what players have: name each journey that moved, and why, in the commit that sets it.
/// </summary>
public class JourneyGuardTests
{
    private const string Held = "40015f99d659dc7d";

    private sealed class Sink : ITrackerSink
    {
        public List<Visit> Closed { get; } = new();
        public void OnVisitClosed(Visit v) => Closed.Add(v);
    }

    private static string L(DateTime t, string body) => $"[{t:ddd MMM d HH:mm:ss yyyy}] {body}";

    private static IEnumerable<string> Burst(DateTime t, string race, string[] classes, bool again = false, int[]? offsets = null)
    {
        string Line(string kind, string name, int rank) => again
            ? $"You have improved {kind} Reincarnation: {name} {rank} at a cost of 0 ability points."
            : $"You have gained the ability \"{kind} Reincarnation: {name}\" at a cost of 0 ability points.";
        yield return L(t, Line("Race", race, 2));
        for (int i = 0; i < classes.Length; i++) yield return L(t.AddSeconds(offsets?[i] ?? 0), Line("Class", classes[i], 2));
    }

    /// <summary>A /who then one New Sebilis 4 crawl from level 1 up to <paramref name="top"/>, three minutes a level.</summary>
    private static IEnumerable<string> Run(DateTime t, string trio, string race, int top)
    {
        yield return L(t, $"[1 {trio}] Standin ({race}) ZONE: Cabilis East (cabeast)");
        t = t.AddMinutes(1);
        yield return L(t, "You have entered New Sebilis Expedition 4 (Refined).");
        for (int level = 2; level <= top; level++)
        {
            t = t.AddSeconds(90);
            yield return L(t, "You gain experience! (50.000%)");
            yield return L(t, "You have slain a froglok krup knight!");
            t = t.AddSeconds(90);
            yield return L(t, "You gain experience! (50.000%)");
            yield return L(t, "You have slain a froglok krup knight!");
            yield return L(t, $"You have gained a level! Welcome to level {level}!");
        }
        t = t.AddMinutes(1);
        yield return L(t, "You have completed the Dungeon Crawl and earned reward loot!");
        yield return L(t.AddMinutes(1), "You have entered Cabilis East.");
    }

    private static IEnumerable<string> Log()
    {
        var d = (int day, int h, int m) => new DateTime(2026, 11, day, h, m, 0);
        // Ogre with WAR/CLR/ROG: first reincarnation, levelled 1 to 50 together (done); then a second of them, played to 20 and left open.
        foreach (var l in Burst(d(10, 9, 0), "Ogre", ["Warrior", "Cleric", "Rogue"])) yield return l;
        foreach (var l in Run(d(10, 9, 5), "WAR/CLR/ROG", "Ogre", 50)) yield return l;
        yield return L(d(10, 14, 0), "[50 WAR/CLR/ROG] Standin (Ogre) ZONE: Cabilis East (cabeast)");
        foreach (var l in Burst(d(12, 9, 0), "Ogre", ["Warrior", "Cleric", "Rogue"], true)) yield return l;
        foreach (var l in Run(d(12, 9, 5), "WAR/CLR/ROG", "Ogre", 20)) yield return l;
        // Iksar with SHD/SHM/WIZ, the three classes reincarnated seconds apart, played to 15; then a crawl at 50 on a finished loadout.
        foreach (var l in Burst(d(13, 9, 0), "Iksar", ["Shadow Knight", "Shaman", "Wizard"], false, [0, 1, 2])) yield return l;
        foreach (var l in Run(d(13, 9, 5), "SHD/SHM/WIZ", "Iksar", 15)) yield return l;
        yield return L(d(14, 9, 0), "[50 BRD/ENC/MAG] Standin (Human) ZONE: Cabilis East (cabeast)");
        yield return L(d(14, 9, 6), "You have entered New Sebilis Expedition 4 (Refined).");
        yield return L(d(14, 9, 8), "You gain experience!");
        yield return L(d(14, 9, 8), "You have slain a froglok krup knight!");
        yield return L(d(14, 9, 30), "You have entered Cabilis East.");
    }

    private static string Hash(IEnumerable<string> rows) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n", rows)))).ToLowerInvariant()[..16];

    [Fact]
    public void ARegularPlayersJourneysAndSharedRelevelsAreWhatTheyWereBeforeTheRotationChange()
    {
        var s = new Sink();
        var o = new TrackerOptions();
        var e = new PathfinderEngine("Standin", o, s);
        foreach (var l in Log()) e.ProcessLine(l);
        e.Flush();
        var visits = new List<Visit>(s.Closed);
        var js = Journeys.Build(visits, e.State, o);
        Assert.True(js.Count >= 3, "the guard's log makes at least three journeys");
        string F(double x) => x.ToString("0.000", CultureInfo.InvariantCulture);
        var rows = js.OrderBy(j => j.Start).Select(j =>
            $"{j.TrioKey}|{j.Reincarnated:O}|{j.Start:O}|{j.LevelFrom}|{j.LevelNow}|{j.Done}|{F(j.ActiveHours)}|{F(j.Levels)}|{j.Crawls}|{j.Rank}|{j.Race}").ToList();
        var p = ShareBuilder.Build("1.0", "oggok", "Standin", [1, 2, 3], visits, js, [], [], e.State, o);
        rows.AddRange(p.Relevels.OrderBy(r => r.Id).Select(r => string.Join("|", r.Id, r.Started, r.Trio, r.Race, r.Rank, r.LevelFrom, r.LevelTo, r.Finished)));
        Assert.True(Held == Hash(rows), $"set Held = \"{Hash(rows)}\"\n" + string.Join("\n", rows));
    }
}

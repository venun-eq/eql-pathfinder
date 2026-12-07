using System.Reflection;
using EqlPathfinder.Engine.Analysis;

namespace EqlPathfinder.Engine.Tests;

/// <summary>The route's one answer, part 1 (docs/specs/route-one-answer.md D2, D3, D4, D6): its inputs and key, its words, its code, Fastest from here.</summary>
public class RouteAnswerTests
{
    private static RouteInputs Base() => new()
    {
        From = 35,
        To = 50,
        XpByLevel = [1.0, 1.1],
        FarmRate = 100,
        Farmed = [3, 4],
        CellsRevision = "r",
        Choice = RoutePrefs.Balanced,
        SwitchLevel = 40,
        Pins = [new RoutePin("Kedge Keep", 3)],
        FitToken = true,
        FastestFromHere = false,
        Finished = [new Dictionary<int, int> { [35] = 2 }],
        FinishedCount = 1,
        TokenNeeded = 3,
        TokenDone = 1,
        TokenMissing = ["Guk"],
        TokenDonePlaces = ["Fear"],
        TravelMinutes = 6,
        TravelMoves = 4,
        TravelYours = true,
        Trio = "RNG/ENC/BST",
        Rank = 1,
    };

    private static object Moved(Type type, object? v) => type switch
    {
        _ when type == typeof(int) => (int)v! + 1,
        _ when type == typeof(int?) => ((int?)v ?? 0) + 1,
        _ when type == typeof(double) => (double)v! + 1,
        _ when type == typeof(bool) => !(bool)v!,
        _ when type == typeof(string) => (string)v! + "x",
        _ when type == typeof(IReadOnlyList<int>) => ((IReadOnlyList<int>)v!).Append(9).ToList(),
        _ when type == typeof(IReadOnlyList<double>) => ((IReadOnlyList<double>)v!).Append(9).ToList(),
        _ when type == typeof(IReadOnlyList<string>) => ((IReadOnlyList<string>)v!).Append("x").ToList(),
        _ when type == typeof(IReadOnlyList<RoutePin>) => ((IReadOnlyList<RoutePin>)v!).Append(new RoutePin("Z")).ToList(),
        _ when type == typeof(IReadOnlyList<IReadOnlyDictionary<int, int>>) => ((IReadOnlyList<IReadOnlyDictionary<int, int>>)v!).Append(new Dictionary<int, int> { [1] = 1 }).ToList(),
        _ when type == typeof(RouteTryHeld) => new RouteTryHeld("Lost Place D4", 4, 21, 24, 1, "players who share"),
        _ => throw new NotSupportedException($"RouteInputs has a property of type {type}: teach this test how to move it, so the key is checked for it."),
    };

    /// <summary>A field added to the inputs is a field keyed: each property but <c>Cells</c> (stood for by <c>CellsRevision</c>) moves the key.</summary>
    [Fact]
    public void EveryFieldMovesTheKey()
    {
        var baseline = Base();
        foreach (var p in typeof(RouteInputs).GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.SetMethod != null))
        {
            var changed = baseline with { };
            if (p.Name is nameof(RouteInputs.OwnHunts) or nameof(RouteInputs.SharedHunts)) continue;   // left out on purpose, as Crawls: CellsRevision stands for them
            if (p.Name == nameof(RouteInputs.Crawls))
            {
                p.SetValue(changed, new List<CrawlFact> { new("Kedge Keep", 2, 35, 35, true, false, 1, 1, null, DateTime.UnixEpoch) });
                Assert.Equal(baseline.Key, changed.Key);   // left out on purpose: CellsRevision stands for it
                continue;
            }
            if (p.Name == nameof(RouteInputs.Cells))
            {
                p.SetValue(changed, new List<RouteCell> { new(35, 2, "Kedge Keep D2", 1, 1, 1, 1, 1) });
                Assert.Equal(baseline.Key, changed.Key);   // left out on purpose
                continue;
            }
            p.SetValue(changed, Moved(p.PropertyType, p.GetValue(baseline)));
            Assert.NotEqual(baseline.Key, changed.Key);
        }
        Assert.Equal(baseline.Key, (baseline with { }).Key);
    }

    [Theory]
    [InlineData(14 / 60.0, -29.0, "+14 min · −29 Major-eq for the token")]
    [InlineData(-5 / 60.0, -29.0, "5 min quicker · −29 Major-eq with the token")]
    [InlineData(0.0, -29.0, "−29 Major-eq for the token")]
    [InlineData(0.1 / 60, 12.0, "+12 Major-eq for the token")]
    [InlineData(1 + 5 / 60.0, 0.2, "+1.1 h for the token")]
    [InlineData(27 / 60.0, 0.4, "+27 min for the token")]
    [InlineData(0.2 / 60, 0.3, null)]
    public void TheTokenLineIsTheDesignersWords(double hours, double t5, string? words) => Assert.Equal(words, RouteWords.TokenLine(hours, t5));

    [Fact]
    public void TheSwitchSaysWhatItAdds()
    {
        Assert.Equal("+14 min", RouteWords.SwitchWords(14 / 60.0));
        Assert.Equal("5 min quicker", RouteWords.SwitchWords(-5 / 60.0));
        Assert.Equal("no extra time", RouteWords.SwitchWords(0.1 / 60));
    }

    [Fact]
    public void AFourthChoiceIsAnEntryInTheList()
    {
        // The words the cards, the check and the names read all come from the one list.
        Assert.Equal(["fastest", "balanced", "mostMotes"], RouteStrategies.Cards.Select(s => s.Word));
        foreach (var s in RouteStrategies.All) Assert.True(RoutePrefs.KnownChoice(s.Word));
        Assert.False(RoutePrefs.KnownChoice("nope"));
    }

    [Fact]
    public void FastestForNeedsOneToEightyCharacters()
    {
        Assert.NotNull(RoutePrefs.Check(new RoutePrefs { FastestFor = "A/B/C@20261125T093000" }, 50));
        Assert.Null(RoutePrefs.Check(new RoutePrefs { FastestFor = "" }, 50));
        Assert.Null(RoutePrefs.Check(new RoutePrefs { FastestFor = new string('x', 81) }, 50));
    }

    /// <summary>What Use and the choice word save has no Fastest from here (a page can't set one); the click's save keeps the pins and makes an entry when there is none.</summary>
    [Fact]
    public void OnlyTheClickSavesFastestFromHere()
    {
        var old = new RoutePrefs { Choice = RoutePrefs.Balanced, Pins = [new RoutePin("Kedge Keep", 3)], FastestFor = "A@1" };
        Assert.Null(RoutePrefs.ToSave(old, 50)!.FastestFor);
        Assert.Null(RoutePrefs.ToSave(old with { Choice = RoutePrefs.MostMotes }, 50)!.FastestFor);
        var click = RoutePrefs.FastestFrom(old with { FastestFor = null }, "RNG@20261125T093000", 50)!;
        Assert.Equal(new RouteFromHere("RNG@20261125T093000", RoutePrefs.Fastest), Assert.Single(click.FromHere));
        Assert.Single(click.Pins);
        Assert.NotNull(RoutePrefs.FastestFrom(null, "RNG@20261125T093000", 50));   // an entry made by the click alone: it counts as having chosen
        Assert.Null(RoutePrefs.FastestFrom(old, null, 50));   // no relevel open: nothing saved
    }

    /// <summary>A pin saved under a full name decodes to the same pins, so the same inputs key.</summary>
    [Fact]
    public void APinUnderAFullNameRoundTrips()
    {
        var prefs = RoutePrefs.Check(new RoutePrefs { Choice = RoutePrefs.Balanced, Pins = [new RoutePin("The Ruins of Old Guk", 2)] }, 50)!;
        var back = RouteCode.Decode(RouteCode.Encode(prefs), 50)!;
        Assert.Equal(prefs.Pins, back.Pins);
    }

    /// <summary>The code is the choices and a version: it rebuilds against the data on hand, and never holds the relevel's key.</summary>
    [Fact]
    public Task AnEncodedRouteRebuildsTheSameAnswer() => RouteOneAnswerTests.WithTheReportsRelevel(async svc =>
    {
        var prefs = new RoutePrefs { Choice = RoutePrefs.Balanced, Pins = [new RoutePin("Kedge Keep", 3)] };
        var (same, fastestChoice, fastestCode, relevelKey) = await svc.Query(s =>
        {
            var a = s.RouteAnswerFor(prefs);
            var again = s.RouteAnswerFor(RouteCode.Decode(a.Code, 50));
            var here = s.RouteAnswerFor(prefs with { FastestFor = s.FastestFromHere() });
            return (ReferenceEquals(a, again), RouteCode.Decode(here.Code, 50), here.Code, s.FastestFromHere());
        });
        Assert.True(same, "the code and the same data on hand give the same answer object");
        Assert.NotNull(relevelKey);
        Assert.Equal(RoutePrefs.Fastest, fastestChoice!.Choice);
        Assert.Null(fastestChoice.FastestFor);
        Assert.DoesNotContain(relevelKey!, fastestCode);
        Assert.DoesNotContain("@", fastestCode);

        string Pin(int n) => string.Join(",", Enumerable.Range(0, n).Select(i => $"{{\"place\":\"Place {i}\",\"difficulty\":1}}"));
        Assert.NotNull(RouteCode.Decode("{\"v\":1,\"choice\":\"balanced\",\"switchLevel\":null,\"pins\":[" + Pin(8) + "],\"fitToken\":true}", 50));
        Assert.Null(RouteCode.Decode("{\"v\":2,\"choice\":\"balanced\",\"switchLevel\":null,\"pins\":[],\"fitToken\":true}", 50));
        Assert.Null(RouteCode.Decode("{\"v\":1,\"choice\":\"quickest\",\"switchLevel\":null,\"pins\":[],\"fitToken\":true}", 50));
        Assert.Null(RouteCode.Decode("{\"v\":1,\"choice\":\"balanced\",\"switchLevel\":null,\"pins\":[" + Pin(9) + "],\"fitToken\":true}", 50));
        Assert.Null(RouteCode.Decode("{\"v\":1,\"choice\":\"balanced\",\"pins\":[],\"fitToken\":true,\"x\":\"" + new string('a', 2001) + "\"}", 50));
        Assert.Null(RouteCode.Decode("not json", 50));
    });

    /// <summary>The user's 11-25 call: Fastest from here holds for this relevel only, and keeps the pins and the token fit.</summary>
    [Fact]
    public Task FastestFromHereHoldsForThisRelevelOnly() => RouteOneAnswerTests.WithTheReportsRelevel(async svc =>
    {
        var prefs = new RoutePrefs { Choice = RoutePrefs.Balanced, Pins = [new RoutePin("Kedge Keep", 3)] };
        string Stops(RouteAnswer a) => string.Join("\n", a.Stops.Select(x => $"{x.Name} {x.From}-{x.To}{(x.Run ? " run" : "")} {x.T5:0.0}")) + $"\n{a.Hours:0.000}";
        var r = await svc.Query(s =>
        {
            var here = s.RouteAnswerFor(prefs with { FastestFor = s.FastestFromHere() });
            var fastest = s.RouteAnswerFor(prefs with { Choice = RoutePrefs.Fastest });
            var other = s.RouteAnswerFor(prefs with { FastestFor = "OTHER@20200101T000000" });
            var balanced = s.RouteAnswerFor(prefs);
            return (here: Stops(here), hereFlag: here.FastestFromHere, hereChoice: here.Choice, pins: here.Route.Pins.Count, token: here.Inputs.FitToken,
                fastest: Stops(fastest), other: Stops(other), otherChoice: other.Choice, otherFlag: other.FastestFromHere, balanced: Stops(balanced));
        });
        Assert.True(r.hereFlag);
        Assert.Equal(RoutePrefs.Fastest, r.hereChoice);
        Assert.Equal(r.fastest, r.here);   // the Fastest pick's, stop for stop
        Assert.True(r.pins > 0 && r.token);
        Assert.False(r.otherFlag);   // another relevel's key reads the saved choice
        Assert.Equal(RoutePrefs.Balanced, r.otherChoice);
        Assert.Equal(r.balanced, r.other);
    });
}

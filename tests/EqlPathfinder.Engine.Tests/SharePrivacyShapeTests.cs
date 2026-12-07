using System.Collections;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Sharing;
using EqlPathfinder.Engine.Tracking;
using EqlPathfinder.Engine.Usage;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// share-privacy-shape (foundation review 12-03, io-data-8): names, chat and clock times stay on this PC (site/privacy.html).
/// <see cref="ShareTests"/> checks one made-up payload's text for a few strings; these check the shape of everything sharing
/// and usage send, so a new field can't carry a name or a clock time off the PC unnoticed, and a real log's names and times
/// never reach the wire.
/// </summary>
public class SharePrivacyShapeTests
{
    /// <summary>
    /// Every piece of text sharing and usage send, and why it can hold no name, chat or clock time. A new text field fails
    /// <see cref="NothingSentHoldsAClockTypeOrUnlistedText"/> until it's added here with its reason, and the reason is the
    /// review: is it the game's word for a thing, a code, or a day, and never a player's or pet's name or a time of day?
    /// "[key]" is a dictionary's keys.
    /// </summary>
    private static readonly Dictionary<string, string> Text = new(StringComparer.Ordinal)
    {
        // Sharing, the payload (what Settings previews, and each unit's facts).
        ["SharePayload.AppVersion"] = "this app's version",
        ["SharePayload.GameServer"] = "the game server's name",
        ["SharePayload.Character"] = "a salted code for the character, never its name",
        ["SharePayload.Since"] = "a day (yyyy-mm-dd)",
        ["CompactRow.Json"] = "a row of numbers: seconds from the start, never a clock time",
        ["SharedCrawl.Id"] = "a salted code",
        ["SharedCrawl.Day"] = "a day (yyyy-mm-dd)",
        ["SharedCrawl.Kind"] = "\"crawl\" or \"instance\"",
        ["SharedCrawl.Zone"] = "the game's zone name",
        ["SharedCrawl.Trio"] = "class codes (PAL/MNK/ENC)",
        ["SharedCrawl.TrioSource"] = "\"who\", \"spells\", \"partial\", \"carried\" or \"none\"",
        ["SharedCrawl.Race"] = "the game's race name",
        ["SharedCrawl.Casts[key]"] = "spells begun, the game's spell names without rank",
        ["SharedDamage.BySource[key]"] = "DamageSource's names (You, Pet, ...)",
        ["SharedDamage.ByAbility[key]"] = "the game's spell and ability names, or \"melee\" / \"pet melee\": never the pet's name",
        ["SharedStretch.Id"] = "a salted code",
        ["SharedStretch.Day"] = "a day (yyyy-mm-dd)",
        ["SharedStretch.Zone"] = "the game's zone name",
        ["SharedStretch.Trio"] = "class codes",
        ["SharedReincarnation.Id"] = "a salted code",
        ["SharedReincarnation.Day"] = "a day (yyyy-mm-dd)",
        ["SharedReincarnation.Kind"] = "\"class\" or \"race\"",
        ["SharedReincarnation.Name"] = "the game's class or race name from the ability line",
        ["SharedRelevel.Id"] = "a salted code",
        ["SharedRelevel.Started"] = "a day (yyyy-mm-dd)",
        ["SharedRelevel.Trio"] = "class codes",
        ["SharedRelevel.Race"] = "the game's race name",
        // Sharing, the upload around the units.
        ["ShareUpload.App"] = "this app's version",
        ["ShareUpload.Server"] = "the game server's name",
        ["ShareUpload.Character"] = "the payload's salted code",
        ["ShareUnit.Kind"] = "\"crawl\", \"instance\", \"stretch\", \"reincarnation\" or \"relevel\"",
        ["ShareUnit.Id"] = "a salted code",
        ["ShareUnit.Day"] = "a day (yyyy-mm-dd)",
        ["ShareUnit.Zone"] = "the game's zone name",
        ["ShareUnit.Trio"] = "class codes, or a reincarnation's class name",
        ["ShareUnit.Race"] = "the game's race name",
        ["ShareUnit.Facts"] = "a gzipped Shared* record: its own shape is checked from SharePayload",
        // Usage, one day's summary (docs/usage.md).
        ["UsagePayload.Id"] = "this copy's random usage id",
        ["UsagePayload.Day"] = "a day (yyyy-mm-dd)",
        ["UsagePayload.App"] = "this app's version",
        ["UsagePayload.Channel"] = "the update channel",
        ["UsagePayload.Os"] = "the Windows version",
        ["UsagePayload.FirstSeen"] = "a day (yyyy-mm-dd)",
        ["UsagePayload.UpdatedFrom"] = "an app version",
        ["UsagePayload.Counts[key]"] = "counter names from the code",
        ["UsagePayload.Stats[key]"] = "measurement names from the code",
        ["UsagePayload.State[key]"] = "setting names from the code",
        ["UsagePayload.State[value]"] = "a setting's value from a fixed set (on, off, a page's name)",
        ["UsageError.Kind"] = "what failed, a name from the code",
        ["UsageError.Type"] = "the exception's type name",
        ["UsageError.At"] = "method names from the stack, never a message or a path",
    };

    /// <summary>Members typed object, whose shape reflection can't see, and what is put in them.</summary>
    private static readonly Dictionary<string, string> Untyped = new(StringComparer.Ordinal)
    {
        ["ShareUnit.Derived"] = "a relevel's { Finished, Hours, OpenWorldHours, Deaths }: a bool, two numbers and a count",
    };

    /// <summary>Numbers whose name says time of day (Time, Stamp, At, Started, Ended, When, Epoch, Unix), and why each is not one.</summary>
    private static readonly Dictionary<string, string> TimedNumbers = new(StringComparer.Ordinal);

    private static readonly Regex TimeName = new(@"(Time|Stamp|At|Started|Ended|When|Epoch|Unix)$|^(Time|When|Epoch|Unix)", RegexOptions.Compiled);

    private static readonly Type[] ClockTypes = [typeof(DateTime), typeof(DateTimeOffset), typeof(TimeSpan), typeof(DateOnly), typeof(TimeOnly)];

    [Fact]
    public void NothingSentHoldsAClockTypeOrUnlistedText()
    {
        var found = new Dictionary<string, Type>(StringComparer.Ordinal);
        var seen = new HashSet<Type>();
        var problems = new List<string>();
        foreach (var root in new[] { typeof(SharePayload), typeof(ShareUpload), typeof(UsagePayload) })
            Walk(root, seen, found, problems);

        foreach (var (path, type) in found)
        {
            if (ClockTypes.Contains(type)) problems.Add($"{path} is a {type.Name}: send a day and seconds from a start, never a clock time");
            else if (type == typeof(string) && !Text.ContainsKey(path)) problems.Add($"{path} is new text: add it to Text with why it can't hold a name, chat or a clock time");
            else if (type == typeof(object) && !Untyped.ContainsKey(path)) problems.Add($"{path} is typed object: give it a type, or add it to Untyped with what goes in it");
            else if (IsNumber(type) && !TimedNumbers.ContainsKey(path)) problems.Add($"{path} is a number named like a time: send seconds from a start, or add it to TimedNumbers with why it isn't a clock time");
            else if (type != typeof(string) && type != typeof(object) && !IsNumber(type) && !ClockTypes.Contains(type)) problems.Add($"{path} is a {type.Name}, a type this check doesn't know: add how it can't hold a name or a time");
        }
        foreach (var path in Text.Keys.Concat(Untyped.Keys).Concat(TimedNumbers.Keys).Where(p => !found.ContainsKey(p)))
            problems.Add($"{path} is listed but no longer sent: take it off the list");
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>A clock-typed member is found however it's wrapped (nullable, in a list, as a dictionary's key or value).</summary>
    [Fact]
    public void TheWalkFindsAClockTimeAndANameWhereverTheyHide()
    {
        var found = new Dictionary<string, Type>(StringComparer.Ordinal);
        Walk(typeof(Hidden), new HashSet<Type>(), found, []);
        Assert.Equal(typeof(DateTime), found["Hidden.When"]);
        Assert.Equal(typeof(TimeSpan), found["Hidden.Gaps"]);
        Assert.Equal(typeof(DateTimeOffset), found["Hidden.ByTime[key]"]);
        Assert.Equal(typeof(string), found["Hidden.ByTime[value]"]);
        Assert.Equal(typeof(string), found["HiddenInner.PetName"]);
        Assert.False(found.ContainsKey("Hidden.Skipped"));
        Assert.Equal(typeof(long), found["Hidden.StartedAt"]);
        Assert.Equal(typeof(Guid), found["Hidden.Token"]);
        Assert.Equal(typeof(string), found["Hidden.Private"]);
        Assert.False(found.ContainsKey("Hidden.Seconds"));
    }

    /// <summary>
    /// ShareUnit.Derived is typed object, so the walk can't see it: what a relevel really puts there holds no text or clock
    /// type. And every compact row is numbers or null, as CompactRow.Json's reason says.
    /// </summary>
    [Fact]
    public void WhatGoesInDerivedAndInTheRowsIsOnlyNumbers()
    {
        var relevel = new SharedRelevel("code", "2026-11-14", "PAL/MNK/SHM", "Iksar", 1, 2, 23, true, 4.5, 0.25, 1);
        var p = new SharePayload(5, "1.1.0", 1, "oggok", "code", null, ShareBuilder.Columns, [], [], [], [relevel]);
        var unit = Assert.Single(ShareUnits.From(p));
        Assert.NotNull(unit.Derived);
        var found = new Dictionary<string, Type>(StringComparer.Ordinal);
        Walk(unit.Derived!.GetType(), new HashSet<Type>(), found, []);
        Assert.Empty(found);

        var fixture = RealPayload(TestLog.CapNagafen);
        var rows = fixture.Crawls.SelectMany(c => c.Kills.Concat(c.Rewards).Concat(c.Dings)).Concat(fixture.Stretches.SelectMany(s => s.Kills)).ToList();
        Assert.NotEmpty(rows);
        foreach (var r in rows)
        {
            using var doc = JsonDocument.Parse(r.Json);
            Assert.Equal(JsonValueKind.Array, doc.RootElement.ValueKind);
            Assert.All(doc.RootElement.EnumerateArray(), v => Assert.True(v.ValueKind is JsonValueKind.Number or JsonValueKind.Null, r.Json));
        }
    }

    private sealed record HiddenInner(string PetName);
    private sealed record Hidden(DateTime? When, IReadOnlyList<TimeSpan> Gaps, IReadOnlyDictionary<DateTimeOffset, string> ByTime,
        HiddenInner[] Inner, long StartedAt, Guid Token, double Seconds)
    {
        [JsonIgnore] public DateTime Skipped { get; init; }
        [JsonInclude] private string Private { get; init; } = "";
    }

    private static void Walk(Type type, HashSet<Type> seen, Dictionary<string, Type> found, List<string> problems)
    {
        if (!seen.Add(type)) return;
        foreach (var p in type.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
        {
            if (p.GetMethod is not { IsPublic: true } && p.GetCustomAttribute<JsonIncludeAttribute>() == null) continue;
            if (p.GetCustomAttribute<JsonIgnoreAttribute>() is { Condition: JsonIgnoreCondition.Always }) continue;
            if (p.GetIndexParameters().Length > 0) continue;
            Member($"{type.Name}.{p.Name}", p.PropertyType, seen, found, problems);
        }
    }

    private static void Member(string path, Type t, HashSet<Type> seen, Dictionary<string, Type> found, List<string> problems)
    {
        t = Nullable.GetUnderlyingType(t) ?? t;
        if (t == typeof(string) || t == typeof(object) || ClockTypes.Contains(t)) { found[path] = t; return; }
        if (IsNumber(t)) { if (TimeName.IsMatch(path[(path.LastIndexOf('.') + 1)..])) found[path] = t; return; }
        if (t == typeof(bool) || t.IsEnum) return;
        if (t.IsArray) { Member(path, t.GetElementType()!, seen, found, problems); return; }
        var dict = Generic(t, typeof(IReadOnlyDictionary<,>)) ?? Generic(t, typeof(IDictionary<,>));
        if (dict != null)
        {
            Member(path + "[key]", dict[0], seen, found, problems);
            Member(path + "[value]", dict[1], seen, found, problems);
            return;
        }
        var list = Generic(t, typeof(IEnumerable<>));
        if (list != null) { Member(path, list[0], seen, found, problems); return; }
        if (typeof(IEnumerable).IsAssignableFrom(t)) { found[path] = typeof(object); return; }
        if (t.Assembly != typeof(SharePayload).Assembly && t.Assembly != typeof(SharePrivacyShapeTests).Assembly && !t.Name.StartsWith("<>f__AnonymousType", StringComparison.Ordinal))
        { found[path] = t; return; }
        Walk(t, seen, found, problems);
    }

    private static bool IsNumber(Type t) => t == typeof(decimal) || (t.IsPrimitive && t != typeof(bool) && t != typeof(char) && t != typeof(IntPtr) && t != typeof(UIntPtr));

    private static Type[]? Generic(Type t, Type open) =>
        (t.IsGenericType && t.GetGenericTypeDefinition() == open ? t : t.GetInterfaces().FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == open))
            ?.GetGenericArguments();

    private sealed class Sink : ITrackerSink
    {
        public List<Visit> Closed { get; } = new();
        public List<KillRecord> Kills { get; } = new();
        public List<LevelRecord> Levels { get; } = new();
        public void OnVisitClosed(Visit v) => Closed.Add(v);
        public void OnKill(KillRecord k) => Kills.Add(k);
        public void OnLevel(LevelRecord l) => Levels.Add(l);
    }

    /// <summary>What sharing builds from a whole fixture, as the app's upload builds it.</summary>
    private static SharePayload RealPayload(string path)
    {
        var s = new Sink();
        var e = new PathfinderEngine(TestLog.Character, new TrackerOptions(), s);
        e.ReadFile(path);
        e.Flush();
        var visits = new List<Visit>(s.Closed);
        var o = new TrackerOptions();
        var journeys = Journeys.Build(visits, e.State, o, FieldHunts.From(s.Kills, 50));
        return ShareBuilder.Build("1.1.0", TestLog.Server, TestLog.Key, ShareBuilder.NewSalt(), visits, journeys, s.Kills, s.Levels, e.State, o);
    }

    public static TheoryData<string> Fixtures() => new() { "befallen-unrest", "cap-nagafen" };

    /// <summary>
    /// A real log, scrubbed (Fixtures/): the character, the groupmate and every pet that spoke ("X told you, 'Attacking ...")
    /// are in it, with chat and a clock time on every line. None of the names and no time of day reach the payload, the units'
    /// facts or the upload.
    /// </summary>
    [Theory]
    [MemberData(nameof(Fixtures))]
    public void ARealLogsNamesAndClockTimesNeverLeave(string fixture)
    {
        var path = fixture == "cap-nagafen" ? TestLog.CapNagafen : TestLog.BefallenUnrest;
        var lines = File.ReadAllLines(path);
        var p = RealPayload(path);
        Assert.NotEmpty(p.Crawls);
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { TestLog.Character, "Groupmate" };
        foreach (var l in lines)
            if (Regex.Match(l, @"^\[[^\]]+\] (\w+) told you, 'Attacking ") is { Success: true } m) names.Add(m.Groups[1].Value);
        Assert.True(names.Count > 2, "no pet found in the fixture, so the check below would look only for the character");
        if (fixture == "cap-nagafen") Assert.Contains(lines, l => l.Contains("Groupmate", StringComparison.Ordinal));

        var units = ShareUnits.From(p);

        var sent = new List<(string What, string Json)> { ("payload", JsonSerializer.Serialize(p, ShareClient.Json)) };
        sent.AddRange(units.Select(u => ($"{u.Kind} {u.Id} facts", ShareUnits.Unzip(u.Facts))));
        sent.AddRange(ShareUnits.Batches(p, units).Select((b, i) => ($"upload {i + 1}", JsonSerializer.Serialize(b, ShareClient.Json))));

        var problems = new List<string>();
        foreach (var (what, json) in sent)
        {
            foreach (var n in names.Where(n => json.Contains(n, StringComparison.OrdinalIgnoreCase)))
                problems.Add($"{what} holds the name \"{n}\"");
            foreach (Match t in Regex.Matches(json, @"\d{1,2}:\d{2}"))
                problems.Add($"{what} holds a clock time \"{t.Value}\" near: {json.Substring(Math.Max(0, t.Index - 40), Math.Min(80, json.Length - Math.Max(0, t.Index - 40)))}");
        }
        Assert.True(problems.Count == 0, string.Join("\n", problems.Distinct().Take(20)));
    }
}

using System.Text.RegularExpressions;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// Every name a page posts has a handler in C#, and each handler's switch ends in the logging default (docs/specs/fail-loudly.md).
/// The test project can't load the app, so these read the page and the shell's source, like AppPageTests.
/// </summary>
public class PageMessagesHandledTests
{
    private static string App([System.Runtime.CompilerServices.CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src", "EqlPathfinder.App"));
    private static string Read(params string[] p) => File.ReadAllText(Path.Combine([App(), .. p])).Replace("\r\n", "\n"); // CRLF checkouts: Method finds a body's end by "\n    }\n"
    private static IEnumerable<string> Web(string pattern) => Directory.GetFiles(Path.Combine(App(), "web"), pattern, SearchOption.AllDirectories);
    private static HashSet<string> Matches(string text, string pattern) => Regex.Matches(text, pattern).Select(m => m.Groups[1].Value).ToHashSet();
    private static string Method(string src, string signature)
    {
        int i = src.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(i >= 0, signature);
        int next = src.IndexOf("\n    }\n", i, StringComparison.Ordinal);
        return src[i..(next < 0 ? src.Length : next)];
    }

    private static void AllHandled(IEnumerable<string> posted, string handlerSource, string what)
    {
        var cases = Regex.Matches(handlerSource, @"case (""[^""]+""(?:\s+or\s+""[^""]+"")*)").SelectMany(m => Regex.Matches(m.Groups[1].Value, "\"([^\"]+)\"").Select(q => q.Groups[1].Value)).ToHashSet();
        var missing = posted.Where(n => !cases.Contains(n)).Order().ToList();
        Assert.True(missing.Count == 0, $"{what} posted by a page and handled by no case: {string.Join(", ", missing)}");
    }

    [Fact]
    public void EveryMessageTheMainPagesPostHasACase()
    {
        var posted = Web("*.js").SelectMany(f => Matches(File.ReadAllText(f), @"\bpost\(""([A-Za-z]+)""")).ToHashSet();
        Assert.True(posted.Count > 25, "the scan found too few post(...) calls");
        AllHandled(posted, Method(Read("MainWindow.xaml.cs"), "private void OnMessage"), "Message types");
    }

    [Fact]
    public void EveryMessageTheTourPostsHasACase()
    {
        var posted = Matches(File.ReadAllText(Path.Combine(App(), "web", "welcome.html")), @"\bpost\(""([A-Za-z]+)""");
        Assert.True(posted.Count > 8);
        AllHandled(posted, Method(Read("WelcomeWindow.xaml.cs"), "private void OnMessage"), "Tour message types");
    }

    [Fact]
    public void EverySettingKeyThePagesPostHasACase()
    {
        var keys = new HashSet<string>();
        foreach (var f in Web("*.js").Concat(Web("*.html")))
        {
            var t = File.ReadAllText(f);
            keys.UnionWith(Matches(t, @"post\(""setting"",\s*\{\s*key:\s*""([^""$]+)"""));
            keys.UnionWith(Matches(t, @"data-setting(?:-select)?=""([A-Za-z.]+)"""));
            if (f.EndsWith("settings.js")) keys.UnionWith(Matches(t, @"\bseg\(""([A-Za-z.]+)"""));
        }
        Assert.True(keys.Count > 15, "the scan found too few setting keys");
        var apply = Method(Read("App.Settings.cs"), "internal void ApplySetting");
        var overlay = Method(Read("App.Settings.cs"), "private void ApplyOverlaySetting");
        AllHandled(keys.Where(k => !k.StartsWith("overlay.")), apply, "Setting keys");
        Assert.Contains("StartsWith(\"overlay.\"", apply);
        foreach (var k in keys.Where(k => k.StartsWith("overlay.")))
        {
            var what = k.Split('.')[2];
            Assert.True(overlay.Contains($"\"{what}\"") || overlay.Contains("kind.Options"), k);
        }
    }

    [Fact]
    public void EveryActionThePagesPostHasACase()
    {
        var actions = Web("*.js").Concat(Web("*.html")).SelectMany(f => Matches(File.ReadAllText(f), @"data-action=""([A-Za-z]+)""")).ToHashSet();
        Assert.True(actions.Count >= 4);
        AllHandled(actions, Method(Read("App.Settings.cs"), "internal void RunAction"), "Actions");
    }

    [Fact]
    public void TheTourHasNoSecondNameForTheCrawlOverlay()
    {
        Assert.DoesNotMatch(@"case ""overlay(Visible|Size|Mode)""", Read("App.Settings.cs"));
        Assert.DoesNotContain("key: \"overlaySize\"", File.ReadAllText(Path.Combine(App(), "web", "welcome.html")));
    }

    [Theory]
    [InlineData("MainWindow.xaml.cs", "private void OnMessage")]
    [InlineData("WelcomeWindow.xaml.cs", "private void OnMessage")]
    [InlineData("App.Settings.cs", "internal void ApplySetting")]
    [InlineData("App.Settings.cs", "private void ApplyOverlaySetting")]
    [InlineData("App.Settings.cs", "internal void RunAction")]
    public void EachHandlerEndsInTheLoggingDefault(string file, string signature)
    {
        var body = Method(Read(file), signature);
        Assert.Matches(@"default:[^\n]*(AppSettings\.LogUnhandled|LogUnhandled)\(", body);
    }
}

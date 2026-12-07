using System.Text.Json;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Pages;

namespace EqlPathfinder.Engine.Tests;

public class CampaignToPlayTests
{
    private static CampaignRun Run(string state) => new(1, 0, "Human", ["WAR", "CLR", "WIZ"], state, 1, 0, [], []);

    [Theory]
    [InlineData("next", true)]
    [InlineData("planned", true)]
    [InlineData("done", false)]
    [InlineData("leveling", false)]
    public void StillToPlayIsNextOrPlanned(string state, bool toPlay) => Assert.Equal(toPlay, Run(state).ToPlay);

    [Fact]
    public void ThePageIsSentTheRuleAndNoOtherCodeWritesIt()
    {
        Assert.Contains("\"toPlay\":true", JsonSerializer.Serialize(Run("next"), PageJson.Options));
        var src = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Here())!, "..", "..", "src"));
        foreach (var f in Directory.GetFiles(Path.Combine(src, "EqlPathfinder.Engine", "Analysis"), "*.cs").Where(f => !f.EndsWith("CampaignModels.cs")))
            Assert.DoesNotMatch(@"""next""\s+or\s+""planned""", File.ReadAllText(f));
        var js = File.ReadAllText(Path.Combine(src, "EqlPathfinder.App", "web", "js", "campaign.js"));
        Assert.DoesNotMatch(@"""next""\s*\|\|[^;]*""planned""", js);
        Assert.DoesNotMatch(@"state === ""planned""", js);
    }

    private static string Here([System.Runtime.CompilerServices.CallerFilePath] string p = "") => p;
}

namespace EqlPathfinder.Engine.Tests;

public class PageRunsTests
{
    [Fact]
    public async Task AFixtureWhoseRunsFailNamesEachFailedRunAndItsMessage()
    {
        var e = await Assert.ThrowsAnyAsync<Exception>(() => PageRuns.AtOnce(
            h => throw new PageFailed("The browser: first one hung"),
            h => throw new PageFailed("The browser: second one hung")));
        Assert.Contains("run 1 of 2", e.Message);
        Assert.Contains("first one hung", e.Message);
        Assert.Contains("run 2 of 2", e.Message);
        Assert.Contains("second one hung", e.Message);
    }
}

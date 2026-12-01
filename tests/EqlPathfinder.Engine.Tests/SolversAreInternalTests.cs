using System.Reflection;
using EqlPathfinder.Engine.Analysis;

namespace EqlPathfinder.Engine.Tests;

/// <summary>Views read answers (RouteAnswers.RouteFor, Journey...) and never re-solve: the solvers are internal, so the compiler refuses a call from the App, overlay or CLI (docs/model.md).</summary>
public class SolversAreInternalTests
{
    private static readonly Assembly Engine = typeof(RouteAnswers).Assembly;

    [Theory]
    [InlineData("RouteModel")]
    [InlineData("RouteShape")]
    [InlineData("NextRanking")]
    [InlineData("BandCompare")]
    public void SolverTypesAreNotPublic(string name)
    {
        var t = Engine.GetType("EqlPathfinder.Engine.Analysis." + name);
        Assert.NotNull(t);
        Assert.False(t!.IsVisible, $"{name} must stay internal: views read answers, they don't solve");
    }

    [Fact]
    public void AskChainIsNotPublic() =>
        Assert.False(typeof(Ask).GetMethod("Chain", BindingFlags.Public | BindingFlags.Static) != null, "Ask.Chain must stay internal");

    [Fact]
    public void TheAnswersViewsReadStayPublic()
    {
        Assert.True(typeof(RouteAnswers).IsVisible);
        Assert.True(typeof(RouteAnswer).IsVisible);
        Assert.True(typeof(Journey).IsVisible);
        Assert.False(typeof(RouteAnswer).GetProperty("Model", BindingFlags.Public | BindingFlags.Instance) != null);
    }
}

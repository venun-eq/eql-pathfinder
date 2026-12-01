using EqlPathfinder.Engine.Pages;
using Xunit;

namespace EqlPathfinder.Engine.Tests;

/// <summary>The overlay's LAST VISITS row: a long open-world name is cut before " (open world)", which stays whole.</summary>
public class LabelFitTests
{
    // One unit per character, so widths read as lengths.
    private static double Chars(string s) => s.Length;

    [Fact]
    public void ALongNameIsCutOnceWithTheTagWhole()
    {
        var got = LabelFit.CutBeforeTag("Castle of Mistmoore", " (open world)", Chars, 27);
        Assert.Equal("Castle of Mis… (open world)", got);
    }

    [Fact]
    public void ANameThatFitsComesBackWhole() =>
        Assert.Equal("Befallen (open world)", LabelFit.CutBeforeTag("Befallen", " (open world)", Chars, 40));

    [Fact]
    public void ATagWiderThanTheRoomStillEnds() =>
        Assert.Equal("C… (open world)", LabelFit.CutBeforeTag("Castle of Mistmoore", " (open world)", Chars, 5));

    [Fact]
    public void ACutLandingOnASpaceLeavesNoSpaceBeforeTheEllipsis() =>
        Assert.Equal("Castle… (open world)", LabelFit.CutBeforeTag("Castle of Mistmoore", " (open world)", Chars, 21));
}

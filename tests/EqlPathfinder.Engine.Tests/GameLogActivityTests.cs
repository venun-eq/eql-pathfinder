using EqlPathfinder.Engine.IO;
using Xunit;

namespace EqlPathfinder.Engine.Tests;

public class GameLogActivityTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("gamelog").FullName;
    private static readonly DateTime Now = new(2026, 11, 30, 12, 0, 0);

    private void Write(string name, TimeSpan age)
    {
        var p = Path.Combine(_dir, name);
        File.WriteAllText(p, "x");
        File.SetLastWriteTime(p, Now - age);
    }

    [Fact]
    public void AFreshLogCountsAsTheGameRunning()
    {
        Write("eqlog_Venun_oggok.txt", TimeSpan.FromMinutes(2));
        Assert.True(GameLogActivity.IsFresh(_dir, Now));
    }

    [Fact]
    public void AStaleOrMissingLogDoesNotCount()
    {
        Assert.False(GameLogActivity.IsFresh(_dir, Now));
        Write("eqlog_Venun_oggok.txt", TimeSpan.FromMinutes(20));
        Assert.False(GameLogActivity.IsFresh(_dir, Now));
        Assert.False(GameLogActivity.IsFresh(Path.Combine(_dir, "nope"), Now));
        Assert.False(GameLogActivity.IsFresh(null, Now));
    }

    [Fact]
    public void OtherFilesDoNotCount()
    {
        Write("notes.txt", TimeSpan.FromSeconds(5));
        Write("eqlog_Venun_oggok.txt.bak", TimeSpan.FromSeconds(5));
        Assert.False(GameLogActivity.IsFresh(_dir, Now));
    }

    [Fact]
    public void ALogWrittenBeforeEqgameWasLastSeenDoesNotCount()
    {
        Write("eqlog_Venun_oggok.txt", TimeSpan.FromSeconds(30));
        Assert.False(GameLogActivity.IsFresh(_dir, Now, Now - TimeSpan.FromSeconds(3)));
        Assert.True(GameLogActivity.IsFresh(_dir, Now, Now - TimeSpan.FromMinutes(1)));
        Assert.True(GameLogActivity.IsFresh(_dir, Now, null));
    }

    public void Dispose() => Directory.Delete(_dir, true);
}

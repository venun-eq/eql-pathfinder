namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// The one fixed clock for every test that builds a clock-reading service (TrackerService...). A test that leaves the
/// real clock in moves with the day it runs: Kunark's cap (12-08) turns a level-50 fixture from "at the cap" to "5 below it",
/// and a log built from DateTime.Now crosses midnight at some hours. <see cref="TheTestsFixedClockGuardTests"/> refuses a
/// <c>new TrackerService(</c> without one. Set <see cref="Now"/> to move it within a test.
/// </summary>
internal sealed class FixedClock(DateTime now) : TimeProvider
{
    /// <summary>A day after every checked-in fixture and before Kunark: the default for a test whose log has no day of its own.</summary>
    public static readonly DateTime Day = new(2026, 11, 24, 12, 0, 0);

    public DateTime Now = now;
    public override DateTimeOffset GetUtcNow() => new DateTimeOffset(Now, TimeZoneInfo.Local.GetUtcOffset(Now)).ToUniversalTime();
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Local;
}

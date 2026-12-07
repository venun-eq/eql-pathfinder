using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>
/// How a zone was played, for History → Visits' Way column and buttons (docs/specs/visit-ways.md): "raid", "open" (a stay outside
/// any instance), "crawl" (the instance said it was completed) or "instance" (a respawning instance, or a crawl left before it
/// completed: the log doesn't say which). Apart from <see cref="VisitKinds"/>, which says how the visit is judged.
/// </summary>
public static class VisitWays
{
    public const string Raid = "raid", Open = "open", Crawl = "crawl", Instance = "instance";

    public static string Of(VisitStats s) => Of(s.Raid, s.OpenWorld, s.Completed);

    public static string Of(bool raid, bool openWorld, bool completed) =>
        raid ? Raid : openWorld ? Open : completed ? Crawl : Instance;
}

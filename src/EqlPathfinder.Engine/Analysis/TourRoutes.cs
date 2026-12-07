using EqlPathfinder.Engine.Community;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>One of the tour's three choices: its route's hours and Major-eq, from 1 to <see cref="TourRoutes.To"/>.</summary>
public sealed record TourChoice(string Choice, double Hours, double T5);

/// <summary>
/// The numbers on the tour's How you level cards (docs/specs/routes-words-pass.md line 5): Most motes, Balanced and Fastest solved from the players who share alone,
/// with no XP penalty, from level 1 to the highest level they cover without a hole. Null when they cover no level, or a route can't be made across them.
/// </summary>
public sealed record TourRoutes(int To, IReadOnlyList<TourChoice> Choices)
{
    /// <summary>The shared file's numbers as the route reads them (instances and open world, solo and grouped together), or null with no file.</summary>
    public static TourRoutes? Of(CommunityData? community, double fragmentValue, IReadOnlyList<int> farmed) =>
        community?.For("all", "either", fragmentValue) is { } view ? Of(RouteModel.Cells([], view.Ask.Places), farmed) : null;

    public static TourRoutes? Of(IReadOnlyList<RouteCell> cells, IReadOnlyList<int> farmed)
    {
        var covered = cells.Select(c => c.Level).ToHashSet();
        int top = 0;
        while (covered.Contains(top + 1)) top++;
        if (top < 1) return null;
        int to = top + 1;
        var choices = new List<TourChoice>();
        foreach (var word in new[] { RoutePrefs.MostMotes, RoutePrefs.Balanced, RoutePrefs.Fastest })
        {
            var inputs = new RouteInputs
            {
                From = 1,
                To = to,
                FarmRate = TrackerOptions.DefaultFarmRate,
                Farmed = farmed.Order().ToList(),
                CellsRevision = "tour",
                Cells = cells,
                Choice = word,
                FitToken = false,
                Try = false,
            };
            var answer = RouteAnswers.RouteFor(inputs);
            if (answer.Route.Plan.Gaps.Count > 0 || answer.Hours <= 0) return null;
            choices.Add(new TourChoice(word, answer.Hours, answer.T5));
        }
        return new TourRoutes(to, choices);
    }
}

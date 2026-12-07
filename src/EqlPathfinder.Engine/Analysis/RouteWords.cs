namespace EqlPathfinder.Engine.Analysis;

/// <summary>The words about a route that are worked out once, here, so no page rounds or words them again (docs/specs/route-one-answer.md "What the player sees").</summary>
public static class RouteWords
{
    /// <summary>Minutes as a player reads them (docs/specs/even-and-durations.md, the same words as core.js's span): "under 1 min", "14 min", "1.5 h", "1,240 h".</summary>
    public static string Minutes(int minutes)
    {
        if (minutes < 1) return "under 1 min";
        if (minutes < 60) return $"{minutes} min";
        double h = minutes / 60.0;
        return Math.Round(h, 1, MidpointRounding.AwayFromZero) < 100 ? $"{h.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)} h" : $"{Math.Round(h, MidpointRounding.AwayFromZero).ToString("N0", System.Globalization.CultureInfo.InvariantCulture)} h";
    }

    /// <summary>
    /// The token's cost on a card: "+14 min · −29 Major-eq for the token", "5 min quicker · −29 Major-eq with the token", "−29 Major-eq for the token".
    /// Under a minute counts as no time; null when both parts round to nothing (a thing that costs nothing says nothing).
    /// </summary>
    public static string? TokenLine(double hours, double t5)
    {
        int minutes = (int)Math.Round(hours * 60), t = (int)Math.Round(t5);
        if (minutes == 0 && t == 0) return null;
        string tWords = t == 0 ? "" : $"{(t < 0 ? "−" : "+")}{Math.Abs(t)} Major-eq";
        if (minutes == 0) return $"{tWords} for the token";
        if (minutes > 0) return $"+{Minutes(minutes)}{(tWords == "" ? "" : " · " + tWords)} for the token";
        return $"{Minutes(-minutes)} quicker{(tWords == "" ? "" : " · " + tWords)} with the token";
    }

    /// <summary>What the switch "Fit the rest into this relevel" adds after its label: "+14 min", "5 min quicker", "no extra time".</summary>
    public static string SwitchWords(double hours)
    {
        int minutes = (int)Math.Round(hours * 60);
        return minutes > 0 ? $"+{Minutes(minutes)}" : minutes < 0 ? $"{Minutes(-minutes)} quicker" : "no extra time";
    }
}

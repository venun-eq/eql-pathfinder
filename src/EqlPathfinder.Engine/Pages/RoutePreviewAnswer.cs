using System.Text.Json;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Live;

namespace EqlPathfinder.Engine.Pages;

/// <summary>
/// Ask's answer to a <c>routePreview</c> message (docs/specs/route-preview-and-use.md): always the page's own key, and the route the
/// pick would give, or null when the engine's check refuses it or the pick can't be read.
/// </summary>
public static class RoutePreviewAnswer
{
    /// <summary>The whole answer, <c>{kind: "routePreview", route, key}</c>, for the message as the page posted it.</summary>
    public static object For(TrackerService s, string message)
    {
        string? key = null;
        RoutePrefs? asked = null;
        int? from = null, to = null;
        try
        {
            using var doc = JsonDocument.Parse(message);
            var m = doc.RootElement;
            key = m.TryGetProperty("key", out var k) && k.ValueKind == JsonValueKind.String ? k.GetString() : null;
            asked = m.TryGetProperty("route", out var r) ? r.Deserialize<RoutePrefs>(PageJson.Query) : null;
            // A range is whole numbers or nothing: one that is not reads as an end the engine refuses (0), so the answer is no route.
            int? End(string name) => !m.TryGetProperty(name, out var e) || e.ValueKind == JsonValueKind.Null ? null : e.ValueKind == JsonValueKind.Number && e.TryGetInt32(out var n) ? n : 0;
            from = End("from"); to = End("to");
        }
        catch (JsonException) { }
        return new { kind = "routePreview", route = s.RoutePreview(asked, from, to), key };   // the same check Use makes: a refused pick has no route
    }
}

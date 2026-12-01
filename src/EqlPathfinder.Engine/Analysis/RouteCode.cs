using System.Text.Json;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>
/// A route's code (docs/specs/route-one-answer.md D4): the choices in force and a version, never the solved route, a relevel's key, a name or a time.
/// Made and read on this PC; nothing shows, copies or sends it yet.
/// </summary>
public static class RouteCode
{
    public const int Version = 1;
    public const int MaxLength = 2000;

    /// <summary>Canonical JSON in a fixed order: <c>{"v":1,"choice":"balanced","switchLevel":null,"pins":[{"place":"Kedge Keep","difficulty":3}],"fitToken":true}</c>.</summary>
    public static string Encode(RoutePrefs inForce) => inForce.Try
        ? JsonSerializer.Serialize(new
        {
            v = Version,
            choice = inForce.Choice,
            switchLevel = inForce.SwitchLevel,
            pins = (inForce.Pins ?? []).Select(p => new { place = p.Place, difficulty = p.Difficulty }).ToList(),
            fitToken = inForce.FitToken,
        })
        : JsonSerializer.Serialize(new   // the try switch is in the code only when it is off (a code without it means on)
        {
            v = Version,
            choice = inForce.Choice,
            switchLevel = inForce.SwitchLevel,
            pins = (inForce.Pins ?? []).Select(p => new { place = p.Place, difficulty = p.Difficulty }).ToList(),
            fitToken = inForce.FitToken,
            @try = false,
        });

    /// <summary>The choices a code holds, after the engine's one check (<see cref="RoutePrefs.Check"/>); null for a higher version, a word this version doesn't know, anything the check refuses or text over 2,000 characters.</summary>
    public static RoutePrefs? Decode(string? code, int cap)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length > MaxLength) return null;
        try
        {
            using var doc = JsonDocument.Parse(code);
            var m = doc.RootElement;
            if (m.ValueKind != JsonValueKind.Object || !m.TryGetProperty("v", out var v) || v.ValueKind != JsonValueKind.Number || v.GetInt32() is < 1 or > Version) return null;
            if (!m.TryGetProperty("choice", out var c) || c.ValueKind != JsonValueKind.String) return null;
            int? level = m.TryGetProperty("switchLevel", out var sl) && sl.ValueKind == JsonValueKind.Number ? sl.GetInt32() : null;
            var pins = new List<RoutePin>();
            if (m.TryGetProperty("pins", out var ps))
            {
                if (ps.ValueKind != JsonValueKind.Array) return null;
                foreach (var p in ps.EnumerateArray())
                {
                    if (p.ValueKind != JsonValueKind.Object || !p.TryGetProperty("place", out var pl) || pl.ValueKind != JsonValueKind.String) return null;
                    int? d = p.TryGetProperty("difficulty", out var pd) && pd.ValueKind == JsonValueKind.Number ? pd.GetInt32() : null;
                    pins.Add(new RoutePin(pl.GetString()!, d));
                }
            }
            bool fit = !m.TryGetProperty("fitToken", out var ft) || ft.ValueKind != JsonValueKind.False;
            bool tries = !m.TryGetProperty("try", out var tr) || tr.ValueKind != JsonValueKind.False;
            return RoutePrefs.Check(new RoutePrefs { Choice = c.GetString()!, SwitchLevel = level, Pins = pins, FitToken = fit, Try = tries }, cap);
        }
        catch (JsonException) { return null; }
        catch (FormatException) { return null; }
        catch (InvalidOperationException) { return null; }
    }
}

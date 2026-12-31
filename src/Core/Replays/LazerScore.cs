using System.Globalization;
using System.Text.Json;

namespace Rekliq.Core.Replays;

public sealed record LazerScore(PlayMods Mods, double? Accuracy)
{
    private static readonly Dictionary<string, int> Points = new()
    {
        ["great"] = 300, ["ok"] = 100, ["meh"] = 50, ["miss"] = 0,
        ["slider_tail_hit"] = 150, ["large_tick_hit"] = 30, ["small_tick_hit"] = 10
    };

    private static readonly Dictionary<string, Mods> Known = new()
    {
        ["EZ"] = Replays.Mods.Easy, ["HR"] = Replays.Mods.HardRock, ["HD"] = Replays.Mods.Hidden, ["FL"] = Replays.Mods.Flashlight,
        ["DT"] = Replays.Mods.DoubleTime, ["NC"] = Replays.Mods.DoubleTime | Replays.Mods.Nightcore,
        ["HT"] = Replays.Mods.HalfTime, ["DC"] = Replays.Mods.HalfTime
    };

    public static LazerScore Parse(byte[] compressed)
    {
        using var json = JsonDocument.Parse(ReplayData.Decompress(compressed));
        var root = json.RootElement;
        return new LazerScore(ReadMods(root), ReadAccuracy(root));
    }

    private static PlayMods ReadMods(JsonElement root)
    {
        var flags = Replays.Mods.None;
        double? speed = null;
        double? rate = null;
        var text = "";
        if (root.TryGetProperty("mods", out var mods) && mods.ValueKind == JsonValueKind.Array)
        {
            foreach (var mod in mods.EnumerateArray())
            {
                var name = mod.TryGetProperty("acronym", out var acronym) ? acronym.GetString() ?? "" : "";
                flags |= Known.GetValueOrDefault(name);
                text += name;
                if (Setting(mod, "approach_rate") is { } value) rate = value;
                if (Setting(mod, "speed_change") is not { } change) continue;
                speed = change;
                text += change.ToString("0.##", CultureInfo.InvariantCulture) + "x";
            }
        }

        return new PlayMods(flags, speed ?? flags.SpeedRate(), rate, text);
    }

    private static double? Setting(JsonElement mod, string name) =>
        mod.TryGetProperty("settings", out var settings) && settings.ValueKind == JsonValueKind.Object
        && settings.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number
            ? value.GetDouble()
            : null;

    private static double? ReadAccuracy(JsonElement root)
    {
        var best = Sum(root, "maximum_statistics");
        return best > 0 ? Math.Clamp(Sum(root, "statistics") / best, 0, 1) : null;
    }

    private static double Sum(JsonElement root, string name) =>
        root.TryGetProperty(name, out var statistics) && statistics.ValueKind == JsonValueKind.Object
            ? statistics.EnumerateObject()
                .Where(x => x.Value.ValueKind == JsonValueKind.Number)
                .Sum(x => (double)Points.GetValueOrDefault(x.Name) * x.Value.GetInt32())
            : 0;
}

using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Rekliq.Core.Osu;

public static class OsuFile
{
    public static Beatmap? FindIn(string folder, string hash)
    {
        foreach (var path in Directory.EnumerateFiles(folder, "*.osu", SearchOption.AllDirectories))
        {
            var bytes = File.ReadAllBytes(path);
            if (Convert.ToHexString(MD5.HashData(bytes)).Equals(hash, StringComparison.OrdinalIgnoreCase))
            {
                var file = Path.Combine(Path.GetFileName(folder), Path.GetRelativePath(folder, path));
                return Parse(Encoding.UTF8.GetString(bytes), hash) with { File = file };
            }
        }

        return null;
    }

    public static MapTiming ReadTiming(string text)
    {
        var section = string.Empty;
        double? rate = null;
        double? difficulty = null;
        double? first = null;

        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (line.StartsWith('[') && line.EndsWith(']')) section = line;
            else if (section == "[Difficulty]" && line.StartsWith("ApproachRate:")) rate = Number(line[13..]);
            else if (section == "[Difficulty]" && line.StartsWith("OverallDifficulty:")) difficulty = Number(line[18..]);
            else if (section == "[HitObjects]")
            {
                var parts = line.Split(',');
                if (parts.Length > 2 && Number(parts[2]) is { } time) first = Math.Min(first ?? time, time);
            }
        }

        var approachRate = Math.Clamp(rate ?? difficulty ?? MapTiming.Unknown.ApproachRate, 0, 10);
        return new MapTiming(TimeSpan.FromMilliseconds(first ?? 0), approachRate);
    }

    private static double? Number(string text) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : null;

    public static Beatmap Parse(string text, string hash)
    {
        var values = new Dictionary<string, string>();
        var section = string.Empty;
        double last = 0;

        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                section = line;
            }
            else if (section == "[Metadata]" && line.IndexOf(':') is > 0 and var split)
            {
                values[line[..split].Trim()] = line[(split + 1)..].Trim();
            }
            else if (section == "[HitObjects]")
            {
                var parts = line.Split(',');
                if (parts.Length > 2 && double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var time))
                    last = Math.Max(last, time);
            }
        }

        return new Beatmap(hash, values.GetValueOrDefault("Artist", ""), values.GetValueOrDefault("Title", ""),
            values.GetValueOrDefault("Version", ""), TimeSpan.FromMilliseconds(last));
    }
}

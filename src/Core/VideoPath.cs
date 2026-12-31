namespace Rekliq.Core;

public static class VideoPath
{
    private const int MaxNameLength = 120;

    public static string Create(string folder, string name)
    {
        var clean = SafeName(name);
        var path = Path.Combine(folder, clean + ".mp4");
        for (var number = 2; File.Exists(path); number++) path = Path.Combine(folder, $"{clean} ({number}).mp4");
        return path;
    }

    public static string SafeName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var clean = string.Concat(name.Select(x => invalid.Contains(x) ? ' ' : x));
        clean = string.Join(' ', clean.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (clean.Length > MaxNameLength) clean = clean[..MaxNameLength];
        clean = clean.TrimEnd('.', ' ');
        return clean.Length > 0 ? clean : "replay";
    }
}

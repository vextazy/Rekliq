using System.Runtime.Versioning;
using Microsoft.Win32;

namespace Rekliq.Core.Osu;

public sealed class OsuInstallation
{
    public OsuInstallation(string root)
    {
        Root = Path.GetFullPath(root);
        SongsFolder = FindSongsFolder(Root);
    }

    public string Root { get; }
    public string SongsFolder { get; }
    public string SkinsFolder => Path.Combine(Root, "Skins");
    public string ReplaysFolder => Path.Combine(Root, "Replays");
    public string DatabasePath => Path.Combine(Root, "osu!.db");

    public static bool IsValid(string? root) =>
        !string.IsNullOrWhiteSpace(root) && File.Exists(Path.Combine(root, "osu!.exe"));

    public static OsuInstallation? Detect(string? preferred)
    {
        var candidates = new List<string?> { preferred };
        if (OperatingSystem.IsWindows()) candidates.Add(FromRegistry());
        candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "osu!"));

        var root = candidates.FirstOrDefault(IsValid);
        return root is null ? null : new OsuInstallation(root);
    }

    public IReadOnlyList<string> FindSkins() =>
        Directory.Exists(SkinsFolder)
            ? Directory.EnumerateDirectories(SkinsFolder).Select(x => Path.GetFileName(x)).Order(StringComparer.OrdinalIgnoreCase).ToList()
            : [];

    [SupportedOSPlatform("windows")]
    private static string? FromRegistry()
    {
        using var key = Registry.ClassesRoot.OpenSubKey(@"osu!\shell\open\command");
        var command = key?.GetValue(null) as string;
        var parts = command?.Split('"', StringSplitOptions.RemoveEmptyEntries);
        return parts is { Length: > 0 } ? Path.GetDirectoryName(parts[0]) : null;
    }

    private static string FindSongsFolder(string root)
    {
        const string key = "BeatmapDirectory";
        var configs = Directory.Exists(root)
            ? new DirectoryInfo(root).EnumerateFiles("osu!.*.cfg").OrderByDescending(x => x.LastWriteTimeUtc)
            : Enumerable.Empty<FileInfo>();

        foreach (var config in configs)
        {
            foreach (var line in File.ReadLines(config.FullName))
            {
                var split = line.IndexOf('=');
                if (split < 0 || line[..split].Trim() != key) continue;
                var value = line[(split + 1)..].Trim();
                if (value.Length > 0) return Path.GetFullPath(Path.Combine(root, value));
            }
        }

        return Path.Combine(root, "Songs");
    }
}

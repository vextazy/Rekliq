namespace Rekliq.Core.Osu;

public sealed class FolderMaps(string songsFolder, string? databasePath) : IMapSource
{
    private Dictionary<string, Beatmap>? maps;
    private DateTime databaseTime;

    public Beatmap? Find(string hash, CancellationToken cancel)
    {
        maps ??= Load();
        if (maps.TryGetValue(hash, out var known)) return known;
        if (!Directory.Exists(songsFolder)) return null;

        foreach (var folder in new DirectoryInfo(songsFolder).EnumerateDirectories())
        {
            cancel.ThrowIfCancellationRequested();
            if (folder.LastWriteTimeUtc < databaseTime && folder.CreationTimeUtc < databaseTime) continue;
            if (OsuFile.FindIn(folder.FullName, hash) is not { } map) continue;
            maps[hash] = map;
            return map;
        }

        return null;
    }

    public IReadOnlyList<GameFile> FilesOf(Beatmap map)
    {
        var folder = Path.GetDirectoryName(Path.Combine(songsFolder, map.File))!;
        return Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
            .Select(x => new GameFile(Path.GetRelativePath(folder, x), x))
            .ToList();
    }

    private Dictionary<string, Beatmap> Load()
    {
        try
        {
            if (databasePath is null) return [];
            var result = OsuDatabase.Read(databasePath);
            databaseTime = File.GetLastWriteTimeUtc(databasePath);
            return result;
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            databaseTime = DateTime.MinValue;
            return [];
        }
    }
}

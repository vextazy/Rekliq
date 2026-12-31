using System.Text;

namespace Rekliq.Core.Osu;

public enum SkinSource
{
    BuiltIn,
    Stable,
    Lazer
}

public sealed record SkinRef(string Name, SkinSource Source)
{
    private const string LazerPrefix = "lazer/";
    public static readonly SkinRef Default = new("default", SkinSource.BuiltIn);

    public string Id => Source == SkinSource.Lazer ? LazerPrefix + Name : Name;
}

public sealed record PreparedMap(Beatmap Beatmap, MapTiming Timing);

public sealed class GameLibrary
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly string workFolder;
    private readonly string ownMaps;
    private readonly IReadOnlyList<IMapSource> sources;

    public GameLibrary(OsuInstallation? stable, LazerInstallation? lazer, string dataFolder)
    {
        Stable = stable;
        Lazer = lazer;
        workFolder = WorkFolder(dataFolder);
        ownMaps = Path.Combine(dataFolder, "Maps");
        DownloadFolder = stable?.SongsFolder ?? ownMaps;

        var found = new List<IMapSource>();
        if (stable is not null) found.Add(new FolderMaps(stable.SongsFolder, stable.DatabasePath));
        if (lazer is not null) found.Add(lazer);
        found.Add(new FolderMaps(ownMaps, null));
        sources = found;
    }

    public OsuInstallation? Stable { get; }
    public LazerInstallation? Lazer { get; }
    public string DownloadFolder { get; }
    public string? ReplaysFolder => Stable?.ReplaysFolder ?? Lazer?.ExportsFolder;

    public static string SongsFolder(string dataFolder) => Path.Combine(WorkFolder(dataFolder), "Songs");

    public static void ClearWork(string dataFolder) => FileCleanup.TryDeleteFolder(WorkFolder(dataFolder));

    public async Task<PreparedMap?> FindAsync(string hash, CancellationToken cancel = default)
    {
        await gate.WaitAsync(cancel);
        try
        {
            return await Task.Run(() => Find(hash, cancel), cancel);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task ImportAsync(string archive, CancellationToken cancel = default)
    {
        await gate.WaitAsync(cancel);
        try
        {
            await Task.Run(() => MapArchive.Import(archive, ownMaps, Path.Combine(workFolder, "Import")), cancel);
        }
        finally
        {
            gate.Release();
        }
    }

    public IReadOnlyList<SkinRef> FindSkins() =>
    [
        .. (Stable?.FindSkins() ?? []).Select(x => new SkinRef(x, SkinSource.Stable)),
        .. (Lazer?.FindSkins() ?? []).Select(x => new SkinRef(x, SkinSource.Lazer))
    ];

    public string SkinsFolder(SkinRef skin) =>
        skin.Source == SkinSource.Stable && Stable is not null ? Stable.SkinsFolder : Path.Combine(workFolder, "Skins");

    public string SkinFolderName(SkinRef skin) => skin.Source == SkinSource.Lazer ? VideoPath.SafeName(skin.Name) : skin.Name;

    public async Task PrepareSkinAsync(SkinRef skin, CancellationToken cancel = default)
    {
        if (skin.Source != SkinSource.Lazer || Lazer is null) return;
        await gate.WaitAsync(cancel);
        try
        {
            var target = Path.Combine(SkinsFolder(skin), SkinFolderName(skin));
            if (!Directory.Exists(target)) await Task.Run(() => GameFiles.Gather(Lazer.SkinFiles(skin.Name), target), cancel);
        }
        finally
        {
            gate.Release();
        }
    }

    private static string WorkFolder(string dataFolder) => Path.Combine(dataFolder, "Work");

    private PreparedMap? Find(string hash, CancellationToken cancel)
    {
        foreach (var source in sources)
        {
            if (source.Find(hash, cancel) is not { } map) continue;
            var name = Path.GetFileName(map.File);
            var folder = Path.Combine(workFolder, "Songs", hash);
            var file = Path.Combine(folder, name);
            try
            {
                if (!File.Exists(file)) GameFiles.Gather(source.FilesOf(map).Where(x => Belongs(x, name)), folder);
                if (File.Exists(file)) return new PreparedMap(map, OsuFile.ReadTiming(File.ReadAllText(file, Encoding.UTF8)));
            }
            catch (DirectoryNotFoundException)
            {
            }
        }

        return null;
    }

    private static bool Belongs(GameFile file, string map) =>
        !file.Name.EndsWith(".osu", StringComparison.OrdinalIgnoreCase) || Path.GetFileName(file.Name) == map;
}

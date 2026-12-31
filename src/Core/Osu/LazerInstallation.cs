using System.Text;
using Realms;
using Realms.Exceptions;

namespace Rekliq.Core.Osu;

public sealed class LazerInstallation(string root, string copyPath) : IMapSource
{
    private const string DatabaseName = "client.realm";
    private readonly object sync = new();
    private readonly Dictionary<string, IReadOnlyList<GameFile>> files = [];
    private static readonly TimeSpan CopyAge = TimeSpan.FromMinutes(1);
    private DateTime copiedTime;
    private DateTime copiedAt;

    public string Root { get; } = Path.GetFullPath(root);
    public string ExportsFolder => Path.Combine(Root, "exports");

    public static bool IsValid(string? root) =>
        !string.IsNullOrWhiteSpace(root) && File.Exists(Path.Combine(root, DatabaseName));

    public static string? Detect(string? preferred)
    {
        var usual = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "osu");
        return new[] { preferred, MovedFrom(usual), usual }.FirstOrDefault(IsValid);
    }

    public Beatmap? Find(string hash, CancellationToken cancel)
    {
        if (Lookup(hash, cancel) is { } map) return map;
        if (DateTime.UtcNow - copiedAt < CopyAge) return null;
        copiedTime = default;
        return Lookup(hash, cancel);
    }

    private Beatmap? Lookup(string hash, CancellationToken cancel) => Read(realm =>
    {
        foreach (var map in realm.DynamicApi.All("Beatmap").Filter("MD5Hash ==[c] $0", hash))
        {
            cancel.ThrowIfCancellationRequested();
            if (map.DynamicApi.Get<IRealmObjectBase?>("BeatmapSet") is not { } set) continue;
            var content = map.DynamicApi.Get<string?>("Hash");
            var all = FilesOf(set);
            if (content is null) continue;
            if (all.FirstOrDefault(x => Path.GetFileName(x.Path) == content) is not { } file || !File.Exists(file.Path)) continue;
            files[hash] = all;
            return OsuFile.Parse(File.ReadAllText(file.Path, Encoding.UTF8), hash) with { File = file.Name };
        }

        return null;
    });

    public IReadOnlyList<GameFile> FilesOf(Beatmap map) => files.GetValueOrDefault(map.Hash) ?? [];

    public IReadOnlyList<string> FindSkins() => Read(realm => Skins(realm)
        .Select(x => x.DynamicApi.Get<string?>("Name") ?? "")
        .Where(x => x.Length > 0)
        .Distinct()
        .Order(StringComparer.OrdinalIgnoreCase)
        .ToList()) ?? [];

    public IReadOnlyList<GameFile> SkinFiles(string name) => Read(realm =>
        Skins(realm).FirstOrDefault(x => x.DynamicApi.Get<string?>("Name") == name) is { } skin ? FilesOf(skin) : null) ?? [];

    private static IEnumerable<IRealmObject> Skins(Realm realm) =>
        realm.DynamicApi.All("Skin").Filter("Protected == false AND DeletePending == false").AsEnumerable();

    private IReadOnlyList<GameFile> FilesOf(IRealmObjectBase owner)
    {
        var result = new List<GameFile>();
        foreach (var usage in owner.DynamicApi.GetList<IRealmObjectBase>("Files"))
        {
            var name = usage.DynamicApi.Get<string?>("Filename");
            var hash = usage.DynamicApi.Get<IRealmObjectBase?>("File")?.DynamicApi.Get<string?>("Hash");
            if (string.IsNullOrEmpty(name) || hash is not { Length: > 2 }) continue;
            result.Add(new GameFile(name, Path.Combine(Root, "files", hash[..1], hash[..2], hash)));
        }

        return result;
    }

    private T? Read<T>(Func<Realm, T?> read) where T : class
    {
        lock (sync)
        {
            try
            {
                CopyDatabase();
                using var realm = Realm.GetInstance(new RealmConfiguration(copyPath) { IsReadOnly = true, IsDynamic = true });
                return read(realm);
            }
            catch (Exception e) when (e is RealmException or IOException or UnauthorizedAccessException
                or ArgumentException or InvalidOperationException)
            {
                copiedTime = default;
                return null;
            }
        }
    }

    // Work on a copy, so the real database is never locked or changed while osu! is running.
    private void CopyDatabase()
    {
        var source = Path.Combine(Root, DatabaseName);
        var time = File.GetLastWriteTimeUtc(source);
        if (time == copiedTime && File.Exists(copyPath)) return;

        Directory.CreateDirectory(Path.GetDirectoryName(copyPath)!);
        using (var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        using (var output = File.Create(copyPath))
        {
            input.CopyTo(output);
        }

        copiedTime = time;
        copiedAt = DateTime.UtcNow;
    }

    private static string? MovedFrom(string usual)
    {
        const string key = "FullPath";
        try
        {
            return File.ReadLines(Path.Combine(usual, "storage.ini"))
                .Select(x => x.Split('=', 2))
                .Where(x => x.Length == 2 && x[0].Trim() == key)
                .Select(x => x[1].Trim())
                .FirstOrDefault();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}

namespace Rekliq.Core.Osu;

public sealed record GameFile(string Name, string Path);

public interface IMapSource
{
    Beatmap? Find(string hash, CancellationToken cancel);

    IReadOnlyList<GameFile> FilesOf(Beatmap map);
}

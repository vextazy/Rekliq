using Rekliq.Core;

namespace Rekliq.App.Services;

public sealed record SavedReplay(string File, double? Start = null, double? End = null, string? Video = null);

public sealed record SavedQueue
{
    public IReadOnlyList<SavedReplay> Waiting { get; init; } = [];
    public IReadOnlyList<SavedReplay> Finished { get; init; } = [];
}

public sealed class QueueStore(string path)
{
    public SavedQueue Load()
    {
        var saved = JsonFile.Load<SavedQueue>(path);
        return new SavedQueue { Waiting = Valid(saved.Waiting), Finished = Valid(saved.Finished) };
    }

    public void Delete() => FileCleanup.TryDelete(path);

    public void Save(SavedQueue queue) => JsonFile.Save(path, queue);

    private static List<SavedReplay> Valid(IEnumerable<SavedReplay?>? replays) =>
        replays?.OfType<SavedReplay>().Where(x => !string.IsNullOrWhiteSpace(x.File)).ToList() ?? [];
}

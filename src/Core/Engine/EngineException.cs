namespace Rekliq.Core.Engine;

public enum EngineError
{
    Missing,
    BeatmapNotFound,
    ReplayDamaged,
    Encoder,
    DiskFull,
    Failed
}

public sealed class EngineException(EngineError error, string details = "") : Exception(details.Length > 0 ? details : error.ToString())
{
    public EngineError Error { get; } = error;
}

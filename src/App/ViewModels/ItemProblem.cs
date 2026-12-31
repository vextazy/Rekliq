using System.ComponentModel;
using System.Text.Json;
using Rekliq.Core;
using Rekliq.Core.Engine;

namespace Rekliq.App.ViewModels;

public enum ItemProblem
{
    None,
    MapNotOnline,
    MapNotDownloaded,
    DownloadsOff,
    WrongMode,
    ReplayGone,
    ReplayDamaged,
    DiskFull,
    CannotSave,
    GraphicsCard,
    Unknown
}

public static class Problems
{
    public static bool IsRenderError(Exception error) =>
        error is EngineException or IOException or UnauthorizedAccessException or Win32Exception;

    public static bool IsExpected(Exception error) =>
        IsRenderError(error) || error is InvalidDataException or HttpRequestException or OperationCanceledException or JsonException;

    public static ItemProblem OfDownload(Exception error, string folder) =>
        IsDiskFull(error, folder) ? ItemProblem.DiskFull : ItemProblem.MapNotDownloaded;

    public static ItemProblem OfRender(Exception error, string replay, params string[] folders)
    {
        if (!File.Exists(replay)) return ItemProblem.ReplayGone;
        if (folders.Any(x => IsDiskFull(error, x))) return ItemProblem.DiskFull;
        return error switch
        {
            EngineException { Error: EngineError.Encoder } => ItemProblem.GraphicsCard,
            EngineException { Error: EngineError.ReplayDamaged } => ItemProblem.ReplayDamaged,
            _ => ItemProblem.Unknown
        };
    }

    public static bool CanSaveTo(string folder)
    {
        try
        {
            Directory.CreateDirectory(folder);
            var file = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".tmp");
            using var probe = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return false;
        }
    }

    private static bool IsDiskFull(Exception error, string folder) =>
        error is EngineException { Error: EngineError.DiskFull } || DiskSpace.IsFull(error) || DiskSpace.IsLow(folder);
}

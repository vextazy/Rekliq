namespace Rekliq.App.Services;

public interface IDialogs
{
    Task<IReadOnlyList<string>> PickReplaysAsync(string title, string? startFolder);
    Task<string?> PickFolderAsync(string title, string? startFolder);
    Task<bool> CopyAsync(string text);
}

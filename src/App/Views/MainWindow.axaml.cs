using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Platform.Storage;
using Rekliq.App.Services;
using Rekliq.App.ViewModels;

namespace Rekliq.App.Views;

public sealed partial class MainWindow : Window, IDialogs
{
    private bool canClose;
    private bool quitting;

    public MainWindow()
    {
        InitializeComponent();
        AddHandler(DragDrop.DropEvent, OnDrop);
        _ = new ListReorder(ReplayList, (item, index) => item is ReplayItem replay && Model?.MoveInQueue(replay, index) == true);
        Opened += (_, _) => WindowBorder.Hide(this);
    }

    public event Action<bool>? HiddenChanged;

    private MainViewModel? Model => DataContext as MainViewModel;

    public async Task<IReadOnlyList<string>> PickReplaysAsync(string title, string? startFolder)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = true,
            SuggestedStartLocation = await FolderAsync(startFolder),
            FileTypeFilter = [new FilePickerFileType("osu! (.osr, .osz)") { Patterns = ["*.osr", "*.osz"] }]
        });
        return LocalPaths(files);
    }

    public async Task<string?> PickFolderAsync(string title, string? startFolder)
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = title,
            SuggestedStartLocation = await FolderAsync(startFolder)
        });
        return LocalPaths(folders).FirstOrDefault();
    }

    public async Task<bool> CopyAsync(string text)
    {
        if (Clipboard is null) return false;
        try
        {
            await Clipboard.SetTextAsync(text);
            return true;
        }
        catch (Exception e) when (e is System.Runtime.InteropServices.COMException or TimeoutException or InvalidOperationException)
        {
            return false;
        }
    }

    public void Restore()
    {
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
        HiddenChanged?.Invoke(false);
    }

    public void Quit()
    {
        quitting = true;
        Close();
    }

    protected override async void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        if (canClose || Model is null) return;
        if (e.CloseReason is WindowCloseReason.OSShutdown or WindowCloseReason.ApplicationShutdown)
        {
            canClose = true;
            _ = Model.ShutdownAsync();
            return;
        }

        e.Cancel = true;
        if (Model.IsRendering && !quitting)
        {
            Model.StopClip();
            Hide();
            HiddenChanged?.Invoke(true);
            return;
        }

        quitting = true;
        await Model.ShutdownAsync();
        canClose = true;
        Close();
    }

    private async void OnDrop(object? sender, DragEventArgs e)
    {
        if (Model is null || e.DataTransfer.TryGetFiles() is not { } files) return;
        await Model.AddFilesAsync(LocalPaths(files));
    }

    private async Task<IStorageFolder?> FolderAsync(string? path) =>
        Directory.Exists(path) ? await StorageProvider.TryGetFolderFromPathAsync(path) : null;

    private static List<string> LocalPaths(IEnumerable<IStorageItem> items) =>
        items.Select(x => x.TryGetLocalPath()).OfType<string>().ToList();
}

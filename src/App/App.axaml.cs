using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Rekliq.App.Services;
using Rekliq.App.ViewModels;
using Rekliq.App.Views;
using Rekliq.Core.Engine;
using Rekliq.Core.Osu;

namespace Rekliq.App;

public sealed partial class App : Application
{
    private Tray? tray;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var store = new SettingsStore(Path.Combine(AppInfo.DataFolder, "settings.json"));
            var window = new MainWindow();
            var engine = new ReplayEngine(AppInfo.EngineFolder, GameLibrary.SongsFolder(AppInfo.DataFolder));
            var model = new MainViewModel(store, engine, window, AppInfo.DataFolder);
            window.DataContext = model;
            desktop.MainWindow = window;
            tray = new Tray(this, window, model);
            var notifications = new Notifications();
            notifications.Clicked += () => Dispatcher.UIThread.Post(() =>
            {
                window.Restore();
                if (model.Finished.Count > 0) model.Page = Page.Done;
            });
            model.QueueFinished += (title, text) =>
            {
                if (!window.IsVisible || !window.IsActive) notifications.Show(title, text);
            };
            Dispatcher.UIThread.Post(async () => await model.StartAsync(desktop.Args ?? []));
            _ = Program.Instance?.ListenAsync(files => Dispatcher.UIThread.Post(async () =>
            {
                window.Restore();
                await model.AddFilesAsync(files);
            }));
        }

        base.OnFrameworkInitializationCompleted();
    }
}

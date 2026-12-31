using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;
using Rekliq.App.ViewModels;
using Rekliq.App.Views;

namespace Rekliq.App.Services;

public sealed class Tray
{
    private const int MaxTipLength = 120;
    private readonly TrayIcon icon;
    private readonly NativeMenuItem open = new();
    private readonly NativeMenuItem quit = new();
    private readonly MainViewModel model;

    public Tray(Application app, MainWindow window, MainViewModel model)
    {
        this.model = model;
        icon = new TrayIcon
        {
            Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://Rekliq/Assets/app.ico"))),
            Menu = new NativeMenu { open, quit },
            IsVisible = false
        };
        icon.Clicked += (_, _) => window.Restore();
        open.Click += (_, _) => window.Restore();
        quit.Click += (_, _) => window.Quit();
        window.HiddenChanged += hidden => icon.IsVisible = hidden;
        model.PropertyChanged += OnModelChanged;
        TrayIcon.SetIcons(app, [icon]);
        Refresh();
    }

    private void OnModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.TrayText) or nameof(MainViewModel.IsRendering) or nameof(MainViewModel.T)) Refresh();
    }

    private void Refresh()
    {
        var text = model.TrayText;
        icon.ToolTipText = text.Length > MaxTipLength ? text[..MaxTipLength] : text;
        open.Header = model.T.Open;
        quit.Header = model.IsRendering ? model.T.StopAndQuit : model.T.Quit;
    }
}

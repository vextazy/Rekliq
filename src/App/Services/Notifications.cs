using System.Runtime.InteropServices;
using Microsoft.Win32;
using Windows.UI.Notifications;

namespace Rekliq.App.Services;

public sealed class Notifications
{
    private ToastNotification? current;

    public event Action? Clicked;

    public void Show(string title, string text)
    {
        try
        {
            Register();
            var content = ToastNotificationManager.GetTemplateContent(ToastTemplateType.ToastText02);
            var lines = content.GetElementsByTagName("text");
            lines[0].AppendChild(content.CreateTextNode(title));
            lines[1].AppendChild(content.CreateTextNode(text));
            current = new ToastNotification(content);
            current.Activated += (_, _) => Clicked?.Invoke();
            ToastNotificationManager.CreateToastNotifier(AppInfo.FolderName).Show(current);
        }
        catch (Exception e) when (e is COMException or UnauthorizedAccessException or IOException)
        {
        }
    }

    private static void Register()
    {
        using var key = Registry.CurrentUser.CreateSubKey($@"Software\Classes\AppUserModelId\{AppInfo.FolderName}");
        key.SetValue("DisplayName", AppInfo.Name);
        key.SetValue("IconUri", Path.Combine(AppContext.BaseDirectory, "Assets", "app.png"));
    }
}

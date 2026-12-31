using System.Runtime.InteropServices;
using Avalonia.Controls;

namespace Rekliq.App.Services;

internal static partial class WindowBorder
{
    private const int BorderColorAttribute = 34;
    private const uint NoColor = 0xFFFFFFFE;

    public static void Hide(Window window)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000)) return;
        if (window.TryGetPlatformHandle() is not { } handle) return;
        var color = NoColor;
        _ = DwmSetWindowAttribute(handle.Handle, BorderColorAttribute, ref color, sizeof(uint));
    }

    [LibraryImport("dwmapi.dll")]
    private static partial int DwmSetWindowAttribute(nint window, int attribute, ref uint value, int size);
}

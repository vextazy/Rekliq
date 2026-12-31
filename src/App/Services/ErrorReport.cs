using System.Runtime.InteropServices;
using System.Security;
using Microsoft.Win32;
using Rekliq.Core;
using Rekliq.Core.Engine;

namespace Rekliq.App.Services;

public sealed class ErrorReport
{
    private const int MaxLines = 20;
    private const int MaxLineLength = 300;
    private const string GraphicsKey = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";
    private string last = "none";

    public string? Crash { get; init; }

    public void Remember(string action, Exception error, string? player = null)
    {
        var kind = error is EngineException engine ? $"engine, {engine.Error}" : $"{error.GetType().Name}, 0x{error.HResult:X8}";
        var lines = PrivateText.Clean(error.Message, player, Environment.UserName, Environment.MachineName)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Take(MaxLines)
            .Select(x => x.Length > MaxLineLength ? x[..MaxLineLength] : x);
        last = $"{action} at {DateTime.Now:HH:mm}, {kind}\n{string.Join('\n', lines)}";
    }

    public string Create(RenderOptions options, string? hardwareEncoder) => $"""
        ```
        {AppInfo.Name} {AppInfo.Version}
        Windows: {Environment.OSVersion.Version}, {RuntimeInformation.OSArchitecture}
        Graphics: {string.Join(", ", GraphicsCards())}
        Encoder: {options.Encoder}, detected: {hardwareEncoder ?? "none"}
        Video: {options.Width}x{options.Height}, {options.Fps} fps, {options.Quality}
        Last error: {last.Replace("```", "")}
        Last crash: {Crash?.Replace("```", "") ?? "none"}
        ```
        """;

    private static IReadOnlyList<string> GraphicsCards()
    {
        try
        {
            using var root = Registry.LocalMachine.OpenSubKey(GraphicsKey);
            var found = new List<string>();
            foreach (var name in root?.GetSubKeyNames().Where(x => x.All(char.IsAsciiDigit)) ?? [])
            {
                using var card = root!.OpenSubKey(name);
                if (card?.GetValue("DriverDesc") is string text) found.Add($"{text} ({card.GetValue("DriverVersion")})");
            }

            return found.Count > 0 ? found.Distinct().ToList() : ["unknown"];
        }
        catch (Exception e) when (e is SecurityException or UnauthorizedAccessException or IOException)
        {
            return ["unknown"];
        }
    }
}

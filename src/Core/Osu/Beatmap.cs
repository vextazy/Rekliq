namespace Rekliq.Core.Osu;

public sealed record Beatmap(string Hash, string Artist, string Title, string Difficulty, TimeSpan Length, string File = "")
{
    public string DisplayName => $"{Title} [{Difficulty}]";
}

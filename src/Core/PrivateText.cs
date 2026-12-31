using System.Text.RegularExpressions;

namespace Rekliq.Core;

public static partial class PrivateText
{
    private const int MinNameLength = 3;

    public static string Clean(string text, params string?[] names)
    {
        var clean = AnyPath().Replace(text, "<path>");
        foreach (var name in names.OfType<string>().Where(x => x.Trim().Length >= MinNameLength).OrderByDescending(x => x.Length))
            clean = clean.Replace(name, "<name>", StringComparison.OrdinalIgnoreCase);
        return clean;
    }

    [GeneratedRegex("""(?:[A-Za-z]:[\\/]|\\\\[^\\\s])[^"\r\n]*?(?=": |"|: |\r|\n|$)""", RegexOptions.Multiline)]
    private static partial Regex AnyPath();
}

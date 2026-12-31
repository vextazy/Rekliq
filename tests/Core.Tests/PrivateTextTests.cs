using Rekliq.Core;

namespace Rekliq.Tests;

public class PrivateTextTests
{
    [Fact]
    public void RemovesPrivateDetails()
    {
        const string text =
            "panic: open C:\\Users\\Jan Nowak\\osu!\\Songs\\a b.osu: not found\n" +
            "Saving \"D:/x/Jan.osr\" failed for Kotek\n\\\\server\\share\\file";
        Assert.Equal(
            "panic: open <path>: not found\nSaving \"<path>\" failed for <name>\n<path>",
            PrivateText.Clean(text, "kotek", "ab", null));
    }
}

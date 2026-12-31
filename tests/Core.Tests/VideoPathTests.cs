using Rekliq.Core;

namespace Rekliq.Tests;

public class VideoPathTests
{
    [Fact]
    public void CreatesSafeUniqueVideoPaths()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        try
        {
            var first = VideoPath.Create(folder, "a/b: c?.");
            Assert.Equal("a b c.mp4", Path.GetFileName(first));
            File.WriteAllText(first, "");
            Assert.Equal("a b c (2).mp4", Path.GetFileName(VideoPath.Create(folder, "a/b: c?.")));
            Assert.Equal("replay.mp4", Path.GetFileName(VideoPath.Create(folder, "???")));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }
}

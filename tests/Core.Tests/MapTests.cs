using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Rekliq.Core.Osu;

namespace Rekliq.Tests;

public class MapTests
{
    [Fact]
    public async Task ImportsMapArchive()
    {
        var folder = Directory.CreateTempSubdirectory("rekliq").FullName;
        try
        {
            var text = "[Metadata]\nTitle:A\n[HitObjects]\n1,1,5000,1,0\n";
            var archive = Path.Combine(folder, "a.osz");
            using (var zip = ZipFile.Open(archive, ZipArchiveMode.Create))
            using (var writer = new StreamWriter(zip.CreateEntry("a.osu").Open(), new UTF8Encoding(false))) writer.Write(text);
            var library = new GameLibrary(null, null, Path.Combine(folder, "data"));
            var hash = Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

            Assert.Null(await library.FindAsync(hash));
            await library.ImportAsync(archive);
            await library.ImportAsync(archive);
            Assert.Equal("A", (await library.FindAsync(hash))?.Beatmap.Title);

            File.WriteAllText(archive, "x");
            await Assert.ThrowsAsync<InvalidDataException>(() => library.ImportAsync(archive));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Theory]
    [InlineData(20260412, 10)]
    [InlineData(20240101, 14)]
    public void ReadsOsuDatabase(int version, int ratingSize)
    {
        var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, true);
        writer.Write(version);
        writer.Write(new byte[13]);
        TestFiles.WriteText(writer, "player");
        writer.Write(2);
        for (var i = 0; i < 2; i++)
        {
            string[] header = [ "Artist", "", "Title" + i, "", "Mapper", "Hard", "a.mp3", i + TestFiles.Hash[1..], "file.osu"];
            foreach (var value in header) TestFiles.WriteText(writer, value);
            writer.Write(new byte[1 + 6 + 8 + 16 + 8]);
            writer.Write(1);
            writer.Write(new byte[ratingSize]);
            writer.Write(new byte[12]);
            writer.Write(1000);
            writer.Write(61000);
            writer.Write(0);
            writer.Write(2);
            writer.Write(new byte[34 + 12 + 4 + 2 + 4 + 1]);
            TestFiles.WriteText(writer, "source");
            TestFiles.WriteText(writer, "tags");
            writer.Write(new byte[2]);
            writer.Write((byte)0);
            writer.Write(new byte[10]);
            TestFiles.WriteText(writer, "folder");
            writer.Write(new byte[18]);
        }

        stream.Position = 0;
        var maps = OsuDatabase.Read(stream);
        Assert.Equal(2, maps.Count);
        Assert.Equal("Title1 [Hard]", maps["1" + TestFiles.Hash[1..]].DisplayName);
        Assert.Equal(61, maps["1" + TestFiles.Hash[1..]].Length.TotalSeconds);
        Assert.Equal(Path.Combine("folder", "file.osu"), maps["1" + TestFiles.Hash[1..]].File);
    }

    [Fact]
    public void ParsesOsuFile()
    {
        var map = OsuFile.Parse(
            "osu file format v14\r\n[Metadata]\r\nTitle:A: B\r\nArtist:C\r\nVersion:D\r\n" +
            "[HitObjects]\r\n1,2,500,1,0\r\n1,2,9000,1,0\r\n",
            TestFiles.Hash);
        Assert.Equal("A: B [D]", map.DisplayName);
        Assert.Equal(9, map.Length.TotalSeconds);
    }
}

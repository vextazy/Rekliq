using System.Text;
using Rekliq.Core.Replays;

namespace Rekliq.Tests;

public class ReplayReaderTests
{
    [Fact]
    public void ReadsLazerDetails()
    {
        var frames = Convert.FromHexString(
            "5D00008000FFFFFFFFFFFFFFFF00168D425A99A7187653152DA945F95F83CB83F95C9383E2A72645A6C5BF29AFF5C3FFCEE8" +
            "788A1FFDBC6000");
        var details = Convert.FromHexString(
            "5D00008000B700000000000000003D8889A733A9373FF589E579E8A2F677468678696B65F328ABBCBC2C13D62A20ED99EF6C" +
            "F74EBC08D8960021058761289077ECF5FFB3C0FC382334B12E65A9DBDF50E2E66A47664222E35C758E7B59D1170B0B0DF0CC" +
            "CEF01D246F62A8F2ADD60E0545CB1FB18A8E34F3681C07B667619DE6B5FF7D3FFFB6A5C000");
        var stream = TestFiles.Replay(version: 30000019);
        stream.Position = stream.Length;
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, true))
        {
            writer.Write(frames.Length);
            writer.Write(frames);
            writer.Write(0L);
            writer.Write(details.Length);
            writer.Write(details);
        }

        stream.Position = 0;
        var replay = ReplayReader.Read(stream, "a.osr");
        Assert.Equal(TimeSpan.FromMilliseconds(3000), replay.End);
        Assert.Equal(1.3, replay.Mods.Speed);
        Assert.Equal(7.5, replay.Mods.ApproachRate);
        Assert.Equal("DT1.3xDA", replay.Mods.Text);
        Assert.Equal(0.5, replay.Accuracy, 6);
    }

    [Fact]
    public void ReadsReplayHeader()
    {
        var replay = ReplayReader.Read(TestFiles.Replay(), "a.osr");
        Assert.True(replay.IsStandard);
        Assert.Equal(TestFiles.Hash, replay.BeatmapHash);
        Assert.Equal("Zażółć", replay.Player);
        Assert.Equal(40000, replay.MaxCombo);
        Assert.Equal((90 * 300 + 800 + 50) / 30000.0, replay.Accuracy, 6);
        Assert.Equal("HDNC", replay.Mods.Text);
        Assert.Equal(1.5, replay.Mods.Speed);
        Assert.Equal(2026, replay.PlayedAt.Year);
    }

    [Fact]
    public void RejectsBrokenReplays()
    {
        Assert.Throws<InvalidDataException>(() => ReplayReader.Read(new MemoryStream([0, 1, 2]), "a.osr"));
        Assert.Throws<InvalidDataException>(() => ReplayReader.Read(TestFiles.Replay(9), "a.osr"));
        Assert.Throws<InvalidDataException>(() => ReplayReader.Read(TestFiles.Replay(hash: "bad"), "a.osr"));
        Assert.Throws<InvalidDataException>(() => ReplayReader.Read(new MemoryStream(TestFiles.Replay().ToArray()[..60]), "a.osr"));
    }
}

using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using Rekliq.Core.Engine;

namespace Rekliq.Tests;

public class EngineInstallerTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task InstallsOnlyTheExpectedEngine(bool expected)
    {
        using var memory = new MemoryStream();
        using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, true))
        {
            using var writer = new StreamWriter(zip.CreateEntry("danser-cli.exe").Open());
            writer.Write("new");
        }

        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var folder = Path.Combine(root, "danser");
        var file = Path.Combine(folder, "danser-cli.exe");
        try
        {
            Directory.CreateDirectory(folder);
            await File.WriteAllTextAsync(file, "old");
            var checksum = expected ? Convert.ToHexString(SHA256.HashData(memory.ToArray())) : new string('0', 64);
            using var http = new HttpClient(new FileReply(memory.ToArray()));
            var install = new EngineInstaller(http, "https://example.com/engine.zip", checksum, folder).InstallAsync(null);
            if (expected) await install;
            else await Assert.ThrowsAsync<InvalidDataException>(() => install);

            Assert.Equal(expected ? "new" : "old", await File.ReadAllTextAsync(file));
            Assert.Equal([folder], Directory.GetFileSystemEntries(root));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    private sealed class FileReply(byte[] body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(body) });
    }
}

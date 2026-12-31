using System.IO.Compression;
using System.Security.Cryptography;

namespace Rekliq.Core.Engine;

public sealed class EngineInstaller(HttpClient http, string address, string checksum, string folder)
{
    private const long MaxBytes = 200L * 1024 * 1024;
    private const int MoveAttempts = 10;
    private static readonly TimeSpan MovePause = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan SilenceLimit = TimeSpan.FromSeconds(30);

    public async Task InstallAsync(IProgress<int>? progress, CancellationToken cancel = default)
    {
        var archive = folder + ".zip";
        var staging = folder + ".partial";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(folder)!);
            await DownloadAsync(archive, progress, cancel);
            DeleteFolder(staging);
            await Task.Run(() => ZipFile.ExtractToDirectory(archive, staging), cancel);
            DeleteFolder(folder);
            await MoveAsync(staging, cancel);
        }
        finally
        {
            FileCleanup.TryDelete(archive);
            FileCleanup.TryDeleteFolder(staging);
        }
    }

    private async Task DownloadAsync(string archive, IProgress<int>? progress, CancellationToken cancel)
    {
        using var silence = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        silence.CancelAfter(SilenceLimit);
        try
        {
            using var response = await http.GetAsync(address, HttpCompletionOption.ResponseHeadersRead, silence.Token);
            response.EnsureSuccessStatusCode();
            var length = response.Content.Headers.ContentLength;
            await using var source = await response.Content.ReadAsStreamAsync(silence.Token);
            await using var target = File.Create(archive);
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);

            var buffer = new byte[81920];
            long total = 0;
            var shown = -1;
            int read;
            while ((read = await source.ReadAsync(buffer, silence.Token)) > 0)
            {
                silence.CancelAfter(SilenceLimit);
                total += read;
                if (total > MaxBytes) throw new InvalidDataException("The engine archive is too large.");
                hash.AppendData(buffer, 0, read);
                await target.WriteAsync(buffer.AsMemory(0, read), cancel);
                if (length is not > 0) continue;
                var percent = (int)Math.Min(100, total * 100 / length.Value);
                if (percent == shown) continue;
                shown = percent;
                progress?.Report(percent);
            }

            if (!Convert.ToHexString(hash.GetHashAndReset()).Equals(checksum, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("The engine archive has a wrong checksum.");
        }
        catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
        {
            throw new HttpRequestException("The engine download stopped responding.");
        }
    }

    private async Task MoveAsync(string staging, CancellationToken cancel)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                Directory.Move(staging, folder);
                return;
            }
            catch (Exception e) when (attempt < MoveAttempts && e is (IOException or UnauthorizedAccessException))
            {
                await Task.Delay(MovePause, cancel);
            }
        }
    }

    private static void DeleteFolder(string path)
    {
        if (Directory.Exists(path)) Directory.Delete(path, true);
    }
}

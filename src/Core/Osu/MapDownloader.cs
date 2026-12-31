using System.Net;
using System.Text.Json;

namespace Rekliq.Core.Osu;

public sealed class MapDownloader(HttpClient http)
{
    private const string Host = "https://osu.direct/api";

    public async Task<bool> DownloadAsync(string hash, string songsFolder, CancellationToken cancel = default)
    {
        var setId = await FindSetAsync(hash, cancel);
        if (setId is null) return false;

        Directory.CreateDirectory(songsFolder);
        var archive = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + MapArchive.Extension);
        var target = Path.Combine(songsFolder, setId.Value.ToString());
        var staging = target + ".partial";
        try
        {
            if (!await SaveAsync($"{Host}/d/{setId}", archive, cancel)) return false;
            if (Directory.Exists(staging)) Directory.Delete(staging, true);
            await Task.Run(() => MapArchive.Unpack(archive, staging), cancel);

            if (OsuFile.FindIn(staging, hash) is null) return false;
            if (Directory.Exists(target)) target += $" {hash[..8]}";
            if (Directory.Exists(target)) return true;
            Directory.Move(staging, target);
            return true;
        }
        finally
        {
            File.Delete(archive);
            if (Directory.Exists(staging)) Directory.Delete(staging, true);
        }
    }

    private async Task<int?> FindSetAsync(string hash, CancellationToken cancel)
    {
        using var response = await http.GetAsync($"{Host}/v2/md5/{hash}", cancel);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();

        await using var body = await response.Content.ReadAsStreamAsync(cancel);
        using var json = await JsonDocument.ParseAsync(body, cancellationToken: cancel);
        return json.RootElement.TryGetProperty("beatmapset_id", out var id) && id.TryGetInt32(out var value) && value > 0 ? value : null;
    }

    private async Task<bool> SaveAsync(string url, string path, CancellationToken cancel)
    {
        using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancel);
        if (response.StatusCode == HttpStatusCode.NotFound) return false;
        response.EnsureSuccessStatusCode();
        await using var source = await response.Content.ReadAsStreamAsync(cancel);
        await using var target = File.Create(path);

        var buffer = new byte[81920];
        long total = 0;
        int read;
        while ((read = await source.ReadAsync(buffer, cancel)) > 0)
        {
            total += read;
            if (total > MapArchive.MaxBytes) throw new InvalidDataException("The beatmap archive is too large.");
            await target.WriteAsync(buffer.AsMemory(0, read), cancel);
        }

        return true;
    }
}

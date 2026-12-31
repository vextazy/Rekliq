using System.Net;
using System.Text.Json;

namespace Rekliq.Core;

public sealed class UpdateChecker(HttpClient http, string address)
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

    public async Task<Version?> FindNewerAsync(Version current, CancellationToken cancel = default)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(Limit);
        try
        {
            using var response = await http.GetAsync(address, limit.Token);
            if (response.StatusCode != HttpStatusCode.OK) return null;
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(limit.Token));
            if (json.RootElement.ValueKind != JsonValueKind.Object) return null;
            if (!json.RootElement.TryGetProperty("tag_name", out var value) || value.ValueKind != JsonValueKind.String) return null;
            var tag = value.GetString();
            return Parse(tag) is { } latest && latest > Normal(current) ? latest : null;
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or JsonException or IOException)
        {
            return null;
        }
    }

    public static Version? Parse(string? tag) =>
        Version.TryParse(tag?.Trim().TrimStart('v', 'V'), out var version) ? Normal(version) : null;

    private static Version Normal(Version version) => new(version.Major, version.Minor, Math.Max(0, version.Build));
}

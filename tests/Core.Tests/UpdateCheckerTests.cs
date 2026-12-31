using System.Net;
using Rekliq.Core;

namespace Rekliq.Tests;

public class UpdateCheckerTests
{
    [Theory]
    [InlineData("v1.0.1", HttpStatusCode.OK, "1.0.1")]
    [InlineData("1.1", HttpStatusCode.OK, "1.1.0")]
    [InlineData("v1.0.0", HttpStatusCode.OK, null)]
    [InlineData("0.9", HttpStatusCode.OK, null)]
    [InlineData("soon", HttpStatusCode.OK, null)]
    [InlineData("v2.0.0", HttpStatusCode.NotFound, null)]
    public async Task FindsNewerVersion(string tag, HttpStatusCode code, string? expected)
    {
        using var http = new HttpClient(new Reply(code, $"{{\"tag_name\":\"{tag}\"}}"));
        Assert.Equal(expected, (await new UpdateChecker(http, "https://example.com/").FindNewerAsync(new Version(1, 0, 0, 0)))?.ToString());
    }

    private sealed class Reply(HttpStatusCode code, string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel) =>
            Task.FromResult(new HttpResponseMessage(code) { Content = new StringContent(body) });
    }
}

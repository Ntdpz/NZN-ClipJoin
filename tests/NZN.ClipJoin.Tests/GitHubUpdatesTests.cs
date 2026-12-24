using System.Net;
using System.Security.Cryptography;
using System.Text;
using NZN.ClipJoin.Infrastructure;

namespace NZN.ClipJoin.Tests;

public class GitHubUpdatesTests
{
    private const string Installer = "NZN-ClipJoin-Setup-win-x64.exe";
    private const string Portable = "NZN-ClipJoin-Portable-win-x64.zip";
    private static readonly byte[] Payload = "release payload"u8.ToArray();
    private static readonly string Digest = Convert.ToHexString(SHA256.HashData(Payload)).ToLowerInvariant();

    [Theory]
    [InlineData(true, Installer)]
    [InlineData(false, Portable)]
    public async Task SelectsTheMatchingAssetAndVerifiesItsDownload(bool installed, string expected)
    {
        using var http = new HttpClient(new Handler(Release($"sha256:{Digest}")));
        var updates = new GitHubUpdates(http);
        var update = Assert.IsType<ReleaseUpdate>(await updates.CheckAsync(new Version(1, 9, 0), installed, default));
        Assert.Equal(new Version(1, 10, 0), update.Version);
        Assert.Equal(expected, update.AssetName);
        Assert.Equal(expected, update.DownloadUri.Segments[^1]);
        var work = Directory.CreateTempSubdirectory();
        try
        {
            string destination = Path.Combine(work.FullName, expected);
            await updates.DownloadAsync(update, destination, default);
            Assert.Equal(Payload, await File.ReadAllBytesAsync(destination));
        }
        finally { work.Delete(recursive: true); }
    }

    [Theory]
    [InlineData("1.10.0")]
    [InlineData("2.0.0")]
    public async Task EqualAndOlderVersionsAreIgnored(string current)
    {
        using var http = new HttpClient(new Handler(Release($"sha256:{Digest}")));
        var updates = new GitHubUpdates(http);
        Assert.Null(await updates.CheckAsync(Version.Parse(current), installed: true, default));
    }

    [Theory]
    [InlineData("")]
    [InlineData("sha256:1234")]
    public async Task RejectsAssetsWithoutAValidDigest(string digest)
    {
        using var http = new HttpClient(new Handler(Release(digest)));
        var updates = new GitHubUpdates(http);
        await Assert.ThrowsAsync<InvalidDataException>(() => updates.CheckAsync(new Version(1, 9, 0), true, default));
    }

    [Fact]
    public async Task RejectsCorruptedBytesEvenWhenTheLengthMatches()
    {
        using var http = new HttpClient(new Handler(Release($"sha256:{new string('0', 64)}")));
        var updates = new GitHubUpdates(http);
        var update = Assert.IsType<ReleaseUpdate>(await updates.CheckAsync(new Version(1, 9, 0), false, default));
        var work = Directory.CreateTempSubdirectory();
        try
        {
            await Assert.ThrowsAsync<InvalidDataException>(() =>
                updates.DownloadAsync(update, Path.Combine(work.FullName, Portable), default));
        }
        finally { work.Delete(recursive: true); }
    }

    private static string Release(string digest) => $$"""
        {"tag_name":"v1.10.0","draft":false,"prerelease":false,"assets":[
          {"name":"{{Portable}}","state":"uploaded","size":{{Payload.Length}},"digest":"{{digest}}"},
          {"name":"{{Installer}}","state":"uploaded","size":{{Payload.Length}},"digest":"{{digest}}"}
        ]}
        """;

    private sealed class Handler(string release) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var content = request.RequestUri!.Host == "api.github.com"
                ? (HttpContent)new StringContent(release, Encoding.UTF8, "application/json")
                : new ByteArrayContent(Payload);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        }
    }
}

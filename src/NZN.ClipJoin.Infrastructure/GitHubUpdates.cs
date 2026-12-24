using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;

namespace NZN.ClipJoin.Infrastructure;

public sealed record ReleaseUpdate(Version Version, string AssetName, Uri DownloadUri, string Sha256, long Size);

public sealed class GitHubUpdates(HttpClient client)
{
    private const string Repository = "Ntdpz/NZN-ClipJoin";
    private const string Portable = "NZN-ClipJoin-Portable-win-x64.zip";
    private const string Installer = "NZN-ClipJoin-Setup-win-x64.exe";

    public async Task<ReleaseUpdate?> CheckAsync(Version current, bool installed, CancellationToken token)
    {
        using var response = await client.GetAsync($"https://api.github.com/repos/{Repository}/releases/latest", token);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;
        response.EnsureSuccessStatusCode();

        using var release = await response.Content.ReadFromJsonAsync<JsonDocument>(token)
            ?? throw new InvalidDataException("GitHub returned an empty release response.");
        var root = release.RootElement;
        if (root.GetProperty("draft").GetBoolean() || root.GetProperty("prerelease").GetBoolean())
            return null;

        string tag = root.GetProperty("tag_name").GetString() ?? "";
        if (!tag.StartsWith('v') || !Version.TryParse(tag[1..], out var version)
            || version.Build < 0 || version.Revision != -1 || tag != $"v{version}")
            throw new InvalidDataException($"Unexpected release tag: {tag}");
        if (version <= current)
            return null;

        string name = installed ? Installer : Portable;
        foreach (var asset in root.GetProperty("assets").EnumerateArray())
        {
            if (asset.GetProperty("name").GetString() != name || asset.GetProperty("state").GetString() != "uploaded")
                continue;
            string digest = asset.TryGetProperty("digest", out var hash) ? hash.GetString() ?? "" : "";
            long size = asset.GetProperty("size").GetInt64();
            if (!digest.StartsWith("sha256:", StringComparison.Ordinal) || digest.Length != 71
                || !digest[7..].All(Uri.IsHexDigit) || size <= 0)
                throw new InvalidDataException($"Missing or invalid SHA-256 or size for {name}.");

            var url = new Uri($"https://github.com/{Repository}/releases/download/{tag}/{name}");
            return new ReleaseUpdate(version, name, url, digest[7..], size);
        }
        throw new InvalidDataException($"Release {tag} is missing {name}.");
    }

    public async Task DownloadAsync(ReleaseUpdate update, string destination, CancellationToken token)
    {
        using var response = await client.GetAsync(update.DownloadUri, HttpCompletionOption.ResponseHeadersRead, token);
        response.EnsureSuccessStatusCode();
        await using var source = await response.Content.ReadAsStreamAsync(token);
        await using var file = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None,
            bufferSize: 81920, useAsync: true);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        byte[] buffer = new byte[81920];
        long length = 0;
        int count;
        while ((count = await source.ReadAsync(buffer, token)) != 0)
        {
            length += count;
            if (length > update.Size)
                throw new InvalidDataException("The download exceeded the release asset size.");
            hash.AppendData(buffer, 0, count);
            await file.WriteAsync(buffer.AsMemory(0, count), token);
        }
        if (length != update.Size || !Convert.ToHexString(hash.GetHashAndReset()).Equals(update.Sha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("The download failed SHA-256 verification.");
    }
}

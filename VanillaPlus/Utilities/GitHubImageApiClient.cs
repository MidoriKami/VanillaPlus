using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace VanillaPlus.Utilities;

internal static class GitHubImageApiClient {
    internal const int MaximumImageSize = 8 * 1024 * 1024;
    private const int MaximumApiResponseSize = 12 * 1024 * 1024;
    private const string Repository = "MidoriKami/VanillaPlus";
    private const string ApiRoot = "https://api.github.com";

    private static readonly HttpClient HttpClient = CreateHttpClient();

    public static async Task<GitHubImageListingResponse> GetFolderListingAsync(string repositoryPath, string? eTag, CancellationToken cancellationToken) {
        var uri = new Uri($"{ApiRoot}/repos/{Repository}/contents/{EscapeRepositoryPath(repositoryPath)}");
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);

        if (!string.IsNullOrWhiteSpace(eTag)) {
            request.Headers.IfNoneMatch.Add(EntityTagHeaderValue.Parse(eTag));
        }

        using var response = await HttpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

        switch (response.StatusCode) {
            case HttpStatusCode.NotModified:
                return new GitHubImageListingResponse(GitHubImageListingStatus.NotModified, response.Headers.ETag?.ToString(), []);

            case HttpStatusCode.NotFound:
                return new GitHubImageListingResponse(GitHubImageListingStatus.Missing, null, []);
        }

        response.EnsureSuccessStatusCode();
        var responseBytes = await ReadLimitedAsync(response.Content, MaximumApiResponseSize, cancellationToken);
        var entries = JsonSerializer.Deserialize<List<GitHubContentsEntry>>(responseBytes) ?? [];
        var files = new List<RemoteImageFile>();

        foreach (var entry in entries) {
            if (!string.Equals(entry.Type, "file", StringComparison.Ordinal)) continue;
            if (!IsSafeFileName(entry.Name)) continue;
            if (!TryGetSupportedImageExtension(entry.Name, out var extension)) continue;
            if (!IsValidGitSha(entry.Sha)) continue;
            if (entry.Size is <= 0 or > MaximumImageSize) continue;

            files.Add(new RemoteImageFile(entry.Name, entry.Sha.ToLowerInvariant(), extension));
        }

        return new GitHubImageListingResponse(GitHubImageListingStatus.Updated, response.Headers.ETag?.ToString(), files);
    }

    public static async Task<byte[]> DownloadImageBlobAsync(string sha, CancellationToken cancellationToken) {
        if (!IsValidGitSha(sha)) throw new InvalidDataException("The GitHub image listing contained an invalid blob SHA.");

        using var request = new HttpRequestMessage(HttpMethod.Get, $"{ApiRoot}/repos/{Repository}/git/blobs/{sha}");

        using var response = await HttpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        var responseBytes = await ReadLimitedAsync(response.Content, MaximumApiResponseSize, cancellationToken);
        using var document = JsonDocument.Parse(responseBytes);
        var root = document.RootElement;

        if (!root.TryGetProperty("encoding", out var encoding) || encoding.GetString() != "base64") {
            throw new InvalidDataException("GitHub returned an unsupported image blob encoding.");
        }

        if (!root.TryGetProperty("content", out var contentElement) || contentElement.ValueKind != JsonValueKind.String) {
            throw new InvalidDataException("GitHub returned an image blob without content.");
        }

        if (!root.TryGetProperty("size", out var sizeElement) || !sizeElement.TryGetInt32(out var expectedSize) || expectedSize is <= 0 or > MaximumImageSize) {
            throw new InvalidDataException("GitHub returned an image blob with an invalid size.");
        }

        if (!root.TryGetProperty("sha", out var shaElement) || !string.Equals(shaElement.GetString(), sha, StringComparison.OrdinalIgnoreCase)) {
            throw new InvalidDataException("GitHub returned a different image blob than requested.");
        }

        var imageBytes = Convert.FromBase64String(contentElement.GetString()!);
        if (imageBytes.Length != expectedSize || imageBytes.Length > MaximumImageSize) {
            throw new InvalidDataException("The downloaded image size did not match GitHub's metadata.");
        }

        if (!string.Equals(ComputeGitBlobSha(imageBytes), sha, StringComparison.OrdinalIgnoreCase)) {
            throw new InvalidDataException("The downloaded image did not match its GitHub blob SHA.");
        }

        return imageBytes;
    }

    internal static bool IsValidGitSha(string? sha)
        => sha is { Length: 40 } && sha.All(Uri.IsHexDigit);

    internal static bool TryGetSupportedImageExtension(string fileName, out string extension) {
        extension = Path.GetExtension(fileName).ToLowerInvariant();
        return extension == ".png";
    }

    internal static string ComputeGitBlobSha(byte[] content) {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA1);
        hash.AppendData(Encoding.ASCII.GetBytes($"blob {content.Length}\0"));
        hash.AppendData(content);
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    private static HttpClient CreateHttpClient() {
        var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) {
            Timeout = TimeSpan.FromSeconds(20),
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("VanillaPlus-Remote-Images/1.0");
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        return client;
    }

    private static string EscapeRepositoryPath(string repositoryPath)
        => string.Join('/', repositoryPath.Split('/').Select(Uri.EscapeDataString));

    private static bool IsSafeFileName(string name)
        => !string.IsNullOrWhiteSpace(name)
           && name is not ("." or "..")
           && !name.Contains('/')
           && !name.Contains('\\')
           && string.Equals(Path.GetFileName(name), name, StringComparison.Ordinal);

    private static async Task<byte[]> ReadLimitedAsync(HttpContent content, int maximumSize, CancellationToken cancellationToken) {
        if (content.Headers.ContentLength is { } contentLength && contentLength > maximumSize) {
            throw new InvalidDataException("The GitHub response exceeded the configured size limit.");
        }

        await using var input = await content.ReadAsStreamAsync(cancellationToken);
        using var output = new MemoryStream();
        var buffer = new byte[8192];

        while (true) {
            var read = await input.ReadAsync(buffer, cancellationToken);
            if (read is 0) break;
            if (output.Length + read > maximumSize) {
                throw new InvalidDataException("The GitHub response exceeded the configured size limit.");
            }

            await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }

        return output.ToArray();
    }

    private sealed class GitHubContentsEntry {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        [JsonPropertyName("sha")]
        public string Sha { get; set; } = string.Empty;

        [JsonPropertyName("size")]
        public int Size { get; set; } = 0;
    }
}

internal enum GitHubImageListingStatus {
    Updated,
    NotModified,
    Missing,
}

internal sealed record GitHubImageListingResponse(GitHubImageListingStatus Status, string? ETag, IReadOnlyList<RemoteImageFile> Files);

internal sealed record RemoteImageFile(string Name, string Sha, string Extension);

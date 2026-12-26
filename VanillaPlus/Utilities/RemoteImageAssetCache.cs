using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;

namespace VanillaPlus.Utilities;

internal sealed class RemoteImageAssetCache {
    private const string CacheFolder = "RemoteImageAssets";
    private const string IndexFileName = "index.json";
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private readonly SemaphoreSlim indexLock = new(1, 1);
    private readonly SemaphoreSlim imageLock = new(1, 1);
    private RemoteImageCacheIndex? index;

    public async Task<RemoteImageFolderListing?> GetFolderListingAsync(string folderPath, CancellationToken cancellationToken) {
        await indexLock.WaitAsync(cancellationToken);
        try {
            var cacheIndex = await GetIndexAsync();
            return cacheIndex.Folders.TryGetValue(folderPath, out var listing) ? Clone(listing) : null;
        }
        finally {
            indexLock.Release();
        }
    }

    public async Task SaveFolderListingAsync(string folderPath, string? eTag, DateTimeOffset checkedAt, IReadOnlyList<RemoteImageFile> files, CancellationToken cancellationToken) {
        await indexLock.WaitAsync(cancellationToken);
        try {
            var cacheIndex = CloneIndex(await GetIndexAsync());
            cacheIndex.Folders.TryGetValue(folderPath, out var previousListing);
            var previousByName = previousListing?.Files.ToDictionary(file => file.Name, StringComparer.Ordinal)
                                 ?? new Dictionary<string, RemoteImageCacheEntry>(StringComparer.Ordinal);

            cacheIndex.Folders[folderPath] = new RemoteImageFolderListing {
                ETag = eTag,
                LastCheckedUtc = checkedAt,
                Files = [
                    .. files.Select(file => {
                        previousByName.TryGetValue(file.Name, out var previous);
                        var sameVersion = previous is not null && previous.Sha == file.Sha;
                        return new RemoteImageCacheEntry {
                            Name = file.Name,
                            Sha = file.Sha,
                            Extension = file.Extension,
                            CachedSha = previous?.CachedSha,
                            LastDownloadAttemptUtc = sameVersion ? previous!.LastDownloadAttemptUtc : null,
                        };
                    }),
                ],
            };

            await SaveUpdatedIndexAsync(cacheIndex);
        }
        finally {
            indexLock.Release();
        }
    }

    public async Task RefreshFolderCheckTimeAsync(string folderPath, DateTimeOffset checkedAt, CancellationToken cancellationToken) {
        await indexLock.WaitAsync(cancellationToken);
        try {
            var cacheIndex = CloneIndex(await GetIndexAsync());
            if (!cacheIndex.Folders.TryGetValue(folderPath, out var listing)) return;
            listing.LastCheckedUtc = checkedAt;
            listing.RefreshFailed = false;
            await SaveUpdatedIndexAsync(cacheIndex);
        }
        finally {
            indexLock.Release();
        }
    }

    public async Task MarkFolderRefreshFailedAsync(string folderPath, DateTimeOffset checkedAt, CancellationToken cancellationToken) {
        await indexLock.WaitAsync(cancellationToken);
        try {
            var cacheIndex = CloneIndex(await GetIndexAsync());
            if (!cacheIndex.Folders.TryGetValue(folderPath, out var listing)) {
                listing = new RemoteImageFolderListing();
                cacheIndex.Folders[folderPath] = listing;
            }

            listing.LastCheckedUtc = checkedAt;
            listing.RefreshFailed = true;
            await SaveUpdatedIndexAsync(cacheIndex);
        }
        finally {
            indexLock.Release();
        }
    }

    public async Task MarkDownloadAttemptAsync(string folderPath, string fileName, string sha, DateTimeOffset attemptedAt, CancellationToken cancellationToken) {
        await indexLock.WaitAsync(cancellationToken);
        try {
            var cacheIndex = CloneIndex(await GetIndexAsync());
            var file = FindCurrentFile(cacheIndex, folderPath, fileName, sha);
            if (file is null) return;
            file.LastDownloadAttemptUtc = attemptedAt;
            await SaveUpdatedIndexAsync(cacheIndex);
        }
        finally {
            indexLock.Release();
        }
    }

    public async Task MarkImageCachedAsync(string folderPath, string fileName, string sha, CancellationToken cancellationToken) {
        await indexLock.WaitAsync(cancellationToken);
        try {
            var cacheIndex = CloneIndex(await GetIndexAsync());
            var file = FindCurrentFile(cacheIndex, folderPath, fileName, sha);
            if (file is null || file.CachedSha == sha) return;
            file.CachedSha = sha;
            await SaveUpdatedIndexAsync(cacheIndex);
        }
        finally {
            indexLock.Release();
        }
    }

    public async Task<string?> GetCachedImagePathAsync(string sha, string extension, CancellationToken cancellationToken) {
        if (!GitHubImageApiClient.IsValidGitSha(sha) || !IsSupportedExtension(extension)) return null;

        var fileInfo = GetImageFileInfo(sha, extension);
        try {
            if (!fileInfo.Exists || fileInfo.Length is <= 0 or > GitHubImageApiClient.MaximumImageSize) return null;

            var bytes = await File.ReadAllBytesAsync(fileInfo.FullName, cancellationToken);
            if (bytes.Length is <= 0 or > GitHubImageApiClient.MaximumImageSize
                || !HasValidImageHeader(bytes, extension)
                || !string.Equals(GitHubImageApiClient.ComputeGitBlobSha(bytes), sha, StringComparison.OrdinalIgnoreCase)) {
                return null;
            }

            return fileInfo.FullName;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) {
            IPluginLog.Get().Warning(exception, $"Unable to read cached remote image {fileInfo.FullName}.");
            return null;
        }
    }

    public async Task<string> SaveImageAsync(string sha, string extension, byte[] bytes, CancellationToken cancellationToken) {
        if (!GitHubImageApiClient.IsValidGitSha(sha) || !IsSupportedExtension(extension)) {
            throw new InvalidDataException("The image cache received an invalid image identity.");
        }

        if (bytes.Length is <= 0 or > GitHubImageApiClient.MaximumImageSize
            || !HasValidImageHeader(bytes, extension)
            || !string.Equals(GitHubImageApiClient.ComputeGitBlobSha(bytes), sha, StringComparison.OrdinalIgnoreCase)) {
            throw new InvalidDataException("The image cache rejected invalid image data.");
        }

        await imageLock.WaitAsync(cancellationToken);
        try {
            var fileInfo = GetImageFileInfo(sha, extension);
            if (await GetCachedImagePathAsync(sha, extension, cancellationToken) is not null) return fileInfo.FullName;

            var temporaryPath = $"{fileInfo.FullName}.{Guid.NewGuid():N}.tmp";
            try {
                await IReliableFileStorage.Get().WriteAllBytesAsync(temporaryPath, bytes);
                File.Move(temporaryPath, fileInfo.FullName, true);
            }
            finally {
                if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
            }

            return fileInfo.FullName;
        }
        finally {
            imageLock.Release();
        }
    }

    private async Task<RemoteImageCacheIndex> GetIndexAsync() {
        if (index is not null) return index;

        var fileInfo = GetIndexFileInfo();
        if (fileInfo.Exists) {
            try {
                var text = await IReliableFileStorage.Get().ReadAllTextAsync(fileInfo.FullName);
                index = JsonSerializer.Deserialize<RemoteImageCacheIndex>(text, FileHelpers.SerializerOptions);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException) {
                IPluginLog.Get().Warning(exception, "The remote image cache index could not be loaded; rebuilding its metadata.");
            }
        }

        index ??= new RemoteImageCacheIndex();
        foreach (var entry in index.Folders.ToArray()) {
            if (entry.Value is null) {
                index.Folders.Remove(entry.Key);
                continue;
            }

            entry.Value.Files ??= [];
        }

        return index;
    }

    private async Task SaveUpdatedIndexAsync(RemoteImageCacheIndex cacheIndex) {
        await SaveIndexAsync(cacheIndex);
        index = cacheIndex;
        PruneUnreferencedImages(cacheIndex);
    }

    private static async Task SaveIndexAsync(RemoteImageCacheIndex cacheIndex) {
        var fileInfo = GetIndexFileInfo();
        var temporaryPath = $"{fileInfo.FullName}.{Guid.NewGuid():N}.tmp";

        try {
            var json = JsonSerializer.Serialize(cacheIndex, FileHelpers.SerializerOptions);
            await IReliableFileStorage.Get().WriteAllTextAsync(temporaryPath, json);
            File.Move(temporaryPath, fileInfo.FullName, true);
        }
        catch (Exception exception) {
            IPluginLog.Get().Error(exception, "Unable to save the remote image cache index.");
            throw;
        }
        finally {
            try {
                if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) {
                IPluginLog.Get().Warning(exception, $"Unable to remove temporary remote image index {temporaryPath}.");
            }
        }
    }

    private static void PruneUnreferencedImages(RemoteImageCacheIndex cacheIndex) {
        try {
            var imageDirectory = GetImageFileInfo(new string('0', 40), ".png").Directory;
            if (imageDirectory is null || !imageDirectory.Exists) return;

            var referencedShas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var listing in cacheIndex.Folders.Values) {
                foreach (var file in listing.Files) {
                    if (GitHubImageApiClient.IsValidGitSha(file.Sha)) referencedShas.Add(file.Sha);
                    if (GitHubImageApiClient.IsValidGitSha(file.CachedSha)) referencedShas.Add(file.CachedSha!);
                }
            }

            foreach (var imagePath in Directory.EnumerateFiles(imageDirectory.FullName, "*.png", SearchOption.TopDirectoryOnly)) {
                var sha = Path.GetFileNameWithoutExtension(imagePath);
                if (GitHubImageApiClient.IsValidGitSha(sha) && !referencedShas.Contains(sha)) File.Delete(imagePath);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) {
            IPluginLog.Get().Warning(exception, "Unable to prune unreferenced remote image cache files.");
        }
    }

    private static RemoteImageCacheIndex CloneIndex(RemoteImageCacheIndex cacheIndex)
        => new() {
            Folders = cacheIndex.Folders.ToDictionary(entry => entry.Key, entry => Clone(entry.Value), StringComparer.Ordinal),
        };

    private static RemoteImageCacheEntry? FindCurrentFile(RemoteImageCacheIndex cacheIndex, string folderPath, string fileName, string sha) {
        if (!cacheIndex.Folders.TryGetValue(folderPath, out var listing)) return null;
        return listing.Files.FirstOrDefault(file => file.Name == fileName && file.Sha == sha);
    }

    private static RemoteImageFolderListing Clone(RemoteImageFolderListing listing)
        => new() {
            ETag = listing.ETag,
            LastCheckedUtc = listing.LastCheckedUtc,
            RefreshFailed = listing.RefreshFailed,
            Files = [
                .. listing.Files.Select(file => new RemoteImageCacheEntry {
                    Name = file.Name,
                    Sha = file.Sha,
                    Extension = file.Extension,
                    CachedSha = file.CachedSha,
                    LastDownloadAttemptUtc = file.LastDownloadAttemptUtc,
                }),
            ],
        };

    private static FileInfo GetIndexFileInfo()
        => FileHelpers.GetFileInfo("Data", CacheFolder, IndexFileName);

    private static FileInfo GetImageFileInfo(string sha, string extension)
        => FileHelpers.GetFileInfo("Data", CacheFolder, "images", $"{sha}{extension}");

    private static bool IsSupportedExtension(string extension)
        => extension == ".png";

    private static bool HasValidImageHeader(byte[] bytes, string extension)
        => extension == ".png" && bytes.AsSpan().StartsWith(PngSignature);
}

internal sealed class RemoteImageCacheIndex {
    public Dictionary<string, RemoteImageFolderListing> Folders { get; set; } = new(StringComparer.Ordinal);
}

internal sealed class RemoteImageFolderListing {
    public string? ETag { get; set; }
    public DateTimeOffset LastCheckedUtc { get; set; }
    public bool RefreshFailed { get; set; }
    public List<RemoteImageCacheEntry> Files { get; set; } = [];
}

internal sealed class RemoteImageCacheEntry {
    public string Name { get; set; } = string.Empty;
    public string Sha { get; set; } = string.Empty;
    public string Extension { get; set; } = string.Empty;
    public string? CachedSha { get; set; }
    public DateTimeOffset? LastDownloadAttemptUtc { get; set; }
}

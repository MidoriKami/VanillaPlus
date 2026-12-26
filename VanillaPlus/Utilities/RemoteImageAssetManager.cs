using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;

namespace VanillaPlus.Utilities;

public static class RemoteImageAssetManager {
    private static readonly TimeSpan ListingRefreshInterval = TimeSpan.FromHours(6);
    private static readonly TimeSpan FailedListingRetryInterval = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan DownloadRetryInterval = TimeSpan.FromMinutes(10);
    private static readonly RemoteImageAssetCache Cache = new();

    public static async Task<IReadOnlyList<string>> GetGalleryImagePathsAsync(string className, CancellationToken cancellationToken = default) {
        if (!IsSafeFeatureName(className)) return [];

        var folderPath = $"VanillaPlus/Features/{className}/images";
        var listing = await GetFolderListingAsync(folderPath, cancellationToken);
        var imagePaths = new List<string>(listing.Files.Count);

        foreach (var file in listing.Files
                     .Where(file => string.Equals(file.Extension, ".png", StringComparison.Ordinal))
                     .OrderBy(file => file.Name, StringComparer.Ordinal)) {
            var path = await GetImagePathAsync(folderPath, file, cancellationToken);
            if (path is not null) imagePaths.Add(path);
        }

        return imagePaths;
    }

    public static async Task<string?> GetRuntimeImagePathAsync(string className, string fileName, CancellationToken cancellationToken = default) {
        if (!IsSafeFeatureName(className) || !GitHubImageApiClient.TryGetSupportedImageExtension(fileName, out _)
            || fileName.Contains('/') || fileName.Contains('\\') || fileName is "." or "..") {
            return null;
        }

        var folderPath = $"VanillaPlus/Features/{className}/images/runtime";
        var listing = await GetFolderListingAsync(folderPath, cancellationToken);
        var file = listing.Files.FirstOrDefault(entry => string.Equals(entry.Name, fileName, StringComparison.Ordinal));
        return file is null ? null : await GetImagePathAsync(folderPath, file, cancellationToken);
    }

    private static async Task<RemoteImageFolderListing> GetFolderListingAsync(string folderPath, CancellationToken cancellationToken) {
        var now = DateTimeOffset.UtcNow;
        var cachedListing = await Cache.GetFolderListingAsync(folderPath, cancellationToken);
        var refreshInterval = cachedListing?.RefreshFailed == true ? FailedListingRetryInterval : ListingRefreshInterval;
        if (cachedListing is not null && now - cachedListing.LastCheckedUtc < refreshInterval) return cachedListing;

        try {
            var response = await GitHubImageApiClient.GetFolderListingAsync(folderPath, cachedListing?.ETag, cancellationToken);
            switch (response.Status) {
                case GitHubImageListingStatus.NotModified:
                    await Cache.RefreshFolderCheckTimeAsync(folderPath, now, cancellationToken);
                    return cachedListing ?? new RemoteImageFolderListing { LastCheckedUtc = now };

                case GitHubImageListingStatus.Missing:
                    await Cache.SaveFolderListingAsync(folderPath, null, now, [], cancellationToken);
                    return await Cache.GetFolderListingAsync(folderPath, cancellationToken) ?? new RemoteImageFolderListing { LastCheckedUtc = now };

                case GitHubImageListingStatus.Updated:
                    await Cache.SaveFolderListingAsync(folderPath, response.ETag, now, response.Files, cancellationToken);
                    return await Cache.GetFolderListingAsync(folderPath, cancellationToken) ?? new RemoteImageFolderListing { LastCheckedUtc = now };
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
            throw;
        }
        catch (Exception exception) {
            IPluginLog.Get().Warning(exception, $"Unable to refresh GitHub image listing for {folderPath}; using cached images when available.");
            await Cache.MarkFolderRefreshFailedAsync(folderPath, now, cancellationToken);
        }

        return cachedListing ?? new RemoteImageFolderListing { LastCheckedUtc = now, RefreshFailed = true };
    }

    private static async Task<string?> GetImagePathAsync(string folderPath, RemoteImageCacheEntry file, CancellationToken cancellationToken) {
        if (!string.Equals(file.Extension, ".png", StringComparison.Ordinal)) return null;

        var currentPath = await Cache.GetCachedImagePathAsync(file.Sha, file.Extension, cancellationToken);
        if (currentPath is not null) {
            await Cache.MarkImageCachedAsync(folderPath, file.Name, file.Sha, cancellationToken);
            return currentPath;
        }

        var now = DateTimeOffset.UtcNow;
        if (file.LastDownloadAttemptUtc is null || now - file.LastDownloadAttemptUtc.Value >= DownloadRetryInterval) {
            try {
                await Cache.MarkDownloadAttemptAsync(folderPath, file.Name, file.Sha, now, cancellationToken);
                var bytes = await GitHubImageApiClient.DownloadImageBlobAsync(file.Sha, cancellationToken);
                var savedPath = await Cache.SaveImageAsync(file.Sha, file.Extension, bytes, cancellationToken);
                await Cache.MarkImageCachedAsync(folderPath, file.Name, file.Sha, cancellationToken);
                return savedPath;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
                throw;
            }
            catch (Exception exception) {
                IPluginLog.Get().Warning(exception, $"Unable to download GitHub image {file.Name}; using a cached version when available.");
            }
        }

        if (file.CachedSha is not null && GitHubImageApiClient.IsValidGitSha(file.CachedSha)) {
            return await Cache.GetCachedImagePathAsync(file.CachedSha, file.Extension, cancellationToken);
        }

        return null;
    }

    private static bool IsSafeFeatureName(string className)
        => !string.IsNullOrWhiteSpace(className)
           && className is not ("." or "..")
           && !className.Contains('/')
           && !className.Contains('\\');
}
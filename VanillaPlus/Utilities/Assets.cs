using System;
using System.IO;
using System.Linq;

namespace VanillaPlus.Utilities;

public static class Assets {
    public static string GetAssetDirectoryPath()
        => Path.Combine(VanillaPlus.PluginInterface.AssemblyLocation.DirectoryName ?? throw new Exception("Directory from Dalamud is Invalid Somehow"), "Assets");

    public static string GetAssetPath(string assetName)
        => Path.Combine(GetAssetDirectoryPath(), assetName);

    public static string[] GetModificationImagePaths(Type modificationType) {
        var imageDirectory = Path.Combine(GetAssetDirectoryPath(), "Features", modificationType.Name, "Images");
        if (!Directory.Exists(imageDirectory)) return Array.Empty<string>();

        return Directory.EnumerateFiles(imageDirectory, "*.png")
            .OrderBy(path => Path.GetFileName(path), StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}

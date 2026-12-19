using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using VanillaPlus.Utilities;

namespace VanillaPlus.Classes;

public abstract class GameModificationConfig<T> : ISavable where T : GameModificationConfig<T>, new() {
    protected abstract string FileName { get; }
    public virtual int Version => 1;

    public static async Task<T> Load() {
        var configFileName = new T().FileName;

        IPluginLog.Get().Debug($"Loading Config {configFileName}.config.json");
        var configFile = new FileInfo(Path.Combine(Config.ConfigPath, $"{configFileName}.config.json"));
        if (!configFile.Exists) return await Config.LoadConfig<T>($"{configFileName}.config.json");

        return await TryLoadMigratedAsync(new T(), configFileName, configFile)
               ?? await Config.LoadConfig<T>($"{configFileName}.config.json");
    }

    private static async Task<T?> TryLoadMigratedAsync(T instance, string configFileName, FileInfo configFile) {
        try {
            var fileText = await File.ReadAllTextAsync(configFile.FullName);
            var fileData = JsonNode.Parse(fileText) as JsonObject;
            if (fileData is null) {
                IPluginLog.Get().Error($"Failed to parse config file {configFileName}.config.json as JSON");
                return null;
            }

            var initialVersion = fileData[nameof(Version)]?.GetValue<int>() ?? 0;
            var fileVersion = initialVersion;
            var targetVersion = instance.Version;

            while (fileVersion < targetVersion) {
                var previousVersion = fileVersion;
                if (!instance.TryMigrateStep(ref fileVersion, fileData)
                    || fileVersion <= previousVersion
                    || fileVersion > targetVersion) {
                    IPluginLog.Get().Error($"Failed to migrate config file {configFileName}.config.json from version {previousVersion}");
                    return null;
                }

                fileData[nameof(Version)] = fileVersion;
            }

            var loadedConfig = fileData.Deserialize<T>(FileHelpers.SerializerOptions);
            if (loadedConfig is null) return null;

            if (initialVersion < targetVersion) {
                IPluginLog.Get().Debug($"Successfully migrated {configFileName}.config.json from version {initialVersion} to version {targetVersion}");
                await Config.SaveConfig(loadedConfig, $"{configFileName}.config.json");
            }

            return loadedConfig;
        }
        catch (Exception e) {
            IPluginLog.Get().Error(e, $"Failed to migrate config file for {configFileName}, loading default config.");
            return null;
        }
    }

    private readonly SemaphoreSlim saveLock = new(1, 1);
    private bool pendingSave;

    public Task Save() {
        IPluginLog.Get().Verbose($"Queuing Save for {FileName}.config.json");

        Interlocked.Exchange(ref pendingSave, true);

        return Task.Run(SaveAsync);
    }

    private async Task SaveAsync() {

        // If we already have a save task running, abort and return.
        if (!await saveLock.WaitAsync(0)) {
            IPluginLog.Get().Verbose($"Save in progress for {FileName}.config.json, skipping save.");
            return;
        }

        try {
            // The while is in-case another save request came in while we are awaiting SaveConfig to complete.
            // It'll allow this same task to handle multiple saves.
            while (Interlocked.Exchange(ref pendingSave, false)) {
                IPluginLog.Get().Debug($"Saving Config {FileName}.config.json");
                await Config.SaveConfig(this, $"{FileName}.config.json");

                // Note, this is being invoked off-thread so any OnSave actions called must be thread safe.
                OnSave?.Invoke();
            }
        }
        catch (Exception e) {
            IPluginLog.Get().Error(e, $"Failed to save {FileName}.config.json");
        }
        finally {
            saveLock.Release();
        }
    }

    [JsonIgnore] public Action? OnSave { get; set; }

    /// <summary>
    /// Function for migrating old config values to new values. Increment <paramref name="fileVersion"/> after each successful step.
    /// </summary>
    /// <param name="fileVersion">Number indicating the current file version. Defaults to 0 for files without a version.</param>
    /// <param name="fileData">The JSON properties of the loaded config file.</param>
    /// <returns>true if a migration step succeeded; false if no migration is available.</returns>
    protected virtual bool TryMigrateStep(ref int fileVersion, JsonObject fileData) {
        if (fileVersion != 0) return false;

        fileVersion = 1;
        return true;
    }
}

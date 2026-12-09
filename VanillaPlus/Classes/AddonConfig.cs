using System;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using VanillaPlus.Utilities;

namespace VanillaPlus.Classes;

public class AddonConfig {
    private string fileName = null!;

    private readonly SemaphoreSlim saveLock = new(1, 1);
    private bool pendingSave;

    public static async Task<AddonConfig> Load(string fileName) {
        var loadedConfig = await Config.LoadConfig<AddonConfig>(fileName);
        loadedConfig.fileName = fileName;

        return loadedConfig;
    }

    public Task Save() {
        if (fileName.IsNullOrEmpty()) return Task.CompletedTask;

        IPluginLog.Get().Verbose($"Queuing Save for {fileName}");
        Interlocked.Exchange(ref pendingSave, true);

        return Task.Run(SaveAsync);
    }

    private async Task SaveAsync() {
        if (!await saveLock.WaitAsync(0)) {
            IPluginLog.Get().Verbose($"Save in progress for {fileName}, skipping save.");
            return;
        }

        try {
            while (Interlocked.Exchange(ref pendingSave, false)) {
                IPluginLog.Get().Debug($"Saving Config {fileName}");
                await Config.SaveConfig(this, fileName);
            }
        }
        catch (Exception e) {
            IPluginLog.Get().Error(e, $"Failed to save {fileName}");
        }
        finally {
            saveLock.Release();
        }
    }

    public Vector2 WindowSize = Vector2.Zero;
    public bool KeybindEnabled = true;
    public bool DisableInCombat = true;

    public Keybind Keybind = new();

    public Vector2 GetWindowSizeWithDefault(Vector2 defaultSize) {
        if (WindowSize == Vector2.Zero) return defaultSize;
        return WindowSize;
    }
}

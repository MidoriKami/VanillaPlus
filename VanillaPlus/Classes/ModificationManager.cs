using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using VanillaPlus.Enums;

namespace VanillaPlus.Classes;

public class ModificationManager : IAsyncDisposable {

    private readonly List<LoadedModification> loadedModifications = [];
    private readonly SemaphoreSlim operationLock = new(1, 1);
    private int isDisposing;

    public IReadOnlyList<LoadedModification> LoadedModifications => loadedModifications;

    /// <summary>
    /// Event provided for notifying various ui nodes when a game modification has been unloaded/loaded/errored.
    /// Generally used to show or hide various warning elements.
    /// </summary>
    public event Action? OnModificationStateChanged;

    public async Task LoadModulesAsync() {
        await operationLock.WaitAsync();
        try {
            if (Volatile.Read(ref isDisposing) != 0) return;

            var allGameModifications = GetGameModifications();

            List<Task> loadingTasks = [];

            foreach (var gameMod in allGameModifications) {
                var newLoadedModification = new LoadedModification(gameMod, LoadedState.Disabled);

                loadedModifications.Add(newLoadedModification);

                if (System.SystemConfig.EnabledModifications.Contains(gameMod.ClassName)) {
                    if (System.SystemConfig.SafeMode) {
                        TryEnableModification(newLoadedModification).GetAwaiter().GetResult();
                    }
                    else {
                        loadingTasks.Add(Task.Run(() => TryEnableModification(newLoadedModification)));
                    }
                }
            }

            await Task.WhenAll(loadingTasks);

            if (Volatile.Read(ref isDisposing) == 0) {
                VanillaPlus.PluginInterface.ActivePluginsChanged += OnPluginsChanged;
            }
        }
        finally {
            operationLock.Release();
        }
    }

    public async ValueTask DisposeAsync() {
        if (Interlocked.Exchange(ref isDisposing, 1) != 0) return;

        await operationLock.WaitAsync();
        try {
            VanillaPlus.PluginInterface.ActivePluginsChanged -= OnPluginsChanged;

            IPluginLog.Get().Debug("Disposing Modification Manager, now disabling all GameModifications");

            if (System.SystemConfig.SafeMode) {
                IPluginLog.Get().Debug("Disposing in safemode, all modules will be unloaded sequentially.");
            }

            foreach (var modification in loadedModifications.Where(mod => mod.State is LoadedState.Enabled)) {
                await TryDisableModification(modification, false);
            }
        }
        finally {
            operationLock.Release();
        }
    }

    // When loaded plugins change, re-evaluate any compat modules
    private void OnPluginsChanged(IActivePluginsChangedEventArgs args)
        => ReloadConflictedModules();

    public Task ReloadConflictedModules() => Task.Run(async () => {
        await operationLock.WaitAsync();
        try {
            if (Volatile.Read(ref isDisposing) != 0) return;

            try {
                await Task.WhenAll(loadedModifications.Select(ReevaluateCompatibilityAsync));
            }
            finally {
                await NotifyModificationStateChanged();
            }
        }
        finally {
            operationLock.Release();
        }
    });

    private static async Task ReevaluateCompatibilityAsync(LoadedModification modification) {
        if (modification.Modification.ModificationInfo.CompatibilityModule is not { } compatibilityModule) return;

        switch (modification.State) {
            case LoadedState.Enabled when !compatibilityModule.ShouldLoadGameModification():
                IPluginLog.Get().Warning($"Loaded plugins have changed, and {modification.ClassName} is now no longer allowed to be enabled");
                await TryDisableModification(modification, false);

                if (modification.State is LoadedState.Disabled) {
                    SetCompatibilityError(modification, compatibilityModule);
                }
                break;

            case LoadedState.CompatError when compatibilityModule.ShouldLoadGameModification():
                IPluginLog.Get().Info($"Loaded plugins have changed, and {modification.ClassName} is now allowed to be enabled");
                await TryEnableModification(modification);
                break;
        }
    }

    private async Task NotifyModificationStateChanged() {
        if (OnModificationStateChanged is null) return;

        await IFramework.Get().Run(() => OnModificationStateChanged?.Invoke());
    }

    private static async Task TryEnableModification(LoadedModification modification) {
        if (modification.State is LoadedState.Errored) {
            IPluginLog.Get().Error($"[{modification.ClassName}] Attempted to enable errored modification");
            return;
        }

        try {
            IPluginLog.Get().Info($"Enabling {modification.ClassName}");

            if (modification.Modification.ModificationInfo is { DisabledReason: { } disabledReason }) {
                modification.State = LoadedState.ForceDisabled;
                modification.ErrorMessage = disabledReason;

                IPluginLog.Get().Warning($"[{modification.ClassName}] Force Disabled. \n{disabledReason}");
                IPluginLog.Get().Warning($"Aborted enabling {modification.ClassName}");
                return;
            }

            if (modification.Modification.ModificationInfo.CompatibilityModule is { } compatibilityModule && !compatibilityModule.ShouldLoadGameModification()) {
                var errorMessage = SetCompatibilityError(modification, compatibilityModule);

                IPluginLog.Get().Warning($"[{modification.ClassName}] {errorMessage}");
                IPluginLog.Get().Warning($"Aborted enabling {modification.ClassName}");
                return;
            }

            await modification.Modification.OnEnableAsync();

            modification.State = LoadedState.Enabled;
            modification.ErrorMessage = string.Empty;

            IPluginLog.Get().Info($"Successfully Enabled {modification.ClassName}");

            if (System.SystemConfig.EnabledModifications.Add(modification.ClassName)) {
                await System.SystemConfig.Save();
            }
        }
        catch (Exception e) {
            modification.State = LoadedState.Errored;
            modification.ErrorMessage = Strings.Tooltip_ModificationFailedToLoad;
            IPluginLog.Get().Error(e, $"Error while enabling {modification.ClassName}, attempting to disable");

            try {
                await modification.Modification.OnDisableAsync();

                IPluginLog.Get().Info($"Successfully disabled erroring modification {modification.ClassName}");
            }
            catch (Exception fatal) {
                modification.ErrorMessage = Strings.Error_CriticalUnloadFailed;
                IPluginLog.Get().Error(fatal, $"Critical Error while trying to unload erroring modification: {modification.ClassName}");
            }
        }
    }

    private static async Task TryDisableModification(LoadedModification modification, bool removeFromList = true) {
        if (modification.State is LoadedState.Errored) {
            IPluginLog.Get().Error($"[{modification.ClassName}] Attempted to disable errored modification");
            return;
        }

        try {
            IPluginLog.Get().Info($"Disabling {modification.ClassName}");

            await modification.Modification.OnDisableAsync();

            modification.Modification.OpenConfigAction = null;
            modification.State = LoadedState.Disabled;
            modification.ErrorMessage = string.Empty;

            IPluginLog.Get().Debug($"Successfully Disabled {modification.ClassName}");
        }
        catch (Exception e) {
            modification.State = LoadedState.Errored;
            IPluginLog.Get().Error(e, $"Failed to Disable {modification.ClassName}");
        }

        if (removeFromList) {
            System.SystemConfig.EnabledModifications.Remove(modification.ClassName);
            await System.SystemConfig.Save();
        }
    }

    public Task TryToggleModification(LoadedModification modification) => Task.Run(async () => {
        await operationLock.WaitAsync();
        try {
            if (Volatile.Read(ref isDisposing) != 0) return;

            switch (modification) {
                case { State: LoadedState.Enabled }:
                    await TryDisableModification(modification);
                    break;

                case { State: LoadedState.Disabled }:
                    await TryEnableModification(modification);
                    break;
            }
        }
        catch (Exception exception) {
            IPluginLog.Get().Error(exception, $"Failed to toggle {modification.ClassName}");
        }
        finally {
            try {
                if (Volatile.Read(ref isDisposing) == 0) {
                    await NotifyModificationStateChanged();
                }
            }
            finally {
                operationLock.Release();
            }
        }
    });

    private static string SetCompatibilityError(LoadedModification modification, CompatibilityModule compatibilityModule) {
        var errorMessage = compatibilityModule.GetErrorMessage(modification.Modification.ModificationInfo.DisplayName);

        modification.State = LoadedState.CompatError;
        modification.ErrorMessage = errorMessage;

        return errorMessage;
    }

    private static List<GameModification> GetGameModifications() => [
        .. Assembly
            .GetCallingAssembly()
            .GetTypes()
            .Where(type => type.IsSubclassOf(typeof(GameModification)))
            .Where(type => !type.IsAbstract)
            .Select(type => (GameModification?)Activator.CreateInstance(type))
            .Where(modification => modification?.ModificationInfo.Type is not ModificationType.Hidden)
            .OfType<GameModification>(),
    ];
}

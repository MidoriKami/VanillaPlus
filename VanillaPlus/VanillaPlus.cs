using System;
using System.Diagnostics;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Game.Command;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using KamiToolKit;
using VanillaPlus.Classes;
using VanillaPlus.Native.Addons;
using static VanillaPlus.Utilities.Localization;

namespace VanillaPlus;

public sealed class VanillaPlus : IAsyncDalamudPlugin {
    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; set; } = null!;

    public async Task LoadAsync(CancellationToken cancellationToken) {
        System.SystemConfig = await SystemConfiguration.Load();
        if (System.SystemConfig.SafeMode) {
            IPluginLog.Get().Warning("VanillaPlus is in safe mode. Modules will be loaded sequentially.");
        }

        await KamiToolKitLibrary.InitializeAsync(PluginInterface, "VanillaPlus");
        KamiToolKitLibrary.SetResourceManager(Strings.ResourceManager);

        SetCultureInfo(PluginInterface.UiLanguage);
        PluginInterface.LanguageChanged += SetCultureInfo;

        System.ModificationBrowserAddon = new ModificationBrowserAddon {
            InternalName = "VanillaPlusConfig",
            Title = Strings.ModificationBrowser_Title,
            Size = new Vector2(1000.0f, 650.0f),
        };

        System.SeasonEventAddon = new SeasonEventAddon {
            InternalName = "SeasonalEventNotice",
            Title = Strings.SeasonEventNotice_Title,
            Size = new Vector2(500.0f, 275.0f),
        };

        ICommandManager.Get().AddHandler("/vanillaplus", new CommandInfo(CommandHandler) {
            DisplayOrder = 1,
            ShowInHelp = true,
            HelpMessage = Strings.CommandHelp_OpenBrowser,
        });

        ICommandManager.Get().AddHandler("/plus", new CommandInfo(CommandHandler) {
            DisplayOrder = 2,
            ShowInHelp = true,
            HelpMessage = Strings.CommandHelp_OpenBrowser,
        });

        PluginInterface.UiBuilder.OpenConfigUi += System.ModificationBrowserAddon.Open;
        IClientState.Get().Login += OnLogin;

        System.KeyListener = new KeyListener();
        System.ModificationManager = new ModificationManager();

        await System.ModificationManager.LoadModulesAsync();

        AutoOpenBrowser(System.SystemConfig.IsDebugMode);

        if (IClientState.Get().IsLoggedIn) {
            OnLogin();
        }
    }

    public async ValueTask DisposeAsync() {
        System.KeyListener.Dispose();

        ICommandManager.Get().RemoveHandler("/vanillaplus");
        ICommandManager.Get().RemoveHandler("/plus");

        PluginInterface.UiBuilder.OpenConfigUi -= System.ModificationBrowserAddon.Open;
        IClientState.Get().Login -= OnLogin;

        PluginInterface.LanguageChanged -= SetCultureInfo;

        await System.ModificationBrowserAddon.DisposeAsync();

        await System.SeasonEventAddon.DisposeAsync();

        await System.ModificationManager.DisposeAsync();

        await KamiToolKitLibrary.DisposeAsync();
    }

    private void OnLogin() {
        if (DateTime.Now.IsSeasonalEvent && DateTime.Now.Date > System.SystemConfig.LastSeasonalNotice.Date) {
            System.SeasonEventAddon.Open();
            System.SystemConfig.LastSeasonalNotice = DateTime.Now.Date;
            System.SystemConfig.Save();
        }
    }

    [Conditional("DEBUG")]
    private static void AutoOpenBrowser(bool enabled) {
        if (!enabled) return;

        IFramework.Get().Run(System.ModificationBrowserAddon.Open);
    }

    private static void CommandHandler(string command, string arguments) {
        if (command is not ("/vanillaplus" or "/plus")) return;

        switch (arguments.Split('/')) {
            case [""] or [] or null:
                System.ModificationBrowserAddon.Toggle();
                break;

            case ["debug"]:
                System.SystemConfig.IsDebugMode = !System.SystemConfig.IsDebugMode;
                IChatGui.Get().Print($"Debug mode is now {(System.SystemConfig.IsDebugMode ? "Enabled" : "Disabled")}", "VanillaPlus");
                IPluginLog.Get().Info($"Debug mode is now {(System.SystemConfig.IsDebugMode ? "Enabled" : "Disabled")}");
                System.SystemConfig.Save();

                if (!System.ModificationBrowserAddon.IsOpen && System.SystemConfig.IsDebugMode) {
                    System.ModificationBrowserAddon.Open();
                }
                break;

            case ["safemode"]:
                System.SystemConfig.SafeMode = !System.SystemConfig.SafeMode;
                IChatGui.Get().Print($"Safemode is now {(System.SystemConfig.SafeMode ? "Enabled" : "Disabled")}", "VanillaPlus");
                IPluginLog.Get().Info($"Safemode is now {(System.SystemConfig.SafeMode ? "Enabled" : "Disabled")}");
                System.SystemConfig.Save();
                break;

            case ["resetseen"]:
                System.SystemConfig.ViewedModifications.Clear();
                System.SystemConfig.ViewedModifications.UnionWith(System.SystemConfig.EnabledModifications);
                System.SystemConfig.Save();
                IChatGui.Get().Print("All modifications have been marked as unseen.", "VanillaPlus");
                break;
        }
    }
}
